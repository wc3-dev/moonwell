using System.Collections.Generic;

namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>
        /// The unit a building's rally point is set on (GetUnitRallyUnit), as the game holds it now; null when the rally is on
        /// the ground or not set, when the unit it was on has gone, for a unit that is not a building, and once this unit is gone.
        /// Set it with <c>OrderOn(Orders.SetRally, target)</c>. Not for Local.For code: a unit Moonwell has not seen is taken in.
        /// </summary>
        public Unit? RallyUnit
        {
            get
            {
                if (IsGone)
                {
                    return null;
                }

                return Of(Runtime.World.RallyUnitOf(Handle));
            }
        }

        /// <summary>Gives the unit an order with no place and no target, by the game's order string ("stop", "holdposition"), and returns the game's answer. False, and no call to the game, once the unit is gone.</summary>
        public bool Order(string order)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnit(Handle, order);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order to a place, by the game's order string ("move", "attack", "smart"), and returns the game's answer. Note that in the game, "smart" to a point can return false even when the unit takes the order (a simulation returns true). False, and no call to the game, once the unit is gone.</summary>
        public bool OrderAt(string order, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnitAt(Handle, order, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order on a unit, an item or a destructable, by the game's order string ("attack", "smart"), and returns the game's answer. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool OrderOn(string order, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderUnitOn(Handle, order, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order with no place and no target, by the game's order id, for an order that has no string, and returns the game's answer. <c>Orders.NameOf</c> gives the string of an id that has one. False, and no call to the game, once the unit is gone.</summary>
        public bool Order(int orderId)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderById(Handle, orderId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order to a place, by the game's order id; as <c>Order(int)</c>. In the game, <c>Orders.Smart</c> to a point can return false even when the unit takes the order (a simulation returns true). False, and no call to the game, once the unit is gone.</summary>
        public bool OrderAt(int orderId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderByIdAt(Handle, orderId, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Gives the unit an order on a unit, an item or a destructable, by the game's order id; as <c>Order(int)</c>. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool OrderOn(int orderId, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderByIdOn(Handle, orderId, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>
        /// Gives the unit the order of its own ability <typeparamref name="T"/>, with no place and no target, and returns the game's answer: the
        /// order registered for the class (a Channel class of the map has a Base Order ID of its own, given by the build when it sets none), a
        /// class on a stock ability has its base's order, as the game ignores an Order String the class sets, and a stock ability has its own;
        /// of two abilities with the same order on one unit the one added last casts, so build one on Channel with a Base Order ID of its own.
        /// False, and no call to the game, when the unit lacks the ability or no order is known for it (a development build says which).
        /// A development build also says, once for each class, when a Channel class of the map takes a target and the call gives none (the game answers true and casts nothing). Two Channel abilities of a unit share no order, so each is ordered by its class where <c>Order("channel")</c> reached only one.
        /// </summary>
        public bool Order<T>()
            where T : Ability
        {
            var order = OrderOfOwn(ObjectTypes.IdOf<T>(), "Order");
            return order != null && Order(order);
        }

        /// <summary>Gives the unit the order of its own ability <typeparamref name="T"/> to a place, as <c>Order&lt;T&gt;()</c> does. A development build says, once for each class, when a Channel class of the map takes no target or a unit only: the game refuses a point order for it.</summary>
        public bool OrderAt<T>(float x, float y)
            where T : Ability
        {
            var order = OrderOfOwn(ObjectTypes.IdOf<T>(), "OrderAt");
            return order != null && OrderAt(order, x, y);
        }

        /// <summary>Gives the unit the order of its own ability <typeparamref name="T"/> on a unit, an item or a destructable, as <c>Order&lt;T&gt;()</c> does.</summary>
        public bool OrderOn<T>(Widget target)
            where T : Ability
        {
            var order = OrderOfOwn(ObjectTypes.IdOf<T>(), "OrderOn");
            return order != null && OrderOn(order, target);
        }

        /// <summary>The order string of an ability the unit has (a non-generic helper, shared by the three generic methods above); null once the unit is gone, when it lacks the ability or when no order is known.</summary>
        private string? OrderOfOwn(int id, string label)
        {
            if (IsGone)
            {
                return null;
            }

            if (!HasAbility(id))
            {
                return null;
            }

            var order = ObjectTypes.OrderFor(id);
            if (order == null)
            {
                Dev.Report(label, "no order is known for " + ObjectTypes.NameOfId(id) + ": the ability's base has no order string (Order String - Use/Turn On), or it is a standard ability the map's code never names as a class (Human.Abilities.StormBolt)");
            }
            else
            {
                ReportWrongKind(id, label);
            }

            return order;
        }

        /// <summary>Says, in a development build and once for each class and call, that a Channel class takes another kind of order than the call gives, and which call fits. An order the game takes is never reported (a unit or a point takes both), nor one it was not seen to refuse (an order at a place for a class that takes a unit or a point).</summary>
        [System.Diagnostics.Conditional("DEBUG")]
        private static void ReportWrongKind(int id, string label)
        {
            var shape = ObjectTypes.ShapeOf(id);
            var name = ObjectTypes.NameOfId(id);
            string? why = null;
            string? use = null;
            if (label == "OrderAt" && shape == 0)
            {
                why = "takes no target, so the game refuses an order at a place";
                use = "Order<" + name + ">()";
            }
            else if (label == "OrderAt" && shape == 1)
            {
                why = "takes a unit target, so the game refuses an order at a place";
                use = "OrderOn<" + name + ">(target)";
            }
            else if (label == "OrderOn" && shape == 0)
            {
                why = "takes no target, so the game refuses an order on a unit";
                use = "Order<" + name + ">()";
            }
            else if (label == "Order" && shape == 1)
            {
                why = "takes a unit target, so an order with none casts nothing";
                use = "OrderOn<" + name + ">(target)";
            }
            else if (label == "Order" && shape == 2)
            {
                why = "takes a point target, so an order with none casts nothing";
                use = "OrderAt<" + name + ">(x, y)";
            }
            else if (label == "Order" && shape == 3)
            {
                why = "takes a unit or a point target, so an order with none casts nothing";
                use = "OrderOn<" + name + ">(target) or OrderAt<" + name + ">(x, y)";
            }

            if (why != null && ObjectTypes.FirstWrongCall(id, label))
            {
                Dev.Report(label, name + " " + why + ": use " + use);
            }
        }

        /// <summary>Queues an order with no place and no target, by the game's order string ("stop", "holdposition"), and returns the game's answer. A queued order from code goes in front, not behind as a Shift-click does (seen 12-05): it starts at once, with its order event, and the order the unit was on comes back after it, with its event again, which runs <c>OnOrdered</c> again and counts as given by code when it was, so full control does not take it for a player's (a smart reads as smart and comes back as one, seen 12-06; an order the game read under another id than the one given would not be known, and would count as a player's); of orders queued one after another the last runs first. So to have a unit walk points 1, 2 and 3, give 3 with <c>OrderAt</c>, then <c>QueueAt</c> 2, then 1. On a unit with no order, or one holding its position, it starts as a plain order does, and holding is not taken up again. A queued stop or hold on a busy unit ends in the same instant, and the unit's order comes back. An order not queued drops the queue. False, and no call to the game, once the unit is gone and for a string the game has no id for (the game's queue calls take ids only: <c>Orders.NameOf</c> goes from an id to its string).</summary>
        public bool Queue(string order)
        {
            if (IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && Queue(orderId);
        }

        /// <summary>Queues an order to a place, in front of the unit's order, by the game's order string ("move", "attack", "smart"); as <c>Queue(string)</c>.</summary>
        public bool QueueAt(string order, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && QueueAt(orderId, x, y);
        }

        /// <summary>Queues an order on a unit, an item or a destructable, in front of the unit's order, by the game's order string ("attack", "smart"); as <c>Queue(string)</c>, and false too, with no call to the game, once the target is gone. A queued attack on a living unit drops the orders it went in front of: the unit stands after its target (seen 12-05); smart keeps them. An attack queued on a dead unit goes to its place instead, and smart on one is refused.</summary>
        public bool QueueOn(string order, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var orderId = Runtime.World.OrderIdOf(order);
            return orderId != 0 && QueueOn(orderId, target);
        }

        /// <summary>Queues an order with no place and no target, by the game's order id; as <c>Queue(string)</c>. False, and no call to the game, once the unit is gone.</summary>
        public bool Queue(int orderId)
        {
            if (IsGone)
            {
                return false;
            }

            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, false, out var dropped);
            var taken = Runtime.World.QueueById(Handle, orderId);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Queues an order to a place, by the game's order id; as <c>Queue(string)</c>. False, and no call to the game, once the unit is gone.</summary>
        public bool QueueAt(int orderId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, false, out var dropped);
            var taken = Runtime.World.QueueByIdAt(Handle, orderId, x, y);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Queues an order on a unit, an item or a destructable, by the game's order id; as <c>QueueOn(string, Widget)</c>. False, and no call to the game, once the unit or the target is gone.</summary>
        public bool QueueOn(int orderId, Widget target)
        {
            if (IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            var aimed = target as Unit;
            var level = Inbound.QueueLevel;
            var coming = BeginQueue(orderId, orderId == AttackOrderId && aimed != null && aimed != this && aimed.IsAlive, out var dropped);
            var taken = Runtime.World.QueueByIdOn(Handle, orderId, handle);
            EndQueue(level, coming, dropped, taken);
            return taken;
        }

        /// <summary>Attack, the game's order id.</summary>
        private const int AttackOrderId = 851983;

        /// <summary>Stop, the game's order id.</summary>
        private const int StopOrderId = 851972;

        /// <summary>Hold position, the game's order id.</summary>
        private const int HoldOrderId = 851993;

        /// <summary>How many orders the unit keeps to know them coming back; the oldest go when more are queued.</summary>
        private const int MaxReturning = 16;

        /// <summary>The orders code queued others in front of, newest last: the one on top is the first the game gives back. Null for none.</summary>
        internal List<ReturningOrder>? returning;

        /// <summary>Whether the last order heard, one that is not instant, was given by code: what the order the unit is on counts as should a queued one go in front of it.</summary>
        internal bool LastHeardFromCode;

        /// <summary>Opens a queue call: the order its event comes inside is from code, and not a plain one, which drops the game's queue. Returns the order the unit is on, to push once the game took the queued one; null for none, for an unknown one, for a queued stop or hold, which end in the same instant, and for an attack on a live unit, which drops the queue: the stack is set aside in <c>dropped</c> for EndQueue, so that a refused one keeps it.</summary>
        private ReturningOrder? BeginQueue(int orderId, bool dropsQueue, out List<ReturningOrder>? dropped)
        {
            dropped = null;
            var now = Runtime.World.CurrentOrderOf(Handle);
            ReturningOrder? coming = null;
            if (dropsQueue)
            {
                dropped = returning;
                returning = null;
            }
            else if (now != 0 && orderId != StopOrderId && orderId != HoldOrderId)
            {
                coming = Remember(now);
            }

            Inbound.CodeOrders++;
            Inbound.QueueLevel = Inbound.CodeOrders;
            return coming;
        }

        /// <summary>Closes a queue call: when the game took the order, the one the unit was on is the first to come back. The stack holds sixteen at most; a unit with more drops its oldest, whose return then counts as it did before.</summary>
        private void EndQueue(int level, ReturningOrder? coming, List<ReturningOrder>? dropped, bool taken)
        {
            Inbound.CodeOrders--;
            Inbound.QueueLevel = level;
            if (!taken && dropped != null)
            {
                returning = dropped;
            }

            if (!taken || coming == null)
            {
                return;
            }

            var list = returning;
            if (list == null)
            {
                list = new List<ReturningOrder>();
                returning = list;
            }

            if (list.Count >= MaxReturning)
            {
                list.RemoveAt(0);
            }

            list.Add(coming);
        }

        /// <summary>What the unit is on, from the last order heard, for the order id the game reads; null when that is not known (the last order kept is not that one: a stop, a toggle).</summary>
        private ReturningOrder? Remember(int currentId)
        {
            if (buildType != 0 && currentId == buildType)
            {
                return new ReturningOrder(currentId, OrderKind.Place, buildX, buildY, null, true, true);
            }

            var last = LastOrder;
            if (last == null || last.Id != currentId)
            {
                return null;
            }

            return new ReturningOrder(last.Id, last.Kind, last.X, last.Y, last.TargetHandle, LastHeardFromCode, false);
        }

        /// <summary>Drops the orders the unit is expected to be given back: a plain order, a clearing of orders or an order not foreseen ends the game's queue.</summary>
        internal void ClearReturning()
        {
            returning = null;
        }

        /// <summary>
        /// An order event not inside a call of Moonwell's: when it is the order on top of the stack coming back, the stack gives it up and
        /// the answer is whether that order was from code, and a Build is tracked again; any other event, a player's new order or one not
        /// foreseen, clears the stack and is not from code.
        /// </summary>
        internal bool TakeReturning(int id, OrderKind kind, float x, float y, widget? target)
        {
            var list = returning;
            if (list == null || list.Count == 0)
            {
                return false;
            }

            var top = list[list.Count - 1];
            if (!top.Matches(id, kind, x, y, target))
            {
                returning = null;
                return false;
            }

            list.RemoveAt(list.Count - 1);
            if (top.Build)
            {
                buildType = top.Id;
                buildX = top.X;
                buildY = top.Y;
            }

            return top.FromCode;
        }

        /// <summary>Clears the unit's orders (BlzUnitClearOrders), with no order event: with <c>queuedOnly</c>, those waiting behind the one it carries out, which carries on; without, the one it carries out too. Nothing, and no call to the game, once the unit is gone.</summary>
        public void ClearOrders(bool queuedOnly = false)
        {
            if (IsGone)
            {
                return;
            }

            returning = null;
            Inbound.CodeOrders++;
            Runtime.World.ClearOrders(Handle, queuedOnly);
            Inbound.CodeOrders--;
        }

        /// <summary>
        /// The unit's last order worth giving again, by a player or by code: a move, an attack, a right-click, a
        /// patrol, holding position, attacking the ground or a spell, not a stop, a toggle, an item's slot or the
        /// game's own orders. The two before it are its <c>Previous</c>; an order that repeats the last one (a Reissue,
        /// the same click again) takes its place. Null until the unit has had one while Moonwell listens for orders,
        /// which it does in a map whose code reads LastOrder or Reissue, or writes an order reaction, and always in a simulation.
        /// </summary>
        [LocalSafe]
        public Order? LastOrder { get; internal set; }

        /// <summary>What the game reads for a patrol under way (seen 11-03), a number with no name.</summary>
        private const int PatrolUnderWay = 851991;

        /// <summary>The game's string of the order the unit carries out now, as the game says (GetUnitCurrentOrder); "" when it is idle or gone, "patrol" for a patrol under way, which the game reads as a number with no name, and the building's four-character id while a worker goes to lay one down (<c>"hhou"</c> for a Farm), which the game reads as the type's id with no name. Compare it with the constants: <c>unit.CurrentOrder == Orders.Move</c>.</summary>
        [LocalSafe]
        public string CurrentOrder
        {
            get
            {
                if (IsGone)
                {
                    return "";
                }

                var id = Runtime.World.CurrentOrderOf(Handle);
                if (id == PatrolUnderWay)
                {
                    return Orders.Patrol;
                }

                return id == 0 ? "" : Orders.NameOf(id);
            }
        }

        /// <summary>The raw order id the unit carries out now (GetUnitCurrentOrder); 0 when idle or gone.</summary>
        [LocalSafe]
        public int CurrentOrderId => IsGone ? 0 : Runtime.World.CurrentOrderOf(Handle);

        /// <summary>Gives the last order again, as after a knockback or a stop of the map's own, and returns the game's answer. False, and no order, for a unit with none, a dead or removed unit, a target that is dead or gone, and a spell already cast.</summary>
        public bool Reissue()
        {
            var last = LastOrder;
            if (last == null || last.Done || last.Name == "" || !IsAlive)
            {
                return false;
            }

            switch (last.Kind)
            {
                case OrderKind.Place:
                    return OrderAt(last.Name, last.X, last.Y);
                case OrderKind.Target:
                    return last.Target != null && Stands(last.Target) && OrderOn(last.Name, last.Target);
                default:
                    return Order(last.Name);
            }
        }

        /// <summary>Whether an order's target is still there to be given the order again.</summary>
        internal static bool Stands(Widget target)
        {
            var unit = target as Unit;
            if (unit != null)
            {
                return unit.IsAlive;
            }

            var destructable = target as Destructable;
            if (destructable != null)
            {
                return destructable.IsAlive;
            }

            return !target.IsGone;
        }

        /// <summary>Whether the game's stunned order came while the unit carried out an order, so that the unit's next order may be the one a stun's end gives back.</summary>
        internal bool StunnedOrderCame;

        /// <summary>How many of the unit's orders ran their reactions: a count that changes inside an order's reactions means a reaction gave the unit another.</summary>
        internal int OrdersHeard;

        /// <summary>The id of the unit's last order that ran its reactions.</summary>
        internal int LastHeardId;

        /// <summary>The order the unit carries out, to give back when one is refused: the last order kept, until a stop, a build or another order not worth giving again replaced it; instant orders leave it.</summary>
        internal Order? Carried;

        /// <summary>Orders the unit to stop. Does nothing once the unit is gone.</summary>
        public void Stop()
        {
            Order("stop");
        }
    }
}
