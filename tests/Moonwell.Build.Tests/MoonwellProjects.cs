using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Moonwell.Build.Tests
{
    /// <summary>What the repository itself says of its packages, so a list of them in a test need not be kept by hand.</summary>
    public static class MoonwellProjects
    {
        /// <summary>
        /// Packable projects of Moonwell.slnx that are not libraries compiled to Lua, and so ship no XML docs beside a library of the
        /// package's kind (a map's Lua is built from the others). A packable project in neither this list nor MoonwellLuaProjects
        /// fails <c>PackageTests.every_packable_project_is_a_checked_package_or_named_as_none</c>.
        /// </summary>
        public static readonly IReadOnlyList<string> NotLuaPackages = new[]
        {
            "Moonwell.BuildTime", // runs on .NET inside the build; packed, but its docs are not a check of the packages a map's Lua carries
            "Moonwell.Cli", // a dotnet tool, no library
            "Moonwell.GameData", // reads the game's tables on .NET; packed to nuget, not into the test feed
            "Moonwell.MapFiles", // the same
            "Moonwell.Templates", // the template package, no library
        };

        /// <summary>The repository's folder: the one above the tests that holds Moonwell.slnx.</summary>
        public static string Repository()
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

        /// <summary>The projects Directory.Build.props compiles to Lua but the cases (Moonwell.Testing): each a library packed with its XML docs beside it.</summary>
        public static IReadOnlyList<string> LuaPackages()
        {
            var props = XDocument.Load(Path.Combine(Repository(), "Directory.Build.props"));
            var list = Regex.Replace(props.Descendants("MoonwellLuaProjects").First().Value, @"\s+", string.Empty);
            return list.Split(';', StringSplitOptions.RemoveEmptyEntries).Where(name => name != "Moonwell.Testing").ToList();
        }

        /// <summary>The names of the projects of Moonwell.slnx whose project file does not say <c>IsPackable</c> is false (the default is true; Directory.Build.props sets none).</summary>
        public static IReadOnlyList<string> Packable()
        {
            var root = Repository();
            return XDocument.Load(Path.Combine(root, "Moonwell.slnx")).Descendants("Project")
                .Select(project => project.Attribute("Path")!.Value)
                .Where(path => path.EndsWith(".csproj", StringComparison.Ordinal))
                .Where(path => !string.Equals(XDocument.Load(Path.Combine(root, path)).Descendants("IsPackable").FirstOrDefault()?.Value.Trim(), "false", StringComparison.OrdinalIgnoreCase))
                .Select(path => Path.GetFileNameWithoutExtension(path))
                .ToList();
        }

        /// <summary>The Lua packages as theory data.</summary>
        public static IEnumerable<object[]> LuaPackageData()
        {
            return LuaPackages().Select(name => new object[] { name });
        }
    }
}
