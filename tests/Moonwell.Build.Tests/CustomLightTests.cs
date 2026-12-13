using Moonwell.MapFiles;

namespace Moonwell.Build.Tests
{
    /// <summary>The custom light World Editor 3.0's Light Editor saves in war3map.w3l: the terrain light's model is the script's first <c>SetDayNightModels</c> argument.</summary>
    [Collection("Builds 1")]
    public sealed class CustomLightTests : IDisposable
    {
        private const string Model = "1067db77-5b50-4a5c-8b62-8008c4529a51.mdl";
        private const string UnitModel = "a8ba8c8a-8e72-46c3-b518-e76aeaa3de38.mdl";
        private const string Stock = @"Environment\\DNC\\DNCLordaeron\\DNCLordaeronTerrain\\DNCLordaeronTerrain.mdl";
        private const string StockUnit = @"Environment\\DNC\\DNCLordaeron\\DNCLordaeronUnit\\DNCLordaeronUnit.mdl";

        private readonly TestFolders folders;

        public CustomLightTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_custom_terrain_light_is_the_first_model_the_main_gives_and_the_stock_unit_model_stays()
        {
            var project = ProjectWithLight(terrain: true);

            var map = SourceMap.Open(project, Settings(), TextWriter.Null);

            Assert.Contains($@"call SetDayNightModels( ""{Model}"", ""{StockUnit}"" )", new ScriptBuilder().Build(map));
        }

        [Fact]
        public void with_no_custom_light_on_the_main_has_the_tilesets_two_models()
        {
            foreach (var project in new[] { ProjectWithLight(terrain: false), MapProject.Find(folders.TemporaryCopyOfSample()) })
            {
                var map = SourceMap.Open(project, Settings(), TextWriter.Null);

                Assert.Contains($@"call SetDayNightModels( ""{Stock}"", ""{StockUnit}"" )", new ScriptBuilder().Build(map));
            }
        }

        [Fact]
        public void with_no_war3map_w3l_the_build_is_as_before()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            File.Delete(Path.Combine(project.MapFolder, LightFile.FileName));
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(), log);

