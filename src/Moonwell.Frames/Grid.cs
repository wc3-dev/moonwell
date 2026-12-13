using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A panel that puts the frames added to it in cells, in the order added, left to right and then the next line: each
    /// frame's top left at its cell's, the cells CellWidth by CellHeight with Gap between them and Padding around them. It
    /// draws nothing unless a Template is set, and it sets none of its frames' sizes. A Width or Height the map sets is its
    /// own; a side it does not set is Columns cells and the Gaps between them across and as many lines of cells as the
    /// frames in it take, each with a Gap, with Padding round them, kept in step as frames are added or ended. When one of
    /// its frames ends, those after it move up a cell.
    /// </summary>
    public class Grid : Panel
    {
        internal readonly List<Frame> items = new List<Frame>();

        internal int columns = 1;

        internal float cellWidth;

        internal float cellHeight;

        internal float gap;

        internal float padding;

        /// <summary>Makes a grid, to be added to the screen or to another frame.</summary>
        public Grid()
        {
            Template = "";
        }

        /// <summary>How many cells a line has; 1 unless set, and never less.</summary>
        [LocalSafe]
        public int Columns
        {
            get { return columns; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                columns = value < 1 ? 1 : value;
                ColumnsSet();
            }
        }

        /// <summary>Lays the frames out again after Columns is set and takes the size of the new lines; a slot grid also makes or ends its slots then, on every machine, so no read makes them.</summary>
        internal virtual void ColumnsSet()
        {
            LayFrom(0);
            FitContent();
        }

        /// <summary>A cell's width, in the game's units; 0 unless set.</summary>
        [LocalSafe]
        public float CellWidth
        {
            get { return cellWidth; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                cellWidth = value;
                LayFrom(0);
                FitContent();
            }
        }

        /// <summary>A cell's height, in the game's units; 0 unless set.</summary>
        [LocalSafe]
        public float CellHeight
        {
            get { return cellHeight; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                cellHeight = value;
                LayFrom(0);
                FitContent();
            }
        }

        /// <summary>The space between two cells, in the game's units; 0 unless set.</summary>
        [LocalSafe]
        public float Gap
        {
            get { return gap; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                gap = value;
                SpacingSet();
            }
        }

        /// <summary>The space around the cells, in the game's units; 0 unless set.</summary>
        [LocalSafe]
        public float Padding
        {
            get { return padding; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                padding = value;
                SpacingSet();
            }
        }

        /// <summary>Lays the frames out again after Gap or Padding is set; a slot grid also sizes itself then.</summary>
        internal virtual void SpacingSet()
        {
            LayFrom(0);
            FitContent();
        }

        /// <summary>Whether the grid takes its size from its cells when the map sets none; a slot grid sizes itself.</summary>
        internal virtual bool FitsItself => true;

        /// <summary>Takes the size of the cells the frames fill on the sides the map did not set; none for an empty grid.</summary>
        internal override void FitContent()
        {
            if (!FitsItself || (widthSet && heightSet))
            {
                return;
            }

            var lines = (items.Count + columns - 1) / columns;
            var across = items.Count == 0 ? 0.0f : 2.0f * padding + columns * cellWidth + (columns - 1) * gap;
            var down = items.Count == 0 ? 0.0f : 2.0f * padding + lines * cellHeight + (lines - 1) * gap;
            FitSize(widthSet ? width : Fitted(across, items.Count), heightSet ? height : Fitted(down, items.Count));
        }

        internal override void Adopted(Frame child)
        {
            items.Add(child);
            Lay(items.Count - 1);
            FitContent();
        }

        internal override void ChildEnded(Frame child)
        {
            base.ChildEnded(child);
            var index = items.IndexOf(child);
            if (index >= 0)
            {
                items.RemoveAt(index);
                LayFrom(index);
                FitContent();
            }
        }

        private void LayFrom(int index)
        {
            for (var i = index; i < items.Count; i++)
            {
                Lay(i);
            }
        }

        private void Lay(int index)
        {
            var column = index % columns;
            var line = index / columns;
            items[index].PlaceBy(FramePoint.TopLeft, this, FramePoint.TopLeft, padding + column * (cellWidth + gap), -(padding + line * (cellHeight + gap)));
        }
    }
}
