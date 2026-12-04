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

        /// <summary>The fake behind a frame the map made, which holds what was set on it: its text, value, range, opacity and the rest. Throws for a frame not added to the screen yet.</summary>
        public FakeFrame Of(Frame frame)
        {
            if (frame.Handle == null)
            {
                throw new ExpectationFailed("the frame has not been added to the screen, so the game has none of it yet");
            }

            return Frames.FrameOf(frame.Handle);
        }

        /// <summary>Whether a player sees the frame: it and every frame it is in are shown (Visible), and none is another player's. Read from what the map set for everyone, as the game shows it on that player's machine; what a frame was set inside Local.For is one machine's alone, and Of(frame).Shown reads this game's local machine's.</summary>
        public bool ShownTo(Frame frame, Player player)
        {
            if (frame.Handle == null)
            {
                return false;
            }

            for (Scope? at = frame; at != null; at = at.Parent)
            {
                if (at is Frame each && (!each.visible || (each.Player != null && each.Player != player)))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>A player clicks a frame, as in the game: the frame's click reaction runs with that player, as a button's Clicked does. Throws when the player could not click it: it is not shown to them, does not take the mouse, or has no reaction to a click.</summary>
        public void Click(Frame frame, Player player)
        {
            var fake = Of(frame);
            if (!ShownTo(frame, player))
            {
                throw new ExpectationFailed("the player cannot click a frame that is not shown to them");
            }

            if (!frame.Enabled)
            {
                throw new ExpectationFailed("the player cannot click a frame that does not take the mouse (Enabled is false)");
            }

            if (!fake.Listened.Contains(FrameEvents.Click))
            {
                throw new ExpectationFailed("the frame has no reaction to a click: nothing listens to it");
            }

            Frames.Fire(fake, FrameEvents.Click, player.Slot);
        }
    }
}
