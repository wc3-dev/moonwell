using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Code the build runs while it reads the map's classes (the map's constructor, each kind's, and a component's they make)
    /// that reaches for the game through Moonwell's runtime: the build names the class, the line and what it called, and where
    /// the work goes, as it names a native. The fixture's constructors run the form MOONWELL_TEST_GAME_AT_BUILD asks for.
    /// </summary>
    [Collection("Builds 2")]
    public sealed class GameAtBuildTests : IClassFixture<GameAtBuildTests.Built>
    {
        private const string Asked = "MOONWELL_TEST_GAME_AT_BUILD";

        private readonly Built built;

        public GameAtBuildTests(Built built)
        {
            this.built = built;
        }

        public static TheoryData<string, string, string> Forms()
        {
            var called = new Dictionary<string, string>
            {
                ["after"] = "Game.Instance",
                ["gold"] = "Player.Get",
                ["print"] = "Game.Print",
                ["local"] = "RealTime.LocalNow",
            };
            var kinds = new Dictionary<string, string>
            {
                ["unit"] = "Guard",
                ["hero"] = "Champion",
                ["item"] = "Claws",
                ["destructable"] = "Crate",
                ["doodad"] = "Shrine",
                ["ability"] = "Bolt",
                ["buff"] = "Aura",
                ["upgrade"] = "Pack",
                ["unitcomponent"] = "Guard",
                ["map"] = "GameMap",
                ["gamecomponent"] = "GameMap",
            };
            var data = new TheoryData<string, string, string>();
            foreach (var form in called)
            {
                foreach (var kind in kinds)
                {
                    data.Add(form.Key, kind.Key, kind.Value + " calls the game while it is declared: " + form.Value + " needs the game, which is not there while the build reads the class; " + Hook(kind.Key));
                }
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(Forms))]
        public void the_game_reached_through_moonwell_is_named_with_its_line_and_where_the_work_goes(string form, string kind, string message)
        {
            Assert.Equal(Line(form, kind) + ": GameAtBuild." + message, Fails(form, kind));
        }

        [Theory]
        [InlineData("unit", "Guard")]
        [InlineData("ability", "Bolt")]
        [InlineData("map", "GameMap")]
        public void a_native_keeps_its_message(string kind, string type)
        {
            Assert.Equal(Line("native", kind) + ": GameAtBuild." + type + " calls the game while it is declared; game work starts from a reaction or the game's start", Fails("native", kind));
        }

        [Theory]
        [InlineData("unit", "Guard")]
        [InlineData("upgrade", "Pack")]
        [InlineData("map", "GameMap")]
        public void a_null_reference_in_the_maps_own_code_is_named_as_one(string kind, string type)
        {
            Assert.Equal(Line("null", kind) + ": GameAtBuild." + type + "'s constructor threw: Object reference not set to an instance of an object.", Fails("null", kind));
        }

        [Fact]
        public void the_classes_read_when_none_reaches_for_the_game()
        {
            Environment.SetEnvironmentVariable(Asked, null);

            Assert.Equal("GameAtBuild.GameMap", MapSettingsReader.Read(built.Assembly, built.Project).TypeName);
            Assert.Equal(8, Declarations.Read(built.Assembly, built.Project, built.Standard, null).Objects.Count);
        }

        private static string Hook(string kind) => kind switch
        {
            "unit" => "a unit's game work goes in its class's OnCreated, which runs for each unit in the game",
            "hero" => "a hero's game work goes in its class's OnCreated, which runs for each hero in the game",
            "item" => "an item's game work goes in its class's OnCreated, which runs for each item in the game",
            "destructable" => "a destructable's game work goes in its class's OnCreated, which runs for each destructable in the game",
            "doodad" => "a doodad's class runs nothing in the game: do the work in a game component's OnGameStart",
            "ability" => "an ability's game work goes in its class's OnLearned, or a reaction such as OnCast",
            "buff" => "a buff's game work goes in its class's OnApply",
            "upgrade" => "an upgrade's game work goes in its class's OnResearched",
            "unitcomponent" => "a component's game work goes in its OnAdded",
            "map" => "the map's game work goes in a game component's OnGameStart",
            _ => "a game component's game work goes in its OnGameStart",
        };

        // The fixture's file and line of a form in a kind's constructor, marked "// form kind".
        private string Line(string form, string kind)
        {
            var lines = File.ReadAllLines(Path.Combine(built.Project.Folder, "Objects.cs"));
            return "Objects.cs:" + (Array.FindIndex(lines, line => line.EndsWith("// " + form + " " + kind, StringComparison.Ordinal)) + 1);
        }

        // The build's error for a form in a kind: the map class's reader for the map and its components, else the declaration reader.
        private string Fails(string form, string kind)
        {
            Environment.SetEnvironmentVariable(Asked, form + ":" + kind);
            try
            {
                var error = kind is "map" or "gamecomponent"
                    ? Assert.Throws<BuildException>(() => MapSettingsReader.Read(built.Assembly, built.Project))
                    : Assert.Throws<BuildException>(() => Declarations.Read(built.Assembly, built.Project, built.Standard, null));
                return error.Message;
            }
            finally
            {
                Environment.SetEnvironmentVariable(Asked, null);
            }
        }

        /// <summary>The GameAtBuild fixture built once, with the standard data beside it.</summary>
        public sealed class Built
        {
            public Built()
            {
                Project = MapProject.Find(Path.Combine(TestFolders.Fixture("ObjectErrors"), "GameAtBuild"));
                Assembly = DotnetBuild.Run(Project, false, TextWriter.Null);
                Standard = StandardData.Read(Path.Combine(Path.GetDirectoryName(Assembly)!, "Moonwell.Objects.dll"));
            }

            public MapProject Project { get; }

            public string Assembly { get; }

            public StandardData Standard { get; }
        }
    }
}
