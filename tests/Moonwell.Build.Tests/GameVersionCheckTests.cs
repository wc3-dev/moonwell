using Xunit;

namespace Moonwell.Build.Tests
{
    public sealed class GameVersionCheckTests : IDisposable
    {
        private readonly List<string> temporaryFolders = new List<string>();

        [Fact]
        public void the_version_the_data_was_made_from_is_the_one_every_generated_file_names()
        {
            var root = Path.Combine(TestFolders.Fixture("."), "..", "..", "..");
            var files = new[]
            {
                @"src\Moonwell.Natives\Generated\Natives.g.cs",
                @"src\Moonwell.Natives\Generated\Types.g.cs",
                @"src\Moonwell.Natives\Generated\types.lua",
                @"src\Moonwell.Objects\Generated\Items.g.cs",
                @"src\Moonwell.Objects\Generated\Choices.g.cs",
                @"src\Moonwell.Terrain\Generated\Tile.g.cs",
                @"src\Moonwell.Analyzers\Generated\GameFrameParts.g.cs",
            };

            foreach (var file in files)
            {
                var header = File.ReadLines(Path.Combine(root, file)).First();
                Assert.True(header.Contains($"game {GameVersionCheck.MadeFromVersion}."), $"{file} says: {header}");
            }

            Assert.Matches(@"^\d+\.\d+\.\d+\.\d+$", GameVersionCheck.MadeFromVersion);
            Assert.Matches("^[0-9a-f]{64}$", GameVersionCheck.MadeFromCommonHash);
        }

        [Fact]
        public void the_same_version_a_missing_one_and_one_that_is_no_version_say_nothing()
        {
            Assert.Null(GameVersionCheck.Message(GameVersionCheck.MadeFromVersion, null));
            Assert.Null(GameVersionCheck.Message(GameVersionCheck.MadeFromVersion, "00"));
            Assert.Null(GameVersionCheck.Message(null, null));
            Assert.Null(GameVersionCheck.Message(string.Empty, null));
            Assert.Null(GameVersionCheck.Message("latest", GameVersionCheck.MadeFromCommonHash));
        }

        [Fact]
        public void a_newer_game_with_another_common_j_says_the_natives_too_can_be_wrong()
        {
            var made = GameVersionCheck.MadeFromVersion;

            var message = GameVersionCheck.Message("9.0.0.99999", "00");

            Assert.Equal(
                $"warning: the installed game is 9.0.0.99999, but Moonwell's natives and standard object values were made from {made}: a native the patch added is missing from the C# API, one it changed or removed may not work in the game, and a value of a standard object that the patch changed is the old one in Default and in what the build writes; use a Moonwell release made for this game, and until there is one check in the game what the patch changed",
                message);
            Assert.Equal(message, GameVersionCheck.Message("9.0.0.99999", null));
        }

        [Fact]
        public void a_newer_game_with_the_same_common_j_says_only_the_object_values_can_differ()
        {
            var message = GameVersionCheck.Message("9.0.0.99999", GameVersionCheck.MadeFromCommonHash.ToUpperInvariant());

            Assert.NotNull(message);
            Assert.Contains("its common.j is the one the natives were made from, so the natives are right, but a value of a standard object", message);
            Assert.DoesNotContain("a native the patch added", message);
        }

        [Fact]
        public void an_older_game_has_other_words()
        {
            var made = GameVersionCheck.MadeFromVersion;

            var message = GameVersionCheck.Message("0.9.0.1", "00");

            Assert.Equal(
                $"warning: the installed game is 0.9.0.1, older than {made}, which Moonwell's natives and standard object values were made from: a native or an object value the newer game added is not in yours, so it fails or is ignored there; update the game to {made} or later",
                message);
            Assert.Contains("only the object values can differ", GameVersionCheck.Message("0.9.0.1", GameVersionCheck.MadeFromCommonHash));
        }

        [Fact]
        public void no_install_and_an_install_with_no_readable_build_say_nothing_and_do_not_stop()
        {
            var log = new StringWriter();
            var empty = NewFolder();

            GameVersionCheck.Warn(log, false, empty, empty);

            File.WriteAllText(Path.Combine(empty, ".build.info"), "Branch!STRING:0|Active!DEC:1|Version!STRING:0\n");
            GameVersionCheck.Warn(log, false, empty, empty);
            File.WriteAllText(Path.Combine(empty, ".build.info"), "not a table");
            GameVersionCheck.Warn(log, false, empty, empty);

            Assert.Equal(string.Empty, log.ToString());
        }

        [Fact]
        public void an_install_of_another_version_is_warned_of_with_what_its_common_j_says()
        {
            var install = NewInstall("8.1.0.11111", "key1");
            var cache = NewFolder();
            Directory.CreateDirectory(Path.Combine(cache, "key1"));
            File.WriteAllText(Path.Combine(cache, "key1", "common.j"), "not the game's common.j");
            var log = new StringWriter { NewLine = "\n" };

            GameVersionCheck.Warn(log, false, install, cache);

            Assert.StartsWith("warning: the installed game is 8.1.0.11111, but Moonwell's natives and standard object values were made from ", log.ToString());
            Assert.Contains("a native the patch added is missing from the C# API", log.ToString());
        }

        [Fact]
        public void once_says_it_for_the_first_build_only()
        {
            var install = NewInstall("8.2.0.22222", "key2");
            var cache = NewFolder();
            var log = new StringWriter { NewLine = "\n" };

            GameVersionCheck.Warn(log, true, install, cache);
            var first = log.ToString();
            GameVersionCheck.Warn(log, true, install, cache);
            GameVersionCheck.Warn(log, true, install, cache);

            Assert.Contains("8.2.0.22222", first);
            Assert.Equal(first, log.ToString());

            GameVersionCheck.Warn(log, false, install, cache);
            Assert.Equal(first + first, log.ToString());
        }

        public void Dispose()
        {
            foreach (var folder in temporaryFolders)
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private string NewFolder()
        {
            var folder = Path.Combine(Path.GetTempPath(), "moonwell-build-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            temporaryFolders.Add(folder);
            return folder;
        }

        private string NewInstall(string version, string key)
        {
            var folder = NewFolder();
            File.WriteAllText(Path.Combine(folder, ".build.info"), $"Branch!STRING:0|Active!DEC:1|Build Key!HEX:16|Version!STRING:0\neu|1|{key}|{version}\n");
            return folder;
        }
    }
}
