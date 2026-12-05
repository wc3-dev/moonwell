namespace Moonwell
{
    /// <summary>The kind a test gave a game buff in a fake world, which RemoveMatching and CountMatching of <see cref="FakeGameBuffs"/> filter by.</summary>
    public sealed class FakeBuffKind
    {
        /// <summary>Whether the buff is positive; otherwise it is negative.</summary>
        public bool Positive;

        /// <summary>Whether the buff is magic.</summary>
        public bool Magic;

        /// <summary>Whether the buff is physical; a buff may be neither magic nor physical, as a stun is.</summary>
        public bool Physical;

        /// <summary>Whether the buff is an aura's.</summary>
        public bool Aura;

        /// <summary>Whether the buff is a timed life's.</summary>
        public bool TimedLife;

        /// <summary>Whether the buff is one the game dispels by itself.</summary>
        public bool AutoDispel;
    }
}
