using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Moonwell.Analyzers;

namespace Moonwell.Analyzers.Tests;

/// <summary>Compiles a piece of map code against Moonwell and runs the analyzer on it.</summary>
internal static class MapCode
{
    private static readonly IReadOnlyList<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();

    // What a test project of a map's build code references: no Moonwell assembly but Moonwell.BuildTime.
    private static readonly IReadOnlyList<MetadataReference> BuildTimeReferences =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Where(path => Path.GetFileName(path) is var name && (name == "Moonwell.BuildTime.dll" || !name.StartsWith("Moonwell", StringComparison.Ordinal)))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();

    /// <summary>
    /// The analyzer's diagnostics for a body run with a player p and a unit u, and members beside it, in source
    /// order, each as "id: the code it points at". A library is the source of another assembly the map references, read
    /// as a built one is: a library project of the map's own.
    /// </summary>
    public static List<string> Check(string body, string members = "", string library = "")
    {
        return Found(Analyze(Wrap(body, members), library: library));
    }

    /// <summary>The analyzer's diagnostics for a whole file, in source order, each as "id: the code it points at"; path names the file.</summary>
    public static List<string> CheckFile(string source, string path = "", string library = "")
    {
        return Found(Analyze(source, path: path, library: library));
    }

    /// <summary>
    /// The analyzer's diagnostics for a project of several files, each named by its path, in file and source order, each as
    /// "file: id: the code it points at"; the files may name each other's types.
    /// </summary>
    public static List<string> CheckFiles(params (string Path, string Source)[] files)
    {
        return Located(AnalyzeFiles(files, References));
    }

    /// <summary>As <see cref="CheckFiles"/>, in a project that references Moonwell.BuildTime and no other Moonwell assembly.</summary>
    public static List<string> CheckBuildTimeFiles(params (string Path, string Source)[] files)
    {
        return Located(AnalyzeFiles(files, BuildTimeReferences));
    }

    private static List<string> Located(List<Diagnostic> found)
    {
        return found.Select(d => d.Location.SourceTree!.FilePath + ": " + d.Id + ": " + d.Location.SourceTree.GetText().ToString(d.Location.SourceSpan)).ToList();
    }

    /// <summary>
    /// As <see cref="Check"/>, in a project whose build hands the analyzer IsTestProject with a value, as Moonwell's props do
    /// for one the test SDK marks with "true".
    /// </summary>
    public static List<string> CheckWithTestProject(string value, string body)
    {
        var (tree, compilation) = Compile(Wrap(body, ""));
        var options = new AnalyzerOptions(ImmutableArray<AdditionalText>.Empty, new GlobalOptionsOnly(new Dictionary<string, string> { ["build_property.istestproject"] = value }));
        return Found((tree, compilation.WithAnalyzers(Analyzers, options).GetAnalyzerDiagnosticsAsync().Result));
    }

    /// <summary>Global options from a build, as the SDK writes them into its .editorconfig; no file has options of its own.</summary>
    private sealed class GlobalOptionsOnly(Dictionary<string, string> values) : AnalyzerConfigOptionsProvider
    {
        private static readonly AnalyzerConfigOptions None = new Values(new Dictionary<string, string>());

        public override AnalyzerConfigOptions GlobalOptions { get; } = new Values(values);

        public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => None;

        public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => None;

