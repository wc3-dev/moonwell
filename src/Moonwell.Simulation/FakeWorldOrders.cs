using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's orders, as IWorldOrders declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Whether the game refuses every immediate order to a unit (seen 12-15): a dead one, and a paused one but for a stop (PausedStop). Nothing is given, stored or heard.</summary>
        private bool RefusesImmediate(unit unit) => dead.Contains(unit) || PausedUnits.Contains(unit);

        /// <summary>A stop to a paused unit, which the game takes (seen 12-15): the answer is true and the order's event comes, but the unit's current order stays what it was and nothing happens after. False for a dead unit, and when OrderAnswer is false.</summary>
        private bool PausedStop(unit unit)
        {
            if (dead.Contains(unit) || !OrderAnswer)
            {
                return false;
            }

            if (Listening.Contains(GameEvent.Order))
            {
                Inbound.Ordered(unit, 851972, OrderKind.None, 0f, 0f, null, null, null, 1);
            }

            return true;
        }

        /// <summary>Whether the game refuses an order by the kind of its target (seen 12-15): when the unit has abilities with the order and none of them takes the kind, an order at a place for classes that take no target or a unit only, and an order on a unit for ones that take no target. With one that takes it the order is taken and goes to the last added of those (seen 12-13). An order with none for a class that takes a target is taken, and casts nothing, so it is not refused here.</summary>
        private bool RefusesKind(unit unit, int orderId, bool atPlace)
        {
            return AbilityFor(unit, orderId) != 0 && AbilityFor(unit, orderId, atPlace ? OrderKind.Place : OrderKind.Target) == 0;
        }

        /// <summary>Whether an order string is one the game has no order for: "cancel" reads 0 there, so an order by that name is refused and never issued (seen 12-14); the cancel button's order is by its id, 851976.</summary>
        private static bool IsNoOrder(string order) => order.ToLowerInvariant() == "cancel";

        /// <summary>Whether the game has an order for a string, for a unit: one of its own ids (see GameOrders), or the order string of an ability the unit has (a map's own ability may have a string the table does not hold). The game answers false to any other string and leaves the unit as it was.</summary>
        private bool HasOrderFor(unit unit, string order)
        {
            if (OrderIdOf(order) != 0)
            {
                return true;
            }

            if (abilityLevels.TryGetValue(unit, out var levels))
            {
                foreach (var pair in levels)
                {
                    if (pair.Value > 0 && string.Equals(AbilityOrderOf(pair.Key), order, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Records an order and gives the answer set in OrderAnswer, or a spell's (<see cref="FakeDummies"/>), or the play's for a cast (PlayId); when the runtime listens for orders, delivers the order event inside the call, as the game does (seen 11-03), then a spell's effect; a stop ends a channel.</summary>
        public bool OrderUnit(unit unit, string order)
        {
            NoteGone(unit);
            Orders.Add("immediate " + order);
            OrderUnits.Add(unit);
            if (RefusesImmediate(unit))
            {
                return order == "stop" && PausedStop(unit);
            }

            // A channel with Disable Other Abilities on takes a stop and does nothing with it, and refuses every other order, a spell's too (seen 12-15): no event, the order stays the spell's.
            if (HeldByChannel(unit))
            {
                return order == "stop" && OrderAnswer;
            }

            var spell = Dummies.Answer(unit, order, SpellKind.None, null);
            var id = spell == null ? PlayId(unit, OrderIdOf(order), OrderKind.None) : OrderIdOf(order);
            var answer = spell ?? (OrderAnswer && id >= 0 && !IsNoOrder(order) && HasOrderFor(unit, order));
            if (answer)
            {
                DeliverOrder(unit, id, OrderKind.None, 0f, 0f, null, null);
            }

            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, null, 0f, 0f);
            }

            if (order == "stop")
            {
                Dummies.Stopped(unit);
                if (casting.TryGetValue(unit, out var started))
                {
                    casting.Remove(unit);
                    castAims.Remove(unit);
                    if (Listening.Contains(GameEvent.Spell))
                    {
                        Inbound.SpellEnded(unit, started);
                    }
                }
            }

            return answer;
        }

        /// <summary>Records an order to a place and gives the answer set in OrderAnswer, or a spell's; delivers the order event inside the call when listened for, then a spell's effect.</summary>
        public bool OrderUnitAt(unit unit, string order, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("point " + order);
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            if (RefusesImmediate(unit))
            {
                return false;
            }

            if (HeldByChannel(unit) || RefusesKind(unit, OrderIdOf(order), true))
            {
                return false;
            }

            var spell = Dummies.Answer(unit, order, SpellKind.Point, null);
            var id = spell == null ? PlayId(unit, OrderIdOf(order), OrderKind.Place) : OrderIdOf(order);
            // A channelling unit refuses a move order and channels on (seen 11-06, on Moonwell's dummy, which cannot move).
            var answer = spell ?? (OrderAnswer && id >= 0 && !IsNoOrder(order) && HasOrderFor(unit, order) && !(order == "move" && Dummies.Channels(unit)));
            if (answer)
            {
                DeliverOrder(unit, id, OrderKind.Place, x, y, null, null);
            }

            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, null, x, y);
            }

            // The game answers false to a smart order at a place though the unit takes it and walks there (seen 12-15, an idle footman and a unit just out of a channel).
            return answer && order.ToLowerInvariant() != "smart";
        }

        /// <summary>Records an order on a widget and gives the answer set in OrderAnswer, or a spell's; delivers the order event inside the call when listened for, then a spell's effect at the target and its place. A board answers as the game's does (seen 11-25): false on a transport whose set capacity has no room for the unit's size (CargoSizes), and true on another player's transport, the order then dropped at once.</summary>
        public bool OrderUnitOn(unit unit, string order, widget target)
        {
            NoteGone(unit);
            Orders.Add("target " + order);
            OrderUnits.Add(unit);
            OrderTargets.Add(target);
            if (RefusesImmediate(unit))
            {
                return false;
            }

            if (HeldByChannel(unit) || RefusesKind(unit, OrderIdOf(order), false))
            {
                return false;
            }

            var spell = Dummies.Answer(unit, order, SpellKind.Target, target as unit);
            var id = spell == null ? PlayId(unit, OrderIdOf(order), OrderKind.Target) : OrderIdOf(order);
            var boardsOn = spell == null && order == "board" ? target as unit : null;
            var onTree = spell == null ? TreeOrderOf(unit, id, target as destructable) : TreeOrder.Normal;
            var answer = spell ?? (OrderAnswer && id >= 0 && !IsNoOrder(order) && HasOrderFor(unit, order) && (boardsOn == null || HasRoomFor(boardsOn, unit)) && !RefusesAttackOn(unit, id, target as unit) && onTree != TreeOrder.Refused && !RefusesTargetOf(unit, id, target as unit));
            if (answer)
            {
                DeliverTargetOrder(unit, id, target, onTree);
                if (boardsOn != null && OwnerOf(boardsOn) != OwnerOf(unit) && currentOrders.TryGetValue(unit, out var now) && now == id)
                {
                    currentOrders[unit] = 0;
                }
            }

            var aimed = target as unit;
            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, aimed, aimed == null ? 0f : UnitX(aimed), aimed == null ? 0f : UnitY(aimed));
            }

            return answer;
        }

        /// <summary>Records an order to build as "build hhou" (the type's id), its x and y in OrderPoints, and gives the answer set in OrderAnswer; one taken is a place order with the type's id, which the unit reads while it walks (seen 11-28). Nothing is laid down.</summary>
        public bool OrderBuild(unit unit, int typeId, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("build " + Names.IdText(typeId));
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            if (RefusesImmediate(unit) || IsStunnedByBuff(unit))
            {
                return false;
            }

            if (RunProduction)
            {
                return ProductionBuild(unit, typeId, x, y);
            }

            if (OrderAnswer)
            {
                DeliverOrder(unit, typeId, OrderKind.Place, x, y, null, null);
            }

            return OrderAnswer;
        }

        /// <summary>How a by-id order reads in Orders: "id hpea" for a type's id, and the order's name or number for an order's own id ("id holybolt", "id 851974").</summary>
        private string IdOrderText(int id)
        {
            if (id >= FirstTypeId)
            {
                return "id " + Names.IdText(id);
            }

            var name = GameOrders.NameOf(id);
            return "id " + (name.Length == 0 ? id.ToString() : name);
        }

        /// <summary>Records an order by its id as "id hpea" (a type's id) and gives the answer set in OrderAnswer; one taken fires its event inside the call, where the unit reads it, and leaves the unit on the order it had, as a training building reads 0 (seen 11-29). Nothing is trained. An order's own id (below a type's) is recorded as "id " and its name, or its number when the fake knows none, and one taken is the unit's order, as a string order's is.</summary>
        public bool OrderById(unit unit, int id)
        {
            NoteGone(unit);
            Orders.Add(IdOrderText(id));
            OrderUnits.Add(unit);
            if (RefusesImmediate(unit))
            {
                return id == 851972 && PausedStop(unit);
            }

            if (HeldByChannel(unit))
            {
                return id == 851972 && OrderAnswer;
            }

            if (id < FirstTypeId)
            {
                // The cancel order (851976) leaves the building on the order it had, as the game's reads 0 on a hall whose upgrade it cancelled
                // (seen 12-14). shortcut: nothing is cancelled, as the fake does not know what a building is doing; a case calls CancelTraining,
                // CancelUpgrade, CancelResearch or CancelConstruction for the reaction. Revisit when the fake tracks a building's work.
                if (id == 851976)
                {
                    return OrderAnswer && (RunProduction ? CancelOrdered(unit) : TrainOrdered(unit, id));
                }

                if (OrderAnswer)
                {
                    DeliverOrder(unit, id, OrderKind.None, 0f, 0f, null, null);
                }

                return OrderAnswer;
            }

            return OrderAnswer && (RunProduction ? ProductionOrdered(unit, id) : TrainOrdered(unit, id));
        }

        /// <summary>Records an order by its id to a place as "point id" and the order's name or number, its x and y in OrderPoints, and gives the answer set in OrderAnswer; one taken is the unit's order and fires its event inside the call.</summary>
        public bool OrderByIdAt(unit unit, int id, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("point " + IdOrderText(id));
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            if (RefusesImmediate(unit) || HeldByChannel(unit) || RefusesKind(unit, id, true))
            {
                return false;
            }

            if (OrderAnswer)
            {
                DeliverOrder(unit, id, OrderKind.Place, x, y, null, null);
            }

            // The game answers false to a smart order by id at a place too, the order taken (seen 12-15).
            return OrderAnswer && id != 851971;
        }

        /// <summary>Records an order by its id on a widget as "target id" and the order's name or number, the widget in OrderTargets, and gives the answer set in OrderAnswer; one taken is the unit's order and fires its event inside the call.</summary>
        public bool OrderByIdOn(unit unit, int id, widget target)
        {
            NoteGone(unit);
            Orders.Add("target " + IdOrderText(id));
            OrderUnits.Add(unit);
            OrderTargets.Add(target);
            if (RefusesImmediate(unit) || HeldByChannel(unit) || RefusesKind(unit, id, false))
            {
                return false;
            }

            var onTree = TreeOrderOf(unit, id, target as destructable);
            var answer = OrderAnswer && !RefusesAttackOn(unit, id, target as unit) && onTree != TreeOrder.Refused;
            if (answer)
            {
                DeliverTargetOrder(unit, id, target, onTree);
            }

            return answer;
        }

        /// <summary>What the game does with a smart or an attack order on a tree by a unit that cannot harvest it (seen 12-15, a hero on a Summer Tree Wall).</summary>
        private enum TreeOrder
        {
            /// <summary>The order is taken as any other on a widget.</summary>
            Normal,

            /// <summary>A smart order is refused: the answer is false and there is no order event.</summary>
            Refused,

            /// <summary>An attack order is taken as an order to the tree's place, with no target.</summary>
            AtThePlace,
        }

        /// <summary>
        /// How a smart or an attack order on a destructable that IsTreeType knows is taken, by a unit whose abilities are known and none of them
        /// derives from a standard harvest ability (Harvest, Harvest Ahr3, Harvest Ahar, Gather, whatever the ability's id): a smart order is refused and an attack order is one to the tree's place (a hero's, seen 12-15; other
        /// units that cannot harvest are assumed to be treated alike). Any other order, destructable or unit gives the normal.
        /// </summary>
        private TreeOrder TreeOrderOf(unit unit, int id, destructable? target)
        {
            if (target == null || (id != 851971 && id != 851983) || !destructableTypes.TryGetValue(target, out var typeId) || !IsTreeType(typeId))
            {
                return TreeOrder.Normal;
            }

#if MOONWELL_LUA
            return TreeOrder.Normal;
#else
            // A unit whose abilities the simulation does not know takes the order as any other.
            if (!abilitiesKnown.Contains(unit))
            {
                return TreeOrder.Normal;
            }

            if (abilityLevels.TryGetValue(unit, out var levels))
            {
                foreach (var pair in levels)
                {
                    if (pair.Value > 0 && ObjectNumbers.IsHarvest(pair.Key))
                    {
                        return TreeOrder.Normal;
                    }
                }
            }

            return id == 851971 ? TreeOrder.Refused : TreeOrder.AtThePlace;
#endif
        }

        /// <summary>Delivers an order on a widget the unit took: a target order, or for a tree a unit cannot harvest an order to the tree's place.</summary>
        private void DeliverTargetOrder(unit unit, int id, widget target, TreeOrder onTree)
        {
            if (onTree == TreeOrder.AtThePlace)
            {
                var place = destructablePlaces.TryGetValue((destructable)target, out var found) ? found : new float[] { 0.0f, 0.0f };
                DeliverOrder(unit, id, OrderKind.Place, place[0], place[1], null, null);
                return;
            }

            DeliverOrder(unit, id, OrderKind.Target, 0f, 0f, target as unit, target as item, target as destructable);
        }

        /// <summary>
        /// Whether a played unit's attack or smart order on a unit is refused because no enabled weapon of it may attack the target (seen
        /// 12-15): a smart order on such an enemy answers false and gives no order, and an attack order does too for a unit that cannot
        /// walk (a Cannon Tower on a gryphon rider); one that can walk takes it, and walks up and ends idle (see Fight).
        /// </summary>
        private bool RefusesAttackOn(unit unit, int id, unit? target)
        {
            if (target == null || (id != 851971 && id != 851983) || !played.ContainsKey(unit) || MayAttack(unit, target))
            {
                return false;
            }

            return id == 851983 ? !(SpeedOf(unit) > 0.0f) : IsAttackable(unit, target);
        }

        /// <summary>Records an item use as "useitem" and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItem(unit unit, item item)
        {
            return UsedItem(unit, item, "useitem");
        }

        /// <summary>Records an item use at a place as "useitem point", its x and y in OrderPoints, and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItemAt(unit unit, item item, float x, float y)
        {
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            return UsedItem(unit, item, "useitem point", x, y, null);
        }

        /// <summary>Records an item use on a widget as "useitem target", the widget in OrderTargets, and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItemOn(unit unit, item item, widget target)
        {
            OrderTargets.Add(target);
            return UsedItem(unit, item, "useitem target", 0.0f, 0.0f, target);
        }

        /// <summary>Records an item use in Orders and gives OrderAnswer. A use taken makes the unit's current order its slot's, 852008 for the first (seen 11-03) and one more for each slot after (seen 12-15), and a use with no place and no target is an order event of it, nameless, of kind None and at the unit's place, before the use event (seen 12-15 with potions and an item of a heal and a mana ability; a use at a place or on a target gives no order event here, which was not measured); a use with no place and no target, done inside the call, leaves the unit idle again after the use event (seen 11-30); an item outside its inventory gives false and leaves the order. A use with no aim of an item that started with its type's charges (SeedCharges) takes one off before the use event, as the game does (3 to 2, seen 12-09); an item with none left is not taken below 0, and a perishable one that a use takes the last charge of is removed inside the call after the use event's reactions have run: inside them its type still reads and its charges read 0, after them its type reads 0 (seen 12-14). A use at a place or on a target by a unit the play plays is a cast at its times (see BeginItemUse): the unit walks into the item ability's range, the ability's channel, effect and finish events come, then the charge is taken and the use event comes, and the order ends. By a unit the play does not play it keeps the order until the unit's own SetCurrentOrder and spends no charge, as nothing walks the unit to cast it.</summary>
        private bool UsedItem(unit unit, item item, string call, float x = 0.0f, float y = 0.0f, widget? target = null)
        {
            NoteGone(unit);
            Orders.Add(call);
            OrderUnits.Add(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
#if !MOONWELL_LUA
                    if (OrderAnswer && RefusesHealing(unit, item))
                    {
                        return false;
                    }
#endif
                    if (OrderAnswer)
                    {
                        if (call == "useitem")
                        {
                            // The use is an order of the slot's own, nameless, with no target, at the unit's place (seen 11-03 and, as an event of the order, 12-15).
                            DeliverOrder(unit, 852008 + i, OrderKind.None, UnitX(unit), UnitY(unit), null, null);
                        }
                        else
                        {
                            currentOrders[unit] = 852008 + i;
                        }

                        if (call != "useitem" && played.TryGetValue(unit, out var unitPlay))
                        {
                            BeginItemUse(unit, unitPlay, item, i, x, y, target);
                        }
                        else
                        {
                            if (call == "useitem" && !CastItemAbility(unit, item, i))
                            {
                                return OrderAnswer;
                            }

                            FinishItemUse(unit, item, i, call == "useitem");
                        }
                    }

                    return OrderAnswer;
                }
            }

            return false;
        }

