using Xunit;
using static Moonwell.Build.LookFiles;

namespace Moonwell.Build.Tests
{
    /// <summary>The looks tables beside textures (decisions 320 to 324): their typed names and the copies' pixels.</summary>
    public sealed class LookFilesTests
    {
        // 64 by 32, a quarter each: red top left, green top right, blue bottom left, yellow bottom right.
        private static readonly Picture Quad = Make(64, 32, (x, y) => (x < 32, y < 16) switch
        {
            (true, true) => (255, 0, 0, 255),
            (false, true) => (0, 255, 0, 255),
            (true, false) => (0, 0, 255, 255),
            _ => (255, 255, 0, 255),
        });

        [Fact]
        public void a_table_gives_a_class_of_paths_and_round_asks_the_runtime()
        {
            var frame = Parse(@"war3mapImported\UI-TargetingFrame.looks.csv", "Name,Left,Top,Right,Bottom,Color,Round,Bar\nPlayer Frame,0.855,0.0625,0.102,0.664,,,\nGreen,,,,,00ff00,,yes\n");
            var icon = Parse(@"ReplaceableTextures\CommandButtons\BTNFootman.looks.csv", "Name,Round\nRound,yes\n");

            var written = Names(new[] { frame, icon });

            Assert.Contains("        public static class UITargetingFrame\n", written);
            Assert.Contains("            public const string PlayerFrame = \"war3mapImported\\\\UI-TargetingFrame.PlayerFrame.blp\";\n", written);
            Assert.Contains("            public const string Green = \"war3mapImported\\\\UI-TargetingFrame.Green.Bar.blp\";\n", written);
            Assert.Contains("            return global::Moonwell.Generated.RoundLooks.Of(path);\n", written);
            Assert.Contains("            return global::Moonwell.Runtime.RoundIcon(path);\n", written);
            Assert.Equal(new Region(0.855, 0.0625, 0.102, 0.664), frame.Rows[0].Region);
            Assert.Equal(new Rgb(0, 255, 0), frame.Rows[1].Color);
            Assert.Equal(@"war3mapImported\UI-TargetingFrame.Green.Bar12.blp", StepPath(frame, frame.Rows[1], 12));
        }

        [Fact]
        public void a_row_of_many_icons_gives_no_path_of_its_own()
        {
            var many = Parse("Icons.looks.csv", "Name,Of,Round\nRound,objects,yes\nRound,war3mapImported/Wolves/,yes\n");

            var written = Names(new[] { many });

            Assert.Equal(new[] { "objects", @"war3mapImported\Wolves" }, many.Rows.Select(row => row.Of));
            Assert.DoesNotContain("class Icons", written);
            Assert.Contains("RoundIcon(path)", written);
        }

        [Fact]
        public void the_runtime_is_given_each_names_icons_in_lower_case()
        {
            var lines = Installs(new[] { new RoundCopy(@"Icons\BTNa", "Round", null), new RoundCopy(@"Icons\B", "Ring", null), new RoundCopy("C", "Round", null) });

            Assert.Equal(
                new[]
                {
                    "global::Moonwell.Runtime.InstallRoundIcons(\"Round\", new string[] { \"icons\\\\btna\", \"c\" });",
                    "global::Moonwell.Runtime.InstallRoundIcons(\"Ring\", new string[] { \"icons\\\\b\" });",
                },
                lines);
        }

        [Fact]
        public void a_piece_is_cut_at_a_power_of_two_and_mirrored_when_left_is_greater()
        {
            var top = Look(Quad, RowOf(new Region(0, 0, 1, 0.5)));
            var mirrored = Look(Quad, RowOf(new Region(1, 0, 0, 0.5)));
            var piece = Look(Quad, RowOf(new Region(0, 0, 0.75, 0.5)));

            Assert.Equal((64, 16), (top.Width, top.Height));
            Assert.Equal((255, 0, 0), Rgb(top, 0, 0));
            Assert.Equal((0, 255, 0), Rgb(top, 63, 15));
            Assert.Equal((0, 255, 0), Rgb(mirrored, 0, 0));
            Assert.Equal((255, 0, 0), Rgb(mirrored, 63, 15));
            Assert.Equal((64, 16), (piece.Width, piece.Height));
        }

