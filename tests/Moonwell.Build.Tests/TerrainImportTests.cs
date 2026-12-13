using System.Text;
using Moonwell.GameData;
using Moonwell.MapFiles;
using Moonwell.Tool;
using War3Net.Build.Common;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;
using War3Net.IO.Mpq;
using Place2 = System.Numerics.Vector2;
using Place3 = System.Numerics.Vector3;
using WorldEditorCamera = War3Net.Build.Environment.Camera;
using WorldEditorRegion = War3Net.Build.Environment.Region;

namespace Moonwell.Build.Tests
{
    /// <summary><c>moonwell import --terrain</c>: another map's ground, and its doodads when asked for, in a project's map (J137).</summary>
    [Collection("Builds 5")]
    public sealed class TerrainImportTests : IDisposable
    {
        // The files of the ground, all of which the other map has.
        private static readonly string[] GroundFiles = { "war3map.shd", "war3map.w3e", "war3map.wpm", "war3mapMap.blp" };

        private readonly TestFolders folders;

        public TerrainImportTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void without_write_it_tells_what_it_would_replace_and_changes_nothing()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            var before = Snapshot(project);

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--doodads");

            Assert.True(exitCode == 0, error);
            Assert.Contains(@"note     other.w3x has 96x64 tiles of ground, Ashenvale; map\ has 64x64, LordaeronSummer", output);
            Assert.Contains(@"note     replaces in map\: war3map.doo, war3map.shd, war3map.w3e, war3map.wpm, war3mapMap.blp", output);
            Assert.Contains(@"note     changes in map\war3map.w3i: the size, camera bounds and tileset, and nothing else", output);
            Assert.Contains("note     nothing is written yet; to change map\\, close World Editor and run the command again with --write", output);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void without_write_it_goes_on_with_a_warning_when_the_projects_packages_are_of_another_version()
        {
            var project = folders.TemporaryCopyOfSample();
            Pin(project, "0.1.0");
            var other = Other(96, 64);
            var before = Snapshot(project);

            var (exitCode, output, error) = Run("import", other, "--terrain", project);

            Assert.True(exitCode == 0, error);
            Assert.Contains("warning  the map's Moonwell packages are 0.1.0 and this moonwell is", output);
            Assert.Contains(@"note     other.w3x has 96x64 tiles of ground, Ashenvale; map\ has 64x64, LordaeronSummer", output);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void the_warning_for_an_older_map_names_the_page_of_what_it_has_to_change()
        {
            var project = folders.TemporaryCopyOfSample();
            Pin(project, "0.1.0");

            var (exitCode, output, error) = Run("import", Other(96, 64), "--terrain", project);

            Assert.True(exitCode == 0, error);
            Assert.Contains("What a map has to change between 0.1.0 and ", output);
            Assert.Contains("https://github.com/wc3-dev/moonwell/blob/main/docs/breaking.md", output);
        }

        [Fact]
        public void the_warning_for_a_newer_map_does_not_name_the_page()
        {
            var project = folders.TemporaryCopyOfSample();
            Pin(project, "99.0.0");

            var (exitCode, output, error) = Run("import", Other(96, 64), "--terrain", project);

            Assert.True(exitCode == 0, error);
            Assert.Contains("warning  the map's Moonwell packages are 99.0.0 and this moonwell is", output);
            Assert.DoesNotContain("What a map has to change", output);
        }

        [Fact]
        public void with_write_it_still_stops_when_the_projects_packages_are_of_another_version()
        {
            var project = folders.TemporaryCopyOfSample();
            Pin(project, "0.1.0");
            var before = Snapshot(project);

            var (exitCode, _, error) = Run("import", Other(96, 64), "--terrain", project, "--write");

            Assert.Equal(1, exitCode);
            Assert.Contains("they must be one version", error);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void the_ground_of_another_size_is_taken_and_the_rest_of_the_map_stays()
        {
            var project = folders.TemporaryCopyOfSample();
            Place(project, 0f, 0f);
            var other = Other(96, 64);
            var before = Snapshot(project);

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--write");

            Assert.True(exitCode == 0, error);
            Assert.Contains(@"✓ Wrote war3map.shd, war3map.w3e, war3map.w3i, war3map.wpm, war3mapMap.blp in map\", output);
            Assert.Contains("other.w3x's doodads are not taken (--doodads takes them)", output);
            Assert.DoesNotContain("leaves outside", output);
            var after = Snapshot(project);
            foreach (var name in GroundFiles)
            {
                Assert.Equal(Convert.ToHexString(File.ReadAllBytes(Path.Combine(other, name))), after[name]);
            }

            Assert.Equal(before.Where(Kept), after.Where(Kept));

            var info = ReadInfo(Path.Combine(project, "map"));
            var wanted = ReadInfo(other);
            Assert.Equal((84, 52, Tileset.Ashenvale), (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight, info.Tileset));
            Assert.Equal((wanted.CameraBounds.BottomLeft, wanted.CameraBounds.TopRight), (info.CameraBounds.BottomLeft, info.CameraBounds.TopRight));
            Assert.Equal(wanted.CameraBoundsComplements!.ToString(), info.CameraBoundsComplements!.ToString());

            // With its old size back, the info file is the one it was.
            var original = ReadInfo(Path.Combine(TestFolders.Fixture("Sample"), "map"));
            SetGround(info, original);
            Assert.Equal(before["war3map.w3i"], Convert.ToHexString(Bytes(writer => writer.Write(info))));

            static bool Kept(KeyValuePair<string, string> file) => !GroundFiles.Contains(file.Key) && file.Key != "war3map.w3i";
        }

        [Fact]
        public void a_smaller_ground_names_what_it_leaves_outside_and_keeps_it()
        {
            var project = folders.TemporaryCopyOfSample();
            Place(project, 3000f, 2500f);
            var before = Snapshot(project);

            var (exitCode, output, error) = Run("import", Other(32, 32), "--terrain", project, "--write");

            Assert.True(exitCode == 0, error);
            Assert.Contains("warning  units the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: hfoo_0900 (3000, 2500)", output);
            Assert.Contains("warning  items the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: ratc_0901 (3000, 2500)", output);
            Assert.Contains("warning  start locations the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: Player 1 (3000, 2500)", output);
            Assert.Contains("warning  doodads and destructables the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: LTlt_0902 (3000, 2500)", output);
            Assert.Contains("warning  regions the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: Spawn (0, 0 to 3000, 2500)", output);
            Assert.Contains("warning  cameras the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: Intro (3000, 2500)", output);
            var after = Snapshot(project);
            foreach (var name in new[] { "war3mapUnits.doo", "war3map.doo", "war3map.w3r", "war3map.w3c" })
            {
                Assert.Equal(before[name], after[name]);
            }
        }

        [Fact]
        public void the_same_ground_again_changes_nothing()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            Run("import", other, "--terrain", project, "--doodads", "--write");
            var before = Snapshot(project);

            var (exitCode, output, _) = Run("import", other, "--terrain", project, "--doodads", "--write");

            Assert.Equal(0, exitCode);
            Assert.Contains(@"note     map\ already has this ground", output);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void the_ground_and_the_doodads_of_another_size_build()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            var doodads = Doodads(skins: false, Doodad("LTlt", 1), Doodad("YTpb", 2));
            doodads.Doodads[1].MapItemTableId = 0;
            WriteDoodads(other, doodads);

            var taken = Run("import", other, "--terrain", project, "--doodads", "--write");
            var (exitCode, output, error) = Run("build", project);

            Assert.True(taken.ExitCode == 0, taken.Error);
            Assert.Contains("note     other.w3x's doodads have no skin ids (the layout before 1.32); they are written with them", taken.Output);
            Assert.Contains("warning  these drop items from other.w3x's item tables, which are not taken, so they drop none from a table here: YTpb_0002", taken.Output);
            Assert.True(exitCode == 0, error + output);
            var staged = Path.Combine(project, "build", "Sample");
            Assert.Equal((84, 52), (ReadInfo(staged).PlayableMapAreaWidth, ReadInfo(staged).PlayableMapAreaHeight));
            Assert.Equal(Tileset.Ashenvale, ReadInfo(staged).Tileset);
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(staged, "war3map.w3e"))))
            {
                var ground = reader.ReadMapEnvironment();
                Assert.Equal((96u, 64u), (ground.Width, ground.Height));
            }

