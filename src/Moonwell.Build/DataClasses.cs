using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Moonwell.Build
{
    /// <summary>
    /// The object classes the CSV and JSON files make from their rows (<see cref="DataWriter"/>): the header of a column of ids, or a JSON file's <c>$class</c>, names the
    /// map's class each row is made from, and each row gets a class of its own on it, with the row's id. The map's code is read
    /// as syntax, before any compile, so a mistake is said in the data file's terms and not as the compiler's error in a generated file.
    /// </summary>
    internal sealed class DataClasses
    {
        /// <summary>The namespace the classes are in, with the file's class after it: <c>Moonwell.DataTypes.Items</c> for <c>Data.Items</c>.</summary>
        public const string Namespace = "Moonwell.DataTypes";

        private readonly MapProject project;
        private readonly StringBuilder text = new StringBuilder();
        private Dictionary<string, List<ClassInCode>>? classes;
        private Dictionary<string, string>? idsInCode;

        public DataClasses(MapProject project)
        {
            this.project = project;
        }

        /// <summary>The classes, as the namespaces that hold them; empty when no file asks for any.</summary>
        public override string ToString()
        {
            return text.ToString();
        }

        /// <summary>The object id as the number <c>Item.Create</c> and the other creating calls take it.</summary>
        public static int TypeIdOf(string id)
        {
            return ObjectLua.FourCC(id);
        }

        /// <summary>
        /// Checks a file's ids and base class, and writes a class for each of its rows when they hold.
        /// </summary>
        /// <param name="file">The name of the file's class, such as <c>Items</c>.</param>
        /// <param name="shown">The file as the build names it.</param>
        /// <param name="mistakes">Where the mistakes go.</param>
        /// <param name="baseText">The class as the header wrote it.</param>
        /// <param name="headerAt">Where the header's cell or the <c>$class</c> key is, as <c>data\items.csv:1:9</c>.</param>
        /// <param name="rows">Each row: its line, the column of its id, the id as written and the name that makes its member of the file's class.</param>
        public void Make(string file, string shown, DataMistakes.InFile mistakes, string baseText, string headerAt, IReadOnlyList<(int Line, int Column, string Id, string Name)> rows)
        {
            var before = mistakes.Count;
            var seen = new Dictionary<string, (int Line, string Name)>(StringComparer.Ordinal);
            var inCode = IdsInCode();
            foreach (var (line, column, id, name) in rows)
            {
                var at = DataMistakes.At(shown, line, column);
                if (id.Length != 4 || !id.All(char.IsAsciiLetterOrDigit))
                {
                    mistakes.Add(line, $"{at}: the id '{id}' of the row {name} is not four characters of letters and digits; an object id is four, such as I001");
                }
                else if (seen.TryGetValue(id, out var first))
                {
                    mistakes.Add(line, $"{at}: the id {id} of the row {name} is also the id of the row {first.Name} on line {first.Line}; each row needs an id of its own");
                }
                else
                {
                    seen[id] = (line, name);
                    if (inCode.TryGetValue(id, out var owner))
                    {
                        mistakes.Add(line, $"{at}: the id {id} of the row {name} is the id of the class {owner} in the map's code ([ObjectId(\"{id}\")]); give the row or the class another id");
                    }
                }
            }

            var simple = baseText.Substring(baseText.LastIndexOf('.') + 1);
            var found = FindBase(baseText);
            if (found.Count == 0)
            {
                mistakes.Add(0, $"{headerAt}: the class {baseText} is not in the map's code; write it, a class of the map's own on a standard object, with a constructor that takes the row: "
                    + $"public abstract class {simple} : Moonwell.Objects.Items.ClawsOfAttack15 {{ protected {simple}(Data.{file}.Row row) {{ ... }} }}");
            }
            else if (found.Any(one => one.Sealed))
            {
                mistakes.Add(0, $"{headerAt}: the class {baseText} is sealed, and a class for each row cannot inherit it; make it abstract");
            }
            else if (!found.Any(one => one.Takes(file)))
            {
                mistakes.Add(0, $"{headerAt}: the class {found[0].FullName} has no constructor that takes the row; add protected {simple}(Data.{file}.Row row) {{ ... }} to it, which sets what the row gives");
            }

            if (mistakes.Count > before)
            {
                return;
            }

            var baseName = "global::" + found[0].FullName;
            text.Append("\nnamespace ").Append(Namespace).Append('.').Append(file).Append("\n{\n");
            var first2 = true;
            foreach (var (_, _, id, name) in rows)
            {
                text.Append(first2 ? string.Empty : "\n");
                first2 = false;
                text.Append("    /// <summary>The object class of the row ").Append(name).Append(" of ").Append(shown).Append(", made from it.</summary>\n");
                text.Append("    [global::Moonwell.Objects.ObjectId(\"").Append(id).Append("\")]\n");
                text.Append("    public sealed class ").Append(name).Append(" : ").Append(baseName).Append('\n');
                text.Append("    {\n");
                text.Append("        /// <summary>Makes the class from its row.</summary>\n");
                text.Append("        public ").Append(name).Append("() : base(global::Moonwell.Data.").Append(file).Append('.').Append(name).Append(")\n");
                text.Append("        {\n        }\n    }\n");
            }

            text.Append("}\n");
        }

        private List<ClassInCode> FindBase(string written)
        {
            Scan();
            var found = new List<ClassInCode>();
            foreach (var (fullName, declared) in classes!)
            {
                if (fullName == written || fullName.EndsWith("." + written, StringComparison.Ordinal))
                {
                    found.AddRange(declared);
                }
            }

            // An exact name is the class when another's name only ends the same.
            var exact = found.Where(one => one.FullName == written).ToList();
            return exact.Count > 0 ? exact : found;
        }

        private Dictionary<string, string> IdsInCode()
        {
            Scan();
            return idsInCode!;
        }

        // Every class of the map's own source, as syntax; the build folder, whose Data.g.cs is the one being written, is left out.
        private void Scan()
        {
            if (classes != null)
            {
                return;
            }

            classes = new Dictionary<string, List<ClassInCode>>(StringComparer.Ordinal);
            idsInCode = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var path in CompiledFiles.Sources(project, project.BuildFolder))
            {
                var tree = CSharpSyntaxTree.ParseText(CompiledFiles.ReadSource(path), CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest));
                foreach (var declared in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>())
                {
                    var fullName = PlacedWriter.FullName(declared).Substring("global::".Length);
                    if (!classes.TryGetValue(fullName, out var list))
                    {
                        classes[fullName] = list = new List<ClassInCode>();
                    }

                    var constructors = declared.Members.OfType<ConstructorDeclarationSyntax>().Where(one => !one.Modifiers.Any(SyntaxKind.StaticKeyword)).ToList();
                    list.Add(new ClassInCode(
                        fullName,
                        declared.Modifiers.Any(SyntaxKind.SealedKeyword),
                        constructors.Where(one => one.ParameterList.Parameters.Count == 1 && one.ParameterList.Parameters[0].Type != null)
                            .Select(one => one.ParameterList.Parameters[0].Type!.ToString().Replace("global::", string.Empty, StringComparison.Ordinal).Replace(" ", string.Empty, StringComparison.Ordinal))
                            .ToList()));
                    if (PlacedWriter.IdOf(declared) is { } id)
                    {
                        idsInCode.TryAdd(id, fullName);
                    }
                }
            }
        }

        private sealed record ClassInCode(string FullName, bool Sealed, List<string> OneParameter)
        {
            // A constructor with one parameter of the file's Row: Row, Items.Row or Data.Items.Row.
            public bool Takes(string file)
            {
                return OneParameter.Any(type => type == "Row" || type.EndsWith("." + file + ".Row", StringComparison.Ordinal) || type == file + ".Row");
            }
        }
    }
}
