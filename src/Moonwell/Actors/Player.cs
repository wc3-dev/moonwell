using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>A player slot of the map: an actor that holds the components of one player, with one object per slot.</summary>
    public sealed partial class Player : Actor
    {
        /// <summary>The number of player slots, the game's bj_MAX_PLAYER_SLOTS.</summary>
        public const int MaxSlots = 28;

        /// <summary>The number of slots a person or a computer can play in, the game's bj_MAX_PLAYERS.</summary>
        public const int PlayableSlots = 24;

        /// <summary>No limit: what MaxAllowed reads for a unit class without one, and what SetMaxAllowed takes to lift one.</summary>
        public const int NoLimit = int.MaxValue;

        /// <summary>The player object of each slot, made when the slot is first asked for; null until then. The array is made on first use, so that the class has no static initializer (see Unit.UnitHooks).</summary>
        [InStep("a player object made first inside Local.For has nothing of the map's yet: components and reactions are added outside a block, which makes it on every machine, so where Existing finds it on one machine only its reactions run none")]
        private static Player?[]? bySlot;

        /// <summary>Makes the object of a slot, with the game's player for it.</summary>
        private Player(int slot, player handle)
        {
            Slot = slot;
            Handle = handle;
            StartName = Runtime.World.NameOf(handle);
        }

        /// <summary>The units the game's events say the player has selected, in the order selected, and each one's owner then; a unit the game dropped with no event stays until a read or an event outside Local.For finds it gone.</summary>
        private readonly List<Unit> selection = new List<Unit>();

        /// <summary>The owner of each unit in selection when it was selected, in the same order.</summary>
        private readonly List<Player> selectedOwners = new List<Player>();

        /// <summary>The selection OnSelectionChanged last ran with, in order.</summary>
        private readonly List<Unit> reportedSelection = new List<Unit>();

        /// <summary>The player's name when the player object was made, at the start, which a save is tied to, as the map may rename the player.</summary>
        internal string StartName { get; }

        /// <summary>The slot of the player.</summary>
        [LocalSafe]
        public int Slot { get; }

        /// <summary>The game's player in this slot.</summary>
        [LocalSafe]
        public player Handle { get; }

        /// <summary>The player object of a slot; made on first ask.</summary>
        [LocalSafe]
        public static Player Get(int slot)
        {
            if (bySlot == null)
            {
                bySlot = new Player?[MaxSlots];
            }

            var existing = bySlot[slot];
            if (existing != null)
            {
                return existing;
            }

            var made = new Player(slot, Runtime.World.PlayerAt(slot));
            bySlot[slot] = made;
            return made;
        }

        /// <summary>The x of the player's start location.</summary>
        [LocalSafe]
        public float StartX => Runtime.World.StartXOf(Handle);

        /// <summary>The y of the player's start location.</summary>
        [LocalSafe]
        public float StartY => Runtime.World.StartYOf(Handle);

        /// <summary>The player object of a game player; null for null.</summary>
        [LocalSafe]
        public static Player? Of(player? handle)
        {
            if (handle == null)
            {
                return null;
            }

            return Get(Runtime.World.SlotOf(handle));
        }

        /// <summary>The player object of a slot when one has been made; null otherwise.</summary>
        internal static Player? Existing(int slot)
        {
            if (slot < 0 || slot >= MaxSlots || bySlot == null)
            {
                return null;
            }

            return bySlot[slot];
        }

        /// <summary>The player's living units, read from the game into a new list at each read (GroupEnumUnitsOfPlayer), in the game's order: hidden ones too (a unit inside a transport), dead ones and Moonwell's dummies and helper units left out. A unit Moonwell has not met yet is taken in by the read, so it is not for Local.For code.</summary>
        public List<Unit> Units
        {
            get
            {
                var handles = Runtime.World.UnitsOf(Handle);
                var found = new List<Unit>(handles.Count);
                for (var i = 0; i < handles.Count; i++)
                {
                    var handle = handles[i];
                    if (!Runtime.World.IsAlive(handle))
                    {
                        continue;
                    }

                    var unit = Unit.Of(handle);
                    if (unit != null && !unit.IsGone)
                    {
                        found.Add(unit);
                    }
                }

                return found;
            }
        }

        /// <summary>Whether the player sees a unit now, so that the player's units may target it (IsUnitVisible): neither fog, black mask nor invisibility hides it from the player. False for a unit the game has removed. In a simulation, true unless the case hides it.</summary>
        [LocalSafe]
        public bool Sees(Unit unit)
        {
            return !unit.IsGone && Runtime.World.Sees(Handle, unit.Handle);
        }

        /// <summary>
        /// The units the player has selected, in the order selected, as the game's selection events told every machine: the
        /// same on every machine, so it is read anywhere, Local.For included (decision 203). It follows the events, so a click
        /// or a Select shows a moment later (0.1 to 0.2 s in single player, the network's delay online). It leaves out a unit
        /// the game drops with no event: one that died, is gone, is hidden, has Locust, or changed hands to a player who does not
        /// share control with this one (seen 11-06). A unit hidden and shown again before a read stays in it, though the game
        /// dropped it. A new list at each read.
        /// </summary>
        [LocalSafe]
        public List<Unit> Selection
        {
            get
            {
                var units = new List<Unit>();
                for (var i = 0; i < selection.Count; i++)
                {
                    if (StillSelected(i))
                    {
                        units.Add(selection[i]);
                    }
                    else if (Local.Depth == 0)
                    {
                        selection.RemoveAt(i);
                        selectedOwners.RemoveAt(i);
                        i--;
                    }
                }

                return units;
            }
        }

        /// <summary>Whether Selection differs from the one OnSelectionChanged last ran with, units or order; it is kept as the last one when it does.</summary>
        internal bool SelectionMoved()
        {
            var now = Selection;
            var same = now.Count == reportedSelection.Count;
            for (var i = 0; same && i < now.Count; i++)
            {
                same = now[i] == reportedSelection[i];
            }

            if (!same)
            {
                reportedSelection.Clear();
                reportedSelection.AddRange(now);
            }

            return !same;
        }

        /// <summary>Selects only this unit for the player, as a click does: the player's machine clears its selection and selects the unit, and the game's events then reach every machine, with OnDeselected and OnSelected, a moment later. Does nothing for a unit that is gone, dead, hidden or has Locust (seen 11-06), and the player's selection stays as it was. A change to the game: not for Local.For.</summary>
        public void Select(Unit unit)
        {
            if (unit.InGame() && Selectable(unit))
            {
                Runtime.World.ClearSelectionFor(Handle);
                Runtime.World.SelectFor(Handle, unit.Handle, true);
            }
        }

        /// <summary>Whether the game would select the unit: it is alive, shown and has no Locust. Select checks it first so the selection is not cleared for a unit that is then not selected.</summary>
        private static bool Selectable(Unit unit)
        {
            return unit.IsAlive && !Runtime.World.IsHidden(unit.Handle) && !unit.HasAbility(LocustId);
        }

        /// <summary>Adds a unit to the player's selection, as a Shift-click does; one already selected is selected again, with its OnSelected (seen 11-06). As Select otherwise.</summary>
        public void AddToSelection(Unit unit)
        {
            if (unit.InGame())
            {
                Runtime.World.SelectFor(Handle, unit.Handle, true);
            }
        }

        /// <summary>Takes a unit out of the player's selection, with its OnDeselected a moment later; one not selected runs nothing. As Select otherwise.</summary>
        public void Deselect(Unit unit)
        {
            if (unit.InGame())
            {
                Runtime.World.SelectFor(Handle, unit.Handle, false);
            }
        }

        /// <summary>Clears the player's selection, with OnDeselected for each unit a moment later. A change to the game: not for Local.For.</summary>
        public void ClearSelection()
        {
            Runtime.World.ClearSelectionFor(Handle);
        }

        /// <summary>A selection event reached this machine: the unit joins the selection at the end, or keeps its place with its owner now, or leaves it; then the units the game dropped are let go.</summary>
        internal void Selected(Unit unit, bool selected)
        {
            var at = selection.IndexOf(unit);
            if (selected && at < 0)
            {
                selection.Add(unit);
                selectedOwners.Add(unit.Owner);
            }
            else if (selected)
            {
                selectedOwners[at] = unit.Owner;
            }
            else if (at >= 0)
            {
                selection.RemoveAt(at);
                selectedOwners.RemoveAt(at);
            }

            for (var i = selection.Count - 1; i >= 0; i--)
            {
                if (!StillSelected(i))
                {
                    selection.RemoveAt(i);
                    selectedOwners.RemoveAt(i);
                }
            }
        }

        /// <summary>Whether the unit at an index of the selection is still selected: the game drops one that dies, is removed, hidden, given Locust or given to a player who shares no control with this one, and fires no event (seen 11-06).</summary>
        private bool StillSelected(int index)
        {
            var unit = selection[index];
            if (!unit.IsAlive || Runtime.World.IsHidden(unit.Handle) || unit.HasAbility(LocustId))
            {
                return false;
            }

            var owner = unit.Owner;
            return owner == selectedOwners[index] || owner == this || (owner.AllianceWith(this) & Alliance.SharedControl) != 0;
        }

        /// <summary>Locust, Aloc, which makes a unit unselectable.</summary>
        private const int LocustId = 0x416C6F63;

        /// <summary>Adds a flat amount to a stat while a scope holds it (decision 221), and returns the modifier, whose End takes it off sooner: Modify(Stat.GoldBonus, 5, heldBy: this). A holder that has ended adds nothing, reported in development builds. A group names what it stacks with: modifiers of one group on one stat of this player stack by the stacking rule (with a group and no rule, Strongest: only the one farthest from no change counts, and when it ends the next does; Refresh: a new one ends the older ones; PerSource: as Refresh among those with the same source; Separate: all add up), and with no group all add up. A rule with no group is reported in development builds and ignored.</summary>
        public Modifier Modify(Stat stat, float amount, Scope heldBy, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, amount, 0.0f, 1.0f, 0.0f, heldBy, group, stacking, source, "Player.Modify");

        /// <summary>Adds percents, multipliers and a late flat amount to a stat while a scope holds it (decision 385), and returns the modifier: Modify(Stat.GoldBonus, percent: 20, heldBy: this). The stages are (base + flat) * (1 + the percents added up / 100) * each multiplier + the late flats added up, held to the stat's least and most. Group, stacking and source are as for the flat Modify.</summary>
        public Modifier Modify(Stat stat, Scope heldBy, float percent = 0.0f, float times = 1.0f, float late = 0.0f, object? group = null, Stacking? stacking = null, Unit? source = null) => Stats.Add(stat, 0.0f, percent, times, late, heldBy, group, stacking, source, "Player.Modify");

        /// <summary>A stat's value now, by the four stages and held to the stat's limits. A player takes the map's own stats only: a game stat is refused, in every build. Reading makes nothing: a player that never had a stat set keeps no sheet of them and nothing is made for the read, so it may be done inside Local.For.</summary>
        [LocalSafe]
        public float Get(Stat stat) => stats != null ? stats.Get(stat) : StatSheet.BareGet(this, stat);

        /// <summary>A stat's base, with what its From and Formula give: the player's own (SetBase), else the stat's own base. A game stat is 0: a player takes the map's own stats only.</summary>
        [LocalSafe]
        public float GetBase(Stat stat) => stats != null ? stats.GetBase(stat) : StatSheet.BareGetBase(this, stat);

        /// <summary>The total less the base: what the modifiers add, as a card's "bonus armor". A game stat's is Moonwell's part.</summary>
        [LocalSafe]
        public float GetBonus(Stat stat) => stats != null ? stats.Get(stat) - stats.GetBase(stat) : StatSheet.BareGet(this, stat) - StatSheet.BareGetBase(this, stat);

        /// <summary>Sets the base of a map's own stat on this player, which the modifiers then work on. A game stat is refused and reported, in every build.</summary>
        public void SetBase(Stat stat, float value) => Stats.SetBase(stat, value, "Player.SetBase");

        /// <summary>Adds an amount to the base: a set of the base plus the amount, for a tome or a level. A game stat is refused and reported, in every build.</summary>
        public void AddBase(Stat stat, float amount) => Stats.AddBase(stat, amount, "Player.AddBase");

        /// <summary>The modifiers on a stat, a copy in the order they were made, so a loop may end them. Those a stacking rule leaves out are in it; Counts says which.</summary>
        [LocalSafe]
        public IReadOnlyList<Modifier> Modifiers(Stat stat) => stats != null ? stats.Modifiers(stat) : StatSheet.NoModifiers;

        internal StatSheet? stats;

        internal StatSheet Stats => stats ??= new StatSheet(this);

        /// <summary>Adds a component to the player, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null) where T : PlayerComponent => AddComponent(component, heldBy);

        /// <summary>
        /// Casts a spell of a registered class at a unit, item or destructable for this player, with no unit of its own: a hidden
        /// dummy of this player's casts it, standing at the target, as a unit's CastOn&lt;T&gt; does. The game gives this player the
        /// bounty and experience; Moonwell names no unit as the spell's buff's or hit's source, nor as the killer (decision 172).
        /// </summary>
        public bool CastOn<T>(Widget target, Scope scope, int level = 1)
            where T : Ability => CastOn(ObjectTypes.IdOf<T>(), target, scope, level);

        /// <summary>Casts a spell by its ability id at a unit, item or destructable for this player, as CastOn&lt;T&gt; does.</summary>
        public bool CastOn(int abilityId, Widget target, Scope scope, int level = 1)
        {
            return Dummies.Cast(null, this, abilityId, target, 0.0f, 0.0f, scope, level);
        }

        /// <summary>Casts a spell of a registered class at a place for this player, through a hidden dummy of this player's standing at the place, as CastOn&lt;T&gt; does.</summary>
        public bool CastAt<T>(float x, float y, Scope scope, int level = 1)
            where T : Ability => CastAt(ObjectTypes.IdOf<T>(), x, y, scope, level);

        /// <summary>Casts a spell by its ability id at a place for this player, as CastAt&lt;T&gt; does.</summary>
        public bool CastAt(int abilityId, float x, float y, Scope scope, int level = 1)
        {
            return Dummies.Cast(null, this, abilityId, null, x, y, scope, level);
        }

        /// <summary>Forgets every player object; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            bySlot = null;
            KeepRunning = false;
        }
    }
}
