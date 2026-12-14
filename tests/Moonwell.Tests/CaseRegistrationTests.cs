using System.Text.RegularExpressions;

namespace Moonwell.Tests;

/// <summary>
/// A case is a <c>public static void Method(FakeWorld world)</c> in a class under <c>tests/Moonwell.Testing</c>, and runs only
/// when <c>Cases.cs</c> has a <c>new Case { Name = "...", Run = Class.Method }</c> line for it: a method with no line never runs
/// and fails nothing. This reads the sources as text and fails, naming them, for a method no line registers and for a line whose
/// method does not exist.
/// </summary>
public class CaseRegistrationTests
{
    private static readonly Regex ClassStart = new(@"^(\s*)(?:[A-Za-z]+\s+)*(?:class|struct|record)\s+(\w+)", RegexOptions.Compiled);

    private static readonly Regex CaseMethod = new(@"^\s*public\s+static\s+void\s+(\w+)\s*\(\s*FakeWorld\s+\w+\s*\)", RegexOptions.Compiled);

    private static readonly Regex Registration = new(@"\bRun\s*=\s*([\w.]+)", RegexOptions.Compiled);

    [Fact]
    public void EveryCaseMethodIsRegisteredAndEveryRegistrationHasItsMethod()
    {
        var folder = Path.Combine(CaseListSizeTests.RepoRoot(), "tests", "Moonwell.Testing");
        var sources = new List<string>();
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(folder, file);
            if (relative.StartsWith("bin" + Path.DirectorySeparatorChar) || relative.StartsWith("obj" + Path.DirectorySeparatorChar))
            {
                continue;
            }

            sources.Add(File.ReadAllText(file));
        }

        var message = Check(sources, File.ReadAllText(Path.Combine(folder, "Cases.cs")));

        Assert.True(message == null, message);
    }

    [Fact]
    public void TheCheckReportsAMethodWithNoLineAndALineWithNoMethod()
    {
        var sample = "namespace Moonwell.Testing\n{\n    public static class Alpha\n    {\n"
            + "        public static void One(FakeWorld world)\n        {\n        }\n\n"
            + "        public static void Two(FakeWorld w)\n        {\n        }\n\n"
            + "        private static void Helper(FakeWorld world)\n        {\n        }\n    }\n}\n";
        var lines = "list.Add(new Case { Name = \"one\", Run = Alpha.One });\nlist.Add(new Case { Name = \"gone\", Run = Alpha.Gone });\n";

        var message = Check(new[] { sample }, lines);

        Assert.NotNull(message);
        Assert.Contains("no line registers: Alpha.Two", message);
        Assert.Contains("method does not exist: Alpha.Gone", message);
        Assert.DoesNotContain("Alpha.One", message);
        Assert.DoesNotContain("Alpha.Helper", message);
        Assert.Null(Check(new[] { sample }, "Run = Alpha.One,\nRun = Alpha.Two,\n"));
    }

    /// <summary>The message for the methods of the sources that no line of the cases text registers and the lines whose method is not there; null when they agree.</summary>
    internal static string? Check(IEnumerable<string> sources, string casesText)
    {
        var methods = new HashSet<string>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            string? owner = null;
            var ownerIndent = 0;
            foreach (var line in source.Split('\n'))
            {
                var start = ClassStart.Match(line);
                if (start.Success)
                {
                    // A type nested in the owner does not take over: the methods after it still belong to the owner.
                    if (owner == null || start.Groups[1].Length <= ownerIndent)
                    {
                        owner = start.Groups[2].Value;
                        ownerIndent = start.Groups[1].Length;
                    }

                    continue;
                }

                var method = CaseMethod.Match(line);
                if (method.Success && owner != null)
                {
                    methods.Add(owner + "." + method.Groups[1].Value);
                }
            }
        }

        var registered = Registration.Matches(casesText).Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
        var unregistered = methods.Except(registered).OrderBy(name => name, StringComparer.Ordinal).ToList();
        var missing = registered.Except(methods).OrderBy(name => name, StringComparer.Ordinal).ToList();
        if (unregistered.Count == 0 && missing.Count == 0)
        {
            return null;
        }

        var text = "A case is a public static void method taking a FakeWorld in tests/Moonwell.Testing, and runs only through a line of Cases.cs; a helper of that shape that is not a case is made internal or private (as ChangeCases.CatchUp is).";
        if (unregistered.Count > 0)
        {
            text += " Methods no line registers: " + string.Join(", ", unregistered) + ".";
        }

        if (missing.Count > 0)
        {
            text += " Lines whose method does not exist: " + string.Join(", ", missing) + ".";
        }

        return text;
    }
}
