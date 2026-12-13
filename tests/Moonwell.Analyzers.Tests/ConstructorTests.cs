namespace Moonwell.Analyzers.Tests;

/// <summary>MW0012: the constructor of a declared unit, hero or item class runs at build time, where the game's live values are not there.</summary>
public class ConstructorTests
{
    [Fact]
    public void a_live_member_in_a_declared_class_constructor_is_an_error()
    {
        // A member of the object is always the live value, the ones that also have a declared value (Mana, MaxLife, Strength, Charges) included.
        Assert.Equal(new[]
        {
            "MW0012: Mana",
            "MW0012: MaxMana",
            "MW0012: Life",
            "MW0012: MaxLife",
            "MW0012: Scale",
            "MW0012: Kill",
            "MW0012: X",
            "MW0012: Facing",
            "MW0012: Strength",
            "MW0012: Agility",
            "MW0012: Intelligence",
            "MW0012: Level",
            "MW0012: Revive",
            "MW0012: MoveSpeed",
            "MW0012: Charges",
            "MW0012: Remove",
        }, MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Mana = 300;
                        MaxMana = 300;
                        Life = 10.0f;
                        this.MaxLife = 10.0f;
                        Scale = 1.2f;
                        Kill();
                        var x = X;
                        base.Facing = x;
                    }
                }

                public class Champion : Human.Units.Paladin
                {
                    public Champion() => Strength = 22;

                    public Champion(int stats)
                    {
                        Agility = stats;
                        Intelligence += stats;
                        var level = Level;
                        Revive(0.0f, 0.0f);
                        MoveSpeed = 300.0f;
                    }
                }

