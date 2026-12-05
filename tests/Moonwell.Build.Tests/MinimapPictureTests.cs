using War3Net.IO.Mpq;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's minimap picture: a PNG or JPG written over the map's <c>war3mapMap.blp</c> at the minimap's size.</summary>
    [Collection("Builds 4")]
    public sealed class MinimapPictureTests : IDisposable
    {
        // The test pictures are four flat quarters: red top left, green top right, blue bottom left, white bottom right.
        private static readonly (byte R, byte G, byte B) Red = (255, 0, 0);
        private static readonly (byte R, byte G, byte B) Green = (0, 255, 0);
        private static readonly (byte R, byte G, byte B) Blue = (0, 0, 255);
        private static readonly (byte R, byte G, byte B) White = (255, 255, 255);

        private readonly TestFolders folders;

        public MinimapPictureTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        [Theory]
        [InlineData("loading-400x300.png")]
        [InlineData("loading-3000x1500.png")]
        public void a_picture_is_scaled_over_the_minimap_and_neither_packed_itself_nor_imported(string fixture)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage(fixture, project, @"minimap\Siege.png");
            var log = new StringWriter();

            Stage.WriteWithoutObjects(project, map, log, minimapPicture: "minimap/Siege.png");

            AssertMinimap(File.ReadAllBytes(Path.Combine(project.StagedFolder, "war3mapMap.blp")));
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"minimap\Siege.png")));
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, @"minimap\Siege.blp")));
            Assert.DoesNotContain("war3mapMap", ImportList(project));
        }

        [Theory]
        [InlineData(64, 64, 0, 0, 256, 256)]
        [InlineData(52, 20, 0, 79, 256, 98)]
        [InlineData(20, 52, 79, 0, 98, 256)]
        [InlineData(480, 1, 0, 127, 256, 1)]
        public void the_playable_area_takes_the_middle_of_the_minimap_its_longer_side_across_it(int across, int up, int x, int y, int width, int height)
        {
            Assert.Equal((x, y, width, height), MinimapPictures.AreaPart(across, up));
        }

        [Fact]
        public void a_wide_maps_picture_goes_over_its_playable_area_with_black_above_and_below()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            map.Info!.PlayableMapAreaWidth = 52;
            map.Info.PlayableMapAreaHeight = 20;
            CopyImage("loading-400x300.png", project, "Siege.png");
            var log = new StringWriter();

            Stage.WriteWithoutObjects(project, map, log, minimapPicture: "Siege.png");

            var bytes = File.ReadAllBytes(Path.Combine(project.StagedFolder, "war3mapMap.blp"));
            var black = ((byte)0, (byte)0, (byte)0);
            AssertColours(bytes, (128, 40, black), (128, 216, black), (64, 104, Red), (192, 104, Green), (64, 152, Blue), (192, 152, White));
            Assert.Contains(@"note: assets\Siege.png is 400x300 and the playable area 52 by 20 tiles; the minimap's picture is stretched over the area, so give it the area's shape", log.ToString());
        }

        [Fact]
        public void a_picture_of_the_areas_shape_is_not_noted()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            map.Info!.PlayableMapAreaWidth = 52;
            map.Info.PlayableMapAreaHeight = 39;
            CopyImage("loading-400x300.png", project, "Siege.png");
            var log = new StringWriter();

            Stage.WriteWithoutObjects(project, map, log, minimapPicture: "Siege.png");

            Assert.DoesNotContain("minimap", log.ToString());
        }

        [Fact]
        public void without_a_picture_the_maps_own_minimap_is_kept()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var own = Path.Combine(project.MapFolder, "war3mapMap.blp");
            File.WriteAllBytes(own, new byte[] { 1, 2, 3 });
            var map = OpenWithPlaceholderScript(project);

            Stage.WriteWithoutObjects(project, map, TextWriter.Null, minimapPicture: string.Empty);

            Assert.Equal(new byte[] { 1, 2, 3 }, File.ReadAllBytes(Path.Combine(project.StagedFolder, "war3mapMap.blp")));
        }

        [Theory]
        [InlineData("Missing.png", @"the map class's MinimapPicture names assets\Missing.png, which is not there; put the picture there or fix its path")]
        [InlineData("Notes.txt", @"assets\Notes.txt is no PNG or JPG; the minimap's picture is one of the two")]
        [InlineData("Broken.png", @"assets\Broken.png is not a picture the build can read (")]
        public void a_picture_the_build_cannot_use_is_refused(string picture, string message)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            Directory.CreateDirectory(project.AssetsFolder);
            if (picture != "Missing.png")
            {
                // A file of its own, as another broken one in the assets would be refused with it.
                File.WriteAllText(Path.Combine(project.AssetsFolder, picture), "not a picture");
            }

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, minimapPicture: picture));

            Assert.StartsWith(message, error.Message);
        }

        [Theory]
        [InlineData("war3mapMap.blp")]
        [InlineData("war3mapMap.png")]
        public void an_asset_where_the_build_puts_the_picture_is_refused(string asset)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var map = OpenWithPlaceholderScript(project);
            CopyImage("loading-400x300.png", project, "Siege.png");
            CopyImage("loading-400x300.png", project, asset);

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, minimapPicture: "Siege.png"));

            Assert.Contains($@"assets\{asset} is where the build puts the map class's MinimapPicture; rename or remove it, or leave MinimapPicture out", error.Message);
        }

        [Fact]
        public void a_picture_without_an_assets_folder_is_refused()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.Delete(project.AssetsFolder, true);
            var map = OpenWithPlaceholderScript(project);

            var error = Assert.Throws<BuildException>(() => Stage.WriteWithoutObjects(project, map, TextWriter.Null, minimapPicture: "Siege.png"));

            Assert.Equal(@"the map class's MinimapPicture names assets\Siege.png, which is not there; put the picture there or fix its path", error.Message);
        }

        [Fact]
        public void a_map_class_sets_its_minimap_picture_and_the_built_map_has_it()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Components.Add(new Hello());\n            MinimapPicture = @\"minimap\\Siege.png\";\n        }\n    }\n}\n");
            var project = MapProject.Find(folder);
            CopyImage("loading-400x300.png", project, @"minimap\Siege.png");

            Assert.Equal(@"minimap\Siege.png", MapSettingsReader.Read(DotnetBuild.Run(project, false, TextWriter.Null), project).MinimapPicture);

            var built = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            using var archive = MpqArchive.Open(built, true);
            Assert.False(archive.FileExists(@"minimap\Siege.png"));
            Assert.False(archive.FileExists(@"minimap\Siege.blp"));
            using var minimap = new MemoryStream();
            using (var packed = archive.OpenFile("war3mapMap.blp"))
            {
                packed.CopyTo(minimap);
            }

            AssertMinimap(minimap.ToArray());
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        // A BLP1 of 256 by 256 with the picture's four quarters, within what JPEG loses.
        private static void AssertMinimap(byte[] bytes)
        {
            AssertColours(bytes, (64, 64, Red), (192, 64, Green), (64, 192, Blue), (192, 192, White));
        }

        private static void AssertColours(byte[] bytes, params (int X, int Y, (byte R, byte G, byte B) Colour)[] points)
        {
            Assert.Equal("BLP1"u8.ToArray(), bytes.Take(4));
            var (width, height, pixels) = Images.ReadBlp(bytes, "war3mapMap.blp");
            Assert.Equal((256, 256), (width, height));
            foreach (var (x, y, colour) in points)
            {
                var at = ((y * width) + x) * 4;
                Assert.InRange(pixels[at + 2], colour.R - 8, colour.R + 8);
                Assert.InRange(pixels[at + 1], colour.G - 8, colour.G + 8);
                Assert.InRange(pixels[at], colour.B - 8, colour.B + 8);
            }
        }

        private static War3Net.Build.Map OpenWithPlaceholderScript(MapProject project)
        {
            var map = SourceMap.Open(project, new MapSettings("Sample.SampleMap", "Sample map", "Moonwell", "Built by the tests.", "Any"), TextWriter.Null);
            map.Script = "-- script";
            return map;
        }

        private static void CopyImage(string fixture, MapProject project, string relative)
        {
            var target = Path.Combine(project.AssetsFolder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), fixture), target);
        }

        private static string ImportList(MapProject project)
        {
            var path = Path.Combine(project.StagedFolder, "war3map.imp");
            return File.Exists(path) ? System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(path)) : string.Empty;
        }
    }
}