            var written = ReadDoodads(staged);
            Assert.True(written.UseNewFormat);
            Assert.Equal(new[] { "LTlt", "YTpb" }, written.Doodads.Select(doodad => doodad.SkinId.ToRawcode()));
            Assert.All(written.Doodads, doodad => Assert.Equal(-1, doodad.MapItemTableId));
        }

        [Fact]
        public void doodads_taken_keep_their_lights_whether_the_file_is_copied_or_fitted_and_written_again()
        {
            var lit = File.ReadAllBytes(Path.Combine(TestFolders.Fixture("DoodadLights"), "war3map.doo"));

            // Taken as they are: the file is copied.
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            File.WriteAllBytes(Path.Combine(other, "war3map.doo"), lit);
            var (exitCode, _, error) = Run("import", other, "--terrain", project, "--doodads", "--write");
            Assert.True(exitCode == 0, error);
            Assert.Equal(lit, File.ReadAllBytes(Path.Combine(project, "map", "war3map.doo")));

            // Taken with an item table the project does not have: the file is fitted and written by War3Net, and has the lights it read.
            project = folders.TemporaryCopyOfSample();
            other = Other(96, 64);
            var tabled = ReadDoodadBytes(lit);
            tabled.Doodads[1].MapItemTableId = 0;
            WriteDoodads(other, tabled);
            Assert.NotEqual(lit, File.ReadAllBytes(Path.Combine(other, "war3map.doo")));
            var taken = Run("import", other, "--terrain", project, "--doodads", "--write");
            Assert.True(taken.ExitCode == 0, taken.Error);
            Assert.Contains("these drop items from other.w3x's item tables", taken.Output);
            Assert.Equal(lit, File.ReadAllBytes(Path.Combine(project, "map", "war3map.doo")));
        }

