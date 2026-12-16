namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private record Tagged(int Id)
        {
            public override string ToString() => "own";
        }

        private record Marked(int Id, char Letter, DoorKind Kind)
        {
            public int Extra = 4;
            public static int Total => 5;
            protected int Quiet => 6;
        }

        private record Marked2(int Id, char Letter, DoorKind Kind, string Note) : Marked(Id, Letter, Kind);

#pragma warning disable CS8907 // the parameter that is no property is the case
        private record Base3(int A)
        {
            public virtual int B => 3;
        }

        private record Same3(int A, int B) : Base3(A);

        private record Start3(int A)
        {
            public int B { get; } = 5;
        }

        private record Same4(int A, int B) : Start3(A);
#pragma warning restore CS8907

        /// <summary>A record's text shows its public fields, a char as its letter and an enum as its name, and leaves out what is static or not public; a derived record's follows the base's.</summary>
        public static void RecordText(FakeWorld world)
        {
            Expect.Equal("Marked { Id = 1, Letter = c, Kind = Shut, Extra = 4 }", new Marked(1, 'c', DoorKind.Shut).ToString(), "fields, a char and an enum");
            Expect.Equal("Marked2 { Id = 2, Letter = z, Kind = Open, Extra = 4, Note = hi }", new Marked2(2, 'z', DoorKind.Open, "hi").ToString(), "a derived record");
            Expect.Equal("a Marked { Id = 1, Letter = c, Kind = Shut, Extra = 4 }", $"a {new Marked(1, 'c', DoorKind.Shut)}", "in a hole");
            Marked changed = new Marked(1, 'c', DoorKind.Shut) with { Extra = 9 };
            Expect.Equal("Marked { Id = 1, Letter = c, Kind = Shut, Extra = 9 }", changed.ToString(), "after with");
            Expect.Equal("own", new Tagged(1).ToString(), "a ToString of its own");
        }

        /// <summary>A positional parameter named like a member the record inherits makes no property and keeps no value: the text shows the base's.</summary>
        public static void RecordParameterNamedLikeInherited(FakeWorld world)
        {
            Expect.Equal("Same3 { A = 1, B = 3 }", new Same3(1, 2).ToString(), "a getter of the base");
            Expect.Equal("3", new Same3(1, 2).B.ToString(), "and its value");
            Expect.Equal("Same4 { A = 1, B = 5 }", new Same4(1, 2).ToString(), "a property the base sets");
            var (a, b) = new Same4(7, 8);
            Expect.Equal("7 5", a + " " + b, "deconstructed reads the properties");
        }
    }
}
