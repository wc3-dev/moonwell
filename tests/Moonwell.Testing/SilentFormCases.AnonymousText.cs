namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private enum DoorKind
        {
            Open,
            Shut,
        }

        private enum SuitKind
        {
            Hearts,
            Spades,
        }

        private sealed class KeyRow
        {
            public int @end = 3;
            public int @local = 4;
            public int Ö = 6;
            public string Name = "n";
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

        /// <summary>Two enums of one member name are two shapes, each with its own names, and members named like a word of the Lua, taken over from a member or with letters outside ASCII, are written and read under one key.</summary>
        public static void AnonymousObjectShapes(FakeWorld world)
        {
            var hearts = new { Col = SuitKind.Spades };
            var door = new { Col = DoorKind.Shut };
            Expect.Equal("{ Col = Shut } { Col = Spades }", door + " " + hearts, "two enums under one member name");
            Expect.True(!door.Equals((object)hearts), "of two types");
            Expect.True(door.Equals(new { Col = DoorKind.Shut }), "and equal to its own");
            var row = new KeyRow();
            var taken = new { row.end, row.local, row.Ö, row.Name, Plain = 'p' };
            Expect.Equal("{ end = 3, local = 4, Ö = 6, Name = n, Plain = p }", taken.ToString(), "members taken over from fields named like Lua words");
            Expect.Equal(13, taken.end + taken.local + taken.Ö, "read by the same names");
            var named = new { @end = 1, @nil = 2, @default = 4, @base = 6 };
            Expect.Equal("{ end = 1, nil = 2, default = 4, base = 6 }", named.ToString(), "members named so");
            Expect.Equal(13, named.end + named.nil + named.@default + named.@base, "and read");
            Expect.Equal("{ end = 9, nil = 2, default = 4, base = 6 }", (named with { @end = 9 }).ToString(), "with");
        }
    }
}
