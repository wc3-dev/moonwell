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

        /// <summary>A type nested in another reads the private static fields the outer type sets in its static constructor or with a starting value, used before the outer type itself (C149).</summary>
        public static void NestedReadsOuterStatics(FakeWorld world)
        {
            Expect.Equal(7, OuterStatics.Inner.Total(), "set in the static constructor and by a starting value");
            Expect.Equal("n", OuterStatics.Inner.Name(), "a text");
            Expect.Equal(2, OuterStatics.Inner.Started(), "a list with a starting value");
            Expect.Equal(4, OuterStatics.Inner.Deep.Sum(), "two types deep");
        }
    }
}