#if !MOONWELL_LUA
        /// <summary>
        /// Whether the game refuses a use of a healing item now (seen 11-10 and 12-15): an item is refused, with no order, no event and its
        /// charge kept, when everything its abilities restore is full: the Potion of Healing's life, the Potion of Mana's mana, and for an item
        /// of Item Heal/Mana Regain or of one ability of each, both (a use at full life with mana missing is taken, seen 12-15). Not seen, so
        /// not refused: an item that has an ability beside those that restores neither, and a healing item the map gave abilities of its own.
        /// </summary>
        private bool RefusesHealing(unit unit, item item)
        {
            if (itemAbilities.ContainsKey(item) || !itemTypes.TryGetValue(item, out var typeId))
            {
                return false;
            }

            var kind = ObjectNumbers.HealingOfItem(typeId);
            if (kind == 0)
            {
                return false;
            }

            // A unit with no life numbers (a fake unit no case gave any) is not refused: nothing says it is at full life.
            if (MaxLifeOf(unit) <= 0.0f)
            {
                return false;
            }

            var lifeFull = (kind & 1) == 0 || LifeOf(unit) >= MaxLifeOf(unit);
            var manaFull = (kind & 2) == 0 || ManaOf(unit) >= MaxManaOf(unit);
            return lifeFull && manaFull;
        }
