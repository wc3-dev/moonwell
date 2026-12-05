using System.Text;
using Moonwell.GameData;
using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's command button places and art: read from the class, and written into the map's <c>Units\CommandFunc.txt</c> and <c>war3mapSkin.txt</c>.</summary>
    [Collection("Builds 5")]
    public sealed class CommandButtonPlacesTests : IDisposable
    {
        // A stand-in for the game's file: CRLF lines, the key spelt two ways, a section with no place, a comment, a shared art name.
        private const string Func =
            "[CmdMove]\r\nArt=CommandMove\r\nButtonpos=0,0\r\n\r\n"
            + "[CmdAttack]\r\nArt=CommandAttack\r\nButtonpos=3,0\r\n\r\n"
            + "[CmdCancel]\r\nArt=CommandCancel\r\nButtonPos=3,2\r\n\r\n"
            + "[CmdRally]\r\nArt=CommandRally\r\nButtonpos=3,1\r\nPlacementModel=UI\\Feedback\\RallyPoint\\RallyPoint.mdl\r\n\r\n"
            + "[CmdPatrol]\r\nArt=CommandPatrol\r\n\r\n"
            + "//[CmdUnivAgi]\r\n//Art=\r\n//Buttonpos=2,0\r\n";

        private const string Skin =
            "// The map's skin\r\n[CustomSkin]\r\nToolTipBackground=UI\\Tip.blp\r\nCommandMove=ReplaceableTextures\\CommandButtons\\BTNOld.blp\r\n\r\n[Other]\r\nCommandMove=Kept\r\n";

        private readonly TestFolders folders;

        public CommandButtonPlacesTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_place_replaces_the_buttonpos_line_in_the_spelling_it_has_and_every_other_line_stays_as_it_was()
        {
            var commands = new[] { new CommandButtonSetting("Move", Column: 2, Row: 1), new CommandButtonSetting("Cancel", Column: 1, Row: 0) };

            var written = Text(CommandFunc.Replace(Bytes(Func), commands, null));

            Assert.Equal(Func.Replace("Buttonpos=0,0", "Buttonpos=2,1").Replace("ButtonPos=3,2", "ButtonPos=1,0"), written);
        }

        [Fact]
        public void a_button_with_no_place_line_gets_one_after_the_sections_last_key()
        {
            var written = Text(CommandFunc.Replace(Bytes(Func), new[] { new CommandButtonSetting("Patrol", Column: 0, Row: 1) }, null));

            Assert.Equal(Func.Replace("Art=CommandPatrol\r\n", "Art=CommandPatrol\r\nButtonpos=0,1\r\n"), written);
        }

        [Fact]
        public void a_place_that_replaces_a_different_one_in_the_maps_own_copy_is_noted_and_the_same_one_is_not()
        {
            var log = new StringWriter();

            CommandFunc.Replace(Bytes(Func), new[] { new CommandButtonSetting("Move", Column: 0, Row: 0), new CommandButtonSetting("Attack", Column: 1, Row: 1) }, log);

            var notes = log.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
            Assert.Single(notes);
            Assert.Equal("note: the map's Units\\CommandFunc.txt sets [CmdAttack] Buttonpos to \"3,0\", which the map class's Commands.Attack.Column and Row replace with \"1,1\"", notes[0].TrimEnd());
        }

        [Fact]
        public void a_button_the_file_has_no_section_for_stops_the_build_naming_it()
        {
            var error = Assert.Throws<BuildException>(() => CommandFunc.Replace(Bytes(Func), new[] { new CommandButtonSetting("BuildNaga", Column: 0, Row: 2) }, null));

            Assert.StartsWith("Commands.BuildNaga sets a place, but Units\\CommandFunc.txt has no [CmdBuildNaga] section", error.Message);
        }

        [Fact]
        public void the_maps_own_copy_is_the_start_and_the_assets_one_comes_before_the_maps_folder_one_and_the_game_is_not_read()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(Path.Combine(project.MapFolder, "Units"));
            File.WriteAllText(Path.Combine(project.MapFolder, @"Units\CommandFunc.txt"), "[CmdMove]\r\nButtonpos=1,1\r\n");
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandFunc.txt"), "[CmdMove]\r\nArt=CommandMove\r\nButtonpos=2,2\r\n");
            var log = new StringWriter();

            var path = CommandFunc.Write(project, new[] { new CommandButtonSetting("Move", Column: 0, Row: 0) }, log, () => throw new InvalidOperationException("the game is read"));

            Assert.Equal(@"Units\CommandFunc.txt", path);
            Assert.Equal("[CmdMove]\r\nArt=CommandMove\r\nButtonpos=0,0\r\n", File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            Assert.Contains("\"2,2\"", log.ToString());
        }

        [Fact]
        public void a_map_with_no_copy_starts_from_the_games_file()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var path = CommandFunc.Write(project, new[] { new CommandButtonSetting("Attack", Column: 1, Row: 2) }, log, () => Bytes(Func));

            Assert.Equal(Func.Replace("Buttonpos=3,0", "Buttonpos=1,2"), File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            Assert.Equal(string.Empty, log.ToString());
        }

        [Fact]
        public void no_file_is_written_when_no_button_sets_a_place_even_with_texts_and_art_set()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var commands = new[] { new CommandButtonSetting("Attack", Tip: "Hit", Art: @"ReplaceableTextures\CommandButtons\BTNStop.blp") };

            var path = CommandFunc.Write(project, commands, TextWriter.Null, () => throw new InvalidOperationException("the game is read"));

            Assert.Null(path);
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"Units\CommandFunc.txt")));
        }

        [Fact]
        public void a_game_that_cannot_be_read_stops_the_build_naming_the_setting()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandFunc.Write(project, new[] { new CommandButtonSetting("Move", Column: 0, Row: 0) }, TextWriter.Null, () => null));

            Assert.StartsWith("Commands: the map sets command places", error.Message);
            Assert.Contains("assets\\", error.Message);
        }

        [Theory]
        [InlineData(4, 0, "Commands.Rally.Column is 4; the command card's columns are 0 to 3 from the left")]
        [InlineData(-1, 0, "Commands.Rally.Column is -1; the command card's columns are 0 to 3 from the left")]
        [InlineData(0, 3, "Commands.Rally.Row is 3; the command card's rows are 0 to 2 from the top")]
        [InlineData(0, -1, "Commands.Rally.Row is -1; the command card's rows are 0 to 2 from the top")]
        public void a_place_off_the_card_is_refused_naming_the_button(int column, int row, string message)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandFunc.Write(project, new[] { new CommandButtonSetting("Rally", Column: column, Row: row) }, TextWriter.Null, () => Bytes(Func)));

            Assert.Equal(message, error.Message);
        }

        [Theory]
        [InlineData(true, "Commands.Rally.Column is set without Row")]
        [InlineData(false, "Commands.Rally.Row is set without Column")]
        public void a_column_without_a_row_and_a_row_without_a_column_are_refused(bool column, string reason)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var setting = new CommandButtonSetting("Rally", Column: column ? 1 : null, Row: column ? null : 1);

            var error = Assert.Throws<BuildException>(() => CommandFunc.Write(project, new[] { setting }, TextWriter.Null, () => Bytes(Func)));

            Assert.StartsWith(reason, error.Message);
        }

        [Fact]
        public void a_button_the_places_writer_does_not_know_is_refused()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandFunc.Write(project, new[] { new CommandButtonSetting("Teleport", Column: 0, Row: 0) }, TextWriter.Null, () => Bytes(Func)));

            Assert.StartsWith("Commands.Teleport is no button", error.Message);
        }

        [Fact]
        public void art_is_set_in_the_custom_skin_section_by_the_buttons_key_and_every_other_line_stays_as_it_was()
        {
            var commands = new[] { new CommandButtonSetting("Move", Art: @"ReplaceableTextures\CommandButtons\BTNStop.blp") };

            var written = Text(CommandSkin.Replace(Bytes(Skin), commands, null));

            Assert.Equal(Skin.Replace("BTNOld.blp", "BTNStop.blp"), written);
        }

        [Fact]
        public void an_art_key_the_skin_section_lacks_is_added_after_its_last_key_and_a_new_file_gets_the_games_line_breaks()
        {
            var commands = new[] { new CommandButtonSetting("Stop", Art: @"Art\Stop.blp") };

            var added = Text(CommandSkin.Replace(Bytes(Skin), commands, null));
            var created = Text(CommandSkin.Replace(Array.Empty<byte>(), commands, null));

            Assert.Equal(Skin.Replace("BTNOld.blp\r\n", "BTNOld.blp\r\nCommandStop=Art\\Stop.blp\r\n"), added);
            Assert.Equal("[CustomSkin]\r\nCommandStop=Art\\Stop.blp\r\n", created);
        }

        [Theory]
        [InlineData("Move", "CommandMove")]
        [InlineData("Attack", "CommandAttack")]
        [InlineData("AttackGround", "CommandAttackGround")]
        [InlineData("Stop", "CommandStop")]
        [InlineData("HoldPosition", "CommandHoldPosition")]
        [InlineData("Patrol", "CommandPatrol")]
        [InlineData("Rally", "CommandRally")]
        [InlineData("SelectSkill", "CommandNewSkill")]
        [InlineData("Purchase", "CommandPurchase")]
        [InlineData("Cancel", "CommandCancel")]
        [InlineData("CancelBuild", "CommandCancel")]
        [InlineData("CancelTrain", "CommandCancel")]
        [InlineData("CancelRevive", "CommandCancel")]
        [InlineData("Build", "CommandBasicStruct")]
        [InlineData("BuildHuman", "CommandBasicStructHuman")]
        [InlineData("BuildOrc", "CommandBasicStructOrc")]
        [InlineData("BuildNightElf", "CommandBasicStructNightElf")]
        [InlineData("BuildUndead", "CommandBasicStructUndead")]
        public void each_button_sets_the_skin_key_its_section_in_the_games_file_names(string button, string key)
        {
            var written = Text(CommandSkin.Replace(Array.Empty<byte>(), new[] { new CommandButtonSetting(button, Art: "A.blp") }, null));

            Assert.Equal($"[CustomSkin]\r\n{key}=A.blp\r\n", written);
        }

        [Fact]
        public void art_that_replaces_a_different_one_in_the_maps_own_copy_is_noted_and_the_same_one_is_not()
        {
            var log = new StringWriter();
            var commands = new[] { new CommandButtonSetting("Move", Art: @"ReplaceableTextures\CommandButtons\BTNOld.blp"), new CommandButtonSetting("Stop", Art: "New.blp") };

            CommandSkin.Replace(Bytes(Skin), commands, log);

            Assert.Equal(string.Empty, log.ToString());
            CommandSkin.Replace(Bytes(Skin), new[] { new CommandButtonSetting("Move", Art: "Other.blp") }, log);
            Assert.Equal("note: the map's war3mapSkin.txt sets [CustomSkin] CommandMove to \"ReplaceableTextures\\CommandButtons\\BTNOld.blp\", which the map class's Commands.Move.Art replaces with \"Other.blp\"", log.ToString().TrimEnd());
        }

        [Fact]
        public void the_maps_own_skin_file_is_the_start_with_the_assets_one_first_and_a_map_with_none_gets_a_new_one()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            File.WriteAllText(Path.Combine(project.MapFolder, "war3mapSkin.txt"), "[CustomSkin]\r\nCommandMove=FromMap.blp\r\n");
            Directory.CreateDirectory(project.AssetsFolder);
            File.WriteAllText(Path.Combine(project.AssetsFolder, "war3mapSkin.txt"), "[CustomSkin]\r\nCommandMove=FromAssets.blp\r\nToolTipBorder=B.blp\r\n");

            var path = CommandSkin.Write(project, new[] { new CommandButtonSetting("Move", Art: "New.blp") }, TextWriter.Null);

            Assert.Equal("war3mapSkin.txt", path);
            Assert.Equal("[CustomSkin]\r\nCommandMove=New.blp\r\nToolTipBorder=B.blp\r\n", File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            File.Delete(Path.Combine(project.AssetsFolder, "war3mapSkin.txt"));
            File.Delete(Path.Combine(project.MapFolder, "war3mapSkin.txt"));
            CommandSkin.Write(project, new[] { new CommandButtonSetting("Move", Art: "New.blp") }, TextWriter.Null);
            Assert.Equal("[CustomSkin]\r\nCommandMove=New.blp\r\n", File.ReadAllText(Path.Combine(project.StagedFolder, "war3mapSkin.txt")));
        }

        [Fact]
        public void a_build_button_art_is_written_and_warned_about_and_a_move_art_is_not_warned_about()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var path = CommandSkin.Write(project, new[] { new CommandButtonSetting("Build", Art: "B.blp") }, log);

            Assert.Equal("[CustomSkin]\r\nCommandBasicStruct=B.blp\r\n", File.ReadAllText(Path.Combine(project.StagedFolder, path!)));
            Assert.Equal("warning: Commands.Build.Art does nothing in the game (seen under the Orc HUD, 12-05): the game keeps its own build pictures; the key is written anyway", log.ToString().TrimEnd());

            var moveLog = new StringWriter();
            CommandSkin.Write(project, new[] { new CommandButtonSetting("Move", Art: "M.blp") }, moveLog);
            Assert.Equal(string.Empty, moveLog.ToString());
        }

        [Fact]
        public void no_skin_file_is_written_when_no_button_sets_art()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var path = CommandSkin.Write(project, new[] { new CommandButtonSetting("Move", Tip: "Go", Column: 0, Row: 0) }, TextWriter.Null);

            Assert.Null(path);
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, "war3mapSkin.txt")));
        }

        [Fact]
        public void the_four_cancel_buttons_share_one_picture_so_the_same_art_is_fine_and_different_art_is_refused_naming_both()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(project.StagedFolder);

            CommandSkin.Write(project, new[] { new CommandButtonSetting("Cancel", Art: "X.blp"), new CommandButtonSetting("CancelTrain", Art: "x.blp") }, TextWriter.Null);
            var error = Assert.Throws<BuildException>(() =>
                CommandSkin.Write(project, new[] { new CommandButtonSetting("Cancel", Art: "X.blp"), new CommandButtonSetting("CancelTrain", Art: "Y.blp") }, TextWriter.Null));

            Assert.Equal("Commands.Cancel.Art and Commands.CancelTrain.Art differ, but the game draws both buttons from one picture (CommandCancel); set one picture for them", error.Message);
        }

        [Fact]
        public void the_naga_workers_build_button_has_no_picture_to_set()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandSkin.Write(project, new[] { new CommandButtonSetting("BuildNaga", Art: "A.blp") }, TextWriter.Null));

            Assert.StartsWith("Commands.BuildNaga.Art cannot be set", error.Message);
        }

        [Theory]
        [InlineData("", "is empty")]
        [InlineData("  ", "is empty")]
        [InlineData("A\nB.blp", "has a line break")]
        [InlineData("\"A.blp\"", "has a double quote")]
        public void art_that_the_file_cannot_hold_is_refused(string art, string reason)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CommandSkin.Write(project, new[] { new CommandButtonSetting("Move", Art: art) }, TextWriter.Null));

            Assert.StartsWith("Commands.Move.Art " + reason, error.Message);
        }

        [Fact]
        public void the_map_class_has_a_picture_key_for_each_button_but_the_naga_workers()
        {
            Assert.Equal(
                CommandStrings.Sections.Keys.Where(name => name != "BuildNaga").OrderBy(name => name, StringComparer.Ordinal),
                CommandSkin.Keys.Keys.OrderBy(name => name, StringComparer.Ordinal));
        }

        [InstallFact]
        public void the_games_file_has_a_place_and_the_skin_key_for_each_button_it_names_and_the_skin_file_gives_each_key_a_path()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var func = Text(game.Read("units/commandfunc.txt")!);
            var skins = Text(game.Read("ui/war3skins.txt")!);

            foreach (var (button, section) in CommandStrings.Sections.Where(pair => pair.Key != "BuildNaga"))
            {
                var body = func[func.IndexOf("[" + section + "]", StringComparison.Ordinal)..].Split("\r\n\r\n")[0];
                Assert.Matches(@"(?mi)^Buttonpos=[0-3],[0-2]\r?$", body);
                Assert.Contains("Art=" + CommandSkin.Keys[button] + "\r\n", body);
                Assert.Matches(@"(?m)^" + CommandSkin.Keys[button] + @"=ReplaceableTextures\\CommandButtons\\", skins);
            }

            Assert.DoesNotContain("[CmdBuildNaga]", func);
            var metadata = Text(game.Read("ui/skinmetadata.slk")!);
            Assert.All(CommandSkin.Keys.Values.Distinct(), key => Assert.Contains("K\"" + key + "\"", metadata));
        }

        [Fact]
        public void the_map_class_is_read_across_the_load_context_with_the_places_and_art_it_sets()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Column = 2, Row = 1, Art = \"A.blp\" };\n            Commands.Move = new CommandButton { Tip = \"Go\" };\n            Commands.Stop = new CommandButton();"));

            var settings = MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project);

            Assert.Equal(
                new[] { new CommandButtonSetting("Move", "Go"), new CommandButtonSetting("Rally", Column: 2, Row: 1, Art: "A.blp") },
                settings.Commands);
        }

        [Fact]
        public void a_built_map_holds_the_places_over_its_own_copy_and_the_art_and_lists_the_file_as_an_import_but_not_the_skin()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Column = 2, Row = 1, Art = \"A.blp\" };"));
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandFunc.txt"), Func);

            var built = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            Assert.Equal(Func.Replace("Buttonpos=3,1", "Buttonpos=2,1"), BuiltFile(built, @"Units\CommandFunc.txt"));
            Assert.Equal("[CustomSkin]\r\nCommandRally=A.blp\r\n", BuiltFile(built, "war3mapSkin.txt"));
            var imports = ImportList.Paths(Path.Combine(project.StagedFolder, ImportList.FileName));
            Assert.Contains("Units\\CommandFunc.txt", imports);
            Assert.DoesNotContain("war3mapSkin.txt", imports);
            using var archive = MpqArchive.Open(built, true);
            Assert.False(archive.FileExists(@"Units\CommandStrings.txt"));
        }

        [Fact]
        public void a_map_that_sets_only_a_text_has_no_places_or_skin_file_and_one_that_sets_only_a_place_has_no_strings_file()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Units"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandStrings.txt"), "[CmdRally]\r\nTip=Set Rally Point\r\n");
            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Tip = \"Sync\" };"));

            var texts = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            using (var archive = MpqArchive.Open(texts, true))
            {
                Assert.True(archive.FileExists(@"Units\CommandStrings.txt"));
                Assert.False(archive.FileExists(@"Units\CommandFunc.txt"));
                Assert.False(archive.FileExists("war3mapSkin.txt"));
            }

            File.WriteAllText(Path.Combine(folder, "Map.cs"), MapClass("Commands.Rally = new CommandButton { Column = 0, Row = 0 };"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"Units\CommandFunc.txt"), Func);
            var places = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            Assert.Equal("[CmdRally]\r\nTip=Set Rally Point\r\n", BuiltFile(places, @"Units\CommandStrings.txt"));
            Assert.Contains("[CmdRally]\r\nArt=CommandRally\r\nButtonpos=0,0\r\n", BuiltFile(places, @"Units\CommandFunc.txt"));
        }

        private static string BuiltFile(string built, string path)
        {
            using var archive = MpqArchive.Open(built, true);
            using var stream = archive.OpenFile(path);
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
