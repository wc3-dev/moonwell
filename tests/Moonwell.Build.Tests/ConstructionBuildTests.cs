using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A map whose code reads whether a unit is under construction listens for constructions from the start, so its first building reads true; one that doesn't is not made to.</summary>
    [Collection("Builds 2")]
    public sealed class ConstructionBuildTests : IDisposable
    {
        private readonly SampleBuilds builds;
        private readonly TestFolders folders;

        public ConstructionBuildTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void map_reading_construction_listens()
        {
            var project = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(project, "Builders.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Builders : GameComponent\n    {\n        public bool Building(Unit unit)\n        {\n            return unit.IsUnderConstruction;\n        }\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            Assert.Contains("global::Moonwell.Runtime.ListenForConstruction();", File.ReadAllText(Path.Combine(project, "build", "generated", "MapMain.g.cs")));
        }

        [Fact]
        public void map_not_reading_construction_does_not_listen()
        {
            Assert.Equal(0, builds.Development.ExitCode);
            Assert.DoesNotContain("ListenForConstruction", File.ReadAllText(Path.Combine(builds.Development.BuildFolder, "generated", "MapMain.g.cs")));
        }
    }
}
