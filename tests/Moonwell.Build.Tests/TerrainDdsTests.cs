using System.Buffers.Binary;
using System.Text;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A Classic terrain sheet written as the DXT5 DDS with every mipmap that the game's own terrain sheets are (J430).</summary>
    public sealed class TerrainDdsTests : IDisposable
    {
        private readonly string folder = Path.Combine(Path.GetTempPath(), "moonwell-terrain-" + Guid.NewGuid().ToString("N"));

        public TerrainDdsTests()
        {
            Directory.CreateDirectory(folder);
        }

        public void Dispose()
        {
            Directory.Delete(folder, true);
        }

        [Fact]
        public void a_blp_under_terrain_art_is_a_terrain_sheet()
        {
            Assert.True(Images.IsTerrainBlp(@"TerrainArt\LordaeronSummer\Lords_Dirt.blp"));
            Assert.True(Images.IsTerrainBlp(@"terrainart\Mine\Sheet.BLP"));
            Assert.False(Images.IsTerrainBlp(@"TerrainArt\Mine\Sheet.dds"));
            Assert.False(Images.IsTerrainBlp(@"ReplaceableTextures\Cliff\Cliff0.blp"));
        }

        [Fact]
        public void the_dds_is_dxt5_with_the_whole_chain_and_reads_back_close_to_the_blp()
        {
            const int width = 128;
            const int height = 64;
            var pixels = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var at = ((y * width) + x) * 4;

                    // Blue, green, red and alpha: a soft ground with a bright vein and a see-through corner.
                    pixels[at] = (byte)(60 + (x / 3));
                    pixels[at + 1] = (byte)(90 + (y * 2));
                    pixels[at + 2] = (byte)(x == y ? 220 : 120);
                    pixels[at + 3] = (byte)(x < 16 && y < 16 ? 100 : 255);
                }
            }

            var blp = Path.Combine(folder, "Sheet.blp");
            Images.Write(blp, width, height, pixels);
            var dds = Path.Combine(folder, "Sheet.dds");

            Images.WriteDds(File.ReadAllBytes(blp), dds, "Sheet.blp");

            var bytes = File.ReadAllBytes(dds);
            Assert.Equal("DDS ", Encoding.ASCII.GetString(bytes, 0, 4));
            Assert.Equal("DXT5", Encoding.ASCII.GetString(bytes, 84, 4));
            Assert.Equal((uint)height, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12)));
            Assert.Equal((uint)width, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16)));
            Assert.Equal(8u, BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(28)));
            var expected = 128;
            var (levelWidth, levelHeight) = (width, height);
            while (true)
            {
                expected += Math.Max(1, (levelWidth + 3) / 4) * Math.Max(1, (levelHeight + 3) / 4) * 16;
                if (levelWidth == 1 && levelHeight == 1)
                {
                    break;
                }

                (levelWidth, levelHeight) = (Math.Max(1, levelWidth / 2), Math.Max(1, levelHeight / 2));
            }

            Assert.Equal(expected, bytes.Length);
            Assert.Equal((width, height, (string?)null), DdsFiles.Check(bytes));

            // What the BLP holds, read again from the DDS: DXT5 loses a little, never much.
            var (_, _, original) = Images.ReadBlp(File.ReadAllBytes(blp), "Sheet.blp");
            var (readWidth, readHeight, read) = Images.ReadGame(bytes, "Sheet.dds");
            Assert.Equal((width, height), (readWidth, readHeight));
            var worst = 0;
            long total = 0;
            for (var i = 0; i < original.Length; i++)
            {
                var difference = Math.Abs(original[i] - read[i]);
                worst = Math.Max(worst, difference);
                total += difference;
            }

            Assert.True(total / (double)original.Length < 6, $"the mean difference is {total / (double)original.Length}");
            Assert.True(worst < 80, $"the worst difference is {worst}");
            Assert.InRange((int)read[3], 88, 112);
            Assert.InRange((int)read[(((20 * width) + 40) * 4) + 3], 250, 255);
        }

        [Fact]
        public void a_picture_that_is_not_a_blp_is_refused_with_its_name()
        {
            var error = Assert.Throws<BuildException>(() => Images.WriteDds(new byte[] { 1, 2, 3, 4 }, Path.Combine(folder, "x.dds"), @"assets\TerrainArt\Mine\Sheet.blp"));

            Assert.Contains(@"assets\TerrainArt\Mine\Sheet.blp is not a BLP", error.Message);
        }
    }
}
