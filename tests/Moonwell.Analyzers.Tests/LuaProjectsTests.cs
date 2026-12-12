using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The list of projects Directory.Build.props holds to C# 13 and no implicit usings, because CSharp.lua compiles them. A
/// project left off it builds with C# 14 and implicit usings, and the fault shows only when the map's Lua lacks a name, so
/// the list is read here against what the projects themselves say reaches a map: the source a package ships beside its
/// library (the contentFiles of its project, which is what CSharp.lua compiles of a package a map references), and what
/// tests/Moonwell.Testing, the project Moonwell.Lua.Tests compiles to Lua, references, however far down.
/// </summary>
public class LuaProjectsTests
{
    private static readonly Regex Spaces = new(@"\s+");

    [Fact]
    public void the_projects_compiled_to_lua_are_the_ones_directory_build_props_lists()
    {
        var root = Repository();
        var listed = Listed(root);
        var reaches = ReachesALuaMap(root);

        var left = reaches.Except(listed, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToList();
        var extra = listed.Except(reaches, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToList();

        Assert.True(left.Count == 0, "compiled to Lua, so add to MoonwellLuaProjects in Directory.Build.props (it is built with C# 14 and implicit usings now): " + string.Join(", ", left));
        Assert.True(extra.Count == 0, "on MoonwellLuaProjects in Directory.Build.props, but no package ships its source and tests/Moonwell.Testing does not reference it, so take it off or give it a map to reach: " + string.Join(", ", extra));
    }

    [Fact]
    public void every_package_the_template_offers_is_on_the_list()
    {
        var root = Repository();
        var template = File.ReadAllText(Path.Combine(root, "template", "MoonwellMap", "MoonwellMap.csproj"));
        var offered = Regex.Matches(template, "<PackageReference Include=\"(Moonwell\\.[A-Za-z.]+)\"").Select(match => match.Groups[1].Value).ToList();

        Assert.NotEmpty(offered);
        Assert.Empty(offered.Except(Listed(root), StringComparer.Ordinal));
    }

    internal static string Repository()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("no Moonwell.slnx above " + AppContext.BaseDirectory);
    }

    /// <summary>The names MoonwellLuaProjects holds, the first property of that name in Directory.Build.props.</summary>
    internal static HashSet<string> Listed(string root)
    {
        var props = XDocument.Load(Path.Combine(root, "Directory.Build.props"));
        var list = props.Descendants("MoonwellLuaProjects").First().Value;
        return Spaces.Replace(list, string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>The project files by name, under src/ and tests/ (a fixture of the build tests is none of them).</summary>
    private static Dictionary<string, string> Projects(string root)
    {
        return new[] { "src", "tests" }
            .SelectMany(folder => Directory.GetDirectories(Path.Combine(root, folder)))
            .Where(directory => !directory.EndsWith("Fixtures", StringComparison.Ordinal))
            .SelectMany(directory => Directory.GetFiles(directory, "*.csproj", SearchOption.TopDirectoryOnly))
            .ToDictionary(path => Path.GetFileNameWithoutExtension(path), path => path, StringComparer.Ordinal);
    }

    private static HashSet<string> ReachesALuaMap(string root)
    {
        var projects = Projects(root);
        var reaches = new HashSet<string>(StringComparer.Ordinal);

        // A package that ships its source beside its library, as a map that references it compiles.
        foreach (var (name, path) in projects)
        {
            var ships = XDocument.Load(path).Descendants("Content")
                .Any(content => (content.Attribute("PackagePath")?.Value ?? string.Empty).StartsWith("contentFiles/cs/", StringComparison.Ordinal));
            if (ships)
            {
                reaches.Add(name);
            }
        }

        // The project compiled to Lua with the test cases, and every project it references down the chain.
        var walked = new HashSet<string>(StringComparer.Ordinal);
        var waiting = new Queue<string>();
        waiting.Enqueue("Moonwell.Testing");
        while (waiting.TryDequeue(out var name))
        {
            if (!walked.Add(name))
            {
                continue;
            }

            reaches.Add(name);

            Assert.True(projects.TryGetValue(name, out var path), name + " has no project file under src or tests");
            foreach (var reference in XDocument.Load(path!).Descendants("ProjectReference"))
            {
                waiting.Enqueue(Path.GetFileNameWithoutExtension(reference.Attribute("Include")!.Value.Replace('\\', '/')));
            }
        }

        return reaches;
    }
}
