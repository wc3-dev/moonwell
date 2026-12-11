namespace Moonwell.Build.Tests
{
    /// <summary>The registrations of what each unit type trains, for ObjectTypes.TrainsOf (J499).</summary>
    [Collection("Builds 2")]
    public sealed class UnitTrainsTests : IClassFixture<DeclarationsTests.BuiltObjects>, IDisposable
    {
        private const string Register = "global::Moonwell.ObjectTypes.RegisterTrains(global::Moonwell.ObjectTypes.FourCC(";

        private readonly DeclarationsTests.BuiltObjects built;
        private readonly string folder = Path.Combine(Path.GetTempPath(), "moonwell-trains-" + Guid.NewGuid().ToString("N"));

        public UnitTrainsTests(DeclarationsTests.BuiltObjects built)
        {
            this.built = built;
            Directory.CreateDirectory(Path.Combine(folder, "map"));
            File.WriteAllBytes(Path.Combine(folder, "map", "war3map.w3i"), Array.Empty<byte>());
            File.WriteAllText(Path.Combine(folder, "Sample.csproj"), "<Project />");
        }

        public void Dispose()
        {
            Directory.Delete(folder, true);
        }

        [Fact]
        public void A_map_that_does_not_ask_gets_no_lines()
        {
            Assert.Empty(Lines(false, Array.Empty<DeclaredObject>(), new Dictionary<string, string>()));
        }

        [Fact]
        public void Every_standard_type_that_trains_has_a_line_with_its_list_in_order()
        {
            var lines = Lines(true, Array.Empty<DeclaredObject>(), new Dictionary<string, string>());

            Assert.Contains(Register + "\"hbar\"), \"" + Standard("hbar") + "\");", lines);
            Assert.StartsWith("hfoo,hrif,hkni", Standard("hbar"));
            Assert.Contains(Register + "\"halt\"), \"Hamg,Hmkg,Hpal,Hblm\");", lines);
            Assert.DoesNotContain(lines, line => line.Contains("FourCC(\"hfoo\")"));
            Assert.Equal(lines.OrderBy(line => line, StringComparer.Ordinal), lines);
        }

        [Fact]
        public void A_class_that_changes_the_list_replaces_it_and_a_new_type_has_its_own()
        {
            var barracks = Declared("Objects.Barracks", "hbar", true, new List<string> { "hpea" });
            var camp = Declared("Objects.Camp", "hbar", false, new List<string> { "Objects.Barracks", "hfoo" });
            var plain = Declared("Objects.Plain", "hbar", false, null);
            var ids = new Dictionary<string, string> { ["Objects.Barracks"] = "hbar", ["Objects.Camp"] = "h000", ["Objects.Plain"] = "h001" };

            var lines = Lines(true, new[] { barracks, camp, plain }, ids);

            Assert.Contains(Register + "\"hbar\"), \"hpea\");", lines);
            Assert.Contains(Register + "\"h000\"), \"hbar,hfoo\");", lines);
            Assert.Contains(Register + "\"h001\"), \"" + Standard("hbar") + "\");", lines);
        }

        private string Standard(string id)
        {
            return built.Standard.Value(id, "utra", 0, GameData.Of(0, 2).ValueSet)!;
        }

        private IReadOnlyList<string> Lines(bool asks, IReadOnlyList<DeclaredObject> declared, IReadOnlyDictionary<string, string> ids)
        {
            return UnitTrains.Lines(asks, built.Standard, GameData.Of(0, 2), MapProject.Find(folder), declared, ids, new Dictionary<string, string>());
        }

        private static DeclaredObject Declared(string name, string root, bool replaces, List<string>? trains)
        {
            var changed = new SortedDictionary<string, object?>();
            if (trains != null)
            {
                changed["utra"] = trains;
            }

            return new DeclaredObject(name, "unit", root, replaces, null, null, changed, Array.Empty<string>());
        }
    }
}
