using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Moonwell.Analyzers;

/// <summary>
/// MW0067: <c>ObjectTypes.IdOf&lt;T&gt;()</c> in code the game runs while it makes the map, before it registers the object classes.
/// The game makes the map as the argument of <c>Runtime.Start</c>, so the map's constructor runs first, with the static setup of
/// every class it reaches: the call throws, the script stops, and nothing is shown. The rule follows the map's constructor through
/// the map's own code (what it makes, calls and reads, and the static setup of each class it touches) and rejects each
/// <c>IdOf</c> it meets, naming the way the constructor reached it. What a lambda holds, the code of a method given as a delegate
/// (<c>Changed = Refresh</c>; a static one still runs its class's static setup when read), an override, and a call through an interface or a delegate are not followed, as they may run later.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class RegistrationAnalyzer : DiagnosticAnalyzer
{
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => Rules.Registrations;

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterGameSymbolAction(Map, SymbolKind.NamedType);
    }

    private static void Map(SymbolAnalysisContext context)
    {
        if (context.Symbol is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsAbstract: false } type || !IsMap(type))
        {
            return;
        }

        new Walk(context).Make(type, null);
    }

    private static bool IsMap(INamedTypeSymbol type)
    {
        for (var parent = type.BaseType; parent != null; parent = parent.BaseType)
        {
            if (IsMoonwell(parent, "Map"))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsMoonwell(INamedTypeSymbol type, string name) =>
        type.Name == name && type.ContainingNamespace is { Name: "Moonwell", ContainingNamespace.IsGlobalNamespace: true };

    /// <summary>One walk through what the map's constructor runs.</summary>
    private sealed class Walk(SymbolAnalysisContext context)
    {
        private readonly HashSet<ISymbol> followed = new(SymbolEqualityComparer.Default);
        private readonly HashSet<INamedTypeSymbol> touched = new(SymbolEqualityComparer.Default);
        private readonly HashSet<INamedTypeSymbol> made = new(SymbolEqualityComparer.Default);
        private readonly HashSet<Location> reported = new();

        // How the constructor reached the code being visited, for the message.
        private readonly List<string> path = new();

        // An object of the type is made with the constructor (the one without parameters when none is given): the type's static
        // setup, its field initializers, then the constructor, after the base type's.
        public void Make(INamedTypeSymbol type, IMethodSymbol? constructor)
        {
            type = type.OriginalDefinition;
            if (!InSource(type))
            {
                return;
            }

            Touch(type);
            constructor = constructor?.OriginalDefinition;
            if (constructor == null || !InSource(constructor))
            {
                constructor = type.InstanceConstructors.FirstOrDefault(c => c.Parameters.Length == 0 && InSource(c));
            }

            if (constructor != null ? !followed.Add(constructor) : !made.Add(type))
            {
                return;
            }

            path.Add("new " + type.Name);
            var syntaxes = constructor == null ? new List<ConstructorDeclarationSyntax>() : ConstructorsOf(constructor);
            var chained = syntaxes.Any(c => c.Initializer != null && c.Initializer.IsKind(SyntaxKind.ThisConstructorInitializer));
            var based = syntaxes.Any(c => c.Initializer != null && c.Initializer.IsKind(SyntaxKind.BaseConstructorInitializer));
            if (!chained)
            {
                InstanceSetup(type);
            }

            if (!chained && !based && type.BaseType is { } parent && parent.SpecialType != SpecialType.System_Object)
            {
                Make(parent, null);
            }

            foreach (var syntax in syntaxes)
            {
                Visit(syntax);
            }

            path.RemoveAt(path.Count - 1);
        }

        private static List<ConstructorDeclarationSyntax> ConstructorsOf(IMethodSymbol constructor) =>
            constructor.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<ConstructorDeclarationSyntax>().ToList();

        // The field and property initializers that run for each object of the type.
        private void InstanceSetup(INamedTypeSymbol type)
        {
            foreach (var part in type.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<TypeDeclarationSyntax>())
            {
                foreach (var member in part.Members)
                {
                    switch (member)
                    {
                        case FieldDeclarationSyntax field when !field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword):
                            Visit(field.Declaration);
                            break;
                        case PropertyDeclarationSyntax { Initializer: { } init } property when !property.Modifiers.Any(SyntaxKind.StaticKeyword):
                            Visit(init);
                            break;
                    }
                }
            }
        }

        // The type is first read: its static field and property initializers and its static constructor run, the base type's first.
        private void Touch(INamedTypeSymbol type)
        {
            type = type.OriginalDefinition;
            if (!InSource(type) || !touched.Add(type))
            {
                return;
            }

            if (type.BaseType is { } parent)
            {
                Touch(parent);
            }

            path.Add(type.Name + "'s static setup");
            foreach (var part in type.DeclaringSyntaxReferences.Select(r => r.GetSyntax()).OfType<TypeDeclarationSyntax>())
            {
                foreach (var member in part.Members)
                {
                    switch (member)
                    {
                        case FieldDeclarationSyntax field when field.Modifiers.Any(SyntaxKind.StaticKeyword) && !field.Modifiers.Any(SyntaxKind.ConstKeyword):
                            Visit(field.Declaration);
                            break;
                        case PropertyDeclarationSyntax { Initializer: { } init } property when property.Modifiers.Any(SyntaxKind.StaticKeyword):
                            Visit(init);
                            break;
                        case ConstructorDeclarationSyntax constructor when constructor.Modifiers.Any(SyntaxKind.StaticKeyword):
                            Visit(constructor);
                            break;
                    }
                }
            }

            path.RemoveAt(path.Count - 1);
        }

        // A method or accessor is called: its class is touched when it is static, and its code runs.
        private void Call(IMethodSymbol method)
        {
            method = method.OriginalDefinition;
            if (method.MethodKind == MethodKind.Constructor)
            {
                Make(method.ContainingType, method);
                return;
            }

            if (method.IsStatic)
            {
                Touch(method.ContainingType);
            }

            if (!InSource(method) || !followed.Add(method))
            {
                return;
            }

            path.Add(method.MethodKind is MethodKind.PropertyGet or MethodKind.PropertySet
                ? method.ContainingType.Name + "." + ((IPropertySymbol)method.AssociatedSymbol!).Name
                : method.ContainingType.Name + "." + method.Name);
            foreach (var reference in method.DeclaringSyntaxReferences)
            {
                Visit(reference.GetSyntax());
            }

            path.RemoveAt(path.Count - 1);
        }

        private static bool InSource(ISymbol symbol) => symbol.DeclaringSyntaxReferences.Length > 0;

        private void Visit(SyntaxNode root)
        {
            var model = context.Compilation.GetSemanticModel(root.SyntaxTree);
            foreach (var node in Inside(root))
            {
                switch (node)
                {
                    case InvocationExpressionSyntax call when model.GetSymbolInfo(call, context.CancellationToken).Symbol is IMethodSymbol { Name: "IdOf", TypeArguments.Length: 1 } method
                        && IsMoonwell(method.ContainingType, "ObjectTypes"):
                        Report(call, method);
                        break;
                    case ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax:
                        if (model.GetSymbolInfo(node, context.CancellationToken).Symbol is IMethodSymbol constructor)
                        {
                            Call(constructor);
                        }
                        else if (model.GetTypeInfo(node, context.CancellationToken).Type is INamedTypeSymbol created)
                        {
                            Make(created, null);
                        }

                        break;
                    case ConstructorInitializerSyntax initializer:
                        if (model.GetSymbolInfo(initializer, context.CancellationToken).Symbol is IMethodSymbol chained)
                        {
                            Call(chained);
                        }

                        break;
                    case IdentifierNameSyntax or GenericNameSyntax:
                        Name(node, model);
                        break;
                }
            }
        }

        // A name that reads a member: a method called, a property read or written, or a static field. A method given as a
        // delegate runs when the delegate is called, which may be later, as a lambda's code does, so it is not followed (J334).
        // A static method read as a delegate still touches its class: reading it from the class's table runs the class's static
        // setup in CSharp.lua (CoreSystem's staticCtorMetatable __index), as it does for a call (J372).
        private void Name(SyntaxNode name, SemanticModel model)
        {
            switch (model.GetSymbolInfo(name, context.CancellationToken).Symbol)
            {
                case IMethodSymbol method when method.MethodKind != MethodKind.Constructor && IsCalled(name):
                    Call(method);
                    break;
                case IMethodSymbol { IsStatic: true, MethodKind: MethodKind.Ordinary } method when !IsNameOf(name):
                    Touch(method.ContainingType);
                    break;
                case IPropertySymbol property:
                    if (property.IsStatic)
                    {
                        Touch(property.ContainingType);
                    }

                    var (read, written) = Use(name);
                    if (read && property.GetMethod != null)
                    {
                        Call(property.GetMethod);
                    }

                    if (written && property.SetMethod != null)
                    {
                        Call(property.SetMethod);
                    }

                    break;
                case IFieldSymbol { IsStatic: true, IsConst: false } field:
                    Touch(field.ContainingType);
                    break;
            }
        }

        // The whole expression a member's name ends: a.b.Name, a?.Name, or the name alone.
        private static SyntaxNode Whole(SyntaxNode name)
        {
            var whole = name;
            while (whole.Parent is MemberAccessExpressionSyntax access && access.Name == whole || whole.Parent is MemberBindingExpressionSyntax)
            {
                whole = whole.Parent;
            }

            return whole;
        }

        // Whether the name is the argument of nameof, which reads nothing.
        private static bool IsNameOf(SyntaxNode name) =>
            name.Ancestors().OfType<InvocationExpressionSyntax>().Any(call => call.Expression is IdentifierNameSyntax { Identifier.Text: "nameof" });

        // Whether a method's name is called here, not given as a delegate.
        private static bool IsCalled(SyntaxNode name) =>
            Whole(name) is var whole && whole.Parent is InvocationExpressionSyntax call && call.Expression == whole;

        // Whether a property's name is read here, written, or both (x += 1, x++, ref x).
        private static (bool Read, bool Written) Use(SyntaxNode name)
        {
            var whole = Whole(name);
            switch (whole.Parent)
            {
                case AssignmentExpressionSyntax assignment when assignment.Left == whole:
                    return (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression), true);
                case PrefixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.PreIncrementExpression) || unary.IsKind(SyntaxKind.PreDecrementExpression):
                    return (true, true);
                case PostfixUnaryExpressionSyntax unary when unary.IsKind(SyntaxKind.PostIncrementExpression) || unary.IsKind(SyntaxKind.PostDecrementExpression):
                    return (true, true);
                case ArgumentSyntax argument when !argument.RefKindKeyword.IsKind(SyntaxKind.None):
                    return (true, true);
                default:
                    return (true, false);
            }
        }

        // The nodes of a piece of code that run when it does: not a lambda's, an anonymous method's or a local function's.
        private static IEnumerable<SyntaxNode> Inside(SyntaxNode root)
        {
            var stack = new Stack<SyntaxNode>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                var node = stack.Pop();
                yield return node;
                foreach (var child in node.ChildNodes().Reverse())
                {
                    if (child is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax))
                    {
                        stack.Push(child);
                    }
                }
            }
        }

        private void Report(InvocationExpressionSyntax call, IMethodSymbol method)
        {
            var location = call.GetLocation();
            if (!reported.Add(location))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(Rules.IdBeforeRegistration, location, call.ToString(), Where(call), string.Join(" → ", path)));
        }

        // What of its class the call is in: a static field or property's value, a static constructor, a constructor or another member.
        private static string Where(SyntaxNode call)
        {
            var type = call.FirstAncestorOrSelf<TypeDeclarationSyntax>()?.Identifier.ValueText ?? "the map";
            foreach (var parent in call.Ancestors())
            {
                switch (parent)
                {
                    case FieldDeclarationSyntax field:
                        return field.Modifiers.Any(SyntaxKind.StaticKeyword) ? type + "'s static field" : type + "'s field initializer";
                    case PropertyDeclarationSyntax { Initializer: not null } property when call.Ancestors().Any(a => a == property.Initializer):
                        return property.Modifiers.Any(SyntaxKind.StaticKeyword) ? type + "'s static property" : type + "'s property initializer";
                    case ConstructorDeclarationSyntax constructor:
                        return constructor.Modifiers.Any(SyntaxKind.StaticKeyword) ? type + "'s static constructor" : type + "'s constructor";
                    case MethodDeclarationSyntax method:
                        return type + "." + method.Identifier.ValueText;
                    case AccessorDeclarationSyntax or PropertyDeclarationSyntax:
                        return type + "'s property";
                }
            }

            return type;
        }
    }
}
