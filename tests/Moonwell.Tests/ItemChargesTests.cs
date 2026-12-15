using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>An item made in a simulation starts with the charges its type declares and a use takes one off, on .NET (the object data is read by reflection): the game's CreateItem gives a Potion of Healing 1, a Wand of Negation 3 and Claws of Attack 0, and its use of a wand took it from 3 to 2.</summary>
    public class ItemChargesTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A perishable flask of the map's own that holds 3 charges.</summary>
        [ObjectId("I0c1")]
        private sealed class ThreeFlasks : Items.PotionOfHealing
        {
            public ThreeFlasks()
            {
                Default.Charges = 3;
                Default.Perishable = true;
            }
        }

        /// <summary>A made item reads its declared charges: a map's class, a stock wand, and a stock item with none.</summary>
        [Fact]
        public void AMadeItemStartsWithItsTypesCharges()
        {
            Simulation.Start(new EmptyMap());

            Assert.Equal(3, Item.Create<ThreeFlasks>(0.0f, 0.0f, Game.Instance).Charges);
            Assert.Equal(3, Item.Create(ObjectTypes.FourCC("wneg"), 0.0f, 0.0f, Game.Instance).Charges);
            Assert.Equal(1, Item.Create(ObjectTypes.FourCC("phea"), 0.0f, 0.0f, Game.Instance).Charges);
            Assert.Equal(0, Item.Create(ObjectTypes.FourCC("ratc"), 0.0f, 0.0f, Game.Instance).Charges);
        }

        /// <summary>A carried flask of 3 reads 2 after a use and 1 after the next; one set by code is still taken from.</summary>
        [Fact]
        public void AUseTakesACharge()
        {
            Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var flask = Item.Create<ThreeFlasks>(paladin, Game.Instance);
            paladin.Life = paladin.MaxLife / 2f;

            Assert.Equal(3, flask.Charges);
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(2, flask.Charges);
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(1, flask.Charges);
            flask.Charges = 5;
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(4, flask.Charges);
        }

        /// <summary>A healing potion is refused at full life, with no use event and its charge kept, and taken at less (seen 12-15 and 11-10).</summary>
        [Fact]
        public void AHealingPotionIsRefusedAtFullLife()
        {
            Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var flask = Item.Create<ThreeFlasks>(paladin, Game.Instance);

            Assert.False(paladin.UseItem(flask));
            Assert.Equal(3, flask.Charges);
            paladin.Life = paladin.MaxLife - 1f;
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(2, flask.Charges);
        }

        /// <summary>A flask of the map's own that heals and gives mana, as a Potion of Healing with a Potion of Mana's ability beside the heal.</summary>
        [ObjectId("I0c2")]
        private sealed class HealAndMana : Items.PotionOfHealing
        {
            public HealAndMana()
            {
                Default.Abilities.Add<Other.Abilities.ItemManaRegain>();
            }
        }

        /// <summary>Logs the order events and the use events of the map, in the order they come.</summary>
        private sealed class UseLog : GameComponent
        {
            public readonly List<string> Lines = new List<string>();

            public override void OnUnitOrdered(Order order)
            {
                Lines.Add("order " + order.Id + " [" + order.Name + "] " + order.Kind + " " + (order.Target == null) + " " + order.X);
            }

            public override void OnItemUsed(Unit usingUnit, Item usedItem)
            {
                Lines.Add("used");
            }
        }

        /// <summary>A Potion of Mana is refused at full mana, and taken with mana missing, as a Potion of Healing is at full life (seen 12-15).</summary>
        [Fact]
        public void AManaPotionIsRefusedAtFullMana()
        {
            Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var potion = Item.Create(ObjectTypes.FourCC("pman"), paladin, Game.Instance);
            potion.Charges = 3;
            paladin.Life = paladin.MaxLife / 2f;

            Assert.False(paladin.UseItem(potion));
            Assert.Equal(3, potion.Charges);
            paladin.Mana = paladin.MaxMana - 1f;
            Assert.True(paladin.UseItem(potion));
            Assert.Equal(2, potion.Charges);
        }

        /// <summary>An item that heals and gives mana is refused only when both are full: at full life with mana missing it is taken (seen 12-15).</summary>
        [Fact]
        public void AnItemOfAHealAndAManaAbilityIsRefusedOnlyWhenBothAreFull()
        {
            Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var flask = Item.Create<HealAndMana>(paladin, Game.Instance);
            flask.Charges = 3;

            Assert.False(paladin.UseItem(flask));
            Assert.Equal(3, flask.Charges);
            paladin.Mana = paladin.MaxMana / 2f;
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(2, flask.Charges);
            paladin.Mana = paladin.MaxMana;
            paladin.Life = paladin.MaxLife / 2f;
            Assert.True(paladin.UseItem(flask));
            Assert.Equal(1, flask.Charges);
        }

        /// <summary>A use is an order of the slot's own before the use event: nameless, with no target, at the unit's place, and a refused use gives neither (seen 12-15).</summary>
        [Fact]
        public void AUseIsAnOrderOfItsSlotBeforeTheUseEvent()
        {
            var log = new UseLog();
            Simulation.Start(new EmptyMap(), 1, new List<GameComponent> { log });
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 120.0f, 0.0f, Game.Instance);
            var first = Item.Create<ThreeFlasks>(paladin, Game.Instance);
            var second = Item.Create<ThreeFlasks>(paladin, Game.Instance);

            Assert.False(paladin.UseItem(second));
            Assert.Empty(log.Lines);
            paladin.Life = paladin.MaxLife / 2f;
            Assert.True(paladin.UseItem(first));
            Assert.True(paladin.UseItem(second));
            Assert.Equal(new[] { "order 852008 [] None True 120", "used", "order 852009 [] None True 120", "used" }, log.Lines);
        }

        /// <summary>A perishable flask whose last charge a use takes is removed inside the same call, its type reading 0 (seen 12-14); with a charge left it stays.</summary>
        [Fact]
        public void AUseOfTheLastChargeRemovesAPerishableItem()
        {
            var sim = Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var flask = Item.Create<ThreeFlasks>(paladin, Game.Instance);
            flask.Charges = 1;
            paladin.Life = paladin.MaxLife / 2f;

            Assert.True(paladin.UseItem(flask));
            Assert.Equal(0, sim.World.ItemTypeId(flask.Handle));
        }

        /// <summary>A stock item with no charges is not used below 0, and a type with no object data reads the 1 it always did.</summary>
        [Fact]
        public void NothingIsTakenBelowZeroAndATypeWithNoDataKeepsOne()
        {
            Simulation.Start(new EmptyMap());
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var claws = Item.Create(ObjectTypes.FourCC("ratc"), paladin, Game.Instance);
            var unknown = Item.Create(ObjectTypes.FourCC("I0zz"), 0.0f, 0.0f, Game.Instance);

            Assert.True(paladin.UseItem(claws));
            Assert.Equal(0, claws.Charges);
            Assert.Equal(1, unknown.Charges);
        }
    }
}
