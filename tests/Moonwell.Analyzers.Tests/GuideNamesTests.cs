using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The guide names members of Moonwell's types in its code spans and C# blocks (<c>Unit.Create</c>, <c>Stats.Player</c>).
/// A name of the form <c>Type.Member</c>, where Type is the simple name of a public type of Moonwell or one of its
/// packages, must be a public member of that type, inherited or an extension method of the packages included. The
/// check leaves out: docs/breaking.md and the rest of the docs (they name removed members by design), a left side in
/// lower case other than the variables of <see cref="Variables"/>, a left side after a dot (<c>Moonwell.Unit.X</c> is
/// not read), a type a block declares itself, and the entries of <see cref="Reviewed"/>.
/// </summary>
public class GuideNamesTests
{
    private readonly Xunit.Abstractions.ITestOutputHelper _output;

    public GuideNamesTests(Xunit.Abstractions.ITestOutputHelper output)
    {
        _output = output;
    }

    /// <summary>
    /// The guide's steady names that are not a type's, and the type each one holds. A plain key is a variable name
    /// the guide uses for one type everywhere (<c>hero</c> is a Hero, <c>player</c> a Player; <c>unit</c>, <c>item</c>
    /// and <c>cast</c> are not here: the guide's examples also name an object's fields, a light model and a cast bar so); a key "file|Name" is a
    /// member of the one chapter that the guide names as if it were a type (a build step's <c>Map</c> is a MapReader).
    /// </summary>
    internal static readonly Dictionary<string, string> Variables = new()
    {
        ["hero"] = "Hero",
        ["player"] = "Player",
        ["docs/guide/build-time.md|Map"] = "MapReader",
        ["docs/guide/settings.md|Map"] = "MapReader",
    };

    /// <summary>A name the guide may keep though the type has no such member, with why; each is "chapter file: Type.Member".</summary>
    internal static readonly (string Key, string Reason)[] Reviewed =
    {
        ("docs/guide/build.md: Map.Pages", "A path in the leak report's text (\"Map.Pages 300\"), a table of the map's own code, not a Moonwell member."),
        ("docs/guide/components.md: Ticks.Command", "The label a failing command is reported under, a string of the runtime, not a member."),
        ("docs/guide/objects.md: Abilities.Add", "Inside an object class, Abilities is the object's own list (Default.Abilities), not the race's group of ability classes."),
        ("docs/guide/simulation.md: Damage.At", "In a spell template, Damage is the template's number read at a level, not the Damage event class."),
        ("docs/guide/settings.md: MapScenery.ApplyCustomLight", "Names the build's internal method that stops, for a reader who sees it in the build's error; not for a map to call."),
        ("docs/guide/settings.md: BuildHuman.Art", "BuildHuman here is the build's command button of that name (Commands), not the ability class."),
        ("docs/guide/terrain.md: Terrain.Pathing", "A sentence that says there is no such member (\"It is not Terrain.Pathing\")."),
    };

    private static readonly Regex Token = new(@"(?<![\w.@/\\-])([A-Za-z][A-Za-z0-9]*)\.([A-Za-z_]\w*)", RegexOptions.Compiled);

    private static readonly Regex Skipped = new("//[^\n]*|\"(?:[^\"\\\\\n]|\\\\.)*\"|'(?:[^'\\\\\n]|\\\\.)'", RegexOptions.Compiled);

    private static readonly Regex Span = new(@"`((?:[^`\n]|\n(?!\s*\n))+)`", RegexOptions.Compiled);

    private static readonly Regex Declares = new(@"\b(?:class|struct|enum|record|interface)\s+(\w+)", RegexOptions.Compiled);

    // A name that ends a file's name is not a member.
    private static readonly HashSet<string> FileEndings = new() { "cs", "md", "csproj", "json", "xml", "lua", "props", "txt", "slnx", "yml", "j", "w3x", "w3m", "slk", "exe", "dll", "toml", "mdx", "mdl", "blp", "dds", "tga", "wav", "mp3" };

    /// <summary>The public members of Moonwell's types by the types' simple names, read by reflection.</summary>
    internal sealed class NameIndex
    {
        private readonly Dictionary<string, HashSet<string>> _members;

        public NameIndex(Dictionary<string, HashSet<string>> members)
        {
            _members = members;
        }

        public bool IsType(string name) => _members.ContainsKey(name);

        public bool Has(string type, string member) => _members[type].Contains(member);

        public static NameIndex Read()
        {
            var assemblies = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => Path.GetFileNameWithoutExtension(path) is var name && (name == "Moonwell" || name.StartsWith("Moonwell.", StringComparison.Ordinal)) && !name.EndsWith(".Tests", StringComparison.Ordinal))
                .Select(Assembly.LoadFrom)
                .ToList();
            var types = assemblies.SelectMany(a => { try { return a.GetTypes(); } catch (ReflectionTypeLoadException e) { return e.Types.OfType<Type>().ToArray(); } })
                .Where(t => t.IsVisible)
                .ToList();

