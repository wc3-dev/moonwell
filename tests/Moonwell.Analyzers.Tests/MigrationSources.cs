namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The object classes of the template and of some Build fixtures as they were at the tag v0.42.0, in the shape that declared values as members
/// of the class: the input of the migration's end-to-end test. Each project is its files, by their path in the project.
/// </summary>
internal static class MigrationSources
{
    public static readonly (string Name, (string Path, string Text)[] Files)[] Projects =
    {
        ("Template", new[]
        {
            ("Heroes/Champion.cs", Source1),
            ("Heroes/KillCounter.cs", Source2),
            ("Heroes/Smite.cs", Source3),
            ("Map.cs", Source4),
            ("Start.cs", Source5),
        }),
        ("Objects", new[]
        {
            ("Map.cs", Source6),
            ("Objects.cs", Source7),
            ("Report.cs", Source8),
        }),
        ("Sample", new[]
        {
            ("Objects.cs", Source9),
        }),
        ("RawSets", new[]
        {
            ("Objects.cs", Source10),
        }),
        ("SetupHelper", new[]
        {
            ("Objects.cs", Source11),
        }),
        ("LevelInAbstractBase", new[]
        {
            ("Objects.cs", Source12),
        }),
        ("BeyondLimits", new[]
        {
            ("Objects.cs", Source13),
        }),
    };

    private const string Source1 = """
using Moonwell;
using Moonwell.Objects;

namespace MoonwellMap.Heroes
{
    /// <summary>A Paladin of the map's own: Smite in place of Holy Light, and a kill counter from the start.</summary>
    [ObjectId("H001")]
    public sealed class Champion : Human.Units.Paladin
    {
        public Champion()
        {
            Name = "Champion";
            MaxLife = MaxLife + 200;
            HeroAbilities.Replace<Human.Abilities.HolyLight, Smite>();
            Components.Add(new KillCounter());
        }
    }
}

""";

    private const string Source2 = """
using Moonwell;

namespace MoonwellMap.Heroes
{
    /// <summary>Counts the unit's kills, tells its owner each time, and heals the unit a tenth of its life.</summary>
    public sealed class KillCounter : UnitComponent
    {
        private int kills;

        public override void OnKill(Unit killedUnit)
        {
            kills++;
            Unit.Owner.Print("Kills: " + kills);
            Unit.Life += Unit.MaxLife * 0.1f;
        }
    }
}

""";

    private const string Source3 = """
using Moonwell;
using Moonwell.Objects;

namespace MoonwellMap.Heroes
{
    /// <summary>A Storm Bolt with damage of its own, which tells the caster's owner whom it was thrown at.</summary>
    [ObjectId("A001")]
    public sealed class Smite : Human.Abilities.StormBolt
    {
        public Smite()
        {
            Name = "Smite";
            Damage = Levels(75f, 150f, 225f);
            Describe("Smite", tip => $"Deals {tip[Damage]} damage and stuns the target.");
        }

        public override void OnCast(Cast cast)
        {
            // A unit's name is in each player's own language, so it is read on the owner's machine only.
            Local.For(cast.Caster.Owner, () =>
            {
                var target = cast.Target == null ? "nothing" : cast.Target.Name;
                cast.Caster.Owner.Print("Smite, level " + cast.Level + ", at " + target);
            });
        }
    }
}

""";

    private const string Source4 = """
using Moonwell;

namespace MoonwellMap
{
    /// <summary>The map's settings, and the components the game starts with.</summary>
    public sealed class Settings : Map
    {
        public Settings()
        {
            Name = "MoonwellMap";
            Author = "";
            Description = "A map made with Moonwell.";
            RecommendedPlayers = "1";
            Components.Add(new Start());
        }
    }
}

""";

    private const string Source5 = """
using Moonwell;
using Moonwell.Objects;
using MoonwellMap.Heroes;

namespace MoonwellMap
{
    /// <summary>Shows everyone the Moonwell version, gives the first player a champion at their start location, and puts three footmen nearby to fight.</summary>
    public sealed class Start : GameComponent
    {
        public override void OnGameStart()
        {
            Game.Print("Moonwell " + Package.Version);

            var player = Player.One;
            var x = player.StartX;
            var y = player.StartY;
            Unit.Create<Champion>(player, x, y, Game.Instance);

            var enemy = Player.NeutralAggressive;
            for (var i = 0; i < 3; i++)
            {
                Unit.Create<Human.Units.Footman>(enemy, x - 200f + i * 200f, y + 600f, Game.Instance);
            }
        }
    }
}

""";

