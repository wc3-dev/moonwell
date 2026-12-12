using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A map pinned to another Moonwell version than the tool's is run by that version when the machine has it, and says how to get it when not (J484).</summary>
    public sealed class PinnedVersionTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "moonwell-pinned-" + Guid.NewGuid().ToString("N"));

        public PinnedVersionTests()
        {
            Directory.CreateDirectory(folder);
        }

        public void Dispose()
        {
            Directory.Delete(folder, true);
        }

        [Fact]
        public void the_version_is_the_one_every_moonwell_package_names()
        {
            Assert.Equal("0.27.0", PinnedVersion.Pinned(Project("0.27.0", "0.27.0")));
            Assert.Null(PinnedVersion.Pinned(Project("0.27.0", "0.28.0")));
            Assert.Null(PinnedVersion.Pinned(Project("$(MoonwellVersion)")));
            Assert.Null(PinnedVersion.Pinned(Path.Combine(folder, "missing.csproj")));
        }

        [Fact]
        public void a_map_pinned_to_the_tools_version_is_built_by_the_tool()
        {
            Assert.Null(PinnedVersion.Find(Project("0.28.0"), "0.28.0", folder));
        }

        [Fact]
        public void a_tool_newer_than_the_packages_notes_it_and_links_the_pinned_versions_guide()
        {
            var note = PinnedVersion.NewerNote(Project("0.35.0"), "0.37.0");

            Assert.Equal("this moonwell is 0.37.0 and the map's Moonwell packages are 0.35.0; the guide on GitHub's main branch may describe members the packages lack; the guide for 0.35.0 is at https://github.com/wc3-dev/moonwell/blob/v0.35.0/docs/guide.md", note);
            Assert.Contains("0.38.0", PinnedVersion.NewerNote(Project("0.9.0"), "0.38.0-rc.1")!);
        }

        [Fact]
        public void a_tool_that_is_not_newer_than_the_packages_has_no_note()
        {
            Assert.Null(PinnedVersion.NewerNote(Project("0.37.0"), "0.37.0"));
            Assert.Null(PinnedVersion.NewerNote(Project("0.38.0"), "0.37.0"));
            Assert.Null(PinnedVersion.NewerNote(Project("$(MoonwellVersion)"), "0.37.0"));
            Assert.Null(PinnedVersion.NewerNote(Path.Combine(folder, "missing.csproj"), "0.37.0"));
        }

        [Fact]
        public void a_manifest_that_lists_the_version_runs_it_through_dotnet()
        {
            var project = Project("0.27.0");
            Directory.CreateDirectory(Path.Combine(folder, ".config"));
            File.WriteAllText(Path.Combine(folder, ".config", "dotnet-tools.json"), "{\"version\":1,\"isRoot\":true,\"tools\":{\"moonwell.cli\":{\"version\":\"0.27.0\",\"commands\":[\"moonwell\"]}}}");

            var target = PinnedVersion.Find(project, "0.28.0", folder)!;

            Assert.Equal("dotnet", target.Program);
            Assert.Equal(new[] { "tool", "run", "moonwell", "--" }, target.Arguments);
        }

        [Fact]
        public void a_side_by_side_install_runs_the_version_from_its_folder()
        {
            var project = Project("0.27.0");
            var installed = Path.Combine(folder, "home", ".moonwell", "0.27.0");
            Directory.CreateDirectory(installed);
            var exe = Path.Combine(installed, OperatingSystem.IsWindows() ? "moonwell.exe" : "moonwell");
            File.WriteAllBytes(exe, Array.Empty<byte>());

            var target = PinnedVersion.Find(project, "0.28.0", Path.Combine(folder, "home"))!;

            Assert.Equal(exe, target.Program);
        }

        [Fact]
        public void with_no_other_version_installed_the_message_names_the_commands_to_run()
        {
            var target = PinnedVersion.Find(Project("0.27.0"), "0.28.0", Path.Combine(folder, "home"))!;

            Assert.Null(target.Program);
            Assert.Contains("dotnet tool install Moonwell.Cli --version 0.27.0 --tool-path", target.Missing);
            Assert.Contains("--local", target.Missing);
            Assert.Contains("this moonwell is 0.28.0", target.Missing);
        }

        [Fact]
        public void a_map_older_than_the_tool_is_pointed_to_the_page_of_what_it_has_to_change()
        {
            var target = PinnedVersion.Find(Project("0.27.0"), "0.28.0", Path.Combine(folder, "home"))!;

            Assert.EndsWith("\nWhat a map has to change between 0.27.0 and 0.28.0: https://github.com/wc3-dev/moonwell/blob/main/docs/breaking.md", target.Missing);
        }

        [Fact]
        public void a_map_newer_than_the_tool_is_not_pointed_to_the_page()
        {
            var target = PinnedVersion.Find(Project("0.29.0"), "0.28.0", Path.Combine(folder, "home"))!;

            Assert.Null(target.Program);
            Assert.Contains("this moonwell is 0.28.0", target.Missing);
            Assert.DoesNotContain("What a map has to change", target.Missing);
        }

        private string Project(params string[] versions)
        {
            var references = string.Concat(versions.Select((version, index) => $"<PackageReference Include=\"{(index == 0 ? "Moonwell" : "Moonwell.Objects")}\" Version=\"{version}\" />"));
            var path = Path.Combine(folder, "Map.csproj");
            File.WriteAllText(path, $"<Project Sdk=\"Microsoft.NET.Sdk\"><ItemGroup>{references}<PackageReference Include=\"Other\" Version=\"9.9.9\" /></ItemGroup></Project>");
            return path;
        }
    }
}
