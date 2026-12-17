using System;

namespace Moonwell
{
    /// <summary>The order events: the reactions to a unit's order.</summary>
    internal static partial class Inbound
    {
        /// <summary>The stunned order, the game's own, given while a unit is stunned or paused.</summary>
        private const int StunnedOrder = 851973;

        /// <summary>Undefend, which the game gives when a player ends a unit's Defend, and also before a death, in a removal and to a unit paused, given away or loaded to a transport (game facts): a unit that stays, alive and not paused, hears it as an order.</summary>
        private const int UndefendOrder = 852056;

        /// <summary>Board, a unit's order to go into a transport, which Load gives the cargo.</summary>
        internal const int BoardOrder = 852043;

        /// <summary>Load, a transport's order to take a unit in, which the game gives the transport after a cargo's board.</summary>
        private const int LoadOrder = 852046;

        /// <summary>Repair, which the game gives a human's builder on the building it just laid down, outside the call that gave the build (seen 11-28 and 11-29).</summary>
        internal const int RepairOrder = 852024;

        /// <summary>Order reactions nested deeper than this are reported and run nothing.</summary>
        private const int MaxOrderDepth = 16;

        /// <summary>How deep order reactions are nested now: an order given inside an order reaction runs its own inside.</summary>
        private static int orderDepth;

        /// <summary>How many of Moonwell's calls that give a unit an order event are open now (its Order, OrderAt and OrderOn, Teleport, Give to a slot, a change of owner): an order whose event comes inside one is from code. A count, so a nested call can't reset it.</summary>
        internal static int CodeOrders;

        /// <summary>The value of CodeOrders inside the innermost open queue call (Queue, QueueAt, QueueOn), which an order given inside it, by a reaction, is deeper than. An order event with CodeOrders equal to it is the queued order's own, and leaves the orders the unit is expected to be given back as they are; any other order from code drops the game's queue.</summary>
        internal static int QueueLevel;

        /// <summary>The last orders a unit keeps: the newest and the two before it.</summary>
        private const int KeptOrders = 3;

        /// <summary>The spells' toggles, autocasts and reverts, which are not worth giving again and change nothing a unit does: Wurst's LastOrder list, and those the probe's names add.</summary>
        private static readonly int[] Toggles =
        {
            852055, 852056, 852064, 852065, 852067, 852068, 852076, 852077, 852090, 852091, 852100, 852102, 852103, 852107,
            852108, 852129, 852130, 852133, 852134, 852136, 852137, 852150, 852151, 852158, 852159, 852162, 852163, 852174,
            852175, 852177, 852178, 852191, 852192, 852198, 852199, 852203, 852204, 852212, 852213, 852244, 852245, 852249,
            852250, 852255, 852256, 852458, 852459, 852478, 852479, 852484, 852485, 852515, 852516, 852522, 852523, 852540,
            852541, 852543, 852544, 852546, 852547, 852549, 852550, 852552, 852553, 852562, 852563, 852571, 852578, 852579,
            852589, 852590, 852602, 852603, 852671, 852672,

            // Not in Wurst's list, from the probe's names (11-03): militia, town bell, un-morphs, stand down, mana flare.
            852072, 852073, 852082, 852083, 852087, 852113, 852139, 852156, 852166, 852207, 852494, 852497, 852512, 852513,
            852532, 852534, 852605, 852657, 852696, 852709,
        };

