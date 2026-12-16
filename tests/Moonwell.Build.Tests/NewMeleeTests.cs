using System.Numerics;
using Vec2 = System.Numerics.Vector2;
using System.Text.RegularExpressions;
using Moonwell.Tool;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;

namespace Moonwell.Build.Tests
{
    /// <summary><c>moonwell new --melee</c> (since 0.63.0): four starts with a gold mine and trees each, and an open lobby for four.</summary>
    [Collection("Builds 3")]
    public sealed class NewMeleeTests : IDisposable
    {
        private readonly TestFolders folders;

        public NewMeleeTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        [Fact]
        public void new_melee_writes_the_melee_class_and_package_and_leaves_the_champions_out()
        {
            var folder = NewMap.Write("Arena", folders.TemporaryFolderOutsideRepository(), "1.2.3", melee: true);

            var map = File.ReadAllText(Path.Combine(folder, "Map.cs"));
            Assert.Contains("Slots.Open(4);", map);
            Assert.Contains("Melee = true;", map);
            Assert.Contains("Components.Add(new MeleeStart(), new MeleeVictory());", map);
            Assert.Contains("namespace Arena", map);
            Assert.Contains("Name = \"Arena\"", map);
            Assert.DoesNotContain("MoonwellMap", map);
            Assert.False(File.Exists(Path.Combine(folder, "Start.cs")));
            Assert.False(Directory.Exists(Path.Combine(folder, "Heroes")));
            var project = File.ReadAllText(Path.Combine(folder, "Arena.csproj"));
            Assert.Single(Regex.Matches(project, "\n    <PackageReference Include=\"Moonwell.Melee\" Version=\"1.2.3\" />"));
            Assert.Single(Regex.Matches(project, "Include=\"Moonwell.Objects\""));
            Assert.DoesNotContain("MOONWELL_VERSION", project);
        }

        [Fact]
        public void new_melee_with_packages_keeps_the_melee_package_once_and_turns_on_the_others()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var some = File.ReadAllText(Path.Combine(NewMap.Write("Some", parent, "1.2.3", packages: new[] { "Kit", "Melee", "AI" }, melee: true), "Some.csproj"));
            var all = File.ReadAllText(Path.Combine(NewMap.Write("Every", parent, "1.2.3", packages: new[] { "all" }, melee: true), "Every.csproj"));

            Assert.Single(Regex.Matches(some, "Include=\"Moonwell.Melee\""));
            Assert.Contains("\n    <PackageReference Include=\"Moonwell.Kit\" Version=\"1.2.3\" />", some);
            Assert.Contains("\n    <PackageReference Include=\"Moonwell.AI\" Version=\"1.2.3\" />", some);
            Assert.Contains("<!-- <PackageReference Include=\"Moonwell.Damage\"", some);
            Assert.Single(Regex.Matches(all, "Include=\"Moonwell.Melee\""));
            Assert.DoesNotContain("<!-- <PackageReference", all);
        }

        [Fact]
        public void new_melee_with_a_package_the_template_has_none_of_still_refuses_and_writes_nothing()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var error = Assert.Throws<BuildException>(() => NewMap.Write("Arena", parent, "1.2.3", packages: new[] { "Rockets" }, melee: true));

