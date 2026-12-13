using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace Moonwell.Build
{
    public static partial class ObjectMigration
    {
        // What the standard classes of a kind carry: the names of the fields, whether the kind is a hero, and which kind it is.
        private sealed record FieldSet(HashSet<string> Names, bool Hero, string Kind, INamedTypeSymbol? Fields);

        // Where a node is: the type it is in, whether in an instance constructor (a lambda or a local function in one counts), whether in a static member, and whether in an attribute.
        private readonly record struct Where(BaseTypeDeclarationSyntax? Type, bool InConstructor, bool IsStatic, bool InAttribute);

        private sealed record Edit(int Start, int Length, string Text, Change? Change);

        private sealed record Site(SyntaxTree Tree, SimpleNameSyntax Name, InvocationExpressionSyntax? Call);

        private sealed class Pass
        {
            private readonly CSharpCompilation compilation;
            private readonly HashSet<SyntaxTree> editable;
            private readonly List<Left> unreadable;
            private readonly Dictionary<SyntaxTree, SemanticModel> models = new();
            private readonly Dictionary<SyntaxTree, List<Edit>> edits = new();
            private readonly Dictionary<SyntaxTree, List<(int Position, string What)>> left = new();
            private readonly Dictionary<INamedTypeSymbol, FieldSet?> kinds = new(SymbolEqualityComparer.Default);
            private readonly HashSet<ISymbol> converted = new(SymbolEqualityComparer.Default);
            private readonly HashSet<ISymbol> handed = new(SymbolEqualityComparer.Default);
            private readonly HashSet<SyntaxNode> done = new();
            private readonly HashSet<(SyntaxTree, int, int, string)> placed = new();

            public Pass(CSharpCompilation compilation, HashSet<SyntaxTree> editable, List<Left> unreadable)
            {
                this.compilation = compilation;
                this.editable = editable;
                this.unreadable = unreadable;
            }

            public Outcome Run(IReadOnlyList<Source> sources)
            {
                Helpers();
                foreach (var tree in compilation.SyntaxTrees.Where(editable.Contains))
                {
                    Walk(tree);
                }

                var changes = new List<Change>();
                var handed = new List<Left>();
                var texts = new Dictionary<string, string>(StringComparer.Ordinal);
                foreach (var tree in compilation.SyntaxTrees)
                {
                    if (left.TryGetValue(tree, out var places))
                    {
                        handed.AddRange(places.OrderBy(place => place.Position).Select(place => new Left(tree.FilePath, Line(tree, place.Position), place.What)));
                    }

                    if (!edits.TryGetValue(tree, out var list) || list.Count == 0)
                    {
                        continue;
                    }

                    var ordered = list.OrderBy(edit => edit.Start).ToList();
                    if (ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.Start + pair.First.Length > pair.Second.Start))
                    {
                        unreadable.Add(new Left(tree.FilePath, Line(tree, ordered[0].Start), "two rewrites would overlap, so it is not touched"));
                        continue;
                    }

                    var text = new StringBuilder(tree.GetText().ToString());
                    foreach (var edit in ordered.AsEnumerable().Reverse())
                    {
                        text.Remove(edit.Start, edit.Length).Insert(edit.Start, edit.Text);
                    }

                    texts[tree.FilePath] = text.ToString();
                    changes.AddRange(ordered.Where(edit => edit.Change != null).Select(edit => edit.Change!));
                }

                return new Outcome(changes, handed, unreadable, texts);
            }

            private SemanticModel Model(SyntaxTree tree)
            {
                if (!models.TryGetValue(tree, out var model))
                {
                    models[tree] = model = compilation.GetSemanticModel(tree);
                }

                return model;
            }

            private static int Line(SyntaxTree tree, int position) => tree.GetLineSpan(new TextSpan(position, 0)).StartLinePosition.Line + 1;

            private static string Show(SyntaxNode node)
            {
                var text = Regex.Replace(node.ToString(), @"\s+", " ");
                return text.Length > 80 ? text[..77] + "..." : text;
            }

            private static ISymbol? Sym(SemanticModel model, SyntaxNode node)
            {
                var info = model.GetSymbolInfo(node);
                return info.Symbol ?? info.CandidateSymbols.FirstOrDefault();
            }

            private static bool InSource(ISymbol? symbol) => symbol != null && symbol.Locations.Any(location => location.IsInSource);

            private static bool InObjects(ISymbol symbol) => symbol.ContainingAssembly?.Name == "Moonwell.Objects";

            private static bool IsLive(ISymbol? symbol) => symbol is IPropertySymbol or IFieldSymbol && symbol.ContainingAssembly?.Name == "Moonwell";

            private void Put(SyntaxTree tree, int start, int length, string text, Change? change)
            {
                if (!placed.Add((tree, start, length, text)))
                {
                    return;
                }

                if (!edits.TryGetValue(tree, out var list))
                {
                    edits[tree] = list = new List<Edit>();
                }

                list.Add(new Edit(start, length, text, change));
            }

            private void Insert(SyntaxTree tree, int position, string text, string kind, string old, string replacement)
            {
                Put(tree, position, 0, text, new Change(tree.FilePath, Line(tree, position), kind, old, replacement));
            }

            private void Hand(SyntaxTree tree, int position, string what)
            {
                if (!left.TryGetValue(tree, out var list))
                {
                    left[tree] = list = new List<(int, string)>();
                }

                if (!list.Contains((position, what)))
                {
                    list.Add((position, what));
                }
            }

            // The fields the standard classes under a type declare, or null for a type that has none (not a declared class).
            private FieldSet? Of(ITypeSymbol? type)
            {
                if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class } named)
                {
                    return null;
                }

                if (!kinds.TryGetValue(named, out var found))
                {
                    kinds[named] = found = Build(named);
                }

                return found;
            }

            private static FieldSet? Build(INamedTypeSymbol type)
            {
                string? kind = null;
                INamedTypeSymbol? nested = null;
                for (var t = type; t != null; t = t.BaseType)
                {
                    if (!InObjects(t))
                    {
                        continue;
                    }

                    if (kind == null && t.Name.StartsWith("Standard", StringComparison.Ordinal))
                    {
                        kind = t.Name;
                    }

                    nested ??= t.GetTypeMembers("Fields").FirstOrDefault();
                }

                var names = new HashSet<string>(StringComparer.Ordinal);
                if (nested != null)
                {
                    var hero = false;
                    for (var f = nested; f != null && f.SpecialType != SpecialType.System_Object; f = f.BaseType)
                    {
                        hero |= f.Name == "HeroDefault";
                        foreach (var property in f.GetMembers().OfType<IPropertySymbol>().Where(p => p is { DeclaredAccessibility: Accessibility.Public, IsStatic: false } && !NotFields.Contains(p.Name)))
                        {
                            names.Add(property.Name);
                        }
                    }

                    return new FieldSet(names, hero, kind ?? "Standard", nested);
                }

                // A project still on 0.42.0: the fields are properties of the standard classes, and the live names come with the kind.
                if (kind == null)
                {
                    return null;
                }

                for (var t = type; t != null; t = t.BaseType)
                {
                    if (InObjects(t))
                    {
                        foreach (var property in t.GetMembers().OfType<IPropertySymbol>().Where(p => p.DeclaredAccessibility is Accessibility.Public or Accessibility.Protected && !p.IsStatic && !NotFields.Contains(p.Name)))
                        {
                            names.Add(property.Name);
                        }
                    }
                }

                names.UnionWith(kind switch
                {
                    "StandardUnit" => UnitLive,
                    "StandardHero" => UnitLive.Concat(HeroLive),
                    "StandardItem" => ItemLive,
                    "StandardDestructable" => DestructableLive,
                    _ => Array.Empty<string>(),
                });
                return new FieldSet(names, kind == "StandardHero", kind, null);
            }

            private static Where Locate(SyntaxNode node)
            {
                var inConstructor = false;
                var isStatic = false;
                var inAttribute = false;
                var seenMember = false;
                for (var n = node; n.Parent != null; n = n.Parent)
                {
                    switch (n.Parent)
                    {
                        case AttributeSyntax:
                            inAttribute = true;
                            break;
                        case BaseTypeDeclarationSyntax type:
                            return new Where(type, inConstructor, isStatic, inAttribute);
                        case ConstructorDeclarationSyntax constructor when !seenMember:
                            seenMember = true;
                            isStatic = constructor.Modifiers.Any(SyntaxKind.StaticKeyword);
                            inConstructor = !isStatic && !(constructor.Initializer != null && constructor.Initializer.Span.Contains(node.Span));
                            break;
                        case MemberDeclarationSyntax member when !seenMember:
                            seenMember = true;
                            isStatic = member.Modifiers.Any(SyntaxKind.StaticKeyword);
                            break;
                    }
                }

                return new Where(null, inConstructor, isStatic, inAttribute);
            }

            private FieldSet? OwnFields(SemanticModel model, Where where) =>
                where.Type is ClassDeclarationSyntax declaration ? Of(model.GetDeclaredSymbol(declaration)) : null;

            private static bool IsMutated(ExpressionSyntax node)
            {
                var n = node;
                while (true)
                {
                    switch (n.Parent)
                    {
                        case AssignmentExpressionSyntax assignment when assignment.Left == n:
                            return true;
                        case PrefixUnaryExpressionSyntax prefix when prefix.IsKind(SyntaxKind.PreIncrementExpression) || prefix.IsKind(SyntaxKind.PreDecrementExpression):
                            return true;
                        case PostfixUnaryExpressionSyntax postfix when postfix.IsKind(SyntaxKind.PostIncrementExpression) || postfix.IsKind(SyntaxKind.PostDecrementExpression):
                            return true;
                        case ArgumentSyntax argument when argument.RefKindKeyword.IsKind(SyntaxKind.RefKeyword) || argument.RefKindKeyword.IsKind(SyntaxKind.OutKeyword):
                            return true;
                        case ElementAccessExpressionSyntax element when element.Expression == n:
                            n = element;
                            break;
                        case ParenthesizedExpressionSyntax parenthesized:
                            n = parenthesized;
                            break;
                        case MemberAccessExpressionSyntax member when member.Expression == n:
                            if (Mutators.Contains(member.Name.Identifier.ValueText) && member.Parent is InvocationExpressionSyntax call && call.Expression == member)
                            {
                                return true;
                            }

                            n = member;
                            break;
                        default:
                            return false;
                    }
                }
            }

            // A name that is the name of a member of something else: an argument's, an initializer's, an anonymous object's.
            private static bool IsDeclaring(SimpleNameSyntax id)
            {
                return id.Parent is NameColonSyntax or NameEqualsSyntax or MemberBindingExpressionSyntax
                    || id.Parent is AssignmentExpressionSyntax assignment && assignment.Left == id && assignment.Parent is InitializerExpressionSyntax initializer
                        && initializer.Parent is ObjectCreationExpressionSyntax or ImplicitObjectCreationExpressionSyntax or WithExpressionSyntax;
            }

            private static bool InTypePosition(SimpleNameSyntax id)
            {
                var parent = id.Parent;
                return parent is QualifiedNameSyntax or AliasQualifiedNameSyntax or TypeArgumentListSyntax or ParameterSyntax or TypeConstraintSyntax
                        or ArrayTypeSyntax or NullableTypeSyntax or PointerTypeSyntax or RefTypeSyntax or TypeOfExpressionSyntax or SizeOfExpressionSyntax
                        or DefaultExpressionSyntax or SimpleBaseTypeSyntax or UsingDirectiveSyntax or AttributeSyntax or DeclarationPatternSyntax
                        or TypePatternSyntax or LocalFunctionStatementSyntax or MethodDeclarationSyntax
                    || parent is VariableDeclarationSyntax variable && variable.Type == id
                    || parent is ObjectCreationExpressionSyntax creation && creation.Type == id
                    || parent is CastExpressionSyntax cast && cast.Type == id
                    || parent is BinaryExpressionSyntax binary && (binary.IsKind(SyntaxKind.IsExpression) || binary.IsKind(SyntaxKind.AsExpression)) && binary.Right == id;
            }

            // A name that binds to a type is a value only where a value is written: the left of an assignment, an operand, an argument.
            private static bool ValuePosition(SyntaxNode node)
            {
                return node.Parent switch
                {
                    MemberAccessExpressionSyntax member when member.Expression == node => false,
                    AssignmentExpressionSyntax assignment => assignment.Left == node || assignment.Right == node,
                    ElementAccessExpressionSyntax element => element.Expression == node,
                    ArgumentSyntax or InterpolationSyntax or EqualsValueClauseSyntax or ReturnStatementSyntax or ArrowExpressionClauseSyntax or ParenthesizedExpressionSyntax => true,
                    BinaryExpressionSyntax binary => !binary.IsKind(SyntaxKind.IsExpression) && !binary.IsKind(SyntaxKind.AsExpression),
                    _ => false,
                };
            }

            private void Walk(SyntaxTree tree)
            {
                var model = Model(tree);
                foreach (var node in tree.GetRoot().DescendantNodes())
                {
                    switch (node)
                    {
                        case InvocationExpressionSyntax call:
                            NameOf(tree, model, call);
                            break;
                        case SimpleNameSyntax id:
                            Name(tree, model, id);
                            break;
                    }
                }
            }

            private void Name(SyntaxTree tree, SemanticModel model, SimpleNameSyntax id)
            {
                if (done.Contains(id) || InTypePosition(id) || IsDeclaring(id))
                {
                    return;
                }

                var name = id.Identifier.ValueText;
                if (id is GenericNameSyntax generic && name == "Default")
                {
                    DefaultOf(tree, model, generic);
                    return;
                }

                if (id is IdentifierNameSyntax && name == "Default")
                {
                    DefaultUse(tree, model, id);
                    return;
                }

                var where = Locate(id);
                if (where.InAttribute || where.Type == null)
                {
                    return;
                }

                if (id.Parent is MemberAccessExpressionSyntax member && member.Name == id)
                {
                    Receiver(tree, model, id, member, where);
                    return;
                }

                var own = OwnFields(model, where);
                if (own != null && !where.IsStatic)
                {
                    Declared(tree, model, id, id, own, where);
                }
            }

            // A name written bare, or after this or base, in a declared class: a declared value of the class.
            private void Declared(SyntaxTree tree, SemanticModel model, SimpleNameSyntax id, ExpressionSyntax whole, FieldSet fields, Where where)
            {
                var name = id.Identifier.ValueText;
                var call = whole.Parent is InvocationExpressionSyntax invocation && invocation.Expression == whole;
                var method = name is "Set" or "Describe";
                if (call ? !method : !fields.Names.Contains(name))
                {
                    return;
                }

                var symbol = Sym(model, id);
                if (InSource(symbol) || symbol is INamespaceSymbol || symbol is INamedTypeSymbol && !ValuePosition(whole) || symbol is IMethodSymbol && !method)
                {
                    return;
                }

                var live = IsLive(symbol);
                if (where.InConstructor)
                {
                    if (name == "Level" && fields.Hero && !call && whole.Parent is AssignmentExpressionSyntax { Left: var left } level && left == whole)
                    {
                        HeroLevel(tree, whole, level);
                        return;
                    }

                    Prefix(tree, id, whole, "Default.", "declared value");
                    if ((call || IsMutated(whole)) && whole.Ancestors().TakeWhile(up => up is not ConstructorDeclarationSyntax).FirstOrDefault(up => up is AnonymousFunctionExpressionSyntax) is AnonymousFunctionExpressionSyntax lambda
                        && !LocalFunctionOf(tree, lambda))
                    {
                        Hand(tree, id.SpanStart, $"{Show(whole)} changes a declared value in a lambda, which MW0054 reports even in a constructor: write the lambda as a local function");
                    }

                    return;
                }

                // Outside a constructor a live member is the live value, and the rest reads the class's own value.
                if (live && Live.Contains(name))
                {
                    return;
                }

                // The old code set it in a method, which the build refused: it is written on Default, where MW0054 refuses it.
                Prefix(tree, id, whole, "Default.", "declared value");
                if (call || IsMutated(whole))
                {
                    Hand(tree, id.SpanStart, $"{Show(whole)} changes a declared value outside the constructor, which MW0054 reports on Default: put it in the constructor, or write a helper that takes the class's Fields type and call it with Default from there");
                }
            }

            // A lambda that is the whole of a local variable's value, with no parameters, becomes a local function of the same name: a lambda that sets a declared value is MW0054 in a constructor, a local function is not.
            private bool LocalFunctionOf(SyntaxTree tree, AnonymousFunctionExpressionSyntax lambda)
            {
                if (lambda is not ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters.Count: 0, AsyncKeyword.RawKind: 0 } parenthesized
                    || lambda.Modifiers.Count > 0
                    || lambda.Parent is not EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax statement } declaration } declarator }
                    || statement.Modifiers.Count > 0
                    || declaration.Type.ToString() is not ("Action" or "System.Action" or "var"))
                {
                    return false;
                }

                var body = parenthesized.Body;
                var header = $"void {declarator.Identifier.Text}() " + (body is BlockSyntax ? string.Empty : "=> ");
                var shown = Show(statement);
                var old = shown.Substring(0, Math.Max(0, shown.IndexOf("=>", StringComparison.Ordinal))).TrimEnd() + " =>";
                var change = new Change(tree.FilePath, Line(tree, statement.SpanStart), "lambda to local function", old, $"void {declarator.Identifier.Text}() =>");
                Put(tree, statement.SpanStart, body.SpanStart - statement.SpanStart, header, change);
                if (body is BlockSyntax)
                {
                    Put(tree, statement.SemicolonToken.SpanStart, statement.SemicolonToken.Span.Length, string.Empty, null);
                }

                return true;
            }

            private void Prefix(SyntaxTree tree, SimpleNameSyntax id, SyntaxNode whole, string prefix, string kind)
            {
                var old = Show(whole);
                var inside = id.SpanStart - whole.SpanStart;
                var replacement = inside >= 0 && inside <= old.Length && old.Length == whole.ToString().Length ? old.Insert(inside, prefix) : prefix + old;
                Insert(tree, id.SpanStart, prefix, kind, old, replacement);
            }

            // Level = n on a hero has no property on Default: its starting level is the field ulev.
            private void HeroLevel(SyntaxTree tree, ExpressionSyntax whole, AssignmentExpressionSyntax assignment)
            {
                var old = Show(assignment);
                if (!assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
                {
                    Hand(tree, whole.SpanStart, $"{old}: a hero's starting level is put with Default.Set(\"ulev\", n); write the sum there");
                    return;
                }

                var right = assignment.Right;
                var text = tree.GetText();
                var between = text.ToString(TextSpan.FromBounds(whole.Span.End, right.SpanStart));
                var replacement = $"Default.Set(\"ulev\", {Show(right)})";
                if (between.Trim() == "=")
                {
                    Put(tree, whole.SpanStart, right.SpanStart - whole.SpanStart, "Default.Set(\"ulev\", ", new Change(tree.FilePath, Line(tree, whole.SpanStart), "hero level", old, replacement));
                }
                else
                {
                    Put(tree, whole.SpanStart, whole.Span.Length, "Default.Set(\"ulev\"", new Change(tree.FilePath, Line(tree, whole.SpanStart), "hero level", old, replacement));
                    Put(tree, assignment.OperatorToken.SpanStart, assignment.OperatorToken.Span.Length, ",", null);
                }

                Put(tree, right.Span.End, 0, ")", null);
            }

            // a.X where a is this, base or another object of a declared class.
            private void Receiver(SyntaxTree tree, SemanticModel model, SimpleNameSyntax id, MemberAccessExpressionSyntax member, Where where)
            {
                var own = OwnFields(model, where);
                if (member.Expression is ThisExpressionSyntax or BaseExpressionSyntax)
                {
                    if (own != null && !where.IsStatic)
                    {
                        Declared(tree, model, id, member, own, where);
                    }

                    return;
                }

                // Default.X is what the rewrite writes; in a project still on 0.42.0 a default is a unit of the class, which has the names.
                if (IsDefaultName(member.Expression))
                {
                    return;
                }

                var receiverSymbol = Sym(model, member.Expression);
                if (receiverSymbol is INamedTypeSymbol or INamespaceSymbol || receiverSymbol is IParameterSymbol parameter && converted.Contains(parameter))
                {
                    return;
                }

                var fields = Of(model.GetTypeInfo(member.Expression).Type);
                var name = id.Identifier.ValueText;
                var call = member.Parent is InvocationExpressionSyntax invocation && invocation.Expression == member;
                if (fields == null || (call ? name is not ("Set" or "Describe") : !fields.Names.Contains(name)))
                {
                    return;
                }

                var symbol = Sym(model, id);
                if (InSource(symbol) || symbol is INamedTypeSymbol || symbol is IMethodSymbol && !call)
                {
                    return;
                }

                // Another unit's live member is the live value; in a declared class's constructor the other object is a declared one.
                if (IsLive(symbol) && !(where.InConstructor && own != null))
                {
                    return;
                }

                if (call || IsMutated(member))
                {
                    // A helper's parameter is reported once, where the helper is.
                    if (receiverSymbol is IParameterSymbol reported && handed.Contains(reported))
                    {
                        return;
                    }

                    Prefix(tree, id, member, "Default.", "other object's value");
                    Hand(tree, id.SpanStart, $"{Show(member)} changes another object's declared value, which MW0054 reports on its Default: set it in that class's constructor, or take its Fields type in a helper");
                    return;
                }

                Prefix(tree, id, member, "Default.", "other object's value");
            }

            private void NameOf(SyntaxTree tree, SemanticModel model, InvocationExpressionSyntax call)
            {
                if (call.Expression is not IdentifierNameSyntax { Identifier.ValueText: "nameof" } || call.ArgumentList.Arguments.Count != 1 || Sym(model, call.Expression) != null)
                {
                    return;
                }

                foreach (var inner in call.ArgumentList.DescendantNodes().OfType<SimpleNameSyntax>())
                {
                    done.Add(inner);
                }

                var where = Locate(call);
                var inLimits = call.Ancestors().OfType<AttributeSyntax>().Any(attribute => attribute.Name.ToString().Split('.').Last() is "BeyondLimits" or "BeyondLimitsAttribute");
                var argument = call.ArgumentList.Arguments[0].Expression;
                if (argument is IdentifierNameSyntax id)
                {
                    var own = OwnFields(model, where);
                    var symbol = Sym(model, id);
                    if (own != null && id.Identifier.ValueText is "Set" or "Describe" && symbol == null)
                    {
                        Insert(tree, id.SpanStart, "Default.", "nameof", Show(call), Show(call).Replace("(" + id.Identifier.ValueText + ")", "(Default." + id.Identifier.ValueText + ")"));
                    }
                    else if (own != null && own.Names.Contains(id.Identifier.ValueText) && !InSource(symbol) && (symbol == null || inLimits))
                    {
                        Insert(tree, id.SpanStart, "Fields.", "nameof", Show(call), Show(call).Replace("(" + id.Identifier.ValueText + ")", "(Fields." + id.Identifier.ValueText + ")"));
                    }
                }
                else if (argument is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax name } member && Sym(model, member.Expression) is INamedTypeSymbol type
                    && Of(type) is { } fields && fields.Names.Contains(name.Identifier.ValueText))
                {
                    var symbol = Sym(model, name);
                    if (!InSource(symbol) && (symbol == null || inLimits))
                    {
                        Insert(tree, name.SpanStart, "Fields.", "nameof", Show(call), Show(call).Replace("." + name.Identifier.ValueText + ")", ".Fields." + name.Identifier.ValueText + ")"));
                    }
                }
            }

            // Unit.Default<T>() is Unit.DefaultOf<T>(); when its fields are read, the receiver is the standard class that has them all.
            private void DefaultOf(SyntaxTree tree, SemanticModel model, GenericNameSyntax generic)
            {
                var access = generic.Parent is MemberAccessExpressionSyntax { } member && member.Name == generic ? member : null;
                ExpressionSyntax used = access ?? (ExpressionSyntax)generic;
                var call = used.Parent as InvocationExpressionSyntax;
                if (generic.TypeArgumentList.Arguments.Count != 1 || call == null || call.ArgumentList.Arguments.Count != 0 || call.Expression != used || InSource(Sym(model, generic)))
                {
                    return;
                }

                var old = Show(call);
                var replaced = old.Replace("Default<", "DefaultOf<");
                Put(tree, generic.Identifier.SpanStart, generic.Identifier.Span.Length, "DefaultOf", new Change(tree.FilePath, Line(tree, generic.SpanStart), "Default<T>()", old, replaced));
                var type = Of(model.GetTypeInfo(generic.TypeArgumentList.Arguments[0]).Type);
                if (call.Parent is MemberAccessExpressionSyntax { Name: IdentifierNameSyntax read } after && after.Expression == call)
                {
                    var standard = type?.Kind switch
                    {
                        "StandardUnit" => "StandardUnit",
                        "StandardHero" => "StandardHero",
                        "StandardItem" => "StandardItem",
                        _ => null,
                    };
                    if (access != null && type != null && standard != null && type.Names.Contains(read.Identifier.ValueText) && !Live.Contains(read.Identifier.ValueText))
                    {
                        var short_ = access.Expression is IdentifierNameSyntax receiver && model.LookupNamespacesAndTypes(receiver.SpanStart, name: standard).Length > 0;
                        var receiverText = short_ ? standard : "Moonwell.Objects." + standard;
                        Put(tree, access.Expression.SpanStart, access.Expression.Span.Length, receiverText, null);
                    }
                }
                // A default compared with another is equal when they are the same class's: it stays as it is.
                else if (!(call.Parent is BinaryExpressionSyntax comparison && (comparison.IsKind(SyntaxKind.EqualsExpression) || comparison.IsKind(SyntaxKind.NotEqualsExpression))))
                {
                    Hand(tree, generic.SpanStart, $"{old} is a values-only default now, not a unit: where its fields are read, call StandardUnit.DefaultOf<T>() (StandardHero, StandardItem) for the class that has them");
                }
            }

            // A default is values only now: report where it is used as a unit.
            private void DefaultUse(SyntaxTree tree, SemanticModel model, SimpleNameSyntax id)
            {
                var symbol = Sym(model, id);
                if (symbol is not IPropertySymbol property || property.ContainingAssembly is not { Name: "Moonwell" or "Moonwell.Objects" })
                {
                    return;
                }

                ExpressionSyntax value = id.Parent is MemberAccessExpressionSyntax access && access.Name == id ? access : id;
                switch (value.Parent)
                {
                    case MemberAccessExpressionSyntax member when member.Expression == value:
                        if (Sym(model, member) == null && !member.Name.Identifier.ValueText.StartsWith("Set", StringComparison.Ordinal))
                        {
                            Hand(tree, member.SpanStart, $"{Show(member)}: a default holds values only, it has no {member.Name.Identifier.ValueText}; read the live unit, or the class's own value through its Fields");
                        }

                        break;
                    case ArgumentSyntax or AssignmentExpressionSyntax or EqualsValueClauseSyntax or ReturnStatementSyntax:
                        if (TargetType(model, value) is { } target && model.GetTypeInfo(value).Type is { } given && !compilation.ClassifyConversion(given, target).Exists)
                        {
                            Hand(tree, value.SpanStart, $"{Show(value.Ancestors().FirstOrDefault(up => up is InvocationExpressionSyntax or ObjectCreationExpressionSyntax or AssignmentExpressionSyntax or VariableDeclaratorSyntax or ReturnStatementSyntax) ?? value)}: a default is values only, not a unit; pass the unit, or read the values");
                        }

                        break;
                }
            }

            private static bool IsDefaultName(ExpressionSyntax expression) =>
                expression is IdentifierNameSyntax { Identifier.ValueText: "Default" } or MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Default" };

            // The type a value is given to: the parameter an argument is for, what is assigned to, the declared type of a variable, the return type.
            private ITypeSymbol? TargetType(SemanticModel model, ExpressionSyntax value)
            {
                switch (value.Parent)
                {
                    case ArgumentSyntax { Parent: ArgumentListSyntax { Parent: var call } list } argument when call is InvocationExpressionSyntax or ObjectCreationExpressionSyntax:
                        var info = model.GetSymbolInfo(call);
                        var method = (info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) as IMethodSymbol;
                        var at = list.Arguments.IndexOf(argument);
                        return method != null && argument.NameColon == null && at < method.Parameters.Length ? method.Parameters[at].Type : null;
                    case AssignmentExpressionSyntax assignment when assignment.Right == value:
                        return model.GetTypeInfo(assignment.Left).Type;
                    case EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax declaration } } when !declaration.Type.IsVar:
                        return model.GetTypeInfo(declaration.Type).Type;
                    case ReturnStatementSyntax:
                        return value.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault() is { } enclosing ? model.GetDeclaredSymbol(enclosing)?.ReturnType : null;
                    default:
                        return null;
                }
            }

            // A method that sets declared fields of a parameter, called only from constructors with this (or from another such method with its
            // own parameter): it takes the fields type and is called with Default. Found as the largest set of parameters that all hold.
            private void Helpers()
            {
                var methods = new Dictionary<IMethodSymbol, (SyntaxTree Tree, MethodDeclarationSyntax Syntax)>(SymbolEqualityComparer.Default);
                foreach (var tree in compilation.SyntaxTrees)
                {
                    var model = Model(tree);
                    foreach (var method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m => m.ParameterList.Parameters.Count > 0 && (m.Body != null || m.ExpressionBody != null)))
                    {
                        if (model.GetDeclaredSymbol(method) is { } symbol)
                        {
                            methods[symbol.OriginalDefinition] = (tree, method);
                        }
                    }
                }

                if (methods.Count == 0)
                {
                    return;
                }

                var sites = Sites(methods.Values.Select(m => m.Syntax.Identifier.ValueText).ToHashSet(StringComparer.Ordinal));
                var all = new Dictionary<(IMethodSymbol, int), Param>();
                foreach (var (symbol, (tree, syntax)) in methods)
                {
                    var model = Model(tree);
                    for (var index = 0; index < syntax.ParameterList.Parameters.Count; index++)
                    {
                        var parameter = syntax.ParameterList.Parameters[index];
                        if (parameter.Type != null && model.GetDeclaredSymbol(parameter) is { } parameterSymbol && Of(parameterSymbol.Type) is { } fields)
                        {
                            all[(symbol, index)] = Describe(model, tree, symbol, syntax, parameter, index, parameterSymbol, fields, methods, sites.GetValueOrDefault(symbol) ?? new List<Site>());
                        }
                    }
                }

                var held = all.Values.Where(p => p.Why == null && (p.Writes > 0 || p.Forwards.Count > 0)).ToList();
                bool changed;
                do
                {
                    changed = false;
                    foreach (var p in held.ToList())
                    {
                        if (Fails(p, all, held) is { } why)
                        {
                            p.Why = why;
                            held.Remove(p);
                            changed = true;
                        }
                    }
                }
                while (changed);

                foreach (var p in all.Values.Where(p => p.Writes > 0 || held.Contains(p)))
                {
                    if (held.Contains(p))
                    {
                        Convert(p);
                    }
                    else
                    {
                        handed.Add(p.Symbol);
                        Hand(p.Tree, p.Syntax.SpanStart, $"{p.Method.Identifier.ValueText}({p.Syntax.ToString().Trim()}) sets declared fields of its argument: take {p.Symbol.Type.Name}.Fields and call it with Default; not done here because {p.Why ?? "it passes the parameter on to a method that cannot take it"}");
                    }
                }
            }

            private sealed class Param
            {
                public SyntaxTree Tree = null!;
                public MethodDeclarationSyntax Method = null!;
                public IMethodSymbol MethodSymbol = null!;
                public ParameterSyntax Syntax = null!;
                public int Index;
                public IParameterSymbol Symbol = null!;
                public FieldSet Fields = null!;
                public int Writes;
                public List<(IMethodSymbol Callee, int Index)> Forwards = new();
                public List<Site> Sites = new();
                public string? Why;
            }

            // Every use of a method's name, with the call it is the method of, if it is called.
            private Dictionary<IMethodSymbol, List<Site>> Sites(HashSet<string> names)
            {
                var sites = new Dictionary<IMethodSymbol, List<Site>>(SymbolEqualityComparer.Default);
                foreach (var tree in compilation.SyntaxTrees)
                {
                    var model = Model(tree);
                    foreach (var id in tree.GetRoot().DescendantNodes().OfType<SimpleNameSyntax>().Where(id => names.Contains(id.Identifier.ValueText)))
                    {
                        if (Sym(model, id) is not IMethodSymbol method)
                        {
                            continue;
                        }

                        var use = id.Parent is MemberAccessExpressionSyntax access && access.Name == id ? (ExpressionSyntax)access : id;
                        if (!sites.TryGetValue(method.OriginalDefinition, out var list))
                        {
                            sites[method.OriginalDefinition] = list = new List<Site>();
                        }

                        list.Add(new Site(tree, id, use.Parent is InvocationExpressionSyntax call && call.Expression == use ? call : null));
                    }
                }

                return sites;
            }

            private Param Describe(SemanticModel model, SyntaxTree tree, IMethodSymbol methodSymbol, MethodDeclarationSyntax method, ParameterSyntax parameter, int index, IParameterSymbol symbol, FieldSet fields, Dictionary<IMethodSymbol, (SyntaxTree Tree, MethodDeclarationSyntax Syntax)> methods, List<Site> sites)
            {
                var param = new Param { Tree = tree, Method = method, MethodSymbol = methodSymbol, Syntax = parameter, Index = index, Symbol = symbol, Fields = fields, Sites = sites };
                var body = (SyntaxNode?)method.Body ?? method.ExpressionBody!;
                var other = 0;
                foreach (var use in body.DescendantNodes().OfType<IdentifierNameSyntax>().Where(id => id.Identifier.ValueText == symbol.Name && SymbolEqualityComparer.Default.Equals(Sym(model, id), symbol)))
                {
                    if (use.Parent is MemberAccessExpressionSyntax access && access.Expression == use && (fields.Names.Contains(access.Name.Identifier.ValueText) || access.Name.Identifier.ValueText is "Set" or "Describe"))
                    {
                        param.Writes += IsMutated(access) ? 1 : 0;
                    }
                    else if (use.Parent is ArgumentSyntax { NameColon: null, Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax call } list } argument
                        && Sym(model, call) is IMethodSymbol callee && methods.ContainsKey(callee.OriginalDefinition))
                    {
                        param.Forwards.Add((callee.OriginalDefinition, list.Arguments.IndexOf(argument)));
                    }
                    else
                    {
                        other++;
                    }
                }

                if (!editable.Contains(tree))
                {
                    param.Why = "its file is not one that is changed";
                }
                else if (method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.VirtualKeyword) || modifier.IsKind(SyntaxKind.OverrideKeyword) || modifier.IsKind(SyntaxKind.AbstractKeyword) || modifier.IsKind(SyntaxKind.ThisKeyword))
                    || parameter.Modifiers.Count > 0 || parameter.Type is NullableTypeSyntax)
                {
                    param.Why = "it is virtual, an extension, or the parameter has a modifier or can be null";
                }
                else if (other > 0)
                {
                    param.Why = "it uses the parameter other than to reach a field";
                }

                return param;
            }

            private string? Fails(Param p, Dictionary<(IMethodSymbol, int), Param> all, List<Param> held)
            {
                foreach (var (callee, index) in p.Forwards)
                {
                    if (!all.TryGetValue((callee, index), out var target) || !held.Contains(target))
                    {
                        return $"it passes the parameter to {callee.Name}, which cannot take the fields type";
                    }
                }

                if (p.Sites.Count == 0)
                {
                    return "nothing calls it";
                }

                foreach (var site in p.Sites)
                {
                    var where = $"line {Line(site.Tree, site.Name.SpanStart)} of {Path.GetFileName(site.Tree.FilePath)}";
                    if (site.Call == null)
                    {
                        if (DelegateTypeArgument(site, p) == null)
                        {
                            return $"it is used as a method group, {where}";
                        }

                        continue;
                    }

                    var argument = Argument(site.Call, p.MethodSymbol, p.Index);
                    if (argument == null)
                    {
                        return $"{where} calls it without an argument for the parameter";
                    }

                    var model = Model(site.Tree);
                    if (argument.Expression is IdentifierNameSyntax forwarded && Sym(model, forwarded) is IParameterSymbol outer && all.Values.FirstOrDefault(other => SymbolEqualityComparer.Default.Equals(other.Symbol, outer)) is { } from)
                    {
                        if (!held.Contains(from))
                        {
                            return $"{where} calls it with a parameter of a method that cannot take the fields type";
                        }

                        if (from.Fields.Fields != null && p.Fields.Fields != null && !compilation.ClassifyConversion(from.Fields.Fields, p.Fields.Fields).IsImplicit)
                        {
                            return $"{where} calls it with {Show(argument.Expression)}, whose Fields are not a {p.Symbol.Type.Name}.Fields";
                        }

                        continue;
                    }

                    if (!editable.Contains(site.Tree))
                    {
                        return "a file that calls it is not changed";
                    }

                    if (argument.Expression is not ThisExpressionSyntax)
                    {
                        return $"{where} calls it with {Show(argument.Expression)}, not this";
                    }

                    var place = Locate(site.Call);
                    var caller = OwnFields(model, place);
                    if (!place.InConstructor || caller == null)
                    {
                        return $"{where} calls it outside a declared class's constructor";
                    }

                    if (caller.Fields != null && p.Fields.Fields != null && !compilation.ClassifyConversion(caller.Fields, p.Fields.Fields).IsImplicit)
                    {
                        return $"{where} calls it from a class whose Default is not a {p.Symbol.Type.Name}.Fields";
                    }
                }

                return null;
            }

            private void Convert(Param p)
            {
                converted.Add(p.Symbol);
                var old = Show(p.Syntax);
                Put(p.Tree, p.Syntax.Type!.Span.End, 0, ".Fields", new Change(p.Tree.FilePath, Line(p.Tree, p.Syntax.SpanStart), "helper parameter", old, old.Replace(p.Syntax.Type.ToString(), p.Syntax.Type + ".Fields")));
                foreach (var site in p.Sites)
                {
                    if (site.Call == null)
                    {
                        // The delegate that holds the helper takes the fields type too.
                        var type = DelegateTypeArgument(site, p)!;
                        Put(type.SyntaxTree, type.Span.End, 0, ".Fields", new Change(type.SyntaxTree.FilePath, Line(type.SyntaxTree, type.SpanStart), "delegate type", Show(type.Parent!), Show(type.Parent!).Replace(type.ToString(), type + ".Fields")));
                        continue;
                    }

                    var argument = Argument(site.Call!, p.MethodSymbol, p.Index)!;
                    if (argument.Expression is ThisExpressionSyntax)
                    {
                        Put(site.Tree, argument.Expression.SpanStart, argument.Expression.Span.Length, "Default", new Change(site.Tree.FilePath, Line(site.Tree, argument.SpanStart), "helper call", Show(site.Call!), Show(site.Call!).Replace("this", "Default")));
                    }
                }
            }

            // The type argument that stands for the parameter in the declared type of the field or variable a helper is assigned to as a delegate (Action<StandardUnit, int>).
            private TypeSyntax? DelegateTypeArgument(Site site, Param p)
            {
                ExpressionSyntax use = site.Name.Parent is MemberAccessExpressionSyntax access && access.Name == site.Name ? access : site.Name;
                if (use.Parent is not AssignmentExpressionSyntax { Left: var target } assignment || assignment.Right != use || !editable.Contains(site.Tree))
                {
                    return null;
                }

                var declaration = Sym(Model(site.Tree), target)?.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() as VariableDeclaratorSyntax;
                var type = (declaration?.Parent as VariableDeclarationSyntax)?.Type;
                type = type is NullableTypeSyntax nullable ? nullable.ElementType : type;
                var generic = type switch
                {
                    GenericNameSyntax name => name,
                    QualifiedNameSyntax { Right: GenericNameSyntax name } => name,
                    _ => null,
                };
                if (generic == null || p.Index >= generic.TypeArgumentList.Arguments.Count || !editable.Contains(generic.SyntaxTree))
                {
                    return null;
                }

                var argument = generic.TypeArgumentList.Arguments[p.Index];
                return argument.ToString() == p.Syntax.Type!.ToString() ? argument : null;
            }

            private static ArgumentSyntax? Argument(InvocationExpressionSyntax call, IMethodSymbol method, int index)
            {
                var name = method.Parameters[index].Name;
                var named = call.ArgumentList.Arguments.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText == name);
                if (named != null)
                {
                    return named;
                }

                return index < call.ArgumentList.Arguments.Count && call.ArgumentList.Arguments[index].NameColon == null ? call.ArgumentList.Arguments[index] : null;
            }
        }
    }
}
