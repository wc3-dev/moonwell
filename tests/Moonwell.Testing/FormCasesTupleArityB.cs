using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class FormCases
    {
        /// <summary>A tuple of three and a List of pairs, which come from the same generic, read right.</summary>
        public static void TupleArities(FakeWorld world)
        {
            var (a, b, text) = TripleOf(3, 4);
            Expect.Equal(3, a, "the first of three");
            Expect.Equal(4, b, "the second of three");
            Expect.Equal("t7", text, "the third of three");

            var pairs = new List<(int, int)> { (1, 2), (5, 6) };
            pairs.Add((7, 8));
            Expect.Equal(3, pairs.Count, "the pairs");
            Expect.Equal(6, pairs[1].Item2, "a pair's second");
            Expect.Equal(7, pairs[2].Item1, "an added pair's first");
        }
    }
}
