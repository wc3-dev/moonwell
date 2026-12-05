using Moonwell.AI;
using Moonwell.Engine;
using Moonwell.Testing;

namespace Moonwell.Tests;

/// <summary>What a case left in a static field, which a reset missed, reached the case after it: one pair of cases for each field ResetTests found.</summary>
public class LeftoverTests
{
    private static void Run(string name)
    {
        Cases.All().Single(c => c.Name == name).Run(FakeWorld.Install());
    }

    [Fact]
    public void A_ready_made_stats_base_for_a_type_does_not_reach_the_next_case()
    {
        // The case gives every knight (hkni) a most mana of 400 through Stat.MaxMana, a static stat.
        Run("stats.ownership");

        var world = FakeWorld.Install();
        var handle = world.NewUnit(ObjectTypes.FourCC("hkni"));
        world.SetMaxMana(handle, 250.0f);
        Unit.Of(handle);
        Assert.Equal(250.0f, world.MaxManaOf(handle));
    }

    [Fact]
    public void A_ready_made_stats_formula_does_not_reach_the_next_case()
    {
        Run("stats.from-game");

        FakeWorld.Install();
        Assert.False(Stat.MaxLife.HasFormulas);
        Assert.Null(Stat.MaxLife.Readers);
    }

    [Fact]
    public void The_stats_packages_texts_are_shown_again_in_the_next_case()
    {
        FakeWorld.Install();
        StatsSystem.ShowTexts = false;

        FakeWorld.Install();
        Assert.True(StatsSystem.ShowTexts);
    }

    [Fact]
    public void The_next_case_tells_no_pathing_package_it_did_not_install()
    {
        Run("pathing.fit-asks-the-game");
        Assert.NotNull(PathingHook.Changed);

        FakeWorld.Install();
        Assert.Null(PathingHook.Changed);
        Assert.Null(PathingHook.UnitChanged);
    }

    /// <summary>A map that links a ready-made stat in its start code, as the guide shows: 10 most life a point of stamina.</summary>
    private sealed class StaminaMap : Map
    {
        internal static readonly Stat Stamina = new Stat("Leftover stamina");

        public StaminaMap()
        {
            Components.Add(new StaminaStart());
        }
    }

    private sealed class StaminaStart : GameComponent
    {
        public override void OnGameStart()
        {
            Stat.MaxLife.From(StaminaMap.Stamina, 10.0f);
        }
    }

    /// <summary>The most life a point of stamina gives a footman in a fresh start of the map.</summary>
    private static float LifeAPoint()
    {
        Simulation.Start(new StaminaMap());
        var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
        var before = unit.Get(Stat.MaxLife);
        unit.SetBase(StaminaMap.Stamina, 1.0f);
        return unit.Get(Stat.MaxLife) - before;
    }

    [Fact]
    public void A_link_the_maps_start_makes_is_made_once_a_simulation()
    {
        // Each start is a fresh game: the second does not add the link again on top of the first's.
        Assert.Equal(10.0f, LifeAPoint());
        Assert.Equal(10.0f, LifeAPoint());
    }

    /// <summary>A map whose start links its own stats: two kept in static fields, one made at its first use, one made in the start itself.</summary>
    private sealed class RageMap : Map
    {
        internal static readonly Stat Rage = new Stat("Leftover rage");

        internal static readonly Stat Power = new Stat("Leftover power");

        private static Stat? fury;

        internal static Stat Fury => fury ??= new Stat("Leftover fury");

        internal static Stat? Made;

        public RageMap()
        {
            Components.Add(new RageStart());
        }
    }

    private sealed class RageStart : GameComponent
    {
        public override void OnGameStart()
        {
            RageMap.Power.From(RageMap.Rage, 2.0f);
            RageMap.Fury.Formula(read => read(RageMap.Rage) * 3.0f, RageMap.Rage);
            RageMap.Made = new Stat("Leftover made").From(RageMap.Rage, 5.0f);
        }
    }

