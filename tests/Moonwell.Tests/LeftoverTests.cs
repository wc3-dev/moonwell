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
