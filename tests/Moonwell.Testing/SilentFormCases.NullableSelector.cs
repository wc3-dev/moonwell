using System.Collections.Generic;
using System.Linq;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Leveled
        {
            public int Level;
            public int? Bonus;
        }

        private static string Show(int? value) => value?.ToString() ?? "null";

        private static string Show(double? value) => value?.ToString() ?? "null";

        /// <summary>Max, Min, Sum and Average with a selector to a nullable give null (or 0) of an empty sequence, and leave the nulls out; the same with the selector as a named argument.</summary>
        public static void NullableSelectorLinq(FakeWorld world)
        {
            var none = new List<Leveled>();
            var some = new List<Leveled> { new() { Level = 1, Bonus = 4 }, new() { Level = 2 }, new() { Level = 3, Bonus = 9 } };
            var blank = new List<Leveled> { new() { Level = 1 }, new() { Level = 2 } };
            Expect.Equal("null null", Show(none.Max(x => x.Bonus)) + " " + Show(none.Min(x => x.Bonus)), "Max and Min of nothing");
            Expect.Equal("null null", Show(blank.Max(x => x.Bonus)) + " " + Show(blank.Min(x => x.Bonus)), "Max and Min of only nulls");
            Expect.Equal("9 4", Show(some.Max(x => x.Bonus)) + " " + Show(some.Min(x => x.Bonus)), "Max and Min with nulls among them");
            Expect.Equal("0 13 0", Show(none.Sum(x => x.Bonus)) + " " + Show(some.Sum(x => x.Bonus)) + " " + Show(blank.Sum(x => x.Bonus)), "Sum");
            Expect.Equal("null 6.5 null", Show(none.Average(x => x.Bonus)) + " " + Show(some.Average(x => x.Bonus)) + " " + Show(blank.Average(x => x.Bonus)), "Average");
            Expect.Equal("null 9", Show(none.Max(selector: x => x.Bonus)) + " " + Show(some.Max(selector: x => x.Bonus)), "a named selector");
            Expect.Equal("null 4", Show(none.Min(selector: x => x.Bonus)) + " " + Show(some.Min(selector: x => x.Bonus)), "a named selector of Min");
            Expect.Equal("3", some.Max(x => x.Level).ToString(), "a plain int stays");
            Expect.Throws<System.InvalidOperationException>(() => none.Max(x => x.Level), "an empty sequence of int throws");
        }
    }
}
