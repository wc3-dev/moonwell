using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// A list of small unit frames, selected or not, of the UI kit's HUD, as a party's frames (J72): the units of a list the
    /// map keeps, or a player's units by a filter, in SelectionList's entries. A click on an entry selects that unit alone,
    /// for the player who clicked. Entry makes a map's own UnitFrame class for each. It is as high as the entries showing,
    /// at least one, and best placed by its top.
    /// </summary>
    public class UnitList : UnitEntries
    {
        /// <summary>How many of KitTicks' readings pass between two readings of a player's units, each a group filled by the game: four a second.</summary>
        internal const int UnitsEvery = 5;

        internal IReadOnlyList<Unit>? units;

        internal Player? owner;

        internal Func<Unit, bool>? filter;

        internal int most = 24;

        /// <summary>The readings since the player's units were last read.</summary>
        internal int sinceUnits;

        /// <summary>The most entries shown: the first units of the list. 24 unless set, and never below 0.</summary>
        [LocalSafe]
        public int Most
        {
            get { return most; }
            set { most = value < 0 ? 0 : value; }
        }

        /// <summary>Follows a list the map keeps, read 20 times a second, so the map only adds and removes units: its order is the entries', a dead unit stays with no life until the map takes it out, and one that has left the game is not shown. Null follows nothing and empties the list. It replaces what was followed.</summary>
        public void Follow(IReadOnlyList<Unit>? list)
        {
            Take(list, null, null);
        }

        /// <summary>Follows a player's living units that a filter takes: read four times a second, each in its place until it leaves and a new one last. A unit that dies or changes hands leaves. The filter runs on every machine for each of the player's units, so it decides by synced state, as unit => !unit.IsStructure and unit != hero.Pet; unit => true takes every one. It replaces what was followed.</summary>
        public void Follow(Player player, Func<Unit, bool> takes)
        {
            Take(null, player, takes);
        }

        private void Take(IReadOnlyList<Unit>? list, Player? player, Func<Unit, bool>? takes)
        {
            if (HasEnded)
            {
                return;
            }

            units = list;
            owner = player;
            filter = takes;
            sinceUnits = UnitsEvery;

            // Another player's units, or another filter's, start in the game's order, not after those shown.
            Display(new List<Unit>(), most);
            if (Read())
            {
                StartReading();
            }
        }

        /// <summary>Reads the list or the player's units, and shows them when they changed.</summary>
        internal override bool Read()
        {
            if (units == null && owner == null)
            {
                return false;
            }

            var now = units != null ? Listed(units) : Owned(owner!);
            var count = now.Count < most ? now.Count : most;
            var same = count == shown.Count;
            for (var i = 0; same && i < count; i++)
            {
                same = now[i] == shown[i];
            }

            if (!same)
            {
                Display(now, most);
            }

            return true;
        }

        private static List<Unit> Listed(IReadOnlyList<Unit> list)
        {
            var found = new List<Unit>();
            for (var i = 0; i < list.Count; i++)
            {
                if (!list[i].IsGone && !list[i].HasEnded)
                {
                    found.Add(list[i]);
                }
            }

            return found;
        }

        /// <summary>The player's units the filter takes, those shown first, in their order; between two readings of them, those shown that are still alive.</summary>
        private List<Unit> Owned(Player player)
        {
            var found = new List<Unit>();
            sinceUnits++;
            if (sinceUnits < UnitsEvery)
            {
                for (var i = 0; i < shown.Count; i++)
                {
                    if (shown[i].IsAlive)
                    {
                        found.Add(shown[i]);
                    }
                }

                return found;
            }

            sinceUnits = 0;
            var taken = new List<Unit>();
            var all = player.Units;
            for (var i = 0; i < all.Count; i++)
            {
                if (Takes(all[i]))
                {
                    taken.Add(all[i]);
                }
            }

            for (var i = 0; i < shown.Count; i++)
            {
                if (taken.Contains(shown[i]))
                {
                    found.Add(shown[i]);
                }
            }

            for (var i = 0; i < taken.Count; i++)
            {
                if (!shown.Contains(taken[i]))
                {
                    found.Add(taken[i]);
                }
            }

            return found;
        }

        /// <summary>Whether the filter takes a unit; one that throws is reported and takes it not.</summary>
        private bool Takes(Unit unit)
        {
            try
            {
                return filter!(unit);
            }
            catch (Exception error)
            {
                Errors.Report(this, ".Follow's filter", error);
                return false;
            }
        }
    }
}
