using System.Text.RegularExpressions;

namespace Moonwell.Tests;

/// <summary>
/// The Lua tests compile the case lists to Lua through CSharp.lua, where each <c>list.Add(new Case { ... })</c> of a method
/// becomes a local of its function, and Lua allows 200 locals in one function: a method past that breaks every Lua case. This
/// counts the <c>list.Add(</c> calls of each method taking a <c>List&lt;Case&gt;</c> in the testing project's sources (a proxy
/// for the locals, which is robust and needs no compile) and fails, naming the method, past <see cref="Limit"/>.
/// </summary>
public class CaseListSizeTests
{
    /// <summary>Half of Lua's 200 locals, which leaves room for the locals the compiler adds besides one per case.</summary>
    private const int Limit = 100;

    private static readonly Regex Method = new(@"^\s*(?:public|private|internal)\s+static\s+void\s+(\w+)\s*\(\s*List<Case>\s+\w+\s*\)", RegexOptions.Compiled);

    [Fact]
    public void NoCaseListMethodIsNearLuasLimitOfLocals()
    {
        var folder = Path.Combine(RepoRoot(), "tests", "Moonwell.Testing");
        var tooBig = new List<string>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(folder, file);
            if (relative.StartsWith("bin" + Path.DirectorySeparatorChar) || relative.StartsWith("obj" + Path.DirectorySeparatorChar))
            {
                continue;
            }

            string? name = null;
            var count = 0;
            foreach (var line in File.ReadAllLines(file).Append("        private static void End(List<Case> list)"))
            {
                var match = Method.Match(line);
                if (match.Success)
                {
                    if (name != null && count > Limit)
                    {
                        tooBig.Add($"{Path.GetFileNameWithoutExtension(file)}.{name} adds {count} cases");
                    }

                    name = match.Groups[1].Value;
                    count = 0;
                }
                else if (name != null && line.Contains("list.Add(", StringComparison.Ordinal))
                {
                    count++;
                }
            }
        }

        Assert.True(tooBig.Count == 0, "A method that adds more than " + Limit + " cases is near Lua's limit of 200 locals in one function (adding one more breaks every Lua case); split it into methods of fewer cases, calling them in the same order in Cases.All: " + string.Join("; ", tooBig));
    }

    internal static string RepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
        {
            folder = folder.Parent!;
        }

        return folder.FullName;
    }
}