    /// <summary>What a point of rage gives a footman's power, fury and the stat the start made, in a fresh start of the map, and whether Stat.Named finds that start's stat.</summary>
    private static (float Power, float Fury, float Made, bool Named) RageAPoint()
    {
        Simulation.Start(new RageMap());
        var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
        unit.SetBase(RageMap.Rage, 1.0f);
        return (unit.Get(RageMap.Power), unit.Get(RageMap.Fury), unit.Get(RageMap.Made!), ReferenceEquals(Stat.Named("Leftover made"), RageMap.Made));
    }

    [Fact]
    public void A_link_the_maps_start_gives_its_own_stats_is_made_once_a_simulation()
    {
        Assert.Equal((2.0f, 3.0f, 5.0f, true), RageAPoint());
        Assert.Equal((2.0f, 3.0f, 5.0f, true), RageAPoint());
    }

    /// <summary>A map that counts kills in a score kept in a static field, shown on a scoreboard its start makes.</summary>
    private sealed class KillsMap : Map
    {
        internal static readonly Score Kills = new Score("Leftover kills");

        internal static readonly List<Scoreboard> Boards = new List<Scoreboard>();

        public KillsMap()
        {
            Components.Add(new KillsStart());
        }
    }

    private sealed class KillsStart : GameComponent
    {
        public override void OnGameStart()
        {
            // The test's stand-in for the game's frames, which a simulation leaves out.
            FrameCases.Installed();
            var board = Screen.Add(new Scoreboard(), Game.Instance);
            board.Column(KillsMap.Kills);
            KillsMap.Boards.Add(board);
        }
    }

    [Fact]
    public void A_scoreboard_of_an_earlier_start_does_not_follow_a_score_the_map_keeps()
    {
        KillsMap.Boards.Clear();
        Simulation.Start(new KillsMap());
        KillsMap.Kills.Add(Player.One, 1);
        var first = KillsMap.Boards[0];
        Assert.Equal("1", first.cells[3].Text);

        Simulation.Start(new KillsMap());
        KillsMap.Kills.Add(Player.One, 5);
        Assert.Equal("5", KillsMap.Boards[1].cells[3].Text);
        Assert.Equal("1", first.cells[3].Text);
        Assert.Single(KillsMap.Kills.changed!);
    }

    /// <summary>A choice kept in a static field, of two options with no inputs, so each scores its weight.</summary>
    private static readonly Option Hold = new Option("Leftover hold", () => { });

    private static readonly Option Push = new Option("Leftover push", () => { });

    private static readonly Choice Plan = new Choice { Hold, Push };

    [Fact]
    public void A_choice_the_map_keeps_starts_with_no_current_option_in_a_new_start()
    {
        Simulation.Start();
        Hold.Weight = 1.0f;
        Push.Weight = 0.5f;
        Assert.Same(Hold, Plan.Pick(Game.Instance.Blackboard()));

        // A fresh pick between 1 and 1.05 gives the best; a current Hold kept from before would stay, as 1.05 is under 1.1.
        Simulation.Start();
        Assert.Null(Plan.Current);
        Push.Weight = 1.05f;
        Assert.Same(Push, Plan.Pick(Game.Instance.Blackboard()));
    }

    /// <summary>What a map keeps in static fields for the utility AI: some inputs and options come from an initializer, once, and some from the map's start code, at every start.</summary>
    private static class Held
    {
        internal static readonly Fact<float> Life = new Fact<float>("Leftover kept life");

        internal static readonly Fact<float> Danger = new Fact<float>("Leftover kept danger");

        internal static readonly Fact<float> Hunger = new Fact<float>("Leftover kept hunger");

        /// <summary>An option whose inputs all come from the start code.</summary>
        internal static readonly Option Started = new Option("Leftover started", () => { });

        /// <summary>An option with an input from its initializer and one from the start code.</summary>
        internal static readonly Option Mixed = new Option("Leftover mixed", () => { }) { { Life, Curve.Rising } };

        /// <summary>An option of things with a named and an unnamed input from its initializer, and the same two from the start code.</summary>
        internal static readonly Option<string> Things = new Option<string>("Leftover things", item => { })
        {
            { "length", item => item.Length, 0f, 10f, Curve.Rising },
            { item => item.Length, 0f, 8f, Curve.Falling },
        };

