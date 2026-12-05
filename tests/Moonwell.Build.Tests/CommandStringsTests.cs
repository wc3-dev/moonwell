using System.Text;
using Moonwell.GameData;
using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's command texts: read from the class, and written into the map's <c>Units\CommandStrings.txt</c>.</summary>
    [Collection("Builds 5")]
    public sealed class CommandStringsTests : IDisposable
    {
        // A stand-in for the game's file: CRLF lines, a section with a key left out, a comment, a section that is no button.
        private const string Standard =
            "[CmdMove]\r\nTip=Move\r\nUbertip=\"Orders units to move.\"\r\nHotkey=M\r\n\r\n"
            + "[CmdPurchase]\r\nTip=Sell Items\r\nHotkey=s\r\n\r\n"
            + "[CmdRally]\r\nTip=Set Rally Point\r\nUbertip=\"Orders units to attack move.\"\r\nHotkey=Y\r\n\r\n"
            + "[CmdCancel]\r\nTip=Cancel\r\nHotkey=27\r\nHotkey:custom,V0=512\r\n\r\n"
            + "//[CmdUnivAgi]\r\n//Tip=Increase Agility\r\n\r\n"
            + "[Errors]\r\nNofood=Not enough food.\r\n\r\n// A last comment";

        private readonly TestFolders folders;

        public CommandStringsTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void the_keys_set_are_replaced_and_every_other_line_stays_as_it_was()
        {
            var commands = new[] { new CommandButtonSetting("Rally", Tip: "Sync", Ubertip: "Sends new units to the target.") };

            var written = Text(CommandStrings.Replace(Bytes(Standard), commands, null));

            Assert.Equal(
                Standard.Replace("Tip=Set Rally Point", "Tip=Sync").Replace("\"Orders units to attack move.\"", "\"Sends new units to the target.\""),
                written);
        }

        [Fact]
        public void a_hotkey_replaces_the_hotkey_line_only_and_a_missing_key_is_added_after_the_sections_last_key()
        {
            var commands = new[] { new CommandButtonSetting("Cancel", Hotkey: "C"), new CommandButtonSetting("Purchase", Ubertip: "Buys things.") };

            var written = Text(CommandStrings.Replace(Bytes(Standard), commands, null));

            Assert.Equal(
                Standard.Replace("Hotkey=27\r\n", "Hotkey=C\r\n").Replace("Hotkey=s\r\n", "Hotkey=s\r\nUbertip=\"Buys things.\"\r\n"),
                written);
        }

        [Fact]
        public void a_section_the_file_does_not_have_is_added_at_the_end_in_the_files_line_breaks()
        {
            var commands = new[] { new CommandButtonSetting("Stop", Tip: "Halt", Hotkey: "H") };

            var written = Text(CommandStrings.Replace(Bytes(Standard), commands, null));

            Assert.Equal(Standard + "\r\n\r\n[CmdStop]\r\nTip=Halt\r\nHotkey=H\r\n", written);
            var lf = Text(CommandStrings.Replace(Bytes("[CmdMove]\nTip=Move\n"), commands, null));
            Assert.Equal("[CmdMove]\nTip=Move\n\n[CmdStop]\nTip=Halt\nHotkey=H\n", lf);
        }

        [Fact]
        public void a_text_outside_ascii_and_every_other_line_keep_their_bytes_and_a_bom_stays()
        {
            // Latin-1 in another line, as a file in the game's older locales may hold, and the UTF-8 mark.
            var file = new byte[] { 0xEF, 0xBB, 0xBF }.Concat(Encoding.Latin1.GetBytes("[CmdMove]\r\nTip=Flytta \xE5t\r\n\r\n[CmdRally]\r\nTip=Old\r\n")).ToArray();

            var written = CommandStrings.Replace(file, new[] { new CommandButtonSetting("Rally", Tip: "Samla över") }, null);

            var expected = new byte[] { 0xEF, 0xBB, 0xBF }
                .Concat(Encoding.Latin1.GetBytes("[CmdMove]\r\nTip=Flytta \xE5t\r\n\r\n[CmdRally]\r\nTip="))
                .Concat(Encoding.UTF8.GetBytes("Samla över"))
                .Concat(Encoding.Latin1.GetBytes("\r\n"))
                .ToArray();
            Assert.Equal(expected, written);
        }

        [Fact]
        public void a_name_with_a_comma_is_written_between_quotes()
        {
            var written = Text(CommandStrings.Replace(Bytes(Standard), new[] { new CommandButtonSetting("Rally", Tip: "Sync, now") }, null));

            Assert.Contains("[CmdRally]\r\nTip=\"Sync, now\"\r\n", written);
        }

        [Fact]
        public void a_value_that_replaces_a_different_one_in_the_maps_own_copy_is_noted_and_the_same_one_is_not()
        {
            var log = new StringWriter();
            var commands = new[] { new CommandButtonSetting("Rally", Tip: "Sync", Ubertip: "Orders units to attack move.", Hotkey: "Y") };

            CommandStrings.Replace(Bytes(Standard), commands, log);

            var notes = log.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Single(notes);
            Assert.Equal("note: the map's Units\\CommandStrings.txt sets [CmdRally] Tip to \"Set Rally Point\", which the map class's Commands.Rally.Tip replaces with \"Sync\"", notes[0].TrimEnd());
        }

        [Fact]
        public void the_maps_own_copy_is_the_start_and_the_assets_one_comes_before_the_maps_folder_one_and_the_game_is_not_read()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(Path.Combine(project.MapFolder, "Units"));
            File.WriteAllText(Path.Combine(project.MapFolder, @"Units\CommandStrings.txt"), "[CmdRally]\r\nTip=From the map\r\n");
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandStrings.txt"), "[CmdRally]\r\nTip=From the assets\r\nHotkey=Y\r\n");
            var log = new StringWriter();

            var path = CommandStrings.Write(project, new[] { new CommandButtonSetting("Rally", Tip: "Sync") }, log, () => throw new InvalidOperationException("the game is read"));

            Assert.Equal(@"Units\CommandStrings.txt", path);
            Assert.Equal("[CmdRally]\r\nTip=Sync\r\nHotkey=Y\r\n", File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            Assert.Contains("\"From the assets\"", log.ToString());
        }

        [Fact]
        public void a_map_with_no_copy_starts_from_the_games_file()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var path = CommandStrings.Write(project, new[] { new CommandButtonSetting("Rally", Tip: "Sync") }, log, () => Bytes(Standard));

            Assert.Equal(Standard.Replace("Tip=Set Rally Point", "Tip=Sync"), File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            Assert.Equal(string.Empty, log.ToString());
        }

        [Fact]
        public void a_game_that_cannot_be_read_stops_the_build_naming_the_setting()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandStrings.Write(project, new[] { new CommandButtonSetting("Rally", Tip: "Sync") }, TextWriter.Null, () => null));

            Assert.StartsWith("Commands: the map sets command texts", error.Message);
            Assert.Contains("assets\\", error.Message);
        }

        [Theory]
        [InlineData("Tip", "Two\nlines", "has a line break")]
        [InlineData("Ubertip", "Say \"hi\"", "has a double quote")]
        [InlineData("Hotkey", "Y\r", "has a line break")]
        public void a_text_the_file_cannot_hold_is_refused(string key, string value, string reason)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var setting = new CommandButtonSetting("Rally", key == "Tip" ? value : null, key == "Ubertip" ? value : null, key == "Hotkey" ? value : null);

            var error = Assert.Throws<BuildException>(() => CommandStrings.Write(project, new[] { setting }, TextWriter.Null, () => Bytes(Standard)));

            Assert.StartsWith($"Commands.Rally.{key} {reason}", error.Message);
        }

        [Fact]
        public void a_button_this_version_does_not_know_is_refused()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandStrings.Write(project, new[] { new CommandButtonSetting("Teleport", Tip: "Zap") }, TextWriter.Null, () => Bytes(Standard)));

            Assert.StartsWith("Commands.Teleport is no button", error.Message);
        }

        [Fact]
        public void the_map_class_has_one_setting_for_each_button_the_writer_knows()
        {
            var settings = typeof(CommandButtons).GetProperties().Select(property => property.Name).OrderBy(name => name, StringComparer.Ordinal);

            Assert.Equal(CommandStrings.Sections.Keys.OrderBy(name => name, StringComparer.Ordinal), settings);
            Assert.All(typeof(CommandButtons).GetProperties(), property => Assert.Equal(typeof(CommandButton), property.PropertyType));
        }

        [InstallFact]
        public void the_games_english_file_has_a_setting_for_every_button_section_and_each_with_its_tip()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var file = Text(game.ReadLocale("enUS", "units/commandstrings.txt")!);

            var sections = file.Split('\n')
                .Select(line => line.Trim())
                .Where(line => line.StartsWith("[Cmd", StringComparison.Ordinal))
                .Select(line => line.Trim('[', ']'))
                .OrderBy(name => name, StringComparer.Ordinal);
            Assert.Equal(CommandStrings.Sections.Values.OrderBy(name => name, StringComparer.Ordinal), sections);
            Assert.Contains("[CmdRally]\r\nTip=Set Rally Point\r\n", file);
        }

        [Fact]
        public void the_map_class_is_read_across_the_load_context_with_the_buttons_that_set_a_text()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Tip = \"Sync\", Ubertip = \"Sends units.\" };\n            Commands.Attack = new CommandButton();\n            Commands.AttackGround = new CommandButton { Hotkey = \"T\" };"));

            var settings = MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project);

            Assert.Equal(
                new[] { new CommandButtonSetting("AttackGround", Hotkey: "T"), new CommandButtonSetting("Rally", "Sync", "Sends units.") },
                settings.Commands);
        }

        [Fact]
        public void a_map_class_that_sets_none_reads_none()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);

            var settings = MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project);

            Assert.Empty(settings.Commands!);
        }

        [Fact]
        public void a_built_map_holds_the_file_over_its_own_copy_and_lists_it_as_an_import()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Tip = \"Sync\", Ubertip = \"Sends units.\" };"));
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandStrings.txt"), Standard);
            var log = new StringWriter();

            var built = MapBuild.Run(folder, new BuildOptions(), log);

            Assert.Equal(Standard.Replace("Tip=Set Rally Point", "Tip=Sync").Replace("\"Orders units to attack move.\"", "\"Sends units.\""), BuiltFile(built));
            Assert.Contains("Units\\CommandStrings.txt", ImportList.Paths(Path.Combine(project.StagedFolder, ImportList.FileName)));
            Assert.Contains("[CmdRally] Tip to \"Set Rally Point\"", log.ToString());
        }

        [InstallFact]
        public void a_built_map_with_no_copy_holds_the_games_file_with_the_rally_button_changed()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Tip = \"Sync\", Ubertip = \"Sends units.\" };"));
            using var game = GameFiles.Open(GameInstall.Require(null));
            var standard = Text(game.ReadLocale("enUS", "units/commandstrings.txt")!);

            var built = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            var written = BuiltFile(built);
            Assert.StartsWith("[CmdRally]\r\nTip=Sync\r\nUbertip=\"Sends units.\"", written[written.IndexOf("[CmdRally]", StringComparison.Ordinal)..]);
            Assert.Equal(standard.Length - written.Length, "Set Rally Point".Length - "Sync".Length + RallyUbertipLength(standard) - "Sends units.".Length);
            Assert.Contains("[CmdMove]\r\nTip=Move\r\n", written);
            Assert.Contains("[CmdStop]", written);
            Assert.EndsWith(standard[standard.IndexOf("[Errors]", StringComparison.Ordinal)..], written);
        }

        [Fact]
        public void a_map_that_sets_no_command_text_keeps_its_own_file_as_it_is_and_has_none_otherwise()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandStrings.txt"), Standard);

            var built = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            Assert.Equal(Standard, BuiltFile(built));
            File.Delete(Path.Combine(project.AssetsFolder, @"Units\CommandStrings.txt"));
            using var plain = MpqArchive.Open(MapBuild.Run(folder, new BuildOptions(), TextWriter.Null), true);
            Assert.False(plain.FileExists(@"Units\CommandStrings.txt"));
        }

        private static int RallyUbertipLength(string standard)
        {
            var start = standard.IndexOf("[CmdRally]", StringComparison.Ordinal);
            var line = standard[start..].Split("\r\n")[2];
            return line["Ubertip=\"".Length..^1].Length;
        }

        private static string BuiltFile(string built)
        {
            using var archive = MpqArchive.Open(built, true);
            using var stream = archive.OpenFile(@"Units\CommandStrings.txt");
            using var reader = new StreamReader(stream, new UTF8Encoding(false));
            return reader.ReadToEnd();
        }

        private static string MapClass(string commands)
        {
            return "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Name = \"Sample map\";\n            Components.Add(new Hello());\n"
                + "            " + commands + "\n"
                + "        }\n    }\n}\n";
        }

        private static byte[] Bytes(string text) => Encoding.Latin1.GetBytes(text);

        private static string Text(byte[] bytes) => Encoding.Latin1.GetString(bytes);
    }
}
