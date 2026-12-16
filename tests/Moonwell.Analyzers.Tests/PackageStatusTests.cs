using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// Each package says its status: Finished, In development, or part of Moonwell's tools. The project's MoonwellStatus is the
/// source (Directory.Build.targets ends the package's description with it), and the tables of the README and of
/// docs/guide.md must say the same. A package with no status, or with one that is none of the three, fails.
/// </summary>
public class PackageStatusTests
{
    private static readonly string[] Statuses = { "Finished", "In development", "Part of Moonwell's tools" };

    private static readonly Regex Row = new(@"^\| `(?<id>Moonwell[A-Za-z.]*)`(?: \([^)]*\))? \| (?<status>[^|]+?) \|$");

    [Fact]
    public void every_package_has_a_status()
    {
        var packages = Packages(Root());
        Assert.NotEmpty(packages);

        var without = packages.Where(p => !Statuses.Contains(p.Value)).Select(p => p.Key + " (" + (p.Value.Length == 0 ? "none" : p.Value) + ")").ToList();
        Assert.True(without.Count == 0, "add <MoonwellStatus> to the project, one of: " + string.Join("; ", Statuses) + ". Without or wrong: " + string.Join(", ", without));
    }

    [Fact]
    public void the_guides_table_says_what_the_projects_say()
    {
        var root = Root();
        Assert.Empty(Differences(Packages(root), Table(Path.Combine(root, "docs", "guide.md"))));
    }

    [Fact]
    public void the_readmes_table_says_what_the_projects_say()
    {
        var root = Root();
        var readme = Path.Combine(root, "README.md");
        // The README gets its table with the release of the beta; until then there is none to check.
        if (!File.ReadAllText(readme).Contains("| Package | Status |", StringComparison.Ordinal)) return;
        Assert.Empty(Differences(Packages(root), Table(readme)));
    }

    [Fact]
    public void a_table_that_differs_is_reported()
    {
        var projects = new Dictionary<string, string> { ["Moonwell.A"] = "Finished", ["Moonwell.B"] = "In development", ["Moonwell.C"] = "Finished" };
        var table = new Dictionary<string, string> { ["Moonwell.A"] = "Finished", ["Moonwell.B"] = "Finished", ["Moonwell.D"] = "Finished" };

        Assert.Equal(new[] { "Moonwell.B: the project says In development, the table Finished", "Moonwell.C: not in the table", "Moonwell.D: in the table, but no package" },
            Differences(projects, table));
    }

    private static List<string> Differences(Dictionary<string, string> projects, Dictionary<string, string> table)
    {
        var found = new List<string>();
        foreach (var (id, status) in projects.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (!table.TryGetValue(id, out var written)) found.Add(id + ": not in the table");
            else if (written != status) found.Add(id + ": the project says " + status + ", the table " + written);
        }
        foreach (var id in table.Keys.Where(id => !projects.ContainsKey(id)).OrderBy(id => id, StringComparer.Ordinal))
            found.Add(id + ": in the table, but no package");
        return found;
    }

    /// <summary>The rows of a status table: package, then status.</summary>
    private static Dictionary<string, string> Table(string file)
    {
        var rows = new Dictionary<string, string>();
        foreach (var line in File.ReadAllLines(file))
        {
            var match = Row.Match(line.TrimEnd());
            if (match.Success) rows[match.Groups["id"].Value] = match.Groups["status"].Value;
        }
        return rows;
    }

    /// <summary>Every project that is packed (src and the template, but those that say IsPackable false) and its MoonwellStatus.</summary>
    private static Dictionary<string, string> Packages(string root)
    {
        var files = Directory.GetFiles(Path.Combine(root, "src"), "*.csproj", SearchOption.AllDirectories)
            .Concat(Directory.GetFiles(Path.Combine(root, "template"), "Moonwell.Templates.csproj"));
        var packages = new Dictionary<string, string>();
        foreach (var file in files)
        {
            var text = File.ReadAllText(file);
            if (text.Contains("<IsPackable>false</IsPackable>", StringComparison.Ordinal)) continue;
            var status = Regex.Match(text, "<MoonwellStatus>([^<]*)</MoonwellStatus>");
            packages[Path.GetFileNameWithoutExtension(file)] = status.Success ? status.Groups[1].Value.Trim() : "";
        }
        return packages;
    }

    private static string Root() => Guide.RepositoryRoot();
}
