namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private abstract class Kinded
        {
            public abstract string Kind { get; }

            public abstract int Level { get; protected set; }

            public string Describe() => Kind + "/" + this.Kind;

            public int Raise()
            {
                Level += 2;
                Level++;
                return Level;
            }

            public string InLambda()
            {
                System.Func<string> read = () => Kind;
                return read();
            }
        }

        private sealed class Wolf : Kinded
        {
            private int level = 1;

            public override string Kind => "wolf";

            public override int Level { get => level; protected set => level = value; }
        }

        /// <summary>An abstract property read by its bare name or through this in the class that declares it asks the override.</summary>
        public static void AbstractPropertyRead(FakeWorld world)
        {
            Kinded wolf = new Wolf();
            Expect.Equal("wolf/wolf", wolf.Describe(), "the bare name and this.Kind");
            Expect.Equal("wolf", wolf.InLambda(), "the bare name in a lambda");
            Expect.Equal(4, wolf.Raise(), "a compound assignment and ++ on an abstract property");
        }
    }
}
