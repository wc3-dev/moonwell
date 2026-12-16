namespace Moonwell
{
    /// <summary>A rectangle on the screen in the game's units: x from 0 at the left of the 4:3 middle to 0.8 at its right, y from 0 at the bottom to 0.6 at the top. The window's wide-screen margins have x below 0 and above 0.8.</summary>
    public sealed class ScreenRect
    {
        /// <summary>The top bar covers this much of the top of the window, across its whole width (about, seen 11-14, Classic graphics).</summary>
        public const float TopBarHeight = 0.022f;

        /// <summary>The console's art reaches this high at its highest, over the 4:3 middle (about, seen 11-14, Classic graphics).</summary>
        public const float ConsoleHeight = 0.16f;

        /// <summary>The left, bottom, right and top edges.</summary>
        public readonly float Left, Bottom, Right, Top;

        /// <summary>Makes a rectangle from its edges.</summary>
        public ScreenRect(float left, float bottom, float right, float top)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
        }

        /// <summary>The rectangle's width.</summary>
        public float Width => Right - Left;

        /// <summary>The rectangle's height.</summary>
        public float Height => Top - Bottom;

        /// <summary>Whether the two share any area; rectangles that only touch along an edge do not.</summary>
        public bool Overlaps(ScreenRect other) => Left < other.Right && other.Left < Right && Bottom < other.Top && other.Bottom < Top;

        /// <summary>Whether the other lies wholly inside this one, edges included.</summary>
        public bool Contains(ScreenRect other) => other.Left >= Left && other.Right <= Right && other.Bottom >= Bottom && other.Top <= Top;

        /// <summary>The window's whole width and height at an aspect (its width over its height): x from 0.4 - 0.3 * aspect to 0.4 + 0.3 * aspect, y from 0 to 0.6.</summary>
        public static ScreenRect Window(float aspect) => new ScreenRect(0.4f - 0.3f * aspect, 0.0f, 0.4f + 0.3f * aspect, 0.6f);

        /// <summary>The top bar's place at an aspect: the top 0.022 across the whole width, margins too (about; seen 11-14 in Classic graphics, not in Reforged, and what is under it is not measured).</summary>
        public static ScreenRect TopBar(float aspect) => new ScreenRect(0.4f - 0.3f * aspect, 0.6f - TopBarHeight, 0.4f + 0.3f * aspect, 0.6f);

        /// <summary>The box the console's art lies in: the bottom of the 4:3 middle up to 0.16 (about; seen 11-14 in Classic graphics). The art is 0.16 high at its leaves and 0.13 above the unit's panel, and text 0 to 0.10 showed in the middle over the panel; how far it reaches past the middle's edges, and in Reforged graphics, is not measured. The wide-screen margins are clear.</summary>
        public static ScreenRect Console() => new ScreenRect(0.0f, 0.0f, 0.8f, ConsoleHeight);

        /// <summary>The numbers of the rectangle as text.</summary>
        public override string ToString() => "(" + Left + ", " + Bottom + ") to (" + Right + ", " + Top + ")";
    }
}
