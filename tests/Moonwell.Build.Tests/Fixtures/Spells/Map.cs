using Moonwell;
using Moonwell.Objects;
using Moonwell.Spells;

namespace SpellsFixture
{
    /// <summary>A map that declares one ability of each spell template.</summary>
    public sealed class SpellsMap : Map
    {
        public SpellsMap()
        {
            Name = "Spells";
        }
    }

    [ObjectId("A0B1")]
    public sealed class Firebolt : Bolt
    {
        public Firebolt()
        {
            Default.Name = "Firebolt";
            Model = @"Abilities\Weapons\RedDragonBreath\RedDragonMissile.mdl";
            Damage = new PerLevel(75.0f, 150.0f);
        }

        public override void OnHit(Cast cast, Unit target)
        {
            target.Owner.Print("Burnt");
        }
    }

    [ObjectId("A0B2")]
    public sealed class Quake : Blast
    {
        public Quake()
        {
            Default.Name = "Quake";
            AroundCaster = true;
            Damage = 60.0f;
        }
    }

    [ObjectId("A0B3")]
    public sealed class Storm : PulseChannel
    {
        public Storm()
        {
            Default.Name = "Storm";
            Damage = 20.0f;
        }
    }

    [ObjectId("A0B4")]
    public sealed class Shockwave : Wave
    {
        public Shockwave()
        {
            Default.Name = "Shockwave";
        }
    }

    [ObjectId("A0B5")]
    public sealed class Rush : Dash
    {
        public Rush()
        {
            Default.Name = "Rush";
        }
    }

    [ObjectId("A0B6")]
    public sealed class Pounce : Leap
    {
        public Pounce()
        {
            Default.Name = "Pounce";
        }
    }

    [ObjectId("A0B7")]
    public sealed class Zap : Chain
    {
        public Zap()
        {
            Default.Name = "Zap";
        }
    }

    [ObjectId("h0B1")]
    public sealed class Squire : Human.Units.Footman
    {
        public Squire()
        {
            Default.Name = "Squire";
        }
    }

    [ObjectId("A0B8")]
    public sealed class CallSquires : Summon<Squire>
    {
        public CallSquires()
        {
            Default.Name = "Call Squires";
            Count = 2;
        }
    }

    [ObjectId("A0B9")]
    public sealed class Mend : Blast
    {
        public Mend()
        {
            Default.Name = "Mend";
            Affects = Affected.Allies;
            Heal = new PerLevel(30.0f, 60.0f, 90.0f);
            Radius = new PerLevel(200.0f, 300.0f, 400.0f);
            Default.Describe("Mend", tip => "Heals " + tip[Heal] + " within " + tip[Radius] + ".");
        }
    }

    [ObjectId("A0BA")]
    public sealed class Smite : Bolt
    {
        public Smite()
        {
            Default.LevelCount = 1;
            Default.Name = "Smite";
            Default.Cooldown = Levels(7.0f);
            Affects = Affected.Allies;
            Heal = 50.0f;
        }
    }

    [ObjectId("B0B1", Carrier = "A0BB")]
    public sealed class Warded : Other.Buffs.SharedVision
    {
        public Warded()
        {
            Default.Name = "Warded";
            Default.Icon = @"ReplaceableTextures\CommandButtons\BTNDefend.blp";
            Default.Tooltip = "Warded";
            Default.TooltipExtended = "This unit is warded.";
        }
    }

    /// <summary>Orders a unit's abilities by their classes, so the build registers what each takes as its target.</summary>
    public static class Orders
    {
        public static void Fire(Unit unit)
        {
            unit.OrderAt<Quake>(0.0f, 0.0f);
            unit.Order<Storm>();
            unit.Apply(new Warded(), seconds: 2.0f);
        }
    }
}
