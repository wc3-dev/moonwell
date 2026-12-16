using Moonwell.GameData;
using Moonwell.MapFiles;
using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The paths the map names that neither the game nor the map has (decision 251), and the assets nothing names (decision 252).</summary>
    [Collection("Builds 1")]
    public sealed class AssetChecksBuildTests : IDisposable
    {
        private readonly TestFolders folders;

        public AssetChecksBuildTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_game_folder_named_by_the_variable_that_holds_no_install_is_a_warning_that_names_the_cached_scripts()
        {
            Assert.Equal(
                @"warning: the game's files cannot be read (No Warcraft III install in C:\Nope), so the paths the map names are not checked; the build compiled with the common.j and Blizzard.j kept in C:\Cache, not read from the game",
                AssetChecks.CannotRead(@"No Warcraft III install in C:\Nope", true, @"C:\Cache"));
            var empty = folders.TemporaryFolderOutsideRepository();
            Assert.True(AssetChecks.NamesNoInstall(empty));
        }

        [Fact]
        public void no_game_at_all_is_a_note_and_not_a_warning()
        {
            Assert.Equal(
                "note: the game's files cannot be read (No Warcraft III install in C:\\Program Files (x86)\\Warcraft III), so the paths the map names are not checked",
                AssetChecks.CannotRead(@"No Warcraft III install in C:\Program Files (x86)\Warcraft III", false, @"C:\Cache"));
            Assert.False(AssetChecks.NamesNoInstall(null));
            Assert.False(AssetChecks.NamesNoInstall("  "));
            Assert.False(AssetChecks.NamesNoInstall(GameInstall.Find()));
        }

        [InstallFact]
        public void a_path_neither_the_game_nor_the_map_has_is_warned_of_naming_its_user()
        {
            var project = folders.TemporaryCopyOf("Sample");
            var objects = Path.Combine(project, "Objects.cs");
            File.WriteAllText(objects, File.ReadAllText(objects).Replace(
                "Name = \"Arthas\";",
                "Name = \"Arthas\";\n            Default.Icon = @\"war3mapImported\\BTNArthas.blp\";\n            Default.Model = @\"Units\\Human\\Footman\\Footman.mdl\";"));
            File.WriteAllText(Path.Combine(project, "Looks.cs"), """
                using Moonwell;

                namespace Sample
                {
                    public sealed class Looks : GameComponent
                    {
                        public override void OnGameStart()
                        {
                            System.Action show = () => Game.Print(@"war3mapImported\Typo.blp");
                            show();
                            Game.Print(@"war3mapImported\Shield.blp");
                            Game.Print(@"ReplaceableTextures\CommandButtons\BTNFootman.blp");
                            Game.Print(@"Units\Human\Footman\FootmanYes1.wav");
                            Game.Print(@"Units\Human\HeroPaladin\HeroPaladinWhat1.flac");
                            Game.Print(@"{0}.blp");
                        }
                    }
                }
                """);
            CopyImage("glass-32.png", project, @"war3mapImported\Shield.png");

            var output = Build(project);

            var warnings = Lines(output, "warning  ");
            Assert.Equal(
                new[]
                {
                    @"warning  Sample.Arthas: uico names war3mapImported\BTNArthas.blp, which neither the game nor the map has",
                    @"warning  Sample.Looks's code names war3mapImported\Typo.blp, which neither the game nor the map has",
                },
                warnings);
        }

        [InstallFact]
        public void a_comma_list_in_the_code_is_split_and_each_path_is_checked()
        {
            var project = folders.TemporaryCopyOf("Sample");
            File.WriteAllText(Path.Combine(project, "Looks.cs"), """
                using Moonwell;

                namespace Sample
                {
                    public sealed class Looks : GameComponent
                    {
                        public override void OnGameStart()
                        {
                            Game.Print(@"Units\Human\Footman\Footman.mdl, war3mapImported\Typo.mdl");
                        }
                    }
                }
                """);

            var warnings = Lines(Build(project), "warning  ");

            Assert.Equal(new[] { @"warning  Sample.Looks's code names war3mapImported\Typo.mdl, which neither the game nor the map has" }, warnings);
        }

        [InstallFact]
        public void the_objects_the_map_keeps_are_checked_with_each_path_of_a_list_and_each_variation_of_a_model()
        {
            var project = folders.TemporaryCopyOf("Sample");
            foreach (var number in new[] { "0", "1", "2" })
            {
                Directory.CreateDirectory(Path.Combine(project, "assets", "Models"));
                File.WriteAllText(Path.Combine(project, "assets", "Models", $"Gate_{number}.mdx"), "x");
            }

            File.WriteAllText(Path.Combine(project, "Looks.cs"), "namespace Sample { public sealed class Looks { public string Gates = @\"Models\\Gate_0.mdx,Models\\Gate_1.mdx,Models\\Gate_2.mdx\"; } }");
            WriteKept(project, Kind.Unit, file => file.AddCustom("hfoo", "h000").Set("umdl", 0, 0, new FieldValue.Text(@"Units\Human\Footman\Footman.mdl, war3mapImported\Gone.mdl")));
            WriteKept(project, Kind.Destructable, file =>
            {
                var three = file.AddCustom("LTlt", "B000");
                three.Set("bfil", 0, 0, new FieldValue.Text(@"Models\Gate_.mdl"));
                three.Set("bvar", 0, 0, new FieldValue.Int(3));
                var four = file.AddCustom("LTlt", "B001");
                four.Set("bfil", 0, 0, new FieldValue.Text(@"Models\Gate_.mdl"));
                four.Set("bvar", 0, 0, new FieldValue.Int(4));
            });

            var warnings = Lines(Build(project), "warning  ").Where(line => line.Contains(" names ", StringComparison.Ordinal)).ToArray();

            Assert.Equal(
                new[]
                {
                    @"warning  war3map.w3u h000: umdl names war3mapImported\Gone.mdl, which neither the game nor the map has",
                    @"warning  war3map.w3b B001: bfil names Models\Gate_.mdl, whose variation Models\Gate_3.mdl neither the game nor the map has",
                },
                warnings);
        }

        [InstallFact]
        public void a_destructable_that_sets_no_variation_count_is_checked_for_the_variations_of_its_standard_object()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "assets", "Models"));
            File.WriteAllText(Path.Combine(project, "assets", "Models", "Fence_0.mdx"), "x");
            WriteKept(project, Kind.Destructable, file =>
            {
                // Based on a standard destructable of several variations; it sets only its model's path.
                file.AddCustom("LTlt", "B000").Set("bfil", 0, 0, new FieldValue.Text(@"Models\Fence_.mdl"));
            });

            var warnings = Lines(Build(project), "warning  ").Where(line => line.Contains("bfil names", StringComparison.Ordinal)).ToArray();

            Assert.Equal(
                new[] { @"warning  war3map.w3b B000: bfil names Models\Fence_.mdl, whose variation Models\Fence_1.mdl neither the game nor the map has" },
                warnings);
        }

        [InstallFact]
        public void the_object_data_in_the_assets_at_the_games_paths_is_checked()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "assets", "Units"));
            File.WriteAllText(
                Path.Combine(project, "assets", "Units", "HumanUnitFunc.txt"),
                "[hfoo]\nArt=war3mapImported\\BTNGone.blp\nSpecialArt=Units\\Human\\Footman\\Footman.mdl,war3mapImported\\Lost.mdl\n");
            File.WriteAllText(
                Path.Combine(project, "assets", "Units", "UnitData.slk"),
                "ID;P\nC;X1;Y1;K\"unitID\"\nC;X2;K\"file\"\nC;X1;Y2;K\"h000\"\nC;X2;K\"war3mapImported\\Missing.mdl\"\nE\n");
            File.WriteAllText(Path.Combine(project, "assets", "Units", "Elsewhere.txt"), "[h000]\nArt=war3mapImported\\BTNNotGame.blp\n");

            var warnings = Lines(Build(project), "warning  ");

            Assert.Contains(@"warning  assets\Units\HumanUnitFunc.txt: hfoo Art names war3mapImported\BTNGone.blp, which neither the game nor the map has", warnings);
            Assert.Contains(@"warning  assets\Units\HumanUnitFunc.txt: hfoo SpecialArt names war3mapImported\Lost.mdl, which neither the game nor the map has", warnings);
            Assert.Contains(@"warning  assets\Units\UnitData.slk: h000 file names war3mapImported\Missing.mdl, which neither the game nor the map has", warnings);
            Assert.DoesNotContain(warnings, line => line.Contains("Elsewhere.txt", StringComparison.Ordinal) || line.Contains("Footman.mdl", StringComparison.Ordinal));
        }

        private static void WriteKept(string project, Kind kind, Action<ObjectFile> fill)
        {
            var path = Path.Combine(project, "map", Kinds.MainName(kind));
            var table = SourceObjectFile.Read(path, kind);
            fill(table.File);
            table.Write(path);
        }

        [InstallFact]
        public void the_assets_nothing_names_are_listed_in_one_warning()
        {
            var project = folders.TemporaryCopyOf("Sample");
            File.WriteAllText(Path.Combine(project, "Looks.cs"), """
                using Moonwell;

                namespace Sample
                {
                    public sealed class Looks : GameComponent
                    {
                        public override void OnGameStart()
                        {
                            Game.Print("war3mapImported\\BTNNamed.blp");
                            Game.Print("Hero.mdx");
                        }
                    }
                }
                """);
            CopyImage("red-64x32.png", project, @"war3mapImported\BTNNamed.png");
            CopyImage("red-64x32.png", project, @"war3mapImported\Lost.png");
            CopyImage("red-64x32.png", project, @"ReplaceableTextures\CommandButtons\BTNFootman.png");
            foreach (var model in new[] { "Hero.mdx", "Hero_portrait.mdx", @"_DE.w3mod\Hero.mdx", @"_DE.w3mod\Units\Human\Footman\Footman.mdx", @"Sounds\Lost.wav" })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(project, "assets", model))!);
                File.WriteAllText(Path.Combine(project, "assets", model), "x");
            }

            var output = Build(project);

            // Named by the code, a game file it replaces, a portrait of a named model, an override under any .w3mod folder of a used or game path, its own grey copy and a text file are not listed.
            Assert.Equal(
                new[] { @"warning  nothing in the map names these assets, so they may be unused (a path the code puts together while the game runs is not seen): assets\Sounds\Lost.wav, assets\war3mapImported\Lost.png" },
                Lines(output, "warning  "));
        }

        [InstallFact]
        public void a_texture_a_model_names_that_neither_the_game_nor_the_map_has_is_warned_of_naming_the_model()
        {
            var project = folders.TemporaryCopyOf("Sample");
            File.WriteAllText(Path.Combine(project, "Looks.cs"), """
                using Moonwell;

                namespace Sample
                {
                    public sealed class Looks : GameComponent
                    {
                        public override void OnGameStart()
                        {
                            Game.Print("Hero.mdx");
                        }
                    }
                }
                """);
            CopyImage("glass-32.png", project, @"Textures\Mine.png");
            File.WriteAllBytes(
                Path.Combine(project, "assets", "Hero.mdx"),
                Model("", @"Textures\Mine.blp", @"Textures\Typo.blp", @"Textures\Typo.blp", @"ReplaceableTextures\CommandButtons\BTNFootman.blp"));

            var output = Build(project);

            // A replaceable texture has no path, the map has one as a PNG, the game has another, and one named twice is warned of once.
            Assert.Equal(
                new[] { @"warning  the model Hero.mdx names the texture Textures\Typo.blp, which neither the game nor the map has" },
                Lines(output, "warning  "));
        }

        [Fact]
        public void a_file_that_is_no_model_or_is_cut_short_names_no_textures()
        {
            Assert.Empty(AssetChecks.Textures(new byte[] { (byte)'x' }));
            Assert.Empty(AssetChecks.Textures(Model(@"Textures\A.blp")[..^10]));
        }

        // A model with a version chunk and a texture chunk, as an .mdx holds them.
        private static byte[] Model(params string[] textures)
        {
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write("MDLX"u8);
            writer.Write("VERS"u8);
            writer.Write(4);
            writer.Write(800);
            writer.Write("TEXS"u8);
            writer.Write(textures.Length * 268);
            foreach (var texture in textures)
            {
                writer.Write(texture.Length == 0 ? 1 : 0);
                writer.Write(System.Text.Encoding.Latin1.GetBytes(texture.PadRight(260, '\0')));
                writer.Write(0);
            }

            return stream.ToArray();
        }

        private static string[] Lines(string output, string start)
        {
            return output.Split('\n').Select(line => line.Trim()).Where(line => line.StartsWith(start, StringComparison.Ordinal)).ToArray();
        }

        private static void CopyImage(string fixture, string project, string relative)
        {
            var target = Path.Combine(project, "assets", relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(TestFolders.Fixture("Images"), fixture), target);
        }

        private static string Build(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
            return output.ToString();
        }
    }
}
