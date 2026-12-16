using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases for the game's message kinds beside Print: hints, warnings, errors and clearing, to a player or a team (decision 218).</summary>
    public static class MessageCases
    {
        /// <summary>A hint, a warning and a clear show on the player's own machine only.</summary>
        public static void OnTheirMachine(FakeWorld world)
        {
            world.LocalSlot = 0;
            Player.One.Hint("Press F");
            Player.Two.Hint("not here");
            Player.One.Warning("The boss wakes");
            Player.Two.ClearMessages();
            Player.One.ClearMessages();

            Expect.Equal("Hint: Press F,Warning: The boss wakes", string.Join(",", world.QuestMessages), "the messages on this machine");
            Expect.Equal("clear", string.Join(",", world.ScreenCalls), "one clear, this machine's");
        }

        /// <summary>A hint or a warning with seconds asks the game to show it that long, one without asks for the game's own time, and a team passes the seconds on to each player.</summary>
        public static void HintAndWarningSeconds(FakeWorld world)
        {
            world.LocalSlot = 0;
            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.MoveToTeam(world.PlayerAt(0), 0);
            Player.One.Hint("a");
            Player.One.Hint("b", 5.0f);
            Player.One.Warning("c", 2.5f);
            Player.One.Team.Hint("d", 7.0f);
            Expect.Equal("Hint: a,Hint: b,Warning: c,Hint: d", string.Join(",", world.QuestMessages), "the messages");
            Expect.Equal(4, world.QuestMessageSeconds.Count, "a seconds for each");
            Expect.True(world.QuestMessageSeconds[0] < 0.0f, "the game's own time without seconds");
            Expect.Near(5.0f, world.QuestMessageSeconds[1], "hint seconds");
            Expect.Near(2.5f, world.QuestMessageSeconds[2], "warning seconds");
            Expect.Near(7.0f, world.QuestMessageSeconds[3], "the team's seconds");
        }

        /// <summary>An error shows its line to the player and plays the error sound, made on every machine and heard by that player alone.</summary>
        public static void Error(FakeWorld world)
        {
            world.LocalSlot = 0;
            Player.Two.Error("Not enough gold.");

            Expect.Equal(1, world.PrintedSlots[0], "shown to player two");
            Expect.Equal("error: Not enough gold.", world.PrintedTexts[0], "the error line");
            Expect.Equal("Sound\\Interface\\Error.wav", world.Sounds[0].Path, "the error sound");
            Expect.Equal(0, world.Sounds[0].Volume, "silent on another player's machine");
            Expect.Equal(true, world.Sounds[0].Started, "but started");
        }

        /// <summary>A team's messages go to each of its players in the game.</summary>
        public static void ToATeam(FakeWorld world)
        {
            world.LocalSlot = 1;
            for (var slot = 0; slot < 3; slot++)
            {
                world.SetSlot(slot, SlotState.Playing, Controller.User);
                world.MoveToTeam(world.PlayerAt(slot), slot < 2 ? 0 : 1);
            }

            var team = Player.One.Team;
            team.Print("Wave 3", 5.0f);
            team.Warning("Hold the gate");
            team.Error("Too far");
            team.ClearMessages();

            Expect.Equal("0,1,0,1", string.Join(",", world.PrintedSlots), "printed to slots 0 and 1, then their errors");
            Expect.Equal("Warning: Hold the gate", string.Join(",", world.QuestMessages), "the warning on this machine, once");
            Expect.Equal(2, world.Sounds.Count, "an error sound for each player");
            Expect.Equal("clear", string.Join(",", world.ScreenCalls), "this machine's screen cleared once");
        }
    }
}