    private const string Source6 = """
using Moonwell;

namespace Objects
{
    public sealed class ObjectsMap : Map
    {
        public ObjectsMap()
        {
            Name = "Objects map";
            Components.Add(new Report());
        }
    }
}

""";

    private const string Source7 = """
using Moonwell;
// Both usings, as a map writes them: Items and Destructables are Moonwell.Objects' groups, which nothing in Moonwell may clash with.
using Moonwell.Objects;

namespace Objects
{
    public sealed class Rage : UnitComponent
    {
    }

    [Moonwell.Objects.ObjectId("H001")]
    public class Arthas : Moonwell.Objects.Human.Units.Paladin
    {
        public Arthas()
        {
            Name = "Arthas";
            MaxLife = MaxLife * 2;
            GoldCost = GoldCost * 2;
            Abilities.Add<Firebolt>();
            HeroAbilities.Remove<Moonwell.Objects.Human.Abilities.DevotionAura>();
            Components.Add(new Rage());
        }
    }

    [Moonwell.Objects.ObjectId("H002")]
    public class DarkArthas : Arthas
    {
        public DarkArthas()
        {
            Name = "Dark Arthas";
        }
    }

    [Moonwell.Objects.ObjectId("A002")]
    public class Firebolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public Firebolt()
        {
            Name = "Firebolt";
            Damage = Levels(100f, 200f, 300f);
            Tooltip = PerLevel(level => $"Deals {Damage[level]} damage");
        }
    }

    [Moonwell.Objects.ObjectId("A004")]
    public class Tuned : Firebolt
    {
        public Tuned()
        {
            // One level put by itself wins over the whole field Firebolt put.
            Set("Htb1", 2, 250f);
            Set("ahky", "T");
        }
    }

    [Moonwell.Objects.ObjectId("A001")]
    public class Elemental : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Elemental()
        {
            SummonedUnitType[1].Set<Arthas>();
            SummonedUnitType[3].Set<Arthas>();
        }
    }

    // One call for every level, before the level count is put and after it; a level put by itself after the call wins.
    [Moonwell.Objects.ObjectId("A008")]
    public class Horde : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Horde()
        {
            SummonedUnitType.Set<Arthas>();
            SummonedUnitType[2].Set<Mage>();
            LevelCount = 4;
        }
    }

    [Moonwell.Objects.ObjectId("A009")]
    public class Legion : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Legion()
        {
            LevelCount = 5;
            SummonedUnitType.Set<Arthas>();
        }
    }

    [Moonwell.Objects.ObjectId("A003")]
    public class Portal : Moonwell.Objects.Creeps.Abilities.DarkPortal
    {
        public Portal()
        {
            SpawnedUnits.Add<Arthas>();
        }
    }

    [Moonwell.Objects.ObjectId("h002")]
    public class Drilled : Moonwell.Objects.Human.Units.Footman
    {
        public Drilled()
        {
            // Every list call runs again in the game, where it does nothing.
            Abilities.Set<Firebolt>();
            Abilities.Set<Firebolt, Tuned>();
            Abilities.Set<Firebolt, Tuned, Elemental>();
            Abilities.Set<Firebolt, Tuned, Elemental, Portal>();
            Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt>();
            Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned>();
            Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned, Elemental>();
            Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned, Elemental, Portal>();
            Abilities.Replace<Portal, Moonwell.Objects.Human.Abilities.Defend>();
            Abilities.Add<Firebolt>();
            Abilities.Remove<Tuned>();
        }
    }

    [Moonwell.Objects.ObjectId("h001")]
    public class Duelist : Moonwell.Objects.Human.Units.Footman
    {
        public Duelist()
        {
            if (Abilities.Contains<Moonwell.Objects.Human.Abilities.Defend>())
            {
                Name = "Defender";
            }

            DefaultActiveAbility.Set<Firebolt>();
            IsABuilding = true;

            // A lambda inside a constructor counts as the constructor.
            System.Action learn = () => Abilities.Add<Firebolt>();
            learn();
        }
    }

    [Moonwell.Objects.ObjectId("B001", Carrier = "A005")]
    public class Burn : Moonwell.Objects.NightElf.Buffs.Immolation
    {
        public Burn()
        {
            Name = "Burn";
        }
    }

    // Inherits Buff itself, not a standard buff: it shows no icon and has no object.
    public class Smoke : Buff
    {
    }

    [Moonwell.Objects.ObjectId("I001")]
    public class Claws : Items.ClawsOfAttack15
    {
        public Claws()
        {
            GoldCost = 900;
        }
    }

    [Moonwell.Objects.ObjectId("B001")]
    public class Gate : Destructables.DemonicGate
    {
        public static string? Read;

        public Gate()
        {
            Name = "Gate";
            MaxLife = 5000f;
            Read = "" + MaxLife;
        }
    }

    [Moonwell.Objects.ObjectId("D001")]
    public class Rock : Moonwell.Objects.Doodads.RocksBRrk
    {
        public Rock()
        {
            Name = "Rock";
        }
    }

    [Moonwell.Objects.ObjectId("R001")]
    public class Forge : Moonwell.Objects.Human.Upgrades.IronForgedSwords
    {
        public Forge()
        {
            Name = Levels("Forge 1", "Forge 2", "Forge 3");
        }
    }

    // Choices: a text, a list and a number in the object file; a choice the same as the footman's is not written.
    // The attack and defense types are core Moonwell's enums; inside the class AttackType.Magic is the enum, as in the guide.
    [Moonwell.Objects.ObjectId("h003")]
    public class Mage : Moonwell.Objects.Human.Units.Footman
    {
        public Mage()
        {
            AttackType = AttackType.Magic;
            DefenseType = DefenseType.Divine;
            Attack1TargetsAllowed = Moonwell.Objects.Targets.Air | Moonwell.Objects.Targets.Enemies;
            DeathType = Moonwell.Objects.DeathType.CanRaiseDoesNotDecay;
            Type = Moonwell.Objects.MoveType.Foot;
            TargetedAs = Moonwell.Objects.Targets.Ground;
        }
    }

    // A choice for each level.
    [Moonwell.Objects.ObjectId("A006")]
    public class Zap : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public Zap()
        {
            TargetsAllowed = Levels(
                Moonwell.Objects.Targets.Air | Moonwell.Objects.Targets.Enemies,
                Moonwell.Objects.Targets.Ground,
                Moonwell.Objects.Targets.Ground | Moonwell.Objects.Targets.Structure);
        }
    }

    // One value for every level, through Levels' implicit conversion: the constructor runs again in the game when it is registered.
    [Moonwell.Objects.ObjectId("A007")]
    public class Steady : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public Steady()
        {
            ManaCost = 60;
            Duration = 30f;
        }
    }

    // Reads the default object of a class the registry registers after it (by name): its constructor runs again in the game.
    [Moonwell.Objects.ObjectId("h004")]
    public class Recruiter : Moonwell.Objects.Human.Units.Footman
    {
        public Recruiter()
        {
            GoldCost = Moonwell.Unit.Default<Veteran>().GoldCost + 5;
        }
    }

    [Moonwell.Objects.ObjectId("h005")]
    public class Veteran : Moonwell.Objects.Human.Units.Knight
    {
        public Veteran()
        {
            Costs.Put(this, 250);
        }
    }

    // A setup helper: it sets a declared field of the object a constructor hands it, and runs again in the game.
    public static class Costs
    {
        public static void Put(StandardUnit unit, int gold)
        {
            unit.GoldCost = gold;
        }
    }

    // Reads its type's default object in its own reaction: bare, through this, and (the item) through base.
    [Moonwell.Objects.ObjectId("h006")]
    public class Sentinel : Moonwell.Objects.Human.Units.Footman
    {
        public static string? Read;

        public Sentinel()
        {
            MaxLife = 500;
        }

        public override void OnDeath(Moonwell.Unit? killerUnit)
        {
            var same = Default == Moonwell.Unit.Default<Sentinel>() && this.Default == Default;
            // An int read bare and made a float: the build writes both the receiver and the conversion.
            float gold = Default.GoldCost;
            Read = Default.MaxLife + " " + this.Default.MaxLife + " " + (same ? "same" : "other") + " " + gold;
        }
    }

    [Moonwell.Objects.ObjectId("I002")]
    public class Flask : Items.PotionOfHealing
    {
        public static string? Read;

        public Flask()
        {
            Charges = 3;
        }

        public override void OnPickedUp(Moonwell.Unit carrierUnit)
        {
            var same = Default == Moonwell.Item.Default<Flask>() && this.Default == Default && base.Default == Default;
            float charges = Default.Charges;
            Read = Default.Charges + " " + this.Default.Charges + " " + (same ? "same" : "other") + " " + charges + " " + Half(Default.Charges);
        }

        private static float Half(float value)
        {
            return value / 2f;
        }
    }

    [Moonwell.Objects.Replaces]
    public class StrongFootman : Moonwell.Objects.Human.Units.Footman
    {
        public StrongFootman()
        {
            MaxLife = 600;
        }
    }
}

""";

