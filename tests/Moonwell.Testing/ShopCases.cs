using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check shops (decision 214): the sale reactions on a shop and its components, and the stock put on sale by code.</summary>
    public static class ShopCases
    {
        private static readonly int Merchant = ObjectTypes.FourCC("n000");
        private static readonly int Potion = ObjectTypes.FourCC("pman");
        private static readonly int Paladin = ObjectTypes.FourCC("Hpal");

        /// <summary>A shop class that logs its sale reactions.</summary>
        private sealed class Goblin : Unit
        {
            public override void OnItemSold(Item item, Unit buyer)
            {
                TestLog.Lines.Add("sold " + Names.IdText(item.TypeId) + " to " + Names.IdText(buyer.TypeId));
            }

            public override void OnItemPawned(Item item, Unit seller)
            {
                TestLog.Lines.Add("pawned " + Names.IdText(item.TypeId) + " by " + Names.IdText(seller.TypeId));
            }

            public override void OnUnitSold(Unit soldUnit, Unit buyer)
            {
                TestLog.Lines.Add("sold unit " + Names.IdText(soldUnit.TypeId));
            }
        }

        /// <summary>A unit component that logs a sale.</summary>
        private sealed class Till : UnitComponent
        {
            public override void OnItemSold(Item item, Unit buyer)
            {
                TestLog.Lines.Add("till");
            }
        }

        /// <summary>An item class for the stock.</summary>
        private sealed class ManaPotion : Item
        {
        }

        /// <summary>The game's sale, pawn and unit sale run the shop's reactions, then its components'; the shop is the seller of an item and the buyer of a pawn. A shop class listens for sales and research, one bit.</summary>
        public static void SaleReactions(FakeWorld world)
        {
            TestLog.Lines.Clear();
            ObjectTypes.Unit(Merchant, () => new Goblin());
            Expect.True(world.Listening.Contains(GameEvent.Sale), "listens for sales");
            Expect.True(world.Listening.Contains(GameEvent.Research), "and research, on the same bit");
            var shop = Unit.Of(world.NewUnit(Merchant, slot: 27))!;
            shop.Add(new Till());
            var hero = world.NewUnit(Paladin, slot: 0);
            Selling.FromGame(Selling.ItemSold, shop.Handle, hero, world.NewItem(Potion), null);
            Selling.FromGame(Selling.ItemPawned, hero, shop.Handle, world.NewItem(Potion), null);
            Selling.FromGame(Selling.UnitSold, shop.Handle, hero, null, world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0));
            Expect.Equal("sold pman to Hpal,till,pawned pman by Hpal,sold unit hfoo", string.Join(",", TestLog.Lines), "the reactions");
        }

        /// <summary>A sale at a shop Moonwell does not know runs nothing and takes no item in.</summary>
        public static void UnknownShop(FakeWorld world)
        {
            TestLog.Lines.Clear();
            var shop = world.NewUnit(ObjectTypes.FourCC("ngme"), slot: 27);
            var potion = world.NewItem(Potion);
            Selling.FromGame(Selling.ItemSold, shop, world.NewUnit(Paladin, slot: 0), potion, null);
            Expect.True(KnownItems.Find(potion) == null, "the item is not taken in");
            Expect.Equal(0, TestLog.Lines.Count, "nothing ran");
        }

        /// <summary>A game component that logs the item reactions of the map.</summary>
        private sealed class MapItems : GameComponent
        {
            public override void OnItemPickedUp(Unit pickingUnit, Item pickedItem)
            {
                TestLog.Lines.Add("game picked " + Names.IdText(pickedItem.TypeId));
            }

            public override void OnItemDropped(Unit droppingUnit, Item droppedItem)
            {
                TestLog.Lines.Add("game dropped " + Names.IdText(droppedItem.TypeId));
            }

            public override void OnItemSold(Item soldItem, Unit sellingShop, Unit buyingUnit)
            {
                TestLog.Lines.Add("game sold " + Names.IdText(soldItem.TypeId) + " by " + Names.IdText(sellingShop.TypeId) + " to " + Names.IdText(buyingUnit.TypeId));
            }
        }

        /// <summary>A player component that logs the item reactions it hears.</summary>
        private sealed class PlayerItems : PlayerComponent
        {
            private readonly string name;

            public PlayerItems(string name)
            {
                this.name = name;
            }

            public override void OnItemPickedUp(Unit pickingUnit, Item pickedItem)
            {
                TestLog.Lines.Add(name + " picked");
            }

            public override void OnItemDropped(Unit droppingUnit, Item droppedItem)
            {
                TestLog.Lines.Add(name + " dropped");
            }

            public override void OnItemSold(Item soldItem, Unit sellingShop, Unit buyingUnit)
            {
                TestLog.Lines.Add(name + " sold");
            }
        }

        /// <summary>A map whose items and units have no class: the game's components hear a pick-up, a drop and a sale, then the picking, dropping or buying unit's player's (and for a sale the shop's, when another), and the unit, item and shop are taken in.</summary>
        public static void MapHearsItems(FakeWorld world)
        {
            TestLog.Lines.Clear();
            Game.Instance.Add(new MapItems());
            Player.Get(0).Add(new PlayerItems("p0"));
            Player.Get(27).Add(new PlayerItems("p27"));
            Expect.True(world.Listening.Contains(GameEvent.PickUp), "listens for pick-ups");
            Expect.True(world.Listening.Contains(GameEvent.Drop), "listens for drops");
            Expect.True(world.Listening.Contains(GameEvent.Sale), "listens for sales");
            var hero = world.NewUnit(Paladin, slot: 0);
            var potion = world.NewItem(Potion);
            Expect.True(KnownUnits.Find(hero) == null && KnownItems.Find(potion) == null, "neither is known yet");
            world.GiveItem(hero, potion);
            world.DropItem(hero, potion);
            Expect.True(KnownUnits.Find(hero) != null && KnownItems.Find(potion) != null, "both were taken in");
            var shop = world.NewUnit(ObjectTypes.FourCC("ngme"), slot: 27);
            Selling.FromGame(Selling.ItemSold, shop, hero, world.NewItem(Potion), null);
            Selling.FromGame(Selling.ItemPawned, hero, shop, world.NewItem(Potion), null);
            Expect.Equal("game picked pman,p0 picked,game dropped pman,p0 dropped,game sold pman by ngme to Hpal,p0 sold,p27 sold", string.Join(",", TestLog.Lines), "the reactions");
        }

        /// <summary>A powerup picked up reaches the map's pick-up, and is never asked whether it is bagged or equipped.</summary>
        public static void MapHearsPowerup(FakeWorld world)
        {
            TestLog.Lines.Clear();
            Game.Instance.Add(new MapItems());
            var tomeType = ObjectTypes.FourCC("tstr");
            world.PowerupTypes.Add(tomeType);
            var hero = world.NewUnit(Paladin, slot: 0);
            var tome = world.NewItem(tomeType);
            world.GiveItem(hero, tome);
            Expect.Equal("game picked tstr", string.Join(",", TestLog.Lines), "the powerup reached the map");
        }

        /// <summary>AddStock puts an item class on sale with its count and most, RemoveStock takes it off; a shop without Sell Items is reported in a development build.</summary>
        public static void Stock(FakeWorld world)
        {
            ObjectTypes.Item(Potion, () => new ManaPotion());
            var market = Unit.Of(world.NewUnit(ObjectTypes.FourCC("nmrk"), slot: 27))!;
            world.SetAbilityLevel(market.Handle, ObjectTypes.FourCC("Asid"), 1);
            var before = world.Printed.Count;
            market.AddStock<ManaPotion>(1, 3);
            Expect.Equal("1 3", world.Stock[market.Handle][Potion][0] + " " + world.Stock[market.Handle][Potion][1], "the count and the most");
            Expect.Equal(before, world.Printed.Count, "a shop with Sell Items is not reported");
            market.RemoveStock<ManaPotion>();
            Expect.True(!world.Stock[market.Handle].ContainsKey(Potion), "taken off sale");
            var merchant = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ngme"), slot: 27))!;
            merchant.AddStock<ManaPotion>(1, 1);
#if DEBUG
            Expect.True(world.Printed.Count > before, "a shop without Sell Items is reported in a development build");
#else
            Expect.Equal(before, world.Printed.Count, "a release build reports nothing");
#endif
        }
    }
}
