using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A list of small unit frames following a player's Selection, of the UI kit's HUD (decision 342): one entry per unit
    /// selected, up to 24 (the game's most), in the order selected, one column down unless Columns says otherwise. It
    /// changes when the selection does, with OnSelectionChanged (decision 341), and drops a unit that dies or goes. A click
    /// on an entry selects that unit alone, for the player who clicked. Entry makes a map's own UnitFrame class for each;
    /// Kit's small UnitFrame unless set. It is as high as the entries showing, at least one, and best placed by its top.
    /// </summary>
    public class SelectionList : UnitEntries
    {
        /// <summary>The most units the game selects at once.</summary>
        internal const int Most = 24;

        internal Player? followed;

        internal bool watching;

        /// <summary>The player whose selection the list follows; null when none.</summary>
        [LocalSafe]
        public Player? Followed => followed;

        /// <summary>Follows a player's selection from now on; null follows no one and empties the list.</summary>
        public void Follow(Player? player)
        {
            if (HasEnded)
            {
                return;
            }

            followed = player;
            if (player != null && !watching)
            {
                watching = true;
                SelectionChanges.Watch(Changed);
            }

            Sync();
            if (player != null)
            {
                StartReading();
            }
        }

        private bool Changed(Player player)
        {
            if (HasEnded)
            {
                watching = false;
                return false;
            }

            if (player == followed)
            {
                Sync();
            }

            return true;
        }

        /// <summary>A unit the game drops with no event (it died, went, was hidden) leaves at once, not at the next change: the list shows what the selection is, whatever the reason it changed.</summary>
        internal override bool Read()
        {
            if (followed == null)
            {
                return false;
            }

            var selection = followed.Selection;
            var count = selection.Count < Most ? selection.Count : Most;
            var same = count == shown.Count;
            for (var i = 0; same && i < count; i++)
            {
                same = selection[i] == shown[i];
            }

            if (!same)
            {
                Sync();
            }

            return true;
        }

        /// <summary>Shows the followed player's selection.</summary>
        internal void Sync()
        {
            Display(followed == null ? new List<Unit>() : followed.Selection, Most);
        }
    }
}
