using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Moonwell.Analyzers;

/// <summary>What the check of Moonwell's own code found, and how much it read.</summary>
internal sealed class OwnCodeReport
{
    /// <summary>Each place that may put the machines out of step, as "file:line: member: what it does".</summary>
    public List<string> Faults { get; } = new();

    /// <summary>The members a map may call inside a block whose code was checked: [LocalSafe], [MachineLocal] and what overrides or implements one.</summary>
    public int Members { get; set; }

    /// <summary>The instance constructors checked, implicit ones included.</summary>
    public int Constructors { get; set; }

    /// <summary>The classes whose static initializers and static constructor were checked.</summary>
    public int Statics { get; set; }

    /// <summary>The branches on a value of this machine's that were checked.</summary>
    public int Branches { get; set; }

    /// <summary>The seconds the members, constructors and static parts took, and the branches.</summary>
    public double MembersSeconds { get; set; }

    public double BranchesSeconds { get; set; }

    /// <summary>The members and branches left unchecked because they carry [InStep], with its reason.</summary>
    public List<string> Accepted { get; } = new();
}

public sealed partial class SyncAnalyzer
{
    /// <summary>
    /// Checks Moonwell's own code, given as one compilation of the source of every package a map references, for what a
    /// map's check takes on Moonwell's word. First, the code of each member a map may call inside Local.For (one marked
    /// [LocalSafe], on a property for the accessor the mark covers, or [MachineLocal], and what overrides or implements one),
    /// of each constructor a map may make objects with there (MapMakes) and of each class's static part (which runs where
    /// the class is first touched) is checked as code inside a block: it may not make a handle or change the game, change
    /// a field or collection every machine holds, or call a member of Moonwell's that does, which is followed into as a
    /// map's own member is. Second, a branch outside any block on a value that differs between machines (a [MachineLocal]
    /// member, or what gives one back, as the local player, the window, the camera, or a field given one or written inside
    /// a block) may not do any of that on one side: some machines would and the others would not. A member or field marked
    /// [InStep] is taken on the reason it gives. The patterns taken without a mark: a cache filled once (FillsOnce), a
    /// constructor's writes to the fields of objects (MakersOwn), a struct's or a changing collection's writes to itself
    /// (OwnObject), and code a test of Local.Depth keeps from running where it is read (Unreached).
    /// </summary>
    internal static OwnCodeReport CheckOwnCode(Compilation compilation) =>
        new Checker(compilation, ownCode: true).OwnCode(new Checker(compilation, ownCode: true, makers: true), new Checker(compilation, ownCode: true, outside: true));

    private sealed partial class Checker
    {
        /// <summary>Whether a member or field is marked [InStep]: itself, or a property for either accessor, or the accessor met.</summary>
        private bool InStep(ISymbol member, bool write)
        {
            if (inStep == null)
            {
                return false;
            }

            if (member is IPropertySymbol property)
            {
                return Has(property, inStep, false) || Has(write ? property.SetMethod : property.GetMethod, inStep, false);
            }

            return Has(member, inStep);
        }

        // The reason an [InStep] gives.
        private string Reason(ISymbol member)
        {
            var attribute = member.GetAttributes().Concat(member is IMethodSymbol { AssociatedSymbol: { } associated } ? associated.GetAttributes() : Enumerable.Empty<AttributeData>())
                .FirstOrDefault(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, inStep));
            return attribute?.ConstructorArguments.FirstOrDefault().Value as string ?? string.Empty;
        }

