using System;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>CompareTo of a char, byte, sbyte, short and ushort gives the difference, as .NET does; an int and a text give -1, 0 or 1.</summary>
        public static void CompareToGivesDifference(FakeWorld world)
        {
            Expect.Equal(2, 'c'.CompareTo('a'), "a char");
            Expect.Equal(-4, ((byte)5).CompareTo((byte)9), "a byte");
            Expect.Equal(-7, ((sbyte)-3).CompareTo((sbyte)4), "an sbyte");
            Expect.Equal(2, ((short)3).CompareTo((short)1), "a short");
            Expect.Equal(7, ((ushort)9).CompareTo((ushort)2), "a ushort");
            Expect.Equal(2, 'c'.CompareTo((object)'a'), "a char with an object");
            Expect.Equal(-1, 5.CompareTo(9), "an int stays -1");
            Expect.Equal(1, "b".CompareTo("a"), "a text stays 1");
            Expect.Equal(0, 'x'.CompareTo('x'), "equal");
        }
    }
}
