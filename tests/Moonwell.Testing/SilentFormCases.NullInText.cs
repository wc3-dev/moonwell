namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>A null beside text in a + chain, after a number, a bool or a char, is the empty text.</summary>
        public static void NullInTextChain(FakeWorld world)
        {
            var count = 5;
            var flag = true;
            var letter = 'c';
            var half = 1.5;
            var name = "q";
            Expect.Equal("a5", "a" + count + null, "after an int");
            Expect.Equal("aTrue", "a" + flag + null, "after a bool");
            Expect.Equal("acz", "a" + letter + null + "z", "after a char, then more text");
            Expect.Equal("1.51.5", "" + half + null + half, "after a double, then another");
            Expect.Equal("q", name + null, "after a text");
            Expect.Equal("q5", name + null + count, "in the middle");
            Expect.Equal("q", null + name, "first");
            Expect.Equal("a55", "a" + count + null + null + count, "twice in a row");
            var joined = "t";
            joined += "a" + count + null;
            Expect.Equal("ta5", joined, "in a compound assignment");
        }
    }
}
