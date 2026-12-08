using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell
{
    /// <summary>
    /// A frame that holds others, with the game's window look (EscMenuBackdrop) unless Template says otherwise. A map's own
    /// panel inherits it, keeping its frames and their state together. A panel with a look catches the clicks on it, so they
    /// do not reach the units under it; Template = "" makes an empty panel, which draws nothing and lets every click through,
    /// unless CatchesClicks is set.
    /// </summary>
    public class Panel : Frame
    {
        /// <summary>An empty text over the look that catches its clicks, as the game's window lets them through (seen 11-03); null for an empty panel.</summary>
        internal framehandle? catcher;

        /// <summary>Makes a panel, to be added to the screen or to another frame.</summary>
        public Panel()
        {
            Template = "EscMenuBackdrop";
        }

        /// <summary>Whether an empty panel catches the clicks on it, so a panel of the map's own art (images on an empty panel) keeps them from the world under it; false unless set. A panel with a look catches them anyway, and the frames on it still take their own.</summary>
        [LocalSafe]
        public bool CatchesClicks
        {
            get { return catchesClicks; }
            set { CatchClicks(value); }
        }

        internal List<Action<Player>>? clicked;

        /// <summary>Runs when a player clicks the panel itself, with the player: a click on a frame on it goes to that frame and does not reach the panel. A panel listened to takes the mouse, so a click on it stops there, and its tooltip shows over its whole area. Not inside Local.For.</summary>
        public event Action<Player>? Clicked
        {
            add { Subscribe(ref clicked, value, FrameEvents.Click, FrameEvents.Click); }
            remove { Unsubscribe(clicked, value); }
        }

        /// <summary>A click gives the keyboard back and runs Clicked.</summary>
        internal override void Receive(int kind, Player who, float value, string text)
        {
            if (kind != FrameEvents.Click)
            {
                base.Receive(kind, who, value, text);
                return;
            }

            GiveKeyboardBack(who);
            Raise(clicked, who, "Clicked");
        }

        /// <summary>A BACKDROP, which an empty panel is made as: a FRAME by type takes every click on the world, even turned off (seen 11-03).</summary>
        internal override string GameType => "BACKDROP";

        /// <summary>Makes the catcher, before the frames added to the panel so it lies beneath them: on over a panel's look, and off over an empty panel, which is painted blank and draws nothing, until it is listened to, given a tooltip or set to catch clicks.</summary>
        internal override void MakeParts()
        {
            var world = FramesSystem.World;
            var parts = new framehandle[world.ChildCount(handle!)];
            for (var i = 0; i < parts.Length; i++)
            {
                parts[i] = world.ChildAt(handle!, i);
            }

            if (madeTemplate.Length == 0)
            {
                world.PaintFrame(handle!, Image.Blank);
            }

            MakeCatcher();
            if (!Catches(EnabledHere()))
            {
                world.EnableFrame(catcher!, false);
            }

            // A template's own parts are made before the catcher, which would lie over them and take their clicks; raised once it is made, they take them (seen 11-05).
            for (var i = 0; i < parts.Length; i++)
            {
                world.LevelFrame(parts[i], 1);
            }
        }

        /// <summary>The catcher; an empty panel's own frame until it is listened to, which gets no events.</summary>
        internal override framehandle? MouseHandle => catcher ?? handle;

        /// <summary>An empty panel listened to gets a catcher, or has an ended one's turned back on.</summary>
        internal override void PrepareMouse()
        {
            if (handle == null)
            {
                return;
            }

            if (catcher == null)
            {
                MakeCatcher();
            }

            TakeMouse(EnabledHere());
        }

        /// <summary>Takes an ended panel's catcher with its frame: on as Enabled says, and for an empty panel only when it is listened to.</summary>
        internal override void TakeOver(Frame old)
        {
            catcher = ((Panel)old).catcher;
            base.TakeOver(old);
            if (catcher != null)
            {
                FramesSystem.World.EnableFrame(catcher, Catches(EnabledHere()));
            }
            else if (WantsMouse())
            {
                MakeCatcher();
            }
        }

        /// <summary>Turns the catcher on or off: an empty panel takes the mouse only when it is listened to, whatever Enabled reads.</summary>
        internal override void TakeMouse(bool on)
        {
            if (catcher != null)
            {
                FramesSystem.World.EnableFrame(catcher, Catches(on));
            }
        }

        private bool Catches(bool on)
        {
            return on && (madeTemplate.Length > 0 || WantsMouse());
        }

        /// <summary>The catcher went with the game's frames at a load; one found in a template, or not listened to, gets one only when it wants the mouse.</summary>
        internal override void ForgetParts()
        {
            catcher = null;
        }

        private void MakeCatcher()
        {
            catcher = FramesSystem.World.MakeFrame("TEXT", "", handle!)!;
            FramesSystem.World.FillFrame(catcher, handle!);
        }
    }
}
