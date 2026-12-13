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
            Default.Name = "Arthas";
            Default.MaxLife = Default.MaxLife * 2;
            Default.GoldCost = Default.GoldCost * 2;
            Default.Abilities.Add<Firebolt>();
            Default.HeroAbilities.Remove<Moonwell.Objects.Human.Abilities.DevotionAura>();
            Components.Add(new Rage());
        }
    }

    [Moonwell.Objects.ObjectId("H002")]
    public class DarkArthas : Arthas
    {
        public DarkArthas()
        {
            Default.Name = "Dark Arthas";
        }
    }

    [Moonwell.Objects.ObjectId("A002")]
    public class Firebolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public Firebolt()
        {
            Default.Name = "Firebolt";
            Default.Damage = Levels(100f, 200f, 300f);
            Default.Tooltip = PerLevel(level => $"Deals {Default.Damage[level]} damage");
        }
    }

    [Moonwell.Objects.ObjectId("A004")]
    public class Tuned : Firebolt
    {
        public Tuned()
        {
            // One level put by itself wins over the whole field Firebolt put.
            Default.Set("Htb1", 2, 250f);
            Default.Set("ahky", "T");
        }
    }

    [Moonwell.Objects.ObjectId("A001")]
    public class Elemental : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Elemental()
        {
            Default.SummonedUnitType[1].Set<Arthas>();
            Default.SummonedUnitType[3].Set<Arthas>();
        }
    }

    // One call for every level, before the level count is put and after it; a level put by itself after the call wins.
    [Moonwell.Objects.ObjectId("A008")]
    public class Horde : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Horde()
        {
            Default.SummonedUnitType.Set<Arthas>();
            Default.SummonedUnitType[2].Set<Mage>();
            Default.LevelCount = 4;
        }
    }

    [Moonwell.Objects.ObjectId("A009")]
    public class Legion : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public Legion()
        {
            Default.LevelCount = 5;
            Default.SummonedUnitType.Set<Arthas>();
        }
    }

    [Moonwell.Objects.ObjectId("A003")]
    public class Portal : Moonwell.Objects.Creeps.Abilities.DarkPortal
    {
        public Portal()
        {
            Default.SpawnedUnits.Add<Arthas>();
        }
    }

    [Moonwell.Objects.ObjectId("h002")]
    public class Drilled : Moonwell.Objects.Human.Units.Footman
    {
        public Drilled()
        {
            // Every list call runs again in the game, where it does nothing.
            Default.Abilities.Set<Firebolt>();
            Default.Abilities.Set<Firebolt, Tuned>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental, Portal>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned, Elemental>();
            Default.Abilities.Set<Firebolt, Tuned, Elemental, Portal, Firebolt, Tuned, Elemental, Portal>();
            Default.Abilities.Replace<Portal, Moonwell.Objects.Human.Abilities.Defend>();
            Default.Abilities.Add<Firebolt>();
            Default.Abilities.Remove<Tuned>();
        }
    }

    [Moonwell.Objects.ObjectId("h001")]
    public class Duelist : Moonwell.Objects.Human.Units.Footman
    {
        public Duelist()
        {
            if (Default.Abilities.Contains<Moonwell.Objects.Human.Abilities.Defend>())
            {
                Default.Name = "Defender";
            }

            Default.DefaultActiveAbility.Set<Firebolt>();
            Default.IsABuilding = true;

            // A local function inside a constructor counts as the constructor.
            void Learn() => Default.Abilities.Add<Firebolt>();
            Learn();
        }
    }

    [Moonwell.Objects.ObjectId("B001", Carrier = "A005")]
    public class Burn : Moonwell.Objects.NightElf.Buffs.Immolation
    {
        public Burn()
        {
            Default.Name = "Burn";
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
            Default.GoldCost = 900;
        }
    }

    [Moonwell.Objects.ObjectId("B001")]
    public class Gate : Destructables.DemonicGate
    {
        public static string? Read;

        public Gate()
        {
            Default.Name = "Gate";
            Default.MaxLife = 5000f;
            Read = "" + Default.MaxLife;
        }
    }

    [Moonwell.Objects.ObjectId("D001")]
    public class Rock : Moonwell.Objects.Doodads.RocksBRrk
    {
        public Rock()
        {
            Default.Name = "Rock";
        }
    }

    [Moonwell.Objects.ObjectId("R001")]
    public class Forge : Moonwell.Objects.Human.Upgrades.IronForgedSwords
    {
        public Forge()
        {
            Default.Name = Levels("Forge 1", "Forge 2", "Forge 3");
        }
    }

    // Choices: a text, a list and a number in the object file; a choice the same as the footman's is not written.
    // The attack and defense types are core Moonwell's enums; inside the class AttackType.Magic is the enum, as in the guide.
    [Moonwell.Objects.ObjectId("h003")]
    public class Mage : Moonwell.Objects.Human.Units.Footman
    {
        public Mage()
        {
            Default.AttackType = AttackType.Magic;
            Default.DefenseType = DefenseType.Divine;
            Default.Attack1TargetsAllowed = Moonwell.Objects.Targets.Air | Moonwell.Objects.Targets.Enemies;
            Default.DeathType = Moonwell.Objects.DeathType.CanRaiseDoesNotDecay;
            Default.Type = Moonwell.Objects.MoveType.Foot;
            Default.TargetedAs = Moonwell.Objects.Targets.Ground;
        }
    }

    // A choice for each level.
    [Moonwell.Objects.ObjectId("A006")]
    public class Zap : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public Zap()
        {
            Default.TargetsAllowed = Levels(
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
            Default.ManaCost = 60;
            Default.Duration = 30f;
        }
    }

    // Reads the default object of a class the registry registers after it (by name): its constructor runs again in the game.
    [Moonwell.Objects.ObjectId("h004")]
    public class Recruiter : Moonwell.Objects.Human.Units.Footman
    {
        public Recruiter()
        {
            Default.GoldCost = Moonwell.Objects.StandardUnit.DefaultOf<Veteran>().GoldCost + 5;
        }
    }

    [Moonwell.Objects.ObjectId("h005")]
    public class Veteran : Moonwell.Objects.Human.Units.Knight
    {
        // Written only, for a test to read: how often the game runs the constructor.
        public static int Made;

        public Veteran()
        {
            Made++;
            Costs.Put(Default, 250);
        }
    }

    // A setup helper: it sets a declared field of the object a constructor hands it, and runs again in the game.
    public static class Costs
    {
        public static void Put(StandardUnit.Fields fields, int gold)
        {
            fields.GoldCost = gold;
        }
    }

    // Reads its type's default object in its own reaction: bare, through this, and (the item) through base.
    [Moonwell.Objects.ObjectId("h006")]
    public class Sentinel : Moonwell.Objects.Human.Units.Footman
    {
        public static string? Read;

        public Sentinel()
        {
            Default.MaxLife = 500;
        }

        public override void OnDeath(Moonwell.Unit? killerUnit)
        {
            var same = Default == Moonwell.Objects.StandardUnit.DefaultOf<Sentinel>() && this.Default == Default;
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
            Default.Charges = 3;
        }

        public override void OnPickedUp(Moonwell.Unit carrierUnit)
        {
            var same = Default == Moonwell.Objects.StandardItem.DefaultOf<Flask>() && this.Default == Default && base.Default == Default;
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
            Default.MaxLife = 600;
        }
    }
}
