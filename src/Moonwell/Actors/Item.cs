using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Moonwell
{
    /// <summary>An item of the game: an object of its declared class, which holds the components the class starts with.</summary>
    public class Item : Widget
    {
        /// <summary>The table behind ItemHooks, made on first use so that the class has no static initializer (see Unit.UnitHooks).</summary>
        private static HookTable? itemHooks;

        /// <summary>The reactions of items; declared here, so that an override in a subclass is found.</summary>
        internal static HookTable ItemHooks
        {
            get
            {
                if (itemHooks == null)
                {
                    itemHooks = new HookTable(typeof(Item), new string[] { "OnPickedUp", "OnDropped", "OnEquipped", "OnUnequipped" }, new int[] { Hook.OnPickedUp, Hook.OnDropped, Hook.OnPickedUp, Hook.OnDropped });
                }

                return itemHooks;
            }
        }

        /// <summary>The bit mask of the reactions this class overrides, worked out when the item is taken in.</summary>
        internal int Mask;

        /// <summary>The Hook2 bit mask of the reactions this class overrides, worked out with Mask.</summary>
        internal int Mask2;

        /// <summary>The components the class starts with, added in order when the item is taken in. Only added to: the list has no setter (since 0.67.0), so what a parent class listed stays.</summary>
        protected List<ItemComponent> Components { get; } = new List<ItemComponent>();

        /// <summary>The game's handle of the item.</summary>
        [LocalSafe]
        public item Handle { get; internal set; } = null!;

        /// <summary>The type id of the item, as the game read it when the item was taken in.</summary>
        [LocalSafe]
        public int TypeId { get; internal set; }

        /// <summary>The default of the item's type, as Unreal's class default object: the values its class declares (a type no class of the map's declares, its values as World Editor made them, standard where World Editor left them), the same whatever this item's are now and once it is gone. Values only, not an item. One per type, shared by its items. For a class of Moonwell.Objects, its kind base types it with every field of the kind (<c>StandardItem.Fields</c>).</summary>
        [LocalSafe]
        public ItemDefault Default => ObjectTypes.DefaultOf(this, DeclaredTypeId);

        /// <summary>The default of an item type as <c>Item.DefaultOf&lt;Flask&gt;()</c> gives it: the values the class declares, the same as the Default of each of its items. One per class, read from the object the class's constructor ran on when the class was registered: a read runs no constructor. A class of Moonwell.Objects has its kind base's <c>DefaultOf</c>, which gives every field of the kind.</summary>
        [LocalSafe]
        [InStep("the map's analyzer follows the class's constructor where DefaultOf<T>() is read inside Local.For, as it follows a new, for a class with no [ObjectId] (SyncAnalyzer.DefaultMade)")]
        public static ItemDefault DefaultOf<T>()
            where T : Item, new()
        {
            return (ItemDefault)ObjectTypes.DefaultOf<T>();
        }

        /// <summary>The id of the type whose declared values the item reads: its type id, else, while its constructor runs, the id its class is registered with, else 0.</summary>
        internal int DeclaredTypeId => TypeId != 0 ? TypeId : ObjectTypes.IdOfClass(this);

        /// <summary>The default a class of Moonwell.Objects gives, which its kind base overrides; null for any other class, whose default is read from the type id. Not for a map's code.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        protected internal virtual ItemDefault? DeclaredDefault()
        {
            return null;
        }

        // The instance fields are internal, not private, as a map's subclass may name a field of its own the same (see Scope).

        /// <summary>The charges last read or set.</summary>
        internal int lastCharges;

        /// <summary>The game's player that owned the item when it was last read or set; kept for when the game no longer gives it.</summary>
        internal player OwningPlayer = null!;

        /// <summary>The x last read or set.</summary>
        internal float lastX = 0.0f;

        /// <summary>The y last read or set.</summary>
        internal float lastY = 0.0f;

        /// <summary>The unit that last picked the item up, as the pick-up events Moonwell has seen say; a candidate that Carrier checks with the game.</summary>
        internal Unit? CarrierUnit;

        /// <summary>Counts the item's pick-ups and drops, so a pick-up's reactions stop once one of them drops the item.</summary>
        internal int moves;

        /// <summary>The live carry, from a pick-up Moonwell saw to the drop; null outside one.</summary>
        internal Carrying? carry;

        /// <summary>The unit Moonwell last saw equip the item, until it saw the item leave the equipment slots; null otherwise.</summary>
        internal Unit? equippedOn;

        /// <summary>Whether the pick-up Moonwell last saw put the item into the 3.0 bag.</summary>
        internal bool intoBag;

        /// <summary>Where the item was, while a dead unit's drop of it runs its reactions; null outside one. The game crashes when asked whether such an item is equipped or in a bag (IsItemEquipped and IsItemInBag, in a Backpack footman's death drop, seen 12-06), so what Moonwell saw answers there.</summary>
        internal ItemPlace? deathDrop;

        /// <summary>Where the item was as a unit drops it: equipped when Moonwell saw the unit equip it, the bag when its last pick-up went there, else the six slots.</summary>
        internal ItemPlace PlaceSeenOn(Unit by)
        {
            if (equippedOn == by)
            {
                return ItemPlace.Equipped;
            }

            return intoBag && carry == null ? ItemPlace.Bag : ItemPlace.Inventory;
        }

        /// <summary>Whether the item is in a unit's 3.0 equipment slots: the game's answer, but in a dead unit's drop of it.</summary>
        internal bool InEquipmentSlots()
        {
            return deathDrop != null ? deathDrop == ItemPlace.Equipped : Runtime.World.IsEquipped(Handle);
        }

        /// <summary>Whether the item is in a unit's 3.0 bag: the game's answer, but in a dead unit's drop of it.</summary>
        internal bool InBag()
        {
            return deathDrop != null ? deathDrop == ItemPlace.Bag : Runtime.World.IsInBag(Handle);
        }

        /// <summary>Where the item is: on the ground (or gone, or a powerup, which is never held), in a unit's six slots, its 3.0 bag or its equipment slots (decision 215). Inside the drop a dead unit's death makes (OnDropped and the reactions after it), where Moonwell saw it go, since the game crashes when asked there.</summary>
        [LocalSafe]
        public ItemPlace Place
        {
            get
            {
                if (IsGone || Runtime.World.IsPowerup(Handle) || !Runtime.World.IsItemHeld(Handle))
                {
                    return ItemPlace.Ground;
                }

                // The six slots need no question about the bag or the equipment slots.
                if (CarrierUnit != null && !CarrierUnit.IsGone && Runtime.World.CarriesItem(CarrierUnit.Handle, Handle))
                {
                    return ItemPlace.Inventory;
                }

                if (InEquipmentSlots())
                {
                    return ItemPlace.Equipped;
                }

                return InBag() ? ItemPlace.Bag : ItemPlace.Inventory;
            }
        }

        /// <summary>Ends a carry of the item, and forgets it when it is still the item's.</summary>
        internal void EndCarry(Carrying ending)
        {
            if (carry == ending)
            {
                carry = null;
            }

            ending.End();
        }

        /// <summary>The scope of this carry: from a pick-up Moonwell saw, into the inventory or an equipment slot, to the drop, or to the item's or the carrier's end (decision 166); held by it (<c>carrierUnit.Add(new Haste(), heldBy: Item.Carry)</c> in OnPickedUp), a gift ends at the drop. In OnDropped it is still live, and it ends after the drop's reactions: inside the call for Drop, and a moment after the game's own drop (a player's), since the game fires a drop for a move between slots too, which keeps it. The 3.0 bag and a powerup (used up as it is picked up) start none: there it gives a scope that has ended, so nothing is held by it, quietly. Read anywhere else outside a carry, it gives one too, and a development build reports it.</summary>
        [LocalSafe]
        public Scope Carry
        {
            get
            {
                if (carry != null && !carry.HasEnded)
                {
                    return carry;
                }

                if (Handle == null || (!Runtime.World.IsPowerup(Handle) && !InBag()))
                {
                    Dev.Report(Names.NameOf(this) + ".Carry", "read while the item is not carried; read it from OnPickedUp to OnDropped");
                }

                return Carrying.None();
            }
        }

        /// <summary>The unit Moonwell last saw pick the item up, while the game says the item is still in an inventory, bag or equipment slots; null otherwise.</summary>
        internal Unit? HoldingUnit()
        {
            var by = CarrierUnit;
            return by == null || by.IsGone || !Runtime.World.IsItemHeld(Handle) ? null : by;
        }

        /// <summary>Whether a getter that read 0 read it from an item the game has removed: the game gives 0 for everything then, and the type id 0, before the sweep finds the item. The getter then keeps the last value instead of the 0.</summary>
        internal bool RemovedByGame()
        {
            return Runtime.World.ItemTypeId(Handle) == 0;
        }

        /// <summary>Ends the item as the game has removed it after a use took its last charge, if it has: its type id reads 0 now, which is never so inside the use event (the game removes a perishable item after the event's handlers, seen 12-14). Marks it gone with the 0 charges the use left, as the sweep would later, and ends it. Does nothing while the type id still reads, so an item the game keeps (one that is not perishable, or has no charges to use up) is never ended by it.</summary>
        internal void EndIfUsedUp()
        {
            if (Handle == null || IsGone || HasEnded || ending || !RemovedByGame())
            {
                return;
            }

            lastCharges = 0;
            Keep(Kept.Charges);
            IsGone = true;
            End();
        }

        /// <summary>Whether the item is still in the game for a setter or an action: neither gone nor removed by the game, before the sweep finds it.</summary>
        internal bool InGame()
        {
            return !IsGone && !RemovedByGame();
        }

        /// <summary>The item's charges (what the type gives: a healing potion 1, Claws of Attack 0). Any value is taken at once; 0 does not remove the item, it stays where it is, on the ground or in an inventory, and a carried potion of 0 charges can still be used. Once the game has removed the item, the last value read or set, and setting does nothing. In a declared class's constructor, the charges every item of the class starts with (iuse); on a default object, its type's.</summary>
        [LocalSafe]
        public int Charges
        {
            get
            {
                if (Handle == null)
                {
                    return lastCharges;
                }

                if (IsGone)
                {
                    CheckKept(Kept.Charges, nameof(Charges));
                    return lastCharges;
                }

                var now = Runtime.World.ChargesOf(Handle);
                if (now == 0 && RemovedByGame())
                {
                    CheckKept(Kept.Charges, nameof(Charges));
                    return lastCharges;
                }

                if (Local.Depth == 0)
                {
                    lastCharges = now;
                    Keep(Kept.Charges);
                }

                return now;
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    lastCharges = value;
                    Keep(Kept.Charges);
                    Runtime.World.SetCharges(Handle, value);
                }
            }
        }

        /// <summary>The item's name (GetItemName): its type's until set. The game gives it in each player's language, so it is read only inside Local.For. Setting it (BlzSetItemName) renames this item only, the same on every machine. Empty once the game has removed the item (a read keeps nothing, as it differs by machine), and setting does nothing. In a declared class's constructor, the name every item of the class starts with (unam), the same on every machine; on a default object, its type's.</summary>
        public string Name
        {
            [MachineLocal]
            get
            {
                if (Handle == null)
                {
                    return string.Empty;
                }

                return IsGone ? string.Empty : Runtime.World.ItemNameOf(Handle);
            }

            set
            {
                if (Handle == null)
                {
                    return;
                }

                if (InGame())
                {
                    Runtime.World.RenameItem(Handle, value);
                }
            }
        }

        /// <summary>The item's tooltip (BlzGetItemTooltip), the text of its button in a shop: its type's until set. The game gives it in each player's language, so it is read only inside Local.For. Setting it (BlzSetItemTooltip) changes this item only, the same on every machine. Empty once the game has removed the item, and setting does nothing. A set lasts through a pick-up, a drop and a change of charges (seen); a save is not measured. A simulation reads back what was set, and the type's until then.</summary>
        public string TooltipText
        {
            [MachineLocal]
            get
            {
                if (Handle == null || IsGone)
                {
                    return string.Empty;
                }

                return Runtime.World.ItemTooltipOf(Handle);
            }

            set
            {
                if (Handle != null && InGame())
                {
                    Runtime.World.SetItemTooltip(Handle, value);
                }
            }
        }

        /// <summary>The item's extended tooltip (BlzGetItemExtendedTooltip), the text the inventory shows for it: its type's until set. Read and set as <c>TooltipText</c> is.</summary>
        public string TooltipExtendedText
        {
            [MachineLocal]
            get
            {
                if (Handle == null || IsGone)
                {
                    return string.Empty;
                }

                return Runtime.World.ItemExtendedTooltipOf(Handle);
            }

            set
            {
                if (Handle != null && InGame())
                {
                    Runtime.World.SetItemExtendedTooltip(Handle, value);
                }
            }
        }

        /// <summary>The player that owns the item; a new item belongs to the neutral passive player. Each pick-up makes the item the carrier's player's, before the pick-up reactions run (Moonwell sets it, as the game does not), and a drop leaves it. Setting it takes effect at once and leaves the item's colour as it is. Once the game has removed the item, the last player read or set (the one it had when Moonwell took it in, if none); the neutral passive player when the game gives none. Setting does nothing then.</summary>
        [LocalSafe]
        public Player Owner
        {
            get
            {
                if (!IsGone)
                {
                    var now = Runtime.World.ItemOwnerOf(Handle);
                    if (now != null)
                    {
                        if (Local.Depth != 0)
                        {
                            return Player.Of(now) ?? Player.NeutralPassive;
                        }

                        OwningPlayer = now;
                    }
                }

                return Player.Of(OwningPlayer) ?? Player.NeutralPassive;
            }

            set
            {
                if (InGame())
                {
                    OwningPlayer = value.Handle;
                    Runtime.World.SetItemOwner(Handle, value.Handle);
                }
            }
        }

        /// <summary>The x of the item. While it is in a unit's inventory, bag or equipment slots, the x of the unit Moonwell saw pick it up; the game itself keeps where the item lay, which is what an item picked up before Moonwell saw it reads. A drop puts the item at the unit's place. Once the game has removed it, the last x read or set.</summary>
        [LocalSafe]
        public float X
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.X, nameof(X));
                    return lastX;
                }

                var holder = HoldingUnit();
                var now = holder != null ? holder.X : Runtime.World.ItemX(Handle);
                if (holder == null && now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.X, nameof(X));
                    return lastX;
                }

                if (Local.Depth == 0)
                {
                    lastX = now;
                    Keep(Kept.X);
                }

                return now;
            }
        }

        /// <summary>The y of the item; see X.</summary>
        [LocalSafe]
        public float Y
        {
            get
            {
                if (IsGone)
                {
                    CheckKept(Kept.Y, nameof(Y));
                    return lastY;
                }

                var holder = HoldingUnit();
                var now = holder != null ? holder.Y : Runtime.World.ItemY(Handle);
                if (holder == null && now == 0.0f && RemovedByGame())
                {
                    CheckKept(Kept.Y, nameof(Y));
                    return lastY;
                }

                if (Local.Depth == 0)
                {
                    lastY = now;
                    Keep(Kept.Y);
                }

                return now;
            }
        }

        /// <summary>Puts the item at a place (SetItemPosition; since 0.67.0, <c>MoveTo</c> before), through the game's pathing: a place on a tree or a farm becomes a pathable spot nearby, and past the edge it stops inside the playable area (seen), so X and Y may read other than what was given. Does nothing once the item is gone.</summary>
        public void PlaceAt(float x, float y)
        {
            if (InGame())
            {
                Runtime.World.MoveItem(Handle, x, y);

                // The game snaps the place, so the last place is the one it gives back, not the one asked. An item the
                // game has removed reads 0 (the sweep has not found it yet): that keeps the last place.
                var x2 = Runtime.World.ItemX(Handle);
                var y2 = Runtime.World.ItemY(Handle);
                if (!(x2 == 0.0f && y2 == 0.0f && RemovedByGame()))
                {
                    lastX = x2;
                    lastY = y2;
                    Keep(Kept.X | Kept.Y);
                }
            }
        }

        /// <summary>The unit that carries the item: the last unit seen picking it up, as long as the game says it still has the item (UnitHasItem), so a drop the game fires for an item the unit goes on holding (a held item given again) does not make it uncarried. Null for an item picked up before Moonwell saw it (Moonwell does not look through inventories), for an item in a bag or equipped (the 3.0 extended inventory: the unit does not count it as held), and once the item or the carrier is gone. Inside OnDropped it is still the unit, since the game takes the item out of the slot after the drop event, and it is null after the call. The exception is a drop after a unit was removed from the game (RemoveUnit): the game fires it after the call, when the unit no longer has the item, so Carrier is already null in OnDropped. After a hero dies it stays the hero, which keeps its items; a footman drops them as it dies, so it is no longer the carrier, already in OnDropped.</summary>
        [LocalSafe]
        public Unit? Carrier
        {
            get
            {
                var by = CarrierUnit;
                if (IsGone || by == null || by.IsGone || !Runtime.World.CarriesItem(by.Handle, Handle))
                {
                    return null;
                }

                return by;
            }
        }

        /// <summary>Whether a unit carries the item; see Carrier.</summary>
        [LocalSafe]
        public bool IsCarried => Carrier != null;

        /// <summary>The starting components, which the runtime adds in order when the item is taken in.</summary>
        internal List<ItemComponent> StartComponents => Components;

        /// <summary>An item an editor placed in the map, by World Editor's name for it without <c>gg_item_</c>: its type's id and its number, <c>ratc_0005</c>. Null when the map has no such item, or once it has left the game. The build checks a name written as a literal; <c>Placed.Items</c> lists every one.</summary>
        public static Item? Named(string name)
        {
            return Of(Runtime.World.PlacedItem(name));
        }

        /// <summary>The object of a game item: made when the item is first seen; null for null or for an item the game has removed.</summary>
        public static Item? Of(item? handle)
        {
            if (handle == null)
            {
                return null;
            }

            return KnownItems.TakeIn(handle, null);
        }

        /// <summary>The items lying within a radius of a place, as a new list; see the form that fills a list. Not for Local.For code.</summary>
        public static List<Item> InRange(float x, float y, float radius, Func<Item, bool>? where = null)
        {
            var results = new List<Item>();
            InRange(x, y, radius, results, where);
            return results;
        }

        /// <summary>Clears the list and fills it with the items on the ground whose place is within a radius of a place, from the game's own query (EnumItemsInRect over the circle's square, asked now), in the game's order; returns how many. An item a unit carries is not in it, nor one the game has removed. An item the game has made that Moonwell has not met is taken in by the read, as Item.Of does, so this is not for Local.For code. A negative radius finds nothing. The filter, when given, keeps the items it accepts.</summary>
        public static int InRange(float x, float y, float radius, List<Item> results, Func<Item, bool>? where = null)
        {
            results.Clear();
            if (radius < 0.0f)
            {
                return 0;
            }

            return Fill(x - radius, y - radius, x + radius, y + radius, x, y, radius, results, where);
        }

        /// <summary>The items lying in a rect, by its left, bottom, right and top edges, as a new list; see the form that fills a list. Not for Local.For code.</summary>
        public static List<Item> InRect(float left, float bottom, float right, float top, Func<Item, bool>? where = null)
        {
            var results = new List<Item>();
            InRect(left, bottom, right, top, results, where);
            return results;
        }

        /// <summary>Clears the list and fills it with the items on the ground whose place is in a rect, edges in, as InRange does; returns how many. A rect whose right edge is left of its left or whose top is below its bottom finds nothing.</summary>
        public static int InRect(float left, float bottom, float right, float top, List<Item> results, Func<Item, bool>? where = null)
        {
            results.Clear();
            if (right < left || top < bottom)
            {
                return 0;
            }

            return Fill(left, bottom, right, top, 0.0f, 0.0f, -1.0f, results, where);
        }

        /// <summary>The game may list an item by a 32 wide cell that holds its place, as it does a destructable, so the query pads the rect by it and keeps the items whose place is inside; a radius of 0 or more also keeps them within it.</summary>
        private const float QueryPad = 32.0f;

        private static int Fill(float left, float bottom, float right, float top, float x, float y, float radius, List<Item> results, Func<Item, bool>? where)
        {
            var handles = new List<item>();
            Runtime.World.ItemsInRect(left - QueryPad, bottom - QueryPad, right + QueryPad, top + QueryPad, handles);
            for (var i = 0; i < handles.Count; i++)
            {
                var found = Of(handles[i]);
                if (found == null || found.IsGone || found.IsCarried || found.RemovedByGame())
                {
                    continue;
                }

                var at = found.X;
                var to = found.Y;
                if (at < left || at > right || to < bottom || to > top)
                {
                    continue;
                }

                if (radius >= 0.0f)
                {
                    var dx = at - x;
                    var dy = to - y;
                    if (dx * dx + dy * dy > radius * radius)
                    {
                        continue;
                    }
                }

                if (where == null || where(found))
                {
                    results.Add(found);
                }
            }

            return results.Count;
        }

        /// <summary>Creates an item of a type at a place, in a scope, which ends it when it ends. Throws a MoonwellException naming the id when the game makes no item of the type.</summary>
        public static Item Create(int typeId, float x, float y, Scope scope)
        {
            var handle = Runtime.World.SpawnItem(typeId, x, y);
            if (handle == null)
            {
                throw new MoonwellException("Item.Create: the game made no item of type " + Names.IdText(typeId));
            }

            Item made;
            try
            {
                made = KnownItems.TakeIn(handle, scope)!;
            }
            catch
            {
                // A class whose constructor throws leaves no item in the game that nothing holds.
                Runtime.World.DeleteItem(handle);
                throw;
            }

            if (made.Parent == null)
            {
                scope.Adopt(made);
            }

            return made;
        }

        /// <summary>Creates an item of a registered class at a place, in a scope, which ends it when it ends.</summary>
        public static T Create<T>(float x, float y, Scope scope)
            where T : Item
        {
            return (T)Create(ObjectTypes.IdOf<T>(), x, y, scope);
        }

        /// <summary>Creates an item of a type at a unit's place, in a scope, and gives it to the unit (Unit.Give): OnCreated runs, then the pick-up reactions. With a full inventory, or none, it stays on the ground there. The game's own native would make an item there with no handle to it (seen 11-02). Throws as Create at a place does.</summary>
        public static Item Create(int typeId, Unit unit, Scope scope)
        {
            var made = Create(typeId, unit.X, unit.Y, scope);
            unit.Give(made);
            return made;
        }

        /// <summary>Creates an item of a registered class for a unit; see Create with a type id.</summary>
        public static T Create<T>(Unit unit, Scope scope)
            where T : Item
        {
            return (T)Create(ObjectTypes.IdOf<T>(), unit, scope);
        }

        /// <summary>Creates an item of a type at a unit's place, in a scope, and gives it into a slot (Unit.Give with a slot): onto a taken slot the two swap. With a full inventory, or a slot the unit does not have, it stays on the ground there. The game's own native would make an item there with no handle to it (seen 11-02). Throws as Create at a place does.</summary>
        public static Item Create(int typeId, Unit unit, int slot, Scope scope)
        {
            var made = Create(typeId, unit.X, unit.Y, scope);
            unit.Give(made, slot);
            return made;
        }

        /// <summary>Creates an item of a registered class into a slot of a unit's inventory; see Create with a type id.</summary>
        public static T Create<T>(Unit unit, int slot, Scope scope)
            where T : Item
        {
            return (T)Create(ObjectTypes.IdOf<T>(), unit, slot, scope);
        }

        /// <summary>Adds a component to the item, and returns it; held by a scope, it also ends when that scope ends (decision 164).</summary>
        public T Add<T>(T component, Scope? heldBy = null)
            where T : ItemComponent => AddComponent(component, heldBy);

        /// <summary>Removes the item from the game: it ends, which runs its OnLeave. Does nothing on a default object, which is not in the game.</summary>
        public void Remove()
        {
            if (Handle != null)
            {
                End();
            }
        }

        /// <summary>Runs once, when the item comes into the game, after its starting components are added.</summary>
        protected virtual void OnCreated()
        {
        }

        /// <summary>Runs when the item leaves the game, before its components end; HasEnded is still false here. It runs once for each OnCreated: one made in a scope that had already ended, which ends at once, runs neither.</summary>
        protected virtual void OnLeave()
        {
        }

        /// <summary>Runs OnCreated; Items calls it, since a map overrides the hook as protected.</summary>
        internal void CallEnter()
        {
            OnCreated();
        }

        /// <summary>Runs when the item is picked up by a unit, before the components see it.</summary>
        /// <param name="carrierUnit">The unit that picked the item up.</param>
        public virtual void OnPickedUp(Unit carrierUnit)
        {
        }

        /// <summary>Runs when the item is dropped by a unit, before the components see it. Inside the call that drops it (Drop, UnitRemoveItem) Carrier is still the unit; for the drops the game fires after RemoveUnit it is already null (see Unit.Drop). Also run when a unit whose inventory drops its items at death dies (a footman's; a hero's keeps them), inside the kill and before the unit's OnDeath, with the unit already dead and Carrier already null.</summary>
        /// <param name="carrierUnit">The unit that dropped the item.</param>
        public virtual void OnDropped(Unit carrierUnit)
        {
        }

        /// <summary>Runs when the item goes into a unit's 3.0 equipment slots (Unit.Equip, or a player's own), after its OnPickedUp and the unit's OnItemPickedUp, before its components see it (decision 215).</summary>
        /// <param name="carrierUnit">The unit that equipped it.</param>
        public virtual void OnEquipped(Unit carrierUnit)
        {
        }

        /// <summary>Runs when the item leaves the equipment slots it was seen going into (Unit.Unequip, a player's own, or a drop), after its OnDropped and the unit's OnItemDropped, before its components see it.</summary>
        /// <param name="carrierUnit">The unit that had it equipped.</param>
        public virtual void OnUnequipped(Unit carrierUnit)
        {
        }

        /// <summary>Ends its carry, if it has one; tells the interactions package, if there is one; runs OnLeave; the components then end, and the item leaves the game. One that never came in, as one made in a scope that had ended, runs neither, as it ran no OnCreated.</summary>
        protected sealed override void OnEnd()
        {
            if (carry != null)
            {
                carry.End();
            }

            if (!entered)
            {
                return;
            }

            Hooks.CallEnding(this);
            try
            {
                OnLeave();
            }
            catch (Exception error)
            {
                Errors.Report(this, ".OnLeave", error);
            }
        }

        /// <summary>Removes the item from the game unless the game has already, and forgets it.</summary>
        internal override void Finish()
        {
            if (!IsGone)
            {
                Runtime.World.DeleteItem(Handle);
                IsGone = true;
            }

            KnownItems.Forget(this);
        }
    }
}
