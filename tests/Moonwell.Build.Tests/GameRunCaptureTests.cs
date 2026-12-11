using System.Diagnostics;
using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The runner's pictures of the game's window at named stages of a run: the option's parsing, the files they are named by, and the
    /// PNG they are written as. The capture of the window itself is not tested: it needs the game.
    /// </summary>
    public sealed class GameRunCaptureTests
    {
        [Theory]
        [InlineData("shot a", "shot_a")]
        [InlineData("-- shot a", "shot_a")]
        [InlineData("  stage-1:  after the wave  ", "stage-1_after_the_wave")]
        [InlineData("a/b\\c:d*e?f", "a_b_c_d_e_f")]
        [InlineData("Ångström 7", "ngstr_m_7")]
        public void a_stage_is_named_by_its_letters_and_digits(string start, string name)
        {
            var stage = CaptureStage.Parse(start);

            Assert.Equal(start, stage.Start);
            Assert.Equal(name, stage.Name);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("--")]
        [InlineData("???")]
        [InlineData("ÅÄÖ")]
        public void a_start_with_no_letter_or_digit_is_no_stage(string start)
        {
            Assert.Throws<ArgumentException>(() => CaptureStage.Parse(start));
        }

        [Fact]
        public void a_long_start_is_cut_in_its_file_name_and_not_left_ending_in_a_dash()
        {
            var stage = CaptureStage.Parse(new string('a', 59) + " bcd efg");

            Assert.True(stage.Name.Length <= CaptureStage.LongestName);
            Assert.Equal(new string('a', 59), stage.Name);
        }

        [Fact]
        public void the_picture_is_saved_beside_the_run_file_named_by_it_and_the_stage()
        {
            var run = Path.Combine("C:\\", "Docs", "CustomMapData", "p37", "run.txt");

            Assert.Equal(Path.Combine("C:\\", "Docs", "CustomMapData", "p37", "run.shot_a.png"), CaptureStage.Parse("shot a").PathFor(run));
            Assert.Equal(Path.Combine("C:\\", "Docs", "CustomMapData", "p37", "run.after_wave.png"), CaptureStage.Parse("after_wave").PathFor(run));
        }

        [Fact]
        public void stages_come_in_the_order_given()
        {
            var stages = CaptureStage.ParseAll(new[] { "two", "one", "three" });

            Assert.Equal(new[] { "two", "one", "three" }, stages.Select(stage => stage.Start));
        }

        [Fact]
        public void no_capture_option_makes_no_stages()
        {
            Assert.Empty(CaptureStage.ParseAll(Array.Empty<string>()));
        }

        [Fact]
        public void two_starts_that_would_name_one_file_are_refused()
        {
            var problem = Assert.Throws<ArgumentException>(() => CaptureStage.ParseAll(new[] { "shot a", "Shot a" }));

            Assert.Contains("_a.png", problem.Message);
        }

        [Fact]
        public void the_runner_refuses_a_capture_with_no_name_with_the_exit_code_for_arguments()
        {
            var runner = Path.Combine(AppContext.BaseDirectory, "Moonwell.GameRun.exe");
            using var process = Process.Start(new ProcessStartInfo(runner, "map.w3x --file run.txt --capture \"--\"")
            {
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            })!;
            var error = process.StandardError.ReadToEnd();
            process.StandardOutput.ReadToEnd();
            process.WaitForExit();

            Assert.Equal(2, process.ExitCode);
            Assert.Contains("--capture", error);
        }

        [Fact]
        public void a_frame_with_no_colour_in_it_is_black_and_one_pixel_of_colour_is_not()
        {
            var black = new WindowPicture(2, 2, new byte[16]);
            var pixels = new byte[16];
            pixels[10] = 1;

            Assert.True(black.IsBlack);
            Assert.False(new WindowPicture(2, 2, pixels).IsBlack);
        }

        [Fact]
        public void a_frame_is_written_as_a_png_that_reads_back_with_its_size_and_colours()
        {
            // Blue, green, red and an unread byte, as the window is drawn: pixel (0,0) is red, (1,0) green, (0,1) blue, (1,1) white.
            var pixels = new byte[]
            {
                0, 0, 255, 0, 0, 255, 0, 0,
                255, 0, 0, 0, 255, 255, 255, 0,
            };

            var png = PngWriter.Encode(new WindowPicture(2, 2, pixels));

            Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, png.Take(8));
            Assert.Equal(2, ReadInt(png, 16));
            Assert.Equal(2, ReadInt(png, 20));
            Assert.Equal(new byte[] { 8, 2 }, png.Skip(24).Take(2));
            var raw = Inflate(png);
            Assert.Equal(new byte[] { 0, 255, 0, 0, 0, 255, 0, 0, 0, 0, 255, 255, 255, 255 }, raw);
        }

        [Fact]
        public void the_crc_of_the_png_chunks_is_the_standard_one()
        {
            // The CRC-32 check value of "123456789".
            Assert.Equal(0xCBF43926u, PngWriter.Crc("123456789"u8));
        }

        [Fact]
        public void a_png_chunk_ends_with_the_crc_of_its_kind_and_data()
        {
            var png = PngWriter.Encode(new WindowPicture(1, 1, new byte[4]));

            // IHDR: length 13 at 8, kind and data at 12 to 29, its crc at 29.
            Assert.Equal(PngWriter.Crc(png.AsSpan(12, 17)), (uint)ReadInt(png, 29));
        }

        [Fact]
        public void a_frame_with_fewer_pixels_than_its_size_is_refused()
        {
            Assert.Throws<ArgumentException>(() => PngWriter.Encode(new WindowPicture(2, 2, new byte[8])));
            Assert.Throws<ArgumentException>(() => PngWriter.Encode(new WindowPicture(0, 2, Array.Empty<byte>())));
        }

        [Fact]
        public void no_capture_is_asked_by_default()
        {
            Assert.Empty(new GameRunOptions { Map = "m.w3x", File = "r.txt" }.Capture);
        }

        private static int ReadInt(byte[] bytes, int at)
        {
            return (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
        }

        // The decompressed scanlines of the PNG's one IDAT chunk.
        private static byte[] Inflate(byte[] png)
        {
            var at = 8;
            while (at < png.Length)
            {
                var length = ReadInt(png, at);
                var kind = System.Text.Encoding.ASCII.GetString(png, at + 4, 4);
                if (kind == "IDAT")
                {
                    using var packed = new MemoryStream(png, at + 8, length);
                    using var zlib = new System.IO.Compression.ZLibStream(packed, System.IO.Compression.CompressionMode.Decompress);
                    using var raw = new MemoryStream();
                    zlib.CopyTo(raw);
                    return raw.ToArray();
                }

                at += 12 + length;
            }

            throw new InvalidOperationException("no IDAT chunk");
        }
    }
}