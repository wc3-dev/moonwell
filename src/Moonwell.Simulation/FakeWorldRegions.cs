using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's hooks for regions, which the areas package's simulated world uses: where a unit's place changed, and when a unit died or was revived.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Told that a unit's place changed (code moved a shown unit, or a walk did), inside the call, and that a hidden unit's place changed or a unit came into the game, at the next Advance: the game fires a region's enter event after CreateUnit returns (seen 10-17). Set by the areas package's simulated world.</summary>
        internal Action<unit>? PlaceChanged;

        /// <summary>Told that a unit's place changed with no region event, as a hero's revive does (seen 10-25).</summary>
        internal Action<unit>? PlaceReset;

        /// <summary>Told inside the call that a unit died.</summary>
        internal Action<unit>? UnitDied;

        /// <summary>Told inside the call that a hero was revived.</summary>
        internal Action<unit>? UnitRevived;

        /// <summary>The units made since the last Advance, whose first place is told then.</summary>
        private readonly List<unit> pendingPlaces = new List<unit>();

        /// <summary>Tells the hook that a unit's place changed.</summary>
        private void TellPlace(unit moved)
        {
            if (HiddenUnits.Contains(moved))
            {
                // A hidden unit put into a region fires its enter event after the call, not inside it (seen 11-09).
                if (PlaceChanged != null && !pendingPlaces.Contains(moved))
                {
                    pendingPlaces.Add(moved);
                }

                return;
            }

            PlaceChanged?.Invoke(moved);
        }

        /// <summary>Keeps a unit just made, so that its first place is told at the next Advance.</summary>
        private void TellMade(unit made)
        {
            if (PlaceChanged != null)
            {
                pendingPlaces.Add(made);
            }
        }

        /// <summary>Tells the first place of each unit made since the last Advance, in the order made, unless it is already gone.</summary>
        private void DeliverPendingPlaces()
        {
            if (pendingPlaces.Count == 0)
            {
                return;
            }

            var told = pendingPlaces.ToArray();
            pendingPlaces.Clear();
            for (var i = 0; i < told.Length; i++)
            {
                if (!RemovedUnits.Contains(told[i]) && !pendingRemovals.Contains(told[i]))
                {
                    PlaceChanged?.Invoke(told[i]);
                }
            }
        }
    }
}
