using System.Text.RegularExpressions;
using Moonwell.GameData;
using Moonwell.MapFiles;
using Moonwell.Tool;
using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    [Collection("Builds alone")]
    public sealed class CliTests : IDisposable
    {
        private const string Usage =
            "moonwell build         [folder] [--release] [--verbose] [--out <path>] [--check-unused]\n" +
            "moonwell run           [folder] [--release] [--verbose] [--out <path>] [--game <folder>] [--exe <path>] [--graphics <classic|reforged>]\n" +
            "moonwell watch         [folder] [--release] [--verbose] [--out <path>] [--run] [--game <folder>] [--exe <path>] [--graphics <classic|reforged>]\n" +
            "moonwell new           <name> [--namespace <Name>] [--size <width> <height>] [--packages <names|all>] [--melee]\n" +
            "moonwell resize        [folder] <width> <height> [--drop-outside] [--anchor <place>] [--offset <x>,<y>] [--keep-border]\n" +
            "moonwell import        <map> <name>\n" +
            "moonwell import        <map> --terrain [folder] [--doodads [--stock]] [--write]\n" +
            "moonwell migrate       objects [folder] [--write]\n" +
            "moonwell clean         [folder]\n" +
            "moonwell objects       [folder] [--to-map]\n" +
            "moonwell mdx           <model> [--graphics classic|hd|reforged] [--game <folder>]\n" +
            "moonwell game find     <path> [--graphics classic|hd|reforged] [--strict] [--game <folder>]\n" +
            "moonwell game extract  <path> [--out <path>] [--graphics classic|hd|reforged] [--strict] [--game <folder>]\n" +
            "moonwell game scripts  [--out <folder>] [--game <folder>]";

        private readonly SampleBuilds builds;
        private readonly TestFolders folders;
        private readonly List<string> temporaryFiles = new List<string>();

        public CliTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        [Fact]
        public void build_writes_archive()
        {
            Assert.Equal(0, builds.Development.ExitCode);
            Assert.Equal(0, builds.Release.ExitCode);
            Assert.Matches(@"(?m)^✓ Built build\\Sample\.w3x in \d+\.\ds\r?$", builds.Development.Output);
            Assert.Matches(@"(?m)^✓ Built build\\Sample\.w3x in \d+\.\ds\r?$", builds.Release.Output);
            Assert.StartsWith("Sample · development build", builds.Development.Output);
            Assert.StartsWith("Sample · release build", builds.Release.Output);
            Assert.Matches(@"(?m)^  ✓ Compile C#      \d+\.\ds\r?\n(?:      note .*\n)*  ✓ Read objects    \d+\.\ds\r?\n  ✓ Compile to Lua  \d+\.\ds\r?\n  ✓ Pack the map    \d+\.\ds\r?$", builds.Development.Output);
            Assert.DoesNotContain("Build succeeded", builds.Development.Output);
            Assert.DoesNotContain("\u001b", builds.Development.Output, StringComparison.Ordinal);
            Assert.True(File.Exists(builds.Development.Archive));
            Assert.True(File.Exists(builds.Release.Archive));

            var development = ReadScript(builds.Development.Archive);
            var release = ReadScript(builds.Release.Archive);
            Assert.Contains("sample: started (development)", development);
            Assert.DoesNotContain("sample: started (release)", development);
            Assert.Contains("sample: started (release)", release);
            Assert.DoesNotContain("sample: started (development)", release);
        }

        // The packing (PackageTests, in this collection too) rebuilds src's Release assemblies with the packages' test version
        // and builds them again with Moonwell's own when it is done, so the Sample's builds take Moonwell's own version whether
        // they are made before the packing or after it.
        [Fact]
        public void the_samples_builds_take_moonwell_of_its_own_version()
        {
            Assert.Equal(0, builds.Release.ExitCode);
            foreach (var configuration in new[] { "Debug", "Release" })
            {
                var moonwell = Path.Combine(builds.Folder, "bin", configuration, "net10.0", "Moonwell.dll");
                var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(moonwell).ProductVersion ?? string.Empty;
                Assert.Equal(PackageSources.ToolVersion, version.Split('+')[0]);
            }
        }

        [Fact]
        public void build_writes_to_custom_out_path()
        {
            var folder = folders.TemporaryCopyOfSample();
            var customOut = Path.Combine(folder, "out", "CustomPreview.w3x");

            var (exitCode, output, error, _) = Run("build", folder, "--out", customOut);

            Assert.True(exitCode == 0, error + output);
            Assert.True(File.Exists(customOut));
            Assert.False(File.Exists(Path.Combine(folder, "build", "Sample.w3x")));
            Assert.Contains($"✓ Built {customOut}", output);
        }

        [Fact]
        public void build_error_exits_1()
        {
            var (exitCode, _, error, _) = Run("build", TestFolders.Fixture("NoMap"));

            Assert.Equal(1, exitCode);
            Assert.Contains(@"  error    no World Editor map: map.w3x\war3map.w3i is missing", error);
            Assert.EndsWith("✗ Build failed: 1 error", error.TrimEnd());
        }

        [Fact]
        public void a_map_saved_inside_the_map_folder_stops_the_build()
        {
            var folder = folders.TemporaryCopyOfSample();
            Directory.CreateDirectory(Path.Combine(folder, "map", "map.w3x"));
            File.Copy(Path.Combine(folder, "map", "war3map.w3i"), Path.Combine(folder, "map", "map.w3x", "war3map.w3i"));

            var (exitCode, _, error, _) = Run("build", folder);

            Assert.Equal(1, exitCode);
            Assert.Contains(@"  error    map\map.w3x\ holds a second map, saved inside the map's folder; move or delete it", error);
            Assert.False(Directory.Exists(Path.Combine(folder, "build")));
        }

        [Fact]
        public void a_project_with_its_map_in_map_w3x_builds_and_is_named_so()
        {
            var folder = folders.TemporaryCopyOfSample();
            Directory.Move(Path.Combine(folder, "map"), Path.Combine(folder, "map.w3x"));

            var (exitCode, output, error, _) = Run("objects", folder, "--to-map");

            Assert.True(exitCode == 0, error + output);
            Assert.EndsWith(@"✓ Wrote war3map.w3u, war3mapSkin.w3u, Moonwell\hello.txt, war3map.imp into map.w3x\", output.TrimEnd());
            Assert.True(File.Exists(Path.Combine(folder, "map.w3x", "war3map.w3u")));
            Assert.True(File.Exists(Path.Combine(folder, "build", "Sample.w3x")));
        }

        [Fact]
        public void unexpected_error_exits_1()
        {
            var game = Path.Combine(Path.GetTempPath(), "moonwell-game-" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllText(game, string.Empty);
            temporaryFiles.Add(game);
            var output = new StringWriter();
            var error = new StringWriter();

            var exitCode = Cli.Run(
                new[] { "run", folders.TemporaryCopyOfSampleForTheGame(), "--exe", game },
                output,
                error,
                (_, _) => throw new InvalidOperationException("starter failed"));

            Assert.Equal(1, exitCode);
            Assert.StartsWith("error    unexpected error: InvalidOperationException: starter failed", error.ToString());
            Assert.Contains(" at ", error.ToString());
        }

        [Fact]
        public void new_with_melee_makes_the_melee_map_in_the_current_folder()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var here = Directory.GetCurrentDirectory();
            Directory.SetCurrentDirectory(parent);
            try
            {
                var (exitCode, output, error, _) = Run("new", "Cmd", "--melee", "--packages", "Kit");

                Assert.Equal(0, exitCode);
                Assert.Equal(string.Empty, error);
                Assert.Contains("Made ", output);
                Assert.Contains("\n  cd Cmd\n", output.ReplaceLineEndings("\n"));
                Assert.Contains("  moonwell run ", output);
                Assert.Contains("Slots.Open(4)", File.ReadAllText(Path.Combine(parent, "Cmd", "Map.cs")));
                var project = File.ReadAllText(Path.Combine(parent, "Cmd", "Cmd.csproj"));
                Assert.Contains("Include=\"Moonwell.Melee\"", project);
                Assert.Contains("\n    <PackageReference Include=\"Moonwell.Kit\"", project);
            }
            finally
            {
                Directory.SetCurrentDirectory(here);
            }
        }

        [Fact]
        public void locked_archive_is_reported()
        {
            var folder = folders.TemporaryCopyOfSample();
            var archive = Path.Combine(folder, "build", "Sample.w3x");
            Directory.CreateDirectory(Path.GetDirectoryName(archive)!);

            int exitCode;
            string error;
            using (new FileStream(archive, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                (exitCode, _, error, _) = Run("build", folder);
            }

            Assert.Equal(1, exitCode);
            Assert.Contains(@"  error    cannot write build\Sample.w3x", error);
            Assert.Contains("(is the game or World Editor using it?)", error);
        }

        [Fact]
        public async Task a_second_build_of_the_map_waits_for_the_first()
        {
            var folder = folders.TemporaryCopyOfSample();

            var builds = await Task.WhenAll(Task.Run(() => Run("build", folder)), Task.Run(() => Run("build", folder)));

            Assert.All(builds, build => Assert.True(build.ExitCode == 0, build.Error + build.Output));
            Assert.Single(builds, build => build.Output.Contains("note     another build of this map is running; waiting for it to end"));
            Assert.False(File.Exists(Path.Combine(folder, "build", ".lock")));
        }

        [Theory]
        [InlineData("--out needs a path", "build", "--out")]
        [InlineData("--out needs a path", "build", "--out", "--release")]
        [InlineData("--out needs a path", "watch", "--out", "--run")]
        [InlineData("--game needs the game's folder", "run", "--game", "--release")]
        [InlineData("--exe needs the game's exe", "run", "--exe", "--release")]
        [InlineData("--graphics takes classic or reforged (sd, de, 0 and 2 also work; hd is for the game commands and mdx)", "run", "--graphics", "--release")]
        [InlineData("--namespace needs a name", "new", "One", "--namespace", "--size", "128", "128")]
        [InlineData("--size needs a width and a height in tiles, such as --size 128 128", "new", "One", "--size", "--namespace", "X")]
        [InlineData("--packages needs the packages' names, such as --packages AI,Kit, or all", "new", "One", "--packages", "--size", "128", "128")]
        [InlineData("--game needs the game's folder", "game", "find", "x", "--game", "--strict")]
        [InlineData("--out needs a path", "game", "extract", "x", "--out", "--strict")]
        [InlineData("--out needs a path", "game", "scripts", "--out", "--game", "x")]
        [InlineData("--game needs the game's folder", "mdx", "x.mdx", "--game", "--mode")]
        [InlineData("unknown option '--check-unused' for run", "run", "--check-unused")]
        [InlineData("unknown option '--strict' for game scripts", "game", "scripts", "--strict")]
        [InlineData("unknown command 'deploy'", "deploy")]
        [InlineData("unknown option '--fast' for build", "build", "--fast")]
        [InlineData("unexpected argument 'two'", "build", "one", "two")]
        [InlineData("unknown option '--game' for build", "build", "--game", "game.exe")]
        [InlineData("--game needs the game's folder", "run", "--game")]
        [InlineData("--game takes the game's folder, not its exe: write --exe C:\\Games\\Warcraft III.exe", "run", "--game", "C:\\Games\\Warcraft III.exe")]
        [InlineData("--game takes the game's folder, not its exe: write --exe x.exe", "watch", "--run", "--game", "x.exe")]
        [InlineData("--mode is now --graphics: --graphics takes classic or reforged (sd, de, 0 and 2 also work; hd is for the game commands and mdx)", "run", "--mode", "hd")]
        [InlineData("--mode is now --graphics: --graphics takes classic or reforged (sd, de, 0 and 2 also work; hd is for the game commands and mdx)", "watch", "--mode", "classic")]
        [InlineData("--mode is now --graphics: --graphics takes classic, hd or reforged (sd, de, 0 and 2 also work)", "mdx", "x.mdx", "--mode", "sd")]
        [InlineData("--mode is now --graphics: --graphics takes classic, hd or reforged (sd, de, 0 and 2 also work)", "game", "extract", "x", "--mode", "de")]
        [InlineData("new needs a name", "new")]
        [InlineData("unexpected argument 'Two'", "new", "One", "Two")]
        [InlineData("unknown option '--release' for new", "new", "One", "--release")]
        [InlineData("unknown option '--melee' for build", "build", "--melee")]
        [InlineData("unknown option '--melee' for resize", "resize", "128", "128", "--melee")]
        [InlineData("--namespace needs a name", "new", "One", "--namespace")]
        [InlineData("unknown option '--namespace' for build", "build", "--namespace", "X")]
        [InlineData("--size needs a width and a height in tiles, such as --size 128 128", "new", "One", "--size", "128")]
        [InlineData("--size needs a width and a height in tiles, such as --size 128 128", "new", "One", "--size", "wide", "128")]
        [InlineData("resize needs a width and a height in tiles, after the folder when there is one", "resize")]
        [InlineData("resize needs a width and a height in tiles, after the folder when there is one", "resize", "128")]
        [InlineData("resize needs a width and a height in tiles, after the folder when there is one", "resize", "Map", "128")]
        [InlineData("unexpected argument 'x'", "resize", "Map", "128", "128", "x")]
        [InlineData("unknown option '--drop-outside' for new", "new", "One", "--drop-outside")]
        [InlineData("import needs a map and a name", "import")]
        [InlineData("import needs a map and a name", "import", "old.w3x")]
        [InlineData("unexpected argument 'Two'", "import", "old.w3x", "One", "Two")]
        [InlineData("import --terrain needs a map", "import", "--terrain")]
        [InlineData("unexpected argument 'Two'", "import", "old.w3x", "--terrain", "One", "Two")]
        [InlineData("--doodads needs --terrain", "import", "old.w3x", "One", "--doodads")]
        [InlineData("--write needs --terrain", "import", "old.w3x", "One", "--write")]
        [InlineData("unknown option '--terrain' for new", "new", "One", "--terrain")]
        [InlineData("unknown option '--release' for clean", "clean", "--release")]
        [InlineData("migrate needs what to migrate: objects", "migrate")]
        [InlineData("migrate needs what to migrate: objects", "migrate", "terrain")]
        [InlineData("unknown option '--release' for migrate", "migrate", "objects", "--release")]
        [InlineData("unexpected argument 'extra'", "migrate", "objects", "folder", "extra")]
        [InlineData("unknown option '--run' for objects", "objects", "--run")]
        [InlineData("unknown option '--to-map' for build", "build", "--to-map")]
        [InlineData("--game needs --run", "watch", "--game", "folder")]
        [InlineData("--exe needs --run", "watch", "--exe", "game.exe")]
        [InlineData("game needs find, extract or scripts", "game")]
        [InlineData("unexpected argument 'x'", "game", "scripts", "x")]
        [InlineData("unknown option '--mode' for game scripts", "game", "scripts", "--mode", "hd")]
        [InlineData("--out needs a path", "game", "scripts", "--out")]
        [InlineData("--game needs the game's folder", "game", "scripts", "--game")]
        [InlineData("unknown command 'game list'", "game", "list", "x")]
        [InlineData("game find needs a path", "game", "find")]
        [InlineData("unexpected argument 'two'", "game", "find", "one", "two")]
        [InlineData("--graphics takes classic, hd or reforged (sd, de, 0 and 2 also work)", "game", "find", "x", "--graphics", "ultra")]
        [InlineData("--graphics takes classic, hd or reforged (sd, de, 0 and 2 also work)", "mdx", "x.mdx", "--graphics")]
        [InlineData("unknown option '--out' for game find", "game", "find", "x", "--out", "here")]
        [InlineData("--out needs a path", "game", "extract", "x", "--out")]
        [InlineData("--game needs the game's folder", "mdx", "x.mdx", "--game")]
        [InlineData("mdx needs a model", "mdx")]
        public void bad_arguments_say_what_is_wrong_then_the_usage_and_exit_2(string problem, params string[] args)
        {
            var (exitCode, output, error, started) = Run(args);

            Assert.Equal(2, exitCode);
            Assert.Equal(string.Empty, output);
            Assert.Equal($"error    {problem}\n\n{Usage}", error.Trim().ReplaceLineEndings("\n"));
            Assert.Empty(started);
        }

        [Theory]
        [InlineData]
        [InlineData("--help")]
        [InlineData("-h")]
        [InlineData("help")]
        public void no_arguments_or_help_print_the_title_the_version_and_a_line_for_each_command_and_exit_0(params string[] args)
        {
            var (exitCode, output, error, started) = Run(args);

            Assert.Equal(0, exitCode);
            Assert.Equal(string.Empty, error);
            var lines = output.TrimEnd().ReplaceLineEndings("\n").Split('\n');
            Assert.Matches(@"^moonwell \d+\.\d+\.\d+", lines[0]);
            foreach (var command in new[] { "build", "run", "watch", "new", "resize", "import", "migrate", "clean", "objects", "mdx", "game find", "game extract", "game scripts" })
            {
                Assert.Contains(lines, line => line.StartsWith("  " + command + " ", StringComparison.Ordinal));
            }

            Assert.Empty(started);
        }

        [Theory]
        [InlineData("build", "--release", "moonwell build --release")]
        [InlineData("new", "--melee", "moonwell new MyMap")]
        [InlineData("game find", "--strict", "moonwell game find")]
        [InlineData("objects", "--to-map", "moonwell objects")]
        public void a_command_with_help_says_what_it_does_its_options_and_an_example(string command, string option, string example)
        {
            foreach (var args in new[] { command.Split(' ').Append("--help").ToArray(), command.Split(' ').Append("-h").ToArray(), new[] { "help" }.Concat(command.Split(' ')).ToArray() })
            {
                var (exitCode, output, error, started) = Run(args);

                Assert.Equal(0, exitCode);
                Assert.Equal(string.Empty, error);
                Assert.StartsWith("moonwell " + command, output);
                Assert.Contains("Options:", output);
                Assert.Contains("  " + option, output);
                Assert.Contains("Example:", output);
                Assert.Contains("  " + example, output);
                Assert.Empty(started);
            }
        }

        [Fact]
        public void help_of_a_command_that_does_not_exist_is_an_error_with_the_usage()
        {
            var (exitCode, output, error, _) = Run("help", "launch");

            Assert.Equal(2, exitCode);
            Assert.Equal(string.Empty, output);
            Assert.Equal($"error    unknown command 'launch'\n\n{Usage}", error.Trim().ReplaceLineEndings("\n"));
        }

        [Fact]
        public void version_prints_the_tools_version()
        {
            var props = File.ReadAllText(Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "Directory.Build.props"));
            var version = Regex.Match(props, "<Version>([^<]+)</Version>").Groups[1].Value;

            var (exitCode, output, error, started) = Run("--version");

            Assert.Equal(0, exitCode);
            Assert.Equal(version, output.Trim());
            Assert.Equal(string.Empty, error);
            Assert.Empty(started);
        }

        [Fact]
        public void run_starts_the_game()
        {
            var game = Path.Combine(Path.GetTempPath(), "moonwell-game-" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllText(game, string.Empty);
            temporaryFiles.Add(game);
            var sample = folders.TemporaryCopyOfSampleForTheGame();

            var (exitCode, _, _, started) = Run("run", sample, "--exe", game);

            Assert.Equal(0, exitCode);
            var call = Assert.Single(started);
            Assert.Equal(game, call.Exe);
            var archive = Path.Combine(sample, "build", "Sample.w3x");
            Assert.Equal($"-launch -nowfpause -windowmode windowedfullscreen -loadfile \"{archive}\"", call.Arguments);
        }

        [Theory]
        [InlineData("classic", true, 0)]
        [InlineData("Classic", true, 0)]
        [InlineData("0", true, 0)]
        [InlineData("sd", true, 0)]
        [InlineData("reforged", true, 2)]
        [InlineData("REFORGED", true, 2)]
        [InlineData("de", true, 2)]
        [InlineData("2", true, 2)]
        [InlineData("1", false, 0)]
        [InlineData("hd", false, 0)]
        [InlineData("", false, 0)]
        public void a_graphics_mode_is_a_name_or_the_games_number(string text, bool valid, int expected)
        {
            Assert.Equal(valid, Cli.TryGraphicsMode(text, out var mode));
            Assert.Equal(expected, mode);
        }

        [Theory]
        [InlineData("classic", true, "sd")]
        [InlineData("SD", true, "sd")]
        [InlineData("0", true, "sd")]
        [InlineData("hd", true, "hd")]
        [InlineData("Hd", true, "hd")]
        [InlineData("reforged", true, "de")]
        [InlineData("de", true, "de")]
        [InlineData("2", true, "de")]
        [InlineData("1", false, "sd")]
        [InlineData("ultra", false, "sd")]
        [InlineData("", false, "sd")]
        public void the_file_commands_read_a_graphics_mode_as_the_game_tables_name_it(string text, bool valid, string expected)
        {
            Assert.Equal(valid, Cli.TryGraphics(text, out var mode));
            Assert.Equal(expected, mode);
        }

        [InstallFact]
        public void run_takes_the_exe_of_the_install_folder_it_is_given_and_reads_the_game_there_over_the_environment_variable()
        {
            var install = GameInstall.Find()!;
            var exe = Path.Combine(install, "_retail_", "x86_64", "Warcraft III.exe");
            var sample = folders.TemporaryCopyOfSampleForTheGame();
            var before = Environment.GetEnvironmentVariable(GameInstall.Variable);
            var seen = new List<string?>();
            var started = new List<string>();
            try
            {
                Environment.SetEnvironmentVariable(GameInstall.Variable, @"C:\nowhere");
                var exitCode = Cli.Run(new[] { "run", sample, "--game", install }, new StringWriter(), new StringWriter(), (program, _) =>
                {
                    started.Add(program);
                    seen.Add(Environment.GetEnvironmentVariable(GameInstall.Variable));
                });

                Assert.Equal(0, exitCode);
                Assert.Equal(new[] { exe }, started);
                Assert.Equal(new[] { install }, seen);
                Assert.Equal(@"C:\nowhere", Environment.GetEnvironmentVariable(GameInstall.Variable));
            }
            finally
            {
                Environment.SetEnvironmentVariable(GameInstall.Variable, before);
            }
        }

        [InstallFact]
        public void an_exe_wins_over_the_folder_of_the_game()
        {
            var game = Path.Combine(Path.GetTempPath(), "moonwell-game-" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllText(game, string.Empty);
            temporaryFiles.Add(game);
            var sample = folders.TemporaryCopyOfSampleForTheGame();

            var (exitCode, _, _, started) = Run("run", sample, "--game", GameInstall.Find()!, "--exe", game);

            Assert.Equal(0, exitCode);
            Assert.Equal(game, Assert.Single(started).Exe);
        }

        [Theory]
        [InlineData("run")]
        [InlineData("watch", "--run")]
        public void a_game_folder_with_no_install_stops_before_the_build(params string[] command)
        {
            var empty = folders.TemporaryFolderOutsideRepository();
            var sample = TestFolders.Fixture("Sample");

            var (exitCode, output, error, started) = Run(command.Take(1).Append(sample).Concat(command.Skip(1)).Concat(new[] { "--game", empty }).ToArray());

            Assert.Equal(1, exitCode);
            Assert.Equal($"error    {empty} holds no Warcraft III install: it has no .build.info", error.Trim());
            Assert.Empty(started);
            Assert.Equal(string.Empty, output);
        }

        [Fact]
        public void the_game_is_started_with_hd_only_when_a_graphics_mode_is_asked_for()
        {
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -loadfile \"a.w3x\"", Cli.LaunchArguments("a.w3x", null));
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -hd 0 -loadfile \"a.w3x\"", Cli.LaunchArguments("a.w3x", 0));
            Assert.Equal("-launch -nowfpause -windowmode windowedfullscreen -hd 2 -loadfile \"a.w3x\"", Cli.LaunchArguments("a.w3x", 2));
        }

        [Theory]
        [InlineData("run", "--graphics", "hd")]
        [InlineData("run", "--graphics")]
        [InlineData("watch", "--run", "--graphics", "3")]
        [InlineData("run", "--graphics", "1")]
        public void a_graphics_mode_that_is_none_is_refused_before_the_build(params string[] command)
        {
            var (exitCode, _, error, started) = Run(command.Take(1).Append(TestFolders.Fixture("Sample")).Concat(command.Skip(1)).ToArray());

            Assert.Equal(2, exitCode);
            Assert.Contains("--graphics takes classic or reforged (sd, de, 0 and 2 also work; hd is for the game commands and mdx)", error);
            Assert.Empty(started);
        }

        [Fact]
        public void a_graphics_mode_needs_a_game_to_start()
        {
            var (exitCode, _, error, started) = Run("watch", TestFolders.Fixture("Sample"), "--graphics", "reforged");

            Assert.Equal(2, exitCode);
            Assert.Contains("--graphics needs --run", error);
            Assert.Empty(started);
        }

        [Fact]
        public void run_without_game_exits_1()
        {
            var game = Path.Combine(Path.GetTempPath(), "moonwell-missing-" + Guid.NewGuid().ToString("N") + ".exe");

            var (exitCode, output, error, started) = Run("run", TestFolders.Fixture("Sample"), "--exe", game);

            Assert.Equal(1, exitCode);
            Assert.Equal($"error    the game is not at {game}", error.Trim());
            Assert.Empty(started);
            Assert.Equal(string.Empty, output);
        }

        [Theory]
        [InlineData("run")]
        [InlineData("watch", "--run")]
        public void a_map_path_the_game_never_loads_is_refused_before_the_build(params string[] command)
        {
            var game = Path.Combine(Path.GetTempPath(), "moonwell-game-" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllText(game, string.Empty);
            temporaryFiles.Add(game);

            // A project whose build\Long.w3x is one character past what the game loads; it is never built.
            var parent = folders.TemporaryFolderOutsideRepository();
            var archiveEnd = Path.Combine("build", "Long.w3x").Length + 2;
            var folder = Path.Combine(parent, new string('x', Cli.LongestMapPath + 1 - parent.Length - archiveEnd));
            Directory.CreateDirectory(Path.Combine(folder, "map.w3x"));
            File.WriteAllText(Path.Combine(folder, "Long.csproj"), "<Project />");
            File.WriteAllText(Path.Combine(folder, "map.w3x", "war3map.w3i"), string.Empty);
            var archive = Path.Combine(folder, "build", "Long.w3x");
            Assert.Equal(Cli.LongestMapPath + 1, archive.Length);

            var (exitCode, _, error, started) = Run(command.Take(1).Append(folder).Concat(command.Skip(1)).Concat(new[] { "--exe", game }).ToArray());

            Assert.Equal(1, exitCode);
            Assert.Contains($"the built map's path is 174 characters ({archive}), and the game never loads one over 173: build from a shorter folder", error);
            Assert.Empty(started);
            Assert.False(Directory.Exists(Path.Combine(folder, "build")));
        }

        [Fact]
        public void new_and_import_write_a_gitattributes_that_keeps_the_maps_files_as_they_are()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var folder = NewMap.Write("MyMap", parent, "1.2.3");

            var attributes = File.ReadAllText(Path.Combine(folder, ".gitattributes"));
            Assert.Contains("map.w3x/** -text", attributes.Split('\n').Select(line => line.Trim()));
        }

        [Fact]
        public void new_writes_the_template_under_the_maps_name()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var template = Path.Combine(TestFolders.Fixture("."), "..", "..", "..", "template", "MoonwellMap");

            var folder = NewMap.Write("MyMap", parent, "1.2.3");

            Assert.Equal(Path.Combine(parent, "MyMap"), folder);
            var project = File.ReadAllText(Path.Combine(folder, "MyMap.csproj"));
            Assert.Contains("Include=\"Moonwell.Objects\" Version=\"1.2.3\"", project);
            Assert.DoesNotContain("MOONWELL_VERSION", project);
            Assert.Contains("namespace MyMap.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
            Assert.DoesNotContain("MoonwellMap", File.ReadAllText(Path.Combine(folder, "Map.cs")));
            Assert.Equal(File.ReadAllBytes(Path.Combine(template, ".gitignore")), File.ReadAllBytes(Path.Combine(folder, ".gitignore")));
            Assert.Equal(File.ReadAllBytes(Path.Combine(template, ".editorconfig")), File.ReadAllBytes(Path.Combine(folder, ".editorconfig")));
            Assert.Equal(File.ReadAllBytes(Path.Combine(template, "map.w3x", "war3map.w3e")), File.ReadAllBytes(Path.Combine(folder, "map.w3x", "war3map.w3e")));
            var strings = File.ReadAllBytes(Path.Combine(template, "map.w3x", "war3map.wts"));
            Assert.Equal(
                System.Text.Encoding.UTF8.GetBytes(System.Text.Encoding.UTF8.GetString(strings).Replace("MoonwellMap", "MyMap", StringComparison.Ordinal)),
                File.ReadAllBytes(Path.Combine(folder, "map.w3x", "war3map.wts")));
            Assert.False(Directory.Exists(Path.Combine(folder, ".template.config")));
            Assert.Equal(Directory.GetFiles(Path.Combine(template, "map.w3x")).Length, Directory.GetFiles(Path.Combine(folder, "map.w3x")).Length);
        }

        [Fact]
        public void new_turns_on_the_packages_it_is_asked_for_and_leaves_the_rest_commented()
        {
            var folder = NewMap.Write("MyMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", null, null, new[] { "AI", "moonwell.kit", "AI.Combat", "Objects" });

            var project = File.ReadAllText(Path.Combine(folder, "MyMap.csproj"));
            Assert.Contains("\n    <PackageReference Include=\"Moonwell.AI\" Version=\"1.2.3\" />\n", project);
            Assert.Contains("\n    <PackageReference Include=\"Moonwell.AI.Combat\" Version=\"1.2.3\" />\n", project);
            Assert.Contains("\n    <PackageReference Include=\"Moonwell.Kit\" Version=\"1.2.3\" />\n", project);
            Assert.Contains("<!-- <PackageReference Include=\"Moonwell.Damage\" Version=\"1.2.3\" /> -->", project);
            Assert.Single(System.Text.RegularExpressions.Regex.Matches(project, "Include=\"Moonwell.Objects\""));
        }

        [Fact]
        public void new_with_all_packages_turns_on_every_one_of_the_templates()
        {
            var plain = File.ReadAllText(Path.Combine(NewMap.Write("Plain", folders.TemporaryFolderOutsideRepository(), "1.2.3"), "Plain.csproj"));
            var folder = NewMap.Write("Everything", folders.TemporaryFolderOutsideRepository(), "1.2.3", null, null, new[] { "ALL" });

            var project = File.ReadAllText(Path.Combine(folder, "Everything.csproj"));
            Assert.Equal(System.Text.RegularExpressions.Regex.Matches(plain, "<!-- <PackageReference").Count, System.Text.RegularExpressions.Regex.Matches(project, "\n    <PackageReference Include=\"Moonwell\\.[\\w.]+\" Version=\"1.2.3\" />").Count - 1);
            Assert.DoesNotContain("<!-- <PackageReference", project);
        }

        [Fact]
        public void new_refuses_a_package_the_template_has_none_of_and_writes_nothing()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var error = Assert.Throws<BuildException>(() => NewMap.Write("MyMap", parent, "1.2.3", null, null, new[] { "AI", "Rockets" }));

            Assert.StartsWith("\"Rockets\" is no package of the template: use ", error.Message);
            Assert.Contains("AI.Combat", error.Message);
            Assert.False(Directory.Exists(Path.Combine(parent, "MyMap")));
        }

        [Theory]
        [InlineData("peasant-life-moonwell", "PeasantLifeMoonwell")]
        [InlineData("my.map name", "MyMapName")]
        [InlineData("my_map", "My_map")]
        [InlineData("MyMap", "MyMap")]
        [InlineData("2Maps", "_2Maps")]
        public void new_derives_the_project_name_and_namespace_from_the_folders_name(string name, string project)
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var folder = NewMap.Write(name, parent, "1.2.3");

            Assert.Equal(Path.Combine(parent, name), folder);
            Assert.True(File.Exists(Path.Combine(folder, project + ".csproj")));
            Assert.Contains($"namespace {project}.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
            Assert.Contains($"Name = \"{project}\"", File.ReadAllText(Path.Combine(folder, "Map.cs")));
        }

        [Fact]
        public void new_takes_the_namespace_it_is_given()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var folder = NewMap.Write("peasant-life-moonwell", parent, "1.2.3", "PeasantLife");

            Assert.True(File.Exists(Path.Combine(folder, "PeasantLifeMoonwell.csproj")));
            Assert.Contains("namespace PeasantLife.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
            Assert.Contains("using PeasantLife.Heroes;", File.ReadAllText(Path.Combine(folder, "Start.cs")));
            Assert.Contains("Name = \"PeasantLifeMoonwell\"", File.ReadAllText(Path.Combine(folder, "Map.cs")));
            Assert.DoesNotContain("MoonwellMap", File.ReadAllText(Path.Combine(folder, "Start.cs")));
        }

        [Theory]
        [InlineData("My/Map")]
        [InlineData("My$Map")]
        [InlineData("---")]
        public void new_refuses_a_name_that_gives_no_namespace(string name)
        {
            var error = Assert.Throws<BuildException>(() => NewMap.Write(name, folders.TemporaryFolderOutsideRepository(), "1.2.3"));

            Assert.Equal($"\"{name}\" cannot be a map's name: use the letters A to Z (no accents), digits, _, -, . and spaces only (the code's namespace is made from it)", error.Message);
        }

        [Theory]
        [InlineData("2Maps")]
        [InlineData("My-Map")]
        [InlineData("")]
        public void new_refuses_a_namespace_that_is_none(string codeNamespace)
        {
            var error = Assert.Throws<BuildException>(() => NewMap.Write("MyMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", codeNamespace));

            Assert.Equal($"\"{codeNamespace}\" cannot be a namespace: use letters, digits and _ only, not starting with a digit", error.Message);
        }

        [Theory]
        [InlineData("class")]
        [InlineData("namespace")]
        [InlineData("int")]
        [InlineData("null")]
        public void new_refuses_a_reserved_keyword_as_the_namespace(string codeNamespace)
        {
            var error = Assert.Throws<BuildException>(() => NewMap.Write("MyMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", codeNamespace));

            Assert.Equal($"\"{codeNamespace}\" cannot be a namespace: it is a reserved C# keyword", error.Message);
        }

        [Theory]
        [InlineData("var")]
        [InlineData("record")]
        [InlineData("async")]
        [InlineData("Class")]
        public void new_takes_a_contextual_keyword_or_a_capitalized_keyword_as_the_namespace(string codeNamespace)
        {
            var folder = NewMap.Write("MyMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", codeNamespace);

            Assert.Contains($"namespace {codeNamespace}.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
        }

        [Theory]
        [InlineData("class")]
        [InlineData("int")]
        public void new_makes_a_namespace_from_a_name_that_is_a_keyword_in_lower_case(string name)
        {
            var folder = NewMap.Write(name, folders.TemporaryFolderOutsideRepository(), "1.2.3");

            var project = char.ToUpperInvariant(name[0]) + name[1..];
            Assert.Contains($"namespace {project}.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
        }

        [Fact]
        public void new_keeps_a_name_that_holds_the_templates_name_as_it_is_given()
        {
            var folder = NewMap.Write("MyMoonwellMap", folders.TemporaryFolderOutsideRepository(), "1.2.3");

            Assert.True(File.Exists(Path.Combine(folder, "MyMoonwellMap.csproj")));
            Assert.Contains("Name = \"MyMoonwellMap\"", File.ReadAllText(Path.Combine(folder, "Map.cs")));
            Assert.Contains("namespace MyMoonwellMap.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
            Assert.Contains("using MyMoonwellMap.Heroes;", File.ReadAllText(Path.Combine(folder, "Start.cs")));
        }

        [Fact]
        public void new_keeps_the_templates_name_in_the_name_and_the_namespace_apart()
        {
            var folder = NewMap.Write("MoonwellMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", "Example");

            Assert.Contains("Name = \"MoonwellMap\"", File.ReadAllText(Path.Combine(folder, "Map.cs")));
            Assert.Matches(@"namespace Example\s", File.ReadAllText(Path.Combine(folder, "Map.cs")));
            Assert.Contains("namespace Example.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
        }

        [Fact]
        public void new_does_not_read_the_version_placeholder_in_a_namespace()
        {
            var folder = NewMap.Write("TestMap", folders.TemporaryFolderOutsideRepository(), "1.2.3", "MOONWELL_VERSION");

            Assert.Contains("namespace MOONWELL_VERSION.Heroes", File.ReadAllText(Path.Combine(folder, "Heroes", "Champion.cs")));
            Assert.Contains("Include=\"Moonwell.Objects\" Version=\"1.2.3\"", File.ReadAllText(Path.Combine(folder, "TestMap.csproj")));
        }

        [Fact]
        public void new_refuses_a_folder_with_files()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            Directory.CreateDirectory(Path.Combine(parent, "MyMap"));
            File.WriteAllText(Path.Combine(parent, "MyMap", "notes.txt"), "mine");

            var error = Assert.Throws<BuildException>(() => NewMap.Write("MyMap", parent, "1.2.3"));

            Assert.Equal($"{Path.Combine(parent, "MyMap")} is not empty; pick another name or folder", error.Message);
            Assert.Equal("mine", File.ReadAllText(Path.Combine(parent, "MyMap", "notes.txt")));
        }

        [Fact]
        public void clean_deletes_the_build_folder()
        {
            var folder = folders.TemporaryCopyOfSample();
            Directory.CreateDirectory(Path.Combine(folder, "build", "Sample"));
            File.WriteAllText(Path.Combine(folder, "build", "Sample.w3x"), "x");

            var (exitCode, output, error, _) = Run("clean", folder);

            Assert.Equal(0, exitCode);
            Assert.Equal(@"✓ Deleted build\", output.Trim());
            Assert.Equal(string.Empty, error);
            Assert.False(Directory.Exists(Path.Combine(folder, "build")));
            Assert.True(Directory.Exists(Path.Combine(folder, "map")));
            Assert.Equal(@"note     no build\ to delete", Run("clean", folder).Output.Trim());
        }

        [Fact]
        public void objects_lists_the_maps_classes()
        {
            var (exitCode, output, error, _) = Run("objects", folders.TemporaryCopyOfSample());

            Assert.Equal(0, exitCode);
            Assert.Equal(string.Empty, error);
            Assert.Equal("H001  hero  Sample.Arthas  Hpal", output.Trim());
        }

        [Fact]
        public void objects_of_a_map_whose_generated_files_are_not_there_says_what_the_compiler_found()
        {
            // As after moonwell clean: the code names Data, which only a build writes.
            var folder = folders.TemporaryCopyOfSample();
            Directory.CreateDirectory(Path.Combine(folder, "data"));
            File.WriteAllText(Path.Combine(folder, "data", "waves.json"), "[ { \"Wave\": 1 } ]");
            File.WriteAllText(Path.Combine(folder, "Reader.cs"), "public static class Reader { public static int One() => Moonwell.Data.Waves.All.Length; }\n");

            var (exitCode, output, error, _) = Run("objects", folder);

            Assert.Equal(1, exitCode);
            Assert.Equal(string.Empty, output);
            Assert.StartsWith("error    dotnet build failed:", error.Trim());
            Assert.Contains("Reader.cs", error);
            Assert.Contains("error CS", error);
        }

        [Fact]
        public void objects_to_map_writes_the_object_files_the_assets_and_their_list_and_the_next_build_lets_code_win()
        {
            var folder = folders.TemporaryCopyOfSample();
            var map = Path.Combine(folder, "map");
            var staged = Path.Combine(folder, "build", "Sample");
            var before = Directory.GetFiles(map, "*", SearchOption.AllDirectories).ToDictionary(file => file, File.ReadAllBytes);

            var (exitCode, output, error, started) = Run("objects", folder, "--to-map");

            Assert.True(exitCode == 0, error + output);
            Assert.Empty(started);
            var added = Directory.GetFiles(map, "*", SearchOption.AllDirectories).Where(file => !before.ContainsKey(file)).Select(file => Path.GetRelativePath(map, file)).Order(StringComparer.Ordinal).ToList();
            Assert.Equal(new[] { @"Moonwell\hello.txt", "war3map.imp", "war3map.w3u", "war3mapSkin.w3u" }, added);
            Assert.EndsWith(@"✓ Wrote war3map.w3u, war3mapSkin.w3u, Moonwell\hello.txt, war3map.imp into map\", output.TrimEnd());

            // The build shows as the checklist, not as dotnet's log (decision 370).
            Assert.Contains("✓ Pack the map", output);
            Assert.DoesNotContain("Build succeeded", output);
            Assert.Equal(new[] { @"Moonwell\hello.txt" }, ImportList.Paths(Path.Combine(map, "war3map.imp")));
            foreach (var (file, bytes) in before)
            {
                Assert.Equal(bytes, File.ReadAllBytes(file));
            }

            var built = added.ToDictionary(name => name!, name => File.ReadAllBytes(Path.Combine(staged, name!)));
            foreach (var (name, bytes) in built)
            {
                Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(map, name)));
            }

            // Run again, the build takes the files back and the command finds nothing to write.
            var again = Run("objects", folder, "--to-map");
            Assert.True(again.ExitCode == 0, again.Error + again.Output);
            Assert.EndsWith(@"note     map\ already holds the built objects and assets", again.Output.TrimEnd());
            Assert.DoesNotContain("replaces the map's file", again.Output);

            // A change made to the class's object in World Editor: the next build writes the class's own value, and leaves the source map be.
            var skinPath = Path.Combine(map, "war3mapSkin.w3u");
            var skin = ObjectFile.ReadLenient(Kind.Unit, File.ReadAllBytes(skinPath));
            Assert.Equal("Arthas", ((FieldValue.Text)skin.Custom.Single(entry => entry.Id == "H001").Find("unam", 0)!.Value).Value);
            skin.Custom.Single(entry => entry.Id == "H001").Set("unam", 0, 0, new FieldValue.Text("Edited"));
            var edited = skin.ToBytes();
            File.WriteAllBytes(skinPath, edited);

            var next = Run("build", folder);

            Assert.True(next.ExitCode == 0, next.Error + next.Output);
            foreach (var (name, bytes) in built)
            {
                Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(staged, name)));
            }

            Assert.Equal(edited, File.ReadAllBytes(skinPath));
        }

        [Fact]
        public void objects_to_map_leaves_out_moonwells_own_helper_objects()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Thunder.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Thunder : GameComponent\n    {\n        public void Strike(Unit from, Unit to)\n        {\n            from.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(to, Game.Instance);\n        }\n    }\n}\n");

            var (exitCode, output, error, _) = Run("objects", folder, "--to-map");

            Assert.True(exitCode == 0, error + output);
            Assert.Equal(new[] { "H001", DummyType.Id }, NewUnitIds(Path.Combine(folder, "build", "Sample", "war3map.w3u")));
            Assert.Equal(new[] { "H001" }, NewUnitIds(Path.Combine(folder, "map", "war3map.w3u")));
            Assert.Equal(new[] { "H001" }, NewUnitIds(Path.Combine(folder, "map", "war3mapSkin.w3u")));

            // The build refuses a source map that defines the dummy's id, so the next one passes only without it.
            var next = Run("build", folder);
            Assert.True(next.ExitCode == 0, next.Error + next.Output);
        }

        [Fact]
        public async Task watch_builds_again_after_a_change_and_starts_the_game_again()
        {
            var folder = folders.TemporaryCopyOfSampleForTheGame();
            var game = Path.Combine(Path.GetTempPath(), "moonwell-game-" + Guid.NewGuid().ToString("N") + ".exe");
            File.WriteAllText(game, string.Empty);
            temporaryFiles.Add(game);
            using var started = new SemaphoreSlim(0);
            var stopped = 0;
            using var cancel = new CancellationTokenSource();
            var error = new StringWriter();

            var watching = Task.Run(() => Cli.Run(
                new[] { "watch", folder, "--run", "--exe", game },
                TextWriter.Synchronized(new StringWriter()),
                TextWriter.Synchronized(error),
                (_, _) => started.Release(),
                () => Interlocked.Increment(ref stopped),
                cancel.Token));

            // A watch that ends, as one that refuses to start does, starts no game: the wait ends with it.
            async Task GameStarts(string otherwise)
            {
                var start = started.WaitAsync(TimeSpan.FromMinutes(5));
                if (await Task.WhenAny(start, watching) == watching)
                {
                    Assert.Fail($"{otherwise}, the watch ended with {await watching}: {error}");
                }

                Assert.True(await start, $"{otherwise}: {error}");
            }

            await GameStarts("the first build started no game");
            Assert.Equal(0, Volatile.Read(ref stopped));
            File.AppendAllText(Path.Combine(folder, "Hello.cs"), "\n// changed\n");
            await GameStarts("the change built nothing");
            Assert.Equal(1, Volatile.Read(ref stopped));

            // The build writes only where the watch does not look, so nothing more is built while nothing changes.
            Assert.False(await started.WaitAsync(TimeSpan.FromSeconds(5)));
            await cancel.CancelAsync();
            Assert.Equal(0, await watching);
        }

        [Fact]
        public void a_second_ctrl_c_ends_a_watch_at_once()
        {
            using var cancel = new CancellationTokenSource();
            Assert.False(Cli.WaitsOnCtrlC(new[] { "build" }, cancel));
            Assert.False(cancel.IsCancellationRequested);
            Assert.True(Cli.WaitsOnCtrlC(new[] { "watch" }, cancel));
            Assert.True(cancel.IsCancellationRequested);
            Assert.False(Cli.WaitsOnCtrlC(new[] { "watch" }, cancel));
        }

        [Fact]
        public void ending_the_game_ends_what_it_started()
        {
            var childFile = Path.Combine(Path.GetTempPath(), "moonwell-child-" + Guid.NewGuid().ToString("N") + ".txt");
            temporaryFiles.Add(childFile);
            var script = $"$p = Start-Process ping.exe -ArgumentList '-n','60','127.0.0.1' -PassThru -WindowStyle Hidden; [IO.File]::WriteAllText('{childFile}', $p.Id); Start-Sleep 60";
            using var parent = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("powershell.exe", $"-NoProfile -Command \"{script}\"") { UseShellExecute = false, CreateNoWindow = true })!;
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (!File.Exists(childFile) || new FileInfo(childFile).Length == 0)
            {
                Assert.True(waited.Elapsed < TimeSpan.FromSeconds(30), "the parent started no child");
                Thread.Sleep(100);
            }

            using var child = System.Diagnostics.Process.GetProcessById(int.Parse(File.ReadAllText(childFile)));
            Cli.EndGame(parent);
            Assert.True(parent.HasExited);
            Assert.True(child.WaitForExit(5000), "the child outlived the game");
        }

        [Fact]
        public void the_watcher_builds_for_files_and_lost_events_but_not_for_a_folder_alone()
        {
            var folder = Directory.CreateTempSubdirectory("moonwell-watch-").FullName;
            try
            {
                var changes = 0;
                using var watcher = Cli.WatchFiles(folder, () => Interlocked.Increment(ref changes));
                Assert.Equal(64 * 1024, watcher.InternalBufferSize);

                var sub = Directory.CreateDirectory(Path.Combine(folder, "Spells")).FullName;
                Directory.SetLastWriteTime(sub, DateTime.Now.AddMinutes(-1));
                Thread.Sleep(1000);
                Assert.Equal(0, Volatile.Read(ref changes));

                File.WriteAllText(Path.Combine(sub, "Bolt.cs"), "// a spell");
                var waited = System.Diagnostics.Stopwatch.StartNew();
                while (Volatile.Read(ref changes) == 0 && waited.Elapsed < TimeSpan.FromSeconds(10))
                {
                    Thread.Sleep(50);
                }

                Assert.NotEqual(0, Volatile.Read(ref changes));

                // A watcher whose buffer overflows raises Error, and the watch builds again for what it may have missed.
                Thread.Sleep(500);
                var before = Volatile.Read(ref changes);
                typeof(FileSystemWatcher).GetMethod("OnError", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
                    .Invoke(watcher, new object[] { new ErrorEventArgs(new InternalBufferOverflowException()) });
                Assert.Equal(before + 1, Volatile.Read(ref changes));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        // J583: with --out in the project's root, the pack's own writes reached the watcher and queued a build with no edit.
        [Theory]
        [InlineData("Export.w3x")]
        [InlineData("out/Export.w3x")]
        public void the_watcher_does_not_build_for_what_a_pack_wrote_to_the_output(string relative)
        {
            var folder = Directory.CreateTempSubdirectory("moonwell-watch-").FullName;
            try
            {
                var staged = Directory.CreateDirectory(Path.Combine(folder, "build", "staged")).FullName;
                File.WriteAllText(Path.Combine(staged, "sample.txt"), "sample");
                var output = Path.GetFullPath(Path.Combine(folder, relative));
                var changes = 0;
                using var watcher = Cli.WatchFiles(
                    folder,
                    () => Interlocked.Increment(ref changes),
                    path => Cli.IsOutputFile(output, path));

                Archive.Pack(staged, output);
                Archive.Pack(staged, output);
                Thread.Sleep(1500);
                Assert.Equal(0, Volatile.Read(ref changes));

                // A source edit still counts.
                File.WriteAllText(Path.Combine(folder, "Bolt.cs"), "// a spell");
                var waited = System.Diagnostics.Stopwatch.StartNew();
                while (Volatile.Read(ref changes) == 0 && waited.Elapsed < TimeSpan.FromSeconds(10))
                {
                    Thread.Sleep(50);
                }

                Assert.NotEqual(0, Volatile.Read(ref changes));
            }
            finally
            {
                Directory.Delete(folder, true);
            }
        }

        [InstallFact]
        public void game_find_names_the_storage_path_and_lists_a_folder()
        {
            var (exitCode, output, _, _) = Run("game", "find", @"ReplaceableTextures\CommandButtons\BTNPeasant.blp");
            Assert.Equal(0, exitCode);
            Assert.Equal("War3.w3mod:ReplaceableTextures/CommandButtons/BTNPeasant.dds", output.Trim(), ignoreCase: true);

            // --game takes an exe too, as it did, and a mode reads its own tier first.
            var exe = Path.Combine(GameInstall.Find()!, "_retail_", "x86_64", "Warcraft III.exe");
            (exitCode, output, _, _) = Run("game", "find", "ReplaceableTextures/CommandButtons/BTNPeasant.blp", "--graphics", "reforged", "--game", exe);
            Assert.Equal(0, exitCode);
            Assert.StartsWith("War3.w3mod:_DE.w3mod:", output, StringComparison.OrdinalIgnoreCase);

            foreach (var folder in new[] { @"Units\Human\HeroPaladin", "Units/Human/HeroPaladin/", "units/human/heropaladin/*what*.ogg" })
            {
                (exitCode, output, _, _) = Run("game", "find", folder);
                Assert.Equal(0, exitCode);
                Assert.Contains("Units/Human/HeroPaladin/HeroPaladinWhat1.ogg", output.Split('\n').Select(line => line.Trim()));
            }

            Assert.DoesNotContain("HeroPaladinDeath", output);
        }

        [InstallFact]
        public void game_find_of_a_missing_file_exits_1()
        {
            var (exitCode, output, error, _) = Run("game", "find", @"units\human\NoSuchUnit\NoSuchUnit.mdx");

            Assert.Equal(1, exitCode);
            Assert.Equal(string.Empty, output);
            Assert.Equal(@"error    the game has no file units\human\NoSuchUnit\NoSuchUnit.mdx", error.Trim());
        }

        [Fact]
        public void game_find_without_an_install_exits_1()
        {
            var empty = folders.TemporaryFolderOutsideRepository();
            Directory.CreateDirectory(empty);

            var (exitCode, _, error, _) = Run("game", "find", "x.blp", "--game", empty);

            Assert.Equal(1, exitCode);
            Assert.StartsWith("error    No Warcraft III install", error);
            Assert.DoesNotContain("unexpected error", error);
        }

        [InstallFact]
        public void game_extract_writes_the_file_or_a_folder_of_files()
        {
            var target = folders.TemporaryFolderOutsideRepository();
            Directory.CreateDirectory(target);

            var (exitCode, output, _, _) = Run("game", "extract", @"UI\SoundInfo\UnitAckSounds.slk", "--out", target);
            Assert.Equal(0, exitCode);
            Assert.Equal($"✓ Wrote {Path.Combine(target, "UnitAckSounds.slk")}", output.Trim());
            Assert.StartsWith("ID;", File.ReadAllText(Path.Combine(target, "UnitAckSounds.slk")));

            var named = Path.Combine(target, "sub", "peasant.dds");
            Assert.Equal(0, Run("game", "extract", @"ReplaceableTextures\CommandButtons\BTNPeasant.blp", "--out", named).ExitCode);
            Assert.Equal("DDS ", System.Text.Encoding.ASCII.GetString(File.ReadAllBytes(named), 0, 4));

            (exitCode, output, _, _) = Run("game", "extract", "Units/Human/HeroPaladin/*What*.ogg", "--out", target);
            Assert.Equal(0, exitCode);
            Assert.Matches(@"^✓ Wrote \d+ files into ", output.Trim());
            Assert.True(new FileInfo(Path.Combine(target, "Units", "Human", "HeroPaladin", "HeroPaladinWhat1.ogg")).Length > 0);
            Assert.False(File.Exists(Path.Combine(target, "Units", "Human", "HeroPaladin", "HeroPaladinDeath.ogg")));
        }

        [InstallFact]
        public void game_scripts_writes_both_files_under_out_in_the_folder_of_the_build()
        {
            var target = folders.TemporaryFolderOutsideRepository();
            var key = GameInstall.Build(GameInstall.Find()!).Key;

            for (var round = 0; round < 2; round++)
            {
                var (exitCode, output, _, _) = Run("game", "scripts", "--out", target);

                Assert.Equal(0, exitCode);
                Assert.Equal($"✓ Wrote common.j and Blizzard.j into {Path.Combine(target, key)}", output.Trim());
                Assert.StartsWith("//", File.ReadAllText(Path.Combine(target, key, "common.j")).TrimStart());
                Assert.True(new FileInfo(Path.Combine(target, key, "Blizzard.j")).Length > 0);
                Assert.Equal(2, Directory.GetFiles(Path.Combine(target, key)).Length);
            }
        }

        [Fact]
        public void game_scripts_without_an_install_exits_1()
        {
            var empty = folders.TemporaryFolderOutsideRepository();
            Directory.CreateDirectory(empty);

            var (exitCode, _, error, _) = Run("game", "scripts", "--game", empty);

            Assert.Equal(1, exitCode);
            Assert.StartsWith("error    No Warcraft III install", error);
        }

        public void Dispose()
        {
            folders.Dispose();
            foreach (var file in temporaryFiles)
            {
                File.Delete(file);
            }
        }

        private static (int ExitCode, string Output, string Error, List<(string Exe, string Arguments)> Started) Run(params string[] args)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var started = new List<(string Exe, string Arguments)>();
            var exitCode = Cli.Run(args, output, error, (exe, arguments) => started.Add((exe, arguments)));
            return (exitCode, output.ToString(), error.ToString(), started);
        }

        private static List<string> NewUnitIds(string path)
        {
            return ObjectFile.ReadLenient(Kind.Unit, File.ReadAllBytes(path)).Custom.Select(entry => entry.Id).Order(StringComparer.Ordinal).ToList();
        }

        private static string ReadScript(string archivePath)
        {
            using var archive = MpqArchive.Open(archivePath, true);
            using var stream = archive.OpenFile("war3map.lua");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
