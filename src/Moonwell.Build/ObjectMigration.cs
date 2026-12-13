using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Moonwell.Build
{
    /// <summary>
    /// <c>moonwell migrate objects</c>: the C# of a map project rewritten from the shape 0.42.0 declared object classes in, where a
    /// class's constructor set its fields as members of itself (<c>MaxLife = MaxLife + 200;</c>), to the shape of 0.43.0, where a member of
    /// a unit is always the live value and the declared values are on <c>Default</c> (<c>Default.MaxLife = Default.MaxLife + 200;</c>).
    /// The rewrite works on the syntax and the meaning of the code (Roslyn) and puts text in, or swaps a token, and touches nothing else:
    /// each file keeps its line endings, its encoding and its comments. It finds a field by the name, in the <c>Fields</c> class the
    /// class's standard base carries, not by what the name binds to, since the project this runs on has taken the 0.43.0 packages
    /// already, where a bare <c>GoldCost</c> binds to nothing; a project still on 0.42.0 binds the old members, and the same names are
    /// read from the standard classes' properties.
    /// </summary>
    public static partial class ObjectMigration
    {
        // The names a unit, a hero, an item and a destructable have as live members as well as declared fields: outside a constructor
        // they stay as they are, the live value.
        private static readonly string[] UnitLive = { "MaxLife", "MaxMana", "Mana", "Level", "Scale", "FlyHeight", "Name", "Icon" };

        private static readonly string[] HeroLive = { "Strength", "Agility", "Intelligence" };

        private static readonly string[] ItemLive = { "Charges", "Name" };

        private static readonly string[] DestructableLive = { "MaxLife", "Name" };

        private static readonly HashSet<string> Live = new(UnitLive.Concat(HeroLive).Concat(ItemLive).Concat(DestructableLive), StringComparer.Ordinal);

        // What a list of a field is changed with, and what a class has of its own beside its fields.
        private static readonly HashSet<string> Mutators = new(StringComparer.Ordinal) { "Add", "Remove", "Replace", "Set", "Clear", "Insert", "Put" };

        private static readonly HashSet<string> NotFields = new(StringComparer.Ordinal) { "Default", "Fields", "Store", "Owner", "TypeId", "Components", "Handle" };

        /// <summary>One rewrite: where it is, what kind it is, and the text before and after it.</summary>
        /// <param name="File">The file's path as the caller gave it.</param>
        /// <param name="Line">The line the text starts on, from 1.</param>
        /// <param name="Kind">The kind of rewrite, for the summary.</param>
        /// <param name="Old">The code as it was.</param>
        /// <param name="New">The code as it becomes.</param>
        public sealed record Change(string File, int Line, string Kind, string Old, string New);

        /// <summary>A place the command leaves alone, with what to do there by hand.</summary>
        /// <param name="File">The file's path.</param>
        /// <param name="Line">The line, from 1.</param>
        /// <param name="What">What the place is and what to do.</param>
        public sealed record Left(string File, int Line, string What);

        /// <summary>A source file to migrate.</summary>
        /// <param name="Path">The file's path, as it is reported.</param>
        /// <param name="Text">The file's text, without a byte order mark.</param>
        /// <param name="Editable">False for a file that is read for what it declares and never rewritten.</param>
        public sealed record Source(string Path, string Text, bool Editable = true);

        /// <summary>What a migration did, or would do.</summary>
        public sealed class Outcome
        {
            internal Outcome(IReadOnlyList<Change> changes, IReadOnlyList<Left> left, IReadOnlyList<Left> unreadable, IReadOnlyDictionary<string, string> texts)
            {
                Changes = changes;
                LeftForHand = left;
                Unreadable = unreadable;
                Texts = texts;
            }

            /// <summary>The rewrites, in file and source order.</summary>
            public IReadOnlyList<Change> Changes { get; }

            /// <summary>The places left for the hand.</summary>
            public IReadOnlyList<Left> LeftForHand { get; }

            /// <summary>The files that do not parse cleanly, which were not touched.</summary>
            public IReadOnlyList<Left> Unreadable { get; }

            /// <summary>The new text of each file that changes, by path.</summary>
            public IReadOnlyDictionary<string, string> Texts { get; }

            /// <summary>The number of rewrites of each kind, in the order the kinds first came.</summary>
            public IReadOnlyList<(string Kind, int Count)> ByKind => Changes.GroupBy(change => change.Kind).Select(group => (group.Key, group.Count())).ToList();
        }

        /// <summary>
        /// Rewrites sources to the shape of 0.43.0.
        /// </summary>
        /// <param name="sources">The project's C# files.</param>
        /// <param name="references">What the project references: .NET and the Moonwell packages.</param>
        /// <param name="symbols">The preprocessor symbols the project compiles with.</param>
        /// <returns>The rewrites, the places left for the hand and each changed file's new text.</returns>
        /// <exception cref="BuildException">The references have no <c>Moonwell.Objects</c>.</exception>
        public static Outcome Migrate(IReadOnlyList<Source> sources, IReadOnlyList<MetadataReference> references, IReadOnlyList<string> symbols)
        {
            var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: symbols);
            var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, options, source.Path)).ToList();
            var compilation = CSharpCompilation.Create(
                "Moonwell.Migration",
                trees,
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
            if (compilation.SourceModule.ReferencedAssemblySymbols.All(assembly => assembly.Name != "Moonwell.Objects"))
            {
                throw new BuildException("the project does not reference Moonwell.Objects, so it declares no object classes to migrate");
            }

            var unreadable = new List<Left>();
            var editable = new HashSet<SyntaxTree>();
            for (var i = 0; i < trees.Count; i++)
            {
                var broken = trees[i].GetDiagnostics().FirstOrDefault(d => d.Severity == DiagnosticSeverity.Error);
                if (broken != null)
                {
                    unreadable.Add(new Left(sources[i].Path, broken.Location.GetLineSpan().StartLinePosition.Line + 1, "does not parse cleanly (" + broken.GetMessage() + "), so it is not touched"));
                }
                else if (sources[i].Editable)
                {
                    editable.Add(trees[i]);
                }
            }

            return new Pass(compilation, editable, unreadable).Run(sources);
        }
    }
}