        /// <summary>Checks every member, constructor, static part and branch; makers checks the constructors and branches the branches, each with answers of its own.</summary>
        public OwnCodeReport OwnCode(Checker makers, Checker branches)
        {
            var report = new OwnCodeReport();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            foreach (var type in CodeTypes)
            {
                if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || !type.DeclaringSyntaxReferences.Any(reference => InLua(reference.SyntaxTree)))
                {
                    continue;
                }

                if (type.StaticConstructors.Any(c => !c.IsImplicitlyDeclared) || Initializers(type, true).Any())
                {
                    report.Statics++;
                    Add(report, type, Walked(walk => FollowStatics(type, walk))?.Through("static " + type.Name + "()"));
                }

                foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.IsAbstract || method.IsExtern || method.MethodKind == MethodKind.StaticConstructor)
                    {
                        continue;
                    }

                    var constructor = method.MethodKind == MethodKind.Constructor;
                    if (constructor ? !MapMakes(method) || (type.TypeKind == TypeKind.Struct && method.IsImplicitlyDeclared) : method.IsImplicitlyDeclared || !Covered(method))
                    {
                        continue;
                    }

                    if (InStep(method, false))
                    {
                        report.Accepted.Add(Display(method) + ": " + Reason(method));
                        continue;
                    }

                    if (constructor)
                    {
                        report.Constructors++;
                    }
                    else
                    {
                        report.Members++;
                    }

