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
