using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace Moonwell.Analyzers;

/// <summary>
/// How the sync analyzer follows what code inside Local.For reaches: map methods and their overrides, the parts of a class
/// that run when it is made or first touched, operators, a using's Dispose, a foreach's enumerator, and the delegates
/// given to Local.For, to a parameter that ends there, or kept in a variable, field or event.
/// </summary>
public sealed partial class SyncAnalyzer
{
    /// <summary>Why a call may not run on one machine: the path from the call to what it reaches, and what that does.</summary>
    private sealed class Finding
    {
        public Finding(string path, string what, bool unseen = false, string? written = null, string? fix = null, ISymbol? changed = null)
        {
            Changed = changed;
            Path = path;
            What = what;
            Unseen = unseen;
            Written = written;
            Fix = fix ?? (unseen ? "write the lambda in place or call a method of the map" : null);
        }

        public string Path { get; }

        public string What { get; }

        /// <summary>Whether the code reached is code the analyzer cannot follow, which is MW0039 and not MW0001.</summary>
        public bool Unseen { get; }

        /// <summary>The shared value the code changes, which is MW0048 and not MW0001; null for any other finding.</summary>
        public string? Written { get; }

        /// <summary>What to do about a shared value changed, or about code the analyzer cannot follow.</summary>
        public string? Fix { get; }

        /// <summary>The shared value changed, for MW0048; null for any other finding.</summary>
        public ISymbol? Changed { get; }

        /// <summary>The name the path starts with: what the reported code calls.</summary>
        public string Name => Path.Split(new[] { " > " }, 2, System.StringSplitOptions.None)[0];

        public Finding Through(string name) => new(name + " > " + Path, What, Unseen, Written, Fix, Changed);

        public string Message(string name)
        {
            var subject = Written ?? name;
            return Path == subject ? $"'{subject}' {What}" : $"'{subject}' {What} (through {Path})";
        }
    }

    /// <summary>A member an operation calls or touches: whether it is written, the type of what it is called on, and whether the call is virtual.</summary>
    private readonly struct Reach
    {
        public Reach(ISymbol member, bool write = false, ITypeSymbol? receiver = null, bool isVirtual = false, bool onThis = false, IOperation? instance = null, IInvocationOperation? call = null)
        {
            Member = member;
            Write = write;
            Receiver = receiver;
            IsVirtual = isVirtual;
            OnThis = onThis;
            Instance = instance;
            Call = call;
        }

        /// <summary>Whether the member is called on the object whose code calls it (this, said or not).</summary>
        public bool OnThis { get; }

        /// <summary>What the member is called on; null for a static one or one not called on anything.</summary>
        public IOperation? Instance { get; }

        /// <summary>The call, for what its arguments are.</summary>
        public IInvocationOperation? Call { get; }

        public ISymbol? Member { get; }

        public bool Write { get; }

        public ITypeSymbol? Receiver { get; }

        public bool IsVirtual { get; }
    }

    /// <summary>
    /// The nodes being followed now, each with its depth, the lowest depth a cycle was cut back to, and the lowest depth
    /// whose code told whether a variable is declared in the code being read.
    /// </summary>
    private sealed class Walk
    {
        public Walk(SyntaxNode? block)
        {
            if (block != null)
            {
                Code.Add((block, -1));
            }
        }

        public Dictionary<object, int> Depths { get; } = new(new NodeComparer());

        public int Low { get; set; } = int.MaxValue;

        public int Read { get; set; } = int.MaxValue;

        /// <summary>
        /// In Moonwell's own code, whether the code being read runs on an object made in it: a constructor's, its class's
        /// field initializers', or a method's called on this from one of those; or on an object whose changes are checked
        /// where it is called (OwnObject). Writing that object's own fields there changes nothing another machine holds.
        /// </summary>
        public bool Fresh { get; set; }

        /// <summary>In Moonwell's own code, the parameters of the code being read that were given an object made in the code that called it (Made.Parameters).</summary>
        public int FreshParameters { get; set; }

        /// <summary>
        /// In Moonwell's own code, the answers of the nodes followed in this walk that could not be kept for every walk, each
        /// with whether it depends on where a variable it writes is declared.
        /// </summary>
        public Dictionary<object, (Finding? Found, bool Read)> Met { get; } = new(new NodeComparer());

        /// <summary>The code of one machine being read, with the depth of the node it is the code of: the block the walk began in (-1), then the code of each node followed.</summary>
        public List<(SyntaxNode Syntax, int Depth)> Code { get; } = new();

        /// <summary>Whether the code being read is a stat's formula, which a walk decides once (IsFormulaWalk); null until then.</summary>
        public bool? Formula { get; set; }
    }

    /// <summary>A part of a class that is followed as one: its static initializers and constructor.</summary>
    private sealed class Part
    {
        public Part(INamedTypeSymbol type)
        {
            Type = type;
        }

        public INamedTypeSymbol Type { get; }

        public override bool Equals(object? other) => other is Part part && SymbolEqualityComparer.Default.Equals(part.Type, Type);

        public override int GetHashCode() => SymbolEqualityComparer.Default.GetHashCode(Type);
    }

    /// <summary>A class's instance field and property initializers, followed as one: what a [MachineLocal] constructor runs besides its body.</summary>
    private sealed class Fields
    {
        public Fields(INamedTypeSymbol type)
        {
            Type = type;
        }

        public INamedTypeSymbol Type { get; }

        public override bool Equals(object? other) => other is Fields fields && SymbolEqualityComparer.Default.Equals(fields.Type, Type);

        public override int GetHashCode() => SymbolEqualityComparer.Default.GetHashCode(Type) + 2;
    }

    /// <summary>
    /// A method of Moonwell's own code called on an object made in the code that calls it, or given one as an argument,
    /// followed apart from the same method called on any other.
    /// </summary>
    private sealed class Made
    {
        public Made(IMethodSymbol method, bool onMade, int parameters)
        {
            Method = method;
            OnMade = onMade;
            Parameters = parameters;
        }

        public IMethodSymbol Method { get; }

        /// <summary>Whether it is called on an object made in the code that calls it.</summary>
        public bool OnMade { get; }

        /// <summary>The parameters given an object made in the code that calls it, a bit for each by its place (the first 31).</summary>
        public int Parameters { get; }

        public override bool Equals(object? other) =>
            other is Made made && made.OnMade == OnMade && made.Parameters == Parameters && SymbolEqualityComparer.Default.Equals(made.Method, Method);

        public override int GetHashCode() => SymbolEqualityComparer.Default.GetHashCode(Method) + 3 + Parameters * 31 + (OnMade ? 1 : 0);
    }

    /// <summary>The values given to a delegate variable, field, property or event, followed as one.</summary>
    private sealed class Values
    {
        public Values(ISymbol slot)
        {
            Slot = slot;
        }

        public ISymbol Slot { get; }

        public override bool Equals(object? other) => other is Values values && SymbolEqualityComparer.Default.Equals(values.Slot, Slot);

        public override int GetHashCode() => SymbolEqualityComparer.Default.GetHashCode(Slot) + 1;
    }

    /// <summary>Compares followed nodes: symbols as Roslyn compares them, anything else by its own equality.</summary>
    private sealed class NodeComparer : IEqualityComparer<object>
    {
        public new bool Equals(object? x, object? y) =>
            x is ISymbol a && y is ISymbol b ? SymbolEqualityComparer.Default.Equals(a, b) : object.Equals(x, y);

        public int GetHashCode(object node) => node is ISymbol symbol ? SymbolEqualityComparer.Default.GetHashCode(symbol) : node.GetHashCode();
    }

    private sealed partial class Checker
    {
        private const string Unfollowed = "runs code the analyzer cannot follow";

        /// <summary>
        /// The members an operation calls or touches: the one it names, and those it calls without naming them (an
        /// operator, a user-defined conversion, a using's Dispose, a foreach's enumerator, a Deconstruct). A compound assignment or an
        /// increment of a property reads it and writes it.
        /// </summary>
        private IEnumerable<Reach> Targets(IOperation operation)
        {
            switch (operation)
            {
                case IInvocationOperation invocation:
                    yield return new Reach(invocation.TargetMethod, false, invocation.Instance?.Type, invocation.IsVirtual, IsThis(invocation.Instance), invocation.Instance, invocation);
                    break;
                case IPropertyReferenceOperation property:
                    var virtualProperty = property.Instance is not null and not IInstanceReferenceOperation { Syntax: BaseExpressionSyntax };
                    var onThis = IsThis(property.Instance);
                    yield return new Reach(property.Property, IsWritten(property), property.Instance?.Type, virtualProperty, onThis, property.Instance);
                    if (property.Parent is ICompoundAssignmentOperation or IIncrementOrDecrementOperation or ICoalesceAssignmentOperation)
                    {
                        yield return new Reach(property.Property, false, property.Instance?.Type, virtualProperty, onThis, property.Instance);
                    }

                    break;
                case IFieldReferenceOperation field:
                    yield return new Reach(field.Field, IsWritten(field));
                    break;
                case IImplicitIndexerReferenceOperation { IndexerSymbol: IPropertySymbol indexer } fromEnd:
                    // bag[^1] runs the indexer with the index from the end.
                    yield return new Reach(indexer, IsWritten(fromEnd), fromEnd.Instance.Type, true);
                    break;
                case ICollectionExpressionOperation { Type: INamedTypeSymbol made } expression:
                    // Bag b = [1] makes the bag and adds each item with its Add.
                    if (expression.ConstructMethod is { } construct)
                    {
                        yield return new Reach(construct);
                    }

                    for (var at = made; at != null && expression.Elements.Length > 0; at = at.BaseType)
                    {
                        foreach (var add in at.GetMembers("Add").OfType<IMethodSymbol>())
                        {
                            yield return new Reach(add, false, made, true);
                        }
                    }

                    break;
                case IMethodReferenceOperation reference:
                    yield return new Reach(reference.Method, false, reference.Instance?.Type, reference.IsVirtual);
                    break;
                case IObjectCreationOperation { Constructor: { } constructor }:
                    yield return new Reach(constructor);
                    break;
                case IBinaryOperation { OperatorMethod: { } binary }:
                    yield return new Reach(binary);
                    break;
                case IUnaryOperation { OperatorMethod: { } unary }:
                    yield return new Reach(unary);
                    break;
                case ICompoundAssignmentOperation { OperatorMethod: { } compound }:
                    yield return new Reach(compound);
                    break;
                case IIncrementOrDecrementOperation { OperatorMethod: { } increment }:
                    yield return new Reach(increment);
                    break;
                case IConversionOperation { OperatorMethod: { } conversion }:
                    yield return new Reach(conversion);
                    break;
                case IUsingOperation usingBlock:
                    foreach (var dispose in Disposes(usingBlock.Resources))
                    {
                        yield return dispose;
                    }

                    break;
                case IUsingDeclarationOperation usingDeclaration:
                    foreach (var dispose in Disposes(usingDeclaration.DeclarationGroup))
                    {
                        yield return dispose;
                    }

                    break;
                case IDeconstructionAssignmentOperation { Syntax: AssignmentExpressionSyntax assignment } deconstruction:
                    foreach (var deconstruct in Deconstructs(deconstruction.SemanticModel!.GetDeconstructionInfo(assignment)))
                    {
                        yield return deconstruct;
                    }

                    break;
                case IRecursivePatternOperation { DeconstructSymbol: IMethodSymbol deconstructs } pattern:
                    yield return new Reach(deconstructs, false, pattern.MatchedType, true);
                    break;
                case IForEachLoopOperation { Syntax: CommonForEachStatementSyntax syntax } loop:
                    if (syntax is ForEachVariableStatementSyntax variables)
                    {
                        foreach (var deconstruct in Deconstructs(loop.SemanticModel!.GetDeconstructionInfo(variables)))
                        {
                            yield return deconstruct;
                        }
                    }

                    var info = loop.SemanticModel!.GetForEachStatementInfo(syntax);
                    var collection = Unwrap(loop.Collection).Type;
                    var getEnumerator = info.GetEnumeratorMethod;
                    // The enumerator is the map's only when a GetEnumerator of the map's may run: a List's never runs the map's MoveNext.
                    var mapEnumerator = getEnumerator == null || IsMap(getEnumerator) || Overriders(getEnumerator, new Reach(getEnumerator, false, collection, true)).Any();
                    foreach (var method in new[] { getEnumerator, info.MoveNextMethod, info.CurrentProperty?.GetMethod, info.DisposeMethod })
                    {
                        if (method != null)
                        {
                            var isGetEnumerator = SymbolEqualityComparer.Default.Equals(method, getEnumerator);
                            yield return new Reach(method, false, isGetEnumerator ? collection : null, isGetEnumerator || mapEnumerator);
                        }
                    }

                    break;
            }
        }

        // Whether what a member is called on is the object whose code calls it: this, said or not, or base.
        private static bool IsThis(IOperation? instance) =>
            instance is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance };

        private static bool IsWritten(IOperation operation) => operation.Parent switch
        {
            IAssignmentOperation assignment => assignment.Target == operation,
            IIncrementOrDecrementOperation => true,
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } => true,
            ITupleOperation tuple => IsDeconstructed(tuple),
            _ => false,
        };

        // Whether a tuple is what a deconstruction assigns to, and not a value.
        private static bool IsDeconstructed(ITupleOperation tuple)
        {
            IOperation up = tuple;
            while (up.Parent is ITupleOperation)
            {
                up = up.Parent;
            }

            return up.Parent is IDeconstructionAssignmentOperation assignment && assignment.Target == up;
        }

        /// <summary>The Deconstruct methods a deconstruction calls, at any depth of tuples.</summary>
        private static IEnumerable<Reach> Deconstructs(DeconstructionInfo info)
        {
            if (info.Method != null)
            {
                yield return new Reach(info.Method, false, null, true);
            }

            foreach (var nested in info.Nested)
            {
                foreach (var reach in Deconstructs(nested))
                {
                    yield return reach;
                }
            }
        }

        /// <summary>The Dispose a using calls for each of its resources.</summary>
        private IEnumerable<Reach> Disposes(IOperation resources)
        {
            IEnumerable<ITypeSymbol?> types = resources is IVariableDeclarationGroupOperation group
                ? group.Declarations.SelectMany(d => d.Declarators).Select(d => (ITypeSymbol?)d.Symbol.Type)
                : new[] { resources.Type };
            var dispose = compilation.GetSpecialType(SpecialType.System_IDisposable).GetMembers("Dispose").OfType<IMethodSymbol>().FirstOrDefault();
            foreach (var type in types)
            {
                if (type == null || dispose == null)
                {
                    continue;
                }

                var method = type.TypeKind == TypeKind.Interface ? dispose : type.FindImplementationForInterfaceMember(dispose) as IMethodSymbol;
                if (method != null)
                {
                    yield return new Reach(method, false, type, true);
                }
            }
        }

        /// <summary>
        /// What an operation reaches that may not run on one machine: what its members do, the values of a delegate
        /// variable, field or event it runs, and a delegate it runs that the analyzer cannot follow.
        /// </summary>
        private Finding? Reaches(IOperation operation, Walk walk)
        {
            var from = EnclosingType(operation.Syntax, operation.SemanticModel!);
            foreach (var reach in Targets(operation))
            {
                if (Rejected(reach, walk, from) is { } found)
                {
                    return found;
                }
            }

            // A class with no [ObjectId] is never registered, so its default object is made at its first read, by the class's constructor,
            // and that runs here as a new would. A registered class's default is read from the object the start made: no constructor runs.
            if (DefaultMade(operation) is { } maker && Rejected(new Reach(maker), walk, from) is { } making)
            {
                return making.Through(Name(((IInvocationOperation)operation).TargetMethod));
            }

            // A unit's or item's Default is made the same way, by the constructor of the class the object came in as.
            foreach (var defaultMaker in DefaultsMade(operation))
            {
                if (Rejected(new Reach(defaultMaker), walk, from) is { } madeHere)
                {
                    return madeHere.Through(Name(((IPropertyReferenceOperation)operation).Property));
                }
            }

            // In Moonwell's own code a delegate field marked [InStep] is taken on its reason: what the map gives it is checked there.
            if (Slot(operation) is { } slot && !(ownCode && Has(slot, inStep)) && FollowValues(slot, walk) is { } values)
            {
                return values.Through(Name(slot));
            }

            if (operation is IInvocationOperation { TargetMethod.MethodKind: MethodKind.DelegateInvoke, Instance: { } receiver } && !Followable(receiver) && !IsFormulaRead(receiver))
            {
                return new Finding(Unwrap(receiver).Syntax.ToString(), Unfollowed, true);
            }

            if (operation is IArgumentOperation { Parameter: { } parameter } argument && MayRun(parameter) && !Followable(argument.Value))
            {
                return new Finding(Unwrap(argument.Value).Syntax.ToString(), Unfollowed, true);
            }

            return null;
        }

        /// <summary>
        /// The constructor that makes the default object Unit.DefaultOf&lt;T&gt;() (and Hero's, Item's) gives for a class of
        /// the map that has no [ObjectId], its parameterless one: the default object of a class that is never registered is made at the first read, wherever that is. Null for any other
        /// operation. A unit's or item's Default property is DefaultsMade's.
        /// </summary>
        // Whether the code being read now is the body of a declared class's constructor (DeclaredAnalyzer.IsDeclared).
        private bool InDeclaredConstructor(Walk walk) =>
            walk.Code.Count > 0 && walk.Code[walk.Code.Count - 1].Syntax is ConstructorDeclarationSyntax constructor
            && !constructor.Modifiers.Any(SyntaxKind.StaticKeyword)
            && compilation.GetSemanticModel(constructor.SyntaxTree).GetDeclaredSymbol(constructor)?.ContainingType is { } type
            && DeclaredAnalyzer.IsDeclared(type);

        /// <summary>
        /// Whether a constructor is a stat's, made in a static initializer or a static constructor that a stat's formula
        /// reaches (static readonly Stat Luck = new Stat("Luck"), read by the formula). A formula is set up on every machine
        /// and its stats are read there, so the class holding them is touched on every machine, where CSharp.lua runs a
        /// class's statics at its first touch (Core.lua, staticCtorSetBase). Code of Local.For is not that: the class may be
        /// first touched there, on one machine, so its `new Stat` stays a finding. The code being read itself is not one.
        /// </summary>
        private bool IsStaticStat(IMethodSymbol constructor, Walk walk) =>
            walk.Code.Count > 1 && IsNamed(constructor.ContainingType, "Moonwell.Stat") && IsFormulaWalk(walk)
            && InStatic(walk.Code[walk.Code.Count - 1].Syntax);

        /// <summary>
        /// Whether a walk reads a stat's formula. What a formula's walk finds depends on that, so it neither takes an answer
        /// kept from another walk nor keeps its own (Follow): the same class reached from Local.For is checked on its own.
        /// </summary>
        private bool IsFormulaWalk(Walk walk) =>
            walk.Formula ??= walk.Code.Count > 0 && walk.Code[0].Depth == -1 && walk.Code[0].Syntax is ExpressionSyntax root
                && InFormula(root, compilation.GetSemanticModel(root.SyntaxTree));

        // Whether code is written in a static field's or property's initializer or in a static constructor.
        private static bool InStatic(SyntaxNode? syntax)
        {
            for (var up = syntax; up != null; up = up.Parent)
            {
                switch (up)
                {
                    case ConstructorDeclarationSyntax constructor:
                        return constructor.Modifiers.Any(SyntaxKind.StaticKeyword);
                    case BaseFieldDeclarationSyntax field:
                        return field.Modifiers.Any(SyntaxKind.StaticKeyword);
                    case PropertyDeclarationSyntax property:
                        return property.Modifiers.Any(SyntaxKind.StaticKeyword);
                    case BaseMethodDeclarationSyntax:
                        return false;
                }
            }

            return false;
        }

        private IMethodSymbol? DefaultMade(IOperation operation) =>
            operation is IInvocationOperation { TargetMethod: { Name: "DefaultOf", IsGenericMethod: true, TypeArguments.Length: 1 } method }
            && IsRuntime(method) && method.TypeArguments[0] is INamedTypeSymbol { TypeKind: TypeKind.Class } made && IsMap(made) && !Registered(made)
                ? made.InstanceConstructors.FirstOrDefault(constructor => constructor.Parameters.Length == 0)
                : null;

        /// <summary>
        /// The constructors that may make the default object a unit's or item's Default property gives in a map: the
        /// parameterless one of each class of the map's an object of the receiver's type may be. The default object is the
        /// one of the class the object came in as, made at the first read wherever that is, and which class that is is not
        /// known here. None in Moonwell's own code, whose check takes the map's constructors as the map's (ObjectTypes.DefaultUnit).
        /// </summary>
        private IEnumerable<IMethodSymbol> DefaultsMade(IOperation operation)
        {
            if (ownCode || operation is not IPropertyReferenceOperation { Property: { Name: "Default", IsStatic: false } property, Instance.Type: INamedTypeSymbol receiver } reference
                || IsWritten(reference) || !IsRuntimeObject(property.ContainingType))
            {
                return Enumerable.Empty<IMethodSymbol>();
            }

            return (mapClasses ??= CodeTypes.Where(type => type.TypeKind == TypeKind.Class && !type.IsAbstract).ToList())
                .Where(type => Converts(type, receiver) && !Registered(type))
                .Select(type => type.InstanceConstructors.FirstOrDefault(constructor => constructor.Parameters.Length == 0))
                .Where(constructor => constructor != null)
                .Select(constructor => constructor!);
        }

        /// <summary>Whether a class has an [ObjectId]: it is registered when the map starts, and no read of its default runs its constructor.</summary>
        private static bool Registered(INamedTypeSymbol type) => type.GetAttributes().Any(data => data.AttributeClass?.Name == "ObjectIdAttribute");

        /// <summary>The classes of the code that may be made, found once (DefaultsMade).</summary>
        private List<INamedTypeSymbol>? mapClasses;

        /// <summary>
        /// Why a member may not be called on one machine; null when it may. The code that calls it is code of the class
        /// from (null for none), which is there already: touching its own members runs nothing of it for the first time.
        /// </summary>
        private Finding? Rejected(Reach reach, Walk walk, INamedTypeSymbol? from)
        {
            var member = reach.Member!;
            var write = reach.Write;
            var name = Name(member);
            if (IsNative(member))
            {
                if (member is IPropertySymbol)
                {
                    return write ? new Finding(name, "is set, which changes game state") : null;
                }

                if (Has(member, createsHandle))
                {
                    return new Finding(name, "creates a handle");
                }

                return Has(member, changesState) ? new Finding(name, "changes game state") : null;
            }

            if (member is IFieldSymbol or ILocalSymbol or IEventSymbol && !IsMap(member))
            {
                return null;
            }

            if (Has(member, luaLibrary))
            {
                return new Finding(name, "is a Lua library's, which may change game state (its .lua marks it ---@localsafe when it does not)");
            }

            if (ownCode && IsMap(member))
            {
                // Moonwell's own code: a constructor a map may make objects with, a member a map may call inside a block and one
                // the check takes on its reason are each checked on their own (CheckOwnCode); any other is followed as a map's is.
                if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } maker && MapMakes(maker) || IsLocalSafe(member, write) || IsMachineLocal(member, write) || InStep(member, write))
                {
                    return null;
                }
            }
            else if (IsMoonwell(member))
            {
                // Making a Moonwell object changes nothing in the game until it is added or started, unless its constructor
                // is marked to: a brain's, which numbers its blackboard and starts thinking.
                if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } stateMaker && MakesState(stateMaker) && !IsStaticStat(stateMaker, walk))
                {
                    return new Finding(name, "changes game state");
                }

                // In a declared class's constructor, the standard class's own members (its Default, the fields and lists
                // the constructor sets on it) declare the class's values: they have nothing in the game behind them.
                if (member.ContainingType is { } owner && IsObjects(owner) && InDeclaredConstructor(walk))
                {
                    return null;
                }

                if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } || IsLocalSafe(member, write) || IsMachineLocal(member, write))
                {
                    return null;
                }

                // A property marked [LocalSafe] is safe to read only: say so, where the mark is on the property being set.
                var marked = member as IPropertySymbol ?? (member as IMethodSymbol)?.AssociatedSymbol as IPropertySymbol;
                if (write && marked != null && Has(marked, localSafe, false))
                {
                    return new Finding(name, "is set, which may change game state ([LocalSafe] on a property covers its getter only)");
                }

                return new Finding(name, "may change game state (it is not marked [LocalSafe])");
            }

            var methods = member switch
            {
                IMethodSymbol method => new[] { method },
                IPropertySymbol property => new[] { write ? property.SetMethod : property.GetMethod },
                _ => new IMethodSymbol?[0],
            };

            if (!IsMap(member))
            {
                // A library's virtual or interface member runs the map's overrides and implementations of it.
                foreach (var method in methods)
                {
                    foreach (var runs in method == null ? Enumerable.Empty<IMethodSymbol>() : Overriders(method, reach))
                    {
                        if (Follow(runs, walk) is { } inner)
                        {
                            return inner.Through(Name(runs)).Through(name);
                        }
                    }
                }

                // A library's own code is not seen, so its member runs here only on the library's word (decision 267).
                return IsLibrary(member) && !IsLocalSafe(member, write) && !IsMachineLocal(member, write)
                    ? new Finding(name, "runs a library's code, which the analyzer cannot follow", true, fix: "call only what a library marks [LocalSafe] or [MachineLocal]")
                    : null;
            }

            // CSharp.lua runs a class's static initializers and static constructor when the class is first touched. In
            // Moonwell's own code each class's are checked on their own.
            if (!ownCode && member.ContainingType is { } type && !SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, from?.OriginalDefinition)
                && FollowStatics(type.OriginalDefinition, walk) is { } statics)
            {
                return statics.Through("static " + type.Name + "()").Through(name);
            }

            // [SyncUnchecked] silences the diagnostics in the method's own body; Local.For still follows it.
            if (member is IFieldSymbol or ILocalSymbol or IEventSymbol)
            {
                return null;
            }

            if (IsMachineLocal(member, write))
            {
                // A constructor's body is checked as a block; its class's initializers and an implicit base constructor are not.
                if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } machineConstructor)
                {
                    return FollowConstructor(machineConstructor, walk, withBody: false)?.Through(name);
                }

                // Its body is checked as a block; an override without the attribute is not, so it is followed.
                foreach (var method in methods)
                {
                    foreach (var runs in method == null ? Enumerable.Empty<IMethodSymbol>() : Overriders(method, reach))
                    {
                        if (!Has(runs, machineLocal) && Follow(runs, walk) is { } overridden)
                        {
                            return overridden.Through(Name(runs)).Through(name);
                        }
                    }
                }

                return null;
            }

            if (member is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor)
            {
                return FollowConstructor(constructor, walk)?.Through(name);
            }

            // A method called on an object made in the code being read runs on that object too, and one given such an object has it.
            var made = ownCode && !member.IsStatic && IsMade(reach.Instance, walk);
            var given = ownCode ? MadeArguments(reach.Call, walk) : 0;
            foreach (var method in methods)
            {
                if (method == null)
                {
                    continue;
                }

                if (Follow(method, walk, made, given) is { } inner)
                {
                    return inner.Through(name);
                }

                foreach (var runs in Overriders(method, reach))
                {
                    if (Follow(runs, walk, made, given) is { } overridden)
                    {
                        return overridden.Through(Name(runs)).Through(name);
                    }
                }
            }

            return null;
        }

        private bool IsMap(ISymbol member) => SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, compilation.Assembly);

        /// <summary>Whether making an object with a constructor changes the game: a constructor of its class or of a class below it is marked [ChangesState], as a brain's is.</summary>
        private bool MakesState(IMethodSymbol constructor)
        {
            for (var type = constructor.ContainingType; type != null; type = type.BaseType)
            {
                if (type.InstanceConstructors.Any(made => Has(made, changesState)))
                {
                    return true;
                }
            }

            return false;
        }

        // A type of Moonwell.Objects, whatever nests it: a standard class, its Fields, the lists and levels of a field.
        private static bool IsObjects(INamedTypeSymbol type) =>
            type.ContainingNamespace is { Name: "Objects", ContainingNamespace: { Name: "Moonwell", ContainingNamespace.IsGlobalNamespace: true } };

        private bool IsMoonwell(ISymbol member) =>
            IsRuntime(member) || packages.Any(package => SymbolEqualityComparer.Default.Equals(member.ContainingAssembly, package));

        // The keys .NET's own assemblies are signed with: System.Runtime's (most of them), mscorlib's, netstandard's and the core library's.
        private static readonly string[] DotNetKeys = { "b03f5f7f11d50a3a", "b77a5c561934e089", "cc7b13ffcd2ddd51", "7cec85d7bea7798e" };

        /// <summary>
        /// Whether a member is a library's: of an assembly that is not the map's, .NET's own or one of Moonwell's (told by
        /// its name, as the build tells them), such as a library project of the map's own or a NuGet package. A delegate
        /// type's Invoke is no code of its library.
        /// </summary>
        private bool IsLibrary(ISymbol member) =>
            member is not IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } && !IsMap(member) && member.ContainingAssembly is { } assembly
            && assembly.Name != "Moonwell" && !assembly.Name.StartsWith("Moonwell.", System.StringComparison.Ordinal)
            && !DotNetKeys.Contains(string.Concat(assembly.Identity.PublicKeyToken.Select(part => part.ToString("x2"))));

        /// <summary>
        /// The map's overrides and implementations of a virtual, abstract or interface method that a virtual call on a
        /// value of the receiver's type may run: those of a class the receiver's type converts to.
        /// </summary>
        private IEnumerable<IMethodSymbol> Overriders(IMethodSymbol method, Reach reach)
        {
            if (!reach.IsVirtual || !(method.IsVirtual || method.IsAbstract || method.IsOverride || method.ContainingType?.TypeKind == TypeKind.Interface))
            {
                yield break;
            }

            var seen = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            var yielded = new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            var next = new Queue<IMethodSymbol>();
            next.Enqueue(method.OriginalDefinition);
            while (next.Count > 0)
            {
                var at = next.Dequeue();
                if (!overriders.Value.TryGetValue(at, out var below))
                {
                    continue;
                }

                foreach (var (runs, type) in below)
                {
                    if (seen.Add(runs))
                    {
                        next.Enqueue(runs);
                    }

                    if (!yielded.Contains(runs) && (reach.Receiver == null || reach.Receiver.TypeKind == TypeKind.TypeParameter || Converts(type, reach.Receiver)))
                    {
                        yielded.Add(runs);
                        yield return runs;
                    }
                }
            }
        }

        /// <summary>
        /// Whether a value of a class of the map, kept as its definition (Fireball, or D&lt;T&gt;), may be a value of the receiver's
        /// type: it converts to it, or has a base class or interface of the same generic definition (Spell&lt;int&gt; for Spell&lt;T&gt;).
        /// </summary>
        private bool Converts(INamedTypeSymbol type, ITypeSymbol receiver)
        {
            var definition = receiver.OriginalDefinition;
            if (compilation.ClassifyCommonConversion(type, definition).IsImplicit || compilation.ClassifyCommonConversion(type, receiver).IsImplicit)
            {
                return true;
            }

            for (var at = type.BaseType; at != null; at = at.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, definition))
                {
                    return true;
                }
            }

            return type.AllInterfaces.Any(face => SymbolEqualityComparer.Default.Equals(face.OriginalDefinition, definition));
        }

        /// <summary>
        /// Each method or interface member of a class or interface, to the map's methods that override or implement it, each
        /// with the class it does so for: an implementation may be inherited from a base class that does not implement the
        /// interface itself.
        /// </summary>
        private Dictionary<IMethodSymbol, List<(IMethodSymbol Runs, INamedTypeSymbol In)>> FindOverriders()
        {
            var found = new Dictionary<IMethodSymbol, List<(IMethodSymbol Runs, INamedTypeSymbol In)>>(SymbolEqualityComparer.Default);
            void Add(IMethodSymbol above, IMethodSymbol below, INamedTypeSymbol type)
            {
                above = above.OriginalDefinition;
                below = below.OriginalDefinition;
                type = type.OriginalDefinition;
                if (SymbolEqualityComparer.Default.Equals(above, below))
                {
                    return;
                }

                if (!found.TryGetValue(above, out var list))
                {
                    found[above] = list = new List<(IMethodSymbol Runs, INamedTypeSymbol In)>();
                }

                if (!list.Any(e => SymbolEqualityComparer.Default.Equals(e.Runs, below) && SymbolEqualityComparer.Default.Equals(e.In, type)))
                {
                    list.Add((below, type));
                }
            }

            foreach (var type in CodeTypes)
            {
                foreach (var method in type.GetMembers().OfType<IMethodSymbol>())
                {
                    if (method.OverriddenMethod is { } overridden)
                    {
                        Add(overridden, method, type);
                    }
                }

                if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct))
                {
                    continue;
                }

                foreach (var face in type.AllInterfaces)
                {
                    foreach (var member in face.GetMembers().OfType<IMethodSymbol>())
                    {
                        if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation && IsMap(implementation))
                        {
                            Add(member, implementation, type);
                        }
                    }
                }
            }

            return found;
        }

        private static IEnumerable<INamedTypeSymbol> Types(INamespaceOrTypeSymbol container)
        {
            // A type's nested types alone: its other members are not made for this.
            foreach (var member in container is INamespaceSymbol ? container.GetMembers() : container.GetTypeMembers().CastArray<ISymbol>())
            {
                if (member is INamespaceSymbol space)
                {
                    foreach (var type in Types(space))
                    {
                        yield return type;
                    }
                }
                else if (member is INamedTypeSymbol type)
                {
                    yield return type;
                    foreach (var nested in Types(type))
                    {
                        yield return nested;
                    }
                }
            }
        }

        /// <summary>What a class's static field and property initializers and its static constructor reach.</summary>
        private Finding? FollowStatics(INamedTypeSymbol type, Walk walk) =>
            Follow(new Part(type), Initializers(type, true).Concat(type.StaticConstructors.SelectMany(Syntax)), walk);

        /// <summary>
        /// What making an object with a constructor of the map reaches: its body, its class's field and property
        /// initializers, and a primary constructor's base call, or an implicit one's base constructor. Without its body
        /// (a [MachineLocal] constructor's, checked as a block with its base call), the initializers and an implicit base
        /// constructor.
        /// </summary>
        private Finding? FollowConstructor(IMethodSymbol constructor, Walk walk, bool withBody = true)
        {
            constructor = constructor.OriginalDefinition;
            var type = constructor.ContainingType;
            // A primary constructor's base call is in its class's base list.
            var primary = constructor.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).OfType<TypeDeclarationSyntax>().ToList();
            var baseCall = primary.SelectMany(declaration => declaration.BaseList?.Types.OfType<PrimaryConstructorBaseTypeSyntax>() ?? Enumerable.Empty<PrimaryConstructorBaseTypeSyntax>()).ToList();
            var found = withBody
                ? Follow(constructor, Syntax(constructor).Concat(baseCall).Concat(Initializers(type, false)), walk)
                : Follow(new Fields(type), Initializers(type, false), walk);
            var implicitBase = constructor.IsImplicitlyDeclared || (primary.Count > 0 && baseCall.Count == 0)
                || (!withBody && Syntax(constructor).OfType<ConstructorDeclarationSyntax>().All(declared => declared.Initializer == null));
            if (found == null && implicitBase && type.BaseType?.InstanceConstructors.FirstOrDefault(c => c.Parameters.Length == 0) is { } baseConstructor)
            {
                found = Rejected(new Reach(baseConstructor), walk, type);
            }

            return found;
        }

        /// <summary>The initializers of a class's static or instance fields and properties.</summary>
        private static IEnumerable<SyntaxNode> Initializers(INamedTypeSymbol type, bool isStatic)
        {
            foreach (var member in type.GetMembers())
            {
                if (member.IsStatic != isStatic || member.IsImplicitlyDeclared || member is not (IFieldSymbol { IsConst: false } or IPropertySymbol))
                {
                    continue;
                }

                foreach (var reference in member.DeclaringSyntaxReferences)
                {
                    var initializer = reference.GetSyntax() switch
                    {
                        VariableDeclaratorSyntax variable => variable.Initializer,
                        PropertyDeclarationSyntax property => property.Initializer,
                        _ => null,
                    };
                    if (initializer != null)
                    {
                        yield return initializer;
                    }
                }
            }
        }

        /// <summary>
        /// Whether an operation is an object made in the code being read, which nothing else holds yet: the object whose code
        /// runs when that is one made here (a constructor's, and a method called on it), a new, or a parameter given one
        /// that its method does not reassign, a field of such an object that only ever holds one made there (MadeField),
        /// or a local given only such a value. shortcut: what is done with a local's object between its making
        /// and its use is not followed; a frame handed to another frame first has a frame in the game only through a call
        /// that this check reports itself (Frame.Add on a frame that is not made here), so revisit if one is accepted with
        /// [InStep].
        /// </summary>
        private bool IsMade(IOperation? operation, Walk walk)
        {
            switch (operation == null ? null : Unwrap(operation))
            {
                case IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance }:
                    return walk.Fresh;
                case IObjectCreationOperation or IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ImplicitReceiver }:
                    // A new, and the object an initializer sets the members of (new Grid { Columns = 4 }).
                    return true;
                case IParameterReferenceOperation { Parameter: { Ordinal: < 31 } parameter }:
                    return (walk.FreshParameters >> parameter.Ordinal & 1) != 0 && !Reassigned(parameter);
                case IFieldReferenceOperation { Field: { IsStatic: false } field, Instance: { } holder }:
                    return IsMade(holder, walk) && MadeField(field);
                case ILocalReferenceOperation { Local: { RefKind: RefKind.None } local }:
                    // A local given one value, by a new or by a call that gives back one handed to the object being made.
                    return IsInside(local, walk) && OnlyValue(local) is { } held && (Unwrap(held) is IObjectCreationOperation || walk.Fresh && NewHere(held, 0));
                default:
                    return false;
            }
        }

        private readonly ConcurrentDictionary<IFieldSymbol, bool> madeFields = new(SymbolEqualityComparer.Default);

        /// <summary>
        /// Whether a field of the map holds only an object made where the object that holds it is made: its initializer and
        /// each value given it anywhere in the code are a new, or a call that gives back such a new and that is made on
        /// the object being made or is given it (<c>lineLayer = Add(new Panel())</c>), so on an object made here nothing
        /// else holds what the field holds. A field of a made object is then one made there too.
        /// </summary>
        private bool MadeField(IFieldSymbol field) =>
            madeFields.GetOrAdd(field.OriginalDefinition, one => IsMap(one) && OnlyMadeHere(one));

        private bool OnlyMadeHere(IFieldSymbol field)
        {
            var values = new List<IOperation>();
            foreach (var reference in field.DeclaringSyntaxReferences)
            {
                if (reference.GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: { } initial })
                {
                    if (compilation.GetSemanticModel(initial.SyntaxTree).GetOperation(initial) is not { } initialValue)
                    {
                        return false;
                    }

                    values.Add(initialValue);
                }
            }

            // What may write a private field is its own class's code; any other field's, every file's.
            var code = field.DeclaredAccessibility == Accessibility.Private
                ? field.ContainingType.DeclaringSyntaxReferences.Select(declaration => declaration.GetSyntax())
                : CodeTrees.Select(tree => tree.GetRoot());
            foreach (var root in code)
            {
                var model = compilation.GetSemanticModel(root.SyntaxTree);
                foreach (var node in root.DescendantNodes())
                {
                    var written = node switch
                    {
                        AssignmentExpressionSyntax assignment => assignment.Left,
                        ArgumentSyntax { RefKindKeyword.RawKind: not 0 } argument => argument.Expression,
                        _ => null,
                    };
                    if (written == null || !Names(written, field.Name) || !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(written).Symbol?.OriginalDefinition, field))
                    {
                        continue;
                    }

                    if (node is not AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } given || model.GetOperation(given.Right) is not { } value)
                    {
                        return false;
                    }

                    values.Add(value);
                }
            }

            return values.Count > 0 && values.All(value => NewHere(value, 0));
        }

        // Whether a written expression may be the member of a name: a plain name or a member access of it, or anything else, which is bound to tell.
        private static bool Names(ExpressionSyntax written, string name) => written switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.Text == name,
            MemberAccessExpressionSyntax access => access.Name.Identifier.Text == name,
            _ => true,
        };

        /// <summary>Whether a value is a new, or the result of a call that gives back one handed only to the object being made (MadeField).</summary>
        private bool NewHere(IOperation value, int depth)
        {
            switch (Unwrap(value))
            {
                case IObjectCreationOperation:
                    return true;
                case IInvocationOperation call when depth < 3 && (IsSelf(call.Instance) || call.Arguments.Any(argument => IsSelf(argument.Value))):
                    return ReturnedArgument(call, 0) is { } returned && NewHere(returned, depth + 1);
                default:
                    return false;
            }
        }

        private static bool IsSelf(IOperation? operation) =>
            operation != null && Unwrap(operation) is IInstanceReferenceOperation { ReferenceKind: InstanceReferenceKind.ContainingTypeInstance };

        /// <summary>The argument a call of a method of the map gives back as its result, when each return of the method gives one of its parameters back and the same one.</summary>
        private IOperation? ReturnedArgument(IInvocationOperation call, int depth)
        {
            var method = call.TargetMethod.OriginalDefinition;
            if (!IsMap(method) || ReturnedParameter(method, depth) is not { } ordinal)
            {
                return null;
            }

            return call.Arguments.FirstOrDefault(argument => argument.Parameter?.Ordinal == ordinal)?.Value;
        }

        /// <summary>The place of the parameter each return of a method of the map gives back, when it is the same one; null for any other method.</summary>
        private int? ReturnedParameter(IMethodSymbol method, int depth)
        {
            if (depth > 3 || method.IsAbstract || method.IsVirtual || method.IsOverride || method.ReturnsVoid)
            {
                return null;
            }

            int? found = null;
            foreach (var syntax in Syntax(method))
            {
                if (compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax) is not { } body)
                {
                    return null;
                }

                foreach (var inner in body.DescendantsAndSelf())
                {
                    if (inner is IAnonymousFunctionOperation or ILocalFunctionOperation)
                    {
                        return null;
                    }

                    if (inner is not IReturnOperation { ReturnedValue: { } value })
                    {
                        continue;
                    }

                    if (GivenBack(value, depth) is not { } place || (found != null && found != place))
                    {
                        return null;
                    }

                    found = place;
                }
            }

            return found;
        }

        // The place of the parameter of the method being read that a returned value is: the parameter, either side of a ?:, or what a call of another such method gives back of it.
        private int? GivenBack(IOperation value, int depth)
        {
            switch (Unwrap(value))
            {
                case IParameterReferenceOperation { Parameter: { } parameter } when !Reassigned(parameter):
                    return parameter.Ordinal;
                case IConditionalOperation { WhenFalse: { } whenFalse } choice:
                    return GivenBack(choice.WhenTrue, depth) is { } left && GivenBack(whenFalse, depth) == left ? left : null;
                case IInvocationOperation inner when ReturnedArgument(inner, depth + 1) is { } argument:
                    return GivenBack(argument, depth);
                default:
                    return null;
            }
        }

        /// <summary>The parameters of a call that are given an object made in the code being read (Made.Parameters).</summary>
        private int MadeArguments(IInvocationOperation? call, Walk walk)
        {
            var made = 0;
            if (call == null)
            {
                return made;
            }

            foreach (var argument in call.Arguments)
            {
                if (argument.Parameter is { Ordinal: < 31, RefKind: RefKind.None } parameter && IsMade(argument.Value, walk))
                {
                    made |= 1 << parameter.Ordinal;
                }
            }

            return made;
        }

        /// <summary>Whether a parameter is given another value in its method, or passed by ref or out.</summary>
        private bool Reassigned(IParameterSymbol parameter)
        {
            if (parameter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not { } declared || BodyOf(declared) is not { } body)
            {
                return true;
            }

            var model = compilation.GetSemanticModel(declared.SyntaxTree);
            foreach (var node in body.DescendantNodes())
            {
                var written = node switch
                {
                    AssignmentExpressionSyntax assignment => assignment.Left,
                    ArgumentSyntax { RefKindKeyword.RawKind: not 0 } argument => argument.Expression,
                    _ => null,
                };
                if (written != null && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(written).Symbol, parameter))
                {
                    return true;
                }
            }

            return false;
        }

        // The declarations of a method; a primary constructor's is its class's, whose parameters run nothing.
        private static IEnumerable<SyntaxNode> Syntax(IMethodSymbol method) =>
            (method.PartialImplementationPart ?? method).DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).Where(syntax => syntax is not TypeDeclarationSyntax);

        /// <summary>What a method of the map reaches that may not run on one machine.</summary>
        private Finding? Follow(IMethodSymbol method, Walk walk, bool made = false, int given = 0)
        {
            method = method.OriginalDefinition;
            if (ownCode && InStep(method, false))
            {
                // An override or implementation the check takes on its reason, met through what it overrides.
                return null;
            }

            return method.MethodKind == MethodKind.Constructor ? FollowConstructor(method, walk)
                : Follow((made || given != 0) && ownCode ? new Made(method, made, given) : method, Syntax(method), walk);
        }

        /// <summary>
        /// What the code of a node (a method, a part of a class, the values of a delegate) reaches that may not run on
        /// one machine. A node met again while it is still being followed is a cycle, cut there with nothing found; a
        /// result is kept for later only when no cycle was cut back to a node that is still being followed above it,
        /// since that node's own code may still find something, and when no variable it writes is declared in code
        /// around it (a local function's captured local), so the answer never depends on what was followed first.
        /// Each value of a delegate must be code the analyzer can follow.
        /// </summary>
        private Finding? Follow(object node, IEnumerable<SyntaxNode> code, Walk walk)
        {
            var formula = IsFormulaWalk(walk);
            if (!formula && followed.TryGetValue(node, out var known))
            {
                return known;
            }

            if (walk.Depths.TryGetValue(node, out var on))
            {
                walk.Low = System.Math.Min(walk.Low, on);
                return null;
            }

            if (walk.Met.TryGetValue(node, out var met))
            {
                return met.Found;
            }

            var depth = walk.Depths.Count;
            walk.Depths[node] = depth;
            var outerLow = walk.Low;
            var outerRead = walk.Read;
            var outerFresh = walk.Fresh;
            var outerFreshParameters = walk.FreshParameters;
            walk.Low = int.MaxValue;
            walk.Read = int.MaxValue;
            // Whether the code runs on an object made in it follows from the node alone, so a result kept for it holds wherever it is met.
            walk.Fresh = ownCode && (node is Made { OnMade: true } or Fields or IMethodSymbol { MethodKind: MethodKind.Constructor }
                || node is IMethodSymbol { IsStatic: false } method && OwnObject(method.ContainingType)
                || node is Made { Method: { IsStatic: false } made } && OwnObject(made.ContainingType));
            walk.FreshParameters = node is Made given ? given.Parameters : 0;
            Finding? found = null;
            foreach (var syntax in code)
            {
                var body = compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax);
                if (body == null)
                {
                    continue;
                }

                if (node is Values && !Followable(body))
                {
                    found = new Finding(syntax.ToString(), Unfollowed, true);
                    break;
                }

                walk.Code.Add((syntax, depth));
                var outside = ownCode ? Unreached(body, inBlock: !this.outside, walk) : null;
                foreach (var inner in body.DescendantsAndSelf())
                {
                    if (InNameOf(inner) || (outside != null && outside.Any(span => span.Contains(inner.Syntax.Span))))
                    {
                        continue;
                    }

                    if ((found = Written(inner, walk) ?? Reaches(inner, walk) ?? Given(inner, walk)) != null)
                    {
                        break;
                    }
                }

                walk.Code.RemoveAt(walk.Code.Count - 1);
                if (found != null)
                {
                    break;
                }
            }

            walk.Depths.Remove(node);
            walk.Fresh = outerFresh;
            walk.FreshParameters = outerFreshParameters;
            var low = walk.Low;
            var read = walk.Read;
            walk.Low = System.Math.Min(outerLow, low);
            walk.Read = System.Math.Min(outerRead, read);
            // A formula's answer holds for a formula only (IsFormulaWalk), so none is kept.
            if (!formula && read >= depth && (found != null || low >= depth))
            {
                followed[node] = found;
            }
            else if (ownCode)
            {
                // Moonwell's own code calls round in cycles far more than a map does, and following a node again each time
                // a cycle kept its answer from being kept took minutes. Within one walk its first answer is kept, and when
                // the walk ends it is kept for every walk where that answer cannot change (Walked).
                walk.Met[node] = (found, read < depth);
            }

            return found;
        }

        // The class whose code a piece of syntax is.
        private static INamedTypeSymbol? EnclosingType(SyntaxNode syntax, SemanticModel model)
        {
            var symbol = model.GetEnclosingSymbol(syntax.SpanStart);
            return symbol as INamedTypeSymbol ?? symbol?.ContainingType;
        }

        // ---- delegates ----

        /// <summary>
        /// The delegate variable, field, property or event of the map an operation reads where the delegate may run:
        /// called, given as an argument, stored or returned. Null for any other operation; a parameter's delegates are
        /// the arguments of its callers, checked where they are written.
        /// </summary>
        private ISymbol? Slot(IOperation operation)
        {
            var slot = operation switch
            {
                ILocalReferenceOperation local => (ISymbol)local.Local,
                IFieldReferenceOperation field => field.Field,
                IPropertyReferenceOperation { Arguments.Length: 0 } property => property.Property,
                IEventReferenceOperation reference => reference.Event,
                _ => null,
            };
            if (slot == null || !IsMap(slot) || TypeOf(slot)?.TypeKind != TypeKind.Delegate)
            {
                return null;
            }

            var value = operation;
            var up = operation.Parent;
            while (up is IConversionOperation or IDelegateCreationOperation or ICoalesceOperation || up is IConditionalOperation choice && choice.Condition != value)
            {
                value = up;
                up = up.Parent;
            }

            var runs = up switch
            {
                IInvocationOperation invocation => invocation.Instance == value,
                IMethodReferenceOperation { Method.MethodKind: MethodKind.DelegateInvoke } invoke => invoke.Instance == value,
                IConditionalAccessOperation access => access.Operation == value,
                // In Moonwell's own code a delegate given as an object, as to ReferenceEquals, is compared, not run.
                IArgumentOperation argument => !ownCode || argument.Parameter?.Type.TypeKind is null or TypeKind.Delegate or TypeKind.TypeParameter,
                ISimpleAssignmentOperation assignment => assignment.Value == value,
                ICompoundAssignmentOperation compound => compound.Value == value,
                ICoalesceAssignmentOperation coalesce => coalesce.Value == value,
                IEventAssignmentOperation handler => handler.HandlerValue == value,
                IVariableInitializerOperation or IFieldInitializerOperation or IPropertyInitializerOperation or IReturnOperation => true,
                _ => false,
            };
            return runs ? slot.OriginalDefinition : null;
        }

        private static ITypeSymbol? TypeOf(ISymbol symbol) => symbol switch
        {
            ILocalSymbol local => local.Type,
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            IEventSymbol reference => reference.Type,
            IParameterSymbol parameter => parameter.Type,
            _ => null,
        };

        /// <summary>What the delegates given to a variable, field, property or event reach.</summary>
        private Finding? FollowValues(ISymbol slot, Walk walk) => Follow(new Values(slot), ValuesOf(slot), walk);

        /// <summary>The delegates given to a variable (in its body), or to a field, property or event (anywhere in the map): initializers and assignments.</summary>
        private IEnumerable<SyntaxNode> ValuesOf(ISymbol slot)
        {
            if (slot is IParameterSymbol parameter)
            {
                return given.GetOrAdd(parameter, Arguments) ?? Enumerable.Empty<SyntaxNode>();
            }

            return ValuesKept(slot);
        }

        private IEnumerable<SyntaxNode> ValuesKept(ISymbol slot)
        {
            if (slot is ILocalSymbol local)
            {
                foreach (var reference in local.DeclaringSyntaxReferences)
                {
                    var declarator = reference.GetSyntax();
                    if (declarator is VariableDeclaratorSyntax { Initializer.Value: { } initial })
                    {
                        yield return initial;
                    }

                    var body = BodyOf(declarator);
                    if (body == null)
                    {
                        continue;
                    }

                    var model = compilation.GetSemanticModel(declarator.SyntaxTree);
                    foreach (var assignment in body.DescendantNodes().OfType<AssignmentExpressionSyntax>())
                    {
                        if (IsGiven(assignment) && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(assignment.Left).Symbol, local))
                        {
                            yield return assignment.Right;
                        }
                    }
                }

                yield break;
            }

            foreach (var member in new[] { slot }.Concat(Over(slot)))
            {
                if (memberValues.Value.Values.TryGetValue(member, out var values))
                {
                    foreach (var value in values)
                    {
                        yield return value;
                    }
                }
            }
        }

        // The map's properties over a property: those that override or implement it, at any depth. An abstract or interface property's values are theirs.
        private IEnumerable<IPropertySymbol> Over(ISymbol slot) =>
            slot is IPropertySymbol { GetMethod: { } getter }
                ? Overriders(getter, new Reach(getter, false, null, true)).Select(runs => runs.AssociatedSymbol).OfType<IPropertySymbol>()
                : Enumerable.Empty<IPropertySymbol>();

        // The body a local is declared in.
        private static SyntaxNode? BodyOf(SyntaxNode declarator) =>
            declarator.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax or GlobalStatementSyntax);

        /// <summary>
        /// What a delegate parameter declared outside the code being read may run: the arguments every call of its method
        /// gives it, since the delegate may be any of them. That is a parameter a kept delegate reads, or one a local
        /// function or a member captures (a primary constructor's). One declared in the code read has its arguments in it
        /// already, and one that ends in Local.For, whose arguments are checked as blocks, is left out.
        /// </summary>
        private Finding? Given(IOperation operation, Walk walk)
        {
            if (operation is not IParameterReferenceOperation { Parameter: { Type.TypeKind: TypeKind.Delegate } parameter }
                || parameter.ContainingSymbol is not IMethodSymbol { MethodKind: not MethodKind.AnonymousFunction } method || !IsMap(method)
                || localParameters.Value.Contains(Canonical(parameter)) || IsInside(parameter, walk))
            {
                return null;
            }

            parameter = Canonical(parameter);
            if (given.GetOrAdd(parameter, Arguments) == null)
            {
                return new Finding(parameter.Name, Unfollowed, true);
            }

            return FollowValues(parameter, walk)?.Through(Name(parameter));
        }

        /// <summary>
        /// The arguments the map's calls give a parameter, a default value left out; null when they cannot all be seen: its
        /// method overrides or implements another, whose callers run it too, or is named without being called.
        /// </summary>
        private List<SyntaxNode>? Arguments(IParameterSymbol parameter)
        {
            var method = (IMethodSymbol)parameter.ContainingSymbol;
            if (method.IsOverride || Implemented(method).Any())
            {
                return null;
            }

            var constructor = method.MethodKind == MethodKind.Constructor;
            var name = constructor ? method.ContainingType.Name : method.Name;
            var found = new List<SyntaxNode>();
            foreach (var tree in CodeTrees)
            {
                SemanticModel? model = null;
                foreach (var node in tree.GetRoot().DescendantNodes())
                {
                    var named = node switch
                    {
                        SimpleNameSyntax simple => simple.Identifier.ValueText == name,
                        ImplicitObjectCreationExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax => constructor,
                        _ => false,
                    };
                    if (!named)
                    {
                        continue;
                    }

                    model ??= compilation.GetSemanticModel(tree);
                    var whole = node is SimpleNameSyntax ? Qualified(node) : node;
                    var call = node is SimpleNameSyntax ? whole.Parent switch
                    {
                        InvocationExpressionSyntax invocation when invocation.Expression == whole => invocation,
                        ObjectCreationExpressionSyntax creation when creation.Type == whole => creation,
                        _ => null,
                    } : node;
                    if (call == null)
                    {
                        if (model.GetOperation(whole) is IMethodReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Method.OriginalDefinition, method))
                        {
                            return null;
                        }

                        continue;
                    }

                    var arguments = model.GetOperation(call) switch
                    {
                        IInvocationOperation invocation when SymbolEqualityComparer.Default.Equals(invocation.TargetMethod.OriginalDefinition, method) => invocation.Arguments,
                        IObjectCreationOperation creation when SymbolEqualityComparer.Default.Equals(creation.Constructor?.OriginalDefinition, method) => creation.Arguments,
                        _ => System.Collections.Immutable.ImmutableArray<IArgumentOperation>.Empty,
                    };
                    foreach (var argument in arguments)
                    {
                        if (argument.ArgumentKind != ArgumentKind.DefaultValue && SymbolEqualityComparer.Default.Equals(argument.Parameter?.OriginalDefinition, parameter))
                        {
                            found.Add(argument.Value.Syntax);
                        }
                    }
                }
            }

            return found;
        }

        // A name with what it is a member of: a.Name, A.B.Name or a?.Name.
        private static SyntaxNode Qualified(SyntaxNode name) =>
            name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access
            : name.Parent is QualifiedNameSyntax qualified && qualified.Right == name ? qualified
            : name.Parent is MemberBindingExpressionSyntax binding && binding.Name == name ? binding
            : name;

        // A parameter as its callers see it: a partial method's implementation part's as its definition part's.
        private static IParameterSymbol Canonical(IParameterSymbol parameter) =>
            (parameter.ContainingSymbol is IMethodSymbol { PartialDefinitionPart: { } definition } ? definition.Parameters[parameter.Ordinal] : parameter).OriginalDefinition;

        /// <summary>
        /// Whether a method may run the delegate given for a parameter: one of the map's, or of a library outside Moonwell,
        /// whose parameter is a delegate in its own declaration (not a T that is one here, as a list's Add).
        /// </summary>
        private bool MayRun(IParameterSymbol parameter) =>
            parameter.OriginalDefinition.Type.TypeKind == TypeKind.Delegate && parameter.ContainingSymbol is IMethodSymbol method
            && (IsMap(method) || !IsMoonwell(method)) && !RunsItsActionLocally(method);

        private static bool IsGiven(AssignmentExpressionSyntax assignment) =>
            assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) || assignment.IsKind(SyntaxKind.AddAssignmentExpression) || assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression);

        /// <summary>
        /// Each delegate field, property and event of the map, to the delegates given to it: initializers and assignments;
        /// and those given a value as an out or ref argument, in a deconstruction or through a ref, whose values are not all seen.
        /// </summary>
        private (Dictionary<ISymbol, List<SyntaxNode>> Values, HashSet<ISymbol> Unseen) FindMemberValues()
        {
            var found = new Dictionary<ISymbol, List<SyntaxNode>>(SymbolEqualityComparer.Default);
            var unseen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            var names = new HashSet<string>();
            foreach (var type in CodeTypes)
            {
                foreach (var member in type.GetMembers())
                {
                    if (member.IsImplicitlyDeclared || member is not (IFieldSymbol or IPropertySymbol or IEventSymbol) || TypeOf(member)?.TypeKind != TypeKind.Delegate)
                    {
                        continue;
                    }

                    var values = found[member] = new List<SyntaxNode>();
                    names.Add(member.Name);
                    foreach (var reference in member.DeclaringSyntaxReferences)
                    {
                        var initial = reference.GetSyntax() switch
                        {
                            VariableDeclaratorSyntax variable => variable.Initializer?.Value,
                            PropertyDeclarationSyntax property => property.Initializer?.Value,
                            _ => null,
                        };
                        if (initial != null)
                        {
                            values.Add(initial);
                        }
                    }
                }
            }

            foreach (var tree in CodeTrees)
            {
                SemanticModel? model = null;
                foreach (var node in tree.GetRoot().DescendantNodes())
                {
                    var target = node switch
                    {
                        AssignmentExpressionSyntax assignment when IsGiven(assignment) => assignment.Left,
                        ArgumentSyntax argument when argument.RefKindKeyword.RawKind != 0 || (argument.Parent is TupleExpressionSyntax tuple && IsDeconstructed(tuple)) => argument.Expression,
                        // ref Action r = ref Cb: what is written through r is not seen.
                        RefExpressionSyntax reference => reference.Expression,
                        _ => null,
                    };
                    var named = target switch
                    {
                        IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
                        MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText,
                        MemberBindingExpressionSyntax binding => binding.Name.Identifier.ValueText,
                        _ => null,
                    };
                    if (named == null || !names.Contains(named))
                    {
                        continue;
                    }

                    model ??= compilation.GetSemanticModel(tree);
                    if (model.GetSymbolInfo(target!).Symbol?.OriginalDefinition is { } member && found.TryGetValue(member, out var values))
                    {
                        if (node is AssignmentExpressionSyntax given)
                        {
                            values.Add(given.Right);
                        }
                        else
                        {
                            unseen.Add(member);
                        }
                    }
                }
            }

            return (found, unseen);
        }

        // A delegate field, property or event of the map whose values ValuesOf reads.
        private bool ValuesSeen(ISymbol member) => IsMap(member) && !memberValues.Value.Unseen.Contains(member.OriginalDefinition);

        // The values a method's or local function's own body returns, not those of its lambdas and local functions.
        private IEnumerable<IOperation> Returned(IMethodSymbol method) =>
            Syntax(method).Select(syntax => compilation.GetSemanticModel(syntax.SyntaxTree).GetOperation(syntax))
                .SelectMany(body => body?.DescendantsAndSelf().OfType<IReturnOperation>().Where(returned => !InFunction(returned, body)) ?? Enumerable.Empty<IReturnOperation>())
                .Where(returned => returned.ReturnedValue != null)
                .Select(returned => returned.ReturnedValue!);

        // Whether an operation is in a lambda or local function inside a body; a local function's body is the function itself.
        private static bool InFunction(IOperation operation, IOperation body)
        {
            for (var up = operation.Parent; up != null && up != body; up = up.Parent)
            {
                if (up is IAnonymousFunctionOperation or ILocalFunctionOperation)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the code a delegate value runs can be followed: a lambda, a method, a parameter of a method (whose
        /// callers' arguments are checked), a variable, field, property or event of the map whose values are all seen (and followed),
        /// a map method's result (whose body is followed, and whose returned delegates must be followable too), or null.
        /// </summary>
        private bool Followable(IOperation value, HashSet<IMethodSymbol>? seen = null)
        {
            while (true)
            {
                switch (value)
                {
                    case IConversionOperation conversion:
                        value = conversion.Operand;
                        continue;
                    case IDelegateCreationOperation creation:
                        value = creation.Target;
                        continue;
                    case IParenthesizedOperation parenthesized:
                        value = parenthesized.Operand;
                        continue;
                    case IConditionalAccessInstanceOperation instance:
                        if (Accessed(instance) is not { } accessed)
                        {
                            return false;
                        }

                        value = accessed;
                        continue;
                    case IMethodReferenceOperation { Method.MethodKind: MethodKind.DelegateInvoke, Instance: { } invoked }:
                        // a.Invoke as a method group runs a.
                        value = invoked;
                        continue;
                    case IAnonymousFunctionOperation or IMethodReferenceOperation or IDefaultValueOperation:
                        return true;
                    case ILocalReferenceOperation local:
                        return SeesEveryValue(local.Local);
                    case ILiteralOperation literal:
                        return literal.ConstantValue.HasValue && literal.ConstantValue.Value == null;
                    case IParameterReferenceOperation parameter:
                        return parameter.Parameter.ContainingSymbol is IMethodSymbol { MethodKind: not MethodKind.AnonymousFunction };
                    case IFieldReferenceOperation field:
                        return ValuesSeen(field.Field);
                    case IPropertyReferenceOperation property:
                        return Gives(property.Property, seen ??= new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default));
                    case IEventReferenceOperation reference:
                        return ValuesSeen(reference.Event);
                    case IInvocationOperation invocation:
                        var method = invocation.TargetMethod.OriginalDefinition;
                        if (method.MethodKind == MethodKind.DelegateInvoke || !IsMap(method))
                        {
                            return false;
                        }

                        // shortcut: an override's returns are not checked; follow Overriders here if maps return delegates from virtual methods.
                        seen ??= new HashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
                        return !seen.Add(method) || Returned(method).All(returned => Followable(returned, seen));
                    case IConditionalOperation choice:
                        return Followable(choice.WhenTrue, seen) && (choice.WhenFalse == null || Followable(choice.WhenFalse, seen));
                    case ICoalesceOperation coalesce:
                        return Followable(coalesce.Value, seen) && Followable(coalesce.WhenNull, seen);
                    default:
                        return false;
                }
            }
        }

        /// <summary>
        /// Whether what a delegate property of the map gives can be followed: an auto-property's values, all seen, or what its
        /// getter or indexer returns; for an abstract, interface or virtual property, also what each property over it gives.
        /// </summary>
        private bool Gives(IPropertySymbol property, HashSet<IMethodSymbol> seen)
        {
            property = property.OriginalDefinition;
            if (!IsMap(property) || property.GetMethod is not { } getter)
            {
                return false;
            }

            if (!seen.Add(getter))
            {
                return true;
            }

            var own = property.IsAbstract || property.ContainingType.TypeKind == TypeKind.Interface
                || (IsAuto(property) ? ValuesSeen(property) : Returned(getter).All(returned => Followable(returned, seen)));
            return own && Over(property).All(over => Gives(over, seen));
        }

        /// <summary>
        /// Whether every value a local gets is one ValuesOf reads: it is declared with a declarator (not by a foreach, an out
        /// var, a pattern or a deconstruction), and nothing gives it a value as an out or ref argument, in a deconstruction or through a ref.
        /// </summary>
        private bool SeesEveryValue(ILocalSymbol local)
        {
            if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not VariableDeclaratorSyntax declarator)
            {
                return false;
            }

            if (BodyOf(declarator) is not { } body)
            {
                return true;
            }

            var model = compilation.GetSemanticModel(declarator.SyntaxTree);
            foreach (var name in body.DescendantNodes().OfType<IdentifierNameSyntax>())
            {
                if (name.Identifier.ValueText == local.Name
                    && (name.Parent is ArgumentSyntax argument && (argument.RefKindKeyword.RawKind != 0 || argument.Parent is TupleExpressionSyntax tuple && IsDeconstructed(tuple))
                        || name.Parent is RefExpressionSyntax)
                    && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, local))
                {
                    return false;
                }
            }

            return true;
        }

        // Whether a tuple's syntax is what a deconstruction assigns to.
        private static bool IsDeconstructed(TupleExpressionSyntax tuple)
        {
            SyntaxNode up = tuple;
            while (up.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax outer })
            {
                up = outer;
            }

            return up.Parent is AssignmentExpressionSyntax assignment && assignment.Left == up;
        }

        // The value a ?. reads: that of the access whose WhenNotNull holds the instance, as in a?.b?.c the inner access's own value holds one too.
        private static IOperation? Accessed(IConditionalAccessInstanceOperation instance)
        {
            IOperation child = instance;
            var access = instance.Parent;
            while (access != null && !(access is IConditionalAccessOperation conditional && conditional.WhenNotNull == child))
            {
                child = access;
                access = access.Parent;
            }

            return (access as IConditionalAccessOperation)?.Operation;
        }

        // ---- what code of one machine writes ----

        /// <summary>The library methods that change what they are called on, for the classes of <see cref="IsChanging"/>, and the static methods of System.Array that change an array.</summary>
        private static readonly HashSet<string> Changing = new()
        {
            "Add", "AddAfter", "AddBefore", "AddFirst", "AddLast", "AddRange", "Append", "AppendFormat", "AppendLine", "Clear", "Copy", "CopyTo", "Dequeue",
            "Enqueue", "EnqueueRange", "ExceptWith", "Fill", "Insert", "InsertRange", "IntersectWith", "Next", "NextBytes", "NextDouble", "NextInt64", "NextSingle",
            "Pop", "Push", "Remove", "RemoveAll", "RemoveAt", "RemoveFirst", "RemoveLast", "RemoveRange", "RemoveWhere", "Replace", "Reverse", "Shuffle", "Sort",
            "SymmetricExceptWith", "TryAdd", "TryDequeue", "TryPop", "UnionWith",
        };

        // .NET's collections, and the classes of changingTypes.
        private bool IsChanging(INamedTypeSymbol? type) =>
            type != null && (changingTypes.Any(c => c != null && SymbolEqualityComparer.Default.Equals(type.OriginalDefinition, c))
                || type.ContainingNamespace?.ToDisplayString() is "System.Collections.Generic" or "System.Collections");

        /// <summary>MW0048 for what code of one machine changes that every machine shares.</summary>
        public void Write(OperationAnalysisContext context)
        {
            var operation = context.Operation;
            var targets = WrittenBy(operation).ToList();
            if (targets.Count == 0 || Silenced(operation, context.ContainingSymbol) || BlockOf(operation, context.ContainingSymbol) is not { } block)
            {
                return;
            }

            foreach (var target in targets)
            {
                if (Landed(target, new Walk(block)) is { } finding)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rules.SharedWrite, target.Syntax.GetLocation(), finding.Message(finding.Name) + FormulaNote(block, operation.SemanticModel!), finding.Fix));
                }
            }
        }

        /// <summary>The first shared value an operation changes; null when it changes none.</summary>
        private Finding? Written(IOperation operation, Walk walk) =>
            WrittenBy(operation).Select(target => Landed(target, walk) is { } found && !(ownCode && (FillsOnce(target, found) || MakersOwn(found))) ? found : null).FirstOrDefault(found => found != null);

        /// <summary>What an operation writes: an assignment's or an increment's target, a ref or out argument, the event added to, and what a changing call changes.</summary>
        private IEnumerable<IOperation> WrittenBy(IOperation operation) => operation switch
        {
            IDeconstructionAssignmentOperation deconstruction => Elements(deconstruction.Target),
            IAssignmentOperation assignment => new[] { assignment.Target }.Concat(Adopted(assignment.Target, new[] { assignment.Value })),
            IIncrementOrDecrementOperation increment => new[] { increment.Target },
            IEventAssignmentOperation handler => new[] { handler.EventReference },
            IArgumentOperation { Parameter.RefKind: RefKind.Ref or RefKind.Out } argument => new[] { argument.Value },
            IInvocationOperation invocation => ChangedBy(invocation),
            _ => Enumerable.Empty<IOperation>(),
        };

        // The items a deconstruction assigns to, in any depth of tuples.
        private static IEnumerable<IOperation> Elements(IOperation target) =>
            target is ITupleOperation tuple ? tuple.Elements.SelectMany(Elements) : new[] { target };

        /// <summary>
        /// What a call changes: its object, and the arrays a library's call fills (list.CopyTo(array), random.Shuffle(values)
        /// and System.Array's, as Array.Sort(keys, items)). None for any other call.
        /// </summary>
        private IEnumerable<IOperation> ChangedBy(IInvocationOperation invocation)
        {
            var method = invocation.TargetMethod;
            // A SortedSet's Reverse() hands its items out backwards; a List's changes the list.
            if (!Changing.Contains(method.Name) || (method.Name == "Reverse" && !method.ReturnsVoid))
            {
                return Enumerable.Empty<IOperation>();
            }

            var filled = invocation.Arguments
                .Where(argument => argument.Parameter?.Name is "array" or "destinationArray" or "keys" or "items" or "values" or "destination")
                .Select(argument => argument.Value);
            if (method.IsStatic)
            {
                return IsNamed(method.ContainingType, "System.Array") ? filled : Enumerable.Empty<IOperation>();
            }

            if (method.Name == "CopyTo")
            {
                return IsMap(method) ? Enumerable.Empty<IOperation>() : filled;
            }

            if (!IsChanging(method.ContainingType) || invocation.Instance == null)
            {
                return Enumerable.Empty<IOperation>();
            }

            var changed = method.Name == "Shuffle" ? new[] { invocation.Instance }.Concat(filled) : new[] { invocation.Instance };
            return changed.Concat(Adopted(invocation, invocation.Arguments.Select(argument => argument.Value)));
        }

        /// <summary>
        /// The JSON nodes a change to a JSON tree takes in: the values given to a JSON object's or array's Add or indexer,
        /// whose Parent the tree sets (a node is in one tree at most). None for any other change.
        /// </summary>
        private IEnumerable<IOperation> Adopted(IOperation change, IEnumerable<IOperation> values)
        {
            var member = change switch
            {
                IInvocationOperation invocation => (ISymbol)invocation.TargetMethod,
                IPropertyReferenceOperation { Property.IsIndexer: true } indexer => indexer.Property,
                _ => null,
            };
            if (jsonNode == null || member == null || !IsJson(member.ContainingType))
            {
                return Enumerable.Empty<IOperation>();
            }

            return values.Where(value => IsJson(value.Type));
        }

        // Whether a type is a JSON node, or one of its kinds.
        private bool IsJson(ITypeSymbol? type)
        {
            for (var at = type; at != null; at = at.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(at.OriginalDefinition, jsonNode))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The shared value a write to a target lands in: a field, auto-property or event of the map, or a local or
        /// parameter from outside the code being read. The way goes from what is written down to what holds it. Null
        /// when the way ends in something marked [MachineLocal] or made on this machine, or names nothing.
        /// </summary>
        private Finding? Landed(IOperation target, Walk walk)
        {
            ISymbol? named = null;
            var inStruct = false;
            // Whether the way passed into an object a field of the map points to, and the member the way reached this by.
            var into = false;
            ISymbol? onThis = null;
            var passed = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            for (var at = target; at != null;)
            {
                switch (at)
                {
                    case IConversionOperation conversion:
                        at = conversion.Operand;
                        break;
                    case IConditionalAccessInstanceOperation instance:
                        at = Accessed(instance);
                        break;
                    case IArrayElementReferenceOperation element:
                        at = element.ArrayReference;
                        break;
                    case IObjectCreationOperation or ITypeParameterObjectCreationOperation or IArrayCreationOperation or ICollectionExpressionOperation:
                        return null;
                    case IImplicitIndexerReferenceOperation fromEnd:
                        if (at == target && IsWritten(at) && fromEnd.IndexerSymbol is IPropertySymbol indexer && IsMap(indexer))
                        {
                            // Its setter is followed.
                            return null;
                        }

                        at = fromEnd.Instance;
                        break;
                    case IInstanceReferenceOperation self:
                        // A constructor writes its own object, and what it points to only when the constructor made that too.
                        var made = self.ReferenceKind == InstanceReferenceKind.ImplicitReceiver
                            || (walk.Fresh && !into && self.ReferenceKind == InstanceReferenceKind.ContainingTypeInstance)
                            || ConstructorAround(self) is { } constructor && !constructor.Modifiers.Any(SyntaxKind.StaticKeyword) && (!into || OnlyMade(constructor, onThis!));
                        return made ? null : Shared(named ?? MoonwellEvent(target));
                    case ILocalReferenceOperation or IParameterReferenceOperation:
                        var variable = at is ILocalReferenceOperation local ? (ISymbol)local.Local : ((IParameterReferenceOperation)at).Parameter;
                        if (variable is ILocalSymbol { RefKind: not RefKind.None } alias)
                        {
                            // A ref local names what it was made from (a ref reassignment is refused), so a write through it lands there.
                            at = passed.Add(alias) ? RefMadeFrom(alias) : null;
                            break;
                        }

                        var isStruct = TypeOf(variable)?.IsValueType == true;
                        if (!IsInside(variable, walk))
                        {
                            return Shared(isStruct || named == null ? variable : named);
                        }

                        // A local that is its own value (only error CS0165) ends the way, and so does a write to the local itself.
                        if (isStruct || !passed.Add(variable) || (at == target && IsWritten(at)))
                        {
                            return null;
                        }

                        at = variable is ILocalSymbol held ? OnlyValue(held) : null;
                        break;
                    case IMemberReferenceOperation reference:
                        var member = reference.Member;
                        if (IsMachineLocal(member, false) || (member.IsStatic && InOwnStaticConstructor(reference)) || Has(member, inStep))
                        {
                            return null;
                        }

                        // A member of an object made in the code being read, held by a readonly field or a local: nothing else holds it yet.
                        if (ownCode && !member.IsStatic && reference.Instance is not (null or IInstanceReferenceOperation) && IsMade(reference.Instance, walk))
                        {
                            return null;
                        }

                        var holds = HoldsValue(member);
                        if (at == target && IsWritten(at) && member is IPropertySymbol && !holds && (IsMap(member) || (IsMoonwell(member) && !IsChanging(member.ContainingType))))
                        {
                            // Its setter is followed, or it is checked as a member of Moonwell.
                            return null;
                        }

                        if (holds && (named == null || inStruct))
                        {
                            named = member;
                        }

                        into |= holds && !member.ContainingType.IsValueType && reference.Instance is not (null or IInstanceReferenceOperation);
                        onThis = member;
                        inStruct = member.ContainingType.IsValueType;
                        at = reference.Instance;
                        break;
                    default:
                        at = null;
                        break;
                }
            }

            return Shared(named ?? MoonwellEvent(target));
        }

        // An event of Moonwell's subscribed to (a frame's Wheel): it changes what every machine shares, whatever holds the object.
        private ISymbol? MoonwellEvent(IOperation target) =>
            target is IEventReferenceOperation { Event: { } subscribed } && IsMoonwell(subscribed) ? subscribed : null;

        /// <summary>
        /// Whether a member of the object a constructor makes holds only what the constructor makes: the member's initializer
        /// and each value the constructor gives it are a new, as a local that only holds a new of the block.
        /// </summary>
        private bool OnlyMade(ConstructorDeclarationSyntax constructor, ISymbol member)
        {
            member = member.OriginalDefinition;
            var values = member.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax() switch
            {
                VariableDeclaratorSyntax variable => variable.Initializer?.Value,
                PropertyDeclarationSyntax property => property.Initializer?.Value,
                _ => null,
            }).Where(value => value != null).Select(value => value!).ToList();
            var model = compilation.GetSemanticModel(constructor.SyntaxTree);
            foreach (var node in constructor.DescendantNodes())
            {
                var written = node switch
                {
                    AssignmentExpressionSyntax assignment => assignment.Left,
                    ArgumentSyntax { RefKindKeyword.RawKind: not 0 } argument => argument.Expression,
                    _ => null,
                };
                if (written == null || !SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(written).Symbol?.OriginalDefinition, member))
                {
                    continue;
                }

                if (node is not AssignmentExpressionSyntax given || !given.IsKind(SyntaxKind.SimpleAssignmentExpression))
                {
                    return false;
                }

                values.Add(given.Right);
            }

            return values.Count > 0 && values.All(value => compilation.GetSemanticModel(value.SyntaxTree).GetOperation(value) is { } operation
                && Unwrap(operation) is IObjectCreationOperation or IArrayCreationOperation or ICollectionExpressionOperation or IAnonymousObjectCreationOperation);
        }

        private Finding? Shared(ISymbol? symbol)
        {
            if (symbol == null)
            {
                return null;
            }

            var fix = symbol switch
            {
                IEventSymbol => "an event cannot be marked: add to it outside the block",
                ILocalSymbol or IParameterSymbol => "declare it inside the block, or use a [MachineLocal] field",
                _ => "mark it [MachineLocal] if only code of one machine reads it",
            };
            return new Finding(Name(symbol), "is changed", written: Name(symbol), fix: fix, changed: symbol);
        }

        // A field, auto-property or event of the map: what holds a value of its own, which code of one machine may not change.
        private bool HoldsValue(ISymbol member) =>
            IsMap(member) && (member is IFieldSymbol or IEventSymbol || (member is IPropertySymbol property && IsAuto(property)));

        private static bool IsAuto(IPropertySymbol property) =>
            property.ContainingType.GetMembers().OfType<IFieldSymbol>().Any(f => SymbolEqualityComparer.Default.Equals(f.AssociatedSymbol, property));

        // Whether a static member is written in its own class's static constructor, which gives it its first value as an initializer does.
        private static bool InOwnStaticConstructor(IMemberReferenceOperation reference) =>
            ConstructorAround(reference) is { } constructor && constructor.Modifiers.Any(SyntaxKind.StaticKeyword)
            && SymbolEqualityComparer.Default.Equals(reference.SemanticModel!.GetDeclaredSymbol(constructor)?.ContainingType, reference.Member.ContainingType);

        /// <summary>
        /// Whether a local or parameter is declared in the code being read; a setter's value is declared by no code. The
        /// walk keeps the depth of the innermost code that holds it, or -1 when none does: a node followed below that depth
        /// would get another answer where other code is around it, so its result is not kept.
        /// </summary>
        private static bool IsInside(ISymbol variable, Walk walk)
        {
            if (variable.IsImplicitlyDeclared)
            {
                return true;
            }

            for (var i = walk.Code.Count - 1; i >= 0; i--)
            {
                var (code, depth) = walk.Code[i];
                if (variable.DeclaringSyntaxReferences.Any(declared => code.SyntaxTree == declared.SyntaxTree && code.Span.Contains(declared.Span)))
                {
                    walk.Read = System.Math.Min(walk.Read, depth);
                    return true;
                }
            }

            walk.Read = -1;
            return false;
        }

        /// <summary>What a ref local was made from: its initializer's target (ref int r = ref Score gives Score); null for one made otherwise, as by a ref foreach.</summary>
        private IOperation? RefMadeFrom(ILocalSymbol local) =>
            local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: RefExpressionSyntax made }
                ? compilation.GetSemanticModel(made.SyntaxTree).GetOperation(made.Expression)
                : null;

        /// <summary>
        /// A local's one value, when it is given one once: by its initializer, a plain =, or a deconstruction from a tuple
        /// written out (<c>(s, n) = (Scores, 1)</c>, <c>var (s, n) = ...</c>). Null for a local given values more than once,
        /// or one whose value cannot be seen (an out argument, a compound assignment, a deconstruction of anything else).
        /// </summary>
        private IOperation? OnlyValue(ILocalSymbol local)
        {
            if (local.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is not { } declared || BodyOf(declared) is not { } body)
            {
                return null;
            }

            var model = compilation.GetSemanticModel(declared.SyntaxTree);
            var value = declared is VariableDeclaratorSyntax { Initializer.Value: { } initial } ? model.GetOperation(initial) : null;
            var writes = value != null ? 1 : 0;
            foreach (var node in body.DescendantNodes())
            {
                if (node is AssignmentExpressionSyntax { Left: TupleExpressionSyntax or DeclarationExpressionSyntax } && model.GetOperation(node) is IDeconstructionAssignmentOperation deconstruction)
                {
                    Deconstructed(deconstruction.Target, deconstruction.Value, local, ref value, ref writes);
                    continue;
                }

                var written = node switch
                {
                    AssignmentExpressionSyntax assignment => assignment.Left,
                    ArgumentSyntax { RefKindKeyword.RawKind: not 0 } argument => argument.Expression,
                    _ => null,
                };
                if (written != null && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(written).Symbol, local))
                {
                    writes++;
                    value = node is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } plain ? model.GetOperation(plain.Right) : null;
                }
            }

            return writes == 1 ? value : null;
        }

        /// <summary>Counts the writes of a local in a deconstruction's target, keeping the value a tuple written out gives it (null from anything else).</summary>
        private static void Deconstructed(IOperation target, IOperation? value, ILocalSymbol local, ref IOperation? found, ref int writes)
        {
            if (target is IDeclarationExpressionOperation declaration)
            {
                target = declaration.Expression;
            }

            if (target is ITupleOperation tuple)
            {
                var given = value is IConversionOperation { IsImplicit: true } conversion ? conversion.Operand : value;
                var values = given is ITupleOperation literal && literal.Elements.Length == tuple.Elements.Length ? literal : null;
                for (var i = 0; i < tuple.Elements.Length; i++)
                {
                    Deconstructed(tuple.Elements[i], values?.Elements[i], local, ref found, ref writes);
                }
            }
            else if (target is ILocalReferenceOperation reference && SymbolEqualityComparer.Default.Equals(reference.Local, local))
            {
                writes++;
                found = value;
            }
        }

        /// <summary>Whether an operation gives a field or auto-property a value without reading the old one: a plain =, a tuple's assignment or an out argument.</summary>
        private bool IsPlainWrite(IOperation operation, ISymbol member) =>
            (member is IFieldSymbol || (member is IPropertySymbol property && IsMap(property) && IsAuto(property))) && operation.Parent switch
            {
                ISimpleAssignmentOperation assignment => assignment.Target == operation,
                IArgumentOperation { Parameter.RefKind: RefKind.Out } => true,
                ITupleOperation tuple => IsDeconstructed(tuple),
                _ => false,
            };

        // ---- where code runs on one machine ----

        /// <summary>The outermost code around an operation that runs on one machine: a block, or a [MachineLocal] function or member. Null for code of every machine.</summary>
        private SyntaxNode? BlockOf(IOperation operation, ISymbol container)
        {
            var model = operation.SemanticModel!;
            SyntaxNode? block = null;
            for (var node = operation.Syntax; node != null; node = node.Parent)
            {
                if ((node is ExpressionSyntax expression && InLocalPosition(expression, model, localParameters.Value))
                    || (node is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax && DeclaredBy(node, model) is { } function && Has(function, machineLocal)))
                {
                    block = node;
                }

                if (node is MemberDeclarationSyntax)
                {
                    return Has(container, machineLocal) ? node : block;
                }
            }

            return block;
        }

        /// <summary>Whether an operation runs on one machine: inside Local.For's action (or a delegate that ends there), or in a [MachineLocal] method.</summary>
        private bool IsLocal(IOperation operation, ISymbol container) =>
            IsLocal(operation.Syntax, operation.SemanticModel!, localParameters.Value, container);

        private bool IsLocal(SyntaxNode start, SemanticModel model, HashSet<IParameterSymbol> parameters, ISymbol? container)
        {
            for (var node = start; node != null; node = node.Parent)
            {
                if (node is ExpressionSyntax expression && InLocalPosition(expression, model, parameters))
                {
                    return true;
                }

                if (node is LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax
                    && DeclaredBy(node, model) is { } function && Has(function, machineLocal))
                {
                    return true;
                }

                if (node is MemberDeclarationSyntax member)
                {
                    container ??= model.GetDeclaredSymbol(member);
                    break;
                }
            }

            return Has(container, machineLocal);
        }

        /// <summary>
        /// Whether an expression is a delegate that runs on one machine: Local.For's action, or an argument for a
        /// parameter that ends there.
        /// </summary>
        private bool InLocalPosition(ExpressionSyntax expression, SemanticModel model, HashSet<IParameterSymbol> parameters)
        {
            SyntaxNode node = expression;
            while (node.Parent is ParenthesizedExpressionSyntax or CastExpressionSyntax
                   || node.Parent is PostfixUnaryExpressionSyntax postfix && postfix.IsKind(SyntaxKind.SuppressNullableWarningExpression)
                   || node.Parent is ConditionalExpressionSyntax choice && choice.Condition != node
                   || node.Parent is BinaryExpressionSyntax coalesce && coalesce.IsKind(SyntaxKind.CoalesceExpression))
            {
                node = node.Parent;
            }

            // hud.Show = lambda and hud.Shown += lambda give it to the setter's or adder's value.
            if (node.Parent is AssignmentExpressionSyntax assignment && assignment.Right == node)
            {
                return parameters.Count > 0 && ValueOf(model.GetSymbolInfo(assignment.Left).Symbol, assignment.Kind()) is { } value && parameters.Contains(Canonical(value));
            }

            if (node.Parent is not ArgumentSyntax argument || argument.Parent is not BaseArgumentListSyntax list || list.Parent == null)
            {
                return false;
            }

            if (model.GetSymbolInfo(list.Parent).Symbol is not IMethodSymbol method || ParameterOf(method, argument, list) is not { } parameter)
            {
                return false;
            }

            if (method.ReducedFrom is { } extension)
            {
                // Called as an extension (x.Ext(...)): the parameters leave out this.
                method = extension;
                parameter = extension.Parameters[parameter.Ordinal + 1];
            }

            if (IsFormula(parameter))
            {
                return true;
            }

            if (RunsItsActionLocally(method))
            {
                return parameter.Ordinal == 1;
            }

            return parameters.Count > 0 && parameters.Contains(Canonical(parameter));
        }

        // The value parameter of the accessor an assignment runs: a property's setter for =, an event's adder for +=, its remover for -=.
        private static IParameterSymbol? ValueOf(ISymbol? assigned, SyntaxKind kind) => (assigned, kind) switch
        {
            (IPropertySymbol property, SyntaxKind.SimpleAssignmentExpression) => property.SetMethod?.Parameters.LastOrDefault(),
            (IEventSymbol handled, SyntaxKind.AddAssignmentExpression) => handled.AddMethod?.Parameters.LastOrDefault(),
            (IEventSymbol handled, SyntaxKind.SubtractAssignmentExpression) => handled.RemoveMethod?.Parameters.LastOrDefault(),
            _ => null,
        };

        // The parameter an argument is for: by its name, else by its place (the last one when it is params).
        private static IParameterSymbol? ParameterOf(IMethodSymbol method, ArgumentSyntax argument, BaseArgumentListSyntax list)
        {
            if (argument.NameColon != null)
            {
                return method.Parameters.FirstOrDefault(p => p.Name == argument.NameColon.Name.Identifier.ValueText);
            }

            var index = list.Arguments.IndexOf(argument);
            if (index < method.Parameters.Length)
            {
                return method.Parameters[index];
            }

            return method.Parameters.Length > 0 && method.Parameters[method.Parameters.Length - 1].IsParams ? method.Parameters[method.Parameters.Length - 1] : null;
        }

        /// <summary>
        /// The delegate parameters of the map's methods and local functions whose delegate runs on one machine: one
        /// given to Local.For or to another such parameter, or called or passed on inside Local.For. Found by repeating
        /// until nothing changes, so the order of the code does not matter.
        /// </summary>
        private HashSet<IParameterSymbol> FindLocalParameters()
        {
            var uses = new Dictionary<IParameterSymbol, List<(IdentifierNameSyntax Name, SemanticModel Model)>>(SymbolEqualityComparer.Default);
            foreach (var tree in CodeTrees)
            {
                SemanticModel? model = null;
                foreach (var syntax in tree.GetRoot().DescendantNodes())
                {
                    // A parameter's uses are in its method, local function or type; a setter's or adder's value's in the accessor.
                    var scope = syntax switch
                    {
                        ParameterSyntax { Type: not null, Parent.Parent: BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax or TypeDeclarationSyntax } declared => declared.Parent?.Parent,
                        AccessorDeclarationSyntax accessor when accessor.Keyword.Kind() is SyntaxKind.SetKeyword or SyntaxKind.InitKeyword or SyntaxKind.AddKeyword or SyntaxKind.RemoveKeyword => accessor,
                        _ => null,
                    };
                    if (scope == null)
                    {
                        continue;
                    }

                    model ??= compilation.GetSemanticModel(tree);
                    var declaredSymbol = model.GetDeclaredSymbol(syntax);
                    if ((declaredSymbol as IParameterSymbol ?? (declaredSymbol as IMethodSymbol)?.Parameters.LastOrDefault()) is not { Type.TypeKind: TypeKind.Delegate } parameter)
                    {
                        continue;
                    }

                    // A partial method's two parts share one list, under the part its callers call.
                    var key = Canonical(parameter);
                    if (!uses.TryGetValue(key, out var list))
                    {
                        uses[key] = list = new List<(IdentifierNameSyntax, SemanticModel)>();
                    }

                    foreach (var name in scope.DescendantNodes().OfType<IdentifierNameSyntax>())
                    {
                        if (name.Identifier.ValueText == parameter.Name && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, parameter))
                        {
                            list.Add((name, model));
                        }
                    }
                }
            }

            var local = new HashSet<IParameterSymbol>(SymbolEqualityComparer.Default);
            bool changed;
            do
            {
                changed = false;
                foreach (var pair in uses)
                {
                    if (local.Contains(pair.Key))
                    {
                        continue;
                    }

                    foreach (var (name, model) in pair.Value)
                    {
                        // a.Invoke as a method group is a.
                        ExpressionSyntax used = name.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Invoke" } invoke && invoke.Expression == name && invoke.Parent is not InvocationExpressionSyntax ? invoke : name;
                        if (InLocalPosition(used, model, local) || ((IsCalled(name) || used.Parent is ArgumentSyntax) && IsLocal(name, model, local, null)))
                        {
                            local.Add(pair.Key);
                            changed = true;
                            break;
                        }
                    }
                }
            }
            while (changed);

            return local;
        }

        /// <summary>Whether a name of a delegate is called: a(), a.Invoke(), a?.Invoke().</summary>
        private static bool IsCalled(ExpressionSyntax name) => name.Parent switch
        {
            InvocationExpressionSyntax invocation => invocation.Expression == name,
            MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Invoke" } access => access.Expression == name && access.Parent is InvocationExpressionSyntax,
            ConditionalAccessExpressionSyntax { WhenNotNull: InvocationExpressionSyntax { Expression: MemberBindingExpressionSyntax { Name.Identifier.ValueText: "Invoke" } } } access => access.Expression == name,
            _ => false,
        };

        /// <summary>
        /// MW0039 for a delegate given to Local.For, or to a parameter that ends there, that the analyzer cannot follow;
        /// MW0040 for such a parameter called where it runs on every machine.
        /// </summary>
        public void Delegates(OperationAnalysisContext context)
        {
            var operation = context.Operation;
            if (Silenced(operation, context.ContainingSymbol))
            {
                return;
            }

            if (operation is IArgumentOperation { Parameter: { } parameter } argument && parameter.Type.TypeKind == TypeKind.Delegate
                && (IsLocalForAction(parameter) || localParameters.Value.Contains(Canonical(parameter)) || (MayRun(parameter) && IsLocal(operation, context.ContainingSymbol)))
                && !Followable(argument.Value))
            {
                context.ReportDiagnostic(UnfollowedAt(Unwrap(argument.Value).Syntax));
            }

            // hud.Show = actions[0], where the setter gives its value to Local.For.
            var assigned = operation switch
            {
                ISimpleAssignmentOperation { Target: IPropertyReferenceOperation property, Value: { } given } => (property.Property.SetMethod?.Parameters.LastOrDefault(), given),
                IEventAssignmentOperation { EventReference: IEventReferenceOperation handled, HandlerValue: { } given } handler =>
                    ((handler.Adds ? handled.Event.AddMethod : handled.Event.RemoveMethod)?.Parameters.LastOrDefault(), given),
                _ => (null, null),
            };
            if (assigned is ({ } valueParameter, { } assignedValue) && localParameters.Value.Contains(Canonical(valueParameter)) && !Followable(assignedValue))
            {
                context.ReportDiagnostic(UnfollowedAt(Unwrap(assignedValue).Syntax));
            }

            if (operation is IParameterReferenceOperation reference && localParameters.Value.Contains(Canonical(reference.Parameter))
                && reference.Syntax is ExpressionSyntax name && !IsLocal(operation, context.ContainingSymbol))
            {
                var where = IsCalled(name) ? "here it runs on every machine; call it only inside Local.For"
                    : IsPassedOn(reference) ? "here it is passed on to code that may run it on every machine; pass it only to Local.For"
                    : null;
                if (where != null)
                {
                    context.ReportDiagnostic(Diagnostic.Create(Rules.OneMachineCode, reference.Syntax.GetLocation(), reference.Parameter.Name,
                        "is given to Local.For, so the code given for it is checked as code of one machine, and " + where));
                }
            }
        }

        // MW0039 at a delegate the analyzer cannot follow.
        private static Diagnostic UnfollowedAt(SyntaxNode value)
        {
            var finding = new Finding(value.ToString(), Unfollowed, true);
            return Diagnostic.Create(Rules.Unfollowed, value.GetLocation(), finding.Message(value.ToString()), finding.Fix);
        }

        /// <summary>Whether a delegate leaves for other code: given as an argument, kept in a field, property or event, or returned. A local it is kept in is left alone.</summary>
        private static bool IsPassedOn(IOperation value)
        {
            var up = value.Parent;
            while (up is IConversionOperation or IDelegateCreationOperation)
            {
                value = up;
                up = up.Parent;
            }

            return up switch
            {
                IArgumentOperation or IReturnOperation or IFieldInitializerOperation or IPropertyInitializerOperation => true,
                IAssignmentOperation assignment => assignment.Value == value && assignment.Target is not ILocalReferenceOperation,
                IEventAssignmentOperation handler => handler.HandlerValue == value,
                _ => false,
            };
        }

        /// <summary>MW0040 for [MachineLocal] on an override or an interface implementation, which is called on every machine.</summary>
        public void Placement(SymbolAnalysisContext context)
        {
            var symbol = context.Symbol;
            if (symbol.IsImplicitlyDeclared || machineLocal == null || Has(symbol, syncUnchecked)
                || !symbol.GetAttributes().Any(a => SymbolEqualityComparer.Default.Equals(a.AttributeClass, machineLocal)))
            {
                return;
            }

            ISymbol? above = symbol switch
            {
                IMethodSymbol method => method.OverriddenMethod,
                IPropertySymbol property => property.OverriddenProperty,
                _ => null,
            };
            var how = "overrides";
            if (above == null && symbol.ContainingType != null)
            {
                above = Implemented(symbol).FirstOrDefault(i => !(IsMap(i) && Has(i, machineLocal)));
                how = "implements";
            }

            if (above != null && !(IsMap(above) && Has(above, machineLocal)) && symbol.Locations.FirstOrDefault() is { IsInSource: true } location)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rules.OneMachineCode, location, Name(symbol),
                    "is [MachineLocal], but it " + how + " " + Name(above) + ", which is called on every machine; put its machine-local code in Local.For(player, ...)"));
            }
        }

        // The interface members a method or property implements.
        private static IEnumerable<ISymbol> Implemented(ISymbol symbol)
        {
            var explicitly = symbol switch
            {
                IMethodSymbol method => method.ExplicitInterfaceImplementations.Cast<ISymbol>(),
                IPropertySymbol property => property.ExplicitInterfaceImplementations,
                _ => Enumerable.Empty<ISymbol>(),
            };
            foreach (var member in explicitly)
            {
                yield return member;
            }

            foreach (var face in symbol.ContainingType.AllInterfaces)
            {
                foreach (var member in face.GetMembers(symbol.Name))
                {
                    if (SymbolEqualityComparer.Default.Equals(symbol.ContainingType.FindImplementationForInterfaceMember(member), symbol))
                    {
                        yield return member;
                    }
                }
            }
        }

        /// <summary>MW0040 for a [MachineLocal] lambda given to a method or event that runs it on every machine.</summary>
        public void LambdaPlacement(OperationAnalysisContext context)
        {
            var lambda = (IAnonymousFunctionOperation)context.Operation;
            if (!Has(lambda.Symbol, machineLocal) || Silenced(lambda, context.ContainingSymbol))
            {
                return;
            }

            IOperation value = lambda;
            var up = lambda.Parent;
            while (up is IDelegateCreationOperation or IConversionOperation)
            {
                value = up;
                up = up.Parent;
            }

            var where = up switch
            {
                IArgumentOperation { Parameter: { } parameter } when !IsLocalForAction(parameter) && !localParameters.Value.Contains(Canonical(parameter)) =>
                    "is given to " + Name(parameter.ContainingSymbol),
                IEventAssignmentOperation { Adds: true, EventReference: IEventReferenceOperation reference } => "is added to " + Name(reference.Event),
                _ => null,
            };
            if (where != null)
            {
                context.ReportDiagnostic(Diagnostic.Create(Rules.OneMachineCode, lambda.Syntax.GetLocation(), "[MachineLocal] lambda",
                    where + ", which runs it on every machine; put its machine-local code in Local.For(player, ...)"));
            }
        }

        private bool IsLocalForAction(IParameterSymbol parameter) =>
            IsFormula(parameter) || (parameter.Ordinal == 1 && parameter.ContainingSymbol is IMethodSymbol method && RunsItsActionLocally(method));

        /// <summary>
        /// Whether a parameter is a stat's formula, Stat.Formula's read: a map's delegate that every read of the stat runs, on
        /// one machine when the stat is read inside Local.For, so it is checked as a block is: it may read, not change the game.
        /// </summary>
        private bool IsFormula(IParameterSymbol parameter) =>
            statFormula != null && parameter.Ordinal == 0 && parameter.ContainingSymbol is IMethodSymbol method
            && SymbolEqualityComparer.Default.Equals(method.OriginalDefinition, statFormula);

        /// <summary>Whether code runs a formula's own read function, the one Moonwell gives it, which only reads a stat.</summary>
        private bool IsFormulaRead(IOperation receiver) =>
            Unwrap(receiver) is IParameterReferenceOperation { Parameter.ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } lambda } read
            && read.SemanticModel is { } model && lambda.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is ExpressionSyntax written
            && InFormula(written, model);

        // Whether a lambda or method group is given as a stat's formula.
        private bool InFormula(SyntaxNode? block, SemanticModel model) =>
            block is ExpressionSyntax { Parent: ArgumentSyntax { Parent: BaseArgumentListSyntax { Parent: { } call } list } argument }
            && model.GetSymbolInfo(call).Symbol is IMethodSymbol method && ParameterOf(method, argument, list) is { } parameter && IsFormula(parameter);

        // What a diagnostic in a stat's formula adds to its message.
        private string FormulaNote(SyntaxNode? block, SemanticModel model) =>
            InFormula(block, model) ? ", in a stat's formula, which runs wherever the stat is read, inside Local.For too" : string.Empty;

        /// <summary>Whether a method runs its second argument on one machine: Local.For, and a scope's Share.</summary>
        private bool RunsItsActionLocally(IMethodSymbol method)
        {
            var definition = method.OriginalDefinition;
            return (localFor != null && SymbolEqualityComparer.Default.Equals(definition, localFor))
                || shares.Any(share => SymbolEqualityComparer.Default.Equals(definition, share));
        }
    }
}