            // The extension methods by the simple name of what they extend; a generic parameter extends every type.
            var everyType = new HashSet<string>();
            var extensions = new Dictionary<string, HashSet<string>>();
            foreach (var type in types.Where(t => t.IsAbstract && t.IsSealed))
            {
                foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.IsDefined(typeof(ExtensionAttribute), false)))
                {
                    var extended = method.GetParameters()[0].ParameterType;
                    while (extended.HasElementType)
                    {
                        extended = extended.GetElementType()!;
                    }

                    if (extended.IsGenericParameter)
                    {
                        everyType.Add(method.Name);
                    }
                    else
                    {
                        var name = Simple(extended);
                        if (!extensions.TryGetValue(name, out var set))
                        {
                            extensions[name] = set = new HashSet<string>();
                        }

                        set.Add(method.Name);
                    }
                }
            }

            var members = new Dictionary<string, HashSet<string>>();
            foreach (var type in types.Where(t => !char.IsLower(t.Name[0]) && !t.Name.StartsWith('<')))
            {
                var name = Simple(type);
                if (!members.TryGetValue(name, out var set))
                {
                    members[name] = set = new HashSet<string>(everyType);
                }

                var chain = new List<Type> { type };
                chain.AddRange(type.GetInterfaces());
                for (var b = type.BaseType; b != null; b = b.BaseType)
                {
                    chain.Add(b);
                }

                foreach (var t in chain)
                {
                    foreach (var member in t.GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly))
                    {
                        set.Add(member.Name);
                    }

                    // An object class's fields are on its nested Fields class, which the guide names on the class itself (Inferno.InfernalDuration).
                    if (t.GetNestedType("Fields", BindingFlags.Public) is { } fields)
                    {
                        for (var f = fields; f != null; f = f.BaseType)
                        {
                            set.UnionWith(f.GetMembers(BindingFlags.Public | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly).Select(m => m.Name));
                        }
                    }

                    if (extensions.TryGetValue(Simple(t), out var ext))
                    {
                        set.UnionWith(ext);
                    }
                }

                if (type.IsInterface)
                {
                    foreach (var member in typeof(object).GetMembers(BindingFlags.Public | BindingFlags.Instance))
                    {
                        set.Add(member.Name);
                    }
                }
            }

            return new NameIndex(members);
        }

        private static string Simple(Type type)
        {
            var name = type.Name;
            var tick = name.IndexOf('`');
            return tick < 0 ? name : name.Substring(0, tick);
        }
    }

    /// <summary>
    /// The names of the files' code spans and C# blocks that are not members of the type they name, each as
    /// "file:line: Type.Member (what to do)", and how many names were looked at. A file is its name and its text.
    /// </summary>
    internal static List<string> Check(IEnumerable<(string File, string Text)> files, NameIndex index, IReadOnlyDictionary<string, string> variables,
        IEnumerable<(string Key, string Reason)> reviewed, out int looked)
    {
        var found = new List<string>();
        var count = 0;
        var keep = reviewed.Select(r => r.Key).ToHashSet();
        foreach (var (file, text) in files)
        {
            var before = found.Count;
            var lines = text.Replace("\r\n", "\n").Split('\n');
            var prose = new List<string>();
            var block = new List<(int Line, string Text)>();
            var inCode = false;
            var csharp = false;
            for (var i = 0; i < lines.Length; i++)
            {
                if (lines[i].TrimStart().StartsWith("```", StringComparison.Ordinal))
                {
                    if (inCode && csharp)
                    {
                        Names(file, block, true, index, variables, keep, found, ref count);
                        block.Clear();
                    }

                    inCode = !inCode;
                    csharp = inCode && lines[i].TrimStart().StartsWith("```csharp", StringComparison.Ordinal);
                    prose.Add("");
                }
                else if (inCode)
                {
                    block.Add((i + 1, lines[i]));
                    prose.Add("");
                }
                else
                {
                    prose.Add(lines[i]);
                }
            }

            var all = string.Join("\n", prose);
            foreach (Match span in Span.Matches(all))
            {
                var line = all.Substring(0, span.Index).Count(c => c == '\n') + 1;
                Names(file, new[] { (line, span.Groups[1].Value) }, false, index, variables, keep, found, ref count);
            }

            // The blocks' names were found before the spans': put the file's in line order.
            var ofFile = found.Skip(before).OrderBy(f => int.Parse(f.Split(':')[1])).ToList();
            found.RemoveRange(before, found.Count - before);
            found.AddRange(ofFile);
        }

        looked = count;
        return found;
    }

    private static void Names(string file, IEnumerable<(int Line, string Text)> lines, bool isBlock, NameIndex index, IReadOnlyDictionary<string, string> variables,
        HashSet<string> keep, List<string> found, ref int count)
    {
        var own = isBlock ? lines.SelectMany(l => Declares.Matches(l.Text).Select(m => m.Groups[1].Value)).ToHashSet() : new HashSet<string>();
        foreach (var (number, raw) in lines)
        {
            var text = isBlock ? Skipped.Replace(raw, "") : raw;
            foreach (Match match in Token.Matches(text))
            {
                var left = match.Groups[1].Value;
                var member = match.Groups[2].Value;
                if (variables.TryGetValue(file + "|" + left, out var mapped) || variables.TryGetValue(left, out mapped))
                {
                    left = mapped;
                }

                // A single capital letter after the dot stands for any name (Natives.X).
                if (!index.IsType(left) || own.Contains(left) || FileEndings.Contains(member) || (member.Length == 1 && char.IsUpper(member[0])))
                {
                    continue;
                }

                count++;
                if (!index.Has(left, member) && !keep.Contains(file + ": " + left + "." + member))
                {
                    found.Add(file + ":" + number + ": " + left + "." + member + (isBlock ? " in a C# block" : " in a code span")
                        + ": " + left + " has no public member " + member + "; correct the guide, or add \"" + file + ": " + left + "." + member
                        + "\" to GuideNamesTests.Reviewed with the reason it stays");
                }
            }
        }
    }

    private static List<(string File, string Text)> GuideFiles()
    {
        var root = Guide.RepositoryRoot();
        return new[] { Path.Combine(root, "docs", "guide.md") }
            .Concat(Directory.GetFiles(Path.Combine(root, "docs", "guide"), "*.md").OrderBy(f => f, StringComparer.Ordinal))
            .Select(f => (Path.GetRelativePath(root, f).Replace('\\', '/'), File.ReadAllText(f)))
            .ToList();
    }

    [Fact]
    public void Every_Type_Member_name_of_the_guide_is_a_public_member()
    {
        var found = Check(GuideFiles(), NameIndex.Read(), Variables, Reviewed, out var looked);

        _output.WriteLine("Looked at " + looked + " Type.Member names of the guide.");
        Assert.True(looked > 300, "Only " + looked + " names were looked at; the reading of the guide is broken.");
        Assert.True(found.Count == 0, found.Count + " names of the guide are not members:\n" + string.Join("\n", found));
    }

    [Fact]
    public void The_reviewed_list_stays_short_and_each_entry_has_its_reason()
    {
        Assert.True(Reviewed.Length <= 30, "The reviewed list is past a few dozen entries; narrow the rule instead.");
        Assert.All(Reviewed, r => Assert.True(r.Reason.Length > 10, r.Key));
    }

    [Fact]
    public void The_check_passes_a_member_and_fails_a_wrong_one()
    {
        var index = new NameIndex(new Dictionary<string, HashSet<string>>
        {
            ["Unit"] = new() { "Create", "Owner", "ToString" },
            ["Item"] = new() { "Name" },
        });
        var guide = "# G\n\nCall `Unit.Create(1)` and read `Unit.Owner`.\nThe old `Unit.Spawn` is gone, `unit.Foo` and `Other.Thing` and `Unit.cs` are not read.\n\n"
            + "```csharp\nvar a = Unit.Create(2); // Unit.Comment\nvar b = \"Unit.Text\";\nUnit.Missing(a);\nclass Item { }\nvar c = Item.Anything;\n```\n"
            + "```\nUnit.InPlainBlock\n```\n";

        var found = Check(new[] { ("g.md", guide) }, index, new Dictionary<string, string> { ["me"] = "Item" }, Array.Empty<(string, string)>(), out var looked);

        Assert.Equal(new[] { "g.md:4: Unit.Spawn", "g.md:9: Unit.Missing" }, found.Select(f => f.Substring(0, f.IndexOf(" in a", StringComparison.Ordinal))).ToArray());
        Assert.Contains("add \"g.md: Unit.Spawn\" to GuideNamesTests.Reviewed", found[0]);
        Assert.Equal(5, looked);

        var again = Check(new[] { ("g.md", guide) }, index, new Dictionary<string, string>(), new[] { ("g.md: Unit.Spawn", "kept on purpose"), ("g.md: Unit.Missing", "kept on purpose") }, out _);
        Assert.Empty(again);

        var viaVariable = Check(new[] { ("g.md", "`me.Name` and `me.Gone`") }, index, new Dictionary<string, string> { ["me"] = "Item" }, Array.Empty<(string, string)>(), out _);
        Assert.Single(viaVariable);
        Assert.Contains("Item.Gone", viaVariable[0]);
    }
}
