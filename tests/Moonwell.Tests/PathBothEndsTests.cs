using Moonwell.Testing;

namespace Moonwell.Tests;

/// <summary>
/// The path search to a building's middle takes cells from both ends and ends with the shortest way proved (J225): on the big
/// ground, a hall behind a wall 4,000 long, where both ends have to go round the wall, costs about what the quicker end does
/// alone and not twice that.
/// </summary>
public class PathBothEndsTests
{
    [Fact]
    public void A_hall_behind_a_long_wall_costs_about_what_the_quicker_end_does_alone()
    {
        PathMeasure.SetupBig();
        var asked = PathMeasure.Asked;
        var route = PathMeasure.BigRoute(3);
        asked = PathMeasure.Asked - asked;

        // A cell each in turn asked 31,444 cells here, the A* from the start alone 20,043, and the one from the hall alone 26,084.
        Assert.True(asked <= 22000, $"{asked} cells asked");

        // The way round the wall is the same length as ever.
        Assert.EndsWith(" 107560", route);
    }
}
