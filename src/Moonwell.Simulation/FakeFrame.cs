using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>A frame the package asked the fake world for, and everything it set on it since.</summary>
    public sealed class FakeFrame
    {
        /// <summary>The game frame it was made under, by name, for the two roots: "ConsoleUIBackdrop" or "GameUI".</summary>
        public string Under = "";

        /// <summary>The frame type it was made by, when made by type.</summary>
        public string Type = "";

        /// <summary>The template it was made from; empty when made by type.</summary>
        public string Template = "";

        /// <summary>The frame it was made under; null for the two roots.</summary>
        public FakeFrame? Parent;

        /// <summary>Whether it was made or last given a parent under the console's backdrop, so it draws past the 4:3 middle; a parent moved there later does not change it (seen 11-29).</summary>
        public bool Wide;

        /// <summary>Its name, as a template's .fdf gives it; empty for one made by the package.</summary>
        public string Name = "";

        /// <summary>The frames made under it, its template's first, in the order made.</summary>
        public List<FakeFrame> Children = new List<FakeFrame>();

        /// <summary>Whether it is shown on this machine; true until hidden.</summary>
        public bool Shown = true;

        /// <summary>Whether the letterbox and its fade hide it and the frames in it, whatever Shown says: only the minimap and the portrait.</summary>
        public bool OffInFade;

        /// <summary>Whether hiding the game's HUD hides it and the frames in it, until it or one above it is shown on purpose: each item button and its parent (seen 12-13, 3.0.1.24371: with the HUD hidden four levels from an item button up read hidden, and showing them drew it).</summary>
        public bool HiddenWithHud;

        /// <summary>Whether it was shown while the HUD was hidden, which undoes HiddenWithHud.</summary>
        public bool ShownOverHud;

        /// <summary>Its points, in the order given since they were last cleared.</summary>
        public System.Collections.Generic.List<FakePoint> Points = new System.Collections.Generic.List<FakePoint>();

        /// <summary>The frame it was set to cover, all points; null when none.</summary>
        public FakeFrame? Filled;

        /// <summary>Its size; 0 until set.</summary>
        public float Width, Height;

        /// <summary>Its scale; 1 until set.</summary>
        public float Scale = 1.0f;

        /// <summary>When it was last scaled, and last sized or tied, in game time; -1 until it is.</summary>
        public float ScaledAt = -1.0f, LaidAt = -1.0f;

        /// <summary>Whether auto position was on or off when it was last tied or put at a place: "auto position on" or "auto position off"; empty until it is.</summary>
        public string Placed = "";

        /// <summary>Whether it takes the mouse; true until set.</summary>
        public bool Enabled = true;

        /// <summary>Its opacity, 0 to 255; 255 until set.</summary>
        public int Alpha = 255;

        /// <summary>Its drawing level among its siblings; 0 until set.</summary>
        public int Level;

        /// <summary>How many times the package asked the game anything about it.</summary>
        public int Calls;

        /// <summary>Its text, as the game was last given it.</summary>
        public string Text = "";

        /// <summary>Its text's alignment as the game numbers it: vertical 0 top to 2 bottom, horizontal 3 left to 5 right; -1 until set.</summary>
        public int Vertical = -1, Horizontal = -1;

        /// <summary>The kinds of frame event (the game's FRAMEEVENT_ numbers) the package registered on it, in the order registered.</summary>
        public List<int> Listened = new List<int>();

        /// <summary>The frame the game shows as its tooltip while the mouse is over it; null until set.</summary>
        public FakeFrame? Tip;

        /// <summary>The frame it was given to as a tooltip; null until given. The game crashes when it is given to a second (seen 11-03).</summary>
        public FakeFrame? TipOf;

        /// <summary>Its value, range and step, as a slider's; 0 until set.</summary>
        public float Value, Min, Max, Step;

        /// <summary>The most characters its text takes, as a text box's; 0 until set.</summary>
        public int TextLimit;

        /// <summary>How many times the keyboard was given back from it: turned off and on, on this machine.</summary>
        public int KeyboardReleases;

        /// <summary>The model it draws; empty until set.</summary>
        public string Model = "";

        /// <summary>Its texture; empty until set.</summary>
        public string Texture = "";

        /// <summary>Whether a saved game's load took it: the game keeps its handle, but it shows nothing and takes nothing (seen 11-06), so the fake throws when it is used.</summary>
        public bool Lost;

        /// <summary>Where a root's corners sit on the screen, set by absolute points: the bottom left at Left, Bottom and the top right at Right, Top; the 4:3 middle until the package spans it.</summary>
        public float Left, Bottom, Right = 0.8f, Top = 0.6f;
    }
}
