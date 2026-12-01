namespace Moonwell.Analyzers.Tests;

/// <summary>A stat's formula (Stat.Formula's read), which every read of the stat runs, inside Local.For too: checked as a block.</summary>
public class FormulaTests
{
    private const string Members = """
                private static readonly Stat Rage = new Stat("Rage");
                private static readonly Stat Fury = new Stat("Fury");
                private static readonly List<float> Seen = new List<float>();
                private static float Bonus;
        """;

    [Fact]
    public void a_formula_that_only_reads_is_allowed()
    {
        var found = MapCode.Check("""
            Fury.Formula(read => read(Rage) * 2.0f + Bonus, Rage);
            Fury.Formula(read => { var total = read(Rage); return total > 10.0f ? total : 0.0f; }, Rage);
            """, Members);

        Assert.Empty(found);
    }

    [Fact]
    public void a_formula_that_changes_the_game_or_shared_state_is_refused()
    {
        var found = MapCode.Check("""
            Fury.Formula(read => { p.Gold = 5; return read(Rage); }, Rage);
            Fury.Formula(read => { Game.Instance.After(1.0f, () => { }); return read(Rage); }, Rage);
            Fury.Formula(read => { Seen.Add(read(Rage)); return 0.0f; }, Rage);
            """, Members);

        Assert.Equal(new[] { "MW0001: p.Gold", "MW0001: Game.Instance.After(1.0f, () => { })", "MW0048: Seen" }, found);
    }

    [Fact]
    public void the_message_says_a_formula_runs_wherever_the_stat_is_read()
    {
        var message = MapCode.Message("""
            Fury.Formula(read => { p.Gold = 5; return read(Rage); }, Rage);
            """, Members);

        Assert.Contains("in a stat's formula, which runs wherever the stat is read, inside Local.For too", message);
    }
}
