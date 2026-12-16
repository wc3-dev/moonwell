namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private enum DoorKind
        {
            Open,
            Shut,
        }

        /// <summary>An anonymous object's text is { X = 1, Name = bob }, with a char as its letter and an enum as its name.</summary>
        public static void AnonymousObjectText(FakeWorld world)
        {
            var a = new { X = 1, Name = "bob" };
            Expect.Equal("{ X = 1, Name = bob }", a.ToString(), "ToString");
            Expect.Equal("p: { X = 1, Name = bob }", $"p: {a}", "in a hole");
            Expect.Equal("q{ X = 1, Name = bob }", "q" + a, "joined");
            Expect.Equal("{ C = c, F = 1.5, B = True }", new { C = 'c', F = 1.5, B = true }.ToString(), "a char, a double and a bool");
            Expect.Equal("{ K = Shut }", new { K = DoorKind.Shut }.ToString(), "an enum");
            Expect.Equal("{ In = { Q = 2 }, Z = 3 }", new { In = new { Q = 2 }, Z = 3 }.ToString(), "one inside another");
            Expect.Equal("{ S =  }", new { S = (string?)null }.ToString(), "a null");
            Expect.True(new { X = 1, Name = "bob" }.Equals(a), "equal objects stay equal");
        }
    }
}
