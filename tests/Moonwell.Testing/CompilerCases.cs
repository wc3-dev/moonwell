using System;
using System.Collections.Generic;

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
    /// generic base from another namespace (C73).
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
    }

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