using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private class OuterStatics
        {
            private static List<int> items = null!;
            private static string name = null!;
            private static int count = 5;
            private static List<string> started = new() { "a", "b" };

            static OuterStatics()
            {
                items = new List<int> { 1, 2 };
                name = "n";
            }

            public class Inner
            {
                public static int Total() => items.Count + count;

                public static string Name() => name;

                public static int Started() => started.Count;

                public class Deep
                {
                    public static int Sum() => items.Count + started.Count;
                }
            }
        }

        private class StartsOwn
        {
            private static List<Made> made = new();
            private static int count;

            static StartsOwn()
            {
                count = 1;
                made.Add(new Made());
                Made.Hits++;
            }

            public class Made
            {
                public static int Hits;
                private static int seen = count + 10;

                public static int Read() => count + made.Count + seen + Hits;
            }
        }

        private class EachOther
        {
            private static int x = 5;
            private static int ax;

            static EachOther()
            {
                ax = Other.Inside.Get() + 100;
            }

            public class Inside
            {
                public static int Get() => x + ax;
            }
        }

        private class Other
        {
            private static int y = 7;
            private static int by;

            static Other()
            {
                by = EachOther.Inside.Get() + 1000;
            }

            public class Inside
            {
                public static int Get() => y + by;
            }
        }

        /// <summary>A type nested in another reads the private static fields the outer type sets in its static constructor or with a starting value, used before the outer type itself (C149).</summary>
        public static void NestedReadsOuterStatics(FakeWorld world)
        {
            Expect.Equal(7, OuterStatics.Inner.Total(), "set in the static constructor and by a starting value");
            Expect.Equal("n", OuterStatics.Inner.Name(), "a text");
            Expect.Equal(2, OuterStatics.Inner.Started(), "a list with a starting value");
            Expect.Equal(4, OuterStatics.Inner.Deep.Sum(), "two types deep");
        }

        /// <summary>The outer type's static constructor makes an object of the nested type and reads its statics, and two types are each the other's outer and nested: no loop, no half-made type.</summary>
        public static void OuterConstructorUsesNestedType(FakeWorld world)
        {
            Expect.Equal(14, StartsOwn.Made.Read(), "the nested type used first, made by the outer's constructor");
            Expect.Equal(14, StartsOwn.Made.Read(), "and again");
            Expect.Equal("1117 1012", EachOther.Inside.Get() + " " + Other.Inside.Get(), "two types each in the other's constructor");
        }
    }
}
