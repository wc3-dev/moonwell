using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Pool
        {
            public readonly List<int> Items = new List<int> { 1, 2, 3 };

            public void Grow(int n) => Items.Add(n);
        }

        private static void AddTo(List<int> list, int n) => list.Add(n);

        private static int ThroughAlias()
        {
            var list = new List<int> { 1, 2, 3 };
            var alias = list;
            var visits = 0;
            for (var i = 0; i < list.Count; i++)
            {
                visits++;
                if (i < 3)
                {
                    alias.Add(i);
                }
            }

            return visits;
        }

        private static int ThroughMethod()
        {
            var pool = new Pool();
            var visits = 0;
            for (var i = 0; i < pool.Items.Count; i++)
            {
                visits++;
                if (i < 3)
                {
                    pool.Grow(i);
                }
            }

            return visits;
        }

        private static int ThroughFunction()
        {
            var list = new List<int> { 1, 2, 3 };
            var visits = 0;
            for (var i = 0; i < list.Count; i++)
            {
                visits++;
                if (i < 3)
                {
                    AddTo(list, i);
                }
            }

            return visits;
        }

        private static int ThroughConditional()
        {
            var list = new List<int> { 1, 2, 3 };
            var visits = 0;
            for (var i = 0; i < list!.Count; i++)
            {
                visits++;
                if (i < 3)
                {
                    list?.Add(i);
                }
            }

            return visits;
        }

        private static int ThroughDelegate()
        {
            var list = new List<int> { 1, 2, 3 };
            System.Action<int> add = n => list.Add(n);
            var visits = 0;
            for (var i = 0; i < list!.Count; i++)
            {
                visits++;
                if (i < 3)
                {
                    add(i);
                }
            }

            return visits;
        }

        private static int RemovalWithoutStepBack()
        {
            var list = new List<int> { 1, 2, 3, 4, 5, 6 };
            var other = list;
            var seen = 0;
            for (var i = 0; i < list!.Count; i++)
            {
                seen += list[i];
                if (list[i] % 2 == 0)
                {
                    other.RemoveAt(i);
                }
            }

            return seen;
        }

        /// <summary>A for bounded by Count whose body changes the collection through an alias, a method, a function, ?. or a delegate reads the bound on every pass.</summary>
        public static void CountLoopChangedThroughSomethingElse(FakeWorld world)
        {
            Expect.Equal(6, ThroughAlias(), "an alias");
            Expect.Equal(6, ThroughMethod(), "a method of another object");
            Expect.Equal(6, ThroughFunction(), "a function that takes the list");
            Expect.Equal(6, ThroughConditional(), "?.Add");
            Expect.Equal(6, ThroughDelegate(), "a delegate made of a lambda");
            Expect.Equal(1 + 2 + 4 + 6, RemovalWithoutStepBack(), "a removal through an alias, with no step back");
        }
    }
}



