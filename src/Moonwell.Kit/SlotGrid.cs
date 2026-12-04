using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A grid of icon slots with drag and drop built in (decision 212): Columns by Rows slots, each an icon button that can be
    /// picked up while it shows an icon and takes a drop. Moved runs when a player drops one slot on another, of this grid
    /// or another, with the two slots: the map moves what they hold, as the grid keeps nothing but icons. Sized by its
    /// slots, 0.04 square unless SlotSize is set.
    /// </summary>
    public class SlotGrid : Grid
    {
        /// <summary>A slot's side unless SlotSize is set, and the gap between slots.</summary>
        internal const float DefaultSlotSize = 0.04f, SlotGap = 0.004f;

        internal readonly List<IconSlot> slots = new List<IconSlot>();

        internal int rows = 1;

        internal float slotSize = DefaultSlotSize;

        internal List<Action<Player, IconSlot, IconSlot>>? moved;

        /// <summary>Makes a grid of one slot, to be given Columns and Rows and added to a window or another frame.</summary>
        // [ChangesState]: its slots are draggable, and the first draggable frame listens for every player's mouse releases and Esc
        // (Drags.Listen). Drags.Listen does nothing inside Local.For and the slots listen again when they are made, on every machine, so
        // that no longer splits the machines; the mark stays until the analyzer's rules for it are looked at again.
        [ChangesState]
        public SlotGrid()
        {
            CellWidth = slotSize;
            CellHeight = slotSize;
            Gap = SlotGap;
            Fit();
        }

        /// <summary>How many lines of slots there are; 1 unless set, and never less.</summary>
        [LocalSafe]
        public int Rows
        {
            get { return rows; }
            set
            {
                rows = value < 1 ? 1 : value;
                Fit();
            }
        }

        /// <summary>A slot's side; 0.04 unless set.</summary>
        [LocalSafe]
        public float SlotSize
        {
            get { return slotSize; }
            set
            {
                slotSize = value;
                CellWidth = value;
                CellHeight = value;
                for (var i = 0; i < slots.Count; i++)
                {
                    slots[i].Width = value;
                    slots[i].Height = value;
                }

                Fit();
            }
        }

        /// <summary>How many slots there are: Columns by Rows. The slots are made or ended where the size changes, on every machine, so a read inside Local.For makes none.</summary>
        [LocalSafe]
        public int Count
        {
            get { return slots.Count; }
        }

        /// <summary>A slot by its number, from 0, across each line then down.</summary>
        [LocalSafe]
        public IconSlot this[int index]
        {
            get { return slots[index]; }
        }

        /// <summary>Columns set: the slots are made or ended to match now, after the frames are laid out again.</summary>
        internal override void ColumnsSet()
        {
            base.ColumnsSet();
            Fit();
        }

        /// <summary>Runs when a player drops a slot on one of this grid's, with the player, the slot dropped and the slot it was dropped on; the slot dropped may be another grid's. Synced: a handler may change the game. Not inside Local.For.</summary>
        public event Action<Player, IconSlot, IconSlot>? Moved
        {
            add
            {
                if (!HasEnded && value != null)
                {
                    (moved ??= new List<Action<Player, IconSlot, IconSlot>>()).Add(value);
                }
            }

            remove { Unsubscribe(moved, value); }
        }

        /// <summary>Makes or ends slots to match Columns by Rows, and sizes the grid to them.</summary>
        internal void Fit()
        {
            if (HasEnded)
            {
                return;
            }

            var count = columns * rows;
            while (slots.Count < count)
            {
                var slot = Add(new IconSlot(this, slots.Count) { Width = slotSize, Height = slotSize });
                slots.Add(slot);
            }

            while (slots.Count > count)
            {
                slots[slots.Count - 1].End();
                slots.RemoveAt(slots.Count - 1);
            }

            var lines = (slots.Count + columns - 1) / columns;
            Width = 2.0f * padding + columns * slotSize + (columns - 1) * gap;
            Height = 2.0f * padding + lines * slotSize + (lines - 1) * gap;
        }

        internal void DroppedOn(Player who, IconSlot from, IconSlot to)
        {
            Kit.Raise(this, moved, who, from, to, "Moved");
        }
    }

    /// <summary>
    /// An icon slot: an icon button that can be picked up while it shows an icon, and takes a drop. A SlotGrid makes its
    /// own; new IconSlot() is one a map places alone (a paper doll's slots round the hero), 0.04 square unless sized,
    /// whose own Moved runs when a slot is dropped on it.
    /// </summary>
    public class IconSlot : IconButton
    {
        /// <summary>What an empty slot draws unless EmptyIcon is set: black, as the game's empty inventory and command slots.</summary>
        internal const string Empty = @"Textures\Black32.blp";

        internal string emptyIcon = Empty;

        internal List<Action<Player, IconSlot, IconSlot>>? moved;

        /// <summary>Makes a slot that stands alone, in no grid, to be placed by the map: dragged, dropped on and swapped as a grid's slots are.</summary>
        // [ChangesState]: a slot is draggable, and the first draggable frame listens for every player's mouse releases and Esc
        // (Drags.Listen). Drags.Listen does nothing inside Local.For and the slot listens again when it is made, on every machine, so
        // that no longer splits the machines; the mark stays until the analyzer's rules for it are looked at again.
        [ChangesState]
        public IconSlot()
            : this(null, -1)
        {
            Width = SlotGrid.DefaultSlotSize;
            Height = SlotGrid.DefaultSlotSize;
        }

        internal IconSlot(SlotGrid? grid, int index)
        {
            Grid = grid;
            Index = index;
            Draggable = true;
            Dropped += (who, dragged) =>
            {
                if (dragged is IconSlot from)
                {
                    if (Grid != null)
                    {
                        Grid.DroppedOn(who, from, this);
                    }
                    else
                    {
                        Kit.Raise(this, moved, who, from, this, "Moved");
                    }
                }
            };
        }

        /// <summary>The grid it is in; null for a slot that stands alone.</summary>
        [LocalSafe]
        public SlotGrid? Grid { get; }

        /// <summary>Its number in its grid, from 0; -1 for a slot that stands alone.</summary>
        [LocalSafe]
        public int Index { get; }

        /// <summary>What the slot draws while it shows no icon, as a paper doll's slot shows the outline of what it takes; the game's black unless set.</summary>
        [LocalSafe]
        public string EmptyIcon
        {
            get { return emptyIcon; }
            set
            {
                if (HasEnded)
                {
                    return;
                }

                emptyIcon = value;
                if (icon.Length == 0)
                {
                    Icon = "";
                }
            }
        }

        /// <summary>Runs when a player drops a slot on this one while it stands alone, with the player, the slot dropped (of a grid or alone) and this slot; a grid's slot runs its grid's Moved instead. Synced: a handler may change the game. Not inside Local.For.</summary>
        public event Action<Player, IconSlot, IconSlot>? Moved
        {
            add
            {
                if (!HasEnded && value != null)
                {
                    (moved ??= new List<Action<Player, IconSlot, IconSlot>>()).Add(value);
                }
            }

            remove { Unsubscribe(moved, value); }
        }

        /// <summary>Swaps this slot's icon and tooltip with another slot's, as a drop's Moved handler does: the tooltips move between them and do not end (mdlsvensson, 11-07).</summary>
        public void SwapWith(IconSlot other)
        {
            if (other == this || HasEnded || other.HasEnded)
            {
                return;
            }

            var icon = Icon;
            Icon = other.Icon;
            other.Icon = icon;
            SwapTooltips(this, other);
        }

        internal override string EmptyLook => emptyIcon;
    }
}
