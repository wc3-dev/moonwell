using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>
    /// A map's Channel classes that set no Base Order ID each get an order of their own, and a unit is ordered to cast its own ability by its class:
    /// two Channel abilities of one unit that shared "channel" reached only one of them from code (seen 12-13).
    /// </summary>
    public class ChannelOrderTests
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A point-target Channel that sets no base order, with a cooldown to show it was cast.</summary>
        [ObjectId("A0Q1")]
        private sealed class FirstSpell : Creeps.Abilities.Channel
        {
            public FirstSpell()
            {
                Default.TargetType = ChannelType.PointTarget;
                Default.Cooldown = 7.0f;
            }
        }

        /// <summary>Another, as a hero's second template spell.</summary>
        [ObjectId("A0Q2")]
        private sealed class SecondSpell : Creeps.Abilities.Channel
        {
            public SecondSpell()
            {
                Default.TargetType = ChannelType.PointTarget;
                Default.Cooldown = 9.0f;
            }
        }

        /// <summary>One that sets its own base order.</summary>
        [ObjectId("A0Q3")]
        private sealed class KeptSpell : Creeps.Abilities.Channel
        {
            public KeptSpell()
            {
                Default.TargetType = ChannelType.PointTarget;
                Default.BaseOrderID = "blizzard";
                Default.Cooldown = 11.0f;
            }
        }

        private static readonly int First = ObjectTypes.FourCC("A0Q1");
        private static readonly int Second = ObjectTypes.FourCC("A0Q2");
        private static readonly int Kept = ObjectTypes.FourCC("A0Q3");

        private static Unit Caster(Simulation sim)
        {
            sim.SetNumbers(Footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f });
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.AddAbility<FirstSpell>();
            unit.AddAbility<SecondSpell>();
            unit.AddAbility<KeptSpell>();
            return unit;
        }

        /// <summary>Each Channel class that sets none has an order of its own, a class that sets one keeps it, and neither is "channel".</summary>
        [Fact]
        public void EachClassHasItsOwnOrder()
        {
            Simulation.Start(new EmptyMap());
            var first = ObjectTypes.OrderFor(First);
            var second = ObjectTypes.OrderFor(Second);
            Assert.NotNull(first);
            Assert.NotNull(second);
            Assert.NotEqual(first, second);
            Assert.NotEqual("channel", first);
            Assert.NotEqual("channel", second);
            Assert.Equal("blizzard", ObjectTypes.OrderFor(Kept));
            Assert.NotEqual("blizzard", first);
            Assert.NotEqual("blizzard", second);
        }

        /// <summary>Two Channel abilities on one unit are each ordered by class and each casts its own: its cooldown starts, the other's does not.</summary>
        [Fact]
        public void TwoSpellsOnOneUnitEachCastTheirOwn()
        {
            var sim = Simulation.Start(new EmptyMap());
            var unit = Caster(sim);
            Assert.True(unit.OrderAt<FirstSpell>(300.0f, 0.0f));
            sim.Run(0.5f);
            Assert.True(unit.AbilityOf<FirstSpell>().CooldownLeft > 0.0f, "the first one went off");
            Assert.Equal(0.0f, unit.AbilityOf<SecondSpell>().CooldownLeft);
            Assert.True(unit.OrderAt<SecondSpell>(300.0f, 0.0f));
            sim.Run(0.5f);
            Assert.True(unit.AbilityOf<SecondSpell>().CooldownLeft > 0.0f, "the second one went off");
            Assert.Equal(0.0f, unit.AbilityOf<KeptSpell>().CooldownLeft);
            Assert.True(unit.OrderAt<KeptSpell>(300.0f, 0.0f));
            sim.Run(0.5f);
            Assert.True(unit.AbilityOf<KeptSpell>().CooldownLeft > 0.0f, "the one with its own order went off");
        }

        /// <summary>An order by class is false on a unit without the ability, with no order given.</summary>
        [Fact]
        public void OrderByClassWithoutTheAbilityIsFalse()
        {
            var sim = Simulation.Start(new EmptyMap());
            sim.SetNumbers(Footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f });
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var before = sim.OrdersOf(unit);
            Assert.False(unit.OrderAt<FirstSpell>(300.0f, 0.0f));
            Assert.False(unit.Order<FirstSpell>());
            Assert.False(unit.OrderOn<FirstSpell>(unit));
            Assert.Equal(before, sim.OrdersOf(unit));
        }
    }
}