        [Fact]
        public void a_sheet_row_gives_a_path_for_each_frame_and_the_list_of_them()
        {
            var sheet = Parse(@"war3mapImported\Logo.looks.csv", "Name,Frames\nRun,3\n");

            var written = Names(new[] { sheet });

            Assert.Equal(3, sheet.Rows[0].Frames);
            Assert.Equal(@"war3mapImported\Logo.Run2.blp", FramePath(sheet, sheet.Rows[0], 2));
            Assert.Contains("            public const string Run0 = \"war3mapImported\\\\Logo.Run0.blp\";\n", written);
            Assert.Contains("            public const string Run2 = \"war3mapImported\\\\Logo.Run2.blp\";\n", written);
            Assert.Contains("            public static readonly string[] Run = { Run0, Run1, Run2 };\n", written);
            Assert.DoesNotContain("const string Run =", written);
        }

        [Fact]
        public void a_sheet_of_any_size_is_cut_into_equal_columns()
        {
            // 14 by 2: seven frames of 2 by 2, the nth of them of the colour (n * 30, 0, 0).
            var sheet = Make(14, 2, (x, y) => (x / 2 * 30, 0, 0, 255));
            var row = new LookFiles.Row("Run", "Run", 2, new Region(2.0 / 7, 0, 3.0 / 7, 1), null, false, false, null, 7);

            var frame = Look(sheet, row);

            Assert.Equal((2, 2), (frame.Width, frame.Height));
            Assert.Equal((60, 0, 0), Rgb(frame, 0, 0));
            Assert.Equal((60, 0, 0), Rgb(frame, 1, 1));
        }

        [Fact]
        public void a_colour_multiplies_and_round_clears_the_corners()
        {
            var white = Make(16, 16, (x, y) => (255, 255, 255, 255));

            var green = Look(white, RowOf(null, new Rgb(0, 255, 0)));
            var round = Look(white, RowOf(null, null, round: true));

            Assert.Equal((0, 255, 0), Rgb(green, 5, 5));
            Assert.Equal(0, round.At(1, 1, 3));
            Assert.Equal(255, round.At(8, 8, 3));
            Assert.InRange(round.At(2, 2, 3), 100, 220);
        }

        [Fact]
        public void a_bar_step_is_the_looks_left_part()
        {
            var top = Look(Quad, RowOf(new Region(0, 0, 1, 0.5)));

            var half = Cut(top, 32);
            var quarter = Cut(top, 16);

            Assert.Equal((32, 16), (half.Width, half.Height));
            Assert.Equal((255, 0, 0), Rgb(half, 31, 8));
            Assert.Equal((16, 16), (quarter.Width, quarter.Height));
        }

