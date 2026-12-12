using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// What the UI kit's lists of units share (SelectionList, UnitList): a small unit frame for each unit shown, one column
    /// down unless Columns says otherwise, and a click on an entry that selects its unit alone, for the player who clicked.
    /// Entry makes a map's own UnitFrame class for each; Kit's small UnitFrame unless set. It is as high as the entries
    /// showing, at least one, and best placed by its top.
    /// </summary>
    public abstract class UnitEntries : Grid
    {
        internal readonly List<UnitFrame> entries = new List<UnitFrame>();

        internal readonly List<Unit> shown = new List<Unit>();

        internal bool ticking;

        internal Theme theme;

        /// <summary>Internal, as only the kit's own lists say which units they show.</summary>
        internal UnitEntries()
        {
            Gap = 0.004f;
            CellWidth = 0.14f;
            CellHeight = 0.036f;
            theme = Kit.Theme;
            KitTicks.Fit(this, 0);
        }

        /// <summary>The look of Kit's own entries, Kit.Theme as the list was made unless set, not as it first grows; entries made already keep theirs. A map's own Entry keeps the theme its maker gives it.</summary>
        [LocalSafe]
        public Theme Theme
        {
            get { return theme; }
            set { theme = value; }
        }

        /// <summary>Makes each entry: a map's own UnitFrame class, as () => new PartyFrame(), which may start from UnitFrame.Compact(); Kit's small UnitFrame (icon, name, life and mana), in the list's Theme, unless set. Set it before Follow: entries made already stay.</summary>
        public Func<UnitFrame>? Entry { get; set; }

        /// <summary>The entries showing a unit, in the list's order.</summary>
        [LocalSafe]
        public List<UnitFrame> Entries
        {
            get
            {
                var showing = new List<UnitFrame>();
                for (var i = 0; i < shown.Count; i++)
                {
                    showing.Add(entries[i]);
                }

                return showing;
            }
        }

        /// <summary>Columns set: the list is sized again to the entries showing.</summary>
        internal override void ColumnsSet()
        {
            base.ColumnsSet();
            KitTicks.Fit(this, shown.Count);
        }

        /// <summary>Gap or Padding set: the list is sized again to the entries showing, so its size does not depend on the order they are set in.</summary>
        internal override void SpacingSet()
        {
            base.SpacingSet();
            KitTicks.Fit(this, shown.Count);
        }

        /// <summary>Reads the list again, 20 times a second while it follows something; false once it follows nothing.</summary>
        internal abstract bool Read();

        /// <summary>Starts the readings, unless they run.</summary>
        internal void StartReading()
        {
            if (!ticking)
            {
                ticking = true;
                KitTicks.Join(Tick);
            }
        }

        private bool Tick()
        {
            if (HasEnded || !Read())
            {
                ticking = false;
                return false;
            }

            return true;
        }

        /// <summary>Shows these units, the first of them up to a most, reusing the entries and hiding those left over.</summary>
        internal void Display(List<Unit> units, int most)
        {
            var count = units.Count < most ? units.Count : most;
            shown.Clear();
            for (var i = 0; i < count; i++)
            {
                shown.Add(units[i]);
                EntryAt(i).Show(units[i]);
            }

            for (var i = count; i < entries.Count; i++)
            {
                entries[i].Show(null);
            }

            KitTicks.Fit(this, count);
        }

        /// <summary>The entry at a place, made with a click that selects its unit, and the cells sized to the first.</summary>
        private UnitFrame EntryAt(int index)
        {
            if (index < entries.Count)
            {
                return entries[index];
            }

            UnitFrame entry;
            if (Entry != null)
            {
                entry = Entry();
            }
            else
            {
                entry = new UnitFrame { Theme = theme };
                entry.Compact();
            }

            if (entries.Count == 0)
            {
                CellWidth = entry.Width;
                CellHeight = entry.Height;
            }

            entries.Add(Add(entry));
            entry.Clickable = true;
            return entry;
        }
    }
}
