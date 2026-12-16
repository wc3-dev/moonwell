using System;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>The least int or long divided by a constant -1, and its remainder, throw OverflowException, as .NET does; other values divide as before.</summary>
        public static void LeastValueDividedByMinusOne(FakeWorld world)
        {
            int least = int.MinValue;
            long leastLong = long.MinValue;
            Expect.Throws<OverflowException>(() => { var r = least / -1; }, "int / -1");
            Expect.Throws<OverflowException>(() => { var r = least % -1; }, "int % -1");
            Expect.Throws<OverflowException>(() => { var r = leastLong / -1L; }, "long / -1");
            Expect.Throws<OverflowException>(() => { var r = leastLong % -1L; }, "long % -1");
            Expect.Throws<OverflowException>(() => { var r = least; r /= -1; }, "int /= -1");
            Expect.Equal(-7, 7 / -1, "7 / -1");
            Expect.Equal(7, -7 / -1, "-7 / -1");
            int seven = 7;
            Expect.Equal("-7 0 7", seven / -1 + " " + (seven % -1) + " " + (-seven / -1), "a variable");
            Expect.Equal("-5", (5L / -1L).ToString(), "long");
            Expect.Equal(int.MaxValue.ToString(), (-int.MaxValue / -1).ToString(), "the greatest, negated");
            Expect.Equal("2147483647", ((least + 1) / -1).ToString(), "the least but one");
        }
    }
}
