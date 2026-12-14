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

        /// <summary>The template of the slim look, a thin border from the Kit's Human window art, written into every map that uses the frames package: <c>new Panel { Template = Panel.SlimTemplate }</c>, or Slim (since 0.38.0). Seen in the game 12-14 (both graphics modes, 1900 by 1013): the border is 6 to 8 px (5 to 7 in Reforged), three to four times thinner than the window's 22 to 24 px, and unbroken at all four corners.</summary>
        public const string SlimTemplate = "MoonwellSlimBackdrop";

        /// <summary>The border width of EscMenuBackdrop, 0.024 (0.008 from the edge is covered, 0.024 clear, seen 10-14).</summary>
        public const float WindowInset = 0.024f;

        /// <summary>The border width of SlimTemplate, about 0.01 (seen in the game 12-14: a text at this inset starts about 10 to 12 px clear of the border's inner edge, so it clears it).</summary>
        public const float SlimInset = 0.01f;

        internal float? inset;

        /// <summary>The width of the border the template draws along each edge, in screen units (since 0.38.0): 0.024 for the game's window (EscMenuBackdrop) and the Kit's, 0.01 for SlimTemplate, 0 for an empty template; a map's own template reads 0.024 unless Inset is set. Place children from it, at Inset from the edge, to keep them off the border. Setting it overrides the template's.</summary>
        [LocalSafe]
        public float Inset
        {
            get
            {
                if (inset.HasValue)
                {
                    return inset.Value;
                }

                if (Template.Length == 0)
                {
                    return 0f;
                }

                return Template == SlimTemplate ? SlimInset : WindowInset;
            }
            set { inset = value; }
        }

        /// <summary>Whether the panel has the slim look (SlimTemplate) in place of the window's thick border (since 0.38.0). Setting it false returns to EscMenuBackdrop.</summary>
        [LocalSafe]
        public bool Slim
        {
            get { return Template == SlimTemplate; }
            set { Template = value ? SlimTemplate : "EscMenuBackdrop"; }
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
