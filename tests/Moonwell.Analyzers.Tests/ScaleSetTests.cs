namespace Moonwell.Analyzers.Tests;

/// <summary>A unit's Scale inside Local.For: it may be read (the machine's own value), and setting it is MW0001, as the setter changes the game's state and the unit's synced value.</summary>
public class ScaleSetTests
{
    [Fact]
    public void reading_scale_inside_local_for_is_allowed()
    {
        Assert.Empty(MapCode.Check("""
            var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), p, 0f, 0f, Game.Instance);
            Local.For(p, () => { var scale = unit.Scale; });
            """));
    }

    [Fact]
    public void setting_scale_inside_local_for_is_mw0001()
    {
        Assert.Equal(new[] { "MW0001: unit.Scale" }, MapCode.Check("""
            var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), p, 0f, 0f, Game.Instance);
            Local.For(p, () => { unit.Scale = 2f; });
            """));
    }
}
