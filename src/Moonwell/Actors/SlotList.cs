using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>What a map's <c>Slots</c> list offers beyond adding slots one by one.</summary>
    public static class SlotList
    {
        /// <summary>
        /// Opens a lobby for <paramref name="count"/> people, in slots 0 up (since 0.63.0): the race, team, colour and computers of each are
        /// picked in the lobby, as in a map World Editor saved as a melee map, with no custom forces and no fixed player settings. Where
        /// each starts: <paramref name="starts"/> in code, the first for slot 0, and for a slot with none its start location placed in
        /// World Editor, as <c>Slot.Start</c> takes it; the build notes a slot with neither. It cannot be together with slots
        /// of <c>new Slot(...)</c> or with teams, and the build says so. In a simulation each is a person of a team of their own
        /// (enemies, Human until a test gives a race: <c>StartOptions.Slots</c>). Called once, in the map's constructor.
        /// </summary>
        /// <param name="slots">The map's Slots.</param>
        /// <param name="count">How many people the lobby has room for, 1 to 24.</param>
        /// <param name="starts">The start places in code, for the first slots; none or fewer than <paramref name="count"/> leave the rest to World Editor.</param>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="count"/> is under 1 or over the game's 24 slots.</exception>
        /// <exception cref="ArgumentException">More starts than players, or the list already holds slots.</exception>
        public static void Open(this List<Slot> slots, int count, params StartLocation[] starts)
        {
            if (count < 1 || count > Player.PlayableSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(count), count, "Slots.Open takes 1 to " + Player.PlayableSlots + " players, as the game has slots for people");
            }

            if (starts.Length > count)
            {
                throw new ArgumentException("Slots.Open(" + count + ") is given " + starts.Length + " start places: give at most one for each player", nameof(starts));
            }

            if (slots.Count > 0)
            {
                throw new ArgumentException("Slots.Open(" + count + ") is called with slots already in the list: an open lobby cannot be together with fixed slots, nor opened twice", nameof(slots));
            }

            for (var i = 0; i < count; i++)
            {
                slots.Add(new Slot(i, i < starts.Length ? starts[i] : (StartLocation?)null));
            }
        }
    }
}