            Assert.Contains($@"call SetDayNightModels( ""{Stock}"", ""{StockUnit}"" )", new ScriptBuilder().Build(map));
            Assert.DoesNotContain("custom light", log.ToString());
        }

        [Fact]
        public void the_map_classs_lighting_wins_and_the_log_notes_that_the_custom_light_is_replaced()
        {
            var project = ProjectWithLight(terrain: true);
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(light: 'D'), log);

            var main = new ScriptBuilder().Build(map);
            Assert.Contains("DNCDungeonTerrain", main);
            Assert.DoesNotContain(Model, main);
            Assert.Contains($"note: the map's custom light from World Editor's Light Editor (terrain {Model}) is replaced by the map class's lighting Dungeon", log.ToString());
        }

        [Fact]
        public void a_map_class_lighting_with_no_custom_light_on_adds_no_note()
        {
            var project = ProjectWithLight(terrain: false);
            var log = new StringWriter();

            SourceMap.Open(project, Settings(light: 'D'), log);

            Assert.DoesNotContain("custom light", log.ToString());
        }

        [Fact]
        public void a_custom_light_whose_model_is_missing_stops_the_build_naming_the_files()
        {
            var project = ProjectWithLight(terrain: true);
            File.Delete(Path.Combine(project.MapFolder, Model));

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, Settings(), TextWriter.Null));

            Assert.Contains($@"map\war3map.w3l", error.Message);
            Assert.Contains(Model, error.Message);
            Assert.Contains("save the map in World Editor", error.Message);
        }

        [Fact]
        public void the_model_is_not_needed_when_the_map_class_replaces_the_light()
        {
            var project = ProjectWithLight(terrain: true);
            File.Delete(Path.Combine(project.MapFolder, Model));

            SourceMap.Open(project, Settings(light: 'D'), TextWriter.Null);
        }

        [Theory]
        [InlineData(4, "version 4")]
        [InlineData(-1, "")]
        public void a_file_this_version_cannot_read_is_noted_and_the_light_is_not_applied(int version, string named)
        {
            var project = ProjectWithLight(terrain: true);
            var path = Path.Combine(project.MapFolder, LightFile.FileName);
            var bytes = File.ReadAllBytes(path);
            if (version >= 0)
            {
                bytes[4] = (byte)version;
            }
            else
            {
                bytes = bytes[..10];
            }

            File.WriteAllBytes(path, bytes);
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(), log);

            Assert.Contains($@"note: map\war3map.w3l", log.ToString());
            Assert.Contains(named, log.ToString());
            Assert.Contains("custom light from World Editor's Light Editor is not applied", log.ToString());
            Assert.Contains($@"call SetDayNightModels( ""{Stock}"", ""{StockUnit}"" )", new ScriptBuilder().Build(map));
            Stage.WriteWithoutObjects(project, WithScript(map), TextWriter.Null);
            Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(project.StagedFolder, LightFile.FileName)));
        }

        [Fact]
        public void the_files_reach_the_staged_map_unchanged_and_the_editors_import_entry_keeps_its_flag()
        {
            var project = ProjectWithLight(terrain: true);
            var imp = Path.Combine(project.MapFolder, ImportList.FileName);
            var editors = ImportBytes(Model);
            File.WriteAllBytes(imp, editors);
            var map = WithScript(SourceMap.Open(project, Settings(), TextWriter.Null));

            Stage.WriteWithoutObjects(project, map, TextWriter.Null);

            foreach (var file in new[] { LightFile.FileName, Model })
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(project.MapFolder, file)), File.ReadAllBytes(Path.Combine(project.StagedFolder, file)));
            }

            // The sample's assets add an import of Moonwell's own (flag 0x0D); the editor's entry stays as it was, with 0x15.
            var written = File.ReadAllBytes(Path.Combine(project.StagedFolder, ImportList.FileName));
            Assert.Equal(editors[8..], written[8..editors.Length]);
            Assert.Contains(Model, ImportList.Paths(Path.Combine(project.StagedFolder, ImportList.FileName)));
            Assert.Equal(2, BitConverter.ToInt32(written, 4));
            Assert.Equal(0x0D, written[8 + 1 + Model.Length + 1]);
        }

        [Fact]
        public void a_custom_unit_light_alone_is_the_second_model_and_the_stock_terrain_model_stays()
        {
            var project = ProjectWithLight(terrain: false, unit: true);

            var map = SourceMap.Open(project, Settings(), TextWriter.Null);

            Assert.Contains($@"call SetDayNightModels( ""{Stock}"", ""{UnitModel}"" )", new ScriptBuilder().Build(map));
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void both_lights_on_give_both_models_as_the_editors_own_script_does_whatever_the_one_light_setting(bool single)
        {
            var project = ProjectWithLight(terrain: true, unit: true, single: single);

            var map = SourceMap.Open(project, Settings(), TextWriter.Null);

            // The editor's own line for the same files (two saves of one map).
            Assert.Contains($@"call SetDayNightModels( ""{Model}"", ""{UnitModel}"" )", new ScriptBuilder().Build(map));
        }

        [Fact]
        public void a_unit_light_whose_model_is_missing_stops_the_build_naming_it()
        {
            var project = ProjectWithLight(terrain: false, unit: true);
            File.Delete(Path.Combine(project.MapFolder, UnitModel));

            var error = Assert.Throws<BuildException>(() => SourceMap.Open(project, Settings(), TextWriter.Null));

            Assert.Contains("custom unit light", error.Message);
            Assert.Contains(UnitModel, error.Message);
        }

        [Fact]
        public void the_map_classs_lighting_replaces_both_lights_and_the_note_names_both_models()
        {
            var project = ProjectWithLight(terrain: true, unit: true);
            var log = new StringWriter();

            var map = SourceMap.Open(project, Settings(light: 'D'), log);

            var main = new ScriptBuilder().Build(map);
            Assert.DoesNotContain(Model, main);
            Assert.DoesNotContain(UnitModel, main);
            Assert.Contains($"(terrain {Model} and unit {UnitModel}) is replaced by the map class's lighting Dungeon", log.ToString());
        }

        [Fact]
        public void the_import_list_keeps_the_editors_entries_with_flag_0x1D_when_moonwell_adds_its_own()
        {
            var project = ProjectWithLight(terrain: true, unit: true);
            var editors = ImportBytes(0x1D, UnitModel, Model);
            File.WriteAllBytes(Path.Combine(project.MapFolder, ImportList.FileName), editors);

            Stage.WriteWithoutObjects(project, WithScript(SourceMap.Open(project, Settings(), TextWriter.Null)), TextWriter.Null);

            var written = File.ReadAllBytes(Path.Combine(project.StagedFolder, ImportList.FileName));
            Assert.Equal(3, BitConverter.ToInt32(written, 4));
            Assert.Equal(editors[8..], written[8..editors.Length]);
            Assert.Equal(0x0D, written[editors.Length]);
        }

        // war3map.imp, version 1, with one entry of flag 0x15 at the path, as the editor writes a file at a path of its own.
        private static byte[] ImportBytes(string path) => ImportBytes(0x15, path);

        private static byte[] ImportBytes(byte flag, params string[] paths)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(1);
            writer.Write(paths.Length);
            foreach (var path in paths)
            {
                writer.Write(flag);
                writer.Write(System.Text.Encoding.ASCII.GetBytes(path));
                writer.Write((byte)0);
            }

            return stream.ToArray();
        }

        private static War3Net.Build.Map WithScript(War3Net.Build.Map map)
        {
            map.Script = "-- script";
            return map;
        }

        // A copy of the Sample whose map folder holds the Light Editor's file, with the terrain light and the unit light on or off,
        // and both models.
        private MapProject ProjectWithLight(bool terrain, bool unit = false, bool single = false)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var file = LightFile.Empty();
            file.UnitModelPath = UnitModel;
            file.TerrainModelPath = Model;
            file.UnitCustomLightValue = unit ? 1 : 0;
            file.TerrainCustomLightValue = terrain ? 1 : 0;
            file.SingleLightValue = single ? 1 : 0;
            File.WriteAllBytes(Path.Combine(project.MapFolder, LightFile.FileName), file.ToBytes());
            File.WriteAllText(Path.Combine(project.MapFolder, Model), "FormatVersion 1800\n");
            File.WriteAllText(Path.Combine(project.MapFolder, UnitModel), "FormatVersion 1800\n");
            return project;
        }

        private static MapSettings Settings(char? light = null)
        {
            return new MapSettings("Sample.SampleMap", "Sample map", "Moonwell", "Built by the tests.", "Any", LightEnvironment: light is { } letter ? letter : null);
        }
    }
}
