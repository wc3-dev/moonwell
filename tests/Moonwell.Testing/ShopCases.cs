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

        /// <summary>A unit class for the hired unit.</summary>
        private sealed class Footman : Unit
        {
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

        /// <summary>A shop that logs what it sells, for the buying cases.</summary>
        private sealed class Market : Unit
        {
            public override void OnItemSold(Item item, Unit buyer)
            {
                TestLog.Lines.Add("sold " + Names.IdText(item.TypeId) + " gold " + Player.One.Gold + " held " + Held(buyer));
            }

            public override void OnUnitSold(Unit soldUnit, Unit buyer)
            {
                TestLog.Lines.Add("hired " + Names.IdText(soldUnit.TypeId) + " gold " + Player.One.Gold);
            }
        }

        /// <summary>How many items a unit holds in its six slots.</summary>
        private static int Held(Unit unit)
        {
            var count = 0;
            for (var slot = 0; slot < 6; slot++)
            {
                count += unit.ItemIn(slot) == null ? 0 : 1;
            }

            return count;
        }

        /// <summary>A shop and a hero 100 from it, the player with 500 gold, and the shop's own data selling three potions at 100 each.</summary>
        private static Unit MakeMarket(FakeWorld world, out Unit hero)
        {
            TestLog.Lines.Clear();
            var type = ObjectTypes.FourCC("n001");
            ObjectTypes.Unit(type, () => new Market());
            var shop = Unit.Of(world.NewUnit(type, slot: 27))!;
            hero = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.PlaceUnit(hero.Handle, 100f, 0f);
            Player.One.Gold = 500;
            world.SetSold(shop.Handle, Potion, 3);
            world.SetCost(Potion, 100);
            return shop;
        }

        /// <summary>A sale takes the gold, runs the shop's reaction with the gold already taken and the item not yet held, then the buyer picks it up; one fewer is in stock.</summary>
        public static void BuyItem(FakeWorld world)
        {
            var shop = MakeMarket(world, out var hero);
            Expect.True(shop.Sell(Potion, Player.One), "taken");
            Expect.Equal("sold pman gold 400 held 0", string.Join(",", TestLog.Lines), "the reaction");
            Expect.Equal(1, Held(hero), "the buyer holds the item");
            Expect.Equal(2, world.Sold[shop.Handle][Potion], "one fewer in stock");
        }

        /// <summary>A good that is not sold, too little gold, a buyer too far or with full slots, a sold out good, a player with no unit beside the shop and a gone shop are each refused with nothing changed.</summary>
        public static void BuyRefused(FakeWorld world)
        {
            var shop = MakeMarket(world, out var hero);
            Expect.True(!shop.Sell(ObjectTypes.FourCC("ratc"), Player.One), "a good the shop does not sell");
            Player.One.Gold = 99;
            Expect.True(!shop.Sell(Potion, Player.One), "too little gold");
            Player.One.Gold = 500;
            world.PlaceUnit(hero.Handle, 350f, 0f);
            Expect.True(!shop.Sell(Potion, Player.One), "a buyer 350 away");
            world.PlaceUnit(hero.Handle, 300f, 0f);
            Expect.True(shop.Sell(Potion, Player.One), "a buyer 300 away");
            Expect.Equal(400, Player.One.Gold, "paid once");
            world.SetSold(shop.Handle, Potion, 0);
            Expect.True(!shop.Sell(Potion, Player.One), "sold out");
            world.SetSold(shop.Handle, Potion, 5);
            for (var i = 0; i < 5; i++)
            {
                world.GiveItem(hero.Handle, world.NewItem(Potion));
            }

            Expect.Equal(6, Held(hero), "six slots full");
            Expect.True(!shop.Sell(Potion, Player.One), "full slots");
            Expect.Equal(400, Player.One.Gold, "a refusal takes nothing");
            Expect.Equal(5, world.Sold[shop.Handle][Potion], "nor any stock");
            Expect.True(!shop.Sell(Potion, Player.Two), "a player with no unit beside the shop");
            shop.Remove();
            Expect.True(!shop.Sell(Potion, Player.One), "a gone shop");
        }

        /// <summary>With several units beside the shop, the one made first among those with an inventory buys, near or far; when its slots are full the sale is refused, though another has room (seen 12-04).</summary>
        public static void BuyFirstMade(FakeWorld world)
        {
            var shop = MakeMarket(world, out var hero);
            var none = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.SetInventorySize(none.Handle, 0);
            world.PlaceUnit(none.Handle, 20f, 0f);
            var later = Unit.Of(world.NewUnit(Paladin, slot: 0))!;
            world.PlaceUnit(later.Handle, 30f, 0f);
            world.PlaceUnit(hero.Handle, 290f, 0f);
            Expect.True(shop.Sell(Potion, Player.One), "taken");
            Expect.Equal(1, Held(hero), "the first made buys, though farther");
            Expect.Equal(0, Held(later), "not the nearer one made later");
            for (var i = 0; i < 5; i++)
            {
                world.GiveItem(hero.Handle, world.NewItem(Potion));
            }

            Expect.True(!shop.Sell(Potion, Player.One), "the first made is full");
            Expect.Equal(0, Held(later), "nor does another with room take it");
            Expect.Equal(400, Player.One.Gold, "the refusal takes nothing");
        }

        /// <summary>An item put on sale by AddStock is bought and runs out; a unit class is hired: the cost is taken, the unit is made for the buyer's player, and the shop's reaction runs.</summary>
        public static void BuyAddedAndHire(FakeWorld world)
        {
            var shop = MakeMarket(world, out var hero);
            ObjectTypes.Item(Potion, () => new ManaPotion());
            shop.AddStock<ManaPotion>(1, 1);
            Expect.True(shop.Sell(Potion, Player.One), "an added good");
            var footman = ObjectTypes.FourCC("hfoo");
            ObjectTypes.Unit(footman, () => new Footman());
            world.SetSold(shop.Handle, footman, 1, isUnit: true);
            world.SetCost(footman, 135);
            TestLog.Lines.Clear();
            Expect.True(shop.SellUnit<Footman>(Player.One), "a unit");
            Expect.Equal("hired hfoo gold 265", string.Join(",", TestLog.Lines), "the reaction");
            Expect.True(!shop.SellUnit<Footman>(Player.One), "sold out after one");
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
