namespace Moonwell.Analyzers.Tests;

/// <summary>MW0068 (warning): Enabled set on the F10 menu's Return button to anything but true, which takes Esc with it.</summary>
public class MenuReturnTests
{
    private static List<string> Found(string body, string members = "") =>
        MapCode.Check(body, members).Where(one => one.StartsWith("MW0068", StringComparison.Ordinal)).ToList();

    [Fact]
    public void return_set_to_false_is_a_warning()
    {
        Assert.Equal(new[] { "MW0068: p.GameUi().Menu.Return.Enabled = false" }, Found("p.GameUi().Menu.Return.Enabled = false;"));
    }

    [Fact]
    public void return_set_to_a_variable_or_an_expression_is_a_warning()
    {
        Assert.Equal(new[] { "MW0068: menu.Return.Enabled = locked", "MW0068: menu.Return.Enabled = !locked" }, Found("""
            var menu = p.GameUi().Menu;
            var locked = u.GetHashCode() < 5;
            menu.Return.Enabled = locked;
            menu.Return.Enabled = !locked;
            """));
    }

    [Fact]
    public void the_rule_is_a_warning_not_an_error()
    {
        Assert.Equal(Microsoft.CodeAnalysis.DiagnosticSeverity.Warning, Rules.MenuReturnDisabled.DefaultSeverity);
    }

    [Fact]
    public void return_set_to_the_constant_true_is_allowed()
    {
        Assert.Empty(Found("""
            p.GameUi().Menu.Return.Enabled = true;
            const bool On = true;
            p.GameUi().Menu.Return.Enabled = On;
            """));
    }

    [Fact]
    public void a_compound_set_that_can_turn_it_off_is_a_warning_and_one_that_cannot_is_not()
    {
        Assert.Equal(new[] { "MW0068: menu.Return.Enabled &= false", "MW0068: menu.Return.Enabled ^= true" }, Found("""
            var menu = p.GameUi().Menu;
            var on = u.GetHashCode() > 5;
            menu.Return.Enabled |= on;
            menu.Return.Enabled &= true;
            menu.Return.Enabled ^= false;
            menu.Return.Enabled &= false;
            menu.Return.Enabled ^= true;
            """));
    }

    [Fact]
    public void hiding_return_and_other_buttons_are_allowed()
    {
        Assert.Empty(Found("""
            p.GameUi().Menu.Return.Visible = false;
            p.GameUi().Menu.SaveGame.Enabled = false;
            p.GameUi().Menu.Help.Enabled = false;
            p.GameUi().Menu.Return.Text = "Back";
            var shown = p.GameUi().Menu.Return.Enabled;
            """));
    }

    [Fact]
    public void a_button_held_in_a_local_is_not_followed()
    {
        Assert.Empty(Found("""
            var back = p.GameUi().Menu.Return;
            back.Enabled = false;
            """));
    }
}