        [Theory]
        [InlineData("Name,Size\nA,1\n", @"assets\a.looks.csv:1:6: no column Size; a looks table has Name, Left, Top, Right, Bottom, Color, Round, Bar, Of, Frames")]
        [InlineData("Name,Left,Top\nA,0,0\n", @"assets\a.looks.csv:2: a piece needs all of Left, Top, Right and Bottom")]
        [InlineData("Name,Left,Top,Right,Bottom\nA,0,0,1.5,1\n", @"assets\a.looks.csv:2:7: 1.5 is not a number from 0 to 1; a piece's sides are shares of the texture, as WoW's TexCoords")]
        [InlineData("Name,Color\nA,green\n", @"assets\a.looks.csv:2:3: the colour green is not six hex digits, red, green and blue, as 00ff00")]
        [InlineData("Name,Round\nA,maybe\n", @"assets\a.looks.csv:2:3: Round is yes, no or empty, not maybe")]
        [InlineData("Name,Of\nA,objects\n", @"assets\a.looks.csv:2: a row with Of makes round copies, with a Name, Of and Round set to yes only")]
        [InlineData("Name,Of,Round,Color\nA,Icons,yes,00ff00\n", @"assets\a.looks.csv:2: a row with Of makes round copies, with a Name, Of and Round set to yes only")]
        [InlineData("Name\nA\na\n", @"assets\a.looks.csv:3:1: two rows make the name A")]
        [InlineData("Name,Frames\nA,1\n", @"assets\a.looks.csv:2:3: 1 is not a whole number of frames from 2 to 256")]
        [InlineData("Name,Frames,Bar\nA,4,yes\n", @"assets\a.looks.csv:2: a row with Frames cuts the whole texture into that many equal columns, with a Name, Frames, and Color or Round only")]
        [InlineData("Name,Frames\nRun,3\nRun1,\n", @"assets\a.looks.csv:3:1: two rows make the name Run1")]
        public void a_wrong_table_is_refused_naming_its_line(string text, string message)
        {
            var error = Assert.Throws<BuildException>(() => Parse("a.looks.csv", text));

            Assert.Equal(message, error.Message);
        }

        [Fact]
        public void every_wrong_line_of_a_table_is_named_and_a_column_it_lacks_once()
        {
            var error = Assert.Throws<BuildException>(() => Parse("a.looks.csv", "Name,Size,Left,Top,Right,Bottom,Color,Round\nA,9,0,0,1.5,1,green,maybe\na,9,,,,,,\nB,9,0,0,,,,\nC,9,0,0,1,1,,,extra\n"));

            Assert.Equal(
                new[]
                {
                    @"assets\a.looks.csv:1:6: no column Size; a looks table has Name, Left, Top, Right, Bottom, Color, Round, Bar, Of, Frames",
                    @"assets\a.looks.csv:2:9: 1.5 is not a number from 0 to 1; a piece's sides are shares of the texture, as WoW's TexCoords",
                    @"assets\a.looks.csv:2:15: the colour green is not six hex digits, red, green and blue, as 00ff00",
                    @"assets\a.looks.csv:2:21: Round is yes, no or empty, not maybe",
                    @"assets\a.looks.csv:3:1: two rows make the name A",
                    @"assets\a.looks.csv:4: a piece needs all of Left, Top, Right and Bottom",
                    @"assets\a.looks.csv:5:15: 9 values, and the header names 8 columns",
                },
                error.Message.Split(Environment.NewLine));
        }

        [Fact]
        public void two_wrong_cells_of_a_row_and_a_wrong_row_after_it_are_each_named_with_their_column()
        {
            var error = Assert.Throws<BuildException>(() => Parse("a.looks.csv", "Name,Color,Round,Bar\nA, green,maybe,\nB,00ff00,,\"x\"\nC,red,,\n"));

            Assert.Equal(
                new[]
                {
                    @"assets\a.looks.csv:2:4: the colour green is not six hex digits, red, green and blue, as 00ff00",
                    @"assets\a.looks.csv:2:10: Round is yes, no or empty, not maybe",
                    @"assets\a.looks.csv:3:11: Bar is yes, no or empty, not x",
                    @"assets\a.looks.csv:4:3: the colour red is not six hex digits, red, green and blue, as 00ff00",
                },
                error.Message.Split(Environment.NewLine));
        }

        [Fact]
        public void without_a_name_column_no_row_is_named_wrong()
        {
            var error = Assert.Throws<BuildException>(() => Parse("a.looks.csv", "Color\n00ff00\nred\n"));

            Assert.Equal(
                new[]
                {
                    @"assets\a.looks.csv:1: no column Name",
                    @"assets\a.looks.csv:3:1: the colour red is not six hex digits, red, green and blue, as 00ff00",
                },
                error.Message.Split(Environment.NewLine));
        }