                public class Potion : Items.ClawsOfAttack15
                {
                    public Potion()
                    {
                        Charges = 3;
                        Remove();
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_reference_of_every_level_is_set_in_a_constructor_as_one_level_is()
    {
        // SummonedUnitType.Set<T>() sets every level; no rule reports it, and none that reports SummonedUnitType[1].Set<T>().
        Assert.Empty(MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Boss : Human.Units.Footman
                {
                }

                public class Summon : Human.Abilities.SummonWaterElemental
                {
                    public Summon()
                    {
                        Default.SummonedUnitType.Set<Boss>();
                        Default.SummonedUnitType[2].Set<Boss>();
                        Default.LevelCount = 4;
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_live_member_in_a_declared_destructable_class_constructor_is_an_error()
    {
        // MaxLife is the live value there, as a unit's is.
        Assert.Equal(new[]
        {
            "MW0012: MaxLife",
            "MW0012: Life",
            "MW0012: Kill",
            "MW0012: Restore",
            "MW0012: IsAlive",
            "MW0012: X",
        }, MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Gate : Destructables.DemonicGate
                {
                    public Gate()
                    {
                        MaxLife = 5000f;
                        Life = 10.0f;
                        Kill();
                        Restore();
                        var alive = IsAlive;
                        var x = X;
                    }
                }
            }
            """));
        Assert.Equal(
            new[] { "'Life' is the destructable's value in the game: a destructable starts with full life; set Default.MaxLife" },
            MapCode.MessagesOfFile("""
                using Moonwell.Objects;

                namespace Map
                {
                    public class Gate : Destructables.DemonicGate
                    {
                        public Gate()
                        {
                            Life = 10.0f;
                        }
                    }
                }
                """));
    }

    [Fact]
    public void the_message_says_what_to_set_instead()
    {
        Assert.Equal(
            new[]
            {
                "'Life' is the unit's value in the game: a unit starts with full life; set Default.MaxLife",
                "'Add' starts a component in the game, which a declared class's constructor cannot do; use Components.Add(...)",
                "'Kill' calls the game, which a declared class's constructor cannot do; game work starts from a reaction or the game's start",
                "'Level' is the hero's level in the game: a hero starts at level 1; its level is not declared (Default.Set(\"ulev\", n) declares World Editor's Stats - Level)",
                "'Strength' is this object's own value in the game, which a declared class's constructor does not have; the class's value is on Default: write Default.Strength",
                "'MaxLife' is this object's own value in the game, which a declared class's constructor does not have; the class's value is on Default: write Default.MaxLife",
                "'Scale' is this object's own value in the game, which a declared class's constructor does not have; the class's value is on Default: write Default.Scale",
                "'Level' is this object's own value in the game, which a declared class's constructor does not have; the class's value is on Default: write Default.Level",
                "'Charges' is this object's own value in the game, which a declared class's constructor does not have; the class's value is on Default: write Default.Charges",
            },
            MapCode.MessagesOfFile("""
                using Moonwell;
                using Moonwell.Objects;

                namespace Map
                {
                    public sealed class Counter : UnitComponent
                    {
                    }

                    public class Mage : Human.Units.Footman
                    {
                        public Mage()
                        {
                            Life = 10.0f;
                            Add(new Counter());
                            Kill();
                        }
                    }

                    public class Champion : Human.Units.Paladin
                    {
                        public Champion()
                        {
                            var level = Level;
                            Strength = 20;
                        }
                    }

                    public class Mace : Human.Units.Footman
                    {
                        public Mace()
                        {
                            MaxLife += 100;
                            var scaled = this.Scale;
                            var level = Level;
                        }
                    }

                    public class Flask : Items.ClawsOfAttack15
                    {
                        public Flask()
                        {
                            Charges = 3;
                        }
                    }
                }
                """));
    }

    [Fact]
    public void declared_values_set_on_default_components_later_code_and_classes_the_game_makes_are_accepted()
    {
        Assert.Empty(MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public sealed class Counter : UnitComponent
                {
                }

                public class Mage : Human.Units.Footman
                {
                    private readonly Func<float> mana;

                    public Mage()
                    {
                        Default.Name = "Mage";
                        Default.MaxMana = 300;
                        Default.Mana = Default.MaxMana;
                        Default.MaxLife += 200;
                        this.Default.Scale = 1.2f;
                        base.Default.FlyHeight = 50.0f;
                        Default.Level = 2;
                        Default.GoldCost = 100;
                        var same = Unit.DefaultOf<Mage>().MaxLife + Default.MaxLife;
                        Components.Add(new Counter());
                        mana = () => Mana;
                        var named = nameof(Mana);
                        Local();

                        void Local()
                        {
                            Kill();
                        }
                    }

                    public Mage(Mage other)
                    {
                        Default.MaxMana = other.Default.MaxMana;
                        Default.Name = other.Default.Name;
                    }

                    protected override void OnCreated()
                    {
                        Mana = 300;
                        Scale = 1.2f;
                    }
                }

                public class Champion : Human.Units.Paladin
                {
                    public Champion()
                    {
                        Default.Strength = 22;
                        Default.Agility = Default.Strength;
                        Default.Intelligence += 2;
                        Default.MaxLife = 800;
                    }
                }

                public class Potion : Items.ClawsOfAttack15
                {
                    public Potion()
                    {
                        Default.Charges = 3;
                    }
                }

                // A class the game makes when a unit enters: its constructor runs in the game.
                public class Walker : Unit
                {
                    public Walker()
                    {
                        var life = Life;
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_heros_level_set_by_its_field_declares_its_world_editor_level()
    {
        Assert.Empty(
            MapCode.MessagesOfFile("""
                using Moonwell;
                using Moonwell.Objects;

                namespace Map
                {
                    public class Champion : Human.Units.Paladin
                    {
                        public Champion()
                        {
                            Default.Set("ulev", 5);
                            Default.Set("uhpm", 900);
                        }
                    }

                    public class Mage : Human.Units.Footman
                    {
                        public Mage()
                        {
                            Default.Set("ulev", 5);
                        }
                    }
                }
                """));
    }

    [Fact]
    public void making_a_brain_inside_local_for_is_mw0001_and_making_a_frame_is_allowed()
    {
        // A brain's blackboard is numbered from a count every machine keeps (Minds.NextBoard), so one made on one machine
        // numbers every later blackboard apart there.
        var found = MapCode.Check("""
            Local.For(p, () => { var brain = new Wanderer(); });
            Local.For(p, () => { var label = new Label(); });
            """, """
                private sealed class Wanderer : Moonwell.AI.UnitBrain
                {
                    protected override void Think()
                    {
                    }
                }
            """);

        Assert.Equal(new[] { "MW0001: new Wanderer()" }, found);
    }

    [Fact]
    public void a_first_default_of_a_class_that_is_not_registered_inside_local_for_runs_its_constructor_and_is_checked_as_a_new_is()
    {
        // A class with no [ObjectId] is never registered: its default object is made at the first read of DefaultOf<T>(), by the class's constructor, wherever that read is.
        Assert.Equal(new[] { "MW0001: Unit.DefaultOf<Captain>()" }, MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Captain : Human.Units.Footman
                {
                    public Captain()
                    {
                        Game.Instance.After(1.0f, () => { });
                    }
                }

                public class Squire : Human.Units.Footman
                {
                    public Squire()
                    {
                        Default.MaxLife = 300;
                    }
                }

                public static class Code
                {
                    public static void Run(Player p)
                    {
                        Local.For(p, () => { var captain = Unit.DefaultOf<Captain>(); });
                        Local.For(p, () => { var squire = Unit.DefaultOf<Squire>(); });
                    }
                }
            }
            """));
    }

    [Fact]
    public void making_a_stat_inside_local_for_is_mw0001_and_reading_a_ready_made_one_there_is_allowed()
    {
        // A stat is kept by name and read on every unit and player; a ready-made one is the same object everywhere, made or not.
        var found = MapCode.Check("""
            Local.For(p, () => { var rage = new Stat("Rage"); });
            Local.For(p, () => { var power = Stat.AttackPower; var fire = Stat.Resistance(DamageKind.Fire); var named = Stat.Named("Strength"); });
            Stat.AttackPower.Formula(read => read(Stat.Strength) * 2.0f, Stat.Strength);
            """);

        Assert.Equal(new[] { "MW0001: new Stat(\"Rage\")" }, found);
    }

    [Fact]
    public void making_a_slot_or_a_slot_grid_inside_local_for_is_allowed()
    {
        // A slot is draggable, and Drags.Listen does nothing inside Local.For: the slot listens again when its frame is made, on every machine.
        // A slot grid ends only slots an earlier call made (SlotGrid.Fit, through Scoped.EndSurplus), so the check of Moonwell's own code takes it.
        var found = MapCode.Check("""
            Local.For(p, () => { var slot = new IconSlot(); });
            Local.For(p, () => { var grid = new SlotGrid(); });
            Local.For(p, () => { var window = new Window(); var bar = new StatusBar(); });
            """);

        Assert.Empty(found);
    }
}
