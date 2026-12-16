using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Moonwell's projects that a fixture map references, built once for the test run, as Debug and as Release, before the first
    /// fixture's build. A fixture's own dotnet build then takes what they built and builds none of them, as a map takes the
    /// installed packages (Fixtures\Directory.Build.targets, on MoonwellBuiltSource): it writes nothing under src, so fixtures
    /// build side by side. Every collection whose tests build a fixture takes this as a collection fixture.
    /// </summary>
    public sealed class BuiltMoonwell
    {
        /// <summary>The projects under src a map may reference, and the analyzer the fixtures add.</summary>
        private static readonly string[] Projects =
        {
            "Moonwell.Natives", "Moonwell", "Moonwell.Objects", "Moonwell.Damage", "Moonwell.Stats", "Moonwell.Maths", "Moonwell.Interactions",
            "Moonwell.Terrain", "Moonwell.Pathing", "Moonwell.Procgen", "Moonwell.AI", "Moonwell.AI.Combat", "Moonwell.Physics", "Moonwell.Areas",
            "Moonwell.Input", "Moonwell.Frames", "Moonwell.Kit", "Moonwell.Spells", "Moonwell.Melee", "Moonwell.Json", "Moonwell.Simulation", "Moonwell.Analyzers",
        };

        private static readonly Lazy<bool> Built = new Lazy<bool>(() => Build("Debug", "Release"));

        /// <summary>Builds the projects the first time a collection asks; a build that failed fails every collection that asks.</summary>
        public BuiltMoonwell()
        {
            _ = Built.Value;
        }

        /// <summary>Has the fixtures' builds take the projects as built (MSBuild reads the environment as properties).</summary>
        [ModuleInitializer]
        internal static void TakeBuilt()
        {
            Environment.SetEnvironmentVariable("MoonwellBuiltSource", "true");
        }

        /// <summary>
        /// Builds the projects again as Release, with their own version: the packing (<see cref="PackedMoonwell"/>) rebuilt them
        /// with the packages' test version, and a fixture's Release build after it would take that.
        /// </summary>
        internal static void RebuildRelease()
        {
            Build("Release");
        }

        // One dotnet build of a solution filter naming the projects for each configuration, so MSBuild starts once for each.
        // It leaves no MSBuild node running; it compiles on the run's own compiler server (CompilerServer).
        private static bool Build(params string[] configurations)
        {
            var repository = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", "..", ".."));
            var root = Path.Combine(Path.GetTempPath(), "moonwell-built-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var filter = Path.Combine(root, "built.slnf");
                var projects = Projects.Select(name => Path.Combine("src", name, name + ".csproj"));
                File.WriteAllText(filter, JsonSerializer.Serialize(new { solution = new { path = Path.Combine(repository, "Moonwell.slnx"), projects } }));
                foreach (var configuration in configurations)
                {
                    PackedMoonwell.Dotnet(repository, "build", filter, "-c", configuration, "-nologo", "-nodeReuse:false");
                }
            }
            finally
            {
                TestFolders.Delete(root);
            }

            return true;
        }
    }
}