                    var checker = constructor ? makers : this;
                    Add(report, method, checker.Walked(walk => checker.Follow(method, walk))?.Through(Display(method)));
                }
            }

            report.MembersSeconds = clock.Elapsed.TotalSeconds;
            branches.Branches(report);
            report.BranchesSeconds = clock.Elapsed.TotalSeconds - report.MembersSeconds;
            return report;
        }

        /// <summary>
        /// Whether a file is code of a map's Lua: parsed with MOONWELL_LUA, as CSharp.lua parses it. The generated classes
        /// of Moonwell.Objects, which the build replaces with stubs there, are compiled without it, only for what names them.
        /// </summary>
        private static bool InLua(SyntaxTree tree) => tree.Options.PreprocessorSymbolNames.Contains("MOONWELL_LUA");

        /// <summary>The files whose code is read for what gives a delegate or a parameter its values: a map's all, and of Moonwell's own code those of the map's Lua.</summary>
        private IEnumerable<SyntaxTree> CodeTrees => ownCode ? compilation.SyntaxTrees.Where(InLua) : compilation.SyntaxTrees;

        /// <summary>The classes and interfaces of the code: a map's all, and of Moonwell's own code those declared in the map's Lua.</summary>
        private IEnumerable<INamedTypeSymbol> CodeTypes => ownCode
            ? Types(compilation.Assembly.GlobalNamespace).Where(type => type.DeclaringSyntaxReferences.Any(reference => InLua(reference.SyntaxTree)))
            : Types(compilation.Assembly.GlobalNamespace);

        /// <summary>
        /// A walk from one member, after which the answers it met that were not kept for every walk are kept where they
        /// cannot change: an answer cut short by a cycle can only miss what the node it was cut back to found, so once the
        /// walk found nothing, nothing it met could find anything, and a fault found is found wherever it is met. An answer
        /// that depends on where a variable it writes is declared is kept for no other walk.
        /// </summary>
        private Finding? Walked(System.Func<Walk, Finding?> follow)
        {
            var walk = new Walk(null);
            var found = follow(walk);
            foreach (var met in walk.Met)
            {
                if (!met.Value.Read && (found == null || met.Value.Found != null))
                {
                    followed[met.Key] = met.Value.Found;
                }
            }

            return found;
        }

        private void Add(OwnCodeReport report, ISymbol at, Finding? finding)
        {
            if (finding != null)
            {
                report.Faults.Add(Where(at) + ": " + finding.Path + " " + finding.What);
            }
        }

        // Where a member is declared, as "file:line".
        private static string Where(ISymbol symbol)
        {
            var location = symbol.Locations.FirstOrDefault(l => l.IsInSource);
            return location == null ? symbol.Name : Where(location);
        }

        private static string Where(Location location)
        {
            var span = location.GetLineSpan();
            return span.Path.Replace('\\', '/') + ":" + (span.StartLinePosition.Line + 1);
        }

        // A member as the report names it: Frame.Draggable.set for an accessor, Frame() for a constructor.
        private static string Display(ISymbol member) => member switch
        {
            IMethodSymbol { AssociatedSymbol: IPropertySymbol property } accessor =>
                property.ContainingType.Name + "." + (property.IsIndexer ? "this[]" : property.Name) + (SymbolEqualityComparer.Default.Equals(accessor, property.SetMethod) ? ".set" : ".get"),
            IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType.Name + "()",
            _ => Name(member),
        };

        /// <summary>
        /// Whether a map may call a method of Moonwell's own code inside a block, so its code is checked as a block's:
        /// [LocalSafe] as the mark covers it, [MachineLocal], or an override or implementation of such a member, which a
        /// call of that member runs.
        /// </summary>
        private bool Covered(IMethodSymbol method)
        {
            var write = method.AssociatedSymbol is IPropertySymbol property && SymbolEqualityComparer.Default.Equals(property.SetMethod, method);
            for (var at = method; at != null; at = at.OverriddenMethod)
            {
                if (IsLocalSafe(at, write) || Has(at, machineLocal))
                {
                    return true;
                }
            }

            var implemented = method.AssociatedSymbol is IPropertySymbol owner
                ? Implemented(owner).OfType<IPropertySymbol>().Select(p => write ? p.SetMethod : p.GetMethod).Where(a => a != null).Select(a => a!)
                : Implemented(method).OfType<IMethodSymbol>();
            return implemented.Any(face => IsLocalSafe(face, write) || Has(face, machineLocal));
        }

        /// <summary>
        /// Whether a map can make objects with a constructor, so a map's block may run it: public or protected, of a class a
        /// map sees. Moonwell's own code makes an object with any other only in code that is checked itself, which follows it.
        /// </summary>
        private bool MapMakes(IMethodSymbol constructor)
        {
            // One marked [ChangesState] a map's block may not run (Rejected).
            if (MakesState(constructor))
            {
                return false;
            }

            if (constructor.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
            {
                return false;
            }

            for (var type = constructor.ContainingType; type != null; type = type.ContainingType)
            {
                if (type.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Protected or Accessibility.ProtectedOrInternal))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether an instance method's writes to its own object are checked where it is called, not in it: a struct's (the
        /// caller's variable is what changes) and one of the collections the analyzer counts a changing call of as a write to
        /// what it is called on (OrderedMap, OrderedSet, the JSON nodes).
        /// </summary>
        private bool OwnObject(INamedTypeSymbol type) =>
            type.IsValueType || changingTypes.Any(changing => changing != null && SymbolEqualityComparer.Default.Equals(changing, type.OriginalDefinition));

        // ---- branches on a value of this machine's ----

        /// <summary>
        /// Reports each branch outside a block, in a member that is not checked as a block, on a value that differs between
        /// machines, one of whose sides does what code of one machine may not: an if and its else, or the code after an
        /// if that leaves (return, throw, break, continue), and the two values of a ?:.
        /// </summary>
        private void Branches(OwnCodeReport report)
        {
            foreach (var tree in compilation.SyntaxTrees.Where(InLua))
            {
                SemanticModel? model = null;
                foreach (var node in tree.GetRoot().DescendantNodes())
                {
                    if (node is not (IfStatementSyntax or ConditionalExpressionSyntax))
                    {
                        continue;
                    }

                    model ??= compilation.GetSemanticModel(tree);
                    var declaration = node.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault();
                    if (declaration == null || model.GetDeclaredSymbol(declaration) is not { } container || Checked(container, declaration, node, model))
                    {
                        continue;
                    }

                    var condition = node is IfStatementSyntax ifs ? ifs.Condition : ((ConditionalExpressionSyntax)node).Condition;
                    if (model.GetOperation(condition) is not { } read || IsLocal(condition, model, localParameters.Value, null)
                        || LocalRead(read, new HashSet<ISymbol>(SymbolEqualityComparer.Default)) is not { } local)
                    {
                        continue;
                    }

                    report.Branches++;
                    if (InStep(container, false))
                    {
                        report.Accepted.Add(Display(container) + " (branch at " + Where(node.GetLocation()) + "): " + Reason(container));
                        continue;
                    }

                    foreach (var side in Sides(node))
                    {
                        var walk = new Walk(declaration) { Fresh = container is IMethodSymbol { MethodKind: MethodKind.Constructor } };
                        if (FollowSide(side, model, walk) is { } finding)
                        {
                            report.Faults.Add(Where(node.GetLocation()) + ": " + Display(container) + " branches on " + local + ", read on this machine, and one side: "
                                + finding.Path + " " + finding.What);
                            break;
                        }
                    }
                }
            }
        }

        // Whether code is in a member checked as a block already: a constructor a map may make objects with, a static part, or a member a map may call inside a block.
        private bool Checked(ISymbol container, MemberDeclarationSyntax declaration, SyntaxNode node, SemanticModel model)
        {
            if (declaration is FieldDeclarationSyntax or PropertyDeclarationSyntax { ExpressionBody: null } && node.Ancestors().Any(a => a is EqualsValueClauseSyntax))
            {
                return true;
            }

            if (declaration is PropertyDeclarationSyntax or IndexerDeclarationSyntax && node.Ancestors().OfType<AccessorDeclarationSyntax>().FirstOrDefault() is { } accessor)
            {
                container = model.GetDeclaredSymbol(accessor) ?? container;
            }
            else if (container is IPropertySymbol { GetMethod: { } getter })
            {
                container = getter;
            }

            return container is IMethodSymbol method
                && (method.MethodKind == MethodKind.StaticConstructor || (method.MethodKind == MethodKind.Constructor ? MapMakes(method) : Covered(method)));
        }

        /// <summary>The code on each side of a branch: an if's statement and its else, or what follows an if that leaves; a ?:'s two values.</summary>
        private static IEnumerable<IReadOnlyList<SyntaxNode>> Sides(SyntaxNode branch)
        {
            if (branch is ConditionalExpressionSyntax choice)
            {
                yield return new[] { choice.WhenTrue };
                yield return new[] { choice.WhenFalse };
                yield break;
            }

            var ifs = (IfStatementSyntax)branch;
            yield return new[] { ifs.Statement };
            if (ifs.Else != null)
            {
                yield return new[] { ifs.Else.Statement };
            }
            else if (Leaves(ifs.Statement) && ifs.Parent is BlockSyntax block)
            {
                yield return block.Statements.SkipWhile(s => s != ifs).Skip(1).ToList();
            }
        }

        // Whether a statement always leaves the code after it: it ends in return, throw, break or continue.
        private static bool Leaves(StatementSyntax statement) => statement switch
        {
            ReturnStatementSyntax or ThrowStatementSyntax or BreakStatementSyntax or ContinueStatementSyntax => true,
            BlockSyntax block => block.Statements.LastOrDefault() is { } last && Leaves(last),
            _ => false,
        };

        // What the code of one side reaches that code of one machine may not do; the walk holds the member around it, whose locals are its own.
        private Finding? FollowSide(IReadOnlyList<SyntaxNode> side, SemanticModel model, Walk walk)
        {
            foreach (var syntax in side)
            {
                if (model.GetOperation(syntax) is not { } code)
                {
                    continue;
                }

                var outside = Unreached(code, inBlock: false);
                foreach (var inner in code.DescendantsAndSelf())
                {
                    if (!InNameOf(inner) && !outside.Any(span => span.Contains(inner.Syntax.Span)) && (Written(inner, walk) ?? Reaches(inner, walk) ?? Given(inner, walk)) is { } found)
                    {
                        return found;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// The code in a body that cannot run where it is read: inside a block (inBlock) or outside every block. Moonwell's
        /// getters keep a last value only outside a block, and its searches make and install nothing inside one, by a test
        /// of Local.Depth, which counts the Local.For actions running on this machine: above 0 inside a block, 0 outside on
        /// every machine. An if or ?: on it leaves out its other side, and an if that leaves (return, throw) the code after it.
        /// In code that runs on an object made in the code read (fresh), the object has not ended either.
        /// </summary>
        private List<Microsoft.CodeAnalysis.Text.TextSpan> Unreached(IOperation body, bool inBlock, bool fresh = false)
        {
            var spans = new List<Microsoft.CodeAnalysis.Text.TextSpan>();
            foreach (var choice in body.DescendantsAndSelf().OfType<IConditionalOperation>())
            {
                if (Known(choice.Condition, inBlock, fresh) is not { } holds)
                {
                    continue;
                }

                if (!holds)
                {
                    spans.Add(choice.WhenTrue.Syntax.Span);
                }
                else if (choice.WhenFalse != null)
                {
                    spans.Add(choice.WhenFalse.Syntax.Span);
                }
                else if (choice.Syntax is IfStatementSyntax { Parent: BlockSyntax block } ifs && Leaves(ifs.Statement))
                {
                    spans.AddRange(block.Statements.SkipWhile(s => s != ifs).Skip(1).Select(s => s.Span));
                }
            }

            return spans;
        }

        /// <summary>
        /// What a condition gives inside a block (inBlock) or outside every block, when that is known from its tests of
        /// Local.Depth against 0, and, on an object made in the code read (fresh), of whether it has ended (HasEnded, ending,
        /// childrenEnded: false), joined with !, &amp;&amp; and ||; null when it is not known.
        /// </summary>
        private bool? Known(IOperation condition, bool inBlock, bool fresh = false)
        {
            switch (Unwrap(condition))
            {
                case IMemberReferenceOperation { Member.Name: "HasEnded" or "ending" or "childrenEnded", Instance: IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance } } ended
                    when fresh && (IsNamed(ended.Member.ContainingType, "Moonwell.Scoped") || IsNamed(ended.Member.ContainingType, "Moonwell.Scope")):
                    return false;
                case IUnaryOperation { OperatorKind: UnaryOperatorKind.Not, Operand: var operand }:
                    return Known(operand, inBlock, fresh) is { } inner ? !inner : null;
                case IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalOr } either:
                    var (a, b) = (Known(either.LeftOperand, inBlock, fresh), Known(either.RightOperand, inBlock, fresh));
                    return a == true || b == true ? true : a == false && b == false ? false : null;
                case IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalAnd } both:
                    var (c, d) = (Known(both.LeftOperand, inBlock, fresh), Known(both.RightOperand, inBlock, fresh));
                    return c == false || d == false ? false : c == true && d == true ? true : null;
                case IBinaryOperation { LeftOperand: var left, RightOperand: var right } test:
                    var depth = Unwrap(left) is IFieldReferenceOperation { Field: { Name: "Depth" } field }
                        && SymbolEqualityComparer.Default.Equals(field.ContainingType?.OriginalDefinition, compilation.GetTypeByMetadataName("Moonwell.Local"));
                    if (!depth || Unwrap(right).ConstantValue is not { HasValue: true, Value: 0 })
                    {
                        return null;
                    }

                    // Above 0 inside a block, 0 outside every block.
                    return test.OperatorKind switch
                    {
                        BinaryOperatorKind.NotEquals or BinaryOperatorKind.GreaterThan => inBlock,
                        BinaryOperatorKind.Equals or BinaryOperatorKind.LessThanOrEqual => !inBlock,
                        _ => null,
                    };
                default:
                    return null;
            }
        }

        /// <summary>
        /// Whether a write in a constructor a map may run in a block is one to what it makes: a field of an object, of the
        /// one made or of the frames and parts it makes and sets up through Moonwell's helpers. shortcut: an object given
        /// to the constructor and changed by it is not told from one it made; revisit if a constructor is found changing one.
        /// </summary>
        private bool MakersOwn(Finding found) =>
            makers && found.Changed is IFieldSymbol { IsStatic: false } or IPropertySymbol { IsStatic: false };

        /// <summary>
        /// Whether a write fills a cache once: a field given its value by ??=, or a field or one of its items written under
        /// a test that it is empty there (== null, is null, !TryGetValue, !ContainsKey), with a value that is the same on
        /// every machine. A machine that fills it in a block only fills it earlier than the others, which fill it at their
        /// first read with the same value; what makes the value is still followed.
        /// </summary>
        private bool FillsOnce(IOperation target, Finding found)
        {
            if (found.Changed is not { } storage)
            {
                return false;
            }

            var seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            if (target.Parent is ICoalesceAssignmentOperation coalesce && coalesce.Target == target)
            {
                return Is(target, storage) && LocalRead(coalesce.Value, seen) == null;
            }

            var value = target.Parent is ISimpleAssignmentOperation assignment && assignment.Target == target ? assignment.Value : null;
            var model = target.SemanticModel!;
            for (var node = target.Syntax; node != null && node is not MemberDeclarationSyntax; node = node.Parent)
            {
                if (node.Parent is IfStatementSyntax ifs && ifs.Statement == node && model.GetOperation(ifs.Condition) is { } condition && Empty(condition, storage))
                {
                    return value == null || LocalRead(value, seen) == null;
                }
            }

            return false;
        }

        // Whether a condition holds when a field, or the key it looks up in one, is empty.
        private bool Empty(IOperation condition, ISymbol storage) => Unwrap(condition) switch
        {
            IBinaryOperation { OperatorKind: BinaryOperatorKind.ConditionalOr } either => Empty(either.LeftOperand, storage) || Empty(either.RightOperand, storage),
            IBinaryOperation { OperatorKind: BinaryOperatorKind.Equals } test =>
                (Is(test.LeftOperand, storage) && Unwrap(test.RightOperand).ConstantValue is { HasValue: true, Value: null })
                || (Is(test.RightOperand, storage) && Unwrap(test.LeftOperand).ConstantValue is { HasValue: true, Value: null }),
            IIsPatternOperation { Pattern: IConstantPatternOperation { Value.ConstantValue: { HasValue: true, Value: null } } } test => Is(test.Value, storage),
            IUnaryOperation { OperatorKind: UnaryOperatorKind.Not, Operand: var operand } => Unwrap(operand) is IInvocationOperation { TargetMethod.Name: "TryGetValue" or "ContainsKey", Instance: { } held } && Is(held, storage),
            _ => false,
        };

        // Whether an operation reads a field or property, as itself or one of its items.
        private static bool Is(IOperation operation, ISymbol storage)
        {
            var at = Unwrap(operation);
            if (at is IPropertyReferenceOperation { Property.IsIndexer: true, Instance: { } indexed })
            {
                at = Unwrap(indexed);
            }

            return at is IMemberReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Member.OriginalDefinition, storage.OriginalDefinition);
        }

        /// <summary>
        /// The first value in code, read outside a block, that may differ between machines, as the code names it: a
        /// [MachineLocal] member or field (a unit's declared name on a default object aside); a member of Moonwell's own
        /// code that gives one back; a field or auto-property given such a value, or written inside a block; a local given
        /// such a value. Null when it reads none.
        /// </summary>
        private string? LocalRead(IOperation code, HashSet<ISymbol> seen)
        {
            var local = code switch
            {
                IInvocationOperation call => LocalValue(call.TargetMethod, seen),
                // A unit's declared name, read on its type's default object, is the same on every machine (DeclaredName).
                IPropertyReferenceOperation property when !IsWritten(property) => !DeclaredName(property, property.Property, false) && LocalValue(property.Property, seen),
                IFieldReferenceOperation field when !IsWritten(field) => LocalValue(field.Field, seen),
                ILocalReferenceOperation variable when !IsWritten(variable) => LocalVariable(variable.Local, seen),
                _ => false,
            };
            if (local && !IsLocal(code.Syntax, code.SemanticModel!, localParameters.Value, null))
            {
                return code.Syntax.ToString();
            }

            // A lambda's code runs later, and what a call of Moonwell's or a native gives back is told by its own code (a
            // model path of one machine's given to the native that makes an effect gives the same effect on every machine);
            // a library's, as Math.Max, gives back what it is given.
            if (code is IAnonymousFunctionOperation or ILocalFunctionOperation)
            {
                return null;
            }

            var opaque = code is IInvocationOperation { TargetMethod: var target } && (IsMap(target) || IsNative(target))
                || code is IObjectCreationOperation;
            foreach (var child in code.ChildOperations)
            {
                if (opaque && child is IArgumentOperation)
                {
                    continue;
                }

                if (LocalRead(child, seen) is { } read)
                {
                    return read;
                }
            }

            return null;
        }

        /// <summary>
        /// Whether each member, field and local met may hold a value that differs between machines. shortcut: one met again
        /// while it is being answered adds nothing, and what was answered meanwhile is kept, so in a loop of members that read
        /// each other the answer may depend on where it was entered. Revisit if a branch is seen missed through such a loop.
        /// </summary>
        private readonly Dictionary<ISymbol, bool> localValues = new(SymbolEqualityComparer.Default);

        // Whether a member's value may differ between machines; a member met again while it is being answered adds nothing.
        private bool LocalValue(ISymbol member, HashSet<ISymbol> seen)
        {
            member = member.OriginalDefinition;
            if (IsMachineLocal(member, false))
            {
                return true;
            }

            if (!IsMap(member) || InStep(member, false))
            {
                return false;
            }

            if (localValues.TryGetValue(member, out var known))
            {
                return known;
            }

            if (!seen.Add(member))
            {
                return false;
            }

            var answer = member switch
            {
                IFieldSymbol field => StoredLocal(field, seen),
                IPropertySymbol property when IsAuto(property) => StoredLocal(property, seen),
                IPropertySymbol { GetMethod: { } getter } => ReturnsLocal(getter, seen),
                IMethodSymbol method => ReturnsLocal(method, seen),
                _ => false,
            };
            seen.Remove(member);
            localValues[member] = answer;
            return answer;
        }

        /// <summary>
        /// Whether what a method gives back may differ between machines: a value it returns is or reads such a value, or
        /// a return is under an if, ?: or loop whose condition does (a search that returns the cinematic shown here), or an
        /// override's or implementation's does.
        /// </summary>
        private bool ReturnsLocal(IMethodSymbol method, HashSet<ISymbol> seen)
        {
            if (method.ReturnsVoid)
            {
                return false;
            }

            foreach (var returned in Returned(method))
            {
                if (LocalRead(returned, seen) != null)
                {
                    return true;
                }

                for (var up = returned.Parent; up != null && up is not (IMethodBodyOperation or IBlockOperation { Parent: null }); up = up.Parent)
                {
                    var condition = up switch
                    {
                        IConditionalOperation choice => choice.Condition,
                        IWhileLoopOperation loop => loop.Condition,
                        IForLoopOperation loop => loop.Condition,
                        _ => null,
                    };
                    if (condition != null && LocalRead(condition, seen) != null)
                    {
                        return true;
                    }
                }
            }

            return Overriders(method, new Reach(method, false, null, true)).Any(runs => LocalValue(runs, seen));
        }

        // Whether a local may hold a value that differs between machines: one it is given in its body is such a value.
        private bool LocalVariable(ILocalSymbol local, HashSet<ISymbol> seen)
        {
            if (localValues.TryGetValue(local, out var known))
            {
                return known;
            }

            if (!seen.Add(local))
            {
                return false;
            }

            try
            {
                return localValues[local] = local.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).Any(declared =>
                {
                    var model = compilation.GetSemanticModel(declared.SyntaxTree);
                    if (declared is VariableDeclaratorSyntax { Initializer.Value: { } initial } && model.GetOperation(initial) is { } value && LocalRead(value, seen) != null)
                    {
                        return true;
                    }

                    return BodyOf(declared) is { } body && body.DescendantNodes().OfType<AssignmentExpressionSyntax>().Any(assignment =>
                        SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(assignment.Left).Symbol, local)
                        && model.GetOperation(assignment.Right) is { } given && LocalRead(given, seen) != null);
                });
            }
            finally
            {
                seen.Remove(local);
            }
        }

        // Whether a field or auto-property may hold a value that differs between machines: given one, or written in code of one machine.
        private bool StoredLocal(ISymbol storage, HashSet<ISymbol> seen)
        {
            foreach (var (written, value, model) in Writes(storage))
            {
                // shortcut: a write in a member a map may call inside a block is left to the check of that member, which
                // reports it or takes it on [InStep]'s reason; counting each such field as one machine's here made most
                // fields of the runtime so. A field an [InStep] reason says only one machine's code reads may still decide
                // a branch unseen. Revisit if such a branch turns up.
                if (IsLocal(written, model, localParameters.Value, null))
                {
                    return true;
                }

                if (value != null && model.GetOperation(value) is { } given && LocalRead(given, seen) is { } read)
                {
                    return true;
                }
            }

            return false;
        }

        private Dictionary<ISymbol, List<(SyntaxNode Written, SyntaxNode? Value, SemanticModel Model)>>? writes;

        /// <summary>The writes of each field and auto-property of the code: an assignment of any kind and an increment, with the value an assignment gives.</summary>
        private List<(SyntaxNode Written, SyntaxNode? Value, SemanticModel Model)> Writes(ISymbol storage)
        {
            if (writes == null)
            {
                writes = new(SymbolEqualityComparer.Default);
                var names = new HashSet<string>(CodeTypes.SelectMany(t => t.GetMembers())
                    .Where(m => m is IFieldSymbol { IsConst: false, IsImplicitlyDeclared: false } || (m is IPropertySymbol p && IsAuto(p)))
                    .Select(m => m.Name));
                foreach (var tree in compilation.SyntaxTrees.Where(InLua))
                {
                    SemanticModel? model = null;
                    foreach (var node in tree.GetRoot().DescendantNodes())
                    {
                        var (target, value) = node switch
                        {
                            AssignmentExpressionSyntax assignment => (assignment.Left, (SyntaxNode?)assignment.Right),
                            PrefixUnaryExpressionSyntax { RawKind: (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.PreIncrementExpression or (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.PreDecrementExpression } prefix => (prefix.Operand, null),
                            PostfixUnaryExpressionSyntax { RawKind: (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.PostIncrementExpression or (int)Microsoft.CodeAnalysis.CSharp.SyntaxKind.PostDecrementExpression } postfix => (postfix.Operand, null),
                            _ => ((ExpressionSyntax?)null, null),
                        };
                        var name = target switch
                        {
                            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
                            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
                            MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
                            _ => null,
                        };
                        if (name == null || !names.Contains(name))
                        {
                            continue;
                        }

                        model ??= compilation.GetSemanticModel(tree);
                        if (model.GetSymbolInfo(target!).Symbol?.OriginalDefinition is { } member && member is IFieldSymbol or IPropertySymbol)
                        {
                            if (!writes.TryGetValue(member, out var list))
                            {
                                writes[member] = list = new();
                            }

                            list.Add((node, value, model));
                        }
                    }
                }
            }

            return writes.TryGetValue(storage.OriginalDefinition, out var found) ? found : new();
        }
    }
}