        /// <summary>
        /// A unit is given an order, by a player or by code: the unit's OnOrdered, its components', then the map's and the unit's
        /// player's OnUnitOrdered. A target order's place is its target's when ordered, and one with neither the unit's. The game's
        /// own orders run nothing.
        /// </summary>
        private static void HandleOrdered(unit handle, int id, OrderKind kind, float x, float y, unit? targetUnit, item? targetItem, destructable? targetDestructable, int queue)
        {
            CheckUnloaded(handle);
            if (handle == ownOrder)
            {
                // Moonwell's own hold is a plain order: it drops the game's queue.
                Unit.Of(handle)?.ClearReturning();
            }

            if (handle == ownOrder || (id == UndefendOrder && !Stays(handle)) || (KnownUnits.Find(handle) == null && !Events.Wants(Hook.OnUnitOrdered)))
            {
                return;
            }

            // One that is ending reacts to none: it is leaving, and its OnLeave has run.
            var ordered = Unit.Of(handle);
            if (ordered == null || ordered.HasEnded || ordered.ending)
            {
                return;
            }

            if (id == StunnedOrder)
            {
                // An idle unit's stunned order counts 1, and its stun's end gives no order back (seen 11-05).
                ordered.StunnedOrderCame = queue > 1;
                return;
            }

            if (ordered.boarding != null && id != BoardOrder && !IsInstant(id))
            {
                // Another order ends the board Load gave (J177).
                ordered.boarding = null;
            }

            // From code: inside a call of Moonwell's, or the order a queued one from code went in front of, coming back (seen 12-05).
            // A plain order from code, and one that isn't the one expected back, drop what the unit was expected to be given back.
            var fromCode = CodeOrders > 0;
            if (!IsInstant(id) && !ordered.StunnedOrderCame)
            {
                if (CodeOrders == 0)
                {
                    fromCode = ordered.TakeReturning(id, kind, x, y, kind == OrderKind.Target ? WidgetOf(targetUnit, targetItem, targetDestructable) : null);
                }
                else if (CodeOrders != QueueLevel)
                {
                    ordered.ClearReturning();
                }
            }

            var raises = false;
            if (ordered.buildType != 0 && !IsInstant(id) && !(id == ordered.buildType && fromCode))
            {
                // The game's order to raise the building counts as Build's; that and any other order end it (J54).
                raises = RaisesBuilding(ordered, id, targetUnit);
                ordered.buildType = 0;
            }

            if (orderDepth >= MaxOrderDepth)
            {
                Errors.Warn("Moonwell.Orders", new MoonwellException("orders given inside order reactions nested more than " + MaxOrderDepth + " deep, at " + Names.NameOf(ordered) + "; that order runs no reaction"));
                return;
            }

            Widget? target = null;
            if (kind == OrderKind.Target)
            {
                target = TargetOf(targetUnit, targetItem, targetDestructable, ref x, ref y);
            }
            else if (kind == OrderKind.None)
            {
                x = ordered.X;
                y = ordered.Y;
            }

            var last = ordered.LastOrder;
            var repeats = Repeats(last, id, kind, x, y, target);
            var givenBack = ordered.StunnedOrderCame && repeats;
            ordered.StunnedOrderCame = false;
            if (givenBack)
            {
                return;
            }

            // Before the reactions, so an order a reaction gives is heard after this one. An instant order leaves what the unit does as it was.
            var listener = Events.OrderListener;
            if (listener != null && IsInstant(id))
            {
                listener = null;
            }

            listener?.Invoke(ordered, id, fromCode || raises || LoadsBoarding(ordered, id, targetUnit));
            var order = new Order(ordered, id, Orders.NameOf(id), kind, x, y, target, queue > 1);
            order.Previous = repeats ? last!.Previous : last;
            var carried = ordered.Carried;
            ordered.OrdersHeard++;
            ordered.LastHeardId = id;
            if (!IsInstant(id))
            {
                ordered.LastHeardFromCode = fromCode || raises;
            }

            var heard = ordered.OrdersHeard;
            orderDepth++;
            try
            {
                RunOrdered(order);
            }
            finally
            {
                orderDepth--;
            }

            if (ordered.HasEnded)
            {
                return;
            }

            if (ordered.OrdersHeard != heard)
            {
                // A reaction gave the unit another order. One that replaces this order holds; a stop given inside the event does not
                // (seen 11-03), so Moonwell's own stop makes it hold; an instant order (an item's use, a toggle) replaces nothing.
                if (ordered.LastHeardId == StopOrder)
                {
                    StopLater(ordered);
                    return;
                }

                if (!IsInstant(ordered.LastHeardId))
                {
                    return;
                }
            }

            if (order.IsCancelled)
            {
                // Refused, the order is handled by code: the listener hears what the unit is left with, the order given back or a stop.
                var gaveBack = Refuse(ordered, carried);
                listener?.Invoke(ordered, gaveBack ? carried!.Id : StopOrder, true);
            }
            else if (WorthGivingAgain(id))
            {
                Keep(ordered, order);
                ordered.Carried = order;
            }
            else if (!IsInstant(id))
            {
                ordered.Carried = null;
            }
        }

