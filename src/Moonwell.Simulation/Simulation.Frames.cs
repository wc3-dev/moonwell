using Moonwell.Engine;

namespace Moonwell
{
    public sealed partial class Simulation
    {
        /// <summary>The frames package's world in this game: a fake one, installed when the game starts, before any component hears OnGameStart, so a screen made at the start works. It reads each frame the map made (its text, value, shown or not on this machine and the rest), and takes the clicks of Click.</summary>
        public FakeFramesWorld Frames { get; private set; } = null!;

        /// <summary>Installs the fake frames world as the frames package's, as the game's own is installed in a map that uses the package. It follows the world's letterbox, so a frame the game fades in a cinematic reads as it does there.</summary>
        private void InstallFrames()
        {
            Frames = new FakeFramesWorld();
            Frames.Follow(World);
            FramesSystem.Install(Frames);
        }

        /// <summary>The fake behind a frame the map made, which holds what was set on it: its text, value, range, opacity and the rest. A ProgressBar is drawn from parts, so its Value, Min and Max are what the map set, as the bar reads them (since 0.62.0). Throws for a frame not added to the screen yet.</summary>
        public FakeFrame Of(Frame frame)
        {
            if (frame.Handle == null)
            {
                throw new ExpectationFailed("the frame has not been added to the screen, so the game has none of it yet");
            }

            var fake = Frames.FrameOf(frame.Handle);
            if (frame is ProgressBar bar)
            {
                fake.Value = bar.Value;
                fake.Min = bar.Min;
                fake.Max = bar.Max;
            }

            return fake;
        }

        /// <summary>
        /// Where a frame lies on the screen of a window of an aspect (its width over its height; 4:3 unless given), in the game's units, worked out from how the map placed it
        /// (since 0.62.0): its anchor and offset on its parent, the frame it fills, its ties, its size and its own scale, up to the screen's root, which spans the window (the wide screen's edges
        /// follow the aspect) or, under Screen.AddOver, the 4:3 middle. It throws for a frame the simulation cannot place: one not added yet or ended; one with a side that has no size of
        /// its own here (a label's height, a frame that only the game sizes, a size a template gives that a test did not tell the fake); a tie to a piece of the game's HUD or a frame
        /// under one of the game's frames; and one inside a parent whose Scale is not 1, whose effect on a child is the game's own rule and not measured.
        /// </summary>
        public ScreenRect RectOf(Frame frame, float aspect = 4.0f / 3.0f)
        {
            if (frame.Handle == null || frame.HasEnded)
            {
                throw new ExpectationFailed("the frame has not been added to the screen or has ended, so it has no place");
            }

            if (aspect <= 0.0f)
            {
                throw new ExpectationFailed("an aspect is the window's width over its height, above 0");
            }

            for (var up = frame.Parent as Frame; up != null; up = up.Parent as Frame)
            {
                if (up.Scale != 1.0f)
                {
                    throw new ExpectationFailed("a frame above this one has a Scale of " + up.Scale + ", and what a parent's scale does to a child's place is the game's own rule, not measured");
                }
            }

            var width = Frames.WindowWidth;
            var height = Frames.WindowHeight;
            const int tall = 100000;
            Frames.WindowHeight = tall;
            Frames.WindowWidth = (int)(aspect * tall + 0.5f);
            try
            {
                if (!frame.ScreenPlace(false, out var left, out var bottom, out var right, out var top))
                {
                    throw new ExpectationFailed("the simulation cannot place this frame: a side has no size of its own here (a label's height, a frame the game sizes, a template's size not given to the fake), it is tied to a piece of the game's HUD, or it is under one of the game's frames");
                }

                return new ScreenRect(left, bottom, right, top);
            }
            finally
            {
                Frames.WindowWidth = width;
                Frames.WindowHeight = height;
            }
        }

