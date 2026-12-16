using Moonwell.Engine;

namespace Moonwell
{
    public abstract partial class Frame
    {
        /// <summary>Whether the frame is shown, with its children; true unless set. A frame for another player stays hidden on this machine whatever it reads. Set inside Local.For, it shows or hides the frame on that machine only and reads the shared value still; set outside it, it shows that everywhere again.</summary>
        [LocalSafe]
        public bool Visible
        {
            get { return visible; }

            [LocalSafe]
            set
            {
                if (HasEnded)
                {
                    return;
                }

                if (Local.Depth > 0)
                {
                    setLocally = true;
                    shownLocally = value;
                }
                else
                {
                    visible = value;
                    setLocally = false;
                }

                if (handle != null)
                {
                    FramesSystem.World.ShowFrame(handle, ShowsHere());
                }

                if (value && Local.Depth == 0)
                {
                    VisibleSet();
                }
            }
        }

        /// <summary>Runs after Visible was set to true everywhere, also when it was true already; a window of a group closes the others of it here.</summary>
        internal virtual void VisibleSet()
        {
        }

        /// <summary>The frame's opacity, 0 to 255, kept within them; 255 unless set.</summary>
        [LocalSafe]
        public int Alpha
        {
            get { return alpha; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                alpha = value < 0 ? 0 : value > 255 ? 255 : value;
                if (handle != null)
                {
                    FramesSystem.World.FadeFrame(handle, alpha);
                }
            }
        }

        /// <summary>Which of its siblings the frame is drawn above: a higher level draws above a lower; 0 unless set.</summary>
        [LocalSafe]
        public int Level
        {
            get { return level; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                level = value;
                if (handle != null)
                {
                    FramesSystem.World.LevelFrame(handle, value);
                }
            }
        }

        /// <summary>Gives the game the opacity of the frame and of the frames in it again, as a new parent sets them all to 255, and a letterbox's fade those over the minimap and the portrait (read 11-30): each before the frames in it, as setting one sets those too.</summary>
        internal virtual void FadeAgain()
        {
            if (alpha != 255)
            {
                FramesSystem.World.FadeFrame(handle!, alpha);
            }

            foreach (var item in ChildrenNow())
            {
                if (item is Frame frame && !frame.HasEnded && frame.handle != null && frame.parentHandle == handle)
                {
                    frame.FadeAgain();
                }
            }
        }

        /// <summary>Whether the game's frame shows on this machine: Visible, or what it was set inside Local.For here, and shown here.</summary>
        internal bool ShowsHere()
        {
            return (setLocally ? shownLocally : visible) && ShownHere();
        }

        /// <summary>Whether the frame is to be shown on this machine: it is everyone's, or this machine's player's.</summary>
        internal bool ShownHere()
        {
            return (player == null || Runtime.World.IsLocal(player.Handle)) && (gameFrameFollowed == null || gameShown) && !HiddenByCinematic() && !FramesSystem.HiddenByFade(this);
        }

        /// <summary>Shows or hides the game's frame again as it should be on this machine: after a cinematic's letterbox comes or goes.</summary>
        internal void Reshow()
        {
            if (handle != null && !HasEnded)
            {
                FramesSystem.World.ShowFrame(handle, ShowsHere());
            }
        }

        // A frame over the HUD hides while this machine's screen has a cinematic's letterbox, as the HUD does, unless it was made on that cinematic (decision 208).
        private bool HiddenByCinematic()
        {
            if (!rooted || !over)
            {
                return false;
            }

            var cinematic = Cinematic.LetterboxHere();
            for (var scope = Parent; cinematic != null && scope != null; scope = scope.Parent)
            {
                if (scope == cinematic)
                {
                    return false;
                }
            }

            return cinematic != null;
        }
    }
}
