using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A tree of items in tiers and columns, with a line to each item from what it needs, for a research screen, a tech tree
    /// or a TalentWindow. Add a TreeItem for each; the tree places them, draws the lines under them and sizes itself to them.
    /// It knows nothing of what the items do: their clicks, marks, greying and tooltips are the map's. Draws nothing else.
    /// </summary>
    public class TreeView : Panel
    {
        /// <summary>An item's side, the gap between items and a line's width, unless set.</summary>
        internal const float DefaultItemSize = 0.04f, DefaultGap = 0.012f, DefaultLineWidth = 0.002f;

        /// <summary>Holds the lines, made first so they lie under the items.</summary>
        internal readonly Panel lineLayer;

        /// <summary>The images the lines are drawn with, used again at each layout; those past lineCount are hidden.</summary>
        internal readonly List<Image> lines = new List<Image>();

        internal readonly List<TreeItem> items = new List<TreeItem>();

        internal int lineCount;

        internal float itemSize = DefaultItemSize;

        internal float columnGap = DefaultGap;

        internal float tierGap = DefaultGap;

        internal float foot;

        internal float padding;

        internal float lineWidth = DefaultLineWidth;

        internal Theme theme;

        /// <summary>Makes an empty tree, to be given items with Add and added to a window or another frame.</summary>
        public TreeView()
        {
            Template = "";
            theme = Kit.Theme;
            lineLayer = Add(new Panel { Template = "" });
            lineLayer.Fill(this);
            Lay();
        }

        /// <summary>The tree's look, Kit.Theme as it was made unless set: its lines' texture, TreeLine.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set
            {
                theme = value;
                DrawLines();
            }
        }

        /// <summary>The items, in the order added.</summary>
        [LocalSafe]
        public IReadOnlyList<TreeItem> Items
        {
            get { return items; }
        }

        /// <summary>An item's side; 0.04 unless set. The tree sizes its items.</summary>
        [LocalSafe]
        public float ItemSize
        {
            get { return itemSize; }
            set
            {
                itemSize = value;
                Lay();
            }
        }

        /// <summary>The space between two columns; 0.012 unless set.</summary>
        [LocalSafe]
        public float ColumnGap
        {
            get { return columnGap; }
            set
            {
                columnGap = value;
                Lay();
            }
        }

        /// <summary>The space between two tiers, below the Foot, where the lines run across; 0.012 unless set.</summary>
        [LocalSafe]
        public float TierGap
        {
            get { return tierGap; }
            set
            {
                tierGap = value;
                Lay();
            }
        }

        /// <summary>The height kept under each item for what the map adds to it, as a name, a cost and a time: the lines down from an item start below it; 0 unless set.</summary>
        [LocalSafe]
        public float Foot
        {
            get { return foot; }
            set
            {
                foot = value;
                Lay();
            }
        }

        /// <summary>The space around the items, inside the tree's own size; 0 unless set.</summary>
        [LocalSafe]
        public float Padding
        {
            get { return padding; }
            set
            {
                padding = value;
                Lay();
            }
        }

        /// <summary>How wide the lines are; 0.002 unless set, and 0 draws none.</summary>
        [LocalSafe]
        public float LineWidth
        {
            get { return lineWidth; }
            set
            {
                lineWidth = value;
                DrawLines();
            }
        }

        /// <summary>An item added is placed by its tier and column; any other frame is the map's to place.</summary>
        internal override void Adopted(Frame child)
        {
            base.Adopted(child);
            if (child is TreeItem item)
            {
                items.Add(item);
                Lay();
            }
        }

        /// <summary>An item that ends takes its lines with it; the others stay where they are.</summary>
        internal override void ChildEnded(Frame child)
        {
            base.ChildEnded(child);
            if (child is TreeItem item && items.Remove(item))
            {
                Lay();
            }
        }

        /// <summary>Places the items, sizes the tree to its tiers and columns, one of each at least, and draws the lines.</summary>
        internal void Lay()
        {
            if (HasEnded)
            {
                return;
            }

            var tiers = 1;
            var columns = 1;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                tiers = Math.Max(tiers, item.tier + 1);
                columns = Math.Max(columns, item.column + 1);
                item.Width = itemSize;
                item.Height = itemSize;
                item.PlaceBy(FramePoint.TopLeft, this, FramePoint.TopLeft, LeftOf(item), -TopOf(item));
            }

            Width = 2.0f * padding + columns * itemSize + (columns - 1) * columnGap;
            Height = 2.0f * padding + tiers * (itemSize + foot) + (tiers - 1) * tierGap;
            DrawLines();
        }

        /// <summary>Draws a line to each item from each item it needs that is in this tree, and hides the images left over.</summary>
        internal void DrawLines()
        {
            if (HasEnded)
            {
                return;
            }

            lineCount = 0;
            for (var i = 0; i < items.Count && lineWidth > 0.0f; i++)
            {
                var item = items[i];
                for (var j = 0; j < item.needs.Count; j++)
                {
                    if (items.Contains(item.needs[j]))
                    {
                        Connect(item.needs[j], item, item.lineTexture.Length > 0 ? item.lineTexture : theme.TreeLine);
                    }
                }
            }

            for (var i = lineCount; i < lines.Count; i++)
            {
                lines[i].Visible = false;
            }
        }

        // Across between the sides of two items of one tier; else down from the upper one's foot, across above the lower one when it is in another column, and down to it.
        private void Connect(TreeItem needed, TreeItem item, string texture)
        {
            var half = itemSize / 2.0f;
            if (needed.tier == item.tier)
            {
                var from = Math.Min(LeftOf(needed), LeftOf(item)) + itemSize;
                var to = Math.Max(LeftOf(needed), LeftOf(item));
                Line(from, TopOf(item) + half - lineWidth / 2.0f, to - from, lineWidth, texture);
                return;
            }

            var upper = needed.tier < item.tier ? needed : item;
            var lower = needed.tier < item.tier ? item : needed;
            var upperX = LeftOf(upper) + half;
            var lowerX = LeftOf(lower) + half;
            var start = TopOf(upper) + itemSize + foot;
            var end = TopOf(lower);
            if (upper.column == lower.column)
            {
                Line(upperX - lineWidth / 2.0f, start, lineWidth, end - start, texture);
                return;
            }

            var turn = end - tierGap / 2.0f;
            Line(upperX - lineWidth / 2.0f, start, lineWidth, turn - start, texture);
            Line(Math.Min(upperX, lowerX) - lineWidth / 2.0f, turn - lineWidth / 2.0f, Math.Abs(upperX - lowerX) + lineWidth, lineWidth, texture);
            Line(lowerX - lineWidth / 2.0f, turn, lineWidth, end - turn, texture);
        }

        // One straight line, from the tree's top left, y down; one of no length is not drawn.
        private void Line(float x, float y, float wide, float high, string texture)
        {
            if (wide <= 0.0f || high <= 0.0f)
            {
                return;
            }

            if (lineCount == lines.Count)
            {
                lines.Add(lineLayer.Add(new Image { Anchor = FramePoint.TopLeft }));
            }

            var line = lines[lineCount];
            lineCount++;
            line.Offset = new Vector2(x, -y);
            line.Width = wide;
            line.Height = high;
            line.Texture = texture;
            line.Visible = true;
        }

        private float LeftOf(TreeItem item)
        {
            return padding + item.column * (itemSize + columnGap);
        }

        private float TopOf(TreeItem item)
        {
            return padding + item.tier * (itemSize + foot + tierGap);
        }
    }

    /// <summary>
    /// An item of a TreeView: an icon button the tree places by its Tier and Column and sizes, with a line to it from each
    /// item it Needs. Its Clicked, Tooltip and Enabled are the map's to use, and a label added to it moves with it, as a
    /// rank on it or a cost under it. Inherit it to carry what it stands for, as a research.
    /// </summary>
    public class TreeItem : IconButton
    {
        internal int tier;

        internal int column;

        internal IReadOnlyList<TreeItem> needs = new List<TreeItem>();

        internal string lineTexture = "";

        /// <summary>Makes an item, to be added to a TreeView.</summary>
        public TreeItem()
        {
        }

        /// <summary>Its tier, from 0 at the top; 0 unless set, and never less.</summary>
        [LocalSafe]
        public int Tier
        {
            get { return tier; }
            set
            {
                tier = Math.Max(value, 0);
                (Parent as TreeView)?.Lay();
            }
        }

        /// <summary>Its column, from 0 at the left; 0 unless set, and never less.</summary>
        [LocalSafe]
        public int Column
        {
            get { return column; }
            set
            {
                column = Math.Max(value, 0);
                (Parent as TreeView)?.Lay();
            }
        }

        /// <summary>The items it needs: a line is drawn from each that is in the same tree, whichever is added first. None unless set; set it again after changing the list. The tree only draws them, so what they hold back is the map's.</summary>
        [LocalSafe]
        public IReadOnlyList<TreeItem> Needs
        {
            get { return needs; }
            set
            {
                needs = value;
                (Parent as TreeView)?.DrawLines();
            }
        }

        /// <summary>The texture of the lines to this item, as one for when what it needs is done; empty, unless set, for the theme's TreeLine.</summary>
        [LocalSafe]
        public string LineTexture
        {
            get { return lineTexture; }
            set
            {
                lineTexture = value;
                (Parent as TreeView)?.DrawLines();
            }
        }
    }
}
