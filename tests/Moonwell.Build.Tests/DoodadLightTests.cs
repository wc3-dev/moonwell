using Moonwell.BuildTime;
using Moonwell.MapFiles;
using Moonwell.Tool;
using War3Net.Build.Extensions;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;
using War3Net.IO.Mpq;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The lights World Editor 3.0's doodad window holds per doodad (in <c>war3map.doo</c>, version 13) and the Post Processing
    /// window's <c>war3mapPostProcessing.txt</c>: both are read as the editor saved them, and every path that writes the doodad
    /// file or copies the map's files keeps them. The fixtures are one map saved by World Editor 3.0.1.24371 on 2026-12-13:
    /// three doodads (an edited torch, a brazier and an untouched torch), each with one light.
    /// </summary>
    [Collection("Builds 5")]
    public sealed class DoodadLightTests : IDisposable
    {
        private const string Doodads = "war3map.doo";

        private const string PostProcessing = PostProcessingFile.FileName;

        private readonly TestFolders folders;

        public DoodadLightTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void the_edited_torch_has_the_values_the_window_was_set_to_and_the_two_untouched_doodads_have_their_models()
        {
            var doodads = Read(Fixture(Doodads));

            Assert.Equal((MapWidgetsFormatVersion.v13, MapWidgetsSubVersion.v11, true), (doodads.FormatVersion, doodads.SubVersion, doodads.UseNewFormat));
            Assert.Equal(new[] { "LOth", "LObz", "LOth" }, doodads.Doodads.Select(doodad => doodad.TypeId.ToRawcode()));
            Assert.All(doodads.Doodads, doodad => Assert.Single(doodad.DoodadLights));

            // The edited torch: Casts Shadows on, Intensity 2, Shadow Start 6, Shadow End 7, Quadratic Falloff 0.8, Linear Falloff 0.9, Damping 1,
            // pure green. The window shows the stored falloffs times 10,000 and 100 and the damping times 1,000,000.
            var torch = doodads.Doodads[0].DoodadLights[0];
            Assert.Equal((0u, 1u), (torch.LightIndex, torch.IsShadowCasting));
            Assert.Equal((0, 255, 0, 255), (torch.Color.R, torch.Color.G, torch.Color.B, torch.Color.A));
            Assert.Equal((2f, 6f, 7f), (torch.Intensity, torch.ShadowCastingStart, torch.ShadowCastingEnd));
            Assert.Equal(0.00008f, torch.QuadraticFalloff);
            Assert.Equal(0.009f, torch.LinearFalloff);
            Assert.Equal(0.000001f, torch.Damping);
            Assert.Equal(0.8, torch.QuadraticFalloff * 10000.0, 4);
            Assert.Equal(0.9, torch.LinearFalloff * 100.0, 4);
            Assert.Equal(1.0, torch.Damping * 1000000.0, 4);

            // The brazier: the colour bytes are blue, green, red, alpha (31 DF F9 FF, a yellow-orange of 249, 223, 49), intensity 0.
            var brazier = doodads.Doodads[1].DoodadLights[0];
            Assert.Equal((0u, 0u), (brazier.LightIndex, brazier.IsShadowCasting));
            Assert.Equal((249, 223, 49, 255), (brazier.Color.R, brazier.Color.G, brazier.Color.B, brazier.Color.A));
            Assert.Equal((0f, 0f, 0f), (brazier.Intensity, brazier.ShadowCastingStart, brazier.ShadowCastingEnd));
            Assert.Equal((0.0005f, 0f, 0.00001f), (brazier.QuadraticFalloff, brazier.LinearFalloff, brazier.Damping));

            // The untouched torch has its model's: white, intensity 4, quadratic falloff 0.0005, damping 0.00001.
            var plain = doodads.Doodads[2].DoodadLights[0];
            Assert.Equal((0u, 0u), (plain.LightIndex, plain.IsShadowCasting));
            Assert.Equal((255, 255, 255, 255), (plain.Color.R, plain.Color.G, plain.Color.B, plain.Color.A));
            Assert.Equal((4f, 0f, 0f), (plain.Intensity, plain.ShadowCastingStart, plain.ShadowCastingEnd));
            Assert.Equal((0.0005f, 0f, 0.00001f), (plain.QuadraticFalloff, plain.LinearFalloff, plain.Damping));
        }

        [Fact]
        public void the_doodad_file_writes_back_byte_for_byte()
        {
            var bytes = Fixture(Doodads);

            Assert.Equal(354, bytes.Length);
            Assert.Equal(bytes, Bytes(Read(bytes)));
        }

        [Fact]
        public void build_code_reads_a_doodads_lights_through_the_map_reader()
        {
            var project = Project();

            var doodads = new MapReader(Path.Combine(project, "map")).Doodads.Doodads;

            Assert.Equal(3, doodads.Count);
            var torch = Assert.Single(doodads[0].DoodadLights);
            Assert.Equal((1u, 2f, 6f, 7f), (torch.IsShadowCasting, torch.Intensity, torch.ShadowCastingStart, torch.ShadowCastingEnd));
            Assert.Equal((0, 255, 0), (torch.Color.R, torch.Color.G, torch.Color.B));
            Assert.Equal(0.00008f, torch.QuadraticFalloff);
            Assert.Equal(249, Assert.Single(doodads[1].DoodadLights).Color.R);
            Assert.Equal(4f, Assert.Single(doodads[2].DoodadLights).Intensity);
        }

        [Fact]
        public void the_staged_map_holds_the_doodad_file_and_the_post_processing_file_unchanged_and_the_archive_packs_them()
        {
            var project = MapProject.Find(Project());
            var map = SourceMap.Open(project, Settings(), TextWriter.Null);
            map.Script = "-- script";

            Stage.WriteWithoutObjects(project, map, TextWriter.Null);

            foreach (var name in new[] { Doodads, PostProcessing })
            {
                Assert.Equal(Fixture(name), File.ReadAllBytes(Path.Combine(project.StagedFolder, name)));
            }

            var archive = Path.Combine(folders.TemporaryFolderOutsideRepository(), "lit.w3x");
            Archive.Pack(project.StagedFolder, archive);
            using var packed = MpqArchive.Open(archive, true);
            foreach (var name in new[] { Doodads, PostProcessing })
            {
                using var stream = packed.OpenFile(name);
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                Assert.Equal(Fixture(name), copy.ToArray());
            }
        }

        [Fact]
        public void a_resize_that_moves_the_doodads_file_keeps_the_lights_byte_for_byte()
        {
            var project = Project();
            var map = Path.Combine(project, "map");

            // An offset moves the cliff doodads and writes the file again; the three doodads stay where they are in the world.
            var (exitCode, _, error) = Run("resize", project, "128", "96", "--offset", "64,32");

            Assert.True(exitCode == 0, error);
            Assert.Equal(Fixture(Doodads), File.ReadAllBytes(Path.Combine(map, Doodads)));
            Assert.Equal(Fixture(PostProcessing), File.ReadAllBytes(Path.Combine(map, PostProcessing)));
        }

        [Fact]
        public void a_resize_that_drops_doodads_outside_keeps_the_lights_of_those_that_stay()
        {
            var project = Project();
            var map = Path.Combine(project, "map");
            var before = Read(Fixture(Doodads));

            var (exitCode, output, error) = Run("resize", project, "32", "32", "--drop-outside");

            Assert.True(exitCode == 0, error);
            Assert.Contains("doodads and destructables (1)", output);
            var after = Read(File.ReadAllBytes(Path.Combine(map, Doodads)));
            Assert.Equal(new[] { 0, 1 }, after.Doodads.Select(doodad => before.Doodads.FindIndex(old => old.CreationNumber == doodad.CreationNumber)));
            for (var i = 0; i < after.Doodads.Count; i++)
            {
                Assert.Equal(Bytes(Only(before, i)), Bytes(Only(after, i)));
                var light = Assert.Single(after.Doodads[i].DoodadLights);
                var was = before.Doodads[i].DoodadLights[0];
                Assert.Equal(
                    (was.LightIndex, was.IsShadowCasting, was.Color, was.Intensity, was.ShadowCastingStart, was.ShadowCastingEnd, was.QuadraticFalloff, was.LinearFalloff, was.Damping),
                    (light.LightIndex, light.IsShadowCasting, light.Color, light.Intensity, light.ShadowCastingStart, light.ShadowCastingEnd, light.QuadraticFalloff, light.LinearFalloff, light.Damping));
            }

            Assert.Equal(Fixture(PostProcessing), File.ReadAllBytes(Path.Combine(map, PostProcessing)));
        }

        [Fact]
        public void the_staged_map_holds_the_doodad_file_a_resize_wrote()
        {
            var project = Project();
            var (exitCode, _, error) = Run("resize", project, "32", "32", "--drop-outside");
            Assert.True(exitCode == 0, error);
            var found = MapProject.Find(project);
            var map = SourceMap.Open(found, Settings(), TextWriter.Null);
            map.Script = "-- script";

            Stage.WriteWithoutObjects(found, map, TextWriter.Null);

            Assert.Equal(File.ReadAllBytes(Path.Combine(found.MapFolder, Doodads)), File.ReadAllBytes(Path.Combine(found.StagedFolder, Doodads)));
            Assert.Equal(2, Read(File.ReadAllBytes(Path.Combine(found.StagedFolder, Doodads))).Doodads.Count);
        }

        // A copy of the Sample whose map folder holds the two files of the fixture.
        private string Project()
        {
            var project = folders.TemporaryCopyOfSample();
            foreach (var name in new[] { Doodads, PostProcessing })
            {
                File.WriteAllBytes(Path.Combine(project, "map", name), Fixture(name));
            }

            return project;
        }

        private static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(TestFolders.Fixture("DoodadLights"), name));

        private static MapDoodads Read(byte[] bytes)
        {
            using var reader = new BinaryReader(new MemoryStream(bytes));
            return reader.ReadMapDoodads();
        }

        private static byte[] Bytes(MapDoodads doodads)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(doodads);
            }

            return stream.ToArray();
        }

        // The file as it would be with only the one doodad (its lights and everything else as it has them).
        private static MapDoodads Only(MapDoodads from, int index)
        {
            var one = new MapDoodads(from.FormatVersion, from.SubVersion, from.UseNewFormat);
            one.Doodads.Add(from.Doodads[index]);
            return one;
        }

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(args, output, error, (_, _) => throw new InvalidOperationException("nothing is started"));
            return (exitCode, output.ToString(), error.ToString());
        }

        private static MapSettings Settings()
        {
            return new MapSettings("Sample.SampleMap", "Sample map", "Moonwell", "Built by the tests.", "Any");
        }
    }
}
