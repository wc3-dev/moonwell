using System.Text;
using Moonwell.Tool;
using War3Net.Build.Extensions;

namespace Moonwell.Build.Tests
{
    /// <summary>A map whose code casts with a dummy gets the dummy type and each spell's order (B13); one that doesn't gets neither.</summary>
    [Collection("Builds 5")]
    public sealed class DummyBuildTests : IDisposable
    {
        private readonly SampleBuilds builds;
        private readonly TestFolders folders;

        public DummyBuildTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void map_that_casts_with_a_dummy_gets_the_dummy_type()
        {
            var project = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(project, "Thunder.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Thunder : GameComponent\n    {\n        public void Strike(Unit from, Unit to)\n        {\n            from.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(to, Game.Instance);\n        }\n    }\n}\n");

            Build(project);

            var registry = File.ReadAllText(Path.Combine(project, "build", "generated", "ObjectRegistry.g.cs"));
            Assert.Contains("global::Moonwell.ObjectTypes.DummyType(global::Moonwell.ObjectTypes.FourCC(\"hMWd\"));", registry);
            Assert.Contains("global::Moonwell.ObjectTypes.CastOrder(global::Moonwell.ObjectTypes.FourCC(\"AHtb\"), \"thunderbolt\", false);", registry);
            Assert.Contains(IdOf(DummyType.Id), NewUnitIds(Path.Combine(project, "build")));
        }

        [Fact]
        public void a_start_for_a_simulation_holds_the_registrations_of_ids_and_strings_and_the_constants_and_changes_no_lua()
        {
            // A map that casts through the dummy, asks what an ability may target and what a barracks trains, with its own experience
            // table and day: a simulation of it starts with what the build worked out, not with none of it.
            var project = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(project, "Thunder.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Thunder : GameComponent\n    {\n        public void Strike(Unit from, Unit to)\n        {\n            from.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(to, Game.Instance);\n        }\n\n        public bool Can(Moonwell.Objects.Human.Abilities.StormBolt bolt, Unit target)\n        {\n            return bolt.CanTarget(target);\n        }\n\n        public int Trained()\n        {\n            return ObjectTypes.TrainsOf(ObjectTypes.FourCC(\"hbar\")).Count;\n        }\n    }\n}\n");
            File.WriteAllText(Path.Combine(project, "assets", "war3mapMisc.txt"), "[Misc]\nMaxHeroLevel=4\nNeedHeroXP=100,300\nNeedHeroXPFormulaA=1.5\nNeedHeroXPFormulaB=10\nNeedHeroXPFormulaC=5\nDawn=5\nDusk=20.5\n");

            Build(project);

            var generated = Path.Combine(project, "build", "generated");
            var start = File.ReadAllText(Path.Combine(generated, "SimulatedStart.g.cs"));
            var registry = File.ReadAllText(Path.Combine(generated, "ObjectRegistry.g.cs"));
            var main = File.ReadAllText(Path.Combine(generated, "MapMain.g.cs"));
            var lua = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));

            // Only for the .NET compile, which a stale copy must always pass: Moonwell's core and no class of the map.
            Assert.Contains("#if !MOONWELL_LUA", start);
            Assert.Contains("namespace Moonwell.Generated", start);
            Assert.Contains("public static class SimulatedStart", start);
            Assert.Contains("public static void InstallConstants()", start);
            Assert.Contains("public static void Register()", start);
            Assert.DoesNotContain("global::Sample", start);
            Assert.DoesNotContain("WatchedBuff", start);
            Assert.DoesNotContain("ListsBuff", start);
            Assert.DoesNotContain("BuffIcon", start);
            Assert.DoesNotContain("PathingBuildings", start);
            Assert.DoesNotContain("PathingUnitTypes", start);

            Assert.Contains("global::Moonwell.Runtime.InstallHeroExperience(new int[] { 0, 100, 300, 495 });", start);
            Assert.Contains("global::Moonwell.Runtime.InstallDay(5f, 20.5f, 24f);", start);
            Assert.Contains("global::Moonwell.ObjectTypes.DummyType(global::Moonwell.ObjectTypes.FourCC(\"hMWd\"));", start);
            Assert.Contains("global::Moonwell.ObjectTypes.CastOrder(global::Moonwell.ObjectTypes.FourCC(\"AHtb\"), \"thunderbolt\", false);", start);
            Assert.Contains("global::Moonwell.ObjectTypes.StandardTargets(", start);
            Assert.Contains("global::Moonwell.ObjectTypes.RegisterTrains(global::Moonwell.ObjectTypes.FourCC(\"hbar\"), ", start);

            // The lines are the registry's and the map's Main's own, not a second derivation, in the registry's order.
            var lines = start.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith("global::", StringComparison.Ordinal)).ToList();
            Assert.All(lines, line => Assert.Contains(line, line.StartsWith("global::Moonwell.Runtime.", StringComparison.Ordinal) ? main : registry));
            var inRegistry = registry.Split('\n').Select(line => line.Trim()).Where(lines.Contains).ToList();
            Assert.Equal(lines.Where(line => line.StartsWith("global::Moonwell.ObjectTypes.", StringComparison.Ordinal)), inRegistry);

            // The registry and the Lua keep what they were, and the file adds nothing to the Lua.
            Assert.Contains("global::Moonwell.ObjectTypes.DummyType(", registry);
            // The class is not compiled into the script (a runtime message may name the file): neither its Lua definition nor its methods.
            Assert.DoesNotContain("Moonwell.Generated.SimulatedStart", lua);
            Assert.DoesNotContain("InstallConstants", lua);
            Build(project);
            Assert.Equal(lua, File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua")));
            Assert.Equal(start, File.ReadAllText(Path.Combine(generated, "SimulatedStart.g.cs")));

            // The second build compiled it into the map's assembly, which Moonwell.Simulation looks into by the class's name.
            var context = new System.Runtime.Loader.AssemblyLoadContext("simulated-start", true);
            try
            {
                using var stream = File.OpenRead(Path.Combine(project, "bin", "Debug", "net10.0", "Sample.dll"));
                var type = context.LoadFromStream(stream).GetType("Moonwell.Generated.SimulatedStart");
                Assert.NotNull(type);
                Assert.NotNull(type!.GetMethod("InstallConstants", Type.EmptyTypes));
                Assert.NotNull(type.GetMethod("Register", Type.EmptyTypes));
            }
            finally
            {
                context.Unload();
            }
        }

        [Fact]
        public void map_that_does_not_cast_gets_no_dummy()
        {
            Assert.Equal(0, builds.Development.ExitCode);
            Assert.DoesNotContain("DummyType(", File.ReadAllText(Path.Combine(builds.Development.BuildFolder, "generated", "ObjectRegistry.g.cs")));
            Assert.DoesNotContain(IdOf(DummyType.Id), NewUnitIds(builds.Development.BuildFolder));
        }

        // The ids of the new units in the staged map's unit file, in a build folder; none when it has no such file.
        private static List<int> NewUnitIds(string buildFolder)
        {
            var path = Path.Combine(buildFolder, "Sample", "war3map.w3u");
            if (!File.Exists(path))
            {
                return new List<int>();
            }

            using var reader = new BinaryReader(File.OpenRead(path), Encoding.UTF8);
            return reader.ReadUnitObjectData().NewUnits.Select(one => one.NewId).ToList();
        }

        private static int IdOf(string text)
        {
            return BitConverter.ToInt32(Encoding.ASCII.GetBytes(text));
        }

        private static void Build(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
        }
    }
}
