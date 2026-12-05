using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The fake world's order queues: the orders added after a unit's current one (BlzQueue...OrderById), the clearing of a
    /// unit's orders (BlzUnitClearOrders), and the play's start of the next queued order when a unit goes idle.
    /// </summary>
    public sealed partial class FakeWorld
    {
        /// <summary>An order waiting in a unit's queue: its id, kind, place and target as it was given.</summary>
        private sealed class QueuedOrder
        {
            internal int Id;
            internal OrderKind Kind;
            internal float X;
            internal float Y;
            internal widget? Target;
        }

        /// <summary>The orders each unit has queued after the one it carries out, in the order they start; none until one is queued.</summary>
        private readonly Dictionary<unit, List<QueuedOrder>> queues = new Dictionary<unit, List<QueuedOrder>>();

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
            return Enqueue(unit, id, OrderKind.Target, 0f, 0f, target);
        }

        /// <summary>
        /// Adds an order to the unit's queue, when OrderAnswer is true. A unit with no current order (0, which an idle unit and one
        /// holding its position read) and no queue starts it at once, as an order not queued would, event included; any other waits
        /// until the play finishes the unit's orders before it, or is dropped by an order given without queuing and by ClearOrders.
        /// </summary>
        private bool Enqueue(unit unit, int id, OrderKind kind, float x, float y, widget? target)
        {
            if (!OrderAnswer)
            {
                return false;
            }

            if (CurrentOrderOf(unit) == 0 && !(queues.TryGetValue(unit, out var waiting) && waiting.Count > 0))
            {
                StartOrder(unit, id, kind, x, y, target as unit, target as item);
                return true;
            }

            if (!queues.TryGetValue(unit, out var list))
            {
                list = new List<QueuedOrder>();
                queues[unit] = list;
            }

            var entry = new QueuedOrder();
            entry.Id = id;
            entry.Kind = kind;
            entry.X = x;
            entry.Y = y;
            entry.Target = target;
            list.Add(entry);
            return true;
        }

        /// <summary>
        /// Starts the next order of a played unit's queue once the unit has none (the play just finished it): the order starts as a
        /// fresh one, its event telling the orders still queued after it. A queued order on a unit that has died or gone by then is
        /// skipped. A unit with no order has no queue unless the play just ended its order, as an order not queued drops the queue.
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
                if (aimed != null && Gone(aimed))
                {
                    continue;
                }

                if (list.Count == 0)
                {
                    queues.Remove(made);
                }

                StartOrder(made, next.Id, next.Kind, next.X, next.Y, aimed, next.Target as item);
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
        /// The orders a unit has queued after the one it carries out, in the order they start, as Moonwell's Order objects: kind,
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
