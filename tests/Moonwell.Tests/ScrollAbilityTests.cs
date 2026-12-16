using System.Collections.Generic;
using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>An item whose ability is based on Item Permanent Life Gain with a gain of 0 is used at full life and mana, where the same item made from a healing ability is refused (seen 12-15 for the refusal; the base taken at full life, 11-10), and its use event runs.</summary>
    public class ScrollAbilityTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A scroll's ability.</summary>
        [ObjectId("A0i1")]
        private sealed class ScrollSpell : Other.Abilities.ItemPermanentLifeGain
        {
            public ScrollSpell()
            {
                Default.Name = "Scroll";
                Default.MaxLifeGained = Levels(0);
                Default.Caster = string.Empty;
                Default.Cooldown = Levels(30.0f);
            }

            public override void OnCast(Cast cast)
            {
                UseLog.Lines.Add("cast");
            }
        }

        /// <summary>Logs the use events of the map.</summary>
        private sealed class UseLog : GameComponent
        {
            public static readonly List<string> Lines = new List<string>();

            public override void OnItemUsed(Unit usingUnit, Item usedItem)
            {
                Lines.Add("used");
            }
        }

        /// <summary>A scroll of two uses that is used up with the last.</summary>
        [ObjectId("I0i1")]
        private sealed class Scroll : Items.PotionOfHealing
        {
            public Scroll()
            {
                Default.Abilities.Clear();
                Default.Abilities.Add<ScrollSpell>();
                Default.Charges = 2;
                Default.Perishable = true;
            }
        }

        /// <summary>A hero at full life and mana uses the scroll (seen 12-16): the use is taken, the ability's cast event and then the use event run, its cooldown starts, a charge is spent, and the hero's life and mana are as they were.</summary>
        [Fact]
        public void AScrollIsUsedAtFullLifeAndMana()
        {
            var log = new UseLog();
            UseLog.Lines.Clear();
            var sim = Simulation.Start(new EmptyMap(), 1, new List<GameComponent> { log });
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            var scroll = Item.Create<Scroll>(paladin, Game.Instance);
            var life = paladin.Life;
            var mana = paladin.Mana;

            Assert.Equal(2, scroll.Charges);
            Assert.True(paladin.UseItem(scroll));
            Assert.Equal(1, scroll.Charges);
            Assert.Equal(life, paladin.Life);
            Assert.Equal(mana, paladin.Mana);
            Assert.Equal(new[] { "cast", "used" }, UseLog.Lines);
            Assert.True(sim.World.AbilityCooldownLeft(paladin.Handle, ObjectTypes.FourCC("A0i1")) > 29.0f, "its cooldown has started");
        }
    }
}
