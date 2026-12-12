using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for the C# the fork's CSharp.lua wrote wrong until 2.0.4-moonwell.15 (backlog F1, F3, F5, F10), whose analyzer
    /// rules are gone or narrowed with it: patterns (MW0017, MW0018), a struct read from a collection (MW0020), tuples
    /// (MW0022), user-defined operators, derived records and with on an anonymous type (MW0023), ranges and indexes
    /// (MW0024), ref locals of elements (MW0025), params collections (MW0026), string calls (MW0027), a char or an enum
    /// given as an object (MW0028), catches (MW0029), checked (MW0031) and enums as text (MW0032); and the forms no rule
    /// could see: small integers that wrap, a method group in a conditional, a long constant string local, a local function
    /// of another switch section, break and continue after a using declaration, a private indexer and LINQ that stops
    /// early.
    /// </summary>
    public static partial class FormCases
    {
        /// <summary>Positional patterns on a value that can be null, inside another pattern and with names; and switch arms of every kind (MW0017, MW0018).</summary>
        public static void Patterns(FakeWorld world)
        {
            Expect.Equal("one-two", IsOneTwo(new Pair { X = 1, Y = 2 }), "a class");
            Expect.Equal("not", IsOneTwo(null), "a class, null");
            Expect.Equal("y 5", RecordY(new Point(0, 5)), "a record");
            Expect.Equal("not", RecordY(null), "a record, null");
            Expect.Equal("pair", ObjectPair(new Pair { X = 3, Y = 4 }), "object");
            Expect.Equal("not", ObjectPair("x"), "object, another type");
            Expect.Equal("nested", Nested(new Holder { Pair = new Pair { X = 5, Y = 6 } }), "inside a property pattern");
            Expect.Equal("not", Nested(new Holder()), "inside a property pattern, null");
            (int A, int B) named = (1, 2);
            Expect.True(named is (A: 1, B: 2), "with names on a tuple");
            Expect.True(new Point(3, 9) is (X: 3, Y: _), "with names on a record");
            Expect.Equal("null", ArmOnNull(null), "a positional arm given null");

            Expect.Equal("big", Size(20), "a relational arm");
            Expect.Equal("negative", Size(-1), "a relational arm, the second");
            Expect.Equal("zero", Size(0), "a parenthesized arm");
            Expect.Equal("other", Size(3), "a not arm");
            Expect.Equal("var 7", VarArm(7), "a var arm");
            Expect.True(new Holder { Count = 4 } is { Count: var count } && count == 4, "var in a property pattern");
            Expect.True(new Holder { Count = 4 } is { Count: int typed } && typed == 4, "a name in a property pattern");
            var numbers = new[] { 1, 2, 3 };
            Expect.True(numbers is [var first, .. var rest] && first == 1 && rest.Length == 2, "a list pattern's slice with a name");
        }

        /// <summary>A struct read from an array, a List or a Dictionary is a copy (MW0020).</summary>
        public static void StructCopies(FakeWorld world)
        {
            var spots = new Spot[1];
            var fromArray = spots[0];
            fromArray.X = 6;
            Expect.Equal(0, spots[0].X, "an array's element");
            var list = new List<Spot> { new Spot() };
            var fromList = list[0];
            fromList.X = 6;
            Expect.Equal(0, list[0].X, "a List's element");
            var map = new Dictionary<string, Spot> { ["a"] = new Spot() };
            var fromMap = map["a"];
            fromMap.X = 6;
            Expect.Equal(0, map["a"].X, "a Dictionary's value");
        }

        /// <summary>
        /// A struct that can change is a copy wherever it is stored or given on: put into a collection, given to a
        /// delegate, read through its owner, or standing in a conditional or an expression body (the fork's
        /// 2.0.4-moonwell.22), and where a call or a property gives it back as a type parameter (2.0.4-moonwell.23). A
        /// change made in place is still a change to the original. A method held to struct types that copies its value
        /// takes a number too.
        /// </summary>
        public static void StructStores(FakeWorld world)
        {
            var a = new Spot { X = 1 };
            var initialized = new List<Spot> { a };
            Spot[] expression = [a];
            var array = new[] { a };
            var indexed = new List<Spot> { new Spot() };
            indexed[0] = a;
            var map = new Dictionary<string, Spot> { ["a"] = a };
            map["b"] = a;
            a.X = 9;
            Expect.Equal(1, initialized[0].X, "a collection initializer");
            Expect.Equal(1, expression[0].X, "a collection expression");
            Expect.Equal(1, array[0].X, "an array initializer");
            Expect.Equal(1, indexed[0].X, "a List's indexer");
            Expect.Equal(1, map["a"].X, "a Dictionary's initializer");
            Expect.Equal(1, map["b"].X, "a Dictionary's indexer");

            var b = new Spot { X = 1 };
            Action<Spot> change = spot => spot.X = 9;
            change(b);
            Expect.Equal(1, b.X, "a lambda's parameter");
            Action<Spot> moved = MoveSpot;
            moved(b);
            Expect.Equal(1, b.X, "a method given as a delegate");
            var list = new List<Spot> { b };
            list.ForEach(spot => spot.X = 9);
            Expect.Equal(1, list[0].X, "a lambda the core calls");

            var owner = new SpotOwner { Spot = new Spot { X = 1 } };
            MoveSpot(owner.Spot);
            Expect.Equal(1, owner.Spot.X, "a field given as an argument");
            var given = owner.Given();
            given.X = 9;
            Expect.Equal(1, owner.Spot.X, "a field given back by an expression body");
            var picked = owner.Spot.X > 0 ? owner.Spot : b;
            picked.X = 9;
            Expect.Equal(1, owner.Spot.X, "a field in a conditional");
            owner.Spot.X = 5;
            Expect.Equal(5, owner.Spot.X, "a change in place");

            var first = list.First();
            first.X = 9;
            Expect.Equal(1, list[0].X, "a struct LINQ gives back");
            var found = list.Find(spot => spot.X == 1);
            found.X = 9;
            Expect.Equal(1, list[0].X, "a struct a List gives back");
            Spot? maybe = b;
            var value = maybe.Value;
            value.X = 9;
            Expect.Equal(1, maybe.Value.X, "a nullable's value");
            foreach (var pair in map)
            {
                var held = pair.Value;
                held.X = 9;
            }
            Expect.Equal(1, map["a"].X, "a Dictionary's value read from its pair");
            var keeper = new Keeper<Spot>(new Spot { X = 1 });
            var kept = keeper.Get();
            kept.X = 9;
            Expect.Equal(1, keeper.Get().X, "a generic class's value");

            Expect.Equal(7, CopyOf(7), "a number copied by a method held to struct types");
            Expect.Equal(5, CopyOf(owner.Spot).X, "a struct copied by it");
        }

        private static void MoveSpot(Spot spot)
        {
            spot.X = 9;
        }

        private static T CopyOf<T>(T value) where T : struct
        {
            var copy = value;
            return copy;
        }

        private class SpotOwner
        {
            public Spot Spot;

            public Spot Given() => Spot;
        }

        private class Keeper<T>
        {
            private readonly T value;

            public Keeper(T value)
            {
                this.value = value;
            }

            public T Get()
            {
                return value;
            }
        }

        /// <summary>A deconstruction into new names, elements as targets, a tuple as text (MW0022), and a tuple holding a lambda (J165).</summary>
        public static void Tuples(FakeWorld world)
        {
            var (a, b) = (1, 2);
            Expect.Equal(1, a, "var (a, b) = (1, 2), a");
            Expect.Equal(2, b, "var (a, b) = (1, 2), b");
            var swapped = new[] { 1, 2 };
            (swapped[0], swapped[1]) = (swapped[1], swapped[0]);
            Expect.Equal(2, swapped[0], "elements as targets");
            var tuple = (1, "x");
            Expect.Equal("(1, x)", tuple.ToString(), "ToString");
            Expect.Equal("t=(1, x)", "t=" + tuple, "joined");
            Expect.Equal("(1, x)", $"{tuple}", "interpolated");
            var clicked = 0;
            var buttons = new List<(string Name, Action<int> Click)> { ("Research", who => clicked += who), ("Build", who => clicked *= who) };
            buttons[0].Click(3);
            buttons[1].Click(5);
            Expect.Equal("Build", buttons[1].Name, "a tuple holding a lambda in a collection initializer, its name");
            Expect.Equal(15, clicked, "a tuple holding a lambda in a collection initializer, its lambda");
        }

        /// <summary>A user-defined ++, --, true and false, a record derived from a record, and with on an anonymous type (MW0023).</summary>
        public static void Declarations(FakeWorld world)
        {
            var counter = new Counter { Value = 1 };
            counter++;
            ++counter;
            counter--;
            Expect.Equal(2, counter.Value, "++ and --");
            var zero = new Counter();
            Expect.Equal("f", zero ? "t" : "f", "operator true");
            Expect.Equal(0, (zero && counter).Value, "&& stops at false");
            Expect.Equal(2, (zero || counter).Value, "|| goes on at false");
            var steps = 0;
            for (var left = new Counter { Value = 3 }; left; left--)
            {
                steps++;
            }

            Expect.Equal(3, steps, "a loop on operator true");
            Expect.True(new Derived(1, "q") == new Derived(1, "q"), "a derived record's ==");
            Expect.True(!new Derived(1, "q").Equals(new Base(1)), "Equals of another record type");
            Expect.Equal("Derived { A = 1, B = q }", new Derived(1, "q").ToString(), "a derived record's text");
            var anonymous = new { X = 1, Y = "a" };
            var changed = anonymous with { X = 2 };
            Expect.Equal(2, changed.X, "with on an anonymous type");
            Expect.Equal("a", changed.Y, "with keeps the others");
            Expect.Equal(1, anonymous.X, "with leaves the first");
        }

        /// <summary>Ranges, indexes from the end, and the types Range and Index (MW0024, MW0030).</summary>
        public static void Ranges(FakeWorld world)
        {
            var numbers = new[] { 1, 2, 3, 4 };
            var middle = numbers[1..3];
            Expect.Equal(2, middle.Length, "an array's range");
            Expect.Equal(2, middle[0], "an array's range, its first");
            Expect.Equal("el", "hello"[1..3], "a string's range");
            var list = new List<int> { 5, 6, 7 };
            Expect.Equal(7, list[^1], "a List's ^1");
            Expect.Equal(2, list[1..].Count, "a List's range");
            Expect.Equal('o', "hello"[^1], "a string's ^1");
            Index last = ^1;
            Expect.Equal(4, numbers[last], "an Index");
            Expect.Equal(1, last.Value, "Index.Value");
            Range tail = 2..;
            Expect.Equal(2, numbers[tail].Length, "a Range");
        }

        /// <summary>A ref local of an array's element and of a Span's (MW0025).</summary>
        public static void RefElements(FakeWorld world)
        {
            var numbers = new[] { 1, 2, 3 };
            ref int second = ref numbers[1];
            second = 5;
            second += 1;
            second++;
            Expect.Equal(7, numbers[1], "an array's element");
            var index = 2;
            ref int third = ref numbers[index];
            index = 0;
            third = 9;
            Expect.Equal(9, numbers[2], "the index taken where the ref is made");
            Span<int> span = numbers;
            ref int head = ref span[0];
            head = 4;
            Expect.Equal(4, numbers[0], "a Span's element");
            Expect.Throws<IndexOutOfRangeException>(() =>
            {
                ref int outside = ref numbers[5];
            }, "an index out of range throws where the ref is made");
        }

        /// <summary>params of a collection type, and of a lambda (MW0026).</summary>
        public static void Params(FakeWorld world)
        {
            Expect.Equal(6, Sum(1, 2, 3), "params List<int>");
            Expect.Equal(0, Sum(), "params List<int>, none");
            var count = (params int[] items) => items.Length;
            Expect.Equal(3, count(1, 2, 3), "params in a lambda");
        }

        /// <summary>Split on strings, StartsWith and EndsWith with a char, ignore-case comparisons and LINQ over a string (MW0027).</summary>
        public static void Strings(FakeWorld world)
        {
            Expect.Equal("a|b|c", string.Join("|", "a--b--c".Split("--")), "Split(string)");
            Expect.Equal("a|b,|c", string.Join("|", "a, b,, c".Split(new[] { ", " }, StringSplitOptions.None)), "Split(string[], options)");
            Expect.True("abc".StartsWith('a') && !"abc".StartsWith('b'), "StartsWith(char)");
            Expect.True("abc".EndsWith('c') && !"".EndsWith('c'), "EndsWith(char)");
            Expect.Equal(2, "Hello".IndexOf("LL", StringComparison.OrdinalIgnoreCase), "IndexOf, ignoring case");
            Expect.Equal(6, "Hello hello".IndexOf("hello", 1, StringComparison.Ordinal), "IndexOf from an index");
            Expect.Equal(6, "Hello hello".IndexOf("HE", 1, StringComparison.OrdinalIgnoreCase), "IndexOf from an index, ignoring case");
            Expect.True("Hello".StartsWith("he", StringComparison.OrdinalIgnoreCase), "StartsWith, ignoring case");
            Expect.True("Hello".EndsWith("LO", StringComparison.OrdinalIgnoreCase), "EndsWith, ignoring case");
            Expect.Equal("cba", new string("abc".Reverse().ToArray()), "Reverse() on a string");
        }

        /// <summary>A char or an enum given as an object to a method that writes text (MW0028).</summary>
        public static void BoxedText(FakeWorld world)
        {
            Expect.Equal("z Blue", string.Format("{0} {1}", 'z', Shade.Blue), "string.Format");
            Expect.Equal("zBlue", string.Concat('z', Shade.Blue), "string.Concat");
            Expect.Equal("z,Blue,3", string.Join(",", 'z', Shade.Blue, 3), "string.Join");
            Expect.Equal("z Blue", new StringBuilder().AppendFormat("{0} {1}", 'z', Shade.Blue).ToString(), "StringBuilder.AppendFormat");
            Expect.Equal("Blue", new StringBuilder().Append((object)Shade.Blue).ToString(), "StringBuilder.Append(object)");
        }

        /// <summary>Each Lua error caught by its .NET type, and a catch filter's pattern variable (MW0029).</summary>
        public static void Catches(FakeWorld world)
        {
            string? none = null;
            Expect.Throws<NullReferenceException>(() => _ = none!.Length, "the length of null");
            Action? nothing = null;
            Expect.Throws<NullReferenceException>(() => nothing!(), "a call of null");
            var numbers = new int[1];
            Expect.Throws<IndexOutOfRangeException>(() => _ = numbers[3], "an array's index");
            var zero = 0;
            Expect.Throws<DivideByZeroException>(() => _ = 5 % zero, "% by zero");
            string message = "";
            try
            {
                throw new InvalidOperationException("filtered");
            }
            catch (Exception e) when (e is InvalidOperationException invalid)
            {
                message = invalid.Message;
            }

            Expect.Equal("filtered", message, "a catch filter's pattern variable");
        }

        /// <summary>checked int arithmetic throws on an overflow (MW0031).</summary>
        public static void Checked(FakeWorld world)
        {
            var big = int.MaxValue;
            Expect.Throws<OverflowException>(() => _ = checked(big + 1), "checked +");
            var small = int.MinValue;
            Expect.Throws<OverflowException>(() => _ = checked(small - 1), "checked -");
            Expect.Throws<OverflowException>(() =>
            {
                checked
                {
                    big *= 2;
                }
            }, "a checked block's *=");
            Expect.Equal(int.MaxValue - 1, checked(big - 1), "checked, no overflow");
        }

        /// <summary>
        /// -2^31 written by the compiler stays an integer: the game's Lua, with 32-bit integers, reads the literal -2147483648 as a
        /// float, and a bitwise operator on one stops the script (F20). Desktop Lua reads it as an integer either way, so only the
        /// game shows a failure here.
        /// </summary>
        public static void IntMinimum(FakeWorld world)
        {
            const int Lowest = int.MinValue;
            var low = int.MinValue;
            var written = -2147483648;
            Expect.Equal(-2147483647, low | 1, "int.MinValue | 1");
            Expect.Equal(int.MaxValue, Lowest ^ -1, "a const's ^");
            Expect.Equal(-2147483647, written | 1, "-2^31 written as a literal, | 1");
            Expect.Equal(-1, (1 << 31) >> 31, "1 << 31, shifted back");
            var sign = Bit.Sign;
            Expect.Equal(-2147483647, (int)(sign | Bit.Low), "an enum member of -2^31 | 1");
            Expect.Equal("Sign", sign.ToString(), "that member's name");
        }

        /// <summary>
        /// -2^31 from CoreSystem's own Lua stays an integer (F21). The game's floats are single, so a float of -2^31 loses its last
        /// bit in -(v + 1) and the &amp; stopped the script. Desktop Lua reads the literal as an integer, so only the game shows a
        /// failure here.
        /// </summary>
        public static void CoreIntMinimum(FakeWorld world)
        {
            var below = -3e9f;
            Expect.Equal(63, -((int)below + 1) & 63, "a float below int's range cast to int");
            Expect.Equal(63, -(Math.ILogB(0) + 1) & 63, "Math.ILogB(0)");
            Expect.Equal(63, -(int.Parse("-2147483648") + 1) & 63, "int.Parse of -2^31");
        }

        /// <summary>A generic method group given its type argument (F15): in a conditional, of no or two parameters, and handed to LINQ.</summary>
        public static void GenericMethodGroups(FakeWorld world)
        {
            var yes = true;
            Func<int, int>? zero = yes ? Zero<int> : null;
            Expect.Equal(0, zero!(5), "in a conditional");
            Func<int, int, string> both = Both<int>;
            Expect.Equal("1,2,0", both(1, 2), "two parameters");
            Func<int> make = Make<int>;
            Expect.Equal(0, make(), "no parameter");
            Expect.Equal(0, new[] { 1, 2 }.Select(Zero<int>).Last(), "handed to LINQ");
        }

        private static T Zero<T>(T value) => default!;

        private static string Both<T>(T a, T b) => a + "," + b + "," + default(T);

        private static T Make<T>() => default!;

        /// <summary>A nullable's arithmetic compared with null, and a nullable's comparison in &amp;&amp; (F18): Lua's and/or bind looser than its other operators.</summary>
        public static void LogicGrouping(FakeWorld world)
        {
            int? none = null;
            int? some = 1;
            var no = false;
            Expect.True(none + 2 == null, "none + 2 == null");
            Expect.True(some + 2 != null, "some + 2 != null");
            Expect.True(null == none * 3, "null == none * 3");
            Expect.True(!(some + 1 > 0 && no), "some + 1 > 0 && false");
        }

        /// <summary>
        /// One out variable across a three-way || and a || or &amp;&amp; kept in a bool (K10, 2.0.4-moonwell.25): the chain declared
        /// its flag twice and lost a hit, and a kept result was nil when false.
        /// </summary>
        public static void OutAcrossOr(FakeWorld world)
        {
            var a = new Dictionary<string, int> { ["x"] = 1 };
            var b = new Dictionary<string, int> { ["y"] = 2 };
            Expect.Equal("hit 1", Chain(a, b, "x"), "a three-way || keeps the first hit");
            Expect.Equal("hit 2", Chain(a, b, "y"), "a three-way || keeps the second hit");
            Expect.Equal("hit 1", Chain(a, b, "z"), "a three-way || takes the last call");
            var kept = a.TryGetValue("z", out var v) || b.TryGetValue("z", out v);
            Expect.True(kept == false, "a false || kept in a bool is false");
            var both = a.TryGetValue("x", out var w) && b.TryGetValue("z", out w);
            Expect.True(both == false, "a false && kept in a bool is false");
            Expect.True(a.TryGetValue("z", out v) || b.TryGetValue("y", out v), "a || with a hit");
            Expect.Equal(2, v, "a || gives the second call's out");
        }

        private static string Chain(Dictionary<string, int> a, Dictionary<string, int> b, string key)
        {
            if (a.TryGetValue(key, out var v) || b.TryGetValue(key, out v) || a.TryGetValue("x", out v))
            {
                return "hit " + v;
            }

            return "miss";
        }

        /// <summary>
        /// A pattern variable read after an || that holds its negation (J82, 2.0.4-moonwell.26): it was declared inside the
        /// block written for the ||'s right side, so after the if the name was a global, nil.
        /// </summary>
        public static void PatternAfterOr(FakeWorld world)
        {
            Expect.Equal("count 3", Dropped("gear", new Holder { Count = 3 }), "a || !(x is T t), read after the if");
            Expect.Equal("none", Dropped(null, new Holder { Count = 3 }), "a || !(x is T t), the left side true");
            Expect.Equal("none", Dropped("gear", "text"), "a || !(x is T t), no match");
            Expect.Equal("count 4", DroppedNot("gear", new Holder { Count = 4 }), "a || x is not T t, read after the if");
        }

        private static string Dropped(object? gear, object dragged)
        {
            if (gear == null || !(dragged is Holder button))
            {
                return "none";
            }

            return "count " + button.Count;
        }

        private static string DroppedNot(object? gear, object dragged)
        {
            if (gear == null || dragged is not Holder button)
            {
                return "none";
            }

            return "count " + button.Count;
        }

        /// <summary>
        /// Two cast calls in a row (J88, 2.0.4-moonwell.26): each starts with a bracket in Lua, and in a map build the ;
        /// between them went on Moonwell's line mark, inside its comment, so Lua called what the first call gave back.
        /// </summary>
        public static void CastCallsInARow(FakeWorld world)
        {
            object first = new Panel();
            object second = new Panel();
            ((Panel)first).Refresh();
            ((Panel)second).Refresh();
            Expect.Equal(1, ((Panel)first).Shown, "the first cast call ran once");
            Expect.Equal(1, ((Panel)second).Shown, "the second cast call ran once");
        }

        /// <summary>An int operator, a conditional, ?? and a comparison in an interpolated string's hole (J168, 2.0.4-moonwell.29).</summary>
        public static void InterpolatedOperators(FakeWorld world)
        {
            int a = 6, b = 3;
            int? none = null;
            var yes = a > b;
            Expect.Equal("2", $"{a & b}", "&");
            Expect.Equal("7", $"{a | b}", "|");
            Expect.Equal("5", $"{a ^ b}", "^");
            Expect.Equal("12", $"{a << 1}", "<<");
            Expect.Equal("3", $"{a >> 1}", ">>");
            Expect.Equal("-7", $"{~a}", "~");
            Expect.Equal("x2y", $"x{a & b}y", "& between text");
            Expect.Equal("x7y12z", $"x{a | b}y{a << 1}z", "two operators between text");
            Expect.Equal("6", $"{(yes ? a : b)}", "a conditional");
            Expect.Equal("x3y", $"x{(!yes ? a : b)}y", "a conditional between text");
            Expect.Equal("5", $"{none ?? 5}", "??");
            Expect.Equal("x5y", $"x{none ?? 5}y", "?? between text");
            Expect.Equal("002", $"{a & b:D3}", "& with a format");
            Expect.Equal("   7", $"{a | b,4}", "| with a width");
            Expect.Equal("xTruey", $"x{a > b}y", "a comparison");
            Expect.Equal("xFalsey", $"x{yes && a == b}y", "logic");
            Expect.Equal("x7", "x" + (a | b), "| joined with +");
        }

        /// <summary>
        /// A method group of what a call gives (J175, 2.0.4-moonwell.30): the call before the dot was written twice, once for
        /// the object and once for its method, so Every(1f, Screen.Add(...).Tick) added two frames and ticked one.
        /// </summary>
        public static void MethodGroupOfACall(FakeWorld world)
        {
            var made = new List<Panel>();
            Panel Make()
            {
                var panel = new Panel();
                made.Add(panel);
                return panel;
            }

            Game.Instance.Every(1f, Make().Refresh);
            world.Advance(3.5f);
            Expect.Equal(1, made.Count, "the call before the dot, passed to Every, ran once");
            Expect.Equal(3, made[0].Shown, "Every ran the method on what the call gave");
            Action refresh = Make().Refresh;
            refresh();
            Expect.Equal(2, made.Count, "the call before the dot, kept in a local, ran once");
            Expect.Equal(1, made[1].Shown, "the local ran the method on what the call gave");
        }

        /// <summary>
        /// A float or double const (J174, 2.0.4-moonwell.30) was written as its nearest nine or seventeen digits (0.6f as
        /// 0.600000024), and the same literal as typed (0.6), so naming a number changed the sums it was in.
        /// </summary>
        public static void ConstNumbers(FakeWorld world)
        {
            const float local = 0.4f;
            var pixels = 100f;
            Expect.True(pixels * GameHeight / 768f == pixels * 0.6f / 768f, "a const float and its literal");
            Expect.True(pixels * Small == pixels * 0.139f, "a const float and its literal, another");
            Expect.True(pixels * local == pixels * 0.4f, "a local const float and its literal");
            var x = 7.0;
            Expect.True(x * Tenth == x * 0.1, "a const double and its literal");
        }

        /// <summary>An enum as text: a [Flags] combination, the order of values and names, formats, a constant joined to text, and Parse (MW0032).</summary>
        public static void EnumText(FakeWorld world)
        {
            Expect.Equal("Read, Write", (Access.Read | Access.Write).ToString(), "a [Flags] combination");
            Expect.Equal("None", Access.None.ToString(), "a [Flags] zero");
            Expect.Equal("Read, Write", $"{Access.Read | Access.Write}", "a [Flags] combination interpolated");
            Expect.Equal("Red,Green,Blue", string.Join(",", Enum.GetNames<Shade>()), "GetNames in order");
            Expect.Equal(3, Enum.GetValues<Shade>().Length, "GetValues");
            Expect.True(Enum.GetValues<Shade>()[0] == Shade.Red && Enum.GetValues<Shade>()[2] == Shade.Blue, "GetValues in order");
            Expect.Equal("2", Shade.Blue.ToString("D"), "ToString(\"D\")");
            Expect.Equal("00000002", Shade.Blue.ToString("X"), "ToString(\"X\")");
            Expect.Equal("Green x", (Shade)1 + " x", "a constant joined to text");
            Expect.True(Enum.Parse<Shade>("Blue") == Shade.Blue, "Parse<T>");
            Expect.True(Enum.Parse<Shade>("2") == Shade.Blue, "Parse<T> of a number");
            Expect.Equal("  Red", $"{Shade.Red,5}", "an interpolation's width");
        }

        /// <summary>
        /// A cast to a handle type, also the one a foreach makes, which the fork writes with no check (MW0035). The fake world's
        /// handles are CSharp.lua objects, so a check would pass here too: LuaRuntimeTests looks for it in the compiled script.
        /// </summary>
        public static void HandleCasts(FakeWorld world)
        {
            widget held = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var back = (unit)held;
            Expect.Same(held, back, "a cast to a handle type");
            var widgets = new List<widget> { held };
            var count = 0;
            foreach (unit each in widgets)
            {
                count++;
            }

            Expect.Equal(1, count, "a foreach's cast");
        }

        /// <summary>
        /// The forms no rule could see: small integers that wrap, a method group in a conditional, a long constant string local, a
        /// local function of another switch section, break and continue after a using declaration, a private indexer and LINQ that
        /// stops early.
        /// </summary>
        public static void Silent(FakeWorld world)
        {
            byte b = 255;
            b++;
            Expect.Equal(0, b, "byte ++");
            short s = 32767;
            s += 1;
            Expect.Equal(-32768, s, "short +=");
            ushort u = 0;
            u--;
            Expect.Equal(65535, u, "ushort --");
            sbyte sb = -128;
            sb--;
            Expect.Equal(127, sb, "sbyte --");

            Func<int, int>? twice = b == 0 ? Doubler.Twice : null;
            Expect.Equal(8, twice!(4), "a method group in a conditional");

            const string Long = Prefix + " that is longer than twenty-seven characters";
            Expect.Equal("A constant that is longer than twenty-seven characters", Long, "a long constant string local");

            Expect.Equal(2, Section(1), "a local function of another switch section");
            Expect.Equal(5, Section(2), "a local function of its own switch section");

            var log = new List<string>();
            for (var i = 0; i < 5; i++)
            {
                using var scope = new Logged(log, i);
                if (i == 1)
                {
                    continue;
                }

                if (i == 3)
                {
                    break;
                }

                log.Add("body " + i);
            }

            Expect.Equal("body 0,end 0,end 1,body 2,end 2,end 3", string.Join(",", log), "break and continue after a using declaration");

            Expect.Equal(9, new Grid().Read(3), "a private indexer");

            var disposed = new List<string>();
            Expect.Equal(1, Numbers(disposed).First(), "LINQ that stops early");
            Expect.Equal(1, disposed.Count, "LINQ that stops early disposes the iterator");
        }

        private const string Prefix = "A constant";

        private const float GameHeight = 0.6f;

        private const float Small = 0.139f;

        private const double Tenth = 0.1;

        private static string IsOneTwo(Pair? p) => p is (1, 2) ? "one-two" : "not";

        private static string RecordY(Point? p) => p is (0, var y) ? "y " + y : "not";

        private static string ObjectPair(object o) => o is Pair (3, 4) ? "pair" : "not";

        private static string Nested(Holder h) => h is { Pair: (5, 6) } ? "nested" : "not";

        private static string ArmOnNull(Pair? p) => p switch
        {
            (1, 2) => "one-two",
            null => "null",
            _ => "other",
        };

        private static string Size(int n) => n switch
        {
            > 10 => "big",
            < 0 => "negative",
            (0) => "zero",
            not 0 => "other",
        };

        private static string VarArm(int n) => n switch
        {
            var v when v > 5 => "var " + v,
            _ => "small",
        };

        private static int Sum(params List<int> items) => items.Sum();

        private static int Section(int n)
        {
            switch (n)
            {
                case 1:
                    return Twice(n);
                case 2:
                    int Twice(int x) => x * 2;
                    return Twice(n) + 1;
                default:
                    return 0;
            }
        }

        private static IEnumerable<int> Numbers(List<string> disposed)
        {
            try
            {
                yield return 1;
                yield return 2;
            }
            finally
            {
                disposed.Add("disposed");
            }
        }

        private class Pair
        {
            public int X;
            public int Y;

            public void Deconstruct(out int x, out int y)
            {
                x = X;
                y = Y;
            }
        }

        private record Point(int X, int Y);

        private class Holder
        {
            public Pair? Pair;
            public int Count;
        }

        private struct Spot
        {
            public int X;
        }

        private class Panel
        {
            public int Shown;

            public void Refresh()
            {
                Shown++;
            }
        }

        private class Counter
        {
            public int Value;

            public static Counter operator ++(Counter c) => new Counter { Value = c.Value + 1 };
            public static Counter operator --(Counter c) => new Counter { Value = c.Value - 1 };
            public static bool operator true(Counter c) => c.Value != 0;
            public static bool operator false(Counter c) => c.Value == 0;
            public static Counter operator &(Counter a, Counter b) => new Counter { Value = a.Value & b.Value };
            public static Counter operator |(Counter a, Counter b) => new Counter { Value = a.Value | b.Value };
        }

        private record Base(int A);

        private record Derived(int A, string B) : Base(A);

        private enum Shade
        {
            Red,
            Green,
            Blue,
        }

        private enum Bit
        {
            Low = 1,
            Sign = 1 << 31,
        }

        [Flags]
        private enum Access
        {
            None = 0,
            Read = 1,
            Write = 2,
        }

        private static class Doubler
        {
            public static int Twice(int x) => x * 2;
        }

        private sealed class Logged : IDisposable
        {
            private readonly List<string> log;
            private readonly int number;

            public Logged(List<string> log, int number)
            {
                this.log = log;
                this.number = number;
            }

            public void Dispose() => log.Add("end " + number);
        }

        private class Grid
        {
            private int this[int i] => i * 3;

            public int Read(int i) => this[i];
        }
    }
}
