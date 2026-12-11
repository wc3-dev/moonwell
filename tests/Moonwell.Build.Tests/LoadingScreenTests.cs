using System.Text;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's loading screen: the picture cut into the game's four textures, its model, and the map info (decision 412).</summary>
    [Collection("Builds 4")]
    public sealed class LoadingScreenTests : IDisposable
    {
        // The test pictures are four flat quarters: red top left, green top right, blue bottom left, white bottom right.
        private static readonly (byte R, byte G, byte B) Red = (255, 0, 0);
        private static readonly (byte R, byte G, byte B) Green = (0, 255, 0);
        private static readonly (byte R, byte G, byte B) Blue = (0, 0, 255);
        private static readonly (byte R, byte G, byte B) White = (255, 255, 255);

        private readonly TestFolders folders;

        public LoadingScreenTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        [Fact]
        public void the_model_is_four_flat_parts_with_the_textures_in_the_games_order()
        {
            var names = LoadingScreens.PieceNames;

            var model = MdxFile.Read(LoadingScreens.Model(names));

            Assert.Equal(new[] { "VERS", "MODL", "SEQS", "MTLS", "TEXS", "GEOS", "BONE", "PIVT" }, model.Tags);
            Assert.Equal(MdxFile.Version, MdxFile.U32(model.Get("VERS")!, 0));
            Assert.Equal(new[] { "LoadingScreen-BotLeft.blp", "LoadingScreen-BotRight.blp", "LoadingScreen-TopRight.blp", "LoadingScreen-TopLeft.blp" }, TexturePaths(model));

            // Each part is a quad of its quarter of the 4:3 frame, with the material of the same number.
            var geosets = model.Geosets();
            Assert.Equal(new[] { 0, 1, 2, 3 }, geosets.Select(part => part.Material));
            var frames = new[] { (0f, 0.4f, 0f, 0.2f), (0.4f, 0.8f, 0f, 0.2f), (0.4f, 0.8f, 0.2f, 0.6f), (0f, 0.4f, 0.2f, 0.6f) };
            var data = model.Get("GEOS")!;
            for (var part = 0; part < 4; part++)
            {
                var (x0, x1, y0, y1) = frames[part];
                // A part's size, then VRTX and its count, then the vertices.
                var vertices = (part * 372) + 12;
                Assert.Equal(new[] { x0, y1, 0f, x0, y0, 0f, x1, y1, 0f, x1, y0, 0f }, Enumerable.Range(0, 12).Select(i => Rounded(MdxFile.F32(data, vertices + (4 * i)))));
            }

            // One unshaded layer a material, its own texture, at full alpha; the material without FullResolution.
            var materials = model.Materials();
            Assert.Equal(4, materials.Count);
            var mtls = model.Get("MTLS")!;
            for (var material = 0; material < 4; material++)
            {
                Assert.Single(materials[material]);
                Assert.Equal(0u, MdxFile.U32(mtls, (material * 88) + 8));
                var layer = materials[material][0];
                Assert.Equal(1u, MdxFile.U32(mtls, layer + 8));
                Assert.Equal((uint)material, MdxFile.U32(mtls, layer + 12));
                Assert.Equal(1f, MdxFile.F32(mtls, layer + 24));
            }
        }

        [Fact]
        public void a_picture_is_cut_into_the_four_textures_beside_the_model_and_not_packed_itself()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-400x300.png", project, @"loading\Siege.png");

            Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting(@"loading\Siege.png", Texture: LoadingScreens.Pieces));

            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"loading\Siege.png")));
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"loading\Siege.blp")));
            Assert.Equal(TexturePaths(MdxFile.Read(File.ReadAllBytes(Path.Combine(project.StagedFolder, "LoadingScreen.mdx")))), LoadingScreens.PieceNames);
            AssertPiece(project, "BotLeft", 200, 150, Blue);
            AssertPiece(project, "BotRight", 200, 150, White);
            AssertPiece(project, "TopRight", 200, 150, Green);
            AssertPiece(project, "TopLeft", 200, 150, Red);

            var listed = ImportedPaths(project);
            Assert.Contains("LoadingScreen.mdx", listed);
            Assert.All(LoadingScreens.PieceNames, piece => Assert.Contains(piece, listed));
        }

        [Fact]
        public void an_odd_side_gives_the_left_and_top_pieces_the_extra_pixel_and_a_jpg_is_read_too()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-401x301.png", project, "Odd.png");

            Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting("Odd.png", Texture: LoadingScreens.Pieces));

            AssertPiece(project, "TopLeft", 201, 151, Red);
            AssertPiece(project, "TopRight", 200, 151, Green);
            AssertPiece(project, "BotLeft", 201, 150, Blue);
            AssertPiece(project, "BotRight", 200, 150, White);

            var jpg = MapProject.Find(folders.TemporaryCopyOfSample());
            CopyImage("loading-640x360.jpg", jpg, "Photo.jpg");
            Stage.WriteWithoutObjects(jpg, OpenWithPlaceholderScript(jpg), TextWriter.Null, loadingScreen: new LoadingScreenSetting("Photo.jpg", Texture: LoadingScreens.Pieces));
            AssertPiece(jpg, "TopLeft", 320, 180, Red, 24);
            AssertPiece(jpg, "BotRight", 320, 180, White, 24);
        }

        [Fact]
        public void a_picture_larger_than_2048_on_a_side_is_scaled_down_keeping_its_shape_and_noted()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-3000x1500.png", project, "Large.png");
            var log = new StringWriter();

            Stage.WriteWithoutObjects(project, map, log, loadingScreen: new LoadingScreenSetting("Large.png", Texture: LoadingScreens.Pieces));

            AssertPiece(project, "TopLeft", 1024, 512, Red);
            AssertPiece(project, "BotRight", 1024, 512, White);
            Assert.Contains(@"note: assets\Large.png is 3000x1500; a loading screen of four pieces holds at most 2048 pixels on a side, so it goes in at 2048x1024", log.ToString());
        }

        [Fact]
        public void every_mistake_of_a_loading_screen_is_named_in_one_list_and_no_map_is_written()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-200x300.png", project, "Small.png");
            File.WriteAllText(Path.Combine(project.AssetsFolder, "LoadingScreen.mdx"), "not a model");
            File.WriteAllText(Path.Combine(project.AssetsFolder, "LoadingScreen-TopLeft.blp"), "not a texture");

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting("Small.png")));

            Assert.Equal(
                string.Join(
                    Environment.NewLine,
                    @"assets\LoadingScreen-TopLeft.blp is where the build puts the loading screen's picture; rename or remove it",
                    @"assets\LoadingScreen.mdx is where the build puts the loading screen's model; rename or remove it",
                    @"assets\Small.png is 200x300; a loading screen's picture is at least 256 pixels on each side, so use a larger one"),
                error.Message);
        }

        [Theory]
        [InlineData(@"loading\Missing.png", @"the map class's LoadingScreen names assets\loading\Missing.png, which is not there; put the picture there or fix its path")]
        [InlineData(@"loading\Siege.bmp", @"assets\loading\Siege.bmp is no PNG, JPG or DDS; a loading screen's picture is one of the three")]
        [InlineData(@"loading\Broken.png", @"assets\loading\Broken.png is not a picture the build can read")]
        public void a_picture_that_is_not_there_or_not_read_is_refused_naming_it(string picture, string message)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "loading"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, @"loading\Siege.bmp"), "BM");
            if (picture.EndsWith("Broken.png", StringComparison.Ordinal))
            {
                // Only as the picture: any other PNG in the assets is packed as a texture, which would refuse it too.
                File.WriteAllText(Path.Combine(project.AssetsFolder, picture), "not a picture");
            }

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting(picture)));

            Assert.StartsWith(message, error.Message);
            Assert.DoesNotContain(Environment.NewLine, error.Message);
        }

        [Fact]
        public void a_loading_screen_without_an_assets_folder_is_refused()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.Delete(project.AssetsFolder, true);
            var map = OpenWithPlaceholderScript(project);

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting("Siege.png")));

            Assert.Equal(@"the map class's LoadingScreen names assets\Siege.png, which is not there; put the picture there or fix its path", error.Message);
        }

        [Fact]
        public void the_map_info_names_the_model_and_the_texts_and_an_empty_text_is_a_space_that_hides_it()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var log = new StringWriter();

            var info = SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png", "The siege", string.Empty, "Hold the walls.\nTwenty waves.")), log).Info!;

            Assert.Equal(-1, info.LoadingScreenBackgroundNumber);
            Assert.Equal("LoadingScreen.mdx", info.LoadingScreenPath);
            Assert.Equal("The siege", info.LoadingScreenTitle);
            Assert.Equal(" ", info.LoadingScreenSubtitle);
            Assert.Equal("Hold the walls.\nTwenty waves.", info.LoadingScreenText);
            Assert.DoesNotContain("loading screen in World Editor", log.ToString());

            var written = SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png")), TextWriter.Null).Info!;
            Assert.Equal((" ", " ", " "), (written.LoadingScreenTitle, written.LoadingScreenSubtitle, written.LoadingScreenText));
        }

        [Fact]
        public void a_loading_screen_world_editor_set_is_kept_unless_the_map_class_sets_one_and_then_replaced_with_a_note()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            WriteWorldEditorScreen(project, 2, string.Empty, "Old title", "Old subtitle", "Old text");

            var kept = SourceMap.Open(project, Settings(null), TextWriter.Null).Info!;
            Assert.Equal((2, string.Empty, "Old title", "Old subtitle", "Old text"), (kept.LoadingScreenBackgroundNumber, kept.LoadingScreenPath, kept.LoadingScreenTitle, kept.LoadingScreenSubtitle, kept.LoadingScreenText));

            var log = new StringWriter();
            var replaced = SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png", "New title")), log).Info!;
            Assert.Equal((-1, "LoadingScreen.mdx", "New title", " ", " "), (replaced.LoadingScreenBackgroundNumber, replaced.LoadingScreenPath, replaced.LoadingScreenTitle, replaced.LoadingScreenSubtitle, replaced.LoadingScreenText));
            Assert.Contains("note: the map's loading screen in World Editor (the game's screen 2, \"Old title\") is replaced by the map class's", log.ToString());

            WriteWorldEditorScreen(project, -1, @"war3mapImported\Old.mdx", string.Empty, string.Empty, string.Empty);
            var imported = new StringWriter();
            SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png")), imported);
            Assert.Contains(@"note: the map's loading screen in World Editor (war3mapImported\Old.mdx) is replaced by the map class's", imported.ToString());
        }

        [Fact]
        public void a_hud_race_is_kept_and_its_emblem_over_the_loading_screen_is_noted()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            WriteHudRace(project, PlayerRaceHud.Forsaken);

            var log = new StringWriter();
            var info = SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png")), log).Info!;

            Assert.Equal(PlayerRaceHud.Forsaken, info.RaceHud);
            Assert.Contains("note: the map's HUD race Forsaken draws its emblem over the loading screen; set the map class's HudRace to Selectable or None (or the HUD race in World Editor) for the picture alone", log.ToString());

            var without = new StringWriter();
            SourceMap.Open(project, Settings(null), without);
            Assert.DoesNotContain("HUD race", without.ToString());

            // Selectable and none draw no emblem (seen).
            foreach (var race in new[] { PlayerRaceHud.Selectable, (PlayerRaceHud)0 })
            {
                WriteHudRace(project, race);
                var none = new StringWriter();
                SourceMap.Open(project, Settings(new LoadingScreenSetting("Siege.png")), none);
                Assert.DoesNotContain("HUD race", none.ToString());
            }
        }

        [Fact]
        public void a_map_class_sets_its_loading_screen_and_the_built_map_has_it()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Name = \"Sample map\";\n            Components.Add(new Hello());\n"
                + "            LoadingScreen = new LoadingScreen(@\"loading\\Siege.png\") { Title = \"The siege\", Text = \"|cffffcc00Hold|r the walls.\" };\n"
                + "        }\n    }\n}\n");
            var project = MapProject.Find(folder);
            CopyImage("loading-400x300.png", project, @"loading\Siege.png");

            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            Assert.Equal(new LoadingScreenSetting(@"loading\Siege.png", "The siege", string.Empty, "|cffffcc00Hold|r the walls."), MapSettingsReader.Read(assembly, project).LoadingScreen);

            var built = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            using var archive = MpqArchive.Open(built, true);
            // One BLP, the default.
            Assert.True(archive.FileExists("LoadingScreen.mdx"));
            Assert.True(archive.FileExists("LoadingScreen.blp"));
            Assert.All(LoadingScreens.PieceNames, piece => Assert.False(archive.FileExists(piece), piece));
            Assert.False(archive.FileExists(@"loading\Siege.png"));
            Assert.False(archive.FileExists(@"loading\Siege.blp"));
            using var reader = new BinaryReader(archive.OpenFile("war3map.w3i"));
            var info = reader.ReadMapInfo();
            Assert.Equal((-1, "LoadingScreen.mdx", "The siege", " ", "|cffffcc00Hold|r the walls."), (info.LoadingScreenBackgroundNumber, info.LoadingScreenPath, info.LoadingScreenTitle, info.LoadingScreenSubtitle, info.LoadingScreenText));
        }

        [Fact]
        public void a_loading_screen_without_a_picture_is_an_error_of_the_map_class()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Components.Add(new Hello());\n            LoadingScreen = new LoadingScreen(\" \");\n        }\n    }\n}\n");
            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);

            var error = Assert.Throws<BuildException>(() => MapSettingsReader.Read(assembly, project));

            Assert.Equal("Sample.SampleMap.LoadingScreen names no picture; give the path of a PNG or JPG in assets\\", error.Message);
        }

        [Fact]
        public void the_model_of_one_texture_is_one_part_across_the_frame_at_full_resolution()
        {
            var model = MdxFile.Read(LoadingScreens.Model(new[] { "LoadingScreen.blp" }));

            Assert.Equal(new[] { "LoadingScreen.blp" }, TexturePaths(model));
            Assert.Single(model.Geosets());
            var data = model.Get("GEOS")!;
            Assert.Equal(new[] { 0f, 0.6f, 0f, 0f, 0f, 0f, 0.8f, 0.6f, 0f, 0.8f, 0f, 0f }, Enumerable.Range(0, 12).Select(i => Rounded(MdxFile.F32(data, 12 + (4 * i)))));

            // The material's FullResolution flag, which a texture over 1024 needs to draw.
            Assert.Equal(0x20u, MdxFile.U32(model.Get("MTLS")!, 8));
        }

        [Fact]
        public void a_picture_as_one_blp_is_written_whole_with_the_one_part_model()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-3000x1500.png", project, "Large.png");
            var log = new StringWriter();

            Stage.WriteWithoutObjects(project, map, log, loadingScreen: new LoadingScreenSetting("Large.png", Texture: LoadingScreens.Blp));

            using (var blp = new War3Net.Drawing.Blp.BlpFile(File.OpenRead(Path.Combine(project.StagedFolder, "LoadingScreen.blp"))))
            {
                var pixels = blp.GetPixels(0, out var width, out var height);
                Assert.Equal((3000, 1500), (width, height));
                AssertColour(pixels, (375 * 3000) + 750, Red, 8);
                AssertColour(pixels, (1125 * 3000) + 2250, White, 8);
            }

            Assert.Equal(new[] { "LoadingScreen.blp" }, TexturePaths(MdxFile.Read(File.ReadAllBytes(Path.Combine(project.StagedFolder, "LoadingScreen.mdx")))));
            Assert.All(LoadingScreens.PieceNames, piece => Assert.False(File.Exists(Path.Combine(project.StagedFolder, piece))));
            Assert.DoesNotContain("note:", log.ToString());
            Assert.Contains("LoadingScreen.blp", ImportedPaths(project));
        }

        [Fact]
        public void a_picture_as_one_dds_is_dxt1_with_every_mipmap()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-401x301.png", project, "Odd.png");

            Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting("Odd.png", Texture: LoadingScreens.Dds));

            var bytes = File.ReadAllBytes(Path.Combine(project.StagedFolder, "LoadingScreen.dds"));
            Assert.Equal((401, 301, (string?)null), DdsFiles.Check(bytes));
            Assert.Equal("DXT1", Encoding.ASCII.GetString(bytes, 84, 4));

            // 401x301 halves to 1x1 in eight steps; each level holds 8 bytes for each block of 4x4.
            Assert.Equal(9u, BitConverter.ToUInt32(bytes, 28));
            Assert.Equal(128 + new[] { (401, 301), (200, 150), (100, 75), (50, 37), (25, 18), (12, 9), (6, 4), (3, 2), (1, 1) }.Sum(size => ((size.Item1 + 3) / 4) * ((size.Item2 + 3) / 4) * 8), bytes.Length);

            // DXT1 keeps 5 bits of red and blue and 6 of green, so a flat quarter comes back within a few steps.
            var (width, _, pixels) = Images.ReadGame(bytes, "LoadingScreen.dds");
            AssertColour(pixels, (75 * width) + 100, Red, 8);
            AssertColour(pixels, (75 * width) + 300, Green, 8);
            AssertColour(pixels, (225 * width) + 100, Blue, 8);
            AssertColour(pixels, (225 * width) + 300, White, 8);
        }

        [Fact]
        public void a_dds_of_the_projects_own_goes_in_as_it_is_and_one_the_game_does_not_show_is_refused()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            var own = Path.Combine(project.AssetsFolder, @"loading\Own.dds");
            DdsFiles.WriteDxt1(own, 512, 256, new byte[512 * 256 * 4]);

            Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting(@"loading\Own.dds"));

            Assert.Equal(File.ReadAllBytes(own), File.ReadAllBytes(Path.Combine(project.StagedFolder, "LoadingScreen.dds")));
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"loading\Own.dds")));
            Assert.Equal(new[] { "LoadingScreen.dds" }, TexturePaths(MdxFile.Read(File.ReadAllBytes(Path.Combine(project.StagedFolder, "LoadingScreen.mdx")))));

            // Uncompressed, as the game's draws stayed black; and asked for as a BLP.
            var bytes = File.ReadAllBytes(own);
            BitConverter.GetBytes(0x41u).CopyTo(bytes, 80);
            File.WriteAllBytes(own, bytes);
            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting(@"loading\Own.dds", Texture: LoadingScreens.Pieces)));
            Assert.Equal(
                string.Join(
                    Environment.NewLine,
                    @"assets\loading\Own.dds is a DDS, which goes in as it is, and the map class's LoadingScreen asks for four pieces; leave Texture out, or give a PNG or JPG",
                    @"assets\loading\Own.dds is an uncompressed DDS; the game shows a DXT1 or DXT5 one as a loading screen (an uncompressed one stayed black), so save it as DXT1 or DXT5"),
                error.Message);

            // Without mipmaps.
            DdsFiles.WriteDxt1(own, 512, 256, new byte[512 * 256 * 4]);
            bytes = File.ReadAllBytes(own);
            BitConverter.GetBytes(1u).CopyTo(bytes, 28);
            File.WriteAllBytes(own, bytes);
            error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, loadingScreen: new LoadingScreenSetting(@"loading\Own.dds")));
            Assert.Equal(@"assets\loading\Own.dds has no mipmaps; save it with them, as the game's own DDS files and the ones seen to show as a loading screen have", error.Message);
        }

        [Fact]
        public void a_texture_the_map_class_asks_for_is_read_and_one_it_does_not_know_is_an_error()
        {
            var folder = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(folder);
            WriteMapClass(folder, "LoadingScreen = new LoadingScreen(\"Siege.png\") { Texture = LoadingTexture.Dds };");
            Assert.Equal(new LoadingScreenSetting("Siege.png", Texture: LoadingScreens.Dds), MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project).LoadingScreen);

            WriteMapClass(folder, "LoadingScreen = new LoadingScreen(\"Siege.png\") { Texture = (LoadingTexture)7 };");
            var error = Assert.Throws<BuildException>(() => MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project));
            Assert.Equal("Sample.SampleMap.LoadingScreen.Texture is 7, which this version of Moonwell does not know; use Blp, Pieces or Dds", error.Message);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        private static void WriteMapClass(string folder, string loadingScreen)
        {
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Components.Add(new Hello());\n            " + loadingScreen + "\n        }\n    }\n}\n");
        }

        // A pixel of blue, green, red and alpha (four bytes from its index) within the slack of the colour.
        private static void AssertColour(byte[] pixels, int pixel, (byte R, byte G, byte B) colour, int slack)
        {
            var at = pixel * 4;
            Assert.InRange(pixels[at + 2], Math.Max(0, colour.R - slack), Math.Min(255, colour.R + slack));
            Assert.InRange(pixels[at + 1], Math.Max(0, colour.G - slack), Math.Min(255, colour.G + slack));
            Assert.InRange(pixels[at], Math.Max(0, colour.B - slack), Math.Min(255, colour.B + slack));
        }

        private static MapSettings Settings(LoadingScreenSetting? loadingScreen)
        {
            return new MapSettings("Sample.SampleMap", "Sample map", "Moonwell", "Built by the tests.", "Any", LoadingScreen: loadingScreen);
        }

        private static War3Net.Build.Map OpenWithPlaceholderScript(MapProject project)
        {
            var map = SourceMap.Open(project, Settings(null), TextWriter.Null);
            map.Script = "-- script";
            return map;
        }

        // Sets the loading screen of the copy's war3map.w3i as World Editor writes one: a screen of the game's by its number, or a model's path.
        private static void WriteWorldEditorScreen(MapProject project, int number, string path, string title, string subtitle, string text)
        {
            var file = Path.Combine(project.MapFolder, MapInfo.FileName);
            MapInfo info;
            using (var reader = new BinaryReader(File.OpenRead(file)))
            {
                info = reader.ReadMapInfo();
            }

            info.LoadingScreenBackgroundNumber = number;
            info.LoadingScreenPath = path;
            info.LoadingScreenTitle = title;
            info.LoadingScreenSubtitle = subtitle;
            info.LoadingScreenText = text;
            using var stream = File.Create(file);
            using var writer = new BinaryWriter(stream);
            writer.Write(info);
        }

        private static void WriteHudRace(MapProject project, PlayerRaceHud race)
        {
            var file = Path.Combine(project.MapFolder, MapInfo.FileName);
            MapInfo info;
            using (var reader = new BinaryReader(File.OpenRead(file)))
            {
                info = reader.ReadMapInfo();
            }

            info.RaceHud = race;
            using var stream = File.Create(file);
            using var writer = new BinaryWriter(stream);
            writer.Write(info);
        }

        private static void CopyImage(string fixture, MapProject project, string relative)
        {
            var target = Path.Combine(project.AssetsFolder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), fixture), target);
        }

        // A piece's size and its colour at its middle, within what JPEG loses (more for a JPG read first).
        private static void AssertPiece(MapProject project, string piece, int width, int height, (byte R, byte G, byte B) colour, int slack = 8)
        {
            using var blp = new War3Net.Drawing.Blp.BlpFile(File.OpenRead(Path.Combine(project.StagedFolder, $"LoadingScreen-{piece}.blp")));
            var pixels = blp.GetPixels(0, out var actualWidth, out var actualHeight);
            Assert.Equal((width, height), (actualWidth, actualHeight));
            var middle = (((height / 2) * width) + (width / 2)) * 4;
            Assert.InRange(pixels[middle + 2], Math.Max(0, colour.R - slack), Math.Min(255, colour.R + slack));
            Assert.InRange(pixels[middle + 1], Math.Max(0, colour.G - slack), Math.Min(255, colour.G + slack));
            Assert.InRange(pixels[middle], Math.Max(0, colour.B - slack), Math.Min(255, colour.B + slack));
        }

        private static List<string> TexturePaths(MdxFile model)
        {
            var data = model.Get("TEXS")!;
            return Enumerable.Range(0, data.Length / 268).Select(i => Encoding.ASCII.GetString(data, (i * 268) + 4, 260).TrimEnd('\0')).ToList();
        }

        private static List<string> ImportedPaths(MapProject project)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(project.StagedFolder, ImportList.FileName)));
            return reader.ReadImportedFiles().Files.Select(file => file.FullPath).ToList();
        }

        private static float Rounded(float value)
        {
            return MathF.Round(value, 4);
        }
    }
}
