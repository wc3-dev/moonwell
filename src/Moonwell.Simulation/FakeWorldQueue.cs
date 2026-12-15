using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The fake world's order queues: queued orders (BlzQueue...OrderById), which the game puts in front of a unit's current
    /// one, the clearing of a unit's orders (BlzUnitClearOrders), and the return of the order behind when a unit goes idle.
    /// </summary>
    public sealed partial class FakeWorld
    {
        private const int AttackId = 851983;
        private const int SmartId = 851971;
        private const int StopId = 851972;
        private const int HoldId = 851993;

        /// <summary>An order a unit carries out or has waiting: its id, kind, place and target as it was given.</summary>
        private sealed class QueuedOrder
        {
            internal int Id;
            internal OrderKind Kind;
            internal float X;
            internal float Y;
            internal widget? Target;
        }

        /// <summary>The orders each unit has waiting behind the one it carries out, in the order they come back; none until one is queued.</summary>
        private readonly Dictionary<unit, List<QueuedOrder>> queues = new Dictionary<unit, List<QueuedOrder>>();

        /// <summary>The order each unit was last started on, which a queued order puts behind itself.</summary>
        private readonly Dictionary<unit, QueuedOrder> carried = new Dictionary<unit, QueuedOrder>();

        private static QueuedOrder OrderOf(int id, OrderKind kind, float x, float y, widget? target)
        {
            var order = new QueuedOrder();
            order.Id = id;
            order.Kind = kind;
            order.X = x;
            order.Y = y;
            order.Target = target;
            return order;
        }

        /// <summary>How a queued order reads in Orders: the order's name, its number when the fake knows no name, or a type's four characters.</summary>
        private string QueueName(int id)
        {
            if (id >= FirstTypeId)
            {
                return Names.IdText(id);
            }

            var name = GameOrders.NameOf(id);
            return name.Length == 0 ? id.ToString() : name;
        }

        /// <summary>Records a queued order by its id as "queue immediate" and the order's name or number, and gives the answer set in OrderAnswer; see Enqueue.</summary>
        public bool QueueById(unit unit, int id)
        {
            NoteGone(unit);
            Orders.Add("queue immediate " + QueueName(id));
            if (id >= FirstTypeId)
            {
                // A type's id trains it at a building and leaves the building on the order it had, as OrderById does; nothing is queued here.
                return OrderAnswer && TrainOrdered(unit, id);
            }

            return Enqueue(unit, id, OrderKind.None, 0f, 0f, null);
        }

        /// <summary>Records a queued order by its id to a place as "queue point" and the order's name or number, its x and y in OrderPoints, and gives the answer set in OrderAnswer; see Enqueue.</summary>
        public bool QueueByIdAt(unit unit, int id, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("queue point " + QueueName(id));
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            return Enqueue(unit, id, OrderKind.Place, x, y, null);
        }

        /// <summary>Records a queued order by its id on a widget as "queue target" and the order's name or number, the widget in OrderTargets, and gives the answer set in OrderAnswer; see Enqueue.</summary>
        public bool QueueByIdOn(unit unit, int id, widget target)
        {
            NoteGone(unit);
            Orders.Add("queue target " + QueueName(id));
            OrderTargets.Add(target);
            var aimed = target as unit;
            if (aimed != null && (aimed == unit || dead.Contains(aimed)))
            {
                // The game makes an attack on a dead unit or on the unit itself an attack-move to that place, and refuses smart on a dead one.
                if (id == AttackId)
                {
                    return Enqueue(unit, id, OrderKind.Place, XOf(aimed), YOf(aimed), null);
                }

                if (id == SmartId && aimed != unit)
                {
                    return false;
                }
            }

            return Enqueue(unit, id, OrderKind.Target, 0f, 0f, target);
        }

        /// <summary>
        /// Whether the game refuses a queued order (seen 12-05 and 12-06): the order id 0, any order to a paused or dead unit, and a
        /// spell's order to a unit without the ability, with its cooldown running or short of its mana, which the fake knows for a
        /// unit it plays only.
        /// shortcut: a move queued on a building is taken, though the game refuses it; revisit when the fake knows immobile units.
        /// </summary>
        private bool Refuses(unit unit, int id)
        {
            return id == 0 || PausedUnits.Contains(unit) || dead.Contains(unit)
                || (IsSpell(id) && played.ContainsKey(unit) && PlayId(unit, id) <= 0);
        }

        /// <summary>
        /// Takes a queued order, when OrderAnswer is true and the game would not refuse it (Refuses), as the game does from code (seen 12-05): it starts at once, with its
        /// event, and the order the unit was on goes behind it, in front of those already waiting. A unit with no current order
        /// (0, which an idle unit and one holding its position read) just starts it. A queued attack on a unit drops the orders
        /// it would put behind; a queued stop or hold ends in the same instant, so the order behind comes back at once.
        /// </summary>
        private bool Enqueue(unit unit, int id, OrderKind kind, float x, float y, widget? target)
        {
            if (!OrderAnswer || Refuses(unit, id))
            {
                return false;
            }

            var current = CurrentOrderOf(unit);
            if (id == AttackId && kind == OrderKind.Target && target is unit)
            {
                queues.Remove(unit);
            }
            else if (current != 0)
            {
                if (!queues.TryGetValue(unit, out var list))
                {
                    list = new List<QueuedOrder>();
                    queues[unit] = list;
                }

                list.Insert(0, carried.TryGetValue(unit, out var known) && known.Id == current ? known : OrderOf(current, OrderKind.None, 0f, 0f, null));
            }

            StartOrder(unit, id, kind, x, y, target as unit, target as item, target as destructable);
            if (id == StopId || id == HoldId)
            {
                StartNextQueued(unit);
            }

            return true;
        }

        /// <summary>
        /// Starts the order behind once a played unit has none (the play just finished its order): it starts as a fresh one, its
        /// event telling the orders still waiting. An attack on a unit that has died or gone by then becomes an attack-move to its
        /// place; any other order on one is skipped. A unit with no order has nothing waiting unless the play just ended its
        /// order, as an order not queued drops the queue.
        /// </summary>
        private void StartNextQueued(unit made)
        {
            if (!queues.TryGetValue(made, out var list) || CurrentOrderOf(made) != 0)
            {
                return;
            }

            while (list.Count > 0)
            {
                var next = list[0];
                list.RemoveAt(0);
                var aimed = next.Target as unit;
                if (aimed != null && (Gone(aimed) || dead.Contains(aimed)))
                {
                    if (next.Id != AttackId)
                    {
                        continue;
                    }

                    next = OrderOf(next.Id, OrderKind.Place, XOf(aimed), YOf(aimed), null);
                    aimed = null;
                }

                if (list.Count == 0)
                {
                    queues.Remove(made);
                }

                StartOrder(made, next.Id, next.Kind, next.X, next.Y, aimed, next.Target as item, next.Target as destructable);
                return;
            }

            queues.Remove(made);
        }

        /// <summary>Records a clearing of a unit's orders as "clear queued" or "clear", empties its queue, and with queuedOnly false makes the unit's current order 0, ending a walk, a chase or a held position, with no order event.</summary>
        public void ClearOrders(unit unit, bool queuedOnly)
        {
            NoteGone(unit);
            Orders.Add(queuedOnly ? "clear queued" : "clear");
            queues.Remove(unit);
            if (queuedOnly)
            {
                return;
            }

            currentOrders[unit] = 0;
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.Walking = false;
                unitPlay.Target = null;
                unitPlay.HasPoint = false;
                unitPlay.Holding = false;
                unitPlay.Cast = 0;
            }
        }

        /// <summary>
        /// The orders a unit has waiting behind the one it carries out, in the order they come back, as Moonwell's Order objects: kind,
        /// id, name, the place of a place order, the target of a target order. A target order's place is its target's now, and
        /// that of one with neither the unit's now; IsQueued is whether more orders wait after it. Empty for a unit with none, and
        /// for one Moonwell does not know.
        /// </summary>
        public Order[] QueueOf(unit unit)
        {
            var owner = Unit.Of(unit);
            if (owner == null || !queues.TryGetValue(unit, out var list))
            {
                return new Order[0];
            }

            var orders = new Order[list.Count];
            for (var i = 0; i < list.Count; i++)
            {
                var entry = list[i];
                var x = entry.X;
                var y = entry.Y;
                Widget? target = null;
                if (entry.Kind == OrderKind.None)
                {
                    x = XOf(unit);
                    y = YOf(unit);
                }
                else if (entry.Kind == OrderKind.Target)
                {
                    var aimedUnit = entry.Target as unit;
                    var aimedItem = entry.Target as item;
                    var aimedDestructable = entry.Target as destructable;
                    if (aimedUnit != null)
                    {
                        target = Unit.Of(aimedUnit);
                        x = XOf(aimedUnit);
                        y = YOf(aimedUnit);
                    }
                    else if (aimedItem != null)
                    {
                        target = Item.Of(aimedItem);
                        x = ItemX(aimedItem);
                        y = ItemY(aimedItem);
                    }
                    else if (aimedDestructable != null)
                    {
                        target = Destructable.Of(aimedDestructable);
                        x = DestructableX(aimedDestructable);
                        y = DestructableY(aimedDestructable);
                    }
                }

                var name = GameOrders.NameOf(entry.Id);
                if (name.Length == 0 && entry.Id >= FirstTypeId)
                {
                    name = Names.IdText(entry.Id);
                }

                orders[i] = new Order(owner, entry.Id, name, entry.Kind, x, y, target, i < list.Count - 1);
            }

            return orders;
        }
    }
}