        [Fact]
        public void what_the_doodads_need_and_the_project_lacks_is_named()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(64, 64);
            var dropping = Doodad("LTlt", 3);
            dropping.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I000".FromRawcode(), Chance = 100 } } });
            WriteDoodads(other, Doodads(skins: true, Doodad("D000", 1), Doodad("B000", 2), dropping));
            WriteObjects(other, Kind.Doodad, file =>
            {
                var rock = file.AddCustom("LRrk", "D000");
                rock.Set("dnam", 0, 0, new FieldValue.Text("TRIGSTR_900"));
                rock.Set("dfil", 0, 0, new FieldValue.Text(@"war3mapImported\Rock.mdl"));
                file.AddCustom("LRrk", "D001");
            });
            WriteObjects(other, Kind.Destructable, file =>
            {
                file.AddCustom("LTlt", "B000").Set("btxf", 0, 0, new FieldValue.Text(@"war3mapImported\Bark"));
                file.AddOriginal("LTlt").Set("bnam", 0, 0, new FieldValue.Text("Oak"));
            });
            WriteObjects(other, Kind.Item, file => file.AddCustom("ratc", "I000").Set("unam", 0, 0, new FieldValue.Text("Acorn")));
            File.AppendAllText(Path.Combine(other, "war3map.wts"), "\r\nSTRING 900\r\n{\r\nBig Rock\r\n}\r\n");
            Import(other, @"war3mapImported\Rock0.mdx", Model(@"war3mapImported\Stone.blp"));
            Import(other, @"war3mapImported\Rock1.mdx", Model("Textures\\Grass.blp"));
            Import(other, @"war3mapImported\Stone.blp");
            Import(other, @"war3mapImported\Bark.blp");
            Import(other, @"war3mapImported\Unused.mdx");
            Import(other, @"ReplaceableTextures\LordaeronTree\LordaeronSummerTree.blp");
            Import(other, @"ReplaceableTextures\CommandButtons\BTNMine.blp");
            Import(other, @"TerrainArt\Ashenvale\Ashen_Dirt.blp");

            // The project has one id of its own, one of the same object, and one of the files.
            WriteObjects(Path.Combine(project, "map"), Kind.Destructable, file =>
            {
                file.AddCustom("YTpb", "B000");
                file.AddOriginal("LTlt").Set("bnam", 0, 0, new FieldValue.Text("Oak"));
            });
            Import(Path.Combine(project, "assets"), @"war3mapImported\Rock1.mdx");

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--doodads");