        private static LookFiles.Row RowOf(Region? region, Rgb? color = null, bool round = false)
        {
            return new LookFiles.Row("A", "A", 2, region, color, round, false);
        }

        private static (int, int, int) Rgb(Picture picture, int x, int y)
        {
            return (picture.At(x, y, 2), picture.At(x, y, 1), picture.At(x, y, 0));
        }

        internal static Picture Make(int width, int height, Func<int, int, (int R, int G, int B, int A)> colour)
        {
            var pixels = new byte[width * height * 4];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var (r, g, b, a) = colour(x, y);
                    var i = ((y * width) + x) * 4;
                    (pixels[i], pixels[i + 1], pixels[i + 2], pixels[i + 3]) = ((byte)b, (byte)g, (byte)r, (byte)a);
                }
            }

            return new Picture(width, height, pixels);
        }
    }
}

namespace Moonwell.Build.Tests
{
    /// <summary>A map built with a looks table: its code names the copies and asks for a round one.</summary>
    [Collection("Builds 1")]
    public sealed class LookFilesBuildTests : IDisposable
    {
        private readonly TestFolders folders;

        private static Picture Make(int width, int height, Func<int, int, (int R, int G, int B, int A)> colour) => LookFilesTests.Make(width, height, colour);

        public LookFilesBuildTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_maps_code_names_its_copies_and_finds_a_round_one()
        {
            var copy = folders.TemporaryCopyOfSample();
            var assets = Path.Combine(copy, "assets", "war3mapImported");
            Directory.CreateDirectory(assets);
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), "red-64x32.png"), Path.Combine(assets, "Bar.png"));
            File.WriteAllText(Path.Combine(assets, "Bar.looks.csv"), "Name,Left,Top,Right,Bottom,Round\nHalf,0,0,0.5,1,\nRing,,,,,yes\n");
            File.WriteAllText(Path.Combine(copy, "Hello.cs"), """
                namespace Sample
                {
                    public sealed class Hello : Moonwell.GameComponent
                    {
                        public override void OnGameStart()
                        {
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, Moonwell.Looks.Bar.Half + Moonwell.Looks.Round("x"));
                        }
                    }
                }
                """);

            MapBuild.Run(copy, new BuildOptions(), TextWriter.Null);

            var staged = Path.Combine(copy, "build", "Sample");
            Assert.True(File.Exists(Path.Combine(staged, @"war3mapImported\Bar.Ring.blp")));
            var lua = File.ReadAllText(Path.Combine(staged, "war3map.lua"));
            Assert.Contains(@"war3mapImported\\Bar.Half.blp", lua);
            Assert.Contains(@"""war3mapimported\\bar""", lua);
        }

        [Fact]
        public void a_sheet_of_a_side_that_is_no_power_of_two_is_cut_into_frames_and_not_packed()
        {
            var copy = folders.TemporaryCopyOfSample();
            var assets = Path.Combine(copy, "assets", "war3mapImported");
            Directory.CreateDirectory(assets);
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), "wide-100x64.png"), Path.Combine(assets, "Sheet.png"));
            File.WriteAllText(Path.Combine(assets, "Sheet.looks.csv"), "Name,Frames\nRun,4\n");
            File.WriteAllText(Path.Combine(copy, "Hello.cs"), """
                namespace Sample
                {
                    public sealed class Hello : Moonwell.GameComponent
                    {
                        public override void OnGameStart()
                        {
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, Moonwell.Looks.Sheet.Run[3] + Moonwell.Looks.Sheet.Run0);
                        }
                    }
                }
                """);

            MapBuild.Run(copy, new BuildOptions(), TextWriter.Null);

            var staged = Path.Combine(copy, "build", "Sample");
            for (var frame = 0; frame < 4; frame++)
            {
                Assert.True(File.Exists(Path.Combine(staged, @"war3mapImported\Sheet.Run" + frame + ".blp")));
            }

            Assert.False(File.Exists(Path.Combine(staged, @"war3mapImported\Sheet.blp")));
            var (width, height, _) = Images.Read(Path.Combine(staged, @"war3mapImported\Sheet.Run1.blp"), "frame");
            Assert.Equal((32, 64), (width, height));
        }

        [Fact]
        public void a_folders_icons_each_get_a_round_copy_but_one_with_its_own()
        {
            var copy = folders.TemporaryCopyOfSample();
            var assets = Path.Combine(copy, "assets");
            var wolves = Path.Combine(assets, "Wolves");
            Directory.CreateDirectory(Path.Combine(wolves, "Grey"));
            Directory.CreateDirectory(Path.Combine(wolves, "unpacked"));
            var red = Path.Combine(TestFolders.Fixture("Images"), "red-64x32.png");
            File.Copy(red, Path.Combine(wolves, "BTNOne.png"));
            File.Copy(red, Path.Combine(wolves, "Grey", "Two.png"));
            File.Copy(red, Path.Combine(wolves, "Own.png"));

            // White, with a black border of 4 pixels: cut off for a command button's icon only.
            var bordered = Make(64, 64, (x, y) => x < 4 || y < 4 || x >= 60 || y >= 60 ? (0, 0, 0, 255) : (255, 255, 255, 255));
            Images.Write(Path.Combine(wolves, "BTNEdge.blp"), 64, 64, bordered.Pixels);
            Images.Write(Path.Combine(wolves, "PASBTNEdge.blp"), 64, 64, bordered.Pixels);
            File.Copy(red, Path.Combine(wolves, "unpacked", "Kept.png"));
            File.WriteAllText(Path.Combine(wolves, "Three.tga"), "not read");
            File.WriteAllText(Path.Combine(wolves, "Own.looks.csv"), "Name,Round\nRing,yes\n");
            File.WriteAllText(Path.Combine(assets, "Icons.looks.csv"), "Name,Of,Round\nRound,Wolves,yes\n");
            var log = new StringWriter();

            MapBuild.Run(copy, new BuildOptions(), log);

            var staged = Path.Combine(copy, "build", "Sample");
            Assert.True(File.Exists(Path.Combine(staged, @"Wolves\BTNOne.Round.blp")));
            Assert.True(File.Exists(Path.Combine(staged, @"Wolves\Grey\Two.Round.blp")));
            Assert.True(File.Exists(Path.Combine(staged, @"Wolves\Own.Ring.blp")));
            Assert.False(File.Exists(Path.Combine(staged, @"Wolves\Own.Round.blp")));
            Assert.False(File.Exists(Path.Combine(staged, @"Wolves\unpacked\Kept.Round.blp")));
            Assert.InRange(MiddleOfLeftSide("BTNEdge"), 200, 255);
            Assert.InRange(MiddleOfLeftSide("PASBTNEdge"), 0, 60);
            Assert.Contains(@"warning: assets\Icons.looks.csv:2:7: no round copy of Wolves\Three.tga, so it stays square: the build copies PNG and BLP textures only", log.ToString());
            var entry = File.ReadAllText(Path.Combine(copy, "build", "generated", "MapMain.g.cs"));
            Assert.Contains("InstallRoundIcons(\"Round\", new string[] { \"wolves\\\\btnedge\", \"wolves\\\\btnone\", \"wolves\\\\grey\\\\two\", \"wolves\\\\pasbtnedge\" });", entry);
            Assert.Contains("InstallRoundIcons(\"Ring\", new string[] { \"wolves\\\\own\" });", entry);

            int MiddleOfLeftSide(string icon)
            {
                var (width, _, pixels) = Images.Read(Path.Combine(staged, "Wolves", icon + ".Round.blp"), icon);
                return pixels[((32 * width) + 2) * 4];
            }
        }

        [Fact]
        public void every_folder_of_names_that_is_not_there_is_a_mistake_of_the_list()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Wolves"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, "Icons.looks.csv"), "Name,Of,Round\nRound,Wolfs,yes\nWolves,Wolves,yes\nEvery,objects,yes\nBears,Bears/Grey,yes\n");

            var error = Assert.Throws<BuildException>(() => LookFiles.WriteNames(project));

            Assert.Equal(
                new[]
                {
                    @"assets\Icons.looks.csv:2:7: Of is objects or a folder in assets, and there is no assets\Wolfs",
                    @"assets\Icons.looks.csv:5:7: Of is objects or a folder in assets, and there is no assets\Bears\Grey",
                },
                error.Message.Split(Environment.NewLine));
        }

        [Fact]
        public void every_folder_gone_since_the_tables_were_read_is_a_mistake_of_the_round_copies_at_its_of_cell()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Wolves"));
            Directory.CreateDirectory(Path.Combine(project.AssetsFolder, "Bears"));
            File.WriteAllText(Path.Combine(project.AssetsFolder, "Icons.looks.csv"), "Name,Of,Round\nWolves,Wolves,yes\nBears,Bears,yes\n");
            var tables = LookFiles.Read(project);
            Directory.Delete(Path.Combine(project.AssetsFolder, "Wolves"));
            Directory.Delete(Path.Combine(project.AssetsFolder, "Bears"));

            var error = Assert.Throws<BuildException>(() => LookFiles.Rounds(project, tables, _ => Array.Empty<string>(), TextWriter.Null));

            Assert.Equal(
                new[]
                {
                    @"assets\Icons.looks.csv:2:8: Of is objects or a folder in assets, and there is no assets\Wolves",
                    @"assets\Icons.looks.csv:3:7: Of is objects or a folder in assets, and there is no assets\Bears",
                },
                error.Message.Split(Environment.NewLine));
        }

        [InstallFact]
        public void every_icon_the_object_data_names_gets_a_round_copy_in_every_graphics_mode()
        {
            var copy = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(copy, "Wolves.cs"), """
                namespace Sample
                {
                    [Moonwell.Objects.ObjectId("h0P1")]
                    [Moonwell.Objects.AllowUnused]
                    public class Priestess : Moonwell.Objects.Human.Units.Priest
                    {
                    }

                    [Moonwell.Objects.ObjectId("h0P2")]
                    [Moonwell.Objects.AllowUnused]
                    public class Wolf : Moonwell.Objects.Human.Units.Footman
                    {
                        public Wolf()
                        {
                            Default.Icon = @"war3mapImported\Wolf.blp";
                        }
                    }
                }
                """);
            Directory.CreateDirectory(Path.Combine(copy, "assets", "war3mapImported"));
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), "red-64x32.png"), Path.Combine(copy, "assets", "war3mapImported", "Wolf.png"));
            File.WriteAllText(Path.Combine(copy, "assets", "Icons.looks.csv"), "Name,Of,Round\nRound,objects,yes\n");

            MapBuild.Run(copy, new BuildOptions(), TextWriter.Null);

            var staged = Path.Combine(copy, "build", "Sample");
            Assert.True(File.Exists(Path.Combine(staged, @"war3mapImported\Wolf.Round.blp")));

            // The Priest's icon differs by graphics mode: BTNPriest in Classic, BTNPriestV1 in Reforged.
            Assert.True(File.Exists(Path.Combine(staged, @"ReplaceableTextures\CommandButtons\BTNPriest.Round.blp")));
            Assert.True(File.Exists(Path.Combine(staged, @"ReplaceableTextures\CommandButtons\BTNPriestV1.Round.blp")));
            Assert.Contains(@"""replaceabletextures\\commandbuttons\\btnpriestv1""", File.ReadAllText(Path.Combine(staged, "war3map.lua")));
        }
    }
}
