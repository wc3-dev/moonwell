namespace Moonwell.Tests
{
    /// <summary>A command a map adds with DebugMode.Command, heard from a simulated chat line.</summary>
    public class SimulationDebugCommandTests
    {
        private sealed class Cheats : GameComponent
        {
            public readonly List<string> Heard = new List<string>();

            public override void OnGameStart()
            {
                DebugMode.Command("level", "sets the level", (player, text) => Heard.Add(player.Slot + ":" + text));
                DebugMode.Command("mine", "a command of its own", (player, text) => Heard.Add("mine " + text));
            }
        }

        private sealed class CheatMap : Map
        {
            public CheatMap(GameComponent component)
            {
                Components.Add(component);
            }
        }

        /// <summary>A development build hears the command, also when its name is a built-in command's; a release build leaves the call out, so nothing runs.</summary>
        [Fact]
        public void A_debug_command_is_heard_from_chat()
        {
            var cheats = new Cheats();
            var sim = Simulation.Start(new CheatMap(cheats));
            sim.World.Chat(Player.One, "-level 12");
            sim.World.Chat(Player.One, "-mine x");
#if DEBUG
            Assert.Equal(new[] { "0:12", "mine x" }, cheats.Heard);
#else
            Assert.Empty(cheats.Heard);
#endif
        }
    }
}
