using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>
    /// A <c>for</c> bounded by <c>x.Count</c> whose body changes the size of <c>x</c> reads the bound on every pass, as C#
    /// does (CSharp.lua 2.0.4-moonwell.40): a numeric Lua <c>for</c> read it once, so an added element was never visited and
    /// a removal left the loop reading past the end.
    /// </summary>
    public static partial class FormCases
    {
        /// <summary>A loop over a List that adds to it visits the added element, and one that removes does not read past the end.</summary>
        public static void ResizedBoundList(FakeWorld world)
        {
            var added = new List<int> { 1, 2, 3 };
            var seen = new List<int>();
            for (var i = 0; i < added.Count; i++)
            {
                seen.Add(added[i]);
                if (added[i] == 1)
                {
                    added.Add(4);
                }
            }

            Expect.Equal("1,2,3,4", string.Join(",", seen), "a List that is added to");

            var removed = new List<int> { 1, 2, 3, 4, 5 };
            seen.Clear();
            for (var i = 0; i < removed.Count; i++)
            {
                seen.Add(removed[i]);
                if (removed[i] % 2 == 0)
                {
                    removed.RemoveAt(i);
                }
            }

            Expect.Equal("1,2,4", string.Join(",", seen), "a List that is removed from");
            Expect.Equal("1,3,5", string.Join(",", removed), "a List that is removed from, left");

            var inserted = new List<int> { 5, 6 };
            var passes = 0;
            for (var i = 0; i < inserted.Count; i++)
            {
                passes++;
                if (inserted.Count < 5)
                {
                    inserted.Insert(0, i);
                }
            }

            Expect.Equal(5, passes, "a List that is inserted into");
        }

        /// <summary>A call followed directly by break or return keeps the loop as it was, and reads the same.</summary>
        public static void ResizedBoundListBreak(FakeWorld world)
        {
            var list = new List<int> { 1, 2, 3 };
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == 2)
                {
                    list.Add(9);
                    break;
                }
            }

            Expect.Equal("1,2,3,9", string.Join(",", list), "an Add before a break");
            Expect.Equal(3, ResizedFindAndRemove(new List<int> { 4, 5, 6 }, 6), "a Remove before a return");
        }

        /// <summary>A loop that only reads is the control.</summary>
        public static void ResizedBoundReadOnly(FakeWorld world)
        {
            var list = new List<int> { 1, 2, 3, 4 };
            var sum = 0;
            for (var i = 0; i < list.Count; i++)
            {
                sum += list[i];
            }

            Expect.Equal(10, sum, "a read-only loop");
        }

        /// <summary>A Queue that is dequeued from and enqueued to in the loop.</summary>
        public static void ResizedBoundQueue(FakeWorld world)
        {
            var queue = new Queue<int>(new[] { 1, 2, 3 });
            var seen = new List<int>();
            for (var i = 0; i < queue.Count; i++)
            {
                var x = queue.Dequeue();
                seen.Add(x);
                if (x == 1)
                {
                    queue.Enqueue(9);
                }
            }

            Expect.Equal("1,2", string.Join(",", seen), "a Queue");
            Expect.Equal(2, queue.Count, "a Queue, left");
        }

        /// <summary>A Stack that is popped from and pushed to in the loop.</summary>
        public static void ResizedBoundStack(FakeWorld world)
        {
            var stack = new Stack<int>(new[] { 1, 2, 3 });
            var seen = new List<int>();
            for (var i = 0; i < stack.Count; i++)
            {
                var x = stack.Pop();
                seen.Add(x);
                if (x == 3)
                {
                    stack.Push(7);
                }
            }

            Expect.Equal("3,7", string.Join(",", seen), "a Stack");
            Expect.Equal(2, stack.Count, "a Stack, left");
        }

        /// <summary>A HashSet that is added to and removed from in the loop.</summary>
        public static void ResizedBoundSet(FakeWorld world)
        {
            var added = new HashSet<int> { 1, 2, 3 };
            var passes = 0;
            for (var i = 0; i < added.Count; i++)
            {
                passes++;
                if (added.Count < 6)
                {
                    added.Add(10 + i);
                }
            }

            Expect.Equal(6, passes, "a HashSet that is added to");
            Expect.Equal(6, added.Count, "a HashSet that is added to, left");

            var removed = new HashSet<int> { 0, 1, 2, 3, 4 };
            passes = 0;
            for (var i = 0; i < removed.Count; i++)
            {
                passes++;
                removed.Remove(i);
            }

            Expect.Equal(3, passes, "a HashSet that is removed from");
        }

        /// <summary>A Dictionary whose key is set or removed in the loop.</summary>
        public static void ResizedBoundDictionary(FakeWorld world)
        {
            var set = new Dictionary<int, int> { [0] = 0 };
            var passes = 0;
            for (var i = 0; i < set.Count; i++)
            {
                passes++;
                if (set.Count < 5)
                {
                    set[10 + i] = i;
                }
            }

            Expect.Equal(5, passes, "a Dictionary whose key is set");
            Expect.Equal(5, set.Count, "a Dictionary whose key is set, left");

            var removed = new Dictionary<int, int> { [0] = 0, [1] = 1, [2] = 2, [3] = 3, [4] = 4 };
            passes = 0;
            for (var i = 0; i < removed.Count; i++)
            {
                passes++;
                removed.Remove(i);
            }

            Expect.Equal(3, passes, "a Dictionary whose key is removed");
            Expect.Equal(2, removed.Count, "a Dictionary whose key is removed, left");
        }

        private static int ResizedFindAndRemove(List<int> list, int value)
        {
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] == value)
                {
                    list.Remove(value);
                    return list.Count + 1;
                }
            }

            return -1;
        }
    }
}
