using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A panel that puts the frames added to it left to right, in the order added: the first at its left plus Padding, each
    /// next one's left at the one before's right plus Gap, each in the middle of the row's height. It draws nothing unless
    /// a Template is set. A Width or Height the map sets is its own; a side it does not set is taken from the frames in it, as
    /// Padding before the first and after the last, their widths and the Gaps (the width), and the largest of their heights
    /// (the height), by the Width and Height each was given, and kept in step as frames are added, ended or sized. When one of
    /// its frames ends, the next moves up to the gap.
    /// </summary>
    public class Row : Panel
    {
        internal readonly List<Frame> items = new List<Frame>();

        internal float gap;

        internal float padding;

        /// <summary>Makes a row, to be added to the screen or to another frame.</summary>
        public Row()
        {
            Template = "";
        }

        /// <summary>The space between two frames, in the game's units; 0 unless set.</summary>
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
                LayFrom(0);
                FitContent();
            }
        }

        /// <summary>The space before the first frame, in the game's units; 0 unless set.</summary>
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
                LayFrom(0);
                FitContent();
            }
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

        /// <summary>Takes the width and height of the frames laid out on the sides the map did not set.</summary>
        internal override void FitContent()
        {
            if (widthSet && heightSet)
            {
                return;
            }

            var across = 0.0f;
            var high = 0.0f;
            for (var i = 0; i < items.Count; i++)
            {
                across += items[i].width;
                high = items[i].height > high ? items[i].height : high;
            }

            across = items.Count == 0 ? 0.0f : across + (items.Count - 1) * gap + 2.0f * padding;
            FitSize(widthSet ? width : Fitted(across, items.Count), heightSet ? height : Fitted(high, items.Count));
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
            if (index == 0)
            {
                items[0].PlaceBy(FramePoint.Left, this, FramePoint.Left, padding, 0.0f);
            }
            else
            {
                items[index].PlaceBy(FramePoint.Left, items[index - 1], FramePoint.Right, gap, 0.0f);
            }
        }
    }
}
