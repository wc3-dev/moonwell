namespace Moonwell.Analyzers.Tests;

/// <summary>MW0012: the constructor of a declared unit, hero or item class runs at build time, where the game's live values are not there.</summary>
public class ConstructorTests
{
    [Fact]
    public void a_live_member_in_a_declared_class_constructor_is_an_error()
    {
        // The live members a declared field shares (Mana, MaxLife, Strength, Charges) are the class's declared values there.
        Assert.Equal(new[]
        {
            "MW0012: Life",
            "MW0012: Kill",
            "MW0012: X",
            "MW0012: Facing",
            "MW0012: Level",
            "MW0012: Revive",
            "MW0012: MoveSpeed",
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
                        Level = 2;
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
                        SummonedUnitType.Set<Boss>();
                        SummonedUnitType[2].Set<Boss>();
                        LevelCount = 4;
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_live_member_in_a_declared_destructable_class_constructor_is_an_error()
    {
        // MaxLife is the class's declared most life there, as a unit's is.
        Assert.Equal(new[]
        {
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
            new[] { "'Life' is the destructable's value in the game: a destructable starts with full life; set MaxLife" },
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
                "'Life' is the unit's value in the game: a unit starts with full life; set MaxLife",
                "'Add' starts a component in the game, which a declared class's constructor cannot do; use Components.Add(...)",
                "'Kill' calls the game, which a declared class's constructor cannot do; game work starts from a reaction or the game's start",
                "'Level' is the hero's level in the game: a hero starts at level 1; its level is not declared (Set(\"ulev\", n) declares World Editor's Stats - Level)",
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
                        }
                    }
                }
                """));
    }

    [Fact]
    public void a_classs_own_default_object_in_its_constructor_is_an_error()
    {
        // The default object is what the constructor is making: the build cannot make it while it runs.
        var source = """
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Tooltip = "Has " + Default.MaxLife;
                        var life = this.Default.MaxLife + base.Default.MaxMana;
                        var same = Unit.Default<Mage>().MaxLife;
                        var footman = Unit.Default<Human.Units.Footman>().MaxLife;
                        Func<float> later = () => Default.MaxLife + Unit.Default<Mage>().MaxLife;
                    }
                }

                public class Champion : Human.Units.Paladin
                {
                    public Champion()
                    {
                        var name = Default.Name;
                        var mana = Hero.Default<Champion>().MaxMana + Unit.Default<Champion>().MaxMana;
                        var other = Unit.Default<Mage>().MaxLife;
                    }
                }

                public class Potion : Items.ClawsOfAttack15
                {
                    public Potion()
                    {
                        Charges = Default.Charges + Item.Default<Potion>().Charges;
                    }
                }
            }
            """;

        Assert.Equal(new[]
        {
            "MW0012: Default",
            "MW0012: Default",
            "MW0012: Default",
            "MW0012: Unit.Default<Mage>()",
            "MW0012: Default",
            "MW0012: Hero.Default<Champion>()",
            "MW0012: Unit.Default<Champion>()",
            "MW0012: Default",
            "MW0012: Item.Default<Potion>()",
        }, MapCode.CheckFile(source));
        Assert.Equal("'Default' reads the class's default object: a class's default object is what its constructor is making; read the field itself", MapCode.MessagesOfFile(source)[0]);
        Assert.Equal("'Unit.Default<Mage>()' reads the class's default object: a class's default object is what its constructor is making; read the field itself", MapCode.MessagesOfFile(source)[3]);
    }

    [Fact]
    public void declared_and_shared_fields_components_later_code_and_classes_the_game_makes_are_accepted()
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
                        Name = "Mage";
                        MaxMana = 300;
                        Mana = MaxMana;
                        MaxLife = MaxLife + 200;
                        this.Scale = 1.2f;
                        base.FlyHeight = 50.0f;
                        Level = 2;
                        GoldCost = 100;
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
                        MaxMana = other.MaxMana;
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
                        Strength = 22;
                        Agility = Strength;
                        Intelligence += 2;
                        MaxLife = 800;
                    }
                }

                public class Potion : Items.ClawsOfAttack15
                {
                    public Potion()
                    {
                        Charges = 3;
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
                            Set("ulev", 5);
                            Set("uhpm", 900);
                        }
                    }

                    public class Mage : Human.Units.Footman
                    {
                        public Mage()
                        {
                            Set("ulev", 5);
                        }
                    }
                }
                """));
    }

    [Fact]
    public void a_units_level_set_in_a_deconstruction_is_mw0015()
    {
        Assert.Equal(new[] { "MW0015: Unit.Level" }, MapCode.CheckFile("""
            using Moonwell;

            namespace Map
            {
                public sealed class Promote : UnitComponent
                {
                    protected override void OnAdded()
                    {
                        int made;
                        (Unit.Level, made) = (3, 1);
                        var (level, other) = (Unit.Level, 2);
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_units_level_set_in_a_component_is_mw0015()
    {
        var source = """
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public sealed class Promote : UnitComponent
                {
                    protected override void OnAdded()
                    {
                        Unit.Level = 3;
                        Unit.Level++;
                        var read = Unit.Level;
                    }
                }

                public class Walker : Unit
                {
                    public Walker()
                    {
                        Level = 2;
                    }
                }
            }
            """;

        Assert.Equal(new[] { "MW0015: Unit.Level", "MW0015: Unit.Level", "MW0015: Level" }, MapCode.CheckFile(source));
        Assert.Equal("a unit's level is set only in its declared class's constructor", MapCode.MessagesOfFile(source)[0]);
    }

    [Fact]
    public void a_units_level_set_in_a_declared_class_constructor_and_its_local_functions_is_accepted()
    {
        Assert.Empty(MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public abstract class Veteran : Human.Units.Footman
                {
                    protected Veteran()
                    {
                        Level = 3;
                    }
                }

                public class Elite<T> : Human.Units.Footman
                {
                    public Elite()
                    {
                        this.Level = 4;
                    }
                }

                public class Captain : Veteran
                {
                    public Captain()
                    {
                        base.Level = 5;
                        Wrap();

                        void Wrap()
                        {
                            Level = 7;
                        }
                    }
                }
            }
            """));
    }

    [Fact]
    public void a_units_level_set_in_a_lambda_in_a_constructor_is_mw0015()
    {
        // The lambda runs later in the game, where setting the level does nothing.
        Assert.Equal(new[] { "MW0015: Level", "MW0015: Level" }, MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Captain : Human.Units.Footman
                {
                    public Captain()
                    {
                        Action later = () => Level = 6;
                        Action<int> set = delegate (int level) { Level = level; };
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
    public void a_first_default_inside_local_for_runs_the_classs_constructor_and_is_checked_as_a_new_is()
    {
        // The default object is made at the first read of Default<T>(), by the class's constructor, wherever that read is.
        Assert.Equal(new[] { "MW0001: Unit.Default<Captain>()" }, MapCode.CheckFile("""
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
                        MaxLife = 300;
                    }
                }

                public static class Code
                {
                    public static void Run(Player p)
                    {
                        Local.For(p, () => { var captain = Unit.Default<Captain>(); });
                        Local.For(p, () => { var squire = Unit.Default<Squire>(); });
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
