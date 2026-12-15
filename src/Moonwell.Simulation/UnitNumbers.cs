namespace Moonwell
{
    /// <summary>The numbers a Simulation plays a unit type by, as its object data holds them. A unit takes its range, cooldown, damage, dice and acquisition range when it is made; its life, move speed and armor start from them and are read as they are at each step.</summary>
    public sealed class UnitNumbers
    {
        /// <summary>The most life, which a unit starts with.</summary>
        public float Life;

        /// <summary>The move speed a second; 0 or less never moves.</summary>
        public float MoveSpeed;

        /// <summary>The armor.</summary>
        public float Armor;

        /// <summary>The defense type a unit starts with, which the damage package reads: on .NET its object data's; Normal for numbers a test gives.</summary>
        public DefenseType DefenseType = DefenseType.Normal;

        /// <summary>The unit's level, which the experience of a kill of it goes by when <see cref="FakeWorld.KillsGiveExperience"/> is on; on .NET the object data's Level, 1 for numbers a test gives.</summary>
        public int Level = 1;

        /// <summary>The bounty a unit of the type awards: gold base, dice and sides, then lumber base, dice and sides; on .NET its object data's, 0 for numbers a test gives.</summary>
        internal int[] Bounty = new int[6];

        /// <summary>How far the attack reaches, centre to centre.</summary>
        public float AttackRange;

        /// <summary>The seconds from one swing to the next, rounded to whole steps.</summary>
        public float AttackCooldown;

        /// <summary>The seconds from the start of a swing (the attacked event) to its hit, or to the missile's launch for a ranged unit; on .NET the object data's Attack 1 - Animation Damage Point. 0, which numbers a test gives and a type with no object data keeps, lands the hit in the swing's own step. Divided by 1 + the attack speed bonus as the cooldown is.</summary>
        public float AttackDamagePoint;

        /// <summary>The speed of the attack's missile, a second; 0 for a hit with no flight (a melee or an instant weapon, whatever the object data's speed reads), which lands at the damage point. On .NET the object data's Attack 1 - Projectile Speed for a weapon that is neither normal nor instant.</summary>
        public float AttackMissileSpeed;

        /// <summary>How far in front of the attacker the missile starts, taken off the way it flies; on .NET the object data's Projectile Launch - Y. A way of 90 or less lands with the launch (seen 11-19).</summary>
        public float AttackLaunchY;

        /// <summary>How far past the attack range, edge to edge (the attack range and both units' collision sizes are added to it, centre to centre), a target may stand when the hit would land and still be hit; on .NET the object data's Attack 1 - Range Motion Buffer (a footman's 250, a knight's 300). Seen 12-13: a footman's hit landed at 400 and not at 425, a knight's at 450 and not at 475.</summary>
        public float AttackRangeBuffer = 250.0f;

        /// <summary>The unit's collision size, which the play adds to the ranges of its fights (seen 12-14); on .NET the object data's Collision Size (a peasant's 16, a footman's 31, a tauren's 48). 0, which numbers a test gives, leaves the size a case gave the unit, else 31.</summary>
        public float CollisionSize;

        /// <summary>How far an idle unit looks for an enemy to attack; 0 looks for none.</summary>
        public float AcquisitionRange;

        /// <summary>The damage of a swing before the dice.</summary>
        public int Damage;

        /// <summary>How many dice a swing adds.</summary>
        public int DamageDice;

        /// <summary>The sides of each die.</summary>
        public int DamageSides;

        /// <summary>The damage of the second weapon's attack before the dice; 0 for a unit with one weapon. The second weapon is read and set, not played: a simulated unit swings with its first.</summary>
        public int SecondDamage;

        /// <summary>How many dice the second weapon adds.</summary>
        public int SecondDamageDice;

        /// <summary>The sides of each die of the second weapon.</summary>
        public int SecondDamageSides;

        /// <summary>The seconds between the second weapon's attacks.</summary>
        public float SecondAttackCooldown;

        /// <summary>How far the second weapon's attack reaches.</summary>
        public float SecondAttackRange;

        /// <summary>The seconds from the start of a cast to its effect, a unit's cast point (Animation - Cast Point, ucpt); on .NET the object data's. 0 gives the effect with the cast's start.</summary>
        public float CastPoint;

        /// <summary>The seconds from a cast's effect to its finish when the ability has no casting time, a unit's cast backswing (Animation - Cast Backswing, ubsp); on .NET the object data's.</summary>
        public float CastBackswing;

        /// <summary>The mana a unit starts with, at most its most mana.</summary>
        public float Mana;

        /// <summary>The most mana.</summary>
        public float MaxMana;

        /// <summary>The food a unit of the type uses, its food cost.</summary>
        public int Food;

        /// <summary>The gold a mine of the type starts with: on .NET its Gold Mine ability's Max Gold; 0 for a type with none and for numbers a test gives.</summary>
        internal int Gold;

        /// <summary>The abilities a unit starts with at level 1, by id: on .NET its object data's, a hero's hero abilities left out; none for numbers a test gives.</summary>
        internal int[] Abilities = new int[0];

        /// <summary>The kinds a unit of the type is, from its object data's IsABuilding and classification on .NET; none for numbers a test gives.</summary>
        internal UnitKind[] Kinds = new UnitKind[0];

        /// <summary>What a unit of the type is targeted as, in the game's target flags: on .NET its object data's Targeted As; 0 for numbers a test gives, which the world reads as ground, air or a structure.</summary>
        internal int TargetedAs;

        /// <summary>Whether a unit of the type flies, from its object data's movement type Fly on .NET (a hover or amphibious type walks); false for numbers a test gives, which a test makes fly with MakeFlying.</summary>
        internal bool Flies;

        /// <summary>Whether a unit of the type is amphibious, from its object data's movement type Amphibious on .NET: the game reads it neither ground nor flying, though ground-only attacks and spells land on it (seen 12-14); false for numbers a test gives, which a test makes so with MakeAmphibious.</summary>
        internal bool Amphibious;

        /// <summary>A hero type's hero spells in the order its data lists them (at most 5), each as { ability id, levels, required hero level, level skip }; on .NET its object data's, empty for a hero with none. Null for a unit that is no hero, a spell whose data is not found, and numbers a test gives: the simulation then does not cap a hero's skill points.</summary>
        internal int[][]? HeroSpells;

        /// <summary>The height a flying unit of the type starts at and keeps as its default, its object data's Height (umvh) on .NET.</summary>
        internal float FlyHeight;

        /// <summary>Which weapons are enabled, 1 the first and 2 the second: on .NET its object data's; the first for numbers a test gives.</summary>
        internal int AttacksEnabled = 1;

        /// <summary>What each weapon may attack, in the game's target flags: on .NET its object data's; any kind of unit for numbers a test gives.</summary>
        internal int[] AttackTargets = { TargetLists.Kinds, 0 };

        /// <summary>Whether each weapon's attack type is magic: on .NET its object data's; neither for numbers a test gives.</summary>
        internal bool[] MagicAttacks = { false, false };
    }
}