            Assert.StartsWith("\"Rockets\" is no package of the template", error.Message);
            Assert.False(Directory.Exists(Path.Combine(parent, "Arena")));
        }

        [Fact]
        public void new_melee_makes_ground_of_96_tiles_unless_a_size_is_given()
        {
            var parent = folders.TemporaryFolderOutsideRepository();

            var plain = ReadInfo(Path.Combine(NewMap.Write("Plain", parent, "1.2.3", melee: true), "map.w3x"));
            var wide = ReadInfo(Path.Combine(NewMap.Write("Wide", parent, "1.2.3", size: (128, 128), melee: true), "map.w3x"));

            Assert.True(plain.PlayableMapAreaWidth > 52 && plain.PlayableMapAreaWidth <= 96);
            Assert.True(wide.PlayableMapAreaWidth > plain.PlayableMapAreaWidth);
        }

        [Theory]
        [InlineData(96)]
        [InlineData(160)]
        public void new_melee_places_four_equal_starts_each_with_a_mine_and_trees_in_reach(int tiles)
        {
            var map = Path.Combine(NewMap.Write("Arena", folders.TemporaryFolderOutsideRepository(), "1.2.3", size: (tiles, tiles), melee: true), "map.w3x");
            var info = ReadInfo(map);
            var units = ReadUnits(map);
            var doodads = ReadDoodads(map);

            var starts = units.Units.Where(unit => unit.TypeId.ToRawcode() == "sloc").OrderBy(unit => unit.OwnerId).ToList();
            var mines = units.Units.Where(unit => unit.TypeId.ToRawcode() == "ngol").ToList();
            Assert.Equal(new[] { 0, 1, 2, 3 }, starts.Select(unit => unit.OwnerId));
            Assert.Equal(4, mines.Count);
            Assert.Equal(8, units.Units.Count);
            Assert.All(mines, mine => Assert.Equal(12500, mine.GoldAmount));
            Assert.Single(mines.Select(mine => mine.OwnerId).Distinct());

            var low = info.CameraBounds.BottomLeft;
            var high = info.CameraBounds.TopRight;
            var middle = (low + high) / 2f;
            var distances = new List<float>();
            var mineDistances = new List<float>();
            var treeCounts = new List<int>();
            var treeNears = new List<float>();
            foreach (var start in starts)
            {
                var at = new Vec2(start.Position.X, start.Position.Y);
                Assert.True(at.X > low.X && at.X < high.X && at.Y > low.Y && at.Y < high.Y);
                distances.Add(Vec2.Distance(at, middle));
                var mine = mines.OrderBy(one => Vec2.Distance(at, new Vec2(one.Position.X, one.Position.Y))).First();
                var mineAt = new Vec2(mine.Position.X, mine.Position.Y);
                mineDistances.Add(Vec2.Distance(at, mineAt));
                Assert.True(Vec2.Distance(mineAt, middle) < Vec2.Distance(at, middle), "the mine is toward the middle");
                var near = doodads.Doodads.Where(tree => Vec2.Distance(at, new Vec2(tree.Position.X, tree.Position.Y)) < 1200f).ToList();
                treeCounts.Add(near.Count);
                treeNears.Add(near.Min(tree => Vec2.Distance(at, new Vec2(tree.Position.X, tree.Position.Y))));
            }

            // The four starts are the same distance from the middle, and the same from their mines, with the same trees about them.
            Assert.All(distances, distance => Assert.Equal(distances[0], distance, 1));
            Assert.All(mineDistances, distance => Assert.Equal(mineDistances[0], distance, 1));
            Assert.All(treeCounts, count => Assert.Equal(treeCounts[0], count));
            Assert.True(treeCounts[0] >= 20);
            Assert.All(treeNears, near => Assert.InRange(near, 600f, 1100f));
            Assert.Equal(doodads.Doodads.Count, treeCounts.Sum());
            Assert.All(doodads.Doodads, tree => Assert.Equal("LTlt", tree.TypeId.ToRawcode()));
            Assert.Equal(doodads.Doodads.Count, doodads.Doodads.Select(tree => tree.CreationNumber).Distinct().Count());
            Assert.All(doodads.Doodads, tree => Assert.True(tree.Position.X > low.X && tree.Position.X < high.X && tree.Position.Y > low.Y && tree.Position.Y < high.Y));

            // The trees are the same turned a quarter: the offsets from each start, rotated back, are those of the first.
            var first = Offsets(doodads, starts[0], 0);
            for (var i = 1; i < 4; i++)
            {
                var turned = Offsets(doodads, starts[i], i);
                Assert.Equal(first.Count, turned.Count);
                Assert.All(turned, offset => Assert.Contains(first, other => Vec2.Distance(other, offset) < 1.1f));
            }
        }

        [Fact]
        public void new_melee_writes_the_minimap_icons_of_the_starts_and_the_mines()
        {
            var map = Path.Combine(NewMap.Write("Arena", folders.TemporaryFolderOutsideRepository(), "1.2.3", melee: true), "map.w3x");

            MapPreviewIcons icons;
            using (var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.mmp"))))
            {
                icons = reader.ReadMapPreviewIcons();
            }

            Assert.Equal(4, icons.Icons.Count(icon => icon.IconType == PreviewIconType.PlayerStartLocation));
            Assert.Equal(4, icons.Icons.Count(icon => icon.IconType == PreviewIconType.GoldMine));
        }

        [Fact]
        public void the_plain_template_has_no_melee_in_it()
        {
            var folder = NewMap.Write("Plain", folders.TemporaryFolderOutsideRepository(), "1.2.3");

            Assert.DoesNotContain("Melee", File.ReadAllText(Path.Combine(folder, "Plain.csproj")));
            Assert.DoesNotContain("Slots.Open", File.ReadAllText(Path.Combine(folder, "Map.cs")));
        }

        // Skipped until the package Moonwell.Melee is in the repository (src\Moonwell.Melee): turn it on by removing Skip.
        [Fact(Skip = "Moonwell.Melee is not in this checkout yet: remove this Skip once src\\Moonwell.Melee exists, to build the template's map against it")]
        public void the_melee_template_builds_against_the_melee_package()
        {
            var fixtures = TestFolders.Fixture(".");
            var repository = Path.GetFullPath(Path.Combine(fixtures, "..", "..", ".."));
            var folder = NewMap.Write("Arena", folders.TemporaryFolderOutsideRepository(), "1.2.3", melee: true);
            var project = Path.Combine(folder, "Arena.csproj");
            File.WriteAllText(project, Regex.Replace(File.ReadAllText(project), "<PackageReference Include=\"(Moonwell\\.[\\w.]+)\" Version=\"1.2.3\" />", match => $"<ProjectReference Include=\"{repository}\\src\\{match.Groups[1].Value}\\{match.Groups[1].Value}.csproj\" />"));
            File.WriteAllText(Path.Combine(folder, "Directory.Build.props"), $"<Project><Import Project=\"{Path.Combine(repository, "Directory.Build.props")}\" /></Project>");
            File.WriteAllText(Path.Combine(folder, "Directory.Build.targets"), $"<Project><Import Project=\"{Path.Combine(fixtures, "Directory.Build.targets")}\" /></Project>");
            var found = MapProject.Find(folder);

            var assembly = DotnetBuild.Run(found, false, TextWriter.Null);
            var settings = MapSettingsReader.Read(assembly, found);

            Assert.Equal(4, settings.Slots!.Count);
            Assert.All(settings.Slots, slot => Assert.True(slot.Open));
            Assert.True(settings.Melee);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        // Where the trees about a start are from it, turned back by the quarters the start is from the first.
        private static List<Vec2> Offsets(MapDoodads doodads, UnitData start, int quarters)
        {
            var at = new Vec2(start.Position.X, start.Position.Y);
            var turn = quarters * MathF.PI / 2f;
            var (sin, cos) = MathF.SinCos(turn);
            return doodads.Doodads
                .Select(tree => new Vec2(tree.Position.X, tree.Position.Y) - at)
                .Where(offset => offset.Length() < 1200f)
                .Select(offset => new Vec2((offset.X * cos) - (offset.Y * sin), (offset.X * sin) + (offset.Y * cos)))
                .ToList();
        }

        private static MapInfo ReadInfo(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.w3i")));
            return reader.ReadMapInfo();
        }

        private static MapUnits ReadUnits(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3mapUnits.doo")));
            return reader.ReadMapUnits();
        }

        private static MapDoodads ReadDoodads(string map)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(map, "war3map.doo")));
            return reader.ReadMapDoodads();
        }
    }
}
