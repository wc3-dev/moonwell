using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for C# that CSharp.lua wrote wrong until the fork's 2.0.4-moonwell.10: a lambda leaving a temporary as a
    /// statement (C28), a return with code after it (C29), a continue inside a switch (C30), a primary constructor's
    /// parameters (C25, C31), two object initializers in one statement and a foreach left early over an iterator (C25);
    /// until 2.0.4-moonwell.11, a field named as a base class's private field (C32); and until 2.0.4-moonwell.12, a local
    /// function used above its declaration (C36), a return after a using declaration (C37), a nullable struct compared
    /// with null (C38), patterns in a switch statement (C39) and the negation of a negative constant (C40); and until
    /// 2.0.4-moonwell.13, a conditional added to an element or a property (C42). PatternCases and UsingCases hold those of
    /// 2.0.4-moonwell.14. Until 2.0.4-moonwell.31: a using declaration and then a local function in a loop left by break or
    /// continue (C69), a generic local function called with its type arguments (C70), named arguments run in the order
    /// written (C71), an int's &lt;&lt; by 32 or more and its &gt;&gt;&gt; (C72), and a generic class written before its
    /// generic base from another namespace (C73). Until 2.0.4-moonwell.32: a local named like a member the Lua keeps in a
    /// local of its class's code (C81), a private static auto-property named through its class (C82), a parameter left out
    /// in five calls (C83), an int made a float in four places (C84), a type parameter's struct value copied (C85), an
    /// overriding field-like event (C86), members named like the core's keys (C87), an operator taking nullables (C88), an
    /// interpolated string handler of the map's own (C89), a derived record's deconstruction (C90) and
    /// StringBuilder.Append(provider, $"...") (C91). Until 2.0.4-moonwell.33: a record's members named as the Lua could not
    /// hold them (C93), a primary constructor's parameters, nested types and enum members named like the core's keys (C87),
    /// types declared inside a record (C100), a generic type's statics named through it (C92), and a char or enum cast to
    /// object and joined to text (C101). Until 2.0.4-moonwell.34: a generic type naming itself in its base list (C107), a
    /// generic type's nested type reading the outer's statics (C115) and a primary constructor's parameter whose default is no
    /// literal (C116).
    /// The build's line marks put a comment after a loop body's last return, which is the shape C29 was found in.
    /// </summary>
    public static class CompilerCases
    {
        /// <summary>A lambda that returns nothing, with an expression body calling a method with an out argument.</summary>
        public static void OutDiscardLambda(FakeWorld world)
        {
            var calls = new List<string>();
            Action discard = () => Stand(calls, out _);
            discard();
            Action<int> declared = n => Stand(calls, out var kept);
            declared(1);
            Action created = () => new Holder { Count = 2 };
            created();
            Expect.Equal(2, calls.Count, "both lambdas ran");
        }

        /// <summary>A loop with a continue whose last statement is a return, and a for loop written as a while.</summary>
        public static void ReturnLastInLoop(FakeWorld world)
        {
            var items = new List<int> { 0, 0, 3, 4 };
            Expect.Equal(3, FirstNonZero(items), "a foreach with a continue");
            Expect.Equal(2, FirstEven(9), "a for loop with a step");
        }

        /// <summary>A continue inside a switch skips the rest of the loop body.</summary>
        public static void ContinueInSwitch(FakeWorld world)
        {
            var seen = "";
            for (var n = 1; n <= 3; n++)
            {
                switch (n)
                {
                    case 2:
                        continue;
                }

                seen += n;
            }

            Expect.Equal("13", seen, "2 is skipped");
        }

        /// <summary>A primary constructor's parameter read by an initializer and passed to a base class.</summary>
        public static void PrimaryConstructors(FakeWorld world)
        {
            Expect.Equal(5, new Initialized(5).Value, "a field initializer");
            var derived = new NamedDerived("q");
            Expect.Equal("q!", derived.FromBase(), "the base class's parameter");
            Expect.Equal("q", derived.FromDerived(), "the derived class's parameter of the same name");
        }

        /// <summary>A derived class's field and its base class's private field of the same name are two fields.</summary>
        public static void PrivateBaseFields(FakeWorld world)
        {
            var counted = new CountedDerived();
            counted.Add();
            Expect.Equal(1, counted.Count, "the base class's count");
            Expect.Equal(100, counted.Own, "the derived class's count");
        }

        /// <summary>Two object initializers read in one statement keep their own objects.</summary>
        public static void InitializerTemporaries(FakeWorld world)
        {
            Expect.Equal("1 2", new Holder { Count = 1 }.Count + " " + new Holder { Count = 2 }.Count, "two initializers");
        }

        /// <summary>A foreach left by a break or a return runs the iterator's finally.</summary>
        public static void ForeachDisposes(FakeWorld world)
        {
            var log = new List<string>();
            foreach (var n in Numbers(log))
            {
                break;
            }

            Expect.Equal(1, log.Count, "a break");
            Expect.Equal(2, FirstOf(log), "the value a return gives");
            Expect.Equal(2, log.Count, "a return");
        }

        /// <summary>Local functions called above their declaration: plain, recursive, two that call each other, one with a local.</summary>
        public static void LocalFunctionBeforeDeclaration(FakeWorld world)
        {
            var scale = 3;
            Expect.Equal(5, Add(2, 3), "a call above the declaration");
            Expect.Equal(120, Factorial(5), "a recursive one");
            Expect.Equal(true, IsEven(10), "two that call each other");
            Expect.Equal(6, Scale(2), "one that reads a local declared above the call");

            int Add(int a, int b) => a + b;

            int Factorial(int n) => n <= 1 ? 1 : n * Factorial(n - 1);

            bool IsEven(int n) => n == 0 || IsOdd(n - 1);

            bool IsOdd(int n) => n != 0 && IsEven(n - 1);

            int Scale(int value) => value * scale;
        }

        /// <summary>A return inside an if, a loop or a switch after a using declaration gives its value.</summary>
        public static void UsingDeclarationReturns(FakeWorld world)
        {
            var log = new List<string>();
            Expect.Equal(1, ReturnInIf(log, true), "a return inside an if");
            Expect.Equal(2, ReturnInIf(log, false), "the return after it");
            Expect.Equal(5, ReturnInLoop(log, new List<int> { 1, 5, 7 }), "a return inside a loop");
            Expect.Equal("one", ReturnInSwitch(log, 1), "a return inside a switch");
            Expect.Equal(4, log.Count, "each one disposed");
        }

        /// <summary>A nullable struct with its own == compared with null, on either side.</summary>
        public static void NullableEqualsNull(FakeWorld world)
        {
            Vector2? none = null;
            Vector2? some = new Vector2(1f, 2f);
            Expect.Equal(true, none == null, "null == null");
            Expect.Equal(false, none != null, "null != null");
            Expect.Equal(false, some == null, "a value == null");
            Expect.Equal(true, null != some, "null != a value");
            Expect.Equal(true, some == new Vector2(1f, 2f), "a value == the same value");
        }

        /// <summary>Relational, not, parenthesized and property patterns in a switch statement's case labels.</summary>
        public static void SwitchStatementPatterns(FakeWorld world)
        {
            Expect.Equal("neg small big zero", Size(-3) + " " + Size(3) + " " + Size(9) + " " + Size(0), "relational patterns");
            Expect.Equal("low out mid", Range(2) + " " + Range(12) + " " + Range(5), "or, not and parentheses");
            Expect.Equal("nine", Inner(new Holder { Next = new Holder { Count = 9 } }), "an extended property pattern");
            Expect.Equal("not three", Inner(new Holder { Count = 4 }), "not inside a property pattern");
            Expect.Equal("none", Inner(null), "a property pattern does not match null");
        }

        /// <summary>A minus before a negative constant.</summary>
        public static void NegatedNegativeConstant(FakeWorld world)
        {
            var single = -NegativeSingle;
            var integer = -NegativeInteger;
            Expect.Near(2f, single, "a float constant");
            Expect.Equal(5, integer, "an int constant");
        }

        /// <summary>A conditional on the right of a compound assignment to an array element, a list's and a property.</summary>
        public static void CompoundConditional(FakeWorld world)
        {
            var yes = true;
            var counts = new int[2];
            counts[0] += yes ? 1 : 0;
            counts[1] -= yes ? 2 : 0;
            var list = new List<int> { 5 };
            list[0] *= yes ? 2 : 3;
            var holder = new CountHolder();
            holder.Count += yes ? 4 : 0;
            Expect.Equal(1, counts[0], "an array element");
            Expect.Equal(-2, counts[1], "an array element, subtracted");
            Expect.Equal(10, list[0], "a list's element");
            Expect.Equal(4, holder.Count, "a property");
        }

        /// <summary>
        /// Two using var in one block are disposed last first, as C# does. The Lua cases are marked as a map is, and the marker
        /// between them keeps them from the fork's joined form, which is right too since CoreSystem 2.0.3-moonwell.6 (BL6, C44).
        /// </summary>
        public static void TwoUsingDeclarations(FakeWorld world)
        {
            var log = new List<string>();
            DisposesTwo(log);
            Expect.Equal("body,second,first", string.Join(",", log), "the order");
        }

        private static void DisposesTwo(List<string> log)
        {
            using var first = new Labelled(log, "first");
            using var second = new Labelled(log, "second");
            log.Add("body");
        }

        /// <summary>A loop body with a using declaration and then a local function, left by break or continue (C69, 2.0.4-moonwell.31).</summary>
        public static void UsingThenLocalFunctionInLoop(FakeWorld world)
        {
            var log = new List<string>();
            for (var i = 0; i < 5; i++)
            {
                using var logged = new Labelled(log, "d" + i);
                int Twice() => i * 2;
                if (i == 1)
                {
                    continue;
                }

                if (i == 3)
                {
                    break;
                }

                log.Add("b" + Twice());
            }

            Expect.Equal("b0,d0,d1,b4,d2,d3", string.Join(",", log), "a for loop with continue and break");
            log.Clear();
            foreach (var n in new[] { 1, 2, 3 })
            {
                using var logged = new Labelled(log, "d" + n);
                string Name() => "f" + n;
                if (n == 2)
                {
                    continue;
                }

                log.Add(Name());
            }

            Expect.Equal("f1,d1,d2,f3,d3", string.Join(",", log), "a foreach with continue");
        }

        /// <summary>A generic local function called with its type arguments (C70, 2.0.4-moonwell.31), and a static one.</summary>
        public static void GenericLocalFunction(FakeWorld world)
        {
            T Pick<T>(T a, T b) => a;

            static T Second<T>(T a, T b) => b;

            Expect.Equal(1, Pick<int>(1, 2), "called with its type argument");
            Expect.Equal("x", Pick<string>("x", "y"), "with another type argument");
            Func<int> later = () => Pick<int>(3, 4);
            Expect.Equal(3, later(), "inside a lambda");
            Expect.Equal(6, Second<int>(5, 6), "a static one with its type argument");
            Expect.Equal(8, Second(7, 8), "a static one with its type argument inferred");
        }

        /// <summary>Named arguments written out of order run in the order written (C71, 2.0.4-moonwell.31): they ran in the parameters' order.</summary>
        public static void NamedArgumentOrder(FakeWorld world)
        {
            var log = new List<string>();
            int Next(string tag)
            {
                log.Add(tag);
                return log.Count - 1;
            }

            Expect.Equal("1,0", Joined(b: Next("b"), a: Next("a")), "a method's");
            Expect.Equal("b,a", string.Join(",", log), "a method's, in the order written");
            log.Clear();
            Expect.Equal("1,2,0", Joined3(c: Next("c"), a: Next("a"), b: Next("b")), "three");
            Expect.Equal("c,a,b", string.Join(",", log), "three, in the order written");
            log.Clear();
            Expect.Equal(11, Math.Max(val2: Next("b"), val1: Next("a") + 10), "a library method's");
            Expect.Equal("b,a", string.Join(",", log), "a library method's, in the order written");
            log.Clear();
            Expect.Equal("1,0", new Ordered(b: Next("b"), a: Next("a")).Text, "a constructor's");
            Expect.Equal("b,a", string.Join(",", log), "a constructor's, in the order written");
        }

        /// <summary>An int's &lt;&lt; takes its count mod 32 (C72, 2.0.4-moonwell.31), as its &gt;&gt; does since 2.0.4-moonwell.18.</summary>
        public static void ShiftLeftCount(FakeWorld world)
        {
            int one = 1, three = 3, n = 33, big = 68, minus = -30, whole = 32;
            Expect.Equal(2, one << n, "a count of 33");
            Expect.Equal(16, one << big, "a count of 68");
            Expect.Equal(4, one << minus, "a negative count");
            Expect.Equal(3, three << whole, "a count of 32");
            var f = 1;
            f <<= n;
            Expect.Equal(2, f, "<<=");
        }

        /// <summary>An int's &gt;&gt;&gt; shifts in zeros from bit 31, its count mod 32 (C72, 2.0.4-moonwell.31): it was written into the Lua as it stands, which did not load.</summary>
        public static void UnsignedShift(FakeWorld world)
        {
            int negative = -8, positive = 100, n = 33, zero = 0;
            Expect.Equal(2147483644, negative >>> 1, "a negative by 1");
            Expect.Equal(15, negative >>> 28, "by 28");
            Expect.Equal(2147483644, negative >>> n, "a count of 33");
            Expect.Equal(-8, negative >>> zero, "a count of 0");
            Expect.Equal(25, positive >>> 2, "a positive");
            var h = -16;
            h >>>= 2;
            Expect.Equal(1073741820, h, ">>>=");
        }

        /// <summary>A generic class written before its generic base from another namespace (C73, 2.0.4-moonwell.31): the script stopped as it set its types up.</summary>
        public static void GenericBaseFromAnotherNamespace(FakeWorld world)
        {
            Expect.Equal("TaggedNumber:Tagged:Pair number", new TaggedNumber().Name(), "the class and its bases");
            Expect.True(TaggedPlain.Made(), "a type of the base's namespace made below them");
        }

        /// <summary>
        /// A local, parameter, lambda parameter, local function, pattern, foreach or catch variable named like a member the
        /// Lua keeps in a local of its class's code (C81, 2.0.4-moonwell.32): it hid the member, so Shadows.count was left
        /// unchanged and Shadows.Abs(-5) ran the local function. MW0059 rejected these until then.
        /// </summary>
        public static void LocalNamedLikeMember(FakeWorld world)
        {
            Shadows.Reset();
            Expect.Equal("4 4", Shadows.Set(4), "a parameter named like a private static field");
            Expect.Equal("5 1 7 2", Shadows.Parameters(1, 2), "parameters named like a private static readonly field and a public one");
            Expect.Equal("995 5 2003 6 3 3001 a 4000 21", Shadows.LocalFunctions(), "local functions named like methods and a getter");
            Expect.Equal("9 4 5 4 4 6 12 x 8", Shadows.Locals(), "a local, a lambda's parameter, a pattern, a foreach and a catch variable");
            Expect.Equal("995 5", Shadows.Inner.Run(), "a local function in a nested class named like the outer class's method");
            Expect.Equal("5 5 1003 6", new ShadowGrid().Run(), "a local named set beside an indexer, and a local function named like an instance method");
            Expect.Equal("1000 1", Shadows.EventAdd(), "a local function named like an event's add");
        }

        /// <summary>A private static auto-property and field-like event named through their class inside it (C82, 2.0.4-moonwell.32): the read was nil.</summary>
        public static void PrivateStaticThroughClass(FakeWorld world)
        {
            Expect.Equal("3 3 n 9 9 1", KeptThroughClass.Run(), "read, written, added to and raised through the class");
        }

        /// <summary>
        /// A parameter left out gets its default in five calls that gave none (C83, 2.0.4-moonwell.32): the base constructor
        /// called without naming it, the one a class without a constructor calls, new Part { } without brackets, an indexer
        /// read through ?[ and one set in an object initializer.
        /// </summary>
        public static void LeftOutDefaults(FakeWorld world)
        {
            Expect.Equal("1.5:3", new DefaultWheel().Seen, "the implicit base constructor call");
            Expect.Equal("1.5:3", new DefaultBare().Seen, "a class with no constructor");
            Expect.Equal("n7!", new DefaultFromSeveral().Seen, "the base constructor C# picks");
            Expect.Equal("1.5:3", new DefaultPart { Count = 1 }.Seen, "new Part { } without brackets");
            var table = new DefaultTable();
            DefaultTable? none = null;
            Expect.Equal("3:4", table?[3], "an indexer read through ?[");
            Expect.Equal("none", none?[3] ?? "none", "?[ on null");
            Expect.Equal("a1:4", new DefaultTable { [1] = "a" }.Seen, "an indexer set in an object initializer");
        }

        /// <summary>
        /// An int made a float where C# makes it one (C84, 2.0.4-moonwell.32): an enum cast to float, an int given to a user
        /// conversion taking a float, float.Parse of a whole number, and the elements of a collection expression of floats. Each
        /// stayed an integer, whose product past the integer's range wraps where a float's grows.
        /// </summary>
        public static void IntegerMadeFloat(FakeWorld world)
        {
            var level = FloatLevel.High;
            Expect.True(Grows((float)level), "an enum cast to float");
            Metres given = 50000;
            var count = 50000;
            Metres converted = count;
            Expect.True(Grows(given.Value) && Grows(converted.Value) && Grows(((Metres)count).Value), "an int given to a conversion taking a float");
            Expect.True(Grows(float.Parse("50000")), "float.Parse of a whole number");
            float.TryParse("50000", out var parsed);
            Expect.True(Grows(parsed), "float.TryParse of a whole number");
            List<float> listed = [50000, 2];
            float[] array = [50000];
            Expect.True(Grows(listed[0]) && Grows(array[0]), "a collection expression of floats");
        }

        /// <summary>
        /// A value of a type parameter that may be a struct is a copy where C# copies a struct (C85, 2.0.4-moonwell.32): given
        /// to a method or a delegate, put in a local, returned or stored. A change through the copy reached the original. A
        /// class, and a struct held as an interface, are still shared.
        /// </summary>
        public static void TypeParameterCopies(FakeWorld world)
        {
            var counter = new CopyCounter();
            Expect.Equal("1 1 0", Copies.InLambda(counter) + " " + counter.N, "given to a delegate");
            Expect.Equal("0 1", Copies.LocalCopy(new CopyCounter()), "put in a local");
            Expect.Equal("1 1 0", Copies.PassedOn(counter) + " " + counter.N, "given to a method");
            var back = Copies.Returned(counter);
            back.Bump();
            Expect.Equal("1 0", back.N + " " + counter.N, "returned");
            Expect.Equal("0 0 1", Copies.Stored(new CopyCounter()), "stored in a list and read back");
            var box = new CounterBox();
            Expect.Equal("1 2 2", Copies.InLambda(box) + " " + box.N, "a class is shared");
            IBump boxed = new CopyCounter();
            Expect.Equal("1 2 2", Copies.PassedOn(boxed) + " " + boxed.Value, "a struct held as an interface is shared");
        }

        /// <summary>An event overriding an abstract or virtual field-like event keeps its handlers (C86, 2.0.4-moonwell.32): its raise read none.</summary>
        public static void OverridingFieldEvent(FakeWorld world)
        {
            var count = 0;
            var button = new PressButton();
            EventSource source = button;
            source.Fired += () => count += 10;
            button.Fired += () => count += 1;
            button.Press();
            Expect.Equal(11, count, "an override of an abstract event");
            var total = 0;
            var derived = new DerivedRaiser();
            BaseRaiser plain = derived;
            plain.Changed += n => total += n;
            derived.Changed += n => total += n * 100;
            derived.RaiseOwn(2);
            Expect.Equal(202, total, "an override of a virtual event");
        }

        /// <summary>
        /// Members named like the keys the core keeps in a type's table (C87, 2.0.4-moonwell.32): a static field named class
        /// read in a static constructor, default(T) of a class with a field named default, base, static, interface,
        /// __assembly__ and __metatable members, a struct's __pairs. Each stopped the script or failed where it was used. MW0044
        /// rejected most of them until then.
        /// </summary>
        public static void MembersNamedLikeCoreKeys(FakeWorld world)
        {
            Expect.Equal("4 5", WithClassKey.@class + " " + WithClassKey.Made, "a static field named class and a static constructor");
            Expect.Equal(4, new WithDefaultKey().@default, "a field named default");
            Expect.True(MadeDefault<WithDefaultKey>() == null, "default(T) of that class");
            var keyed = new DefaultInStruct(4);
            Expect.Equal("3 4 0", keyed.@default + " " + keyed.Other + " " + MadeDefault<DefaultInStruct>().Other, "a struct's field named default");
            Expect.Equal("1 2 3 4 5", new CoreKeys().Text(), "base, static, interface, __assembly__ and __metatable");
            var pairs = new PairsKey(6);
            Expect.Equal("6 True False", pairs.__pairs + " " + pairs.Equals(new PairsKey(6)) + " " + pairs.Equals(new PairsKey(7)), "a struct's __pairs");
        }

        /// <summary>An operator whose parameters are nullables is called with the null (C88, 2.0.4-moonwell.32): it was lifted, so it gave null without being called.</summary>
        public static void NullableParameterOperator(FakeWorld world)
        {
            var meter = new Meter { Value = 1 };
            int? none = null;
            int? some = 5;
            Expect.Equal("101 6", (meter + none) + " " + (meter + some), "a class's operator taking an int?");
            NullableVector.Calls = 0;
            NullableVector? noVector = null;
            NullableVector? aVector = new NullableVector { X = 1 };
            Expect.Equal("True False True 3", (noVector == null) + " " + (aVector == null) + " " + (aVector != noVector) + " " + NullableVector.Calls, "a struct's == and != taking nullables");
            var sum = noVector + aVector;
            Expect.Equal("True 1", sum.HasValue + " " + sum!.Value.X, "a struct's + taking nullables");
        }

        /// <summary>An interpolated string given to a handler of the map's own makes the handler, as C# does (C89, 2.0.4-moonwell.32): the method was given the string, so the handler's text was nil.</summary>
        public static void OwnInterpolationHandler(FakeWorld world)
        {
            var n = 5;
            Expect.Equal("(1,1)e[5]", Handled.Take($"e{n}"), "a literal and a hole");
            Expect.Equal("(3,3)a<5:3>b[007]c[s]", Handled.Take($"a{n,3}b{7:D3}c{"s"}"), "an alignment, a format and a string");
            Handled.Seen = "";
            Expect.Equal("x2y1", Handled.TakeLog($"x{Handled.Next("aa")}y{Handled.Next("b")}"), "a class handler");
            Expect.Equal("LaaFLbF", Handled.Seen, "each hole read when its turn comes");
            string text = $"s{n}";
            Expect.Equal("s5", text, "an interpolated string given to a string");
        }

        /// <summary>A derived record's deconstruction (C90, 2.0.4-moonwell.32): its Deconstruct was named Deconstruct1, which nothing has, so it stopped the script.</summary>
        public static void DerivedRecordDeconstruct(FakeWorld world)
        {
            var (sides, width) = new SquareShape(4, 5);
            Expect.Equal("4 5", sides + " " + width, "a derived record");
            var (x, y, z) = new CubeShape(6, 2, 9);
            Expect.Equal("629", "" + x + y + z, "derived twice");
            new PlainShape(3).Deconstruct(out var only);
            Expect.Equal(3, only, "the base record");
        }

        /// <summary>StringBuilder.Append(provider, $"...") appends the string, the provider run first (C91, 2.0.4-moonwell.32): it threw ArgumentNullException.</summary>
        public static void AppendWithProvider(FakeWorld world)
        {
            var n = 5;
            var built = new StringBuilder("x");
            built.Append(CultureInfo.InvariantCulture, $"a{n}").Append(CultureInfo.InvariantCulture, $"{n * 2}b");
            Expect.Equal("xa510b", built.ToString(), "two appends");
            var log = new List<string>();
            CultureInfo Provider()
            {
                log.Add("p");
                return CultureInfo.InvariantCulture;
            }

            int Hole()
            {
                log.Add("h");
                return 7;
            }

            var ordered = new StringBuilder();
            ordered.Append(Provider(), $"[{Hole()}]");
            Expect.Equal("[7] p,h", ordered + " " + string.Join(",", log), "the provider runs before the holes");
        }

        /// <summary>
        /// A record's members named as the Lua could not hold them (C93, 2.0.4-moonwell.33): a property named like a key of the
        /// core or a metamethod of Lua read nil if positional and showed another name, and a positional parameter named like a
        /// member the Lua keeps in a local of the code around the record (here CompilerCases' methods Grows and Joined) read nil.
        /// </summary>
        public static void RecordRenamedNames(FakeWorld world)
        {
            var keyed = new KeyNamedRecord(1, 2, 3);
            Expect.Equal("1 2 3", keyed.@base + " " + keyed.__index + " " + keyed.Y, "positional properties named base and __index");
            Expect.Equal("KeyNamedRecord { base = 1, __index = 2, Y = 3 }", keyed.ToString(), "their ToString");
            var (b, i, y) = keyed;
            Expect.Equal("123", "" + b + i + y, "their deconstruction");
            Expect.True(keyed == new KeyNamedRecord(1, 2, 3) && keyed != new KeyNamedRecord(9, 2, 3), "their equality");
            Expect.Equal("5 2", (keyed with { @base = 5 }).@base + " " + (keyed with { @base = 5 }).__index, "with");
            var shown = new KeyNamedProperties { @static = 4, __eq = 6 };
            Expect.Equal("KeyNamedProperties { static = 4, __eq = 6 } True", shown + " " + (shown == new KeyNamedProperties { @static = 4, __eq = 6 }), "init properties named static and __eq");
            var clash = new GrowsRecord(7, 8);
            Expect.Equal("7 8", clash.Grows + " " + clash.Depth, "a parameter named like a method of the class around the record");
            Expect.Equal("GrowsRecord { Grows = 7, Depth = 8 }", clash.ToString(), "its ToString");
            var (grows, depth) = clash;
            Expect.Equal("78 9", "" + grows + depth + " " + (clash with { Grows = 9 }).Grows, "its deconstruction and with");
            var (g, d, j) = new GrowsCube(1, 2, 3);
            Expect.Equal("123", "" + g + d + j, "a derived record deconstructs its own members");
            Expect.Equal("GrowsCube { Grows = 1, Depth = 2, Joined = 3 }", new GrowsCube(1, 2, 3).ToString(), "and shows them");
        }

        /// <summary>
        /// A class's or struct's primary constructor parameter named base, static or __metadata__ (2.0.4-moonwell.33): base
        /// stopped the script while it loaded, static and __metadata__ failed where the type was made.
        /// </summary>
        public static void PrimaryParameterKeyNames(FakeWorld world)
        {
            Expect.Equal(123, new PrimaryKeyNames(1, 2, 3).Sum, "a class's");
            Expect.Equal(45, new PrimaryKeyStruct(4, 5).Sum, "a struct's");
        }

        /// <summary>
        /// A class, struct, record, interface and enum declared inside a record or a record struct are made (C100,
        /// 2.0.4-moonwell.33): new Outer.Inner() and a static member of one failed, and an enum of one showed its number.
        /// </summary>
        public static void TypesInRecord(FakeWorld world)
        {
            Expect.Equal("5 4", new Holding(1).Read() + " " + new Holding.Inner().V, "a class, from inside the record and outside");
            Holding.Inner.Made = 2;
            Expect.Equal("2 7 6", Holding.Inner.Made + " " + Holding.Mid.Deep.Seven + " " + Holding.Tools.Twice(3), "statics, of a type two deep and of a static class");
            Expect.Equal("Shut 1", Holding.Kind.Shut + " " + (int)Holding.Kind.Shut, "an enum");
            Expect.Equal("2 Note { Text = a }", new Holding.Spot { Z = 2 }.Z + " " + new Holding.Note("a"), "a struct and a record");
            Holding.IShow shown = new Holding.Shown(5);
            Expect.Equal("x5", shown.Show(), "an interface, implemented by another type");
            Expect.Equal("4 B", new HoldingPair.Inner().V + " " + HoldingPair.Kind.B, "a class and an enum inside a record struct");
        }

        /// <summary>
        /// A generic type's static members named through the type inside it (C92, 2.0.4-moonwell.33): the method got the
        /// wrong arguments and stopped, and the private static field, property and event read nil or lost what was written.
        /// </summary>
        public static void GenericOwnStatics(FakeWorld world)
        {
            OwnPool<int>.Reset();
            OwnPool<string>.Reset();
            Expect.Equal("3 3 5 3", OwnPool<int>.Run(), "a method, and a private field, property and event");
            Expect.Equal("4:4", new OwnPool<int>.Inner().Read(), "from a nested type");
            Expect.Equal("1", OwnPool<string>.Take().ToString(), "another closed type keeps its own");
        }

        /// <summary>
        /// Nested types and enum members named like keys the core keeps (2.0.4-moonwell.33): a nested type of such a name
        /// stopped the script or failed, and an enum member lost its name or stopped the script.
        /// </summary>
        public static void NestedAndEnumKeyNames(FakeWorld world)
        {
            Expect.Equal("1 2 3 B", new KeyNests.__index().V + " " + KeyNests.__name__.Two + " " + new KeyNests.__metatable { V = 3 }.V + " " + KeyNests.__call.B,
                "nested types named __index, __name__, __metatable and __call");
            Expect.Equal("4", new KeyNests.__assembly__().Four.ToString(), "one named __assembly__");
            var member = KeyMembers.@class;
            Expect.Equal("class __name__ __metadata__", member + " " + $"{KeyMembers.__name__}" + " " + KeyMembers.__metadata__.ToString(), "enum members named class, __name__ and __metadata__");
            Expect.Equal("Plain,class,__name__,__metadata__,__ctor__,__assembly__", string.Join(",", Enum.GetNames<KeyMembers>()), "their names");
            Expect.Equal("__ctor__ __assembly__", Enum.Parse<KeyMembers>("__ctor__") + " " + Enum.Parse<KeyMembers>("__assembly__"), "parsed");
            Expect.True(Enum.IsDefined(typeof(KeyMembers), KeyMembers.__name__) && (int)KeyMembers.__assembly__ == 5, "defined, with their numbers");
        }

        /// <summary>
        /// A generic type that names itself in its base list (C107, 2.0.4-moonwell.34): every generic record, and a class
        /// implementing IEquatable or IComparable of itself or deriving from a base of itself, overflowed the stack when made.
        /// </summary>
        public static void GenericSelfNaming(FakeWorld world)
        {
            var pair = new SelfPair<string>("a", 2);
            var (first, second) = pair;
            Expect.Equal("SelfPair { First = a, Second = 2 } True a2 5", pair + " " + (pair == new SelfPair<string>("a", 2)) + " " + first + second + " " + (pair with { Second = 5 }).Second, "a generic record");
            Expect.Equal("SelfSpot { X = 1 } True", new SelfSpot<int>(1) + " " + (new SelfSpot<int>(1) == new SelfSpot<int>(1)), "a generic record struct");
            Expect.Equal("SelfDerived { First = 1, Second = 2, Third = 3 }", new SelfDerived<int>(1, 2, 3).ToString(), "a derived generic record");
            Expect.Equal("Kept { Value = 4 }", SelfHolder<int>.Make(4), "a record in a generic class");
            var ranked = new List<SelfRank<int>> { new SelfRank<int>(3), new SelfRank<int>(1), new SelfRank<int>(2) };
            ranked.Sort();
            Expect.Equal("1,2,3", ranked[0].N + "," + ranked[1].N + "," + ranked[2].N, "IComparable of itself, sorted");
            var keyed = new Dictionary<SelfPair<int>, string> { [new SelfPair<int>(1, 1)] = "one" };
            Expect.Equal("one True", keyed[new SelfPair<int>(1, 1)] + " " + new List<SelfPair<int>> { new SelfPair<int>(2, 2) }.Contains(new SelfPair<int>(2, 2)), "a dictionary key and List.Contains");
            var root = new SelfNode<int> { Value = 1 };
            root.Kids.Add(new SelfNode<int> { Value = 2 });
            Expect.Equal("1 2", root.Value + " " + root.Kids[0].Value, "a node deriving from a tree of itself");
        }

        /// <summary>
        /// A generic type's nested types reading the outer's statics, and two generic types naming each other (C115,
        /// 2.0.4-moonwell.34): a nested class made inside the outer overflowed the stack, and Ping/Pong stopped the compiler.
        /// </summary>
        public static void GenericNestedReadsOuter(FakeWorld world)
        {
            NestingPool<int>.Reset();
            NestingPool<string>.Reset();
            Expect.Equal("12 13", NestingPool<int>.Read() + " " + NestingPool<int>.Read(), "a nested class made inside, reading a static, a constant and a static method");
            Expect.Equal("6 6", NestingPool<int>.ReadStruct() + " " + NestingPool<string>.ReadStruct(), "a nested struct, each instantiation with its own statics");
            Expect.Equal("14", new NestingPool<int>.Reader().Read().ToString(), "made outside");
            Expect.Equal("4 3", PingStatics<int>.Read() + " " + PongStatics<int>.Read(), "two generic types reading each other's statics");
        }

        /// <summary>
        /// A primary constructor's parameter whose default is no literal, a type parameter or a struct (C116,
        /// 2.0.4-moonwell.34): its value was overwritten with the default.
        /// </summary>
        public static void PrimaryParameterNonLiteralDefault(FakeWorld world)
        {
            Expect.Equal("3 a", new HolderOf<int>(3).Value + " " + new HolderOf<string>("a").Value, "a type parameter");
            Expect.Equal(7, new SpotRecord(new SelfFree { X = 7 }).Pos.X, "a struct in a record");
            Expect.Equal(5, new BoxOf<int>(5).Value, "a property set from it");
        }
        /// <summary>A char or enum cast to object and joined to text shows its text (2.0.4-moonwell.33): it showed its number.</summary>
        public static void BoxedJoinedAsText(FakeWorld world)
        {
            var level = FloatLevel.High;
            var letter = 'a';
            Expect.Equal("xHigh|a", "x" + (object)level + "|" + (object)letter, "joined with +");
            Expect.Equal("High a", $"{(object)level} {(object)letter}", "in interpolation holes");
        }

        /// <summary>
        /// A nested type's method named like an outer type's no longer hides it (J500, CSharp.lua 2.0.4-moonwell.36): the
        /// compiler keeps a type's methods in locals the nested types see, and <c>owner.Accepts(unit)</c> in the nested type
        /// ran the nested type's own <c>Accepts</c>.
        /// </summary>
        public static void NestedMethodNamedLikeOuter(FakeWorld world)
        {
            var areas = new ShadowedGates();
            var ground = new ShadowedGates.Ground();
            Expect.Equal("True False 2 20", ground.Check(areas, 7), "the outer methods from the nested type, then its own");
            Expect.Equal("True False", ground.Delegates(areas), "read as delegates");
            Expect.Equal("True 1", areas.Run(7), "the outer type's own calls");
        }

        /// <summary>
        /// A generic type that names itself with an argument built from its own parameter loads (CSharp.lua 2.0.4-moonwell.38):
        /// <c>Pool&lt;T&gt;</c> naming <c>Pool&lt;List&lt;T&gt;&gt;</c> made <c>Pool&lt;List&lt;List&lt;T&gt;&gt;&gt;</c> and so on while loading,
        /// until the memory ran out.
        /// </summary>
        public static void GrowingTypeArgument(FakeWorld world)
        {
            Expect.Equal(100, GrowingPool<int>.Count(), "the wrapped instance's static");
        }

        /// <summary>
        /// A char from 128 up made while the game runs is a letter and has its case as on .NET (CoreSystem 2.0.3-moonwell.19):
        /// IsLetter was false for e acute and ToUpper left a final sigma as it was.
        /// </summary>
        public static void WideCharLetters(FakeWorld world)
        {
            var acute = 233;
            var sigma = 962;
            var de = 1044;
            Expect.Equal(true, char.IsLetter((char)acute), "e acute is a letter");
            Expect.Equal(201, (int)char.ToUpper((char)acute), "E acute");
            Expect.Equal(931, (int)char.ToUpper((char)sigma), "a final sigma's capital");
            Expect.Equal(true, char.IsUpper((char)de), "a Cyrillic capital");
            Expect.Equal(1076, (int)char.ToLower((char)de), "its small letter");
        }

        /// <summary>
        /// A char from 128 up made while the game runs is a digit, number, punctuation or symbol as on .NET, and has its
        /// numeric value (CoreSystem 2.0.3-moonwell.20): they were Latin-1 lists, false from 256 up.
        /// </summary>
        public static void WideCharClasses(FakeWorld world)
        {
            var arabicSeven = 0x667;
            var half = 0xBD;
            var romanFive = 0x2164;
            var dash = 0x2014;
            var euro = 0x20AC;
            Expect.Equal(true, char.IsDigit((char)arabicSeven), "an Arabic-Indic digit");
            Expect.Near(7f, (float)char.GetNumericValue((char)arabicSeven), "its value");
            Expect.Near(0.5f, (float)char.GetNumericValue((char)half), "one half");
            Expect.Equal(true, char.IsNumber((char)romanFive), "a Roman numeral is a number");
            Expect.Equal(false, char.IsDigit((char)romanFive), "and no digit");
            Expect.Equal(true, char.IsPunctuation((char)dash), "an em dash");
            Expect.Equal(true, char.IsSymbol((char)euro), "the euro sign");
        }

        /// <summary>
        /// A static method read as a delegate runs its class's static setup in Lua, where .NET does not (J372, CSharp.lua
        /// 2.0.4-moonwell.35): the compiled class holds its `static` function until its table is first indexed, and reading the
        /// method is such an index. Analyzer MW0067 follows a static method given as a delegate into its class for this. A
        /// compiler that stops running the setup at the read fails here, and MW0067 then needs to change back.
        /// </summary>
        public static void StaticMethodReadAsDelegate(FakeWorld world)
        {
            StaticSetupLog.Text = "";
            Action byField = StaticSetupByField.Run;
            StaticSetupLog.Text += "read;";
            Action byConstructor = StaticSetupByConstructor.Run;
            StaticSetupLog.Text += "read;";
            Action inStaticClass = StaticSetupInStaticClass.Run;
            StaticSetupLog.Text += "read;";
            Register(StaticSetupByArgument.Run);
            StaticSetupLog.Text += "registered;";
            var afterReads = StaticSetupLog.Text;
            byField();
            byConstructor();
            inStaticClass();
            StaticSetupByField.Run();
#if MOONWELL_LUA
            // The setup runs at the read, before the call, and once.
            Expect.Equal("field;read;ctor;read;static;read;argument;registered;", afterReads, "the setup at each read");
            Expect.Equal("field;read;ctor;read;static;read;argument;registered;run;run;run;run;", StaticSetupLog.Text, "none again at the calls");
#endif
            // .NET checks nothing: when it runs a static setup is the runtime's to choose (it may run before this method does).
        }

        private static void Register(Action action)
        {
        }

        // Whether a float grows past an int's range, where an integer wraps (C84).
        private static bool Grows(float value) => value * value * value * value * value > 0f;

        private static T MadeDefault<T>() => default!;

        private const float NegativeSingle = -2f;

        private const int NegativeInteger = -5;

        private static string Joined(int a, int b) => a + "," + b;

        private static string Joined3(int a, int b, int c) => a + "," + b + "," + c;

        private static int ReturnInIf(List<string> log, bool early)
        {
            using var logged = new Logged(log);
            if (early)
            {
                return 1;
            }

            return 2;
        }

        private static int ReturnInLoop(List<string> log, List<int> items)
        {
            using var logged = new Logged(log);
            foreach (var item in items)
            {
                if (item > 1)
                {
                    return item;
                }
            }

            return -1;
        }

        private static string ReturnInSwitch(List<string> log, int n)
        {
            using var logged = new Logged(log);
            switch (n)
            {
                case 1:
                    return "one";
                default:
                    return "other";
            }
        }

        private static string Size(int n)
        {
            switch (n)
            {
                case < 0:
                    return "neg";
                case >= 1 and <= 5:
                    return "small";
                case > 5:
                    return "big";
                default:
                    return "zero";
            }
        }

        private static string Range(int n)
        {
            switch (n)
            {
                case (1 or 2):
                    return "low";
                case not (> 2 and < 9):
                    return "out";
                default:
                    return "mid";
            }
        }

        private static string Inner(Holder? holder)
        {
            switch (holder)
            {
                case { Next.Count: 9 }:
                    return "nine";
                case { Count: not 3 }:
                    return "not three";
                default:
                    return "none";
            }
        }

        private static bool Stand(List<string> calls, out int nearest)
        {
            calls.Add("stand");
            nearest = 0;
            return true;
        }

        private static int FirstNonZero(List<int> items)
        {
            foreach (var item in items)
            {
                if (item == 0)
                {
                    continue;
                }

                return item; // a comment here, as the build's line marks put one
            }

            return -1;
        }

        private static int FirstEven(int limit)
        {
            for (var n = 1; n < limit && limit > 0; n += 1)
            {
                if (n % 2 == 1)
                {
                    continue;
                }

                return n;
            }

            return -1;
        }

        private static IEnumerable<int> Numbers(List<string> log)
        {
            try
            {
                yield return 2;
                yield return 3;
            }
            finally
            {
                log.Add("finally");
            }
        }

        private static int FirstOf(List<string> log)
        {
            foreach (var n in Numbers(log))
            {
                return n;
            }

            return -1;
        }

        private sealed class Holder
        {
            public int Count;

            public Holder? Next;
        }

        /// <summary>A property with a getter and a setter, which CSharp.lua writes as two functions.</summary>
        private sealed class CountHolder
        {
            private int count;

            public int Count { get { return count; } set { count = value; } }
        }

        private sealed class Logged(List<string> log) : IDisposable
        {
            public void Dispose()
            {
                log.Add("disposed");
            }
        }

        private sealed class Labelled(List<string> log, string label) : IDisposable
        {
            public void Dispose()
            {
                log.Add(label);
            }
        }

        private sealed class Ordered
        {
            public Ordered(int a, int b)
            {
                Text = a + "," + b;
            }

            public string Text { get; }
        }
        private sealed class Initialized(int value)
        {
            public int Value = value;
        }

        private class NamedBase(string name)
        {
            public string FromBase() => name;
        }

        private sealed class NamedDerived(string name) : NamedBase(name + "!")
        {
            public string FromDerived() => name;
        }

        private class CountedBase
        {
            private int count;

            public int Count => count;

            public void Add()
            {
                count++;
            }
        }

        private sealed class CountedDerived : CountedBase
        {
            private int count = 100;

            public int Own => count;
        }

        /// <summary>Members the Lua keeps in locals of the class's code, and code naming them beside locals of their names (C81).</summary>
        private static class Shadows
        {
            public static readonly int Shown = 7;

            private static readonly int limit = 5;

            private static int count;

            private static Action? handlers;

            private static event Action Changed
            {
                add { handlers += value; }
                remove { handlers -= value; }
            }

            private static int Half => 21;

            public static void Reset()
            {
                count = 0;
                handlers = null;
            }

            public static string Set(int count)
            {
                Shadows.count = count;
                return Shadows.count + " " + count;
            }

            public static string Parameters(int limit, int Shown) => Shadows.limit + " " + limit + " " + Shadows.Shown + " " + Shown;

            public static string LocalFunctions()
            {
                int Abs(int n) => n + 1000;
                int Twice(int n) => n + 2000;
                int Same(int value) => value + 3000;
                int getHalf() => 4000;
                return Abs(-5) + " " + Shadows.Abs(-5) + " " + Twice(3) + " " + Shadows.Twice(3) + " " + Shadows.Twice(1, 2) + " " + Same(1) + " "
                    + Shadows.Same("a") + " " + getHalf() + " " + Half;
            }

            public static string Locals()
            {
                var count = 9;
                Func<int, int> limit = count => count + Shadows.count;
                var text = count + " " + Shadows.count + " " + limit(1);
                if ((object)4 is int Abs)
                {
                    text += " " + Abs + " " + Shadows.Abs(-4);
                }

                foreach (var Twice in new[] { 6 })
                {
                    text += " " + Twice + " " + Shadows.Twice(6);
                }

                try
                {
                    throw new InvalidOperationException("x");
                }
                catch (Exception Same)
                {
                    text += " " + Same.Message + " " + Shadows.Same(8);
                }

                return text;
            }

            public static string EventAdd()
            {
                int addChanged() => 1000;
                var n = 0;
                Changed += () => n++;
                handlers?.Invoke();
                return addChanged() + " " + n;
            }

            private static int Abs(int n) => n < 0 ? -n : n;

            private static int Twice(int n) => n * 2;

            private static int Twice(int a, int b) => a + b;

            private static T Same<T>(T value) => value;

            public static class Inner
            {
                public static string Run()
                {
                    int Abs(int n) => n + 1000;
                    return Abs(-5) + " " + Shadows.Abs(-5);
                }
            }
        }

        /// <summary>An indexer beside a local named set, and an instance method beside a local function of its name (C81).</summary>
        private sealed class ShadowGrid
        {
            private readonly int[] cells = new int[4];

            public int this[int i]
            {
                get => cells[i];
                set => cells[i] = value;
            }

            public string Run()
            {
                var set = 5;
                this[1] = set;
                int Twice(int n) => n + 1000;
                return this[1] + " " + set + " " + Twice(3) + " " + this.Twice(3);
            }

            private int Twice(int n) => n * 2;
        }

        /// <summary>A private static auto-property and field-like event, named through the class (C82).</summary>
        private static class KeptThroughClass
        {
            private static event Action? Changed;

            private static int Size { get; set; } = 3;

            private static string Name { get; } = "n";

            public static string Run()
            {
                Size = 3;
                Changed = null;
                var text = KeptThroughClass.Size + " " + Size + " " + KeptThroughClass.Name;
                KeptThroughClass.Size = 8;
                KeptThroughClass.Size += 1;
                text += " " + Size + " " + KeptThroughClass.Size;
                var count = 0;
                KeptThroughClass.Changed += () => count++;
                KeptThroughClass.Changed?.Invoke();
                return text + " " + count;
            }
        }

        /// <summary>A constructor whose parameters all have defaults (C83).</summary>
        private class DefaultPart
        {
            public int Count;

            public DefaultPart(float scale = 1.5f, int size = 3)
            {
                Seen = scale + ":" + size;
            }

            public string Seen { get; }
        }

        private sealed class DefaultWheel : DefaultPart
        {
            public DefaultWheel()
            {
            }
        }

        private sealed class DefaultBare : DefaultPart
        {
        }

        private class DefaultSeveral
        {
            public string Seen;

            public DefaultSeveral(string name, int n)
            {
                Seen = name + n;
            }

            public DefaultSeveral(int n = 7)
            {
                Seen = "n" + n;
            }
        }

        private sealed class DefaultFromSeveral : DefaultSeveral
        {
            public DefaultFromSeveral()
            {
                Seen += "!";
            }
        }

        private sealed class DefaultTable
        {
            public string Seen = "";

            public string this[int index, int scale = 4]
            {
                get => index + ":" + scale;
                set => Seen = value + index + ":" + scale;
            }
        }

        private enum FloatLevel
        {
            Low = 3,
            High = 50000,
        }

        /// <summary>A class an int or a float converts to (C84).</summary>
        private sealed class Metres
        {
            public Metres(float value)
            {
                Value = value;
            }

            public float Value { get; }

            public static implicit operator Metres(float value) => new Metres(value);
        }

        private interface IBump
        {
            int Value { get; }

            void Bump();
        }

        private struct CopyCounter : IBump
        {
            public int N;

            public int Value => N;

            public void Bump() => N++;
        }

        private sealed class CounterBox : IBump
        {
            public int N;

            public int Value => N;

            public void Bump() => N++;
        }

        /// <summary>A type parameter's value given on, kept and returned (C85).</summary>
        private static class Copies
        {
            public static string InLambda<T>(T item)
                where T : IBump
            {
                Func<T, int> change = each =>
                {
                    each.Bump();
                    return each.Value;
                };
                var first = change(item);
                var second = change(item);
                return first + " " + second;
            }

            public static string LocalCopy<T>(T item)
                where T : IBump
            {
                T copy = item;
                copy.Bump();
                return item.Value + " " + copy.Value;
            }

            public static string PassedOn<T>(T item)
                where T : IBump
            {
                var first = Changed(item);
                var second = Changed(item);
                return first + " " + second;
            }

            public static T Returned<T>(T item)
                where T : IBump => item;

            public static string Stored<T>(T item)
                where T : IBump
            {
                var list = new List<T> { item };
                var held = list[0];
                held.Bump();
                return item.Value + " " + list[0].Value + " " + held.Value;
            }

            private static int Changed<T>(T item)
                where T : IBump
            {
                item.Bump();
                return item.Value;
            }
        }

        private abstract class EventSource
        {
            public abstract event Action? Fired;
        }

        /// <summary>A field-like event overriding an abstract one (C86).</summary>
        private sealed class PressButton : EventSource
        {
            public override event Action? Fired;

            public void Press() => Fired?.Invoke();
        }

        private class BaseRaiser
        {
            public virtual event Action<int>? Changed;

            public void Raise(int n) => Changed?.Invoke(n);
        }

        /// <summary>A field-like event overriding a virtual one (C86).</summary>
        private sealed class DerivedRaiser : BaseRaiser
        {
            public override event Action<int>? Changed;

            public void RaiseOwn(int n)
            {
                if (Changed != null)
                {
                    Changed(n);
                }
            }
        }

        /// <summary>A static field named class, read by the static constructor (C87).</summary>
        private sealed class WithClassKey
        {
            public static int @class = 4;

            public static int Made;

            static WithClassKey()
            {
                Made = @class + 1;
            }
        }

        private sealed class WithDefaultKey
        {
            public int @default = 4;
        }

        private struct DefaultInStruct
        {
            public int @default;

            public int Other;

            public DefaultInStruct(int other)
            {
                @default = 3;
                Other = other;
            }
        }

        /// <summary>Members named base, static, interface, __assembly__ and __metatable (C87).</summary>
        private sealed class CoreKeys
        {
            public static int @static = 2;

            public int @base = 1;

            public int __metatable = 5;

            public int __assembly__ { get; set; } = 4;

            public int @interface() => 3;

            public string Text() => @base + " " + @static + " " + @interface() + " " + __assembly__ + " " + __metatable;
        }

        private struct PairsKey
        {
            public int __pairs;

            public PairsKey(int n)
            {
                __pairs = n;
            }
        }

        /// <summary>A class with an operator taking an int? (C88).</summary>
        private sealed class Meter
        {
            public int Value;

            public static int operator +(Meter a, int? b) => a.Value + (b ?? 100);
        }

        /// <summary>A struct whose operators take nullables, counting the calls of == (C88).</summary>
        private struct NullableVector
        {
            public static int Calls;

            public int X;

            public static bool operator ==(NullableVector? a, NullableVector? b)
            {
                Calls++;
                if (!a.HasValue || !b.HasValue)
                {
                    return !a.HasValue && !b.HasValue;
                }

                return a.Value.X == b.Value.X;
            }

            public static bool operator !=(NullableVector? a, NullableVector? b) => !(a == b);

            public static NullableVector? operator +(NullableVector? a, NullableVector? b) => a.HasValue ? a : b;

            public override bool Equals(object? other) => false;

            public override int GetHashCode() => 0;
        }

        /// <summary>An interpolated string handler of the map's own, and a class one that logs its calls (C89).</summary>
        [InterpolatedStringHandler]
        private ref struct OwnHandler
        {
            public string Text;

            public OwnHandler(int literalLength, int formattedCount)
            {
                Text = "(" + literalLength + "," + formattedCount + ")";
            }

            public void AppendLiteral(string s) => Text += s;

            public void AppendFormatted<T>(T value) => Text += "[" + value + "]";

            public void AppendFormatted(int value, int alignment) => Text += "<" + value + ":" + alignment + ">";

            public void AppendFormatted(int value, string format) => Text += "[" + value.ToString(format) + "]";
        }

        [InterpolatedStringHandler]
        private sealed class LogHandler
        {
            public readonly StringBuilder Builder = new StringBuilder();

            public LogHandler(int literalLength, int formattedCount)
            {
            }

            public void AppendLiteral(string s)
            {
                Handled.Seen += "L";
                Builder.Append(s);
            }

            public void AppendFormatted(int value)
            {
                Handled.Seen += "F";
                Builder.Append(value);
            }
        }

        private static class Handled
        {
            public static string Seen = "";

            public static string Take(OwnHandler handler) => handler.Text;

            public static string TakeLog(LogHandler log) => log.Builder.ToString();

            public static int Next(string tag)
            {
                Seen += tag;
                return tag.Length;
            }
        }

        private record PlainShape(int Sides);

        private record SquareShape(int Sides, int Width) : PlainShape(Sides);

        private sealed record CubeShape(int Sides, int Width, int Depth) : SquareShape(Sides, Width);

        /// <summary>A record's positional properties named like keys of the core (C93).</summary>
        private sealed record KeyNamedRecord(int @base, int __index, int Y);

        /// <summary>A record's init properties named like a key of the core and a metamethod of Lua (C93).</summary>
        private sealed record KeyNamedProperties
        {
            public int @static { get; init; }

            public int __eq { get; init; }
        }

        /// <summary>A positional parameter named like CompilerCases' method Grows, which the Lua keeps in a local (C93).</summary>
        private record GrowsRecord(int Grows, int Depth);

        /// <summary>Derived, with a parameter named like the method Joined (C93).</summary>
        private sealed record GrowsCube(int Grows, int Depth, int Joined) : GrowsRecord(Grows, Depth);

        /// <summary>A primary constructor's parameters named base, static and __metadata__.</summary>
        private sealed class PrimaryKeyNames(int @base, int @static, int __metadata__)
        {
            public int Sum => (@base * 100) + (@static * 10) + __metadata__;
        }

        private struct PrimaryKeyStruct(int @static, int __metadata__)
        {
            public int Sum => (@static * 10) + __metadata__;
        }

        /// <summary>Types declared inside a record (C100).</summary>
        private sealed record Holding(int X)
        {
            public interface IShow
            {
                string Show();
            }

            public enum Kind
            {
                Open,
                Shut,
            }

            public int Read() => new Inner().V + X;

            public sealed class Inner
            {
                public static int Made;

                public int V = 3;

                public Inner()
                {
                    V++;
                }
            }

            public struct Spot
            {
                public int Z;
            }

            public sealed record Note(string Text);

            public sealed class Shown(int x) : IShow
            {
                public string Show() => "x" + x;
            }

            public static class Tools
            {
                public static int Twice(int value) => value * 2;
            }

            public static class Mid
            {
                public static class Deep
                {
                    public static int Seven = 7;
                }
            }
        }

        /// <summary>Types declared inside a record struct (C100).</summary>
        private record struct HoldingPair(int X)
        {
            public enum Kind
            {
                A,
                B,
            }

            public sealed class Inner
            {
                public int V = 4;
            }
        }

        /// <summary>A generic class whose code names its own statics through the type (C92).</summary>
        private sealed class OwnPool<T>
        {
            private static int count;

            private static event Action<int>? Moved;

            private static int Made { get; set; }

            public static void Reset()
            {
                count = 0;
                Made = 0;
                Moved = null;
            }

            public static int Take() => ++count;

            public static string Run()
            {
                OwnPool<T>.count += 2;
                OwnPool<T>.Made = 5;
                var seen = 0;
                OwnPool<T>.Moved += n => seen += n;
                OwnPool<T>.Moved?.Invoke(3);
                return OwnPool<T>.Take() + " " + OwnPool<T>.count + " " + OwnPool<T>.Made + " " + seen;
            }

            public sealed class Inner
            {
                public string Read() => OwnPool<T>.Take() + ":" + OwnPool<T>.count;
            }
        }

        /// <summary>Nested types named like keys of the core.</summary>
        private static class KeyNests
        {
            public enum __call
            {
                A,
                B,
            }

            public sealed class __index
            {
                public int V = 1;
            }

            public static class __name__
            {
                public static int Two = 2;
            }

            public struct __metatable
            {
                public int V;
            }

            public sealed class __assembly__
            {
                public int Four = 4;
            }
        }

        /// <summary>Enum members named like keys of the core.</summary>
        private enum KeyMembers
        {
            Plain,
            @class,
            __name__,
            __metadata__,
            __ctor__,
            __assembly__,
        }

        private sealed record SelfPair<T>(T First, int Second);

        private record struct SelfSpot<T>(T X);

        private record SelfBase<T>(T First, int Second);

        private sealed record SelfDerived<T>(T First, int Second, int Third) : SelfBase<T>(First, Second);

        private static class SelfHolder<T>
        {
            public static string Make(T value) => new Kept(value).ToString();

            private sealed record Kept(T Value);
        }

        private sealed class SelfRank<T>(int n) : IComparable<SelfRank<T>>
        {
            public int N => n;

            public int CompareTo(SelfRank<T>? other) => N.CompareTo(other!.N);
        }

        private class SelfTree<T>
        {
            public List<T> Kids = new List<T>();
        }

        private sealed class SelfNode<T> : SelfTree<SelfNode<T>>
        {
            public T? Value;
        }

        /// <summary>A generic class whose nested class and struct read its statics (C115).</summary>
        private sealed class NestingPool<T>
        {
            private const int Max = 9;

            private static int count;

            private static int start = 5;

            public static void Reset()
            {
                count = 0;
                start = 5;
            }

            public static int Read() => new Reader().Read();

            public static int ReadStruct() => new Counter().Next();

            private static int Twice(int value) => value * 2;

            public sealed class Reader
            {
                public int Read() => ++count + Max + Twice(1);
            }

            private struct Counter
            {
                public int Next() => ++start;
            }
        }

        private static class PingStatics<T>
        {
            public static int N = 3;

            public static int Read() => PongStatics<T>.M;
        }

        private static class PongStatics<T>
        {
            public static int M = 4;

            public static int Read() => PingStatics<T>.N;
        }

        private sealed class HolderOf<T>(T value)
        {
            public T Value => value;
        }

        private struct SelfFree
        {
            public int X;
        }

        private sealed record SpotRecord(SelfFree Pos);

        private sealed class BoxOf<T>(T value)
        {
            public T Value { get; } = value;
        }    }

    /// <summary>
    /// A generic class whose generic base is in another namespace, written before that base (C73): CompilerCases.GenericBaseFromAnotherNamespace.
    /// </summary>
    internal sealed class TaggedNumber : Tagged<int>
    {
        public TaggedNumber()
            : base("number")
        {
        }

        public override string Name() => "TaggedNumber:" + base.Name();
    }

    /// <summary>The generic class between TaggedNumber and its base in another namespace, with its own type parameter in that base.</summary>
    internal abstract class Tagged<T> : MoonwellCompilerBases.Pair<T, MoonwellCompilerBases.Plain>
    {
        protected Tagged(string tag)
            : base(tag)
        {
        }

        public override string Name() => "Tagged:" + base.Name();
    }

    /// <summary>Code below Tagged that names the base's namespace, so the file keeps a local of it: Tagged read its base through that local before it was set (C73).</summary>
    internal static class TaggedPlain
    {
        public static bool Made() => new MoonwellCompilerBases.Plain() != null;
    }

    /// <summary>A generic type that names itself with an argument built from its own parameter.</summary>
    internal sealed class GrowingPool<T>
    {
        internal static int Size = 100;

        internal static int Count() => GrowingPool<List<T>>.Size;
    }

    /// <summary>J500's shape: an outer type and a nested one with methods of the same names.</summary>
    internal sealed class ShadowedGates
    {
        private bool Accepts(int unit) => unit > 5;

        private static int Count(int n) => n;

        public string Run(int unit) => Accepts(unit) + " " + Count(1);

        public sealed class Ground
        {
            public bool Accepts(int unit) => unit > 100;

            public static int Count(int n) => n * 10;

            public string Check(ShadowedGates owner, int unit) => owner.Accepts(unit) + " " + Accepts(unit) + " " + ShadowedGates.Count(2) + " " + Count(2);

            public string Delegates(ShadowedGates owner)
            {
                Func<int, bool> outer = owner.Accepts;
                Func<int, bool> own = Accepts;
                return outer(7) + " " + own(7);
            }
        }
    }

    /// <summary>What the static setups of the StaticSetup classes did, in order (J372).</summary>
    internal static class StaticSetupLog
    {
        public static string Text = "";
    }

    internal sealed class StaticSetupByField
    {
        public static readonly int Value = Log();

        public static void Run() => StaticSetupLog.Text += "run;";

        private static int Log()
        {
            StaticSetupLog.Text += "field;";
            return 1;
        }
    }

    internal sealed class StaticSetupByConstructor
    {
        static StaticSetupByConstructor()
        {
            StaticSetupLog.Text += "ctor;";
        }

        public static void Run() => StaticSetupLog.Text += "run;";
    }

    internal static class StaticSetupInStaticClass
    {
        public static readonly int Value = Log();

        public static void Run() => StaticSetupLog.Text += "run;";

        private static int Log()
        {
            StaticSetupLog.Text += "static;";
            return 1;
        }
    }

    internal sealed class StaticSetupByArgument
    {
        public static readonly int Value = Log();

        public static void Run() => StaticSetupLog.Text += "run;";

        private static int Log()
        {
            StaticSetupLog.Text += "argument;";
            return 1;
        }
    }
}

namespace MoonwellCompilerBases
{
    /// <summary>A generic base in a namespace of its own, apart from Moonwell, written after the classes that inherit it (C73): the Lua reads it through a local of the file.</summary>
    internal abstract class Pair<TA, TB>
    {
        private readonly string tag;

        protected Pair(string tag)
        {
            this.tag = tag;
        }

        public virtual string Name() => "Pair " + tag;
    }

    /// <summary>A type argument of the base from its own namespace.</summary>
    internal sealed class Plain
    {
    }
}