            Assert.True(exitCode == 0, error);
            Assert.Contains("warning  the doodads use objects of other.w3x that are not taken; declare them with the same ids, or make them in World Editor: doodad D000 \"Big Rock\" (new, from LRrk), item I000 \"Acorn\" (new, from ratc)" + Environment.NewLine, output);
            Assert.Contains("warning  the doodads use objects of other.w3x whose ids the project has too, and the project's are used; check that they are the same: destructable B000 (new, from LTlt)" + Environment.NewLine, output);
            Assert.Contains(@"warning  the ground may use files of other.w3x that are not taken; put them in assets\ at the same paths: TerrainArt\Ashenvale\Ashen_Dirt.blp" + Environment.NewLine, output);
            var files = Assert.Single(output.Split(Environment.NewLine), line => line.StartsWith("warning  the doodads may use files of other.w3x", StringComparison.Ordinal));
            Assert.Equal(
                new[] { @"ReplaceableTextures\LordaeronTree\LordaeronSummerTree.blp", @"war3mapImported\Bark.blp", @"war3mapImported\Rock0.mdx", @"war3mapImported\Stone.blp" },
                files[(files.LastIndexOf(": ", StringComparison.Ordinal) + 2)..].Split(", ").Order(StringComparer.Ordinal));
        }

        [Fact]
        public void without_the_doodads_only_the_grounds_own_files_are_named()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(64, 64);
            WriteDoodads(other, Doodads(skins: true, Doodad("D000", 1)));
            WriteObjects(other, Kind.Doodad, file => file.AddCustom("LRrk", "D000"));
            Import(other, @"TerrainArt\Ashenvale\Ashen_Dirt.blp");

            var (_, output, _) = Run("import", other, "--terrain", project);

            Assert.Contains(@"the ground may use files of other.w3x that are not taken; put them in assets\ at the same paths: TerrainArt\Ashenvale\Ashen_Dirt.blp", output);
            Assert.DoesNotContain("D000", output);
        }

        [Fact]
        public void doodads_the_project_placed_are_replaced_with_a_warning()
        {
            var project = folders.TemporaryCopyOfSample();
            Place(project, 0f, 0f);

            var (_, output, _) = Run("import", Other(64, 64), "--terrain", project, "--doodads");

            Assert.Contains(@"warning  the 1 doodads and destructables placed in map\ are replaced, and with them the names code finds them by (Placed.Destructables, Destructable.Named)", output);
        }

        [Fact]
        public void a_protected_archive_with_no_file_list_gives_its_ground()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            var archive = Path.Combine(Path.GetDirectoryName(other)!, "protected.w3x");
            var files = GroundFiles.Append("war3map.w3i").Append("war3map.doo").Select(name => MpqFile.New(File.OpenRead(Path.Combine(other, name)), name)).ToList();
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { ListFileCreateMode = MpqFileCreateMode.None, AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            var (exitCode, _, error) = Run("import", archive, "--terrain", project, "--doodads", "--write");

            Assert.True(exitCode == 0, error);
            foreach (var name in GroundFiles.Append("war3map.doo"))
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(other, name)), File.ReadAllBytes(Path.Combine(project, "map", name)));
            }
        }

        [Fact]
        public void shadows_that_do_not_fit_go_and_the_minimap_stays_when_the_other_map_has_none()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            File.WriteAllBytes(Path.Combine(other, "war3map.shd"), new byte[16]);
            File.Delete(Path.Combine(other, "war3mapMap.blp"));
            var minimap = Path.Combine(project, "map", "war3mapMap.blp");
            var before = File.ReadAllBytes(minimap);

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--write");

            Assert.True(exitCode == 0, error);
            Assert.Contains("warning  other.w3x's war3map.shd is not its ground's size, which the game refuses, so it is not taken", output);
            Assert.Contains(@"note     removes from map\, as other.w3x has none for its ground: war3map.shd", output);
            Assert.Contains(@"warning  other.w3x has no minimap image, so map\ keeps its own", output);
            Assert.False(File.Exists(Path.Combine(project, "map", "war3map.shd")));
            Assert.Equal(before, File.ReadAllBytes(minimap));
        }

        [Theory]
        [InlineData("war3map.w3e", "has no war3map.w3e, so it has no ground to take")]
        [InlineData("war3map.w3i", "has no war3map.w3i, which holds its size and camera bounds")]
        [InlineData("war3map.doo", "has no war3map.doo, so it has no doodads to take")]
        public void a_map_without_a_file_it_needs_changes_nothing(string missing, string problem)
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(96, 64);
            File.Delete(Path.Combine(other, missing));
            var before = Snapshot(project);

            var (exitCode, _, error) = Run("import", other, "--terrain", project, "--doodads", "--write");

            Assert.Equal(1, exitCode);
            Assert.Contains(problem, error);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void doodads_with_skin_ids_are_refused_by_a_project_of_an_older_game()
        {
            var project = folders.TemporaryCopyOfSample();
            var map = Path.Combine(project, "map");
            var info = ReadInfo(map);
            info.FormatVersion = MapInfoFormatVersion.v28;
            info.GameVersion = new Version(1, 31, 1, 12164);
            WriteInfo(map, info);
            var other = Other(96, 64);
            WriteDoodads(other, Doodads(skins: true, Doodad("LTlt", 1)));
            var before = Snapshot(project);

            var (exitCode, _, error) = Run("import", other, "--terrain", project, "--doodads", "--write");

            Assert.Equal(1, exitCode);
            Assert.Contains(@"other.w3x's doodads have skin ids (the layout of 1.32 on), which the game does not read beside the older map\war3map.w3i", error);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void stock_gives_custom_doodads_destructables_and_drops_their_stock_base_and_the_project_builds()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = StockOther();

            var taken = Run("import", other, "--terrain", project, "--doodads", "--stock", "--write");
            var (exitCode, output, error) = Run("build", project);

            Assert.True(taken.ExitCode == 0, taken.Error);
            Assert.Contains("note     --stock doodads: 3 given a stock type, 0 left out", taken.Output);
            Assert.Contains("note     --stock destructables: 2 given a stock type, 0 left out", taken.Output);
            Assert.Contains("note     --stock item drops: 3 given a stock item, 0 removed", taken.Output);
            Assert.Contains("note     --stock doodad D000 -> LRrk: 1 placement", taken.Output);
            Assert.Contains("note     --stock doodad D001 -> LRrk (through D000): 2 placements", taken.Output);
            Assert.Contains("note     --stock destructable B000 -> LTlt: 2 placements", taken.Output);
            Assert.Contains("note     --stock item I000 -> ratc: 2 drops", taken.Output);
            Assert.Contains("note     --stock item I001 -> ratc (through I000): 1 drop", taken.Output);
            Assert.DoesNotContain("the doodads use objects of other.w3x that are not taken", taken.Output);

            var written = ReadDoodads(Path.Combine(project, "map"));
            Assert.Equal(new[] { "LRrk", "LRrk", "LRrk", "LTlt", "LTlt", "LTlt" }, written.Doodads.Select(doodad => doodad.TypeId.ToRawcode()));
            Assert.Equal(written.Doodads.Select(doodad => doodad.TypeId), written.Doodads.Select(doodad => doodad.SkinId));
            Assert.Equal(new[] { 1, 2, 3, 4, 5, 6 }, written.Doodads.Select(doodad => doodad.CreationNumber));
            var drops = written.Doodads[3].ItemTableSets.Select(set => set.Items.Select(item => (item.ItemId.ToRawcode(), item.Chance)).ToList()).ToList();
            Assert.Equal(2, drops.Count);
            Assert.Equal(new[] { ("ratc", 50), ("ratc", 50) }, drops[0]);
            Assert.Equal(new[] { ("ratc", 100) }, drops[1]);
            Assert.Equal("ratc", Assert.Single(written.Doodads[4].ItemTableSets).Items[0].ItemId.ToRawcode());
            Assert.True(exitCode == 0, error + output);
        }

        [Fact]
        public void stock_leaves_out_a_placement_and_removes_a_drop_whose_base_is_not_found_and_says_so()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = Other(64, 64);
            var lost = Doodad("D002", 1);
            var cycle = Doodad("D003", 2);
            var kept = Doodad("LTlt", 3);
            kept.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I002".FromRawcode(), Chance = 100 } } });
            kept.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I002".FromRawcode(), Chance = 40 }, new RandomItemSetItem { ItemId = "ratc".FromRawcode(), Chance = 60 } } });
            WriteDoodads(other, Doodads(skins: true, lost, cycle, kept));
            WriteObjects(other, Kind.Doodad, file =>
            {
                file.AddCustom("\0\0\0\0", "D002");
                file.AddCustom("D004", "D003");
                file.AddCustom("D003", "D004");
            });
            WriteObjects(other, Kind.Item, file => file.AddCustom("\0\0\0\0", "I002"));

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--doodads", "--stock", "--write");

            Assert.True(exitCode == 0, error);
            Assert.Contains("note     --stock doodads: 0 given a stock type, 2 left out", output);
            Assert.Contains("note     --stock item drops: 0 given a stock item, 2 removed; 1 drop table left with no item was removed", output);
            Assert.Contains("warning  --stock doodad D002 has no base to give (its base is empty); 1 placement left out: D002_0001", output);
            Assert.Contains("warning  --stock doodad D003 has no base to give (its bases lead back to it: D003 -> D004 -> D003); 1 placement left out: D003_0002", output);
            Assert.Contains("warning  --stock item I002 has no base to give (its base is empty); 2 drops removed", output);
            var written = ReadDoodads(Path.Combine(project, "map"));
            var tree = Assert.Single(written.Doodads);
            Assert.Equal("LTlt", tree.TypeId.ToRawcode());
            var set = Assert.Single(tree.ItemTableSets);
            Assert.Equal(new[] { ("ratc", 60) }, set.Items.Select(item => (item.ItemId.ToRawcode(), item.Chance)));
        }

        [Fact]
        public void stock_in_a_preview_says_what_it_would_do_and_changes_nothing()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = StockOther();
            var before = Snapshot(project);

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--doodads", "--stock");

            Assert.True(exitCode == 0, error);
            Assert.Contains("note     --stock doodads: 3 given a stock type, 0 left out", output);
            Assert.Contains("note     nothing is written yet", output);
            Assert.Equal(before, Snapshot(project));
        }

        [Fact]
        public void without_stock_the_doodads_are_taken_as_they_are_and_the_report_names_the_option()
        {
            var project = folders.TemporaryCopyOfSample();
            var other = StockOther();

            var (exitCode, output, error) = Run("import", other, "--terrain", project, "--doodads", "--write");

            Assert.True(exitCode == 0, error);
            Assert.DoesNotContain("--stock doodads", output);
            Assert.Contains("note     --stock places the stock base of each custom doodad, destructable and dropped item in place of the object, which the project then needs no declaration of", output);
            Assert.Equal(File.ReadAllBytes(Path.Combine(other, "war3map.doo")), File.ReadAllBytes(Path.Combine(project, "map", "war3map.doo")));
        }

        [Theory]
        [InlineData("--stock needs --doodads", "import", "old.w3x", "--terrain", "--stock")]
        [InlineData("--stock needs --terrain", "import", "old.w3x", "One", "--stock")]
        public void stock_needs_the_terrain_import_and_the_doodads(string problem, params string[] args)
        {
            var (exitCode, _, error) = Run(args);

            Assert.Equal(2, exitCode);
            Assert.Contains(problem, error);
        }

        // Another map whose doodads and drops name custom objects: doodads D000 and D001 (on D000), destructable B000 twice, with drops on custom items I000 and I001 (on I000).
        private string StockOther()
        {
            var other = Other(64, 64);
            var dropping = Doodad("B000", 4);
            dropping.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I000".FromRawcode(), Chance = 50 }, new RandomItemSetItem { ItemId = "ratc".FromRawcode(), Chance = 50 } } });
            dropping.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I001".FromRawcode(), Chance = 100 } } });
            var second = Doodad("B000", 5);
            second.ItemTableSets.Add(new RandomItemSet { Items = { new RandomItemSetItem { ItemId = "I000".FromRawcode(), Chance = 100 } } });
            WriteDoodads(other, Doodads(skins: true, Doodad("D000", 1), Doodad("D001", 2), Doodad("D001", 3), dropping, second, Doodad("LTlt", 6)));
            WriteObjects(other, Kind.Doodad, file =>
            {
                file.AddCustom("LRrk", "D000");
                file.AddCustom("D000", "D001");
            });
            WriteObjects(other, Kind.Destructable, file => file.AddCustom("LTlt", "B000"));
            WriteObjects(other, Kind.Item, file =>
            {
                file.AddCustom("ratc", "I000");
                file.AddCustom("I000", "I001");
            });
            return other;
        }

        // Makes the project name Moonwell packages of this version instead of Moonwell's projects.
        private static void Pin(string project, string version)
        {
            File.WriteAllText(Path.Combine(project, "Sample.csproj"),
                "<Project Sdk=\"Microsoft.NET.Sdk\"><PropertyGroup><TargetFramework>net10.0</TargetFramework></PropertyGroup>"
                + $"<ItemGroup><PackageReference Include=\"Moonwell\" Version=\"{version}\" /><PackageReference Include=\"Moonwell.Objects\" Version=\"{version}\" /></ItemGroup></Project>");
        }

        private static (int ExitCode, string Output, string Error) Run(params string[] args)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(args, output, error, (_, _) => throw new InvalidOperationException("nothing is started"));
            return (exitCode, output.ToString(), error.ToString());
        }

        // Another map, saved as a folder: the Sample's, with ground of this size, Ashenvale, and margins of its own.
        private string Other(int width, int height)
        {
            var folder = Path.Combine(folders.TemporaryFolderOutsideRepository(), "other.w3x");
            TestFolders.CopyFolder(Path.Combine(TestFolders.Fixture("Sample"), "map"), folder);

            MapEnvironment ground;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(folder, "war3map.w3e"))))
            {
                ground = reader.ReadMapEnvironment();
            }

            var tile = ground.TerrainTiles[0];
            ground.Tileset = Tileset.Ashenvale;
            ground.Width = (uint)width;
            ground.Height = (uint)height;
            ground.Left = -64f * width;
            ground.Bottom = -64f * height;
            ground.TerrainTiles.Clear();
            ground.TerrainTiles.AddRange(Enumerable.Repeat(tile, (width + 1) * (height + 1)));
            File.WriteAllBytes(Path.Combine(folder, "war3map.w3e"), Bytes(writer => writer.Write(ground)));

            var pathing = new MapPathingMap(MapPathingMapFormatVersion.v0) { Width = (uint)width * 4, Height = (uint)height * 4 };
            pathing.Cells.AddRange(Enumerable.Repeat(default(PathingType), width * height * 16));
            File.WriteAllBytes(Path.Combine(folder, "war3map.wpm"), Bytes(writer => writer.Write(pathing)));
            File.WriteAllBytes(Path.Combine(folder, "war3map.shd"), Enumerable.Repeat((byte)0xff, width * height * 16).ToArray());
            WriteDoodads(folder, Doodads(skins: true, Doodad("LTlt", 7)));

            // Only a byte of the minimap's palette differs from the Sample's.
            var minimap = File.ReadAllBytes(Path.Combine(folder, "war3mapMap.blp"));
            minimap[^1] ^= 0xff;
            File.WriteAllBytes(Path.Combine(folder, "war3mapMap.blp"), minimap);

            var info = ReadInfo(folder);
            info.MapName = "The other map";
            info.Tileset = Tileset.Ashenvale;
            info.CameraBoundsComplements = new RectangleMargins(5, 7, 6, 6);
            info.PlayableMapAreaWidth = width - 12;
            info.PlayableMapAreaHeight = height - 12;
            info.CameraBounds = new Quadrilateral(ground.Left + (5 * 128f) + 512f, ground.Right - (7 * 128f) - 512f, ground.Top - (6 * 128f) - 256f, ground.Bottom + (6 * 128f) + 256f);
            WriteInfo(folder, info);
            return folder;
        }

        // Puts one of each thing World Editor places into the project's map.
        private static void Place(string project, float x, float y)
        {
            var map = Path.Combine(project, "map");
            MapUnits units;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3mapUnits.doo"))))
            {
                units = reader.ReadMapUnits();
            }

            var at = new Place3(x, y, 0f);
            units.Units.First(unit => unit.IsPlayerStartLocation() && unit.OwnerId == 0).Position = at;
            units.Units.Add(new UnitData { TypeId = "hfoo".FromRawcode(), SkinId = "hfoo".FromRawcode(), Position = at, Scale = Place3.One, HeroLevel = 1, CreationNumber = 900 });
            units.Units.Add(new UnitData { TypeId = "ratc".FromRawcode(), SkinId = "ratc".FromRawcode(), Position = at, Scale = Place3.One, HeroLevel = 0, CreationNumber = 901 });
            foreach (var unit in units.Units.Where(unit => unit.CreationNumber is 900 or 901))
            {
                unit.RandomData = units.Units[0].RandomData;
            }

            File.WriteAllBytes(Path.Combine(map, "war3mapUnits.doo"), Bytes(writer => writer.Write(units)));
            var tree = Doodad("LTlt", 902);
            tree.Position = at;
            WriteDoodads(map, Doodads(skins: true, tree));

            MapRegions regions;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3r"))))
            {
                regions = reader.ReadMapRegions();
            }

            regions.Regions.Add(new WorldEditorRegion { Name = "Spawn", Left = 0f, Bottom = 0f, Right = x, Top = y, AmbientSound = string.Empty });
            File.WriteAllBytes(Path.Combine(map, "war3map.w3r"), Bytes(writer => writer.Write(regions)));

            MapCameras cameras;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3c"))))
            {
                cameras = reader.ReadMapCameras();
            }

            cameras.Cameras.Add(new WorldEditorCamera { Name = "Intro", TargetPosition = new Place2(x, y) });
            File.WriteAllBytes(Path.Combine(map, "war3map.w3c"), Bytes(writer => writer.Write(cameras)));
        }

        private static MapDoodads Doodads(bool skins, params DoodadData[] placed)
        {
            var doodads = new MapDoodads(MapWidgetsFormatVersion.v8, MapWidgetsSubVersion.v11, skins);
            doodads.Doodads.AddRange(placed);
            return doodads;
        }

        private static DoodadData Doodad(string type, int number) => new DoodadData
        {
            TypeId = type.FromRawcode(),
            SkinId = type.FromRawcode(),
            Position = new Place3(128f, 128f, 0f),
            Scale = Place3.One,
            State = DoodadState.Normal,
            Life = 100,
            CreationNumber = number,
        };

        private static MapDoodads ReadDoodads(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.doo")));
            return reader.ReadMapDoodads();
        }

        private static MapDoodads ReadDoodadBytes(byte[] bytes)
        {
            using var reader = new BinaryReader(new MemoryStream(bytes));
            return reader.ReadMapDoodads();
        }

        private static void WriteDoodads(string map, MapDoodads doodads) =>
            File.WriteAllBytes(Path.Combine(map, "war3map.doo"), Bytes(writer => writer.Write(doodads)));

        private static MapInfo ReadInfo(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3i")));
            return reader.ReadMapInfo();
        }

        private static void WriteInfo(string map, MapInfo info) =>
            File.WriteAllBytes(Path.Combine(map, "war3map.w3i"), Bytes(writer => writer.Write(info)));

        private static void SetGround(MapInfo info, MapInfo from)
        {
            info.CameraBounds = from.CameraBounds;
            info.CameraBoundsComplements = from.CameraBoundsComplements;
            info.PlayableMapAreaWidth = from.PlayableMapAreaWidth;
            info.PlayableMapAreaHeight = from.PlayableMapAreaHeight;
            info.Tileset = from.Tileset;
        }

        private static void WriteObjects(string map, Kind kind, Action<ObjectFile> fill)
        {
            var file = ObjectFile.Empty(kind);
            fill(file);
            File.WriteAllBytes(Path.Combine(map, Kinds.MainName(kind)), file.ToBytes());
        }

        private static void Import(string folder, string name, byte[]? bytes = null)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes ?? new byte[] { 1 });
        }

        // A model of one texture: the TEXS chunk alone.
        private static byte[] Model(string texture)
        {
            return Bytes(writer =>
            {
                writer.Write(Encoding.ASCII.GetBytes("MDLXTEXS"));
                writer.Write(268);
                writer.Write(0);
                writer.Write(Encoding.ASCII.GetBytes(texture.PadRight(260, '\0')));
                writer.Write(0);
            });
        }

        // Every file of the project's map, as text, so that a difference names its file.
        private static SortedDictionary<string, string> Snapshot(string project)
        {
            var map = Path.Combine(project, "map");
            return new SortedDictionary<string, string>(
                Directory.GetFiles(map, "*", SearchOption.AllDirectories).ToDictionary(file => Path.GetRelativePath(map, file), file => Convert.ToHexString(File.ReadAllBytes(file))),
                StringComparer.Ordinal);
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                write(writer);
            }

            return stream.ToArray();
        }
    }
}
