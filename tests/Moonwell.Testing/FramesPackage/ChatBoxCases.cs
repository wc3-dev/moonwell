using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check the game's chat box as each player's own, from player.GameUi().ChatBox: the typed text and Enter, from the game's frame events on the box.</summary>
    public static class ChatBoxCases
    {
        private const int TextChanged = 9, TextEntered = 16;

        /// <summary>The game UI's child 12, child 1 (found at the install by its place: the game gives no name), is listened to for text changes and Enter.</summary>
        public static void FoundAndListened(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            Expect.True(box.Listened.Contains(TextChanged), "text changes");
            Expect.True(box.Listened.Contains(TextEntered), "Enter");
            Expect.Equal(0, frames.Frames.Count, "no frame made");
        }

        /// <summary>Typing runs TextChanged with the player and the whole text, and Text reads it; each player has a box of their own.</summary>
        public static void Typing(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            var seen = new List<string>();
            Player.One.GameUi().ChatBox.TextChanged += (who, text) => seen.Add(who.Slot + " " + text);
            Player.Two.GameUi().ChatBox.TextChanged += (who, text) => seen.Add(who.Slot + " " + text);
            Expect.Equal("", Player.One.GameUi().ChatBox.Text, "empty unless typed in");
            frames.Fire(box, TextChanged, 0, 0.0f, "a");
            frames.Fire(box, TextChanged, 0, 0.0f, "ab");
            frames.Fire(box, TextChanged, 1, 0.0f, "x");
            Expect.Equal("0 a, 0 ab, 1 x", string.Join(", ", seen), "each typed change, for its player");
            Expect.Equal("ab", Player.One.GameUi().ChatBox.Text, "Text reads the first player's");
            Expect.Equal("x", Player.Two.GameUi().ChatBox.Text, "and the second's");
            Expect.Same(Player.One.GameUi().ChatBox, Player.One.GameUi().ChatBox, "one box per player");
        }

        /// <summary>A line sent: the game clears the box (text changed to nothing) and then gives Enter with no text; Submitted runs with the line typed, once, after TextChanged with nothing.</summary>
        public static void Submitting(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            var seen = new List<string>();
            var chat = Player.One.GameUi().ChatBox;
            chat.TextChanged += (who, text) => seen.Add("changed '" + text + "'");
            chat.Submitted += (who, line) => seen.Add("submitted '" + line + "'");
            frames.Fire(box, TextChanged, 0, 0.0f, "-zoom");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            Expect.Equal("changed '-zoom', changed '', submitted '-zoom'", string.Join(", ", seen), "typed, cleared, sent");
            Expect.Equal("", chat.Text, "the box is empty again");
        }

        /// <summary>Enter with nothing typed sends an empty line, and so does Enter after the text was deleted; Esc clears the box twice and sends nothing.</summary>
        public static void EmptyAndEsc(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            var seen = new List<string>();
            var chat = Player.One.GameUi().ChatBox;
            chat.TextChanged += (who, text) => seen.Add("changed '" + text + "'");
            chat.Submitted += (who, line) => seen.Add("submitted '" + line + "'");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            Expect.Equal("submitted ''", string.Join(", ", seen), "an empty line: no change to tell, one Enter");
            seen.Clear();
            frames.Fire(box, TextChanged, 0, 0.0f, "ab");
            frames.Fire(box, TextChanged, 0, 0.0f, "a");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            Expect.Equal("changed 'ab', changed 'a', changed '', submitted ''", string.Join(", ", seen), "deleted to nothing, then Enter");
            seen.Clear();
            frames.Fire(box, TextChanged, 0, 0.0f, "abc");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            Expect.Equal("changed 'abc', changed ''", string.Join(", ", seen), "Esc: cleared, the second clearing runs nothing, nothing sent");
            Expect.Equal("", chat.Text, "empty");
        }

        /// <summary>An Enter that comes again with no change before it runs Submitted once (a registration made twice after a load).</summary>
        public static void EnterOnce(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            var runs = 0;
            Player.One.GameUi().ChatBox.Submitted += (who, line) => runs++;
            frames.Fire(box, TextChanged, 0, 0.0f, "hi");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            Expect.Equal(1, runs, "once");
        }

        /// <summary>A handler that throws is reported and the others still run; one taken away runs no more.</summary>
        public static void Handlers(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            var chat = Player.One.GameUi().ChatBox;
            var seen = new List<string>();
            System.Action<Player, string> bad = (who, text) => throw new System.InvalidOperationException("broken");
            System.Action<Player, string> good = (who, text) => seen.Add(text);
            chat.TextChanged += bad;
            chat.TextChanged += good;
            frames.Fire(box, TextChanged, 0, 0.0f, "a");
            Expect.Equal("a", string.Join(", ", seen), "the second ran");
            Expect.True(world.Printed.Count > 0, "the first was reported");
            chat.TextChanged -= good;
            frames.Fire(box, TextChanged, 0, 0.0f, "ab");
            Expect.Equal("a", string.Join(", ", seen), "taken away");
        }

        /// <summary>A saved game's load takes the registration, and the game's HUD is looked up again: the box is listened to again and reads empty.</summary>
        public static void SurvivesALoad(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var seen = new List<string>();
            Player.One.GameUi().ChatBox.Submitted += (who, line) => seen.Add(line);
            frames.Fire(frames.GameFrames["origin 0 0 child 12 child 1"], TextChanged, 0, 0.0f, "old");
            frames.Load();
            Inbound.GameLoaded();
            Expect.Equal("", Player.One.GameUi().ChatBox.Text, "empty after a load");
            var box = frames.GameFrames["origin 0 0 child 12 child 1"];
            Expect.True(box.Listened.Contains(TextChanged) && box.Listened.Contains(TextEntered), "listened to again");
            frames.Fire(box, TextChanged, 0, 0.0f, "new");
            frames.Fire(box, TextChanged, 0, 0.0f, "");
            frames.Fire(box, TextEntered, 0, 0.0f, "");
            Expect.Equal("new", string.Join(", ", seen), "the handler goes on");
        }

        /// <summary>A simulation types in a person's chat box and sends the line as the game does: the text changes as typed, the chat event for the line comes first, then the clearing and Enter; Esc clears and sends nothing; a slot no person plays is refused.</summary>
        public static void InASimulation(FakeWorld world)
        {
            var sim = Simulation.Start(new ScreenMap());
            var seen = new List<string>();
            var chat = Player.One.GameUi().ChatBox;
            chat.TextChanged += (who, text) => seen.Add("changed '" + text + "'");
            chat.Submitted += (who, line) => seen.Add("submitted '" + line + "'");
            Game.Instance.Chat((who, text) => seen.Add("chat '" + text + "'"));
            sim.TypeInChat(Player.One, "-hi");
            Expect.Equal("-hi", chat.Text, "Text reads what was typed");
            sim.PressEnterInChat(Player.One);
            Expect.Equal("changed '-hi', chat '-hi', changed '', submitted '-hi'", string.Join(", ", seen), "typed, the line, cleared, Enter");
            seen.Clear();
            sim.TypeInChat(Player.One, "abc");
            sim.PressEscInChat(Player.One);
            Expect.Equal("changed 'abc', changed ''", string.Join(", ", seen), "Esc sends nothing");
            seen.Clear();
            sim.PressEnterInChat(Player.One);
            Expect.Equal("submitted ''", string.Join(", ", seen), "an empty line sends no chat line, only Enter");
            Expect.Throws<ExpectationFailed>(() => sim.TypeInChat(Player.Get(5), "x"), "no person plays slot 5");
            Expect.Equal("", Player.Two.GameUi().ChatBox.Text, "the other player's box was left alone");
        }

        /// <summary>A game whose HUD is shaped differently (no child 12 of the game UI with two children) has no chat box to find: nothing is listened to and nothing breaks.</summary>
        public static void NotFound(FakeWorld world)
        {
            var frames = new FakeFramesWorld();
            frames.Follow(FakeWorld.Latest!);
            frames.GameChildCounts["origin 0 0"] = 9;
            FramesSystem.Install(frames);
            var chat = Player.One.GameUi().ChatBox;
            var runs = 0;
            chat.TextChanged += (who, text) => runs++;
            Expect.Equal("", chat.Text, "empty");
            Expect.Equal(0, runs, "nothing ran");
            Expect.True(!frames.GameFrames.ContainsKey("origin 0 0 child 12 child 1"), "no box looked at");
        }
    }
}
