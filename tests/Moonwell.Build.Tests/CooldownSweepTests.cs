using Moonwell.GameData;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The map class's CooldownScale: the game's cooldown sweep, scaled about its origin and written into the map.</summary>
    [Collection("Builds 5")]
    public sealed class CooldownSweepTests : IDisposable
    {
        private readonly TestFolders folders;

        public CooldownSweepTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [InstallFact]
        public void the_scaled_sweep_has_the_games_points_pivots_and_boxes_times_the_factor_and_all_else_as_it_was()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            var source = game.Read(CooldownSweep.Path, "sd")!;

            var scaled = CooldownSweep.Scale(source, 0.5f);

            var before = MdxFile.Read(source);
            var after = MdxFile.Read(scaled);
            Assert.Equal(source.Length, scaled.Length);
            Assert.Equal(before.Tags, after.Tags);
            var pivots = before.Get("PIVT")!;
            var scaledPivots = after.Get("PIVT")!;
            for (var at = 0; at < pivots.Length; at += 4)
            {
                Assert.Equal(MdxFile.F32(pivots, at) * 0.5f, MdxFile.F32(scaledPivots, at));
            }

            var geosets = before.Get("GEOS")!;
            var scaledGeosets = after.Get("GEOS")!;
            var first = 12;
            Assert.Equal(MdxFile.F32(geosets, first) * 0.5f, MdxFile.F32(scaledGeosets, first));
            Assert.Equal(MdxFile.F32(geosets, first + 4) * 0.5f, MdxFile.F32(scaledGeosets, first + 4));
            Assert.Equal(MdxFile.F32(geosets, first + 8), MdxFile.F32(scaledGeosets, first + 8));
            Assert.Equal(before.Get("MTLS"), after.Get("MTLS"));
            Assert.Equal(before.Get("BONE"), after.Get("BONE"));
            Assert.Equal(before.Get("TXAN"), after.Get("TXAN"));
            Assert.Equal(source, CooldownSweep.Scale(source, 1.0f));
        }

        [InstallFact]
        public void a_scale_other_than_1_writes_the_model_and_names_it_for_the_import_list()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(project.StagedFolder);

            Assert.Empty(CooldownSweep.Make(project, 1.0f, TextWriter.Null));
            Assert.False(File.Exists(Path.Combine(project.StagedFolder, CooldownSweep.Path)));

            var made = CooldownSweep.Make(project, 0.72f, TextWriter.Null);

            Assert.Equal(new[] { CooldownSweep.Path }, made);
            Assert.True(File.Exists(Path.Combine(project.StagedFolder, CooldownSweep.Path)));
        }

        [InstallFact]
        public void a_sweep_of_the_maps_own_at_that_path_stops_the_build()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            var own = Path.Combine(project.AssetsFolder, CooldownSweep.Path);
            Directory.CreateDirectory(Path.GetDirectoryName(own)!);
            File.WriteAllBytes(own, new byte[] { 1 });

            var error = Assert.Throws<BuildException>(() => CooldownSweep.Make(project, 0.72f, TextWriter.Null));

            Assert.Contains("the map has its own", error.Message);
        }

        [Theory]
        [InlineData(0.0f)]
        [InlineData(0.05f)]
        [InlineData(5.0f)]
        [InlineData(float.NaN)]
        public void a_factor_outside_its_range_stops_the_build(float scale)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());

            var error = Assert.Throws<BuildException>(() => CooldownSweep.Make(project, scale, TextWriter.Null));

            Assert.StartsWith("the map class's CooldownScale is ", error.Message);
        }
    }
}