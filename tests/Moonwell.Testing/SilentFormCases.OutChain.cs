using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private static bool Rejected(string? name, Dictionary<string, int> map, string key) =>
            name == null || !map.TryGetValue(key, out var value) || value > 3;

        private static string Sorted(string? name, Dictionary<string, int> map, string key)
        {
            if (name != null && map.TryGetValue(key, out var first) && (first < 2 || !map.TryGetValue(name, out var second) || second > first))
            {
                return "kept";
            }

            return "dropped";
        }

        /// <summary>An out variable declared after the first test of a || chain is read by a later test of it.</summary>
        public static void OutVariableInOrChain(FakeWorld world)
        {
            var map = new Dictionary<string, int> { ["a"] = 5, ["b"] = 2 };
            Expect.True(Rejected(null, map, "a"), "no name: rejected by the first test");
            Expect.True(Rejected("x", map, "missing"), "no such key: rejected by the second test");
            Expect.True(Rejected("x", map, "a"), "a value above 3: rejected by the third test, which reads the out variable");
            Expect.True(!Rejected("x", map, "b"), "a value of 2: not rejected");
            Expect.Equal("kept", Sorted("a", map, "b"), "a chain with two out variables, the first in a test before the last");
            Expect.Equal("dropped", Sorted("b", map, "a"), "a chain with two out variables, the second read in the last test");
        }
    }
}
