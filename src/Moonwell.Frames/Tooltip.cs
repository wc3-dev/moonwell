namespace Moonwell
{
    /// <summary>
    /// A tooltip: a bordered panel with its text, 0.2 by 0.06 unless sized, for a frame's Tooltip. The game shows it while a
    /// player's mouse is on that frame, on that machine alone, with no event sent (BlzFrameSetTooltip).
    /// </summary>
    public class Tooltip : Panel
    {
        /// <summary>How far the text sits in from the border unless Padding is set, which covers 0.008 and leaves 0.024 clear (seen 10-14).</summary>
        internal new const float Inset = 0.024f;

        internal float padding = Inset;

        internal readonly Label words;

        /// <summary>Makes a tooltip, to be given to a frame's Tooltip.</summary>
        public Tooltip()
        {
            width = 0.2f;
            height = 0.06f;
            sized = true;
            words = Add(new Label());
            PlaceWords();
        }

        /// <summary>How far the text sits in from the tooltip's edge, on every side; 0.024 unless set, which clears the game's ornate border. A tooltip in a thinner look (a theme's window) can take less. FitText and a RichTooltip's title, icon and cost follow it.</summary>
        [LocalSafe]
        public float Padding
        {
            get { return padding; }
            set
            {
                padding = value;
                PlaceWords();
                Laid();
            }
        }

        /// <summary>Ties the text to the tooltip's corners, Padding in.</summary>
        private void PlaceWords()
        {
            words.ties = null;
            words.Attach(FramePoint.TopLeft, this, FramePoint.TopLeft, padding, -padding);
            words.Attach(FramePoint.BottomRight, this, FramePoint.BottomRight, -padding, padding);
        }

        /// <summary>Runs after Padding is set, for a kind that places more by it.</summary>
        internal virtual void Laid()
        {
        }

        /// <summary>
        /// Sizes the tooltip to its Text: as wide as the text's longest line and as tall as its lines, each with Padding round
        /// it. With a <c>maxWidth</c> above 0 the tooltip is no wider than that, and the text wraps inside it. The size comes
        /// from Label.MeasureWidest, the width on any common window, and is set once: call it again after the text, the Padding
        /// or the text's size changes. The words keep their Size, Font and Scale as they were set.
        /// </summary>
        public void FitText(float maxWidth = 0.0f)
        {
            var inner = Content(maxWidth > 0.0f ? maxWidth - 2.0f * padding : 0.0f);
            Width = inner.X + 2.0f * padding;
            Height = inner.Y + 2.0f * padding;
        }

        /// <summary>What the tooltip holds, its text's measure at a width the text may take (0 for no limit): the size inside the Padding.</summary>
        internal virtual Vector2 Content(float maxInner)
        {
            return words.MeasureWidest(words.Text, maxInner);
        }

        /// <summary>The tooltip's text, wrapped within it, the same on every machine; empty unless set.</summary>
        [LocalSafe]
        public string Text
        {
            get { return words.Text; }
            set { words.Text = value; }
        }

        /// <summary>Sets the tooltip's text for this machine's player alone, inside <c>Local.For</c>; see <see cref="Label.ShowLocal"/>.</summary>
        [MachineLocal]
        public void ShowLocal(string localText)
        {
            words.ShowLocal(localText);
        }
    }
}