#endif

        /// <summary>
        /// A use of an item with no aim casts its ability (seen 12-16 with an Item Permanent Life Gain and an Item Temporary Speed Bonus of 0, used at full
        /// life and mana): the ability's channel, effect and finish events come before the use event, and the ability's cooldown starts. False when a
        /// reaction in the channel event gave the unit another order or took the item, which ends the use.
        /// </summary>
        private bool CastItemAbility(unit unit, item item, int slot)
        {
            var ability = ItemUseAbility(item, out _);
            if (ability == 0)
            {
                return true;
            }

            if (Listening.Contains(GameEvent.Spell))
            {
                var x = UnitX(unit);
                var y = UnitY(unit);
                Inbound.SpellChannel(unit, ability, null, x, y);
                if (RawOrderOf(unit) != 852008 + slot || Gone(unit) || SlotsOf(unit)[slot] != item)
                {
                    return false;
                }

                Inbound.SpellEffect(unit, ability, null, x, y);
                Inbound.SpellFinished(unit, ability);
            }

            StartAbilityCooldown(unit, ability, AbilityCooldown(unit, ability, 0));
            return true;
        }

        /// <summary>A use of an item is done: with takesCharge, one charge comes off an item that started with its type's charges before the use event (a wand of 3 reads 2 in it, a potion of 1 reads 0, seen 12-09), a perishable item whose last charge it took is removed as the use takes it (seen 12-14), the use event comes, and the unit is idle again unless a reaction gave it another order (seen 11-30).</summary>
        private void FinishItemUse(unit unit, item item, int slot, bool takesCharge)
        {
            var spentLast = false;
            if (takesCharge && chargedFromType.Contains(item) && itemCharges.TryGetValue(item, out var charges) && charges > 0)
            {
                itemCharges[item] = charges - 1;
                spentLast = charges == 1;
            }

            // A perishable item whose last charge a use took is removed after the use event's handlers have run: inside them its type still reads
            // and its charges read 0, and after them its type reads 0 (seen 12-14). Whether its drop event comes is not seen: it comes after, as a
            // carried item's removal's does.
            var usedUp = spentLast && perishables.Contains(item);
            if (Listening.Contains(GameEvent.ItemUse))
            {
                Inbound.ItemUsed(unit, item);
            }

            if (usedUp)
            {
                VanishItem(item);
                TakeFromHolder(item);
                TakeFromGear(item);
            }

            if (takesCharge && currentOrders.TryGetValue(unit, out var now) && now == 852008 + slot)
            {
                currentOrders[unit] = 0;
            }
        }

        /// <summary>The game's id of an order string, in any case; 0 for one the game has no id for (see GameOrders).</summary>
        public int OrderIdOf(string order)
        {
            return GameOrders.IdOf(order);
        }

        /// <summary>The order a unit carries out now, as the game's GetUnitCurrentOrder reads it.</summary>
        public int CurrentOrderOf(unit unit)
        {
            if (!dead.Contains(unit) && (PausedUnits.Contains(unit) || HeldCount(unit) > 0 || IsStunnedByBuff(unit)))
            {
                // A unit a pause, a hold or a stun keeps still reads the game's stunned order, whatever it was told (seen 12-16); it takes it up again when the hold ends.
                return StunnedOrder;
            }

            return RawOrderOf(unit);
        }

        /// <summary>The game's stunned order, which a paused, held or stunned unit reads as its current order.</summary>
        private const int StunnedOrder = 851973;

        /// <summary>The order a unit has been given and carries out when nothing keeps it still, which the play reads.</summary>
        private int RawOrderOf(unit unit)
        {
            return currentOrders.TryGetValue(unit, out var id) ? id : 0;
        }

        /// <summary>The game's string of an order id; "" for one the fake does not know (see GameOrders).</summary>
        public string OrderName(int id)
        {
            return GameOrders.NameOf(id);
        }

        /// <summary>Whether a transport has room for a unit: always for one whose capacity is not set, else when the sizes of the units in it and the unit's fit its capacity, as a full zeppelin and a unit too big for the room left are refused (seen 11-25).</summary>
        private bool HasRoomFor(unit transport, unit cargo)
        {
            var capacity = CargoCapacity(transport);
            if (capacity <= 0)
            {
                return true;
            }

            var used = 0;
            foreach (var aboard in LoadedIn)
            {
                if (aboard.Value == transport)
                {
                    used += CargoSizes.TryGetValue(aboard.Key, out var size) ? size : 1;
                }
            }

            return used + (CargoSizes.TryGetValue(cargo, out var own) ? own : 1) <= capacity;
        }
    }
}
