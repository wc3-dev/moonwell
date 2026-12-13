using System;

namespace Moonwell
{
    /// <summary>
    /// A tooltip with an icon, a title and a cost over its text (decision 212), in the kit's Theme: the icon at the top left,
    /// the title beside it, the text below, and the cost at the bottom right, each left out while empty. 0.24 by 0.12 unless
    /// sized. Give it to a frame's Tooltip.
    /// </summary>
    public class RichTooltip : Tooltip
    {
        /// <summary>The icon's side, and the title's line; the gap under the title or icon, and between the icon and the title.</summary>
        internal const float IconSize = 0.032f, TitleLine = 0.016f, Gap = 0.006f;

        internal readonly Image icon;

        internal readonly Label title;

        internal readonly Label cost;

        internal Theme theme;

        /// <summary>Makes a rich tooltip in Kit.Theme.</summary>
        public RichTooltip()
        {
            width = 0.24f;
            height = 0.12f;
            theme = Kit.Theme;
            icon = Add(new Image { Width = IconSize, Height = IconSize, Anchor = FramePoint.TopLeft, Offset = new Vector2(Inset, -Inset), Visible = false });
            title = Add(new Label { Anchor = FramePoint.TopLeft });
            cost = Add(new Label { Anchor = FramePoint.BottomRight, Offset = new Vector2(-Inset, Inset), Alignment = FramePoint.BottomRight });
            Dress();
            Lay();
        }

        /// <summary>The tooltip's look, Kit.Theme as it was made unless set: its template, the title's and cost's colour, the text's, and their sizes and font; set it before the tooltip is given to a frame, as the sizes and font are read when its labels are made.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set
            {
                theme = value;
                Dress();
            }
        }

        /// <summary>The icon's texture; empty unless set, which leaves the icon out.</summary>
        [LocalSafe]
        public string Icon
        {
            get { return icon.Texture; }
            set
            {
                icon.Texture = value;
                icon.Visible = value != "";
                Lay();
            }
        }

        /// <summary>The title, in the theme's title colour; empty unless set.</summary>
        [LocalSafe]
        public string Title
        {
            get { return title.Text; }
            set
            {
                title.Text = value;
                Lay();
            }
        }

        /// <summary>The cost, at the bottom right in the theme's title colour, as the map writes it ("150 gold"); empty unless set.</summary>
        [LocalSafe]
        public string Cost
        {
            get { return cost.Text; }
            set { cost.Text = value; }
        }

        private void Dress()
        {
            Template = theme.Window;
            title.Color = theme.Title;
            cost.Color = theme.Title;
            words.Color = theme.Text;
            theme.Style(title, theme.TitleSize);
            theme.Style(cost, theme.TextSize);
            theme.Style(words, theme.TextSize);
        }

        /// <summary>Places the icon, the title beside it, or at the corner without one, the cost, and the text below whichever is lower, all Padding in.</summary>
        private void Lay()
        {
            var hasIcon = icon.Texture != "";
            icon.Offset = new Vector2(padding, -padding);
            cost.Offset = new Vector2(-padding, padding);
            title.Offset = new Vector2(padding + (hasIcon ? IconSize + Gap : 0.0f), -padding);
            words.ties = null;
            words.Attach(FramePoint.TopLeft, this, FramePoint.TopLeft, padding, -padding - Above());
            words.Attach(FramePoint.BottomRight, this, FramePoint.BottomRight, -padding, padding);
        }

        /// <summary>How far below the top of the content the text starts: under the icon or the title, or at the top without either.</summary>
        private float Above()
        {
            return icon.Texture != "" ? IconSize + Gap : title.Text != "" ? TitleLine + 0.004f : 0.0f;
        }

        internal override void Laid()
        {
            Lay();
        }

        /// <summary>The icon, title, text and cost's size inside the Padding: as wide as the widest of the title (after the icon), the text (wrapped at <c>maxInner</c> when it is above 0) and the cost, and as tall as the icon or title, the text and the cost's line, stacked; the cost has a line of its own so the text does not run under it.</summary>
        internal override Vector2 Content(float maxInner)
        {
            var hasIcon = icon.Texture != "";
            var body = words.MeasureWidest(words.Text, maxInner);
            var heading = title.MeasureWidest(title.Text);
            var price = cost.MeasureWidest(cost.Text);
            var width = Math.Max(body.X, Math.Max((hasIcon ? IconSize + Gap : 0.0f) + heading.X, price.X));
            var top = Above();
            var headingHeight = top > 0.0f ? top : 0.0f;
            return new Vector2(width, headingHeight + body.Y + (price.Y > 0.0f ? price.Y + 0.004f : 0.0f));
        }
    }
}
