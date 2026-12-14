using Moonwell;

// The analyzer rejects new of these classes (MW0046); the Lua tests show what an object with no handle reads without it.
#pragma warning disable MW0046

namespace Objects
{
    // What the objects read in the game: the Lua tests run the map and read the line it shows at the start.
    public sealed class Report : GameComponent
    {
        public override void OnGameStart()
        {
            var arthas = new Arthas();
            var firebolt = new Firebolt();
            Natives.DisplayTextToPlayer(Natives.Player(0), 0f, 0f, "objects: " + arthas.Default.GoldCost + " " + firebolt.Default.Damage[2] + " " + arthas.Default.MaxLife);
        }

        // A shared member with no handle reads the value the class declares: on an object its constructor made, and on the
        // class's default object.
        public static string Shared()
        {
            var arthas = new Arthas();
            return arthas.Default.MaxLife + " " + arthas.Default.Mana + " " + Unit.DefaultOf<Arthas>().MaxLife + " " + Unit.DefaultOf<Arthas>().Name;
        }

        // A reference of each level: the Elemental's levels 1 and 3 are Arthas, and level 2 is the standard Water Elemental.
        public static string Summoned()
        {
            var elemental = new Elemental();
            return elemental.Default.SummonedUnitType[1].Is<Arthas>() + " " + elemental.Default.SummonedUnitType[2].Is<Arthas>() + " " + elemental.Default.SummonedUnitType[3].Is<Arthas>();
        }

        // One default of a class: from its object, as the kind base's Default and as the core's, from another object of the class and from
        // the class, for a unit, a hero and an item, as a key too; the default of another class is another.
        public static bool SameDefault()
        {
            var arthas = new Arthas();
            var other = new Arthas();
            Unit unit = arthas;
            var counted = new System.Collections.Generic.Dictionary<UnitDefault, int> { [arthas.Default] = 1 };
            return arthas.Default == Unit.DefaultOf<Arthas>() && unit.Default == Unit.DefaultOf<Arthas>()
                && arthas.Default == arthas.Default && arthas.Default == other.Default && other.Default == unit.Default
                && arthas.Default == Hero.DefaultOf<Arthas>() && arthas.Default == Moonwell.Objects.StandardHero.DefaultOf<Arthas>()
                && arthas.Default.Equals(other.Default) && counted[other.Default] == 1
                && arthas.Default != Unit.DefaultOf<DarkArthas>() && arthas.Default != new DarkArthas().Default
                && new Claws().Default == new Claws().Default && new Claws().Default == Item.DefaultOf<Claws>()
                && new Claws().Default == Moonwell.Objects.StandardItem.DefaultOf<Claws>() && new Claws().Default != Item.DefaultOf<Flask>();
        }

        // An ability has no default object: its declared values read on the object a unit has of it.
        public static float BoltDamage(Unit unit)
        {
            return unit.AbilityOf<Firebolt>().Default.Damage[2];
        }

        // A unit's default object: its type's values, from the build's table by type id for a type no class of the map's declares.
        public static string DefaultOf(Unit unit)
        {
            return unit.Default.MaxLife + " " + unit.Default.Name;
        }

        // Arthas's description has no value: it reads as the empty text.
        public static string Described(Arthas arthas)
        {
            return arthas.Default.Description + "!";
        }

        // Choices read in the game as their enums' numbers: the mage's declared ones, the footman's standard ones, the zap's levels.
        public static string Chosen(Mage mage, Zap zap)
        {
            var declared = mage.Default.AttackType == AttackType.Magic && mage.Default.DefenseType == DefenseType.Divine
                && (mage.Default.Attack1TargetsAllowed & Moonwell.Objects.Targets.Enemies) != 0
                && mage.Default.DeathType == Moonwell.Objects.DeathType.CanRaiseDoesNotDecay;
            var standard = mage.Default.ArmorType == Moonwell.Objects.ArmorType.Metal && mage.Default.TargetedAs == Moonwell.Objects.Targets.Ground;
            return (declared ? "yes" : "no") + " " + (standard ? "yes" : "no") + " " + (int)zap.Default.TargetsAllowed[3];
        }

        // A unit's weapon sound reads as the enum a hit takes, numbered as the game numbers it; a unit with none reads None.
        public static string Sounded(Mage mage)
        {
            WeaponSound hit = mage.Default.Attack1WeaponSound;
            return hit + " " + (int)hit + " " + mage.Default.Attack2WeaponSound;
        }

        // A destructable's "Targeted As": the declared Gate's chain reads it, so the standard Demonic Gate it is based on has its value too.
        public static bool Debris(Gate gate)
        {
            return gate.Default.TargetedAs == Moonwell.Objects.Targets.Debris;
        }

        // The core enums are compiled to Lua with their names, so a name reads as on .NET.
        public static string CoreNamed(Mage mage)
        {
            return mage.Default.AttackType.ToString() + " " + mage.Default.DefenseType + " " + $"{AttackType.Hero}";
        }

        // A generic over a class the build leaves out of CSharp.lua (Mage only declares, so CSharp.lua gets an ignored stub of it): a list, an
        // array and a dictionary of lists must be made once the class exists, not as the script loads.
        public static string Squad()
        {
            var list = new System.Collections.Generic.List<Mage> { new Mage() };
            var array = new Mage[2];
            var groups = new System.Collections.Generic.Dictionary<string, System.Collections.Generic.List<Mage>> { ["a"] = list };
            return list.Count + " " + array.Length + " " + groups["a"].Count;
        }

        // The methods C# gives an enum, on a choice in game code: the enums are ignored, so the Lua has no type of theirs.
        // The analyzer rejects them (MW0010); the Lua tests show what they do without it.
#pragma warning disable MW0010
        public static string Named(Mage mage)
        {
            return mage.Default.DeathType.ToString();
        }

        public static string Joined(Mage mage)
        {
            return "death " + mage.Default.DeathType + " " + $"{mage.Default.DeathType}";
        }

        public static bool Flagged(Mage mage)
        {
            return mage.Default.Attack1TargetsAllowed.HasFlag(Moonwell.Objects.Targets.Enemies);
        }

        public static int Counted()
        {
            return System.Enum.GetValues(typeof(Moonwell.Objects.DeathType)).Length;
        }
#pragma warning restore MW0010

        public override void OnUnitDied(Unit dying, Unit? killer)
        {
            // Standard classes used only inside a reaction.
            Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.Get(0), 0f, 0f, Game.Instance, 0f);
            Unit.Create<Moonwell.Objects.Human.Units.Rifleman>(Player.Get(0), 0f, 0f, Game.Instance, 0f);
        }
    }
}