        private sealed class Values(Dictionary<string, string> values) : AnalyzerConfigOptions
        {
            public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) => values.TryGetValue(key, out value);
        }
    }

    /// <summary>The messages of the analyzer's diagnostics for a project of several files, in file and source order.</summary>
    public static List<string> MessagesOfFiles(params (string Path, string Source)[] files)
    {
        return AnalyzeFiles(files, References).Select(d => d.GetMessage()).ToList();
    }

    private static List<Diagnostic> AnalyzeFiles((string Path, string Source)[] files, IReadOnlyList<MetadataReference> references)
    {
        var trees = files.Select(file => CSharpSyntaxTree.ParseText(file.Source, new CSharpParseOptions(LanguageVersion.Latest), file.Path)).ToList();
        var compilation = CSharpCompilation.Create("Map" + Guid.NewGuid().ToString("N"), WithSettings(trees, references), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(errors.Count == 0, string.Join("\n", errors));
        return compilation.WithAnalyzers(Analyzers).GetAnalyzerDiagnosticsAsync().Result
            .OrderBy(d => trees.IndexOf(d.Location.SourceTree!))
            .ThenBy(d => d.Location.SourceSpan.Start)
            .ToList();
    }

    /// <summary>The id analyzer's diagnostics for a whole file, in source order, each as "id: the code it points at".</summary>
    public static List<string> CheckIds(string source)
    {
        return Found(Analyze(source, analyzers: ImmutableArray.Create<DiagnosticAnalyzer>(new IdAnalyzer())));
    }

    /// <summary>The messages of the id analyzer's diagnostics for a whole file, in source order.</summary>
    public static List<string> MessagesOfIds(string source)
    {
        return Analyze(source, analyzers: ImmutableArray.Create<DiagnosticAnalyzer>(new IdAnalyzer())).Diagnostics.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.GetMessage()).ToList();
    }

    /// <summary>The messages of the analyzer's diagnostics for a body run with a player p and a unit u, in source order.</summary>
    public static List<string> Messages(string body, string members = "")
    {
        return Analyze(Wrap(body, members)).Diagnostics.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.GetMessage()).ToList();
    }

    /// <summary>The messages of the analyzer's diagnostics for a whole file, in source order.</summary>
    public static List<string> MessagesOfFile(string source)
    {
        return Analyze(source).Diagnostics.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.GetMessage()).ToList();
    }

    /// <summary>
    /// The analyzer's diagnostics for a whole file that does not compile, in source order, each as "id: the code it points at";
    /// its compiler errors are left to the caller.
    /// </summary>
    public static List<string> CheckBrokenFile(string source)
    {
        return Found(Analyze(source, broken: true));
    }

    /// <summary>The messages of the analyzer's diagnostics for a whole file that does not compile, in source order.</summary>
    public static List<string> MessagesOfBrokenFile(string source)
    {
        return Analyze(source, broken: true).Diagnostics.OrderBy(d => d.Location.SourceSpan.Start).Select(d => d.GetMessage()).ToList();
    }

    private static List<string> Found((SyntaxTree Tree, ImmutableArray<Diagnostic> Diagnostics) analyzed)
    {
        var (tree, diagnostics) = analyzed;
        return diagnostics
            .OrderBy(d => d.Location.SourceSpan.Start)
            .Select(d => d.Id + ": " + tree.GetText().ToString(d.Location.SourceSpan))
            .ToList();
    }

    /// <summary>The message of the only diagnostic for a body and members.</summary>
    public static string Message(string body, string members = "", string library = "")
    {
        return Assert.Single(Analyze(Wrap(body, members), library: library).Diagnostics).GetMessage();
    }

    private static string Wrap(string body, string members)
    {
        return $$"""
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using Moonwell;

            namespace Map
            {
                public static class Code
                {
                    public static void Run(Player p, unit u)
                    {
            {{body}}
                    }

            {{members}}
                }
            }
            """;
    }

    /// <summary>Compiles a whole file and loads it, to run the map code on .NET as the build does.</summary>
    public static System.Reflection.Assembly Load(string source)
    {
        // A context of its own, as a probe compiled under this assembly's name (AssemblyNameOf) may not load beside the tests' own.
        using var stream = new MemoryStream(Built(source));
        return new System.Runtime.Loader.AssemblyLoadContext(null, isCollectible: false).LoadFromStream(stream);
    }

    // A whole file as its built assembly; a library given so has its attributes read from metadata.
    private static byte[] Built(string source)
    {
        var (_, compilation) = Compile(source);
        using var stream = new MemoryStream();
        var emitted = compilation.Emit(stream);
        Assert.True(emitted.Success, string.Join("\n", emitted.Diagnostics));
        return stream.ToArray();
    }

    // A map class that turns OrderedDictionaries off, which the compilations of these tests hold unless a test names its own map class: the rule for a Dictionary is the one of an unordered one, as it was before 0.67.0.
    private const string UnorderedMap = "namespace MapCodeSettings { public sealed class Unordered : global::Moonwell.Map { public Unordered() { OrderedDictionaries = false; } } }";

    private static SyntaxTree[] WithSettings(SyntaxTree tree, IReadOnlyList<MetadataReference> references) => WithSettings(new[] { tree }, references);

    private static SyntaxTree[] WithSettings(IReadOnlyList<SyntaxTree> trees, IReadOnlyList<MetadataReference> references)
    {
        return references.Any(r => r.Display != null && r.Display.EndsWith("Moonwell.dll", StringComparison.Ordinal)) && !trees.Any(t => t.ToString().Contains("OrderedDictionaries") || t.ToString().Contains("namespace Moonwell.Map"))
            ? trees.Append(CSharpSyntaxTree.ParseText(UnorderedMap, new CSharpParseOptions(LanguageVersion.Latest))).ToArray()
            : trees.ToArray();
    }

    // A source that names what Moonwell.Objects keeps internal (the probe kind bases of the field-rule tests, which a generated class's code stands for) is compiled as this assembly, which has InternalsVisibleTo; any other as a map of its own.
    private static string AssemblyNameOf(string source) =>
        source.Contains("new Declared(", StringComparison.Ordinal) ? "Moonwell.Analyzers.Tests" : "Map" + Guid.NewGuid().ToString("N");

    private static (SyntaxTree Tree, CSharpCompilation Compilation) Compile(string source, bool broken = false, string path = "", string library = "")
    {
        var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest), path);
        var references = library.Length == 0 ? References : References.Append(MetadataReference.CreateFromImage(Built(library))).ToList();
        var compilation = CSharpCompilation.Create(AssemblyNameOf(source), WithSettings(tree, references), references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        Assert.True(broken ? errors.Count > 0 : errors.Count == 0, string.Join("\n", errors));
        return (tree, compilation);
    }

    /// <summary>
    /// The ids of every analyzer's diagnostics for a whole file, the id analyzer's among them, in source order, and the
    /// compiler's errors, which are not asserted: for code that may not compile, as a line the guide rejects.
    /// </summary>
    public static (List<string> Ids, List<string> Errors) Diagnose(string source)
    {
        var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(LanguageVersion.Latest), "Map.cs");
        var compilation = CSharpCompilation.Create("Map" + Guid.NewGuid().ToString("N"), WithSettings(tree, References), References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        var errors = compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
        var every = typeof(Rules).Assembly.GetTypes()
            .Where(type => !type.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(type))
            .Select(type => (DiagnosticAnalyzer)Activator.CreateInstance(type)!)
            .ToImmutableArray();
        var ids = compilation.WithAnalyzers(every).GetAnalyzerDiagnosticsAsync().Result
            .OrderBy(d => d.Location.SourceSpan.Start)
            .Select(d => d.Id)
            .ToList();
        return (ids, errors);
    }

    // Every analyzer but the id analyzer, unless the caller names them: the other tests' classes have no ids.
    private static (SyntaxTree Tree, ImmutableArray<Diagnostic> Diagnostics) Analyze(string source, bool broken = false, ImmutableArray<DiagnosticAnalyzer>? analyzers = null, string path = "", string library = "")
    {
        var (tree, compilation) = Compile(source, broken, path, library);
        return (tree, compilation.WithAnalyzers(analyzers ?? Analyzers).GetAnalyzerDiagnosticsAsync().Result);
    }

    private static readonly ImmutableArray<DiagnosticAnalyzer> Analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new SyncAnalyzer(), new LuaAnalyzer(), new NameAnalyzer(), new SyntaxAnalyzer(), new FieldRulesAnalyzer(), new MovedAnalyzer(), new BareDamageAnalyzer(), new DeclaredAnalyzer(), new ReactionAnalyzer(), new ScopeAnalyzer(), new BuildOnlyAnalyzer(), new SpellBuffAnalyzer(), new SaveAnalyzer(), new ItemRemoveAnalyzer(), new FramePartAnalyzer(), new MenuReturnAnalyzer(), new RegistrationAnalyzer(), new BuildTimeAnalyzer());
}
