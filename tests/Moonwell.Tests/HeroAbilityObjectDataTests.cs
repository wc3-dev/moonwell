using System.Collections.Generic;
using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>A hero ability's levels and its reactions in a simulation come from its object data, on .NET (the data is read by reflection): a declared ability with Default.HeroAbility and three levels read 1 level and ran no OnLearned and no OnLost until a test marked it by hand, where the game gave 3 levels, OnLearned at 1, 2 and 3 and OnLost once (seen by a map on 0.48.0).</summary>
    public class HeroAbilityObjectDataTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>The levels learned and the losses, over the test.</summary>
        private static readonly List<int> Learned = new List<int>();

        private static int lost;

        /// <summary>A Storm Bolt of the map's own, a hero ability of three levels that notes what it learns and loses.</summary>
        [ObjectId("A0H3")]
        private sealed class ThreeLevelSkill : Human.Abilities.StormBolt
        {
            public ThreeLevelSkill()
            {
                Default.HeroAbility = true;
                Default.LevelCount = 3;
            }

            public override void OnLearned() => Learned.Add(Level);

            public override void OnLost() => lost++;
        }

        /// <summary>Added and set to level 3 on a hero, it reads 3 levels, learns at 1, 2 and 3 and is lost once on removal, with nothing marked by hand.</summary>
        [Fact]
        public void ADeclaredHeroAbilityLearnsEachLevelAndIsLostOnce()
        {
            Simulation.Start(new EmptyMap());
            Learned.Clear();
            lost = 0;
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var skill = king.AddAbility<ThreeLevelSkill>(permanent: true);
            skill.Level = 3;

            Assert.Equal(3, skill.LiveLevelCount);
            Assert.Equal(3, skill.Level);
            Assert.Equal(new[] { 1, 2, 3 }, Learned);
            Assert.True(king.RemoveAbility<ThreeLevelSkill>());
            Assert.Equal(1, lost);
        }

        /// <summary>A level past the declared count is kept to it, as the game keeps it.</summary>
        [Fact]
        public void ALevelPastTheDeclaredCountIsKept()
        {
            Simulation.Start(new EmptyMap());
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var skill = king.AddAbility<ThreeLevelSkill>(permanent: true);
            skill.Level = 5;

            Assert.Equal(3, skill.Level);
        }

        /// <summary>A stock hero ability reads its object data's levels and hero flag too: Storm Bolt has three levels and is a hero ability.</summary>
        [Fact]
        public void AStockHeroAbilityReadsItsLevelsAndFlag()
        {
            var sim = Simulation.Start(new EmptyMap());
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var bolt = king.AddAbility<Human.Abilities.StormBolt>();

            Assert.Equal(3, bolt.LiveLevelCount);
            Assert.True(sim.World.IsHeroAbility(king.Handle, ObjectTypes.FourCC("AHtb")));
        }
    }
}
