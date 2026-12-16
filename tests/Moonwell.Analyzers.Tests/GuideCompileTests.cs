using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// A C# block of the guide that compiles on its own is marked <c>csharp compile</c> after its fence (the first word stays
/// csharp, so GitHub highlights it as before), and this compiles every marked block in memory against the Moonwell
/// assemblies the project references, as a map would, with every public Moonwell namespace imported. A block that declares
/// a type is compiled as a file and any other block as the body of a method. Only errors count. A fragment, which leans on
/// the variables or classes of an imagined map, stays plain <c>csharp</c>.
/// </summary>
public class GuideCompileTests
{
    private static readonly Regex Declares = new(@"^\s*(\[[^\]]*\]\s*)*((public|internal|static|sealed|abstract|partial|file)\s+)*(class|struct|enum|record|interface)\s+\w+", RegexOptions.Multiline | RegexOptions.Compiled);

    /// <summary>The marked blocks of a file: the line of the fence (counted from 1) and the block's text.</summary>
    internal static List<(int Line, string Text)> Marked(string text)
    {
        var found = new List<(int, string)>();
        var lines = text.Replace("\r\n", "\n").Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var fence = lines[i].TrimStart();
            if (!fence.StartsWith("```", StringComparison.Ordinal))
            {
                continue;
            }

            var words = fence.Substring(3).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var start = i + 1;
            for (i++; i < lines.Length && !lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal); i++)
            {
            }

