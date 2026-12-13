using Moonwell.GameRun;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The runner's pictures taken as the game's own screenshots, and its report of pictures that show nothing: the key's message, the
    /// folder watching against a temporary folder, the naming, the cleanup and the judging. Nothing here starts the game.
    /// </summary>
    public sealed class GameRunScreenshotTests : IDisposable
    {
        private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-shots-" + Guid.NewGuid().ToString("N")[..8]);

        public GameRunScreenshotTests()
        {
            Directory.CreateDirectory(root);
        }

        public void Dispose()
        {
            Directory.Delete(root, recursive: true);
        }

        private string Docs => Path.Combine(root, "Warcraft III");

        private string Shots => Path.Combine(Docs, "ScreenShots");

        private string RunFile => Path.Combine(Docs, "CustomMapData", "p45", "run.txt");

        private static byte[] Png(int width, int height, byte shade)
        {
            var pixels = new byte[width * height * 4];
            Array.Fill(pixels, shade);
            return PngWriter.Encode(new WindowPicture(width, height, pixels));
        }

        // A clock of the test's own: each poll's sleep moves it by the poll and runs the step the test gives, so no real time decides.
        private TimeSpan now;
        private int sleeps;

        private ScreenshotCapture Taker(Func<bool> post, double seconds = 5, Func<bool>? ended = null, Action<int>? onSleep = null)
        {
            var poll = TimeSpan.FromMilliseconds(10);
            return new ScreenshotCapture(Docs, post, TimeSpan.FromSeconds(seconds), ended, poll, _ =>
            {
                now += poll;
                sleeps++;
                onSleep?.Invoke(sleeps);
            }, () => now);
        }

        [Fact]
        public void the_screenshot_key_is_print_screen_with_its_extended_scan_code_in_the_message()
        {
            var (down, up) = GameJob.KeyMessage(GameKey.Snapshot);

            Assert.Equal(0x2C, (int)GameKey.Snapshot);
            Assert.Equal(1, (int)(down & 0xFFFF));
            Assert.Equal(0x37, (int)((down >> 16) & 0xFF));
            Assert.Equal(1, (int)((down >> 24) & 1));
            Assert.Equal(0, (int)((down >> 30) & 3));
            Assert.Equal(0xC0000000u, (uint)(up & 0xC0000000));
            Assert.Equal((uint)down, (uint)up & 0x3FFFFFFFu);
        }

        [Fact]
        public void the_other_keys_messages_are_as_they_were()
        {
            Assert.Equal(((nint)0x39 << 16) | 1, GameJob.KeyMessage(GameKey.Space).Down);
            Assert.Equal(unchecked((nint)0xC0000001) | ((nint)0x44 << 16), GameJob.KeyMessage(GameKey.F10).Up);
            Assert.Equal(((nint)0x01 << 16) | 1, GameJob.KeyMessage(GameKey.Escape).Down);
        }

        [Fact]
        public void a_new_file_after_the_key_is_moved_beside_the_run_file_under_the_stage_name_and_the_old_files_stay()
        {
            Directory.CreateDirectory(Shots);
            var mine = Path.Combine(Shots, "Old.png");
            File.WriteAllBytes(mine, Png(2, 2, 9));
            var taker = Taker(() =>
            {
                File.WriteAllBytes(Path.Combine(Shots, "WC3ScrnShot_1.png"), Png(4, 3, 200));
                return true;
            });

            var result = taker.Take(CaptureStage.Parse("shot a"), RunFile);

            var saved = Path.Combine(Docs, "CustomMapData", "p45", "run.shot_a.png");
            Assert.True(result.Path == saved, result.Note);
            Assert.True(File.Exists(saved));
            Assert.Equal(new[] { mine }, Directory.GetFiles(Shots));
            Assert.Equal(new FileInfo(saved).Length, result.Bytes);
            Assert.Equal((4, 3), (result.Width, result.Height));
            Assert.Contains("4x3 png", result.Note);
            Assert.Contains($"{result.Bytes} bytes", result.Note);
            Assert.Contains("WC3ScrnShot_1.png", result.Note);
        }

        [Theory]
        [InlineData(".jpg")]
        [InlineData(".tga")]
        [InlineData(".bmp")]
        [InlineData(".dds")]
        public void whatever_format_the_game_writes_keeps_its_extension(string extension)
        {
            var taker = Taker(() =>
            {
                Directory.CreateDirectory(Shots);
                File.WriteAllBytes(Path.Combine(Shots, "shot" + extension), new byte[40]);
                return true;
            });

            var result = taker.Take(CaptureStage.Parse("x"), RunFile);

            Assert.True(result.Path != null && result.Path.EndsWith("run.x" + extension), result.Note);
            Assert.True(File.Exists(result.Path));
        }

        [Fact]
        public void a_file_that_is_still_being_written_is_waited_for()
        {
            var path = Path.Combine(Shots, "slow.png");
            var done = Png(5, 5, 7);
            FileStream? writer = null;
            var taker = Taker(
                () =>
                {
                    Directory.CreateDirectory(Shots);
                    writer = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
                    writer.Write(done, 0, 10);
                    writer.Flush();
                    return true;
                },
                onSleep: count =>
                {
                    // The game keeps writing for 40 polls, then finishes and lets go.
                    if (count == 40)
                    {
                        writer!.Write(done, 10, done.Length - 10);
                        writer.Dispose();
                    }
                });

            var result = taker.Take(CaptureStage.Parse("slow"), RunFile);

            Assert.True(result.Path != null, result.Note);
            Assert.Equal(done.Length, new FileInfo(result.Path!).Length);
            Assert.True(sleeps >= 40, "the file was taken before the game had finished it: " + result.Note);
        }

        [Fact]
        public void a_file_that_stays_held_and_still_is_taken_after_a_second_and_the_note_says_when_it_cannot_be_had()
        {
            var path = Path.Combine(Shots, "held.png");
            FileStream? holder = null;
            var taker = Taker(() =>
            {
                Directory.CreateDirectory(Shots);
                File.WriteAllBytes(path, Png(3, 3, 4));
                holder = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
                return true;
            });

            var result = taker.Take(CaptureStage.Parse("held"), RunFile);
            holder!.Dispose();

            Assert.True(sleeps >= 99, "taken before it was still for a second: " + result.Note);
            Assert.Null(result.Path);
            Assert.Contains("came but was not taken", result.Note);
            Assert.True(File.Exists(path), "the game's file must stay when it could not be taken");
        }

        [Fact]
        public void a_file_of_a_name_the_folder_had_that_is_written_again_is_new()
        {
            Directory.CreateDirectory(Shots);
            var path = Path.Combine(Shots, "Screen.png");
            File.WriteAllBytes(path, Png(2, 2, 1));
            var taker = Taker(() =>
            {
                File.WriteAllBytes(path, Png(6, 6, 2));
                File.SetLastWriteTimeUtc(path, DateTime.UtcNow.AddMinutes(1));
                return true;
            });

            var result = taker.Take(CaptureStage.Parse("again"), RunFile);

            Assert.True((result.Width, result.Height) == (6, 6), result.Note);
            Assert.Empty(Directory.GetFiles(Shots));
        }

        [Fact]
        public void no_file_in_time_is_said_with_the_time_and_the_folder()
        {
            Directory.CreateDirectory(Shots);
            var taker = Taker(() => true, seconds: 0.3);

            var result = taker.Take(CaptureStage.Parse("none"), RunFile);

            Assert.True(result.Path == null, result.Note);
            Assert.Contains("no new file came in", result.Note);
            Assert.Contains(Shots, result.Note);
            Assert.Contains("0.3 s", result.Note);
        }

        [Fact]
        public void a_game_that_has_ended_stops_the_wait_at_once()
        {
            var taker = Taker(() => true, seconds: 30, ended: () => true);

            var result = taker.Take(CaptureStage.Parse("gone"), RunFile);

            Assert.Null(result.Path);
            Assert.Contains("the game ended", result.Note);
            Assert.Equal(0, sleeps);
        }

        [Fact]
        public void a_game_with_no_window_to_post_the_key_to_gives_no_picture_and_waits_for_nothing()
        {
            var result = Taker(() => false, seconds: 30).Take(CaptureStage.Parse("nowin"), RunFile);

            Assert.Null(result.Path);
            Assert.Contains("no window to post its screenshot key to", result.Note);
        }

        [Fact]
        public void a_folder_the_game_made_for_the_run_is_removed_when_empty_and_one_that_was_there_or_holds_a_file_is_not()
        {
            var made = Taker(() =>
            {
                Directory.CreateDirectory(Shots);
                File.WriteAllBytes(Path.Combine(Shots, "a.png"), Png(1, 1, 1));
                return true;
            });
            made.Take(CaptureStage.Parse("a"), RunFile);
            made.CleanUp();
            Assert.False(Directory.Exists(Shots));

            var other = Taker(() =>
            {
                Directory.CreateDirectory(Shots);
                File.WriteAllBytes(Path.Combine(Shots, "a.png"), Png(1, 1, 1));
                return true;
            });
            other.Take(CaptureStage.Parse("b"), RunFile);
            File.WriteAllBytes(Path.Combine(Shots, "person.png"), Png(1, 1, 3));
            other.CleanUp();
            Assert.True(File.Exists(Path.Combine(Shots, "person.png")));

            File.Delete(Path.Combine(Shots, "person.png"));
            var existing = Taker(() => true);
            existing.CleanUp();
            Assert.True(Directory.Exists(Shots));
        }

        [Fact]
        public void two_screenshots_of_the_same_bytes_are_said_to_be_identical_and_a_different_one_is_not()
        {
            var shades = new Queue<byte>(new byte[] { 50, 50, 90 });
            var count = 0;
            var taker = Taker(() =>
            {
                Directory.CreateDirectory(Shots);
                File.WriteAllBytes(Path.Combine(Shots, $"s{++count}.png"), Png(8, 8, shades.Dequeue()));
                return true;
            });
            var done = new List<CaptureResult>();
            foreach (var name in new[] { "one", "two", "three" })
            {
                done.Add(CaptureReport.Judge(taker.Take(CaptureStage.Parse(name), RunFile), done));
            }

            Assert.Null(done[0].IdenticalTo);
            Assert.Equal("one", done[1].IdenticalTo);
            Assert.Contains("IDENTICAL to the picture of \"one\"", done[1].Note);
            Assert.Null(done[2].IdenticalTo);
            Assert.Null(CaptureReport.Nothing(done));
        }

        [Fact]
        public void pictures_that_are_all_one_picture_show_nothing_and_that_fails_the_run_unless_allowed()
        {
            var done = new List<CaptureResult>();
            foreach (var name in new[] { "a", "b", "c" })
            {
                done.Add(CaptureReport.Judge(Saved(name, "same"), done));
            }

            Assert.Equal("all 3 pictures are the same one", CaptureReport.Nothing(done));
            var run = new GameRunResult(RunOutcome.Over, new[] { "DONE" }, Array.Empty<string>(), "", "3.0.1") { Captures = done };
            Assert.False(run.Passed);
            Assert.Contains("PICTURES SHOW NOTHING: all 3 pictures are the same one", run.Verdict);
            Assert.StartsWith("FAIL", run.Verdict);
            Assert.Contains("THE PICTURES SHOW NOTHING", run.CaptureLines.Last());
            var allowed = run with { AllowBlankCaptures = true };
            Assert.True(allowed.Passed);
            Assert.Contains("(allowed)", allowed.Verdict);
        }

        [Fact]
        public void pictures_that_are_all_black_or_all_missing_show_nothing_and_one_that_shows_is_enough()
        {
            var black = new[] { Saved("a", "x") with { Blank = true }, Saved("b", "y") with { Blank = true } };
            var missing = new[] { new CaptureResult(CaptureStage.Parse("a"), null, "none") };
            var one = new[] { Saved("a", "x") with { Blank = true }, Saved("b", "y") };

            Assert.Contains("black inside the window's client area", CaptureReport.Nothing(black));
            Assert.Contains("none of the 1 picture(s) asked for was saved", CaptureReport.Nothing(missing));
            Assert.Null(CaptureReport.Nothing(one));
            Assert.Null(CaptureReport.Nothing(Array.Empty<CaptureResult>()));
            Assert.Null(CaptureReport.Nothing(new[] { Saved("a", "x") }));
        }

        [Fact]
        public void a_run_that_asked_for_no_pictures_is_not_failed_for_having_none()
        {
            var run = new GameRunResult(RunOutcome.Over, new[] { "DONE" }, Array.Empty<string>(), "", "3.0.1");

            Assert.True(run.Passed);
            Assert.Empty(run.CaptureLines);
        }

        [Fact]
        public void a_frame_with_a_black_inside_is_blank_though_its_frame_has_colour()
        {
            // 4x4 with a 2x2 client area at (1,1): the frame is grey, the inside black.
            var pixels = new byte[4 * 4 * 4];
            for (var at = 0; at < pixels.Length; at += 4)
            {
                pixels[at] = pixels[at + 1] = pixels[at + 2] = 128;
            }

            foreach (var (x, y) in new[] { (1, 1), (2, 1), (1, 2), (2, 2) })
            {
                var at = (y * 4 + x) * 4;
                pixels[at] = pixels[at + 1] = pixels[at + 2] = 0;
            }

            var frame = new WindowPicture(4, 4, pixels) { Client = new PictureRect(1, 1, 2, 2) };

            Assert.False(frame.IsBlack);
            Assert.True(frame.IsClientBlack);
            pixels[(1 * 4 + 1) * 4 + 1] = 5;
            Assert.False(frame.IsClientBlack);
        }

        [Fact]
        public void the_client_hash_ignores_the_frame_and_follows_the_inside()
        {
            byte[] Make(byte frameShade, byte inside)
            {
                var pixels = new byte[4 * 4 * 4];
                for (var y = 0; y < 4; y++)
                {
                    for (var x = 0; x < 4; x++)
                    {
                        pixels[(y * 4 + x) * 4 + 2] = x is 1 or 2 && y is 1 or 2 ? inside : frameShade;
                    }
                }

                return pixels;
            }

            var client = new PictureRect(1, 1, 2, 2);
            var one = new WindowPicture(4, 4, Make(10, 200)) { Client = client };
            var framed = new WindowPicture(4, 4, Make(99, 200)) { Client = client };
            var other = new WindowPicture(4, 4, Make(10, 201)) { Client = client };

            Assert.Equal(one.ClientHash, framed.ClientHash);
            Assert.NotEqual(one.ClientHash, other.ClientHash);
        }

        [Fact]
        public void a_blank_window_capture_is_marked_in_its_note_and_judged_blank_before_identical()
        {
            var first = CaptureReport.Judge(Saved("a", "k") with { Blank = true }, Array.Empty<CaptureResult>());
            var second = CaptureReport.Judge(Saved("b", "k") with { Blank = true }, new[] { first });

            Assert.Contains("BLANK: black inside the window's client area", first.Note);
            Assert.Equal("a", second.IdenticalTo);
            Assert.Contains("the same as the one of \"a\"", second.Note);
        }

        [Fact]
        public void image_headers_give_their_size_in_pixels()
        {
            Assert.Equal(new ImageHeader("png", 7, 5), ImageHeader.Read(Png(7, 5, 1), ".png"));

            var tga = new byte[18];
            tga[2] = 2;
            tga[12] = 0x80;
            tga[13] = 0x07;
            tga[14] = 0x38;
            tga[15] = 0x04;
            Assert.Equal(new ImageHeader("tga", 1920, 1080), ImageHeader.Read(tga, ".tga"));
            Assert.Null(ImageHeader.Read(tga, ".bin"));

            var jpeg = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0, 0, 0xFF, 0xC0, 0x00, 0x0B, 8, 0x02, 0xD0, 0x05, 0x00, 3, 0, 0, 0 };
            Assert.Equal(new ImageHeader("jpg", 1280, 720), ImageHeader.Read(jpeg, ".jpg"));

            var bmp = new byte[30];
            bmp[0] = (byte)'B';
            bmp[1] = (byte)'M';
            bmp[18] = 100;
            bmp[22] = 0xC8;
            bmp[23] = 0xFF;
            bmp[24] = 0xFF;
            bmp[25] = 0xFF;
            Assert.Equal(new ImageHeader("bmp", 100, 56), ImageHeader.Read(bmp, ".bmp"));
            Assert.Null(ImageHeader.Read(new byte[10], ".png"));
        }

        [Theory]
        [InlineData(CaptureMethod.Auto, true, true)]
        [InlineData(CaptureMethod.Auto, false, false)]
        [InlineData(CaptureMethod.Window, true, false)]
        [InlineData(CaptureMethod.Key, false, true)]
        public void hidden_runs_take_their_pictures_by_the_key_unless_the_window_is_asked_for(CaptureMethod method, bool hidden, bool byKey)
        {
            var options = new GameRunOptions { Map = "m.w3x", File = "r.txt", Hidden = hidden, CaptureBy = method };

            Assert.Equal(byKey, options.CapturesByKey);
        }

        [Fact]
        public void the_picture_of_a_stage_keeps_the_extension_it_is_given()
        {
            Assert.Equal(Path.Combine("C:\\", "r", "run.a.jpg"), CaptureStage.Parse("a").PathFor(Path.Combine("C:\\", "r", "run.txt"), ".jpg"));
        }

        private static CaptureResult Saved(string name, string fingerprint)
        {
            return new CaptureResult(CaptureStage.Parse(name), "C:\\x\\" + name + ".png", "capture \"" + name + "\": saved")
            {
                Bytes = 10,
                Width = 2,
                Height = 2,
                Fingerprint = fingerprint,
            };
        }
    }
}
