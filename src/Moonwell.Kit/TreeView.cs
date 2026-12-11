using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A tree of items in tiers and columns, with a line to each item from what it needs, for a research screen, a tech tree
    /// or a TalentWindow. Add a TreeItem for each; the tree places them, draws the lines round them and sizes itself to them.
    /// It knows nothing of what the items do: their clicks, marks, greying and tooltips are the map's. Draws nothing else.
    /// </summary>
    public class TreeView : Panel
    {
        /// <summary>An item's side, the gaps between columns and between tiers, and a line's width, unless set.</summary>
        internal const float DefaultItemSize = 0.04f, DefaultColumnGap = 0.03f, DefaultTierGap = 0.024f, DefaultLineWidth = 0.002f;

        /// <summary>Holds the lines, made first so they lie under the items.</summary>
        internal readonly Panel lineLayer;

        /// <summary>The images the lines are drawn with, used again at each layout; those past lineCount are hidden.</summary>
        internal readonly List<Image> lines = new List<Image>();

        internal readonly List<TreeItem> items = new List<TreeItem>();

        internal int lineCount;

        internal float itemSize = DefaultItemSize;

        internal float columnGap = DefaultColumnGap;

        internal float tierGap = DefaultTierGap;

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

        /// <summary>The space between two columns; 0.03 unless set.</summary>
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

        /// <summary>The space between two tiers, below the Foot, where the lines run across; 0.024 unless set.</summary>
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
        [InStep("lays a view of the window's, of which there is none while the window's constructor runs; the frames of the lines are the view's own, not in the game until it is added to the screen")]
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

        /// <summary>Draws a line to each item from each item it needs that is in this tree, those with a texture of their own last, so they show where lines share a way; the images left over are hidden.</summary>
        internal void DrawLines()
        {
            if (HasEnded)
            {
                return;
            }

            lineCount = 0;
            if (lineWidth > 0.0f)
            {
                ConnectAll(false);
                ConnectAll(true);
            }

            for (var i = lineCount; i < lines.Count; i++)
            {
                lines[i].Visible = false;
            }
        }

        // The lines to the items with a texture of their own, or to those without.
        private void ConnectAll(bool own)
        {
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                for (var j = 0; j < item.needs.Count && item.lineTexture.Length > 0 == own; j++)
                {
                    if (items.Contains(item.needs[j]))
                    {
                        Connect(item.needs[j], item, own ? item.lineTexture : theme.TreeLine);
                    }
                }
            }
        }

        // Round the items between and what is under them: down the needed item's column when it is free, else down the other's,
        // else between two columns. Across happens only between tiers, or side to side of two items with none between them.
        // shortcut: a way round in the last tier, or beside the only column, runs half a gap outside the tree; give it a Padding then.
        private void Connect(TreeItem needed, TreeItem item, string texture)
        {
            var half = itemSize / 2.0f;
            var upper = needed.tier <= item.tier ? needed : item;
            var lower = needed.tier <= item.tier ? item : needed;
            var upperX = LeftOf(upper) + half;
            var lowerX = LeftOf(lower) + half;
            var start = TopOf(upper) + itemSize + foot;
            var under = start + tierGap / 2.0f;
            if (upper.tier == lower.tier)
            {
                if (RowIsFree(upper, lower))
                {
                    var from = Math.Min(upperX, lowerX) + half;
                    Line(from, TopOf(upper) + half - lineWidth / 2.0f, Math.Max(upperX, lowerX) - half - from, lineWidth, texture);
                    return;
                }

                Down(upperX, start, under, texture);
                Down(lowerX, start, under, texture);
                Across(upperX, lowerX, under, texture);
                return;
            }

            var end = TopOf(lower);
            var over = end - tierGap / 2.0f;
            var right = lower.column > upper.column || (lower.column == upper.column && upper.column == 0);
            var way = ColumnIsFree(upper.column, upper, lower) ? upperX
                : ColumnIsFree(lower.column, upper, lower) ? lowerX
                : upperX + (right ? 1.0f : -1.0f) * (itemSize + columnGap) / 2.0f;
            var top = start;
            var bottom = end;
            if (way != upperX)
            {
                Down(upperX, start, under, texture);
                Across(upperX, way, under, texture);
                top = under;
            }

            if (way != lowerX)
            {
                Down(lowerX, over, end, texture);
                Across(way, lowerX, over, texture);
                bottom = over;
            }

            Down(way, top, bottom, texture);
        }

        // Whether a column has no item in the tiers between two items.
        private bool ColumnIsFree(int column, TreeItem upper, TreeItem lower)
        {
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].column == column && items[i].tier > upper.tier && items[i].tier < lower.tier)
                {
                    return false;
                }
            }

            return true;
        }

        // Whether two items of one tier have no item between them.
        private bool RowIsFree(TreeItem one, TreeItem other)
        {
            var left = Math.Min(one.column, other.column);
            var right = Math.Max(one.column, other.column);
            for (var i = 0; i < items.Count; i++)
            {
                if (items[i].tier == one.tier && items[i].column > left && items[i].column < right)
                {
                    return false;
                }
            }

            return true;
        }

        private void Down(float x, float from, float to, string texture)
        {
            Line(x - lineWidth / 2.0f, from, lineWidth, to - from, texture);
        }

        private void Across(float from, float to, float y, string texture)
        {
            Line(Math.Min(from, to) - lineWidth / 2.0f, y - lineWidth / 2.0f, Math.Abs(to - from) + lineWidth, lineWidth, texture);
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
    /// item it Needs. Its Clicked, Tooltip and look are the map's (Enabled = false greys it, with no tooltip), and a label added to it moves with it, as a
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