    private const string Source8 = """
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
            Natives.DisplayTextToPlayer(Natives.Player(0), 0f, 0f, "objects: " + arthas.GoldCost + " " + firebolt.Damage[2] + " " + arthas.Default.MaxLife);
        }

        // A shared member with no handle reads the value the class declares: on an object its constructor made, and on the
        // class's default object.
        public static string Shared()
        {
            var arthas = new Arthas();
            return arthas.MaxLife + " " + arthas.Mana + " " + Unit.Default<Arthas>().MaxLife + " " + Unit.Default<Arthas>().Name;
        }

        // A reference of each level: the Elemental's levels 1 and 3 are Arthas, and level 2 is the standard Water Elemental.
        public static string Summoned()
        {
            var elemental = new Elemental();
            return elemental.SummonedUnitType[1].Is<Arthas>() + " " + elemental.SummonedUnitType[2].Is<Arthas>() + " " + elemental.SummonedUnitType[3].Is<Arthas>();
        }

        // One default object of a class: from its object, as the kind base's Default and as the core's, and from the class.
        public static bool SameDefault()
        {
            var arthas = new Arthas();
            Unit unit = arthas;
            return arthas.Default == Unit.Default<Arthas>() && unit.Default == Unit.Default<Arthas>();
        }

        // An ability has no default object: its declared values read on the object a unit has of it.
        public static float BoltDamage(Unit unit)
        {
            return unit.AbilityOf<Firebolt>().Damage[2];
        }

        // A unit's default object: its type's values, from the build's table by type id for a type no class of the map's declares.
        public static string DefaultOf(Unit unit)
        {
            return unit.Default.MaxLife + " " + unit.Default.Name;
        }

        // Arthas's description has no value: it reads as the empty text.
        public static string Described(Arthas arthas)
        {
            return arthas.Description + "!";
        }

        // Choices read in the game as their enums' numbers: the mage's declared ones, the footman's standard ones, the zap's levels.
        public static string Chosen(Mage mage, Zap zap)
        {
            var declared = mage.AttackType == AttackType.Magic && mage.DefenseType == DefenseType.Divine
                && (mage.Attack1TargetsAllowed & Moonwell.Objects.Targets.Enemies) != 0
                && mage.DeathType == Moonwell.Objects.DeathType.CanRaiseDoesNotDecay;
            var standard = mage.ArmorType == Moonwell.Objects.ArmorType.Metal && mage.TargetedAs == Moonwell.Objects.Targets.Ground;
            return (declared ? "yes" : "no") + " " + (standard ? "yes" : "no") + " " + (int)zap.TargetsAllowed[3];
        }

        // A unit's weapon sound reads as the enum a hit takes, numbered as the game numbers it; a unit with none reads None.
        public static string Sounded(Mage mage)
        {
            WeaponSound hit = mage.Attack1WeaponSound;
            return hit + " " + (int)hit + " " + mage.Attack2WeaponSound;
        }

        // A destructable's "Targeted As": the declared Gate's chain reads it, so the standard Demonic Gate it is based on has its value too.
        public static bool Debris(Gate gate)
        {
            return gate.TargetedAs == Moonwell.Objects.Targets.Debris;
        }

        // The core enums are compiled to Lua with their names, so a name reads as on .NET.
        public static string CoreNamed(Mage mage)
        {
            return mage.AttackType.ToString() + " " + mage.DefenseType + " " + $"{AttackType.Hero}";
        }

        // The methods C# gives an enum, on a choice in game code: the enums are ignored, so the Lua has no type of theirs.
        // The analyzer rejects them (MW0010); the Lua tests show what they do without it.
#pragma warning disable MW0010
        public static string Named(Mage mage)
        {
            return mage.DeathType.ToString();
        }

        public static string Joined(Mage mage)
        {
            return "death " + mage.DeathType + " " + $"{mage.DeathType}";
        }

        public static bool Flagged(Mage mage)
        {
            return mage.Attack1TargetsAllowed.HasFlag(Moonwell.Objects.Targets.Enemies);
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

""";

