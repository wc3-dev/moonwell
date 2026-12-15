namespace Moonwell.Tests
{
    /// <summary>The top hero level and the experience table of the map's gameplay constants, and the one event a jump of several levels makes.</summary>
    public class SimulationHeroLevelTests
    {
        private sealed class LevelWatch : GameComponent
        {
            public readonly List<string> Seen = new List<string>();

            public override void OnHeroLevelUp(Hero leveledHero, int reachedLevel)
            {
                Seen.Add(reachedLevel + (reachedLevel == leveledHero.Level ? " last" : string.Empty));
            }
        }

        private sealed class EmptyMap : Map
        {
            public EmptyMap(GameComponent component)
            {
                Components.Add(component);
            }
        }

        /// <summary>Without a build the table is the standard one, and Hero.MaxLevel and ExperienceFor read it.</summary>
        [Fact]
        public void The_standard_table_is_read()
        {
            Simulation.Start(new EmptyMap(new LevelWatch()));
            Assert.Equal(10, Hero.MaxLevel);
            Assert.Equal(0, Hero.ExperienceFor(1));
            Assert.Equal(200, Hero.ExperienceFor(2));
            Assert.Equal(5400, Hero.ExperienceFor(10));
            Assert.Equal(5400, Hero.ExperienceFor(40));
        }

        /// <summary>A table the map's build installed gives a higher top level, and a hero reaches it; one jump is one game event and one OnHeroLevelUp for each level, the last reading the final level.</summary>
        [Fact]
        public void A_built_table_lets_a_hero_pass_ten()
        {
            var watch = new LevelWatch();
            var sim = Simulation.Start(new EmptyMap(watch));
            Runtime.InstallHeroExperience(new int[] { 0, 200, 500, 900, 1400, 2000, 2700, 3500, 4400, 5400, 6500, 7700, 8900, 10200 });
            Assert.Equal(14, Hero.MaxLevel);
            Assert.Equal(10200, Hero.ExperienceFor(14));
            var hero = (Hero)Unit.Create<Moonwell.Objects.Human.Units.Paladin>(Player.One, 0f, 0f, Game.Instance);
            var events = sim.World.LevelEvents;
            hero.SetLevel(12);
            Assert.Equal(12, hero.Level);
            Assert.Equal(1, sim.World.LevelEvents - events);
            Assert.Equal(11, watch.Seen.Count);
            Assert.Equal("12 last", watch.Seen[watch.Seen.Count - 1]);
            Assert.Equal("2", watch.Seen[0]);
        }

#if DEBUG
        /// <summary>A level past the top says why in a development build, once.</summary>
        [Fact]
        public void A_level_past_the_top_says_so_once()
        {
            var sim = Simulation.Start(new EmptyMap(new LevelWatch()));
            var hero = (Hero)Unit.Create<Moonwell.Objects.Human.Units.Paladin>(Player.One, 0f, 0f, Game.Instance);
            hero.SetLevel(14);
            hero.SetLevel(15);
            Assert.Equal(10, hero.Level);
            Assert.Single(sim.World.Printed, line => line.Contains("above the top level, 10"));
        }
#endif
    }
}
