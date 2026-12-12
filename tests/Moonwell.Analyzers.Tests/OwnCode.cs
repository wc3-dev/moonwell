using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Moonwell.Analyzers.Tests;

/// <summary>Compiles Moonwell's own code, or a piece written as Moonwell's, and runs the check of Moonwell's own code on it.</summary>
internal static class OwnCode
{
    /// <summary>
    /// The packages under src/ that a map references and whose code ends up in its Lua: the projects Directory.Build.props compiles
    /// to Lua that live under src/, but the fake world (Moonwell.Simulation, read beside them where a check needs it). Read from
    /// that list, so a new package is checked without an edit here.
    /// </summary>
    public static IReadOnlyList<string> Packages => PackageList.Value;

    private static readonly Lazy<IReadOnlyList<string>> PackageList = new(() =>
    {
        var listed = LuaProjectsTests.Listed(LuaProjectsTests.Repository());
        var src = Path.Combine(LuaProjectsTests.Repository(), "src");
        return Directory.GetDirectories(src).Select(path => Path.GetFileName(path)!)
            .Where(name => name != "Moonwell.Simulation" && listed.Contains(name))
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    });

    // What a map's Lua is compiled with (CompiledFiles.Symbols), for a debug build, which holds the most code.
    private static readonly CSharpParseOptions Parse = new(LanguageVersion.CSharp13, preprocessorSymbols: new[] { "TRACE", "DEBUG", "MOONWELL_LUA", "__CSharpLua__" });

    private static readonly CSharpParseOptions DotNetParse = new(LanguageVersion.CSharp13, preprocessorSymbols: new[] { "TRACE", "DEBUG" });

    // .NET's own assemblies: Moonwell's built ones would be the same types twice.
    private static readonly IReadOnlyList<MetadataReference> DotNet =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => !Path.GetFileName(path).StartsWith("Moonwell", StringComparison.Ordinal))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();

    // What a piece of code written as Moonwell's is compiled against: .NET and Moonwell as a map has them.
    private static readonly IReadOnlyList<MetadataReference> Built =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();

    /// <summary>
    /// The repository's folder: the one above this test's that holds Moonwell.slnx, or the folder MOONWELL_OWN_CODE names,
    /// which holds a src/ to check in its place (a copy with a change, to see what the check says of it).
    /// </summary>
    public static string Root()
    {
        if (Environment.GetEnvironmentVariable("MOONWELL_OWN_CODE") is { Length: > 0 } named)
        {
            return named;
        }

        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("no Moonwell.slnx above " + AppContext.BaseDirectory);
    }

    /// <summary>The check of the source of every package a map references, compiled as one, as CSharp.lua compiles a map's.</summary>
    public static OwnCodeReport CheckSource()
    {
        var root = Root();
        var trees = new List<SyntaxTree>();
        foreach (var package in Packages)
        {
            AddTrees(trees, root, Path.Combine(root, "src", package), package);
        }

        // Moonwell.csproj writes this into obj/ at each build.
        trees.Add(CSharpSyntaxTree.ParseText("namespace Moonwell { public static class Package { public const string Version = \"0.0.0\"; } }", Parse, "src/Moonwell/obj/Package.g.cs"));
        return Check(trees, DotNet);
    }

    /// <summary>
    /// Every project Directory.Build.props compiles to Lua (the packages, the fake world they run on in the tests, and the cases
    /// the map runs) as one compilation, with no errors in the code of the map's Lua. The analyzer does not run on any of them
    /// in the build, so a rule about the Lua they become is run over this.
    /// </summary>
    public static CSharpCompilation LuaProjects()
    {
        var root = Root();
        var trees = new List<SyntaxTree>();
        foreach (var package in Packages)
        {
            AddTrees(trees, root, Path.Combine(root, "src", package), package);
        }

        AddTrees(trees, root, Path.Combine(root, "src", "Moonwell.Simulation"), "Moonwell.Simulation");
        AddTrees(trees, root, Path.Combine(root, "tests", "Moonwell.Testing"), "Moonwell.Testing");
        trees.Add(CSharpSyntaxTree.ParseText("namespace Moonwell { public static class Package { public const string Version = \"0.0.0\"; } }", Parse, "src/Moonwell/obj/Package.g.cs"));
        var compilation = CSharpCompilation.Create("Moonwell.OwnCode", trees, DotNet,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: false));
        // The cases name a few types of the test project that runs them in Lua (Lua), so they are not checked for errors, only read.
        var errors = trees.Where(tree => tree.Options.PreprocessorSymbolNames.Contains("MOONWELL_LUA") && !tree.FilePath.StartsWith("tests/", StringComparison.Ordinal))
            .AsParallel()
            .SelectMany(tree => compilation.GetSemanticModel(tree).GetDiagnostics())
            .Where(d => d.Severity == DiagnosticSeverity.Error).Take(20).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        return compilation;
    }

    private static void AddTrees(List<SyntaxTree> trees, string root, string folder, string package)
    {
        foreach (var file in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories))
        {
            var inside = Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar)[0];
            if (inside is "obj" or "bin")
            {
                continue;
            }

            // The build gives CSharp.lua stubs for Moonwell.Objects' files inside #if !MOONWELL_LUA; their real classes,
            // compiled without it, stand in for them here, and the check leaves them out.
            var path = Path.GetRelativePath(root, file).Replace('\\', '/');
            var text = File.ReadAllText(file);
            var options = package == "Moonwell.Objects" && text.Contains("#if !MOONWELL_LUA", StringComparison.Ordinal) ? DotNetParse : Parse;
            trees.Add(CSharpSyntaxTree.ParseText(text, options, path));
        }
    }

    /// <summary>The check of a piece of code written as Moonwell's own, compiled against Moonwell as a map is.</summary>
    public static OwnCodeReport CheckPiece(string source)
    {
        return Check(new[] { CSharpSyntaxTree.ParseText(source, Parse, "Piece.cs") }, Built);
    }

    private static OwnCodeReport Check(IReadOnlyList<SyntaxTree> trees, IReadOnlyList<MetadataReference> references)
    {
        var compilation = CSharpCompilation.Create("Moonwell.OwnCode", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable, allowUnsafe: false));
        // The errors of the code of the map's Lua only: binding every generated object class costs long, and nothing reads them.
        var errors = trees.Where(tree => tree.Options.PreprocessorSymbolNames.Contains("MOONWELL_LUA"))
            .AsParallel()
            .SelectMany(tree => compilation.GetSemanticModel(tree).GetDiagnostics())
            .Where(d => d.Severity == DiagnosticSeverity.Error).Take(20).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        return SyncAnalyzer.CheckOwnCode(compilation);
    }
}
