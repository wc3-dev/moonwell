namespace Moonwell
{
    /// <summary>Tags the game adds to a unit's animation names, as Unit.AddAnimationTag takes them; any other tag the game takes works as text, such as "upgrade first".</summary>
    public static class AnimationTag
    {
        /// <summary>The model's other form, as a Druid of the Talon's: "alternate".</summary>
        public const string Alternate = "alternate";

        /// <summary>Raised shield, as a footman's Defend: "defend".</summary>
        public const string Defend = "defend";

        /// <summary>Carrying gold: "gold".</summary>
        public const string Gold = "gold";

        /// <summary>Carrying lumber: "lumber".</summary>
        public const string Lumber = "lumber";

        /// <summary>The Slam variant of the attack, as a hero model's "Attack Slam": "slam". Add it before the swing that should slam (on a landed hit, say) and remove it on the next hit or on death; with it on, every attack plays the slam (seen 0.46.0, a hero whose model has Attack Slam - 1 and Attack Slam - 2).</summary>
        public const string Slam = "slam";

        /// <summary>Working, as a building at work: "work".</summary>
        public const string Work = "work";
    }
}
