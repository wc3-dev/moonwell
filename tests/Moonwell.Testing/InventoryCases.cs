using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check the 3.0 bag and equipment slots (decision 215): Equip and Unequip, their reactions, Equipped, Bag and an item's Place.</summary>
    public static class InventoryCases
    {
        private static readonly int RingId = ObjectTypes.FourCC("ebtf");
        private static readonly int Paladin = ObjectTypes.FourCC("Hpal");
        private static readonly int EquipmentSlots = ObjectTypes.FourCC("AEqu");
        private static readonly int ExpandedInventory = ObjectTypes.FourCC("AIni");
        private static readonly int Knight = ObjectTypes.FourCC("hkni");
        private static readonly int Peasant = ObjectTypes.FourCC("hpea");

        /// <summary>The world a unit of <see cref="Geared"/> is given the equipment slots and the bag in when it is made.</summary>
        private static FakeWorld? gearing;

        /// <summary>A unit class that comes with the 3.0 equipment slots and bag.</summary>
        private sealed class Geared : Unit
        {
            protected override void OnCreated()
            {
                var world = gearing!;
                world.SetAbilityLevel(Handle, EquipmentSlots, 1);
                world.BagSizes[Handle] = 30;
            }
        }

        /// <summary>An item class that logs its reactions.</summary>
        private sealed class Ring : Item
        {
            public override void OnPickedUp(Unit carrierUnit)
            {
                TestLog.Lines.Add("picked " + (int)Place);
            }

            public override void OnDropped(Unit carrierUnit)
            {
                TestLog.Lines.Add("dropped");
            }

            public override void OnEquipped(Unit carrierUnit)
            {
                TestLog.Lines.Add("equipped");
            }

            public override void OnUnequipped(Unit carrierUnit)
            {
                TestLog.Lines.Add("unequipped");
            }
        }

        /// <summary>A unit component that logs equipping.</summary>
        private sealed class Wardrobe : UnitComponent
        {
            public override void OnItemEquipped(Item equippedItem)
            {
                TestLog.Lines.Add("unit equipped");
            }

            public override void OnItemUnequipped(Item unequippedItem)
            {
                TestLog.Lines.Add("unit unequipped");
            }
        }

        /// <summary>A hero with the 3.0 slots and a component that logs, and a ring of a class that logs.</summary>
        private static (Unit Hero, Item Ring) Setup(FakeWorld world)
        {
            TestLog.Lines.Clear();
            ObjectTypes.Item(RingId, () => new Ring());
            var hero = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.BagSizes[hero.Handle] = 30;
            world.SetAbilityLevel(hero.Handle, EquipmentSlots, 1);
            hero.Add(new Wardrobe());
            return (hero, Item.Of(world.NewItem(RingId))!);
        }

        /// <summary>Equip from the ground: the pick-up, then the item's and the unit's equip reactions; Unequip: the drop, the unequip reactions, then the pick-up into the bag. Equipped, Bag and Place follow.</summary>
        public static void EquipAndUnequip(FakeWorld world)
        {
            var (hero, ring) = Setup(world);
            Expect.Equal((int)ItemPlace.Ground, (int)ring.Place, "on the ground");
            Expect.True(hero.Equip(ring), "equipped");
            Expect.Equal("picked 3,equipped,unit equipped", string.Join(",", TestLog.Lines), "the equip reactions");
            Expect.Equal((int)ItemPlace.Equipped, (int)ring.Place, "its place");
            Expect.Same(ring, hero.Equipped[0], "in Equipped");
            TestLog.Lines.Clear();
            hero.Unequip(ring);
            Expect.Equal("dropped,unequipped,unit unequipped,picked 2", string.Join(",", TestLog.Lines), "the unequip reactions");
            Expect.Equal((int)ItemPlace.Bag, (int)ring.Place, "in the bag");
            Expect.Same(ring, hero.Bag[0], "in Bag");
            Expect.Equal(0, hero.Equipped.Count, "Equipped is empty");
            TestLog.Lines.Clear();
            hero.Unequip(ring);
            Expect.Equal(0, TestLog.Lines.Count, "unequipping an item not equipped does nothing");
        }

        /// <summary>Equip from the six slots: the drop, then the pick-up into the equipment slots and the equip reactions.</summary>
        public static void EquipFromSlots(FakeWorld world)
        {
            var (hero, ring) = Setup(world);
            hero.Give(ring);
            Expect.Equal((int)ItemPlace.Inventory, (int)ring.Place, "in the six slots");
            TestLog.Lines.Clear();
            Expect.True(hero.Equip(ring), "equipped");
            Expect.Equal("dropped,picked 3,equipped,unit equipped", string.Join(",", TestLog.Lines), "the reactions");
            Expect.True(hero.ItemIn(0) == null, "out of the slot");
        }

        /// <summary>A player's equip and unequip by hand in the 3.0 panel fire only the game's equip and unequip events (probe 11-09): the same reactions run as for Equip and Unequip from the bag, once each.</summary>
        public static void ByHand(FakeWorld world)
        {
            var (hero, ring) = Setup(world);
            world.PutInBag(hero.Handle, ring.Handle);
            TestLog.Lines.Clear();
            world.EquipByHand(hero.Handle, ring.Handle);
            Expect.Equal("dropped,picked 3,equipped,unit equipped", string.Join(",", TestLog.Lines), "the equip reactions");
            Expect.Same(ring, hero.Equipped[0], "in Equipped");
            TestLog.Lines.Clear();
            world.UnequipByHand(hero.Handle, ring.Handle);
            Expect.Equal("dropped,unequipped,unit unequipped,picked 2", string.Join(",", TestLog.Lines), "the unequip reactions");
            Expect.Same(ring, hero.Bag[0], "in Bag");
            TestLog.Lines.Clear();
            Expect.True(hero.Equip(ring), "equipped by code from the bag");
            Expect.Equal("dropped,picked 3,equipped,unit equipped", string.Join(",", TestLog.Lines), "by code, the game's equip event runs nothing more");
        }

        /// <summary>A footman's death drops its items with the unit dead: Place and Carry answer there without asking whether the item is in a bag, which crashes the game, also for one Moonwell never saw picked up.</summary>
        public static void DeathDrop(FakeWorld world)
        {
            var (_, ring) = Setup(world);
            var unseen = Item.Of(world.NewItem(RingId))!;
            var footman = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            footman.Give(ring);
            world.PutInSlot(footman.Handle, 1, unseen.Handle);
            var reads = new ReadsPlace();
            Game.Instance.Add(reads);
            footman.Kill();
            Expect.Equal("1,1", string.Join(",", reads.Places), "both read the six slots in their drops");
            Expect.Equal((int)ItemPlace.Ground, (int)ring.Place, "on the ground after");
        }

        /// <summary>A game component that reads a dropped item's Place and Carry.</summary>
        private sealed class ReadsPlace : GameComponent
        {
            public readonly List<int> Places = new List<int>();

            public override void OnItemDropped(Unit carrierUnit, Item droppedItem)
            {
                Places.Add((int)droppedItem.Place);
                var carry = droppedItem.Carry;
            }
        }

        /// <summary>A unit equips only with both the equipment slots (AEqu) and the bag (AIni), at its type or added in play: with one of them the game's UnitEquipItem answers false and the item stays on the ground (seen 12-14).</summary>
        public static void EquipNeedsBothAbilities(FakeWorld world)
        {
            var (_, ring) = Setup(world);
            var slotsOnly = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.SetAbilityLevel(slotsOnly.Handle, EquipmentSlots, 1);
            Expect.True(!slotsOnly.Equip(ring), "a unit with the slots and no bag equips nothing");
            Expect.Equal((int)ItemPlace.Ground, (int)ring.Place, "still on the ground");
            Expect.Equal(0, slotsOnly.Equipped.Count, "nothing in its slots");
            var bagOnly = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.BagSizes[bagOnly.Handle] = 30;
            Expect.True(!bagOnly.Equip(ring), "a unit with a bag and no slots equips nothing");
            Expect.Equal((int)ItemPlace.Ground, (int)ring.Place, "still on the ground");
            Expect.Equal(0, TestLog.Lines.Count, "no reaction");

            Expect.True(world.AddAbility(slotsOnly.Handle, ExpandedInventory), "the bag added in play");
            Expect.True(slotsOnly.Equip(ring), "the unit equips once it has both");
            Expect.Same(ring, slotsOnly.Equipped[0], "in Equipped");
        }

        /// <summary>Replace carries the equipped and bag items to a new unit with the slots and the bag, and leaves them on the ground for one without.</summary>
        public static void ReplaceCarriesGear(FakeWorld world)
        {
            var (_, ring) = Setup(world);
            gearing = world;
            ObjectTypes.Unit(Knight, () => new Geared());
            var old = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetAbilityLevel(old.Handle, EquipmentSlots, 1);
            world.BagSizes[old.Handle] = 30;
            var spare = Item.Of(world.NewItem(RingId))!;
            Expect.True(old.Equip(ring), "equipped before");
            world.PutInBag(old.Handle, spare.Handle);
            var made = old.Replace(Knight, Game.Instance)!;
            Expect.True(old.HasEnded, "the old unit is gone");
            Expect.True(!ring.IsGone && !spare.IsGone, "neither item went with it");
            Expect.Equal(1, made.Equipped.Count, "one equipped");
            Expect.Same(ring, made.Equipped[0], "the worn item is worn by the new unit");
            Expect.Equal(1, made.Bag.Count, "one in the bag");
            Expect.Same(spare, made.Bag[0], "the bag item is in the new unit's bag");
            Expect.Equal((int)ItemPlace.Bag, (int)spare.Place, "its place");

            var third = Item.Of(world.NewItem(RingId))!;
            var fourth = Item.Of(world.NewItem(RingId))!;
            var holder = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetAbilityLevel(holder.Handle, EquipmentSlots, 1);
            world.BagSizes[holder.Handle] = 30;
            Expect.True(holder.Equip(third), "equipped");
            world.PutInBag(holder.Handle, fourth.Handle);
            var bare = holder.Replace(Peasant, Game.Instance)!;
            Expect.True(!third.IsGone && !fourth.IsGone, "kept in the game");
            Expect.Equal(0, bare.Equipped.Count, "nothing worn by a unit without slots");
            Expect.Equal((int)ItemPlace.Ground, (int)third.Place, "the worn item is on the ground");
            Expect.Equal((int)ItemPlace.Ground, (int)fourth.Place, "the bag item is on the ground");
            gearing = null;
        }

        /// <summary>A unit without the 3.0 slots equips nothing and has an empty bag.</summary>
        public static void NoSlots(FakeWorld world)
        {
            var (hero, ring) = Setup(world);
            var footman = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            Expect.True(!footman.Equip(ring), "nothing equipped");
            Expect.Equal((int)ItemPlace.Ground, (int)ring.Place, "still on the ground");
            Expect.Equal(0, footman.Bag.Count, "no bag");
            Expect.Equal(0, TestLog.Lines.Count, "no reaction");
        }
    }
}
