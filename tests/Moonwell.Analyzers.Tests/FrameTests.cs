namespace Moonwell.Analyzers.Tests;

/// <summary>MW0043 on the frames package: a player given where a frame's scope goes.</summary>
public class FrameTests
{
    [Fact]
    public void a_player_as_a_frames_scope_is_rejected()
    {
        var found = MapCode.Check("""
            Screen.Add(new Panel(), p);
            Screen.Add(new Panel(), Game.Instance, shownTo: p);
            """);

        Assert.Equal(new[] { "MW0043: p" }, found);
    }

    [Fact]
    public void making_adding_and_setting_frames_inside_local_for_is_mw0001()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            Local.For(p, () => Screen.Add(new Label(), Game.Instance));
            Local.For(p, () => label.Add(new Image()));
            Local.For(p, () => label.Text = "mine");
            Local.For(p, () => { var text = label.Text; var made = new Label(); });
            """);

        Assert.Equal(new[] { "MW0001: Screen.Add(new Label(), Game.Instance)", "MW0001: label.Add(new Image())", "MW0001: label.Text" }, found);
    }

    [Fact]
    public void visible_is_set_inside_local_for_and_the_other_setters_are_still_mw0001()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            Local.For(p, () => label.Visible = false);
            Local.For(p, () => { label.Visible = !label.Visible; });
            Local.For(p, () => label.Alpha = 10);
            Local.For(p, () => label.Enabled = false);
            """);

        Assert.Equal(new[] { "MW0001: label.Alpha", "MW0001: label.Enabled" }, found);
    }

    [Fact]
    public void turning_a_frame_off_for_a_player_is_synced_so_inside_local_for_it_is_mw0001_and_reading_is_allowed()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            label.SetEnabledFor(p, false);
            var off = label.IsEnabledFor(p);
            Local.For(p, () => label.SetEnabledFor(p, false));
            Local.For(p, () => label.Enabled = false);
            Local.For(p, () => { var on = label.IsEnabledFor(p) && label.Enabled; });
            """);

        Assert.Equal(new[] { "MW0001: label.SetEnabledFor(p, false)", "MW0001: label.Enabled" }, found);
    }

    [Fact]
    public void setting_a_piece_of_the_hud_inside_local_for_is_mw0001_and_reading_one_is_allowed()
    {
        var found = MapCode.Check("""
            Local.For(p, () => p.GameUi().Visible = false);
            Local.For(p, () => p.GameUi().TopBar.Visible = false);
            Local.For(p, () => p.GameUi().Minimap.Scale = 0.8f);
            Local.For(p, () => p.GameUi().Portrait.PictureVisible = false);
            Local.For(p, () => { var a = p.GameUi().Visible; var b = p.GameUi().TopBar.Visible; var c = p.GameUi().Minimap.Scale; var d = p.GameUi().Portrait.PictureVisible; });
            """);

        Assert.Equal(new[] { "MW0001: p.GameUi().Visible", "MW0001: p.GameUi().TopBar.Visible", "MW0001: p.GameUi().Minimap.Scale", "MW0001: p.GameUi().Portrait.PictureVisible" }, found);
    }

    [Fact]
    public void setting_a_menu_button_inside_local_for_is_mw0001_and_reading_one_is_allowed()
    {
        var found = MapCode.Check("""
            Local.For(p, () => p.GameUi().Menu.SaveGame.Enabled = false);
            Local.For(p, () => p.GameUi().Menu.Options.Text = "Settings");
            Local.For(p, () => p.GameUi().Menu.Tips.Visible = false);
            Local.For(p, () => { var a = p.GameUi().Menu.SaveGame.Enabled; var b = p.GameUi().Menu.Options.Text; var c = p.GameUi().Menu.Tips.Visible; });
            """);

        Assert.Equal(new[] { "MW0001: p.GameUi().Menu.SaveGame.Enabled", "MW0001: p.GameUi().Menu.Options.Text", "MW0001: p.GameUi().Menu.Tips.Visible" }, found);
    }

    [Fact]
    public void tweens_inside_local_for_are_refused()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            var fade = label.FadeTo(0, 1f);
            Local.For(p, () => label.MoveTo(new Vector2(0.1f, 0f), 1f));
            Local.For(p, () => label.Tween(1f, null, t => { }));
            Local.For(p, () => fade.Stop());
            Local.For(p, () => fade.Finished += () => { });
            Local.For(p, () => { var running = fade.IsRunning; });
            """);

        Assert.Equal(new[] { "MW0001: label.MoveTo(new Vector2(0.1f, 0f), 1f)", "MW0001: label.Tween(1f, null, t => { })", "MW0001: fade.Stop()", "MW0048: fade.Finished" }, found);
    }

    [Fact]
    public void drag_and_drop_inside_local_for_is_refused()
    {
        var found = MapCode.Check("""
            var slot = Screen.Add(new IconButton(), Game.Instance);
            Local.For(p, () => slot.Draggable = true);
            Local.For(p, () => slot.Dropped += (who, dragged) => { });
            Local.For(p, () => { var can = slot.Draggable; var icon = slot.DragIcon; });
            """);

        Assert.Equal(new[] { "MW0001: slot.Draggable", "MW0048: slot.Dropped" }, found);
    }

    [Fact]
    public void subscribing_inside_local_for_is_refused()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            label.Wheel += (who, notches) => { };
            Local.For(p, () => label.Wheel += (who, notches) => { });
            """);

        Assert.Equal(new[] { "MW0048: label.Wheel" }, found);
    }

    [Fact]
    public void a_game_frames_parent_and_children_are_read_outside_local_for()
    {
        var found = MapCode.Check("""
            var items = Natives.BlzGetFrameByName("InventoryButton_0", 0);
            var parent = Natives.BlzFrameGetParent(items);
            var first = Natives.BlzFrameGetChild(parent, 0);
            var count = Natives.BlzFrameGetChildrenCount(parent);
            Local.For(p, () => { var mine = Natives.BlzFrameGetParent(items); });
            Local.For(p, () => { var mine = Natives.BlzFrameGetChild(items, 0); });
            Local.For(p, () => { var mine = Natives.BlzFrameGetChildrenCount(items); });
            """);

        Assert.Equal(new[] { "MW0001: Natives.BlzFrameGetParent(items)", "MW0001: Natives.BlzFrameGetChild(items, 0)" }, found);
    }

    [Fact]
    public void show_local_runs_only_inside_local_for()
    {
        var found = MapCode.Check("""
            var label = Screen.Add(new Label(), Game.Instance);
            label.ShowLocal("everyone");
            Local.For(p, () => label.ShowLocal("mine"));
            """);

        Assert.Single(found);
        Assert.StartsWith("MW0002: ", found[0]);
    }

    [Fact]
    public void subscribing_inside_local_for_to_a_frame_from_a_property_or_a_method_is_refused()
    {
        var found = MapCode.Check("""
            Local.For(p, () => Shown.Wheel += (who, notches) => { });
            Local.For(p, () => Find().Wheel += (who, notches) => { });
            Local.For(p, () => { var mine = new Label(); mine.Wheel += (who, notches) => { }; });
            """, """
            private static Label kept = new Label();
            private static Label Shown => kept;
            private static Label Find() => kept;
            """);

        Assert.Equal(new[] { "MW0048: Shown.Wheel", "MW0048: Find().Wheel" }, found);
    }
}