    private const string Source9 = """
using static Moonwell.Objects.Human.Units;

namespace Sample
{
    /// <summary>The sample map's one object: a Paladin with a name of his own.</summary>
    [Moonwell.Objects.ObjectId("H001")]
    [Moonwell.Objects.AllowUnused]
    public sealed class Arthas : Paladin
    {
        public Arthas()
        {
            Name = "Arthas";
        }
    }
}

""";

    private const string Source10 = """
namespace Objects
{
    // A hero's field on a unit, an empty choice text and an empty name, put by their ids: in the script a Set does nothing, in a class
    // CSharp.lua leaves out and in one it compiles (a static field set in the constructor makes it run in the game).
    [Moonwell.Objects.ObjectId("h000")]
    public class Declares : Moonwell.Objects.Human.Units.Footman
    {
        public Declares()
        {
            Set("uhhd", true);
            Set("ucs2", "");
            Set("unam", "");
        }
    }

    [Moonwell.Objects.ObjectId("h001")]
    public class Runs : Moonwell.Objects.Human.Units.Footman
    {
        public static int Made;

        public Runs()
        {
            Set("uhhd", true);
            Set("ucs2", "");
            Set("unam", "");
            Made++;
        }
    }
}

""";

    private const string Source11 = """
using Moonwell;
using Moonwell.Objects;

namespace SetupHelper
{
    public sealed class SetupHelperMap : Map
    {
    }

    // Setup that classes with different bases share: methods that set declared fields, which only constructors call.
    public static class Clan
    {
        public static void Look(StandardUnit unit, string name, int gold)
        {
            unit.Name = "Clan " + name;
            Cost(unit, gold);
            unit.Abilities.Add<Moonwell.Objects.Human.Abilities.Defend>();
        }

        // One helper calls another.
        private static void Cost(StandardUnit unit, int gold)
        {
            unit.GoldCost = gold;
        }
    }

    public class Guard : Moonwell.Objects.Human.Units.Footman
    {
        public Guard()
        {
            Clan.Look(this, "Guard", 111);
        }
    }

    public class Gunner : Moonwell.Objects.Human.Units.Rifleman
    {
        public Gunner()
        {
            // A lambda inside a constructor counts as the constructor, for a call as for a set.
            System.Action look = () => Clan.Look(this, "Gunner", 222);
            look();
        }
    }
}

""";

    private const string Source12 = """
using Moonwell;

namespace LevelInAbstractBase
{
    public sealed class LevelInAbstractBaseMap : Map
    {
    }

    // An abstract base and a generic one declare what the classes that inherit them start with.
    public abstract class Trained : Moonwell.Objects.Human.Units.Footman
    {
        protected Trained()
        {
            Level = 3;
        }
    }

    public class Squad<T> : Moonwell.Objects.Human.Units.Footman
    {
        public Squad()
        {
            Level = 4;
        }
    }

    public class Veteran : Trained
    {
    }

    public class Sergeant : Squad<Veteran>
    {
    }
}

""";

    private const string Source13 = """
using Moonwell;
using Moonwell.Objects;

namespace BeyondLimits
{
    public sealed class BeyondLimitsMap : Map
    {
    }

    [BeyondLimits(nameof(MaxLife))]
    public class Giant : Moonwell.Objects.Human.Units.Footman
    {
        public Giant()
        {
            MaxLife = 600000;
        }
    }
}

""";

}
