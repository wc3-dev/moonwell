using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>
    /// A map's Channel classes that set no Base Order ID each get an order of their own, as the simulation's register step gives them (the order by class is
    /// in the cases of <c>ChannelOrderCases</c>, which run in Lua too): two Channel abilities of one unit that shared "channel" reached only one of them from code (seen 12-13).
    /// </summary>
    public class ChannelOrderTests
    {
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

        /// <summary>A class built on a stock ability that sets no order string.</summary>
        [ObjectId("A0Q4")]
        private sealed class MendingEcho : Human.Abilities.Heal
        {
            public MendingEcho()
            {
                Default.Name = "Mending Echo";
            }
        }

        /// <summary>A class built on a stock ability that sets an order string, which the game ignores.</summary>
        [ObjectId("A0Q5")]
        private sealed class OwnMend : Human.Abilities.Heal
        {
            public OwnMend()
            {
                Default.Order = "mend";
            }
        }

        /// <summary>A class built on a toggle that has no Use order string.</summary>
        [ObjectId("A0Q6")]
        private sealed class OwnShield : Creeps.Abilities.ManaShield
        {
        }

        private static readonly int First = ObjectTypes.FourCC("A0Q1");
        private static readonly int Second = ObjectTypes.FourCC("A0Q2");
        private static readonly int Kept = ObjectTypes.FourCC("A0Q3");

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

        /// <summary>A declared class on a stock ability is ordered by its base's order string, never the one it sets.</summary>
        [Fact]
        public void ADeclaredClassOnAStockAbilityHasTheOrderItHas()
        {
            Simulation.Start(new EmptyMap());
            Assert.Equal("heal", ObjectTypes.OrderFor(ObjectTypes.FourCC("A0Q4")));
            Assert.Equal("heal", ObjectTypes.OrderFor(ObjectTypes.FourCC("A0Q5")));
            Assert.Equal("manashieldon", ObjectTypes.OrderFor(ObjectTypes.FourCC("A0Q6")));
        }
    }
}
