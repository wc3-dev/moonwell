using Moonwell.GameData;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The game's common.j and Blizzard.j, read from the install on this computer (MOONWELL_WAR3, else the usual folder);
    /// without one the test that needs it is skipped.
    /// </summary>
    [Collection("Builds alone")]
    public sealed class GameScriptsTests : IDisposable
    {
        private const string BuildInfo =
            "Branch!STRING:0|Active!DEC:1|Build Key!HEX:16|CDN Key!HEX:16|Tags!STRING:0|Version!STRING:0|Product!STRING:0\n"
            + "eu|1|0123456789abcdef0123456789abcdef|0|Windows EU? enUS text?|3.0.1.24371|w3\n";

        private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-game-scripts-" + Guid.NewGuid().ToString("N"));

        public GameScriptsTests()
        {
            Directory.CreateDirectory(root);
        }

        public void Dispose()
        {
            Directory.Delete(root, true);
        }

        [InstallFact]
        public void reads_both_from_the_install_into_a_folder_named_for_its_build()
        {
            var install = GameInstall.Find()!;

            var scripts = GameScripts.Find(null, root);

            var folder = Path.Combine(root, GameInstall.Build(install).Key);
            Assert.Equal(Path.Combine(folder, "common.j"), scripts.Common);
            Assert.Equal(Path.Combine(folder, "Blizzard.j"), scripts.Blizzard);
            Assert.Contains("native BlzCameraGetCameraType", File.ReadAllText(scripts.Common));
            Assert.Contains("function BJDebugMsg", File.ReadAllText(scripts.Blizzard));
        }

        [Fact]
        public void a_build_of_the_game_already_read_takes_them_from_the_cache()
        {
            var install = Path.Combine(root, "install");
            Directory.CreateDirectory(install);
            File.WriteAllText(Path.Combine(install, ".build.info"), BuildInfo);
            var cached = Path.Combine(root, "cache", "0123456789abcdef0123456789abcdef");
            Directory.CreateDirectory(cached);
            File.WriteAllText(Path.Combine(cached, "common.j"), "kept");
            File.WriteAllText(Path.Combine(cached, "Blizzard.j"), "kept");

            var scripts = GameScripts.Find(install, Path.Combine(root, "cache"));

            Assert.Equal("kept", File.ReadAllText(scripts.Common));
            Assert.Equal("kept", File.ReadAllText(scripts.Blizzard));
        }

        [Fact]
        public void no_install_is_a_build_error_naming_the_folder()
        {
            var empty = Path.Combine(root, "empty");
            Directory.CreateDirectory(empty);

            var error = Assert.Throws<BuildException>(() => GameScripts.Find(empty, Path.Combine(root, "cache")));

            Assert.StartsWith("No Warcraft III install (a folder with .build.info) in " + empty + ".", error.Message);
            Assert.EndsWith("The build reads common.j and Blizzard.j from the game.", error.Message);
        }

        [Fact]
        public void an_install_whose_storage_cannot_be_read_is_a_build_error()
        {
            var install = Path.Combine(root, "install");
            Directory.CreateDirectory(install);
            File.WriteAllText(Path.Combine(install, ".build.info"), BuildInfo);

            var error = Assert.Throws<BuildException>(() => GameScripts.Find(install, Path.Combine(root, "cache")));

            Assert.Contains("cannot be read", error.Message);
        }

        // A folder where common.j is meant to go makes the move fail for any user, without admin rights.
        [InstallFact]
        public void a_cache_file_that_cannot_be_written_is_a_build_error_naming_the_game_scripts_command()
        {
            var install = GameInstall.Find()!;
            var folder = Path.Combine(root, "cache", GameInstall.Build(install).Key);
            Directory.CreateDirectory(Path.Combine(folder, "common.j"));

            var error = Assert.Throws<BuildException>(() => GameScripts.Find(null, Path.Combine(root, "cache")));

            var common = Path.Combine(folder, "common.j");
            Assert.Contains("The cache file " + common + " cannot be written.", error.Message);
            Assert.Contains("with moonwell game scripts,", error.Message);
            Assert.Contains("moonwell game scripts --out \"" + Path.Combine(root, "cache") + "\" and set MOONWELL_SCRIPTS to that folder.", error.Message);
            Assert.Empty(Directory.GetFiles(folder, "common.j.*"));
        }

        [InstallFact]
        public void an_unwritable_cache_falls_back_when_a_fallback_folder_is_given()
        {
            var install = GameInstall.Find()!;
            var primary = Path.Combine(root, "cache");
            var fallback = Path.Combine(root, "fallback");
            Directory.CreateDirectory(Path.Combine(primary, GameInstall.Build(install).Key, "common.j"));
            var log = new StringWriter();

            var scripts = GameScripts.Find(null, primary, fallback, log);

            Assert.StartsWith(fallback, scripts.Common);
            Assert.True(File.Exists(scripts.Common));
            Assert.True(File.Exists(scripts.Blizzard));
            Assert.Contains("note: script cache ", log.ToString());
        }

        [Fact]
        public void the_cache_root_is_the_folder_MOONWELL_SCRIPTS_names_and_an_empty_value_is_unset()
        {
            var before = Environment.GetEnvironmentVariable(GameScripts.Variable);
            try
            {
                Environment.SetEnvironmentVariable(GameScripts.Variable, root);
                Assert.Equal(root, GameScripts.CacheRoot);

                Environment.SetEnvironmentVariable(GameScripts.Variable, string.Empty);
                Assert.Equal(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Moonwell", "scripts"), GameScripts.CacheRoot);
            }
            finally
            {
                Environment.SetEnvironmentVariable(GameScripts.Variable, before);
            }
        }

        [InstallFact]
        public void seeding_writes_both_files_over_any_already_there()
        {
            var install = GameInstall.Find()!;
            var folder = Path.Combine(root, "cache", GameInstall.Build(install).Key);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "common.j"), "old");

            var seeded = GameScripts.Seed(null, Path.Combine(root, "cache"));

            Assert.Equal(folder, seeded);
            Assert.NotEqual("old", File.ReadAllText(Path.Combine(folder, "common.j")));
            Assert.True(new FileInfo(Path.Combine(folder, "Blizzard.j")).Length > 0);
            Assert.Equal(2, Directory.GetFiles(folder).Length);
        }
    }
}
