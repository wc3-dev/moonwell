using System.Globalization;
using System.Text.RegularExpressions;
using Moonwell.GameData;
using Moonwell.MapFiles;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// A whole build with <c>StockAssets.Classic</c>: what the object files hold for a unit's scale and what the script's tables give as
    /// <c>Default.Scale</c> are one number, for a plain footman, a class based on it, one that sets its own scale and one that sets its own model.
    /// </summary>
    [Collection("Builds 2")]
    public sealed class StockLooksBuildTests : IClassFixture<DeclarationsTests.BuiltObjects>, IDisposable
    {
        private const string Classes = """
            using Moonwell;

            #pragma warning disable MW0046

            namespace Sample
            {
                [Moonwell.Objects.ObjectId("h0L1")]
                [Moonwell.Objects.AllowUnused]
                public sealed class Based : Moonwell.Objects.Human.Units.Footman
                {
                    public Based()
                    {
                        Default.Name = "Based";
                    }
                }

                [Moonwell.Objects.ObjectId("h0L2")]
                [Moonwell.Objects.AllowUnused]
                public sealed class OwnScale : Moonwell.Objects.Human.Units.Footman
                {
                    public OwnScale()
                    {
                        Default.Scale = 1.5f;
                    }
                }

                [Moonwell.Objects.ObjectId("h0L3")]
                [Moonwell.Objects.AllowUnused]
                public sealed class OwnModel : Moonwell.Objects.Human.Units.Footman
                {
                    public OwnModel()
                    {
                        Default.Model = "Units\\Mine\\Mine";
                    }
                }

                public static class Looks
                {
                    public static float Plain(Unit unit) => unit.Default.Scale;

                    public static string Declared() => new Based().Default.Scale + " " + new OwnScale().Default.Scale + " " + new OwnModel().Default.Scale + " " + Unit.DefaultOf<Moonwell.Objects.Human.Units.Footman>().Scale;
                }
            }
            """;

        private readonly DeclarationsTests.BuiltObjects built;
        private readonly TestFolders folders;

        public StockLooksBuildTests(DeclarationsTests.BuiltObjects built, ITestOutputHelper output)
        {
            this.built = built;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void The_object_files_and_the_scripts_default_scale_agree_for_a_plain_footman_and_three_classes()
        {
            var copy = Prepare();

            var (skin, script) = Build(copy);

            var classic = float.Parse(built.Standard.ClassicLook("hfoo", "usca", null)!, CultureInfo.InvariantCulture);
            var reforged = float.Parse(built.Standard.Value("hfoo", "usca", 0, null)!, CultureInfo.InvariantCulture);
            Assert.NotEqual(classic, reforged);

            // The plain footman and a class based on it: the Classic scale in the file and in the script.
            Assert.Equal(classic, Scale(skin.Original.Single(entry => entry.BaseId == "hfoo")));
            Assert.Equal(classic, TypeValue(script, "hfoo"));
            Assert.Equal(classic, Scale(skin.Custom.Single(entry => entry.Id == "h0L1")));
            Assert.Equal(classic, ObjectValue(script, "Sample.Based"));
            Assert.Equal(classic, ObjectValue(script, "Moonwell.Objects.Human.Units.Footman"));
            Assert.Equal(classic, TypeValue(script, "h0L1"));

            // A scale the class sets: its own in both.
            Assert.Equal(1.5f, Scale(skin.Custom.Single(entry => entry.Id == "h0L2")));
            Assert.Equal(1.5f, ObjectValue(script, "Sample.OwnScale"));

            // A model the class sets: the file writes no scale, so the game reads the base's own (Reforged's, 0.8), which is what the script reads.
            Assert.Null(skin.Custom.Single(entry => entry.Id == "h0L3").Find("usca", 0));
            Assert.Equal(reforged, ObjectValue(script, "Sample.OwnModel"));
        }

        [Fact]
        public void A_scale_world_editors_file_sets_on_the_stock_footman_stays_and_the_script_reads_the_same_number()
        {
            var copy = Prepare();
            var source = SourceObjectFile.Read(Path.Combine(copy, "map", "war3mapSkin.w3u"), Kind.Unit);
            source.File.AddOriginal("hfoo").Set("usca", 0, 0, new FieldValue.Real(2.0f));
            source.Write(Path.Combine(copy, "map", "war3mapSkin.w3u"));

            var (skin, script) = Build(copy);

            Assert.Equal(2.0f, Scale(skin.Original.Single(entry => entry.BaseId == "hfoo")));
            Assert.Equal(2.0f, TypeValue(script, "hfoo"));
            // The others of the footman's looks are still the Classic ones.
            Assert.NotNull(skin.Original.Single(entry => entry.BaseId == "hfoo").Find("umdl", 0));
        }

        private string Prepare()
        {
            var copy = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(copy, "Looks.cs"), Classes);
            File.WriteAllText(
                Path.Combine(copy, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Name = \"Sample map\";\n            Author = \"Moonwell\";\n            Description = \"Built by the tests.\";\n            RecommendedPlayers = \"Any\";\n"
                + "            Components.Add(new Hello());\n            StockAssets = Moonwell.StockAssets.Classic;\n        }\n    }\n}\n");
            return copy;
        }

        private static (ObjectFile Skin, string Script) Build(string copy)
        {
            var log = new StringWriter();
            try
            {
                MapBuild.Run(copy, new BuildOptions(), log);
            }
            catch (BuildException failure)
            {
                throw new InvalidOperationException(failure.Message + log, failure);
            }

            var staged = Path.Combine(copy, "build", "Sample");
            var skin = ObjectFile.ReadLenient(Kind.Unit, File.ReadAllBytes(Path.Combine(staged, "war3mapSkin.w3u")), "war3mapSkin.w3u");
            return (skin, File.ReadAllText(Path.Combine(staged, "war3map.lua")));
        }

        private static float Scale(ObjectEntry entry)
        {
            return entry.Find("usca", 0)!.Value is FieldValue.Real real ? real.Value : throw new InvalidOperationException("usca is no real");
        }

        private static float TypeValue(string script, string id)
        {
            var table = script[script.LastIndexOf("MoonwellTypeValues = {", StringComparison.Ordinal)..];
            var match = Regex.Match(table, $@"\[{ObjectLua.FourCC(id)}\] = \{{[^}}]*\[""usca""\] = ([0-9.]+)");
            Assert.True(match.Success, "no usca for " + id);
            return float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        }

        private static float ObjectValue(string script, string name)
        {
            var table = script[script.LastIndexOf("MoonwellObjectValues = {", StringComparison.Ordinal)..];
            var match = Regex.Match(table, $@"\[""{Regex.Escape(name)}""\] = \{{[^}}]*\[""usca""\] = ([0-9.]+)");
            Assert.True(match.Success, "no usca for " + name);
            return float.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
        }
    }
}
