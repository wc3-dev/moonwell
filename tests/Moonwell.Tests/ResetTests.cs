using System.Reflection;
using System.Runtime.Loader;
using Xunit.Abstractions;

namespace Moonwell.Tests;

/// <summary>
/// Checks that a reset between cases leaves nothing behind in Moonwell's static fields (ResetProbe). The real game never
/// resets, so a field a reset misses only shows in the tests: one case's leftovers changing another's result. The check
/// runs on a fresh copy of Moonwell's assemblies, so what ran before it in this process cannot hide or cause a finding, and
/// nothing it does reaches the other tests: it runs beside them, in a collection of its own (AssemblyInfo).
/// </summary>
[Collection("Reset check")]
public class ResetTests
{
    private readonly ITestOutputHelper output;

    public ResetTests(ITestOutputHelper output)
    {
        this.output = output;
    }

    [Fact]
    public void Every_case_leaves_nothing_after_a_reset()
    {
        var report = InFreshCopy(nameof(ResetProbe.Check));
        output.WriteLine(report.Notes);
        Assert.True(report.Findings.Length == 0, string.Join(Environment.NewLine + Environment.NewLine, report.Findings));
    }

    [Fact]
    public void A_field_a_reset_misses_is_named()
    {
        var report = InFreshCopy(nameof(ResetProbe.CheckPlanted));
        var finding = Assert.Single(report.Findings);
        Assert.StartsWith("Moonwell.AI.Minds.boardsMade is not back to its reset state after the case planted.", finding);
        Assert.Contains("ResetProbe.Kept", finding);
    }

    [Fact]
    public void A_link_left_on_a_stat_is_named()
    {
        var report = InFreshCopy(nameof(ResetProbe.CheckPlantedStat));
        Assert.Equal(2, report.Findings.Length);
        Assert.StartsWith("The stat \"Planted source\" keeps its readers after a link with no reset after it", report.Findings[0]);
        Assert.StartsWith("The stat \"Planted reader\" keeps its formulas after a link with no reset after it", report.Findings[1]);
    }

    /// <summary>Runs one of ResetProbe's checks in a fresh, collectible copy of every Moonwell assembly in the test's folder, this one included, and unloads it after.</summary>
    private static (string[] Findings, string Notes) InFreshCopy(string check)
    {
        var context = new FreshCopy(AppContext.BaseDirectory);
        try
        {
            var probe = context.LoadFromAssemblyName(typeof(ResetProbe).Assembly.GetName()).GetType(typeof(ResetProbe).FullName!)!;
            Assert.NotSame(typeof(ResetProbe), probe);
            return ((string[], string))probe.GetMethod(check, BindingFlags.Static | BindingFlags.NonPublic)!.Invoke(null, null)!;
        }
        finally
        {
            context.Unload();
        }
    }

    /// <summary>Loads Moonwell's assemblies, the tests' own included, afresh from a folder; everything else (the framework, xunit) is the process's.</summary>
    private sealed class FreshCopy : AssemblyLoadContext
    {
        private readonly string folder;

        public FreshCopy(string folder)
            : base("fresh Moonwell", isCollectible: true)
        {
            this.folder = folder;
        }

        protected override Assembly? Load(AssemblyName name)
        {
            var path = Path.Combine(folder, name.Name + ".dll");
            if (name.Name != null && name.Name.StartsWith("Moonwell", StringComparison.Ordinal) && File.Exists(path))
            {
                return LoadFromAssemblyPath(path);
            }

            return null;
        }
    }
}
