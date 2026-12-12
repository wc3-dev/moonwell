using System;

namespace Moonwell
{
    /// <summary>
    /// An action's button of the UI kit's HUD (decision 337): an icon button with a cooldown sweep, its hotkey's text in the
    /// top right corner and a count in the bottom right. Cooldown(seconds) darkens it whole and uncovers it clockwise from
    /// the top until the time is up, drawn from 64 dark wedge images the build writes for a map that uses the kit, as the
    /// game's own sweep model draws at a size of its own in a frame (decision 338, probe 11-14). Hotkey only shows the key:
    /// a key press is the map's. 0.04 square unless sized.
    /// </summary>
    public class ActionButton : IconButton
    {
        /// <summary>The sweep's images: the dark share left, in 64ths, from 1 to 64, as the build writes them (KitSweep).</summary>
        internal const string SweepFolder = @"MoonwellKit\Sweep";

        internal const int SweepSteps = 64;

        internal readonly Image sweep;

        internal readonly Label hotkeyLabel;

        internal readonly Label countLabel;

        internal float cooldown;

        /// <summary>The game's time when the cooldown is up; the time counts on the game's clock, the same on every machine, whatever the ticker's phase.</summary>
        internal float ends;

        /// <summary>The 64ths of dark drawn; -1 before the first.</summary>
        internal int step = -1;

        internal int? countValue;

        internal bool ticking;

        internal bool selected;

        /// <summary>The four edges of the selection frame, made when the button is first Selected.</summary>
        internal Image[]? edges;

        /// <summary>The thickness of the selection frame, in the game's units.</summary>
        internal const float EdgeThickness = 0.002f;

        internal Theme theme;

        /// <summary>Makes an action button with no icon, to be added to the screen or to another frame.</summary>
        public ActionButton()
        {
            width = 0.04f;
            height = 0.04f;
            sized = true;
            theme = Kit.Theme;
            sweep = Add(new Image { Texture = Image.Blank });
            sweep.Fill(this);
            hotkeyLabel = Add(new Label { Alignment = FramePoint.TopRight });
            hotkeyLabel.Fill(this);
            countLabel = Add(new Label { Alignment = FramePoint.BottomRight });
            countLabel.Fill(this);
            Dress();
        }

        /// <summary>The button's look, Kit.Theme as it was made unless set: the hotkey's and count's colour, size and font. Set it before the button is added, as the sizes and font are read when the labels are made.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                theme = value;
                Dress();
            }
        }

        private void Dress()
        {
            hotkeyLabel.Color = theme.Text;
            countLabel.Color = theme.Text;
            theme.Style(hotkeyLabel, theme.TextSize);
            theme.Style(countLabel, theme.TextSize);
        }

        /// <summary>The key's text in the top right corner, as Q; empty unless set. It only shows the key.</summary>
        [LocalSafe]
        public string Hotkey
        {
            get { return hotkeyLabel.Text; }
            set { hotkeyLabel.Text = value; }
        }

        /// <summary>The number in the bottom right corner, as charges or a stack; null, the default, shows none.</summary>
        [LocalSafe]
        public int? Count
        {
            get { return countValue; }
            set
            {
                countValue = value;
                countLabel.Text = value == null ? "" : value.Value.ToString();
            }
        }

        /// <summary>Whether the button shows as selected, a frame of Theme.Selected round its edge, as for the chosen one of a row; false unless set. It is only a look: a click's handler sets it, and it is the same on every machine.</summary>
        [LocalSafe]
        public bool Selected
        {
            get { return selected; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                selected = value;
                if (edges == null && value)
                {
                    MakeEdges();
                }

                if (edges != null)
                {
                    for (var i = 0; i < edges.Length; i++)
                    {
                        edges[i].Visible = value;
                    }
                }
            }
        }

        private void MakeEdges()
        {
            edges = MakeEdges(this, theme);
        }

        /// <summary>The four edges of a selection frame round a frame, made on it in the theme's Selected texture: top, bottom, left, right.</summary>
        internal static Image[] MakeEdges(Frame host, Theme theme)
        {
            var edges = new Image[4];
            for (var i = 0; i < edges.Length; i++)
            {
                var edge = host.Add(new Image { Texture = theme.Selected });
                var top = i == 0;
                var bottom = i == 1;
                var left = i == 2;
                edge.Attach(top || left ? FramePoint.TopLeft : FramePoint.BottomRight, host, top || left ? FramePoint.TopLeft : FramePoint.BottomRight);
                if (top || bottom)
                {
                    edge.Attach(top ? FramePoint.TopRight : FramePoint.BottomLeft, host, top ? FramePoint.TopRight : FramePoint.BottomLeft);
                    edge.Height = EdgeThickness;
                }
                else
                {
                    edge.Attach(left ? FramePoint.BottomLeft : FramePoint.TopRight, host, left ? FramePoint.BottomLeft : FramePoint.TopRight);
                    edge.Width = EdgeThickness;
                }

                edges[i] = edge;
            }

            return edges;
        }

        /// <summary>The seconds of cooldown left, by the game's clock; 0 when none runs.</summary>
        [LocalSafe]
        public float CooldownLeft => Left;

        private float Left => ends > Game.Time ? ends - Game.Time : 0.0f;

        /// <summary>The image the sweep draws in, covering the button.</summary>
        [LocalSafe]
        public Image Sweep => sweep;

        /// <summary>The hotkey's text.</summary>
        [LocalSafe]
        public Label HotkeyLabel => hotkeyLabel;

        /// <summary>The count's text.</summary>
        [LocalSafe]
        public Label CountLabel => countLabel;

        /// <summary>Starts a cooldown of the seconds, the button dark at first and uncovered clockwise from the top until it is up, replacing one running; 0 ends one. The button still takes clicks meanwhile: CooldownLeft says whether it is cooling.</summary>
        public void Cooldown(float seconds)
        {
            if (HasEnded)
            {
                return;
            }

            cooldown = seconds > 0.0f ? seconds : 0.0f;
            ends = Game.Time + cooldown;
            Paint();
            if (Left > 0.0f && !ticking)
            {
                ticking = true;
                KitTicks.Join(Tick);
            }
        }

        private bool Tick()
        {
            if (HasEnded)
            {
                ticking = false;
                return false;
            }

            Paint();
            if (Left > 0.0f)
            {
                return true;
            }

            ticking = false;
            return false;
        }

        /// <summary>Draws the sweep's image for the share left, only when its 64th changes.</summary>
        private void Paint()
        {
            var now = SweepStep(Left, cooldown);
            if (now == step)
            {
                return;
            }

            step = now;
            sweep.Texture = SweepTexture(now);
        }

        /// <summary>The 64ths of dark left of a cooldown of the seconds with the seconds left; 0 when none runs.</summary>
        internal static int SweepStep(float left, float cooldown)
        {
            return cooldown > 0.0f ? (int)Math.Ceiling(left / cooldown * SweepSteps) : 0;
        }

        /// <summary>The sweep's image for a step: blank for 0.</summary>
        internal static string SweepTexture(int step)
        {
            return step == 0 ? Image.Blank : SweepFolder + step + ".blp";
        }
    }
}