            if (words.Length > 1 && words[0] == "csharp" && words.Skip(1).Contains("compile"))
            {
                found.Add((start, string.Join("\n", lines.Skip(start).Take(i - start))));
            }
        }

        return found;
    }

    /// <summary>
    /// What the build writes from the data files of the recipes page (<c>data\units.csv</c> and <c>data\waves.json</c>), by the shape the
    /// guide's Data files section gives; the recipes compile against it as they compile against the build's own Data.g.cs in a map.
    /// </summary>
    private const string RecipeData = """
        namespace Moonwell
        {
            public static class Data
            {
                public static class Units
                {
                    public sealed class Row
                    {
                        public readonly string Name = "";
                        public readonly int Life;
                        public readonly string Model = "";
                        public readonly int TypeId;
                    }

                    public static readonly Row[] All = new Row[0];
                }

                public static class Waves
                {
                    public sealed class Row
                    {
                        public readonly int Wave;
                        public readonly string Unit = "";
                        public readonly int Count;
                        public readonly int Seconds;
                    }

                    public static readonly Row[] All = new Row[0];
                }
            }
        }

        """;

    /// <summary>The first errors of the files' marked blocks, each as "file:line: id message", the line being the guide's; empty when every block compiles.</summary>
    /// <remarks>The blocks of the recipes page are one map: they compile together, beside <see cref="RecipeData"/>, so a test block names the classes of another.</remarks>
    internal static List<string> Check(IEnumerable<(string File, string Text)> files, IReadOnlyList<MetadataReference> references, string usings)
    {
        var failed = new List<string>();
        var usingLines = usings.Count(c => c == '\n');
        foreach (var (file, text) in files)
        {
            var together = file.EndsWith("/recipes.md", StringComparison.Ordinal);
            var trees = new List<(SyntaxTree Tree, int Line, bool IsFile)>();
            var number = 0;
            foreach (var (line, body) in Marked(text))
            {
                var file_ = Declares.IsMatch(body);
                var source = file_ ? usings + body : usings + "class Probe" + number++ + "__ { void M__() {\n" + body + "\n} }";
                trees.Add((CSharpSyntaxTree.ParseText(source), line, file_));
            }

            var groups = together ? new List<List<(SyntaxTree Tree, int Line, bool IsFile)>> { trees } : trees.Select(one => new List<(SyntaxTree Tree, int Line, bool IsFile)> { one }).ToList();
            foreach (var group in groups)
            {
                var all = group.Select(one => one.Tree).ToList();
                if (together)
                {
                    all.Add(CSharpSyntaxTree.ParseText(RecipeData));
                }

                var compilation = CSharpCompilation.Create("Guide" + Guid.NewGuid().ToString("N"), all, references,
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
                var first = 0;
                foreach (var d in compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
                {
                    if (first++ == 3)
                    {
                        break;
                    }

                    var found = group.FirstOrDefault(one => one.Tree == d.Location.SourceTree);
                    if (found.Tree == null)
                    {
                        failed.Add(file + ": " + d.Id + " " + d.GetMessage() + " (in the stand-in for the build's Data classes)");
                        continue;
                    }

                    var inBlock = d.Location.GetLineSpan().StartLinePosition.Line - usingLines - (found.IsFile ? 0 : 1);
                    failed.Add(file + ":" + (found.Line + 1 + inBlock) + ": " + d.Id + " " + d.GetMessage() + " (the block with the fence at line " + found.Line + "; fix it, or write its fence as plain csharp if it is a fragment)");
                }
            }
        }

        return failed;
    }

    internal static readonly IReadOnlyList<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator).Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToList();

    /// <summary>A using for every public namespace of the Moonwell packages the project references, and the usual System ones.</summary>
    internal static string Usings()
    {
        var namespaces = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
            .Where(p => Path.GetFileNameWithoutExtension(p) is var n && (n == "Moonwell" || n.StartsWith("Moonwell.", StringComparison.Ordinal))
                && !n.EndsWith(".Tests", StringComparison.Ordinal) && n != "Moonwell.Analyzers" && n != "Moonwell.Build" && n != "Moonwell.MapFiles" && n != "Moonwell.GameData")
            .SelectMany(p => Assembly.LoadFrom(p).GetExportedTypes())
            .Select(t => t.Namespace)
            .Where(n => n != null && !n.Contains("Natives", StringComparison.Ordinal))
            .Distinct()
            .OrderBy(n => n, StringComparer.Ordinal);
        return string.Concat(namespaces.Select(n => "using " + n + ";\n")) + "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n";
    }

    internal static List<(string File, string Text)> GuideFiles()
    {
        var root = Guide.RepositoryRoot();
        return new[] { Path.Combine(root, "docs", "guide.md") }
            .Concat(Directory.GetFiles(Path.Combine(root, "docs", "guide"), "*.md").OrderBy(f => f, StringComparer.Ordinal))
            .Select(f => (Path.GetRelativePath(root, f).Replace('\\', '/'), File.ReadAllText(f)))
            .ToList();
    }

    [Fact]
    public void Every_block_marked_csharp_compile_compiles()
    {
        var files = GuideFiles();

        Assert.True(files.Sum(f => Marked(f.Text).Count) >= 20, "The guide marks fewer than 20 blocks `csharp compile`; the marks or the reading are lost.");
        var failed = Check(files, References, Usings());
        Assert.True(failed.Count == 0, failed.Count + " marked blocks of the guide do not compile:\n" + string.Join("\n", failed));
    }

    [Fact]
    public void The_marked_blocks_are_found_and_a_broken_one_fails_with_its_line()
    {
        var text = "# T\n\n```csharp\nvar a = Nope;\n```\n\n```csharp compile\nvar b = 1;\nvar c = Missing;\n```\n\n"
            + "```csharp compile\npublic class Fine { public int X => 1; }\n```\n  ```csharp compile\n  var z = 2;\n  ```\n```lua compile\nnot csharp\n```\n";

        Assert.Equal(new[] { 7, 12, 15 }, Marked(text).Select(b => b.Line).ToArray());
        Assert.Equal("var b = 1;\nvar c = Missing;", Marked(text)[0].Text);

        var failed = Check(new[] { ("t.md", text) }, References, "using System;\n");

        Assert.Single(failed);
        Assert.StartsWith("t.md:9: CS0103", failed[0]);
        Assert.Contains("fence at line 7", failed[0]);
    }
}
