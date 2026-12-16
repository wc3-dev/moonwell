using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>The transport carrying the unit (a zeppelin, a ship, a burrow), or null. Kept from the game's load event and the order the game gives a unit on every way out, so it is the same on every machine (decision 219).</summary>
        [LocalSafe]
        public Unit? Transport => transport;

        /// <summary>The units the transport carries, in the order they were loaded: a new list each time it is read. The game finds no loaded unit around a transport, so this is the way to them.</summary>
        [LocalSafe]
        public List<Unit> Cargo => cargo == null ? new List<Unit>() : new List<Unit>(cargo);

        /// <summary>How much the transport's cargo hold holds (its Cargo Capacity); 0 for a unit without one, or once the unit is gone. Setting it changes this unit's alone.</summary>
        [LocalSafe]
        public int CargoCapacity
        {
            get { return IsGone ? 0 : Runtime.World.CargoCapacity(Handle); }
            set
            {
                if (!IsGone)
                {
                    UnitPool.Refuse(this, "CargoCapacity");
                    Runtime.World.SetCargoCapacity(Handle, value);
                }
            }
        }

        /// <summary>Loads a unit into this transport: the unit is ordered to board it, and a zeppelin comes for it; OnCargoLoaded runs once it is aboard. Several in one instant all go in, one after another, and a burrow takes them too (seen 11-24). A ship stays where it is, and the unit walks to the water's edge and is taken in from there (seen 11-25). While the unit boards, its brains send it no orders, and the load the game then gives the transport counts as code's, which full control leaves alone. False when the game refuses the order, as it does for a full transport and a unit too big for the room left (seen 11-25). False, with no order given, for another player's transport, an ally's too: the game takes the order there and loads nothing (seen 11-25), and a development build reports it.</summary>
        public bool Load(Unit cargoUnit)
        {
            // The game answers true for a board on another player's transport, even an ally's with shared and advanced
            // control, and drops the order at once (game facts, 11-25, J182). Checked before the order, so no boarding mark
            // is left behind.
            if (!cargoUnit.IsGone && !IsGone && cargoUnit.Owner.Slot != Owner.Slot)
            {
                Dev.Report(Names.NameOf(this) + ".Load", Names.NameOf(cargoUnit) + " belongs to player " + cargoUnit.Owner.Slot + " and the transport to player " + Owner.Slot + ": the game loads a unit only into its own player's transport, so it was not ordered to board");
                return false;
            }

            // The game's load order on the transport takes one unit at a time, a second replacing the first, and a burrow
            // refuses it; the cargo's board order waits its turn (game facts, 11-24, J176). Marked first, as the game may give
            // the transport its load inside the call (J177, J178).
            cargoUnit.boarding = this;
            var taken = cargoUnit.OrderOn(Orders.Board, this);
            if (!taken && cargoUnit.boarding == this)
            {
                cargoUnit.boarding = null;
            }

            return taken;
        }

        /// <summary>Orders the transport to let one unit out where it is.</summary>
        public bool Unload(Unit cargoUnit)
        {
            return OrderOn("unload", cargoUnit);
        }

        /// <summary>Orders the transport to go to a place and let every unit out there.</summary>
        public bool UnloadAll(float x, float y)
        {
            return OrderAt("unloadall", x, y);
        }

        /// <summary>The transport carrying the unit, as the load and unload events left it.</summary>
        internal Unit? transport;

        /// <summary>The units the transport carries, in load order; null while it carries none yet.</summary>
        internal List<Unit>? cargo;

        /// <summary>The transport Load sent the unit to board, until it is given another order; null for none. Its brains send no orders while it still boards, and the transport's load on it counts as code's (J177, J178).</summary>
        internal Unit? boarding;

        /// <summary>Whether the unit still boards the transport Load sent it to: the mark is set, it is not aboard, and its order is still board.</summary>
        internal bool IsBoarding => boarding != null && !IsGone && transport == null && Runtime.World.CurrentOrderOf(Handle) == Inbound.BoardOrder;

        /// <summary>Whether the unit let its cargo out as it ended: the game still has it aboard until RemoveUnit returns, so the pool must not keep this unit.</summary>
        internal bool droppedCargo;
    }
}