        /// <summary>Stop.</summary>
        private const int StopOrder = 851972;

        /// <summary>The game seconds after Moonwell un-paused a unit during which an undefend for it is not heard. The game gives the undefend of a pause's end about 0.01 s after PauseUnit(false), when the unit already reads alive, not paused and not loaded (seen 12-09), so this is five times that, as the delay is not exact; a player's own undefend that close to an un-pause is not told apart.</summary>
        private const float UnpauseWindow = 0.05f;

        /// <summary>The game time Moonwell last un-paused each unit in the window, so the undefend that follows can be told from a player's. Entries older than the window are dropped as another is added, so it stays as small as the units un-paused in 0.05 s, and nothing runs per frame.</summary>
        private static readonly System.Collections.Generic.Dictionary<unit, float> Unpaused = new System.Collections.Generic.Dictionary<unit, float>();

        /// <summary>The handles whose entries ran out, kept to remove them.</summary>
        private static readonly System.Collections.Generic.List<unit> Expired = new System.Collections.Generic.List<unit>();

        /// <summary>Notes that Moonwell un-paused a unit now (Unit.Paused, the debug halt's let go), so its undefend in the next 0.05 s is the game's. A raw PauseUnit by map code can't be noted.</summary>
        internal static void NoteUnpaused(unit handle)
        {
            var now = Runtime.World.Now();
            Expired.Clear();
            foreach (var entry in Unpaused)
            {
                if (now - entry.Value > UnpauseWindow || now < entry.Value)
                {
                    Expired.Add(entry.Key);
                }
            }

            for (var i = 0; i < Expired.Count; i++)
            {
                Unpaused.Remove(Expired[i]);
            }

            Expired.Clear();
            Unpaused[handle] = now;
        }

        /// <summary>Forgets every un-pause noted, for a new game or simulation.</summary>
        internal static void ResetUnpaused()
        {
            Unpaused.Clear();
        }

        /// <summary>Whether Moonwell un-paused the unit within the window, and then forgets it, as one un-pause gives one undefend.</summary>
        private static bool JustUnpaused(unit handle)
        {
            if (Unpaused.Count == 0 || !Unpaused.TryGetValue(handle, out var at))
            {
                return false;
            }

            Unpaused.Remove(handle);
            var elapsed = Runtime.World.Now() - at;
            return elapsed >= 0f && elapsed <= UnpauseWindow;
        }

        /// <summary>Whether a unit that was given undefend stays in the game: it is alive, not paused, not in a transport and not just un-paused by Moonwell. The game gives the order too just before a death (the unit already reads dead), in a removal, as a pause begins and as a unit is loaded (it reads loaded then; game facts 11-08), which is not a player's. The end of a pause made through Unit.Paused gives it about 0.01 s later, when the unit reads as it does for a player's (seen 12-09), so one within 0.05 s of Moonwell's un-pause is not heard either.</summary>
        private static bool Stays(unit handle)
        {
            var world = Runtime.World;
            return world.IsAlive(handle) && !world.IsPausedUnit(handle) && !world.IsLoaded(handle) && !JustUnpaused(handle);
        }

