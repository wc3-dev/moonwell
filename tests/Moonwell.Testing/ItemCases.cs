using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check items: their classes, their components, pick-up and drop, removal and the sweep.</summary>
    public static class ItemCases
    {
        /// <summary>Checks that the log is exactly the expected lines, in order.</summary>
        private static void ExpectLog(string[] expected, string what)
        {
            Expect.Equal(expected.Length, TestLog.Lines.Count, what + ": line count");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Equal(expected[i], TestLog.Lines[i], what + ": line " + i);
            }
        }

        /// <summary>A registered item is an object of its class, with its type id, and Of gives the same object again.</summary>
        public static void RegisteredClass(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var handle = world.NewItem(ObjectTypes.FourCC("I001"));
            var found = Item.Of(handle);
            Expect.True(found is TestOrb, "the item is a TestOrb");
            Expect.Equal(ObjectTypes.FourCC("I001"), found!.TypeId, "the type id");
            Expect.Same(found, Item.Of(handle), "the item asked for again");
        }

        /// <summary>An unregistered item is a plain Item.</summary>
        public static void FallbackClass(FakeWorld world)
        {
            Expect.Equal("Item", Names.NameOf(Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!), "an unregistered item");
        }

        /// <summary>Picking up an item runs the item's OnPickedUp, its components, then the unit's OnItemPickedUp and its components.</summary>
        public static void PickupOrder(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = world.NewItem(ObjectTypes.FourCC("I001"));
            TestLog.Lines.Clear();
            Inbound.PickedUp(hero.Handle, orb);
            ExpectLog(new string[] { "orb picked", "glow picked", "hero got orb", "tally got orb" }, "the log");
        }

        /// <summary>Dropping an item runs the item's components' OnDropped, then the unit's OnItemDropped and its components.</summary>
        public static void DropOrder(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = world.NewItem(ObjectTypes.FourCC("I001"));
            TestLog.Lines.Clear();
            Inbound.Dropped(hero.Handle, orb);
            ExpectLog(new string[] { "glow dropped", "hero dropped orb", "tally dropped orb" }, "the log");
        }

        /// <summary>The runtime listens for pick-ups and drops from its start, before any item is taken in, since keeping an item's carrier needs them and listening must not begin in code that only one machine runs.</summary>
        public static void Listens(FakeWorld world)
        {
            Expect.True(world.Listening.Contains(GameEvent.PickUp), "PickUp is listened for from the start");
            Expect.True(world.Listening.Contains(GameEvent.Drop), "Drop is listened for from the start");
        }

        /// <summary>An item that vanishes is ended by the sweep, and the game is not asked to remove it.</summary>
        public static void SweepDetectsRemoval(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var handle = world.NewItem(ObjectTypes.FourCC("I001"));
            var orb = Item.Of(handle)!;
            world.VanishItem(handle);
            world.Advance(0.3f);
            Expect.True(orb.HasEnded, "the vanished item has ended");
            Expect.True(orb.IsGone, "the vanished item is gone");
            Expect.Equal(0, world.RemovedItems.Count, "the items the game was asked to remove");
        }

        /// <summary>An item created for an owner has that owner, and is removed from the game when the owner ends.</summary>
        public static void OwnedByOwner(FakeWorld world)
        {
            var log = new List<string>();
            var owner = new TestScope("owner", log);
            var made = Item.Create(ObjectTypes.FourCC("ofoo"), 0f, 0f, owner);
            Expect.Same(owner, made.Parent, "the owner of the item");
            owner.End();
            Expect.Equal(1, world.RemovedItems.Count, "the items the game was asked to remove");
            Expect.Same(made.Handle, world.RemovedItems[0], "the handle removed");
        }

        /// <summary>An item of a registered class is created by its class, as a unit is.</summary>
        public static void CreateOfClass(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I002"), () => new TestOrb());
            var orb = Item.Create<TestOrb>(5.0f, 6.0f, Game.Instance);
            Expect.True(orb.Has<OrbGlow>(), "the orb has its starting component");
            Expect.Near(5.0f, orb.X, "the orb's x");
            Expect.Near(6.0f, orb.Y, "the orb's y");
            Expect.Equal(ObjectTypes.FourCC("I002"), world.ItemTypeId(orb.Handle), "the orb's type in the game");
        }

        /// <summary>Item.InRange and Item.InRect list the items on the ground by their place, leave out a carried item, a gone one and one the filter refuses, and a negative radius or a flipped rect finds nothing.</summary>
        public static void InRangeAndRect(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("ofoo");
            var near = Item.Create(type, 100f, 100f, Game.Instance);
            var edge = Item.Create(type, 300f, 0f, Game.Instance);
            var far = Item.Create(type, 1000f, 0f, Game.Instance);
            var corner = Item.Create(type, 250f, 250f, Game.Instance);
            var held = Item.Create(type, 10f, 10f, Game.Instance);
            var gone = Item.Create(type, 20f, 20f, Game.Instance);
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.True(unit.Give(held), "the item is carried");
            gone.Remove();

            var found = Item.InRange(0f, 0f, 300f);
            Expect.Equal(2, found.Count, "within 300 of the origin: the near one and the one at the edge, not the corner (354)");
            Expect.True(found.Contains(near), "the near one is in");
            Expect.True(found.Contains(edge), "the one at the edge is in");

            var filled = new List<Item> { far };
            Expect.Equal(1, Item.InRange(0f, 0f, 300f, filled, item => item == near), "the filter keeps the ones it accepts");
            Expect.Same(near, filled[0], "the list was cleared first");

            Expect.Equal(0, Item.InRange(0f, 0f, -1f).Count, "a negative radius");
            var rect = Item.InRect(50f, 50f, 260f, 260f);
            Expect.Equal(2, rect.Count, "the rect holds the near one and the corner");
            Expect.True(rect.Contains(corner) && rect.Contains(near), "the corner and the near one");
            Expect.Equal(1, Item.InRect(300f, 0f, 300f, 0f).Count, "a rect with no area holds what lies on it");
            Expect.Equal(0, Item.InRect(260f, 260f, 50f, 50f).Count, "a flipped rect");
            Expect.Equal(1, Item.InRange(1000f, 0f, 0f).Count, "a radius of 0 finds an item right at the place");
        }

        /// <summary>An item's name is its type's, read inside Local.For, and empty once the item is gone.</summary>
        public static void ItemName(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("ofoo");
            world.SetObjectName(type, "Potion");
            var made = Item.Create(type, 0f, 0f, Game.Instance);
            var seen = "";
            Local.For(Player.Get(0), () => seen = made.Name);
            Expect.Equal("Potion", seen, "the item's name");
            made.Name = "Elixir";
            Local.For(Player.Get(0), () => seen = made.Name);
            Expect.Equal("Elixir", seen, "renamed, this item only");
            Local.For(Player.Get(0), () => seen = ObjectTypes.NameOf(type));
            Expect.Equal("Potion", seen, "the type keeps its name");
            made.Remove();
            Local.For(Player.Get(0), () => seen = made.Name);
            Expect.Equal("", seen, "empty once gone");
        }

        /// <summary>An item's tooltip and extended tooltip are its type's until set, read inside Local.For, set for this item only, kept by the simulation through a pick-up, a drop and a change of charges, and empty once the item is gone.</summary>
        public static void ItemTooltips(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("ofoo");
            world.SetTypeValue(type, "utip", "Purchase Ring");
            world.SetTypeValue(type, "utub", "A ring.");
            var made = Item.Create(type, 0f, 0f, Game.Instance);
            var other = Item.Create(type, 10f, 0f, Game.Instance);
            var seen = "";
            Local.For(Player.Get(0), () => seen = made.TooltipText + "|" + made.TooltipExtendedText);
            Expect.Equal("Purchase Ring|A ring.", seen, "its type's until set");
            made.TooltipText = "Ring of Embers";
            made.TooltipExtendedText = "+4 Strength";
            Local.For(Player.Get(0), () => seen = made.TooltipText + "|" + made.TooltipExtendedText);
            Expect.Equal("Ring of Embers|+4 Strength", seen, "set");
            Local.For(Player.Get(0), () => seen = other.TooltipText + "|" + other.TooltipExtendedText);
            Expect.Equal("Purchase Ring|A ring.", seen, "this item only");
            Expect.Equal("tooltip", world.ItemCalls[world.ItemCalls.Count - 2], "the call for the tooltip");
            Expect.Equal("tooltip extended", world.ItemCalls[world.ItemCalls.Count - 1], "the call for the extended tooltip");

            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            hero.Give(made);
            made.Charges = 3;
            Local.For(Player.Get(0), () => seen = made.TooltipText);
            Expect.Equal("Ring of Embers", seen, "after a pick-up and a change of charges");
            hero.Drop(made);
            Local.For(Player.Get(0), () => seen = made.TooltipExtendedText);
            Expect.Equal("+4 Strength", seen, "after a drop");

            made.Remove();
            Local.For(Player.Get(0), () => seen = made.TooltipText + "|" + made.TooltipExtendedText);
            Expect.Equal("|", seen, "empty once gone");
            made.TooltipText = "Again";
            Local.For(Player.Get(0), () => seen = made.TooltipText);
            Expect.Equal("", seen, "a set on a gone item does nothing");
        }

        /// <summary>A hero's inventory: Give puts an item in the first free slot, ItemIn reads a slot (0-based), Drop takes the item out, and the pick-up and the drop come back through the game's events, once each.</summary>
        public static void Inventory(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            Expect.Equal(6, hero.InventorySize, "the inventory size");
            Expect.True(hero.ItemIn(0) == null, "slot 0 before");
            TestLog.Lines.Clear();

            Expect.True(hero.Give(orb), "the game accepts the item");

            ExpectLog(new string[] { "orb picked", "glow picked", "hero got orb", "tally got orb" }, "the log after Give");
            Expect.Same(orb, hero.ItemIn(0), "slot 0 after Give");
            Expect.True(hero.ItemIn(1) == null, "slot 1 after Give");
            TestLog.Lines.Clear();

            hero.Drop(orb);

            ExpectLog(new string[] { "glow dropped", "hero dropped orb", "tally dropped orb" }, "the log after Drop");
            Expect.True(hero.ItemIn(0) == null, "slot 0 after Drop");
        }

        /// <summary>Give gives the game's answer when the inventory is full, and ItemIn gives null and does not ask the game for a slot the inventory does not have.</summary>
        public static void InventoryLimits(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetInventorySize(handle, 1);
            var unit = Unit.Of(handle)!;
            var first = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var second = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;

            Expect.Equal(1, unit.InventorySize, "the inventory size");
            Expect.True(unit.Give(first), "the first item fits");
            Expect.True(!unit.Give(second), "the second item does not");
            Expect.Same(first, unit.ItemIn(0), "slot 0");

            world.ItemSlotReads = 0;
            Expect.True(unit.ItemIn(1) == null, "slot 1 is out of range");
            Expect.True(unit.ItemIn(-1) == null, "slot -1 is out of range");
            Expect.True(unit.ItemIn(6) == null, "slot 6 is out of range");
            Expect.Equal(0, world.ItemSlotReads, "slots read from the game");
        }

        /// <summary>A removed unit has the last inventory size read, no items, takes no item and drops none; a removed item is not given. The game is not called.</summary>
        public static void InventoryGone(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            var carried = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var spare = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var lost = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var lostItem = Item.Of(lost)!;
            var holder = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.Equal(6, unit.InventorySize, "the inventory size read");
            Expect.True(unit.Give(carried), "the item fits");
            world.VanishItem(lost);
            world.Advance(0.3f);
            Expect.True(lostItem.IsGone, "the sweep found the item gone");
            world.InventoryCalls.Clear();

            Expect.True(!holder.Give(lostItem), "a removed item is not given");
            holder.Drop(lostItem);
            Expect.Equal(0, world.InventoryCalls.Count, "no inventory call for a removed item");

            unit.Remove();
            world.GoneCalls = 0;
            world.ItemSlotReads = 0;

            Expect.Equal(6, unit.InventorySize, "the last inventory size");
            Expect.True(unit.ItemIn(0) == null, "no item in a removed unit");
            Expect.True(!unit.Give(spare), "a removed unit takes no item");
            unit.Drop(carried);
            Expect.Equal(0, world.InventoryCalls.Count, "no inventory call for the removed unit");
            Expect.Equal(0, world.ItemSlotReads, "no slot read for the removed unit");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone unit");
        }

        /// <summary>An item's charges are the game's: read and set, and a set keeps what was given.</summary>
        public static void Charges(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(handle)!;
            Expect.Equal(1, item.Charges, "the charges before");

            item.Charges = 5;

            Expect.Equal(5, item.Charges, "the new charges");
            Expect.Equal(5, world.ChargesOf(handle), "the game's charges");
            Expect.Equal(1, world.ItemCalls.Count, "calls that changed the item");
            Expect.Equal("charges 5", world.ItemCalls[0], "the call");

            item.Charges = 0;
            Expect.Equal(0, item.Charges, "the charges used up");
        }

        /// <summary>A perishable flask that logs when it leaves.</summary>
        private sealed class UsedUpFlask : Item
        {
            protected override void OnLeave() => TestLog.Lines.Add("flask left");
        }

        /// <summary>The world the flask user reads the game's type id from.</summary>
        private static FakeWorld? flaskWorld;

        /// <summary>A unit that logs what the item it used reads inside OnItemUsed, the game's type id too.</summary>
        private sealed class FlaskUser : Unit
        {
            public override void OnItemUsed(Item item) => TestLog.Lines.Add("used " + (item.IsGone ? "gone" : "here") + " charges " + item.Charges + (flaskWorld!.ItemTypeId(item.Handle) != 0 ? " type set" : " type 0"));
        }

        /// <summary>A perishable item whose last charge a use takes is, inside OnItemUsed, still there with 0 charges and its type id set, as the game has it (seen 12-14); right after the call it is gone, and its OnLeave runs then, not before the use's reactions are done; an item with 2 charges used once reads 1, and one that is not perishable stays with 0 charges.</summary>
        public static void LastUseOfAPerishableItem(FakeWorld world)
        {
            flaskWorld = world;
            var itemType = ObjectTypes.FourCC("I0lu");
            var keptType = ObjectTypes.FourCC("I0lk");
            var unitType = ObjectTypes.FourCC("h0lu");
            ObjectTypes.Item(itemType, () => new UsedUpFlask());
            ObjectTypes.Unit(unitType, () => new FlaskUser());
            world.SetTypeValue(itemType, "iuse", 2);
            world.SetTypeValue(itemType, "iper", true);
            world.SetTypeValue(keptType, "iuse", 1);
            world.SetTypeValue(keptType, "iper", false);
            var user = Unit.Of(world.NewUnit(unitType, slot: 0))!;
            var flask = Item.Of(world.NewItem(itemType))!;
            var kept = Item.Of(world.NewItem(keptType))!;
            world.GiveItem(user.Handle, flask.Handle);
            world.GiveItem(user.Handle, kept.Handle);
            TestLog.Lines.Clear();

            Expect.True(user.UseItem(flask), "the first use");
            ExpectLog(new string[] { "used here charges 1 type set" }, "the first use");
            Expect.True(!flask.IsGone, "a charge is left");
            Expect.Equal(1, flask.Charges, "one charge left");

            TestLog.Lines.Clear();
            Expect.True(user.UseItem(flask), "the last use");
            ExpectLog(new string[] { "used here charges 0 type set", "flask left" }, "the last use: still there inside the event, gone after it");
            Expect.Equal(0, world.ItemTypeId(flask.Handle), "the game's type id after the call");
            Expect.True(flask.IsGone, "gone right after the call");
            Expect.Equal(0, flask.Charges, "no charges after the call");

            TestLog.Lines.Clear();
            Expect.True(user.UseItem(kept), "a use of one that is not perishable");
            ExpectLog(new string[] { "used here charges 0 type set" }, "the item that stays");
            Expect.True(!kept.IsGone, "it is not gone after the call");
            world.Advance(1.0f);
            Expect.True(!kept.IsGone, "it is not gone a second later");
            Expect.Equal(0, kept.Charges, "its charges are 0");
            ExpectLog(new string[] { "used here charges 0 type set" }, "nothing more for the item that stays");
        }
        /// <summary>An item's player is the game's: read and set, and the item's colour is left alone.</summary>
        public static void PlayerOf(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(handle)!;
            Expect.Equal(world.NeutralPassive, item.Owner.Slot, "the player before: neutral passive's");

            item.Owner = Player.Get(3);

            Expect.Equal(3, item.Owner.Slot, "the new player");
            Expect.Equal(3, world.SlotOf(world.ItemOwnerOf(handle)), "the game's player");
            Expect.Equal("owner 3 False", world.ItemCalls[0], "the call keeps the colour");
        }

        /// <summary>A pick-up gives the item the carrier's player before the reactions see it, colour left alone, and a drop leaves it; the game itself changes neither (seen 11-02).</summary>
        public static void OwnerFollowsThePickUp(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new OwnerWatch());
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), 4))!;
            var watch = (OwnerWatch)Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            Expect.Equal(world.NeutralPassive, watch.Owner.Slot, "the player before: neutral passive's");

            unit.Give(watch);

            Expect.Equal(4, watch.OwnerAtPickup, "the player seen in OnPickedUp");
            Expect.Equal(4, watch.Owner.Slot, "the player after the pick-up");
            Expect.Equal("owner 4 False", world.ItemCalls[0], "the call keeps the colour");

            unit.Drop(watch);

            Expect.Equal(4, watch.Owner.Slot, "the player after the drop");
        }

        /// <summary>The owner follows every pick-up, also of an item and a unit Moonwell has not taken in, so the item reads right once it is.</summary>
        public static void OwnerFollowsAnUnseenPickUp(FakeWorld world)
        {
            var unit = world.NewUnit(ObjectTypes.FourCC("hfoo"), 5);
            var item = world.NewItem(ObjectTypes.FourCC("ofoo"));

            world.GiveItem(unit, item);

            Expect.Equal(5, world.SlotOf(world.ItemOwnerOf(item)), "the game's player");
            Expect.Equal(5, Item.Of(item)!.Owner.Slot, "the player once taken in");
        }

        /// <summary>An item given from one player's unit to another's becomes the new carrier's player's.</summary>
        public static void OwnerFollowsANewCarrier(FakeWorld world)
        {
            var first = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), 1))!;
            var second = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), 2))!;
            var item = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            first.Give(item);

            second.Give(item);

            Expect.Same(second, item.Carrier, "the new carrier");
            Expect.Equal(2, item.Owner.Slot, "the new carrier's player");
        }

        /// <summary>An item is created at its place; X and Y read it, and PlaceAt moves it.</summary>
        public static void Position(FakeWorld world)
        {
            var item = Item.Create(ObjectTypes.FourCC("ofoo"), 100.5f, -50.0f, Game.Instance);
            Expect.Near(100.5f, item.X, "x at creation");
            Expect.Near(-50.0f, item.Y, "y at creation");

            item.PlaceAt(-300.0f, 64.25f);

            Expect.Near(-300.0f, item.X, "the new x");
            Expect.Near(64.25f, item.Y, "the new y");
            Expect.Equal(1, world.ItemCalls.Count, "calls that changed the item");
            Expect.Equal("move", world.ItemCalls[0], "the call");
        }

        /// <summary>PlaceAt keeps the place the game gives, not the one asked (the game snaps it, seen 10-21), also as the last place once the game has removed the item.</summary>
        public static void PlaceAtKeepsThePlaceTheGameGives(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(handle)!;
            world.ItemLandsAt = new float[] { 3312.0f, 40.0f };

            item.PlaceAt(5000.0f, 40.0f);

            // Nothing read in between: the last place is the one PlaceAt stored.
            world.VanishItem(handle);
            world.Advance(0.3f);

            Expect.True(item.IsGone, "the sweep found the item gone");
            Expect.Near(3312.0f, item.X, "the last x of the removed item");
            Expect.Near(40.0f, item.Y, "the last y of the removed item");

            var other = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            other.PlaceAt(5000.0f, 41.0f);
            Expect.Near(3312.0f, other.X, "the x the game gives");
            Expect.Near(40.0f, other.Y, "the y the game gives");
        }

        /// <summary>An item the game removed but the sweep has not found reads 0 (seen 10-21): PlaceAt then does not overwrite the last place with that 0.</summary>
        public static void PlaceAtOnARemovedItemKeepsTheLastPlace(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(handle)!;
            item.PlaceAt(120.0f, 45.0f);

            world.VanishItem(handle);
            Expect.True(!item.IsGone, "the sweep has not found the item yet");
            item.PlaceAt(5000.0f, 41.0f);
            world.Advance(0.3f);

            Expect.True(item.IsGone, "the sweep found the item gone");
            Expect.Near(120.0f, item.X, "the last x");
            Expect.Near(45.0f, item.Y, "the last y");
        }

        /// <summary>The carrier is the unit that picked the item up, until a drop; an item nobody has picked up has none.</summary>
        public static void Carrier(FakeWorld world)
        {
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            Expect.True(!orb.IsCarried, "carried before");
            Expect.True(orb.Carrier == null, "no carrier before");

            hero.Give(orb);

            Expect.True(orb.IsCarried, "carried after Give");
            Expect.Same(hero, orb.Carrier, "the carrier after Give");

            hero.Drop(orb);

            Expect.True(!orb.IsCarried, "carried after Drop");
            Expect.True(orb.Carrier == null, "no carrier after Drop");
        }

        /// <summary>The carrier is already set when the item's own OnPickedUp runs, and inside OnDropped it is still the unit: the game takes the item out of the slot after the drop event (seen 10-21), and after it the item has no carrier.</summary>
        public static void CarrierInHooks(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var watch = (CarrierWatch)Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;

            hero.Give(watch);
            Expect.Same(hero, watch.CarrierAtPickup, "the carrier seen in OnPickedUp");

            hero.Drop(watch);
            Expect.True(watch.DropSeen, "OnDropped ran");
            Expect.Same(hero, watch.CarrierAtDrop, "the carrier seen in OnDropped");
            Expect.True(watch.Carrier == null, "no carrier after the drop");
        }

        /// <summary>A carrier that is not a hero drops its item when it dies (seen 11-02), so the item has no carrier then.</summary>
        public static void CarrierDies(FakeWorld world)
        {
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            hero.Give(orb);
            Expect.Same(hero, orb.Carrier, "the carrier before the death");

            hero.Kill();

            Expect.True(orb.Carrier == null, "no carrier after the carrier died");
            Expect.True(!orb.IsCarried, "not carried after the carrier died");
        }

        /// <summary>An item Moonwell never saw picked up has no carrier, even when ItemIn finds it in a slot; a carrier the game has removed carries nothing.</summary>
        public static void CarrierUnseen(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            var placed = world.NewItem(ObjectTypes.FourCC("ofoo"));
            world.PutInSlot(handle, 0, placed);

            var found = unit.ItemIn(0)!;

            Expect.True(found.Carrier == null, "no carrier for an item never seen picked up");

            var given = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            unit.Give(given);
            Expect.Same(unit, given.Carrier, "the carrier after Give");

            unit.Remove();

            Expect.True(given.Carrier == null, "no carrier once the carrier is gone");
            Expect.True(!given.IsCarried, "not carried once the carrier is gone");
        }

        /// <summary>The drop the game fires when an item only moves between slots does not make the item uncarried: Carrier asks the game whether the unit still has it.</summary>
        public static void CarrierSlotMove(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            var watch = (CarrierWatch)Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            unit.Give(watch);
            watch.DropSeen = false;

            world.MoveItemSlot(handle, watch.Handle, 3);

            Expect.True(watch.DropSeen, "the game fired a drop for the move");
            Expect.Same(unit, watch.CarrierAtDrop, "the carrier seen in OnDropped for a move");
            Expect.Same(unit, watch.Carrier, "the carrier after the move");
            Expect.True(watch.IsCarried, "carried after the move");

            unit.Drop(watch);

            Expect.True(watch.Carrier == null, "no carrier after a real drop");
        }

        /// <summary>A hero that dies keeps its items (seen 10-21), so they stay carried and no drop event runs.</summary>
        public static void CarrierHeroDies(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = (CarrierWatch)Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            hero.Give(orb);

            hero.Kill();

            Expect.Same(hero, orb.Carrier, "the hero still carries the item");
            Expect.Same(orb, hero.ItemIn(0), "the item is still in the slot");
            Expect.True(!orb.DropSeen, "no drop event");
        }

        /// <summary>A unit whose inventory drops its items at death (a footman's) drops them inside the kill and before the death event, each with a drop event while the unit is already dead (seen 11-02), so the drop reactions run before OnDeath, with no carrier, and the item lands where the unit died.</summary>
        public static void DyingUnitDropsBeforeItsDeath(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("U001"), () => new Dummy());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new DropLog("orb"));
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("U001")))!;
            unit.PlaceAt(70.0f, 80.0f);
            var orb = Item.Create(ObjectTypes.FourCC("I001"), 5.0f, 6.0f, Game.Instance);
            unit.Give(orb);
            TestLog.Lines.Clear();

            unit.Kill();

            ExpectLog(new string[] { "dropped orb no carrier", "dummy died", "dummy comp died" }, "the log");
            Expect.True(orb.Carrier == null, "no carrier after the death");
            Expect.True(unit.ItemIn(0) == null, "the slot is empty");
            Expect.Near(70.0f, orb.X, "the item lies at the unit's x");
            Expect.Near(80.0f, orb.Y, "the item lies at the unit's y");
        }

        /// <summary>Inside the drop reactions of a dying unit's item the game still counts the item as held (IsItemOwned, seen 11-02), so X and Y read the dead unit's place, where the item then lands.</summary>
        public static void DyingUnitsItemReadsItsPlaceWhenDropped(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var watch = (CarrierWatch)Item.Create(ObjectTypes.FourCC("I001"), 5.0f, 6.0f, Game.Instance);
            unit.Give(watch);
            unit.PlaceAt(300.0f, 400.0f);

            unit.Kill();

            Expect.True(watch.DropSeen, "OnDropped ran");
            Expect.Near(300.0f, watch.XAtDrop, "x inside OnDropped");
            Expect.Near(400.0f, watch.YAtDrop, "y inside OnDropped");
        }

        /// <summary>A dying unit's items drop last slot first, as the game drops them (seen 11-02).</summary>
        public static void DyingUnitDropsLastSlotFirst(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new DropLog("first"));
            ObjectTypes.Item(ObjectTypes.FourCC("I002"), () => new DropLog("second"));
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unit.Give(Item.Create(ObjectTypes.FourCC("I001"), 0.0f, 0.0f, Game.Instance));
            unit.Give(Item.Create(ObjectTypes.FourCC("I002"), 0.0f, 0.0f, Game.Instance));
            TestLog.Lines.Clear();

            unit.Kill();

            ExpectLog(new string[] { "dropped second no carrier", "dropped first no carrier" }, "the log");
        }

        /// <summary>While a unit carries an item, X and Y read the unit's place, though the game keeps where the item lay (seen 11-02); a drop puts it at the unit's place.</summary>
        public static void PlaceFollowsTheCarrier(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unit.PlaceAt(100.0f, 200.0f);
            var item = Item.Create(ObjectTypes.FourCC("ofoo"), 5.0f, 6.0f, Game.Instance);

            unit.Give(item);

            Expect.Near(100.0f, item.X, "x once given");
            Expect.Near(200.0f, item.Y, "y once given");

            unit.PlaceAt(300.0f, 400.0f);

            Expect.Near(300.0f, item.X, "x after the carrier moved");
            Expect.Near(400.0f, item.Y, "y after the carrier moved");

            unit.Drop(item);

            Expect.Near(300.0f, item.X, "x after the drop");
            Expect.Near(400.0f, item.Y, "y after the drop");
        }

        /// <summary>An item in the 3.0 bag or equipment slots has no carrier, as the unit does not count it, but X and Y still follow the unit that picked it up.</summary>
        public static void PlaceInTheBagFollowsTheHolder(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("H001"), hero: true);
            var hero = Unit.Of(handle)!;
            hero.PlaceAt(100.0f, 200.0f);
            var item = Item.Create(ObjectTypes.FourCC("ofoo"), 5.0f, 6.0f, Game.Instance);

            world.PutInBag(handle, item.Handle);
            hero.PlaceAt(300.0f, 400.0f);

            Expect.True(item.Carrier == null, "no carrier in the bag");
            Expect.Near(300.0f, item.X, "x in the bag");
            Expect.Near(400.0f, item.Y, "y in the bag");
        }

        /// <summary>An item Moonwell never saw picked up reads the game's place, where it lay before.</summary>
        public static void PlaceOfAnUnseenPickUpIsTheGames(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.PlaceAt(100.0f, 200.0f);
            var placed = world.SpawnItem(ObjectTypes.FourCC("ofoo"), 5.0f, 6.0f);
            world.PutInSlot(handle, 0, placed);

            var found = unit.ItemIn(0)!;

            Expect.Near(5.0f, found.X, "the game's x");
            Expect.Near(6.0f, found.Y, "the game's y");
        }

        /// <summary>RemoveUnit takes the items out of the unit at once, but the drop events come after the call (seen 10-21), when the unit no longer has the item; the items are removed with the unit.</summary>
        public static void RemovedUnitDropsAfterTheCall(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var handle = world.NewUnit(ObjectTypes.FourCC("H001"), hero: true);
            var hero = Unit.Of(handle)!;
            var watch = (CarrierWatch)Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            hero.Give(watch);
            Expect.Same(hero, watch.Carrier, "carried before");

            world.DeleteUnit(handle);

            Expect.True(!watch.DropSeen, "no drop event inside the call");
            Expect.True(watch.Carrier == null, "the unit no longer has the item");

            world.Advance(0.1f);

            Expect.True(watch.DropSeen, "the drop event came after the call");
            Expect.True(watch.CarrierAtDrop == null, "the unit has no item at the event");
            Expect.Equal(0, world.ItemTypeId(watch.Handle), "the item is removed with the unit");
            world.Advance(0.3f);
            Expect.True(watch.IsGone, "the sweep finds the item gone");
        }

        /// <summary>Give into a slot picks the item up, with its reactions run once, and moves it into that slot, which the game does with no event (seen 11-02).</summary>
        public static void GiveIntoASlot(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            TestLog.Lines.Clear();

            Expect.True(hero.Give(orb, 3), "the answer");

            ExpectLog(new string[] { "orb picked", "glow picked", "hero got orb", "tally got orb" }, "the log");
            Expect.Same(orb, hero.ItemIn(3), "slot 3");
            Expect.True(hero.ItemIn(0) == null, "slot 0");
        }

        /// <summary>Give into a taken slot swaps the two, as the game's slot native does (seen 11-02).</summary>
        public static void GiveIntoATakenSlotSwaps(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var first = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var second = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            unit.Give(first);

            Expect.True(unit.Give(second, 0), "the answer");

            Expect.Same(second, unit.ItemIn(0), "slot 0");
            Expect.Same(first, unit.ItemIn(1), "slot 1");
        }

        /// <summary>Give into a slot of an item the unit holds only moves it: the game fires no event for that (seen 11-02).</summary>
        public static void GiveAHeldItemIntoASlot(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            hero.Give(orb);
            TestLog.Lines.Clear();

            Expect.True(hero.Give(orb, 4), "the answer");

            Expect.Equal(0, TestLog.Lines.Count, "no reactions");
            Expect.Same(orb, hero.ItemIn(4), "slot 4");
            Expect.True(hero.ItemIn(0) == null, "slot 0");
        }

        /// <summary>Give into a slot the inventory does not have, or of a full inventory, answers false and asks the game nothing, so the item stays where it is.</summary>
        public static void GiveIntoASlotRefused(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetInventorySize(handle, 2);
            var unit = Unit.Of(handle)!;
            var item = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;

            Expect.True(!unit.Give(item, 2), "slot 2 of two");
            Expect.True(!unit.Give(item, -1), "slot -1");
            unit.Give(Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!);
            unit.Give(Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!);
            world.InventoryCalls.Clear();

            Expect.True(!unit.Give(item, 0), "a slot of a full inventory");
            Expect.Equal(0, world.InventoryCalls.Count, "the calls to the game");
            Expect.True(!item.IsCarried, "the item is not carried");
        }

        /// <summary>Item.Create for a unit makes the item at the unit's place, in the scope, and gives it: OnCreated runs, then the pick-up reactions.</summary>
        public static void CreateForAUnit(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I002"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            TestLog.Lines.Clear();

            var orb = Item.Create<TestOrb>(hero, Game.Instance);

            ExpectLog(new string[] { "orb picked", "glow picked", "hero got orb", "tally got orb" }, "the log");
            Expect.Same(orb, hero.ItemIn(0), "slot 0");
            Expect.Same(Game.Instance, orb.Parent, "the scope");
        }

        /// <summary>Item.Create for a unit with a full inventory leaves the item at the unit's place, not carried; the game's own native would make one and give back no handle (seen 11-02).</summary>
        public static void CreateForAFullUnit(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetInventorySize(handle, 0);
            var unit = Unit.Of(handle)!;
            unit.PlaceAt(70.0f, 80.0f);

            var made = Item.Create(ObjectTypes.FourCC("ofoo"), unit, Game.Instance);

            Expect.True(!made.IsCarried, "not carried");
            Expect.Near(70.0f, made.X, "the unit's x");
            Expect.Near(80.0f, made.Y, "the unit's y");
        }

        /// <summary>Item.Create into a slot puts the item in that slot; into a taken one it swaps, as Give into a slot does.</summary>
        public static void CreateIntoASlot(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I002"), () => new TestOrb());
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;

            var orb = Item.Create<TestOrb>(unit, 2, Game.Instance);
            var other = Item.Create(ObjectTypes.FourCC("ofoo"), unit, 2, Game.Instance);

            Expect.Same(other, unit.ItemIn(2), "slot 2");
            Expect.Same(orb, unit.ItemIn(0), "slot 0");
        }

        /// <summary>Giving an item to a full inventory, or to a unit without one, answers false and fires no event; the item stays where it is (seen 10-21).</summary>
        public static void GiveFullInventory(FakeWorld world)
        {
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new CarrierWatch());
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetInventorySize(handle, 1);
            var unit = Unit.Of(handle)!;
            Expect.True(unit.Give(Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!), "the first item fits");
            var watch = (CarrierWatch)Item.Create(ObjectTypes.FourCC("I001"), 9.0f, 8.0f, Game.Instance);
            world.InventoryCalls.Clear();

            Expect.True(!unit.Give(watch), "the full inventory answers false");

            Expect.True(watch.CarrierAtPickup == null && watch.Carrier == null, "no pick-up event");
            Expect.True(!watch.DropSeen, "no drop event");
            Expect.Equal(0, world.InventoryCalls.Count, "nothing changed");
            Expect.Near(9.0f, watch.X, "the item stays on the ground");

            var bare = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetInventorySize(bare, 0);
            Expect.True(!Unit.Of(bare)!.Give(watch), "a unit without an inventory answers false");
            Expect.True(watch.Carrier == null, "no carrier");
        }

        /// <summary>Giving an item the unit already holds fires a drop and then a pick-up, and the item keeps its slot (seen 10-21).</summary>
        public static void GiveHeldItemAgain(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            hero.Give(orb);
            TestLog.Lines.Clear();

            Expect.True(hero.Give(orb), "the game accepts the item again");

            ExpectLog(new string[] { "glow dropped", "hero dropped orb", "tally dropped orb", "orb picked", "glow picked", "hero got orb", "tally got orb" }, "the log");
            Expect.Same(orb, hero.ItemIn(0), "the item keeps slot 0");
            Expect.True(hero.ItemIn(1) == null, "no second slot used");
            Expect.Same(hero, orb.Carrier, "still carried");
        }

        /// <summary>A freed slot is filled first (seen 10-21).</summary>
        public static void FreedSlotFirst(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var a = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var b = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var c = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            unit.Give(a);
            unit.Give(b);

            unit.Drop(a);
            unit.Give(c);

            Expect.Same(c, unit.ItemIn(0), "slot 0 is filled again");
            Expect.Same(b, unit.ItemIn(1), "slot 1");
        }

        /// <summary>The player an item had when Moonwell took it in is what it gives if the game removes it before anyone reads it; an item the game gives no owner for belongs to the neutral passive player.</summary>
        public static void PlayerGoneBeforeRead(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            world.SetItemOwner(handle, world.PlayerAt(3));
            var swept = Item.Of(handle)!;
            world.VanishItem(handle);
            world.Advance(0.3f);
            Expect.True(swept.IsGone, "the sweep found the item gone");
            Expect.Equal(3, swept.Owner.Slot, "the player it had when taken in");

            var ownerless = world.NewItem(ObjectTypes.FourCC("ofoo"));
            world.LoseItemOwner(ownerless);
            var neutral = Item.Of(ownerless)!;
            Expect.Equal(world.NeutralPassiveSlot(), neutral.Owner.Slot, "no owner given: the neutral passive player");
        }

        /// <summary>A removed item gives the last charges, player and place read or set, has no carrier, changes nothing and asks the game nothing.</summary>
        public static void ItemGoneReadsLast(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var swept = Item.Of(handle)!;
            swept.Charges = 4;
            swept.Owner = Player.Get(2);
            swept.PlaceAt(10.0f, 20.0f);
            Expect.Equal(4, swept.Charges, "read: charges");
            Expect.Near(10.0f, swept.X, "read: x");
            Expect.Near(20.0f, swept.Y, "read: y");
            Expect.Equal(2, swept.Owner.Slot, "read: player");
            var carrier = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), 2))!;
            carrier.Give(swept);
            Expect.True(swept.IsCarried, "carried before the removal");
            var calls = world.ItemCalls.Count;

            world.VanishItem(handle);
            world.Advance(0.3f);
            Expect.True(swept.IsGone, "the sweep found the item gone");
            world.GoneCalls = 0;
            Expect.Equal(4, swept.Charges, "swept: charges");
            Expect.Equal(2, swept.Owner.Slot, "swept: player");
            Expect.Near(10.0f, swept.X, "swept: x");
            Expect.Near(20.0f, swept.Y, "swept: y");
            Expect.True(swept.Carrier == null, "swept: no carrier");
            Expect.True(!swept.IsCarried, "swept: not carried");
            ExpectNoCalls(world, swept, calls, "swept");

            var removed = Item.Create(ObjectTypes.FourCC("ofoo"), 5.0f, 6.0f, Game.Instance);
            removed.Charges = 7;
            Expect.Equal(7, removed.Charges, "removed: charges read");
            Expect.Near(5.0f, removed.X, "removed: x read");
            Expect.Near(6.0f, removed.Y, "removed: y read");
            removed.Remove();
            world.GoneCalls = 0;
            calls = world.ItemCalls.Count;
            Expect.Equal(7, removed.Charges, "removed: charges");
            Expect.Near(5.0f, removed.X, "removed: x");
            Expect.Near(6.0f, removed.Y, "removed: y");
            ExpectNoCalls(world, removed, calls, "removed");

            // Values set and never read: the setters keep them, so they are what a gone item gives.
            var unread = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            unread.Charges = 9;
            unread.Owner = Player.Get(4);
            unread.PlaceAt(1.5f, 2.5f);
            unread.Remove();
            Expect.Equal(9, unread.Charges, "unread: charges");
            Expect.Equal(4, unread.Owner.Slot, "unread: player");
            Expect.Near(1.5f, unread.X, "unread: x");
            Expect.Near(2.5f, unread.Y, "unread: y");
        }

        /// <summary>Sets every member of a gone item and checks that the game was neither asked nor told.</summary>
        private static void ExpectNoCalls(FakeWorld world, Item item, int calls, string what)
        {
            item.Charges = 99;
            item.Owner = Player.Get(5);
            item.PlaceAt(500.0f, 600.0f);
            Expect.Equal(calls, world.ItemCalls.Count, what + ": calls that changed the item");
            Expect.Equal(0, world.GoneCalls, what + ": calls to the game for the gone item");
        }


        /// <summary>The game removes an item and its place and charges read 0 before the sweep finds it (seen 10-21): the last place and charges stay.</summary>
        public static void GoneBeforeSweep(FakeWorld world)
        {
            var handle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(handle)!;
            item.Charges = 4;
            item.PlaceAt(10.0f, 20.0f);
            Expect.Equal(4, item.Charges, "charges read");
            Expect.Near(10.0f, item.X, "x read");
            Expect.Near(20.0f, item.Y, "y read");

            world.VanishItem(handle);

            Expect.True(!item.IsGone, "the sweep has not run");
            Expect.Equal(4, item.Charges, "charges before the sweep");
            Expect.Near(10.0f, item.X, "x before the sweep");
            Expect.Near(20.0f, item.Y, "y before the sweep");
            world.Advance(0.3f);
            Expect.True(item.IsGone, "the sweep found the item gone");
            Expect.Equal(4, item.Charges, "charges after the sweep");
            Expect.Near(10.0f, item.X, "x after the sweep");
        }

        /// <summary>An item of a class registered for a type, made with no handle.</summary>
        private sealed class TypedItem : Item
        {
        }

        /// <summary>An item with no handle calls no native for its charges: a set does nothing and a read gives 0; what its type declares is on its Default, and on the class's.</summary>
        public static void SharedWithoutHandle(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("I0rc");
            ObjectTypes.Item(id, () => new TypedItem());
            world.SetTypeValue(id, "iuse", 3);
            var item = new TypedItem();
            world.CallsThrow = true;

            item.Charges = 5;
            var charges = item.Charges;
            var name = item.Name;
            var declared = item.Default.Charges;
            var ofClass = Item.DefaultOf<TypedItem>().Charges;

            world.CallsThrow = false;
            Expect.Equal(0, charges, "charges with no handle");
            Expect.Equal("", name, "name with no handle");
            Expect.Equal(3, declared, "the charges its type declares, on its default");
            Expect.Equal(3, ofClass, "the class's default charges");
        }
    }
}
