using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// A map whose code names GoldSpent or LumberSpent watches every player's gold and lumber from the start, with the
    /// events that make a rise a refund; a map that names neither makes none of those triggers.
    /// </summary>
    [Collection("Builds 4")]
    [Trait("Loads", "BuiltMap")]
    public sealed class SpendingBuildTests : IDisposable
    {
        // The events NativeWorld.WatchSpending registers, each on one trigger for every player slot.
        private static readonly string[] Events =
        {
            "EVENT_PLAYER_UNIT_TRAIN_CANCEL",
            "EVENT_PLAYER_UNIT_RESEARCH_CANCEL",
            "EVENT_PLAYER_UNIT_UPGRADE_CANCEL",
            "EVENT_PLAYER_UNIT_CONSTRUCT_CANCEL",
            "EVENT_PLAYER_HERO_REVIVE_CANCEL",
            "EVENT_PLAYER_UNIT_DEATH",
            "EVENT_PLAYER_UNIT_ISSUED_ORDER",
            "EVENT_PLAYER_UNIT_ISSUED_TARGET_ORDER",
            "EVENT_PLAYER_UNIT_ISSUED_POINT_ORDER",
            "EVENT_PLAYER_UNIT_CONSTRUCT_START",
        };

        private readonly SampleBuilds builds;
        private readonly TestFolders folders;

        public SpendingBuildTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void map_naming_neither_total_watches_nothing()
        {
            Assert.Equal(0, builds.Development.ExitCode);
            Assert.DoesNotContain("WatchSpending", File.ReadAllText(Path.Combine(builds.Development.BuildFolder, "generated", "MapMain.g.cs")));

            var (states, events) = Start(builds.Development.Script);

            Assert.Equal(0, states);
            Assert.All(Events, name => Assert.Equal(0, events[name]));
        }

        [Fact]
        public void map_reading_GoldSpent_watches_from_the_start()
        {
            AssertWatches("Player.One.GoldSpent");
        }

        [Fact]
        public void map_reading_only_LumberSpent_watches_from_the_start()
        {
            AssertWatches("Player.One.LumberSpent");
        }

        private void AssertWatches(string read)
        {
            var project = folders.TemporaryCopyOf("Sample");
            File.WriteAllText(
                Path.Combine(project, "Totals.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public static class Totals\n    {\n        public static int Spent()\n        {\n            return " + read + ";\n        }\n    }\n}\n");

            Build(project);

            var main = File.ReadAllText(Path.Combine(project, "build", "generated", "MapMain.g.cs"));
            var watch = main.IndexOf("global::Moonwell.Runtime.WatchSpending();", StringComparison.Ordinal);
            var start = main.IndexOf("global::Moonwell.Runtime.Start(", StringComparison.Ordinal);
            Assert.True(watch >= 0 && watch < start, "the watch is asked for before the runtime starts: " + main);

            var (states, events) = Start(File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua")));

            // The gold, the lumber and the hero tokens of each of the game's bj_MAX_PLAYERS players (a token hero's cancel gives its token
            // back), and each event for each of its bj_MAX_PLAYER_SLOTS slots.
            Assert.Equal(3 * Player.PlayableSlots, states);
            Assert.All(Events, name => Assert.Equal(Player.MaxSlots, events[name]));
        }

        // Runs a built script's main in the stand-in: the player-state events it registers, and how often each spending event is registered.
        private static (int States, Dictionary<string, int> Events) Start(string script)
        {
            using var game = new GameStandIn();
            game.Run(script);
            game.Run("SpendingEvents = {}");
            game.Give("TriggerRegisterPlayerUnitEvent", "function(trigger, player, event, filter) SpendingEvents[#SpendingEvents + 1] = event end");
            game.Run("main()");
            var events = new Dictionary<string, int>();
            foreach (var name in Events)
            {
                events[name] = Convert.ToInt32(game.Run("local n = 0 for _, event in ipairs(SpendingEvents) do if event == " + name + " then n = n + 1 end end return n")[0]);
            }

            return (game.Calls.Count(call => call == "TriggerRegisterPlayerStateEvent"), events);
        }

        private static void Build(string project)
        {
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
        }
    }
}
