using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>An ability's cast range in a simulation is the one its object data declares, on .NET (the data is read by reflection), as its cooldown and mana cost are: it read 0 until a test set it by hand, and the game gave 800 and, with Stat.CastRange at 50, 1200 (seen 0.46.0).</summary>
    public class AbilityRangeTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A Storm Bolt of the map's own that reaches 800 at its first level and 900 at its second.</summary>
        [ObjectId("A0R1")]
        private sealed class LongBolt : Human.Abilities.StormBolt
        {
            public LongBolt()
            {
                Default.Range = Levels(800.0f, 900.0f);
            }
        }

        /// <summary>A class's declared range, and a stock ability's, are read at the ability's level; one set by hand still wins.</summary>
        [Fact]
        public void AnAbilityReadsItsDeclaredRange()
        {
            Simulation.Start(new EmptyMap());
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var bolt = king.AddAbility<LongBolt>();
            var stock = king.AddAbility<Human.Abilities.StormBolt>();

            Assert.Equal(800.0f, bolt.LiveRange);
            Assert.Equal(600.0f, stock.LiveRange);
            bolt.LiveRange = 500.0f;
            Assert.Equal(500.0f, bolt.LiveRange);
        }

        /// <summary>Cast range of +50 percent takes the declared 800 to 1200 with no range set by hand.</summary>
        [Fact]
        public void CastRangeScalesTheDeclaredRange()
        {
            Simulation.Start(new EmptyMap());
            StatsSystem.Install();
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var bolt = king.AddAbility<LongBolt>();

            king.SetBase(Stat.CastRange, 50.0f);
            Assert.Equal(1200.0f, bolt.LiveRange, 1);
            king.SetBase(Stat.CastRange, 0.0f);
            Assert.Equal(800.0f, bolt.LiveRange, 1);
        }
    }
}