        /// <summary>A choice whose options all come from the start code, one of them made anew at each.</summary>
        internal static readonly Choice Plan = new Choice();

        internal static readonly Option Kept = new Option("Leftover plan kept", () => { });

        /// <summary>A choice with an option from its initializer and some from the start code.</summary>
        internal static readonly Choice Mix = new Choice { new Option("Leftover mix first", () => { }) };

        internal static readonly Choice<string> ThingPlan = new Choice<string>();

        internal static readonly Option<string> ThingKept = new Option<string>("Leftover things kept", item => { });

        internal static readonly Choice<string> ThingMix = new Choice<string> { new Option<string>("Leftover things first", item => { }) };

        /// <summary>The start code of a map that keeps all of it in static fields.</summary>
        internal static void Start()
        {
            Started.Add(Life, Curve.Rising);
            Started.Add(Danger, 0f, 10f, Curve.Falling);
            Mixed.Add(Danger, 0f, 10f, Curve.Falling);
            Things.Add("width", item => item.Length, 0f, 6f, Curve.Rising);
            Things.Add(item => item.Length, 0f, 12f, Curve.Rising);
            Plan.Add(Kept);
            Plan.Add(new Option("Leftover plan made anew", () => { }));
            Mix.Add(new Option("Leftover mix second", () => { }));
            ThingPlan.Add(ThingKept);
            ThingPlan.Add(new Option<string>("Leftover things made anew", item => { }));
            ThingMix.Add(new Option<string>("Leftover things second", item => { }));
        }
    }

    private sealed class KeepsMap : Map
    {
        public KeepsMap()
        {
            Components.Add(new KeepsStart());
        }
    }

    private sealed class KeepsStart : GameComponent
    {
        public override void OnGameStart()
        {
            Held.Start();
        }
    }

    private static void StartTwice()
    {
        Simulation.Start(new KeepsMap());
        Simulation.Start(new KeepsMap());
    }

    private static Blackboard Board()
    {
        var board = Game.Instance.Blackboard();
        board.Set(Held.Life, 0.3f);
        board.Set(Held.Danger, 7.0f);
        return board;
    }

    /// <summary>What a map keeps in a static class whose setup gives an option inputs, and whose start code gives the same facts again. Its static setup runs where a test first touches it, so each test has its own class.</summary>
    private static class SetupOptions
    {
        internal static readonly Fact<float> Life = new Fact<float>("Leftover setup life");

        internal static readonly Option Mixed = new Option("Leftover setup mixed", () => { }) { { Life, Curve.Rising } };

        internal static readonly Option<string> Things = new Option<string>("Leftover setup things", item => { })
        {
            { "length", item => item.Length, 0f, 10f, Curve.Rising },
        };

        internal static void Start()
        {
            Mixed.Add(Life, Curve.Rising);
            Things.Add("length", item => item.Length, 0f, 10f, Curve.Rising);
        }
    }

    /// <summary>The same for choices: an option from the initializer, and the same option added in the start code.</summary>
    private static class SetupChoices
    {
        internal static readonly Option Shared = new Option("Leftover setup shared", () => { });

        internal static readonly Choice Mix = new Choice { Shared };

        internal static readonly Option<string> ThingShared = new Option<string>("Leftover setup things shared", item => { });

        internal static readonly Choice<string> ThingMix = new Choice<string> { ThingShared };

        internal static void Start()
        {
            Mix.Add(Shared);
            ThingMix.Add(ThingShared);
        }
    }

    [Fact]
    public void A_kept_option_with_an_initializer_input_keeps_it_when_its_setup_ran_in_an_earlier_game()
    {
        Simulation.Start();
        Assert.Single(SetupOptions.Mixed.inputs);

        for (var starts = 0; starts < 3; starts++)
        {
            Simulation.Start();
            SetupOptions.Start();
            Assert.Equal(2, SetupOptions.Mixed.inputs.Count);
            Assert.Equal(2, SetupOptions.Things.inputs.Count);
        }
    }