        /// <summary>Whether an order is the transport's load on a unit Load sent to board it: the game gives it after the cargo's board, outside Moonwell's call for all but the first, so it counts as code's (J178).</summary>
        private static bool LoadsBoarding(Unit transport, int id, unit? targetUnit)
        {
            if (id != LoadOrder || targetUnit == null)
            {
                return false;
            }

            var cargo = KnownUnits.Find(targetUnit);
            return cargo != null && cargo.boarding == transport;
        }

        /// <summary>Whether an order is the game's to raise the building the unit's Build laid down: repair on a unit of that type less than 64 each way from the place asked, as far as the grid moves a building. Another building of the type can't stand so near (game facts, 11-28).</summary>
        private static bool RaisesBuilding(Unit builder, int id, unit? targetUnit)
        {
            return id == RepairOrder && targetUnit != null && Runtime.World.UnitTypeId(targetUnit) == builder.buildType
                && Math.Abs(Runtime.World.UnitX(targetUnit) - builder.buildX) < 64f
                && Math.Abs(Runtime.World.UnitY(targetUnit) - builder.buildY) < 64f;
        }

        /// <summary>Whether an order is instant: using or moving an item in a slot, or a toggle or autocast, which leave what the unit does as it was.</summary>
        private static bool IsInstant(int id)
        {
            if (id >= 852002 && id <= 852013)
            {
                return true;
            }

            for (var i = 0; i < Toggles.Length; i++)
            {
                if (Toggles[i] == id)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Stops a unit a moment later as Moonwell's own order, unless the unit was given an order heard by then.</summary>
        private static void StopLater(Unit ordered)
        {
            var heard = ordered.OrdersHeard;
            Game.Instance.After(0f, () =>
            {
                if (!ordered.IsGone && ordered.OrdersHeard == heard)
                {
                    GiveOwn(ordered, () => ordered.Order(Orders.Stop));
                }
            });
        }

        /// <summary>The unit Moonwell is giving one of its own orders, whose event no reaction hears; null when none.</summary>
        private static unit? ownOrder;

        /// <summary>
        /// Refuses a cancelled order, after its reactions: the order the unit was carrying out is given back inside the event,
        /// which holds (seen 11-03); with none (a stop, a build or nothing came before), a stop a moment later, as a stop inside the
        /// event does not hold. A queued order refused so ends the queue, as the game drops the orders queued after it. True when
        /// the order was given back.
        /// </summary>
        private static bool Refuse(Unit ordered, Order? carried)
        {
            if (carried != null && !carried.Done && GiveBack(ordered, carried))
            {
                return true;
            }

            StopLater(ordered);
            return false;
        }

        /// <summary>Gives a unit an earlier order again as Moonwell's own; false when it can't be given (its target is gone, or the game said no).</summary>
        private static bool GiveBack(Unit ordered, Order earlier)
        {
            if (earlier.Name == "")
            {
                return false;
            }

            switch (earlier.Kind)
            {
                case OrderKind.Place:
                    return GiveOwn(ordered, () => ordered.OrderAt(earlier.Name, earlier.X, earlier.Y));
                case OrderKind.Target:
                    var target = earlier.Target;
                    return target != null && Unit.Stands(target) && GiveOwn(ordered, () => ordered.OrderOn(earlier.Name, target));
                default:
                    return GiveOwn(ordered, () => ordered.Order(earlier.Name));
            }
        }

        /// <summary>Gives a unit an order whose event no reaction hears, and returns the game's answer.</summary>
        internal static bool GiveOwn(Unit ordered, Func<bool> give)
        {
            var before = ownOrder;
            ownOrder = ordered.Handle;
            try
            {
                return give();
            }
            finally
            {
                ownOrder = before;
            }
        }

        /// <summary>The widget an order event is given to: the unit, else the item, else the destructable; null for none.</summary>
        private static widget? WidgetOf(unit? targetUnit, item? targetItem, destructable? targetDestructable)
        {
            if (targetUnit != null)
            {
                return targetUnit;
            }

            if (targetItem != null)
            {
                return targetItem;
            }

            return targetDestructable;
        }

        /// <summary>Whether an order is the one the unit had: the order a stun's end gives back.</summary>
        private static bool Repeats(Order? last, int id, OrderKind kind, float x, float y, Widget? target)
        {
            if (last == null || last.Id != id || last.Kind != kind)
            {
                return false;
            }

            if (kind == OrderKind.Target)
            {
                return last.Target == target;
            }

            return kind == OrderKind.None || (Math.Abs(last.X - x) < 1.0f && Math.Abs(last.Y - y) < 1.0f);
        }

        /// <summary>Whether an order is worth giving again: a right-click, an attack, attacking the ground, a move, a patrol, holding position, or a spell that is not a toggle or an autocast.</summary>
        private static bool WorthGivingAgain(int id)
        {
            if (id == 851971 || id == 851983 || id == 851984 || id == 851986 || id == 851990 || id == 851993)
            {
                return true;
            }

            if (!IsSpellOrder(id))
            {
                return false;
            }

            for (var i = 0; i < Toggles.Length; i++)
            {
                if (Toggles[i] == id)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Whether an order id is a spell's.</summary>
        private static bool IsSpellOrder(int id)
        {
            return id >= 852055 && id <= 852762;
        }

        /// <summary>Makes an order the unit's last, keeping the two before it.</summary>
        private static void Keep(Unit ordered, Order order)
        {
            ordered.LastOrder = order;
            var kept = order;
            for (var i = 1; i < KeptOrders && kept.Previous != null; i++)
            {
                kept = kept.Previous;
            }

            kept.Previous = null;
        }

        /// <summary>A unit's spell took effect: its last order, when a spell's and the one it carries out, is done, and Reissue does not cast it again. An item's spell reads the item's order (seen 11-05).</summary>
        internal static void SpellOrderDone(Unit caster)
        {
            var last = caster.LastOrder;
            if (last != null && IsSpellOrder(last.Id) && Runtime.World.CurrentOrderOf(caster.Handle) == last.Id)
            {
                last.Done = true;
            }
        }

        /// <summary>A target order's widget, taken in if Moonwell had not yet, and its place.</summary>
        private static Widget? TargetOf(unit? targetUnit, item? targetItem, destructable? targetDestructable, ref float x, ref float y)
        {
            if (targetUnit != null)
            {
                var u = Unit.Of(targetUnit);
                if (u != null)
                {
                    x = u.X;
                    y = u.Y;
                }

                return u;
            }

            if (targetItem != null)
            {
                var i = Item.Of(targetItem);
                if (i != null)
                {
                    x = i.X;
                    y = i.Y;
                }

                return i;
            }

            var d = Destructable.Of(targetDestructable);
            if (d != null)
            {
                x = d.X;
                y = d.Y;
            }

            return d;
        }

        /// <summary>Runs an order's reactions: the unit's, its components', the game's, then the unit's player's.</summary>
        private static void RunOrdered(Order order)
        {
            var ordered = order.Unit;
            var slot = ordered.Owner.Slot;
            if ((ordered.Mask & Hook.OnOrdered) != 0)
            {
                try
                {
                    ordered.OnOrdered(order);
                }
                catch (Exception error)
                {
                    Errors.Report(ordered, ".OnOrdered", error);
                }
            }

            if (ordered.HasEnded)
            {
                return;
            }

            var count = ordered.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = ordered.ComponentAt(i) as UnitComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnOrdered) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnOrdered(order);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnOrdered", error);
                }
            }

            ordered.EndDispatch();
            if (ordered.HasEnded)
            {
                return;
            }

            MapOrdered(Game.Instance, order);
            var player = Player.Existing(slot);
            if (player != null)
            {
                MapOrdered(player, order);
            }
        }

        /// <summary>Runs OnUnitOrdered on an actor's map components, in add order.</summary>
        private static void MapOrdered(Actor actor, Order order)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnUnitOrdered) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnUnitOrdered(order);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnUnitOrdered", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