        /// <summary>Whether a player sees the frame: it and every frame it is in have not ended, are shown (honouring what Local.For set for the local player), and none is another player's.</summary>
        public bool ShownTo(Frame frame, Player player)
        {
            if (frame.Handle == null || frame.HasEnded)
            {
                return false;
            }

            for (Scope? at = frame; at != null; at = at.Parent)
            {
                if (at is Frame each)
                {
                    if (each.HasEnded || (each.Player != null && each.Player != player))
                    {
                        return false;
                    }

                    var isShown = player.Slot == World.LocalSlot && each.setLocally ? each.shownLocally : each.visible;
                    if (!isShown)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>A person types in the game's chat box, as in the game: its text becomes the text, which runs the chat box's TextChanged with the whole text (once, whatever the length; a test that wants a letter at a time calls it for each). Throws for a slot no person plays, as the game sends no typing from one.</summary>
        public void TypeInChat(Player player, string text)
        {
            FireChatBox(player, FrameEvents.TextChanged, text);
        }

        /// <summary>A person presses Enter in the chat box with what they typed, as in the game: the chat line reaches the chat listeners and commands first, an empty one not at all (the game sends none), then the box is cleared, which runs TextChanged with nothing, and Submitted runs with the line. Throws for a slot no person plays.</summary>
        public void PressEnterInChat(Player player)
        {
            Person(player);
            var typed = player.GameUi().ChatBox.Text;
            if (typed.Length > 0)
            {
                World.Chat(player, typed);
            }

            FireChatBox(player, FrameEvents.TextChanged, "");
            FireChatBox(player, FrameEvents.TextEntered, "");
        }

        /// <summary>A person presses Esc in the chat box, as in the game: the box closes and is cleared (TextChanged with nothing, once as the text changes); nothing is sent. Throws for a slot no person plays.</summary>
        public void PressEscInChat(Player player)
        {
            FireChatBox(player, FrameEvents.TextChanged, "");
            FireChatBox(player, FrameEvents.TextChanged, "");
        }

        /// <summary>Throws for a slot no person plays.</summary>
        private void Person(Player player)
        {
            if (World.SlotStateOf(player.Handle) != (int)SlotState.Playing || World.ControllerOf(player.Handle) != (int)Controller.User)
            {
                throw new ExpectationFailed("the chat box of slot " + player.Slot + ", which no person plays: the game sends no typing from it (seat it with SetSlot as Playing and User)");
            }
        }

        /// <summary>Sends the game's event on the chat box from a person's machine.</summary>
        private void FireChatBox(Player player, int kind, string text)
        {
            Person(player);
            if (!Frames.GameFrames.TryGetValue(FakeFramesWorld.ChatBoxName, out var box))
            {
                throw new ExpectationFailed("the game has no chat box here: the map does not use the Frames package, or the game UI has another shape");
            }

            Frames.Fire(box, kind, player.Slot, 0.0f, text);
        }

        /// <summary>A player clicks a frame, as in the game: the frame's click reaction runs with that player, as a button's Clicked does. Throws when the player could not click it: it is not shown to them, does not take the mouse (for everyone, or for them by SetEnabledFor), or has no reaction to a click.</summary>
        public void Click(Frame frame, Player player)
        {
            Of(frame);
            var fake = Frames.FrameOf(frame.MouseHandle ?? frame.Handle!);
            if (!ShownTo(frame, player))
            {
                throw new ExpectationFailed("the player cannot click a frame that is not shown to them");
            }

            if (!frame.Enabled)
            {
                throw new ExpectationFailed("the player cannot click a frame that does not take the mouse (Enabled is false)");
            }

            if (!frame.IsEnabledFor(player))
            {
                throw new ExpectationFailed("the player cannot click a frame that is turned off for them (SetEnabledFor)");
            }

            if (!fake.Listened.Contains(FrameEvents.Click))
            {
                throw new ExpectationFailed("the frame has no reaction to a click: nothing listens to it");
            }

            Frames.Fire(fake, FrameEvents.Click, player.Slot);
        }
    }
}
