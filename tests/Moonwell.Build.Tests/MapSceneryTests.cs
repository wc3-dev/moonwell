using War3Net.Build.Info;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's playable area, lighting, sound environment and ambient sounds: written into the map info and the script's main.</summary>
    [Collection("Builds 4")]
    public sealed class MapSceneryTests : IDisposable
    {
        private readonly TestFolders folders;

        public MapSceneryTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_map_that_sets_nothing_keeps_the_info_and_the_main_world_editor_wrote()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var map = SourceMap.Open(project, Settings(), TextWriter.Null);
            var main = ScriptMain(map);

            Assert.Contains("call SetCameraBounds( -3328.0 + GetCameraMargin(CAMERA_MARGIN_LEFT), -3584.0 + GetCameraMargin(CAMERA_MARGIN_BOTTOM), 3328.0 - GetCameraMargin(CAMERA_MARGIN_RIGHT), 3072.0 - GetCameraMargin(CAMERA_MARGIN_TOP)", main);
            Assert.Contains(@"DNCLordaeronTerrain.mdl", main);
            Assert.Contains(@"call NewSoundEnvironment( ""Default"" )", main);
            Assert.Contains(@"call SetAmbientDaySound( ""LordaeronSummerDay"" )", main);
            Assert.Contains(@"call SetAmbientNightSound( ""LordaeronSummerNight"" )", main);
        }

        [Fact]
        public void the_playable_area_is_written_as_world_editor_writes_it_and_the_main_sets_the_camera_from_it()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(bounds: new CameraBoundsSetting(-2560, -2048, 2304, 2560)), log);

            var info = map.Info!;
            // The ground is -4096 to 4096 on both axes, 128 to a tile.
            Assert.Equal((12, 14, 16, 12), (info.CameraBoundsComplements!.Left, info.CameraBoundsComplements.Right, info.CameraBoundsComplements.Bottom, info.CameraBoundsComplements.Top));
            Assert.Equal((64 - 12 - 14, 64 - 16 - 12), (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight));
            // The camera bounds the game reads at its start: the area less the margins, 512 at the sides and 256 above and below.
            Assert.Equal(new System.Numerics.Vector2(-2048, -1792), info.CameraBounds.BottomLeft);
            Assert.Equal(new System.Numerics.Vector2(1792, 2304), info.CameraBounds.TopRight);
            Assert.Contains("call SetCameraBounds( -2560.0 + GetCameraMargin(CAMERA_MARGIN_LEFT), -2048.0 + GetCameraMargin(CAMERA_MARGIN_BOTTOM), 2304.0 - GetCameraMargin(CAMERA_MARGIN_RIGHT), 2560.0 - GetCameraMargin(CAMERA_MARGIN_TOP)", ScriptMain(map));
            Assert.Contains("note: the map's playable area -3328, -3584 to 3328, 3072 in World Editor", log.ToString());
        }

        [Fact]
        public void a_slot_with_no_start_starts_in_the_middle_of_the_new_playable_area()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var slots = new[] { new SlotSetting(20, 0, 0, 0, "") };
            var teams = new[] { new TeamSetting("T", false, false) };

            var map = SourceMap.Open(project, Settings(bounds: new CameraBoundsSetting(-2560, -2048, 2304, 2560)) with { Slots = slots, Teams = teams }, TextWriter.Null);

            Assert.Equal(new System.Numerics.Vector2(-128, 256), map.Info!.Players[0].StartPosition);
        }

        [Theory]
        [InlineData(-2500, -2048, 2304, 2560, "not a whole number of tiles from the ground's edge")]
        [InlineData(-4224, -2048, 2304, 2560, "past the ground")]
        [InlineData(-2560, -2048, -2560, 2560, "has no width or height")]
        [InlineData(-128, -128, 128, 128, "too small")]
        public void a_playable_area_the_game_cannot_use_stops_the_build(float left, float bottom, float right, float top, string reason)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, Settings(bounds: new CameraBoundsSetting(left, bottom, right, top)), TextWriter.Null));

            Assert.StartsWith("Sample.SampleMap.CameraBounds ", error.Message);
            Assert.Contains(reason, error.Message);
        }

        [Fact]
        public void lighting_and_sound_environment_go_into_the_info_and_the_main()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(light: 'D', environment: "Dungeon"), log);

            Assert.Equal(War3Net.Build.Common.Tileset.Dungeon, map.Info!.LightEnvironment);
            Assert.Equal("Dungeon", map.Info.SoundEnvironment);
            var main = ScriptMain(map);
            Assert.Contains(@"DNCDungeonTerrain.mdl", main);
            Assert.DoesNotContain(@"DNCLordaeronTerrain", main);
            Assert.Contains(@"call NewSoundEnvironment( ""Dungeon"" )", main);
            // The ambient sounds are the tileset's, which the info keeps.
            Assert.Contains(@"call SetAmbientDaySound( ""LordaeronSummerDay"" )", main);
        }

        [Theory]
        [InlineData(1, SupportedModes.SD)]
        [InlineData(3, SupportedModes.SD | SupportedModes.HD)]
        [InlineData(4, SupportedModes.DE)]
        [InlineData(7, SupportedModes.SD | SupportedModes.HD | SupportedModes.DE)]
        public void supported_graphics_go_into_the_info_and_none_keeps_the_source_maps(int graphics, SupportedModes expected)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var kept = SourceMap.Open(project, Settings(), TextWriter.Null).Info!.SupportedModes;

            var map = SourceMap.Open(project, Settings() with { SupportedGraphics = graphics }, TextWriter.Null);

            Assert.Equal(expected, map.Info!.SupportedModes);
            Assert.Equal(kept, SourceMap.Open(project, Settings(), TextWriter.Null).Info!.SupportedModes);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(8)]
        public void supported_graphics_that_name_no_mode_stop_the_build(int graphics)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, Settings() with { SupportedGraphics = graphics }, TextWriter.Null));

            Assert.StartsWith("Sample.SampleMap.SupportedGraphics is ", error.Message);
        }

        [Fact]
        public void masked_partly_visible_goes_into_the_info_flags_and_none_keeps_the_source_maps()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var kept = SourceMap.Open(project, Settings(), TextWriter.Null).Info!.MapFlags;

            var on = new StringWriter();
            var partly = SourceMap.Open(project, Settings() with { MaskedPartlyVisible = true }, on).Info!.MapFlags;
            var solid = SourceMap.Open(project, Settings() with { MaskedPartlyVisible = false }, TextWriter.Null).Info!.MapFlags;

            Assert.True(partly.HasFlag(MapFlags.MaskedAreasArePartiallyVisible));
            Assert.False(solid.HasFlag(MapFlags.MaskedAreasArePartiallyVisible));
            Assert.Equal(kept & ~MapFlags.MaskedAreasArePartiallyVisible, partly & ~MapFlags.MaskedAreasArePartiallyVisible);
            Assert.Equal(kept & ~MapFlags.MaskedAreasArePartiallyVisible, solid & ~MapFlags.MaskedAreasArePartiallyVisible);
            Assert.Equal(!kept.HasFlag(MapFlags.MaskedAreasArePartiallyVisible), on.ToString().Contains("replaced by the map class's True"));
        }

        [Theory]
        [InlineData(64, PlayerRaceHud.Selectable)]
        [InlineData(128, PlayerRaceHud.Forsaken)]
        [InlineData(2, PlayerRaceHud.Orc)]
        [InlineData(0, (PlayerRaceHud)0)]
        public void the_hud_race_goes_into_the_info_and_none_set_keeps_the_source_maps(int race, PlayerRaceHud expected)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var kept = SourceMap.Open(project, Settings(), TextWriter.Null).Info!.RaceHud;

            var info = SourceMap.Open(project, Settings() with { HudRace = race }, TextWriter.Null).Info!;

            Assert.Equal(expected, info.RaceHud);
            Assert.Equal(kept, SourceMap.Open(project, Settings(), TextWriter.Null).Info!.RaceHud);
        }

        [Fact]
        public void a_hud_race_that_is_none_the_game_knows_stops_the_build()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, Settings() with { HudRace = 5 }, TextWriter.Null));

            Assert.StartsWith("Sample.SampleMap.HudRace is 5", error.Message);
        }
        [Fact]
        public void the_ambient_sounds_are_set_in_the_main_and_an_empty_one_keeps_the_tilesets()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var map = SourceMap.Open(project, Settings(ambientDay: "DungeonDay"), TextWriter.Null);

            var main = ScriptMain(map);
            Assert.Contains(@"call SetAmbientDaySound( ""DungeonDay"" )", main);
            Assert.Contains(@"call SetAmbientNightSound( ""LordaeronSummerNight"" )", main);
            // Only the main differs: a map opened with none set again has the tileset's.
            Assert.Contains(@"call SetAmbientDaySound( ""LordaeronSummerDay"" )", ScriptMain(SourceMap.Open(project, Settings(), TextWriter.Null)));
        }

        [Fact]
        public void the_map_class_is_read_across_the_load_context()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Components.Add(new Hello());\n"
                + "            CameraBounds = new CameraBounds(-2560, -2048, 2304, 2560);\n"
                + "            LightEnvironment = Moonwell.LightEnvironment.Dungeon;\n"
                + "            SoundEnvironment = Moonwell.SoundEnvironment.Lake;\n"
                + "            AmbientSounds = new AmbientSounds { Night = \"DungeonNight\" };\n"
                + "            SupportedGraphics = GraphicsModes.Classic | GraphicsModes.DefinitiveEdition;\n"
                + "            MaskedPartlyVisible = true;\n"
                + "            HudRace = Moonwell.HudRace.Forsaken;\n"
                + "            CooldownScale = 0.72f;\n"
                + "            KeepPathing = true;\n"
                + "            OrderedDictionaries = true;\n"
                + "            Cliffs.Add(Cliff.AtLevel(-256, -128, 256, 128, 4, 1665950513));\n"
                + "            Cliffs.Add(Cliff.OnRamp(0, 0, 128, 128));\n"
                + "            StockAssets = Moonwell.StockAssets.Classic;\n"
                + "        }\n    }\n}\n");

            var settings = MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project);

            Assert.Equal(new CameraBoundsSetting(-2560, -2048, 2304, 2560), settings.CameraBounds);
            Assert.Equal((int)'D', settings.LightEnvironment);
            Assert.Equal("lake", settings.SoundEnvironment);
            Assert.Equal(string.Empty, settings.AmbientDaySound);
            Assert.Equal("DungeonNight", settings.AmbientNightSound);
            Assert.Equal(5, settings.SupportedGraphics);
            Assert.True(settings.MaskedPartlyVisible);
            Assert.Equal(128, settings.HudRace);
            Assert.Equal(0.72f, settings.CooldownScale);
            Assert.True(settings.KeepPathing);
            Assert.True(settings.OrderedDictionaries);
            Assert.Equal(new[] { new CliffSetting(-256, -128, 256, 128, 4, 1665950513, null), new CliffSetting(0, 0, 128, 128, -1, 0, true) }, settings.Cliffs);
            Assert.Equal(1, settings.StockAssets);
        }

        private static string ScriptMain(War3Net.Build.Map map)
        {
            return new ScriptBuilder().Build(map);
        }

        private static MapSettings Settings(CameraBoundsSetting? bounds = null, int? light = null, string environment = "", string ambientDay = "", string ambientNight = "")
        {
            return new MapSettings("Sample.SampleMap", "Sample map", "Moonwell", "Built by the tests.", "Any", CameraBounds: bounds, LightEnvironment: light, SoundEnvironment: environment, AmbientDaySound: ambientDay, AmbientNightSound: ambientNight);
        }
    }
}
