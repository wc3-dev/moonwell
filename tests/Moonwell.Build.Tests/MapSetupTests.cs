using War3Net.Build.Info;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's slots and teams, read on .NET and written into the map's war3map.w3i (decision 198).</summary>
    [Collection("Builds 4")]
    public sealed class MapSetupTests : IDisposable
    {
        private const string Teams =
            "        public static readonly Team West = new Team(\"West\") { SharedVision = true };\n"
            + "        public static readonly Team East = new Team(\"East\") { SharedControl = true, AlliedVictory = true };\n";

        private readonly TestFolders folders;

        public MapSetupTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        [Fact]
        public void slots_replace_the_players_and_forces()
        {
            var folder = SampleWithSlots(
                "Slots.Add(new Slot(5, East, Controller.Computer, Race.Undead) { Name = \"The Scourge\" }, new Slot(0, West, Controller.User), new Slot(2, East, Controller.User, Race.Orc));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            var info = SourceMap.Open(project, settings, log).Info!;

            Assert.Equal(new[] { new TeamSetting("East", false, true, true), new TeamSetting("West", true, false) }, settings.Teams);
            Assert.Equal(new SlotSetting(5, 0, 1, 2, "The Scourge"), settings.Slots![0]);
            Assert.Equal(new SlotSetting(0, 1, 0, -1, ""), settings.Slots[1]);

            Assert.Equal(new[] { 0, 2, 5 }, info.Players.Select(player => player.Id));
            var first = info.Players[0];
            Assert.Equal(PlayerController.User, first.Controller);
            Assert.Equal(PlayerRace.Selectable, first.Race);
            Assert.Equal(PlayerFlags.FixedStartPosition | PlayerFlags.RaceSelectable, first.Flags);
            Assert.Equal("Player 1", first.Name);
            Assert.Equal(new System.Numerics.Vector2(128, -896), first.StartPosition);
            Assert.Equal(PlayerRace.Orc, info.Players[1].Race);
            Assert.Equal(PlayerController.Computer, info.Players[2].Controller);
            Assert.Equal("The Scourge", info.Players[2].Name);

            Assert.Equal(2, info.Forces.Count);
            Assert.Equal("East", info.Forces[0].Name);
            Assert.Equal(ForceFlags.Allied | ForceFlags.ShareUnitControl | ForceFlags.AlliedVictory, info.Forces[0].Flags);
            Assert.Equal((1 << 2) | (1 << 5), (int)info.Forces[0].Players);
            Assert.Equal(ForceFlags.Allied | ForceFlags.ShareVision, info.Forces[1].Flags);
            Assert.Equal(1, (int)info.Forces[1].Players);
            Assert.True(info.MapFlags.HasFlag(MapFlags.UseCustomForces | MapFlags.FixedPlayerSettingsForCustomForces));
            Assert.Contains("note: slot 5 has no start location", log.ToString());
        }

        [Fact]
        public void two_teams_of_one_name_are_two_teams_and_the_build_notes_which_slots_hold_each()
        {
            var folder = SampleWithSlots(
                "Slots.Add(new Slot(0, new Team(\"T0\"), Controller.User), new Slot(1, new Team(\"T0\"), Controller.User), new Slot(2, new Team(\"T0\"), Controller.User), new Slot(3, East, Controller.User), new Slot(4, East, Controller.User));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            SourceMap.Open(project, settings, log);

            Assert.Equal(new[] { "T0", "T0", "T0", "East" }, settings.Teams!.Select(team => team.Name));
            Assert.Contains("note: 3 teams are named \"T0\": slot 0, and slot 1, and slot 2, one each. Players of different teams are enemies; for allies, make the team once", log.ToString());
            Assert.DoesNotContain("East\"", log.ToString());
        }

        [Fact]
        public void a_team_given_to_several_slots_and_teams_of_other_names_are_not_noted()
        {
            var folder = SampleWithSlots(
                "Slots.Add(new Slot(0, West, Controller.User), new Slot(1, West, Controller.User), new Slot(2, East, Controller.User));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            SourceMap.Open(project, settings, log);

            Assert.DoesNotContain("teams are named", log.ToString());
        }

        [Fact]
        public void a_start_in_code_replaces_world_editors()
        {
            var folder = SampleWithSlots(
                "var middle = new StartLocation(64, 512); Slots.Add(new Slot(0, West, Controller.User) { Start = middle }, new Slot(5, East, Controller.Computer) { Start = middle }, new Slot(1, East, Controller.User));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            var info = SourceMap.Open(project, settings, log).Info!;

            Assert.Equal(new System.Numerics.Vector2(64, 512), settings.Slots![0].Start);
            Assert.Null(settings.Slots[2].Start);
            Assert.Equal(new System.Numerics.Vector2(64, 512), info.Players[0].StartPosition);
            Assert.Equal(new System.Numerics.Vector2(64, 512), info.Players[2].StartPosition);
            Assert.NotEqual(new System.Numerics.Vector2(64, 512), info.Players[1].StartPosition);
            Assert.Contains("note: slot 0 has a start in code and a start location for Player 1 elsewhere", log.ToString());
            Assert.DoesNotContain("slot 5 has", log.ToString());
        }

        [Fact]
        public void a_start_in_code_where_world_editors_is_is_not_noted()
        {
            var folder = SampleWithSlots(
                "Slots.Add(new Slot(0, West, Controller.User) { Start = new StartLocation(128, -896) }, new Slot(1, East, Controller.User));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var info = SourceMap.Open(project, MapSettingsReader.Read(assembly, project), log).Info!;

            Assert.Equal(new System.Numerics.Vector2(128, -896), info.Players[0].StartPosition);
            Assert.DoesNotContain("slot 0 has", log.ToString());
        }

        [Fact]
        public void no_slots_keep_world_editors()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var settings = MapSettingsReader.Read(assembly, project);
            var info = SourceMap.Open(project, settings, TextWriter.Null).Info!;

            Assert.Empty(settings.Slots!);
            Assert.Equal(new[] { 0, 1, 2, 3, 11 }, info.Players.Select(player => player.Id));
            Assert.Equal(2, info.Forces.Count);
        }

        [Theory]
        [InlineData("Slots.Add(new Slot(24, West, Controller.User), new Slot(0, West, Controller.User));", "slot 24 is not one a person or a computer plays; slots go from 0 to 23")]
        [InlineData("Slots.Add(new Slot(1, West, Controller.User), new Slot(1, East, Controller.User));", "slot 1 is set up twice")]
        [InlineData("Slots.Add(new Slot(0, West, Controller.Creep), new Slot(1, West, Controller.User));", "slot 0 cannot be played by Creep; use User, Computer, Rescuable or Neutral")]
        [InlineData("Slots.Add(new Slot(0, West, Controller.User, Race.Demon), new Slot(1, West, Controller.User));", "slot 0 cannot play Demon; use Human, Orc, Undead, NightElf, or none for the player's pick")]
        public void a_slot_that_cannot_be_set_up_is_an_error(string slots, string message)
        {
            var project = MapProject.Find(SampleWithSlots(slots));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var error = Assert.Throws<BuildException>(() => MapSettingsReader.Read(assembly, project));

            Assert.Equal("Sample.SampleMap.Slots: " + message, error.Message);
        }

        [Fact]
        public void open_slots_write_the_players_of_a_melee_lobby()
        {
            var folder = SampleWithSlots("Slots.Open(4, new StartLocation(64, 512), new StartLocation(-64, -512));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            var info = SourceMap.Open(project, settings, log).Info!;

            Assert.All(settings.Slots!, slot => Assert.True(slot.Open));
            Assert.Empty(settings.Teams!);
            Assert.Equal(new[] { 0, 1, 2, 3 }, info.Players.Select(player => player.Id));
            Assert.All(info.Players, player =>
            {
                Assert.Equal(PlayerController.User, player.Controller);
                Assert.Equal(PlayerRace.Selectable, player.Race);
                Assert.Equal((PlayerFlags)0, player.Flags);
            });
            Assert.Equal(new System.Numerics.Vector2(64, 512), info.Players[0].StartPosition);
            Assert.Equal(new System.Numerics.Vector2(-64, -512), info.Players[1].StartPosition);
            var force = Assert.Single(info.Forces);
            Assert.Equal((ForceFlags)0, force.Flags);
            Assert.Equal(0b1111, (int)force.Players);
            Assert.False(info.MapFlags.HasFlag(MapFlags.UseCustomForces));
            Assert.False(info.MapFlags.HasFlag(MapFlags.FixedPlayerSettingsForCustomForces));
        }

        [Fact]
        public void an_open_slot_without_a_start_is_noted_as_a_fixed_one_is()
        {
            var folder = SampleWithSlots("Slots.Open(6, new StartLocation(64, 512));");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            SourceMap.Open(project, MapSettingsReader.Read(assembly, project), log);

            Assert.Contains("note: slot 5 has no start location", log.ToString());
            Assert.DoesNotContain("slot 0 has no start", log.ToString());
        }

        [Fact]
        public void open_slots_together_with_fixed_slots_are_refused_with_what_to_write()
        {
            var project = MapProject.Find(SampleWithSlots("Slots.Open(2); Slots.Add(new Slot(5, West, Controller.User));"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var error = Assert.Throws<BuildException>(() => MapSettingsReader.Read(assembly, project));

            Assert.StartsWith("Sample.SampleMap.Slots: Slots.Open and slots of new Slot(...) are together", error.Message);
            Assert.Contains("slot 5 is fixed", error.Message);
            Assert.Contains("write Slots.Open(count) alone", error.Message);
        }

        [Fact]
        public void an_open_start_outside_the_playable_area_is_refused()
        {
            var project = MapProject.Find(SampleWithSlots("Slots.Open(1, new StartLocation(90000, 0));"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var settings = MapSettingsReader.Read(assembly, project);

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, settings, TextWriter.Null));

            Assert.Contains("slot 0's start (90000, 0) lies outside the map's playable area", error.Message);
        }

        [Theory]
        [InlineData("Slots.Open(25);", "Slots.Open takes 1 to 24 players")]
        [InlineData("Slots.Open(0);", "Slots.Open takes 1 to 24 players")]
        [InlineData("Slots.Open(2, new StartLocation(0, 0), new StartLocation(1, 1), new StartLocation(2, 2));", "is given 3 start places")]
        [InlineData("Slots.Open(2); Slots.Open(2);", "is called with slots already in the list")]
        public void an_open_lobby_the_game_cannot_have_is_an_error_in_the_class(string slots, string message)
        {
            var project = MapProject.Find(SampleWithSlots(slots));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var error = Assert.Throws<BuildException>(() => MapSettingsReader.Read(assembly, project));

            Assert.Contains(message, error.Message);
        }

        [Fact]
        public void the_melee_flag_is_a_setting_of_the_class_that_the_build_notes()
        {
            var folder = SampleWithSlots("Melee = true; Slots.Open(2);");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            var info = SourceMap.Open(project, settings, log).Info!;

            Assert.True(settings.Melee);
            Assert.True(settings.MeleeSet);
            Assert.True(info.MapFlags.HasFlag(MapFlags.MeleeMap));
            Assert.Contains("note: the melee flag is set", log.ToString());
            Assert.Contains("reads the data set Default as Melee", log.ToString());
        }

        [Fact]
        public void a_class_that_sets_no_melee_flag_keeps_world_editors_and_says_nothing()
        {
            var project = MapProject.Find(SampleWithSlots("Slots.Open(2);"));
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var log = new StringWriter();

            var settings = MapSettingsReader.Read(assembly, project);
            SourceMap.Open(project, settings, log);

            Assert.False(settings.MeleeSet);
            Assert.DoesNotContain("melee flag", log.ToString());
        }

        [Fact]
        public void a_class_that_clears_the_melee_flag_of_world_editors_file_says_so()
        {
            var info = new MapInfo(MapInfoFormatVersion.v31) { MapFlags = MapFlags.MeleeMap | MapFlags.UseItemClassificationSystem };
            var log = new StringWriter();

            MapSetup.ApplyMelee(info, new MapSettings("Map", "", "", "", "", Melee: false, MeleeSet: true), log);

            Assert.False(info.MapFlags.HasFlag(MapFlags.MeleeMap));
            Assert.True(info.MapFlags.HasFlag(MapFlags.UseItemClassificationSystem));
            Assert.Contains("the melee flag World Editor set is cleared", log.ToString());
        }

        [Theory]
        [InlineData(false, "custom_v1", "custom_v1")]
        [InlineData(true, null, "custom_v1")]
        public void the_melee_flag_makes_the_default_data_set_read_the_melee_tables_but_the_file_says_default(bool melee, string? values, string? objects)
        {
            var data = GameData.Of(0, 1, melee);

            Assert.Equal(GameDataSet.Default, data.InfoSet);
            Assert.Equal(values, data.ValueSet);
            Assert.Equal(objects, data.ExistenceSet);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        // A copy of the Sample whose map class declares West and East and sets up the slots.
        private string SampleWithSlots(string slots)
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n"
                + Teams
                + "\n        public SampleMap()\n        {\n            Components.Add(new Hello());\n            "
                + slots
                + "\n        }\n    }\n}\n");
            return folder;
        }
    }
}