    [Fact]
    public void A_kept_choice_with_an_initializer_option_keeps_it_when_its_setup_ran_in_an_earlier_game()
    {
        Simulation.Start();
        Assert.Single(SetupChoices.Mix.options);
        Assert.Single(SetupChoices.ThingMix.options);

        for (var starts = 0; starts < 3; starts++)
        {
            Simulation.Start();
            SetupChoices.Start();
            Assert.Equal(2, SetupChoices.Mix.options.Count);
            Assert.Equal(2, SetupChoices.ThingMix.options.Count);
        }
    }

    [Fact]
    public void An_option_the_map_keeps_has_each_input_once_after_a_second_start_and_scores_as_after_one()
    {
        StartTwice();

        Assert.Equal(new[] { "Leftover kept life", "Leftover kept danger" }, Held.Started.inputs.Select(i => i.Name));
        var once = new Option("Leftover once", () => { }) { { Held.Life, Curve.Rising }, { Held.Danger, 0f, 10f, Curve.Falling } };
        Assert.Equal(once.Score(Board()), Held.Started.Score(Board()));
    }

    [Fact]
    public void An_option_the_map_keeps_with_an_initializer_input_keeps_it_and_the_start_codes_once_each()
    {
        StartTwice();

        Assert.Equal(new[] { "Leftover kept life", "Leftover kept danger" }, Held.Mixed.inputs.Select(i => i.Name));
    }

    [Fact]
    public void An_option_of_things_the_map_keeps_has_each_input_once_after_a_second_start_and_scores_as_after_one()
    {
        StartTwice();

        // The unnamed inputs keep the places they had: the initializer's the second, the start code's the fourth.
        Assert.Equal(new[] { "length", "input 2", "width", "input 4" }, Held.Things.inputs.Select(i => i.Name));
        var once = new Option<string>("Leftover things once", item => { })
        {
            { "length", item => item.Length, 0f, 10f, Curve.Rising },
            { item => item.Length, 0f, 8f, Curve.Falling },
            { "width", item => item.Length, 0f, 6f, Curve.Rising },
            { item => item.Length, 0f, 12f, Curve.Rising },
        };
        Assert.Equal(once.Score(Board(), "abcde"), Held.Things.Score(Board(), "abcde"));
    }

    [Fact]
    public void An_option_adds_the_same_fact_twice_in_one_start_as_two_inputs()
    {
        Simulation.Start();
        var option = new Option("Leftover twice", () => { });
        option.Add(Held.Hunger, Curve.Rising);
        option.Add(Held.Hunger, Curve.Falling);

        Assert.Equal(2, option.inputs.Count);
    }

    [Fact]
    public void A_choice_the_map_keeps_lists_each_option_once_after_a_second_start()
    {
        StartTwice();

        Assert.Equal(new[] { "Leftover plan kept", "Leftover plan made anew" }, Held.Plan.options.Select(o => o.Name));
        Assert.Same(Held.Kept, Held.Plan.options[0]);
        Assert.Equal(new[] { "Leftover mix first", "Leftover mix second" }, Held.Mix.options.Select(o => o.Name));
    }

    [Fact]
    public void A_choice_of_things_the_map_keeps_lists_each_option_once_after_a_second_start()
    {
        StartTwice();

        Assert.Equal(new[] { "Leftover things kept", "Leftover things made anew" }, Held.ThingPlan.options.Select(o => o.Name));
        Assert.Same(Held.ThingKept, Held.ThingPlan.options[0]);
        Assert.Equal(new[] { "Leftover things first", "Leftover things second" }, Held.ThingMix.options.Select(o => o.Name));
    }

    [Fact]
    public void A_choice_adds_the_same_option_twice_in_one_start_as_two_options()
    {
        Simulation.Start();
        var choice = new Choice();
        choice.Add(Held.Kept);
        choice.Add(Held.Kept);

        Assert.Equal(2, choice.options.Count);
    }

    [Fact]
    public void A_kit_theme_set_in_a_case_is_not_the_next_cases()
    {
        FakeWorld.Install();
        Kit.Theme = Theme.Orc;
        Assert.Same(Theme.Orc, Kit.Theme);

        FakeWorld.Install();
        Assert.Same(Theme.PlayersRace, Kit.Theme);
    }
}
