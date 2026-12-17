using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>The experience a kill gives a hero, as the game gave it (12-15, 3.0.1.24371): the base of the dead unit's level split equally among the heroes in range, then each share by the hero's level (80, 70, 60, 50 and 0 percent), also with a higher top level.</summary>
    public class SimulationKillExperienceTests
    {
        /// <summary>Players one and three are on a team, as a map's slots set.</summary>
        private sealed class AlliedMap : Map
        {
            public AlliedMap()
            {
                var team = new Team("A");
                Slots.Add(
                    new Slot(0, team, Controller.User, Race.Human),
                    new Slot(1, new Team("B"), Controller.Computer, Race.Orc),
                    new Slot(2, team, Controller.Computer, Race.Human));
            }
        }

        private static Hero MakeHero(float x, int level)
        {
            var hero = (Hero)Unit.Create<Moonwell.Objects.Human.Units.Paladin>(Player.One, x, 0f, Game.Instance);
            hero.SetLevel(level);
            return hero;
        }

        private static int KillBy(Hero hero, Unit creep)
        {
            var before = hero.Experience;
            hero.Damage(creep, 99999f);
            return hero.Experience - before;
        }

        /// <summary>A Forest Troll (level 2, base 40) gave heroes of level 1 to 4 32, 28, 24 and 20 and a hero of level 5 none; an Ogre Warrior (level 3, base 60) gave 48, 42, 36, 30 and none (seen 12-15). Before 0.58.0 a simulation gave none.</summary>
        [Theory]
        [InlineData(1, 32, 48)]
        [InlineData(2, 28, 42)]
        [InlineData(3, 24, 36)]
        [InlineData(4, 20, 30)]
        [InlineData(5, 0, 0)]
        [InlineData(8, 0, 0)]
        public void AKillGivesAHeroThePercentOfItsLevel(int level, int troll, int ogre)
        {
            Simulation.Start();
            var hero = MakeHero(0f, level);

            Assert.Equal(troll, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(ogre, KillBy(hero, Unit.Create<Creeps.Units.OgreWarrior>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
        }

        /// <summary>A top level of 20 in the map's gameplay constants changes nothing: a hero of level 5 still got none (seen 12-15).</summary>
        [Fact]
        public void ARaisedTopLevelChangesNothing()
        {
            Simulation.Start();
            Runtime.InstallHeroExperience(new int[] { 0, 200, 500, 900, 1400, 2000, 2700, 3500, 4400, 5400, 6500, 7700, 8900, 10200, 11600, 13100, 14700, 16400, 18200, 20100 });
            var hero = MakeHero(0f, 5);

            Assert.Equal(20, Hero.MaxLevel);
            Assert.Equal(0, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
        }

        /// <summary>Two heroes in range split the base first, then each share is cut by the hero's level: levels 5 and 4 got 0 and 10 (seen 12-15). A third hero 1,500 away does not share.</summary>
        [Fact]
        public void TheBaseIsSplitAmongTheHeroesInRangeBeforeTheirLevelsCutIt()
        {
            Simulation.Start();
            var five = MakeHero(0f, 5);
            var four = MakeHero(80f, 4);
            var far = MakeHero(-2000f, 1);

            Assert.Equal(10, KillBy(four, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(1400, five.Experience);
            Assert.Equal(0, far.Experience);
        }

        /// <summary>Levels 4 and 1 got 10 and 16 (seen 12-15).</summary>
        [Fact]
        public void TheShareOfTheLowerHeroIsLarger()
        {
            Simulation.Start();
            var four = MakeHero(0f, 4);
            var one = MakeHero(80f, 1);
            var before = four.Experience;

            Assert.Equal(16, KillBy(one, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(before + 10, four.Experience);
        }

        /// <summary>A Paladin from level 1 killing units of the levels 1, 2, 1, 2, 3, 4, 5, 6, 7, 9, 10 and 11 one after another, then heroes of level 2, 2, 3 and 4, got 20, 32, 20, 32, 48, 66, 81, 105, 128, 171, 203, 200 and 60, 60, 80, 94 (seen 12-15). A share that takes the hero over a level is cut by the old level's percent up to that level's experience, and the rest of the base by the new level's, rounded once at the end.</summary>
        [Fact]
        public void AShareThatTakesAHeroOverALevelIsCutByBothLevelsPercent()
        {
            var sim = Simulation.Start();
            var hero = MakeHero(0f, 1);
            var gains = new System.Collections.Generic.List<int>();
            foreach (var level in new[] { 1, 2, 1, 2, 3, 4, 5, 6, 7, 9, 10, 11 })
            {
                var victim = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.NeutralAggressive, 150f, 0f, Game.Instance);
                sim.World.SetLevel(victim.Handle, level);
                gains.Add(KillBy(hero, victim));
            }

            Assert.Equal(new[] { 20, 32, 20, 32, 48, 66, 81, 105, 128, 171, 203, 200 }, gains);

            gains.Clear();
            foreach (var level in new[] { 2, 2, 3, 4 })
            {
                var victim = MakeHeroOf(Player.NeutralAggressive, 150f, level);
                gains.Add(KillBy(hero, victim));
            }

            Assert.Equal(new[] { 60, 60, 80, 94 }, gains);
            Assert.Equal(5, hero.Level);
            Assert.Equal(1400, hero.Experience);
        }

        /// <summary>With none of the killer's player's heroes within range, the game split the experience among all of them wherever they stood (seen 12-16): a footman's troll kill with heroes 1500 and 2500 away gave 16 each, one hero 2500 away 32, and one hero within range beside one outside gave the near one 32 and the far none.</summary>
        [Fact]
        public void WithNoHeroInRangeAllTheKillersHeroesShare()
        {
            Simulation.Start();
            var near = MakeHero(1100f, 1);
            var far = MakeHero(2500f, 1);
            var footman = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.One, 0f, 0f, Game.Instance);
            footman.Damage(Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance), 99999f);
            Assert.Equal(32, near.Experience);
            Assert.Equal(0, far.Experience);

            near.Remove();
            var farther = MakeHero(1500f, 1);
            footman.Damage(Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance), 99999f);
            Assert.Equal(16, far.Experience);
            Assert.Equal(16, farther.Experience);
        }

        /// <summary>The percent of <c>HeroFactorXP</c> cuts only a kill of a unit of Neutral Aggressive, Victim or Extra; a Footman of Player Two gave 40 at hero levels 1, 3 and 5, a level 3 hero 160, Neutral Passive's none (seen 12-16, hero levels 1, 3, 5 and 10).</summary>
        [Theory]
        [InlineData(2, 1, 40, 160)]
        [InlineData(2, 3, 40, 160)]
        [InlineData(2, 5, 40, 160)]
        [InlineData(2, 10, 0, 0)]
        [InlineData(24, 1, 32, 128)]
        [InlineData(24, 3, 24, 96)]
        [InlineData(24, 5, 0, 0)]
        [InlineData(25, 1, 32, 128)]
        [InlineData(26, 5, 0, 0)]
        [InlineData(27, 1, 0, 0)]
        [InlineData(27, 5, 0, 0)]
        public void OnlyAKillOfANeutralHostilesUnitIsCutByTheHeroLevel(int slot, int level, int footman, int hero)
        {
            Simulation.Start();
            var killer = MakeHero(300f, level);
            var owner = Player.Get(slot);
            Assert.Equal(footman, KillBy(killer, Unit.Create<Moonwell.Objects.Human.Units.Footman>(owner, 0f, 0f, Game.Instance)));
            Assert.Equal(hero, KillBy(killer, MakeHeroOf(owner, 0f, 3)));
        }

        /// <summary>A unit given to a player by a neutral before it died gave the whole share, and one a player gave to Neutral Aggressive the cut (seen 12-16, hero levels 1, 3 and 5).</summary>
        [Fact]
        public void TheOwnerAtTheDeathDecidesTheCut()
        {
            Simulation.Start();
            var killer = MakeHero(300f, 5);
            var given = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.NeutralAggressive, 0f, 0f, Game.Instance);
            given.SetOwner(Player.Two, false);
            Assert.Equal(40, KillBy(killer, given));
            var taken = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.Two, 0f, 0f, Game.Instance);
            taken.SetOwner(Player.NeutralAggressive, false);
            Assert.Equal(0, KillBy(killer, taken));
        }

        /// <summary>Heroes of levels 5 and 1 sharing a player's Footman got 20 each, and a share that takes a hero over a level came whole: 190 and 40 made 230, where a Neutral Aggressive troll's made 219 (seen 12-16).</summary>
        [Fact]
        public void AShareOfAPlayersUnitIsWholeAcrossLevelsAndSharers()
        {
            Simulation.Start();
            var five = MakeHero(300f, 5);
            var one = MakeHero(300f, 1);
            var before = five.Experience;
            one.Damage(Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.Two, 0f, 0f, Game.Instance), 99999f);
            Assert.Equal(20, five.Experience - before);
            Assert.Equal(20, one.Experience);
        }

        /// <summary>A hero from 190 killing a player's Footman got 40 and reached level 2 at 230, where a Neutral Aggressive troll gave 29 and 219 (seen 12-16); a timed life of a player's gave 20.</summary>
        [Fact]
        public void AShareOfAPlayersUnitTakingAHeroOverALevelIsWhole()
        {
            Simulation.Start();
            var crossing = MakeHero(300f, 1);
            crossing.Experience = 190;
            Assert.Equal(40, KillBy(crossing, Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.Two, 0f, 0f, Game.Instance)));
            Assert.Equal(230, crossing.Experience);
            var timed = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.Two, 0f, 0f, Game.Instance);
            timed.Expire(60f);
            Assert.Equal(20, KillBy(crossing, timed));
        }

        private static Unit MakeHeroOf(Player owner, float x, int level)
        {
            var hero = (Hero)Unit.Create<Moonwell.Objects.Human.Units.Paladin>(owner, x, 0f, Game.Instance);
            hero.SetLevel(level);
            return hero;
        }

        /// <summary>The kill's level-ups come with the experience, inside the kill: from 190, 10 of the base at 80 percent reach level 2, and the other 30 count at its 70 percent (8 and 21).</summary>
        [Fact]
        public void TheLevelsThatComeWithTheExperienceAreGivenInTheKill()
        {
            Simulation.Start();
            var hero = MakeHero(0f, 1);
            hero.Experience = 190;

            Assert.Equal(29, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(2, hero.Level);
        }

        /// <summary>A unit with a timed life, as a summon has, gave half (seen 12-15: 20 of a footman's 40 at HeroFactorXP 100, and 42 of a water elemental's 85, the half cut to a whole number); at the standard 80 percent, 16.</summary>
        [Fact]
        public void AUnitWithATimedLifeGivesHalf()
        {
            Simulation.Start();
            var hero = MakeHero(0f, 1);
            var footman = Unit.Create<Human.Units.Footman>(Player.NeutralAggressive, 150f, 0f, Game.Instance);
            footman.Expire(60f);

            Assert.Equal(16, KillBy(hero, footman));
        }

        /// <summary>A hero of an ally shares a kill when the killer's player gives the ally Shared Experience, as a team does (seen 12-16 at 80 percent: the killer's hero 16 and the ally's 16 where the hero alone got 32); when only the ally gives it, or neither does, the ally's hero gets none and takes no share (32 and 0), and nor does a dead one.</summary>
        [Fact]
        public void AnAlliesHeroSharesOnlyWhenTheKillersPlayerGivesSharedExperience()
        {
            Simulation.Start(new AlliedMap());
            Assert.True((Player.One.AllianceWith(Player.Three) & Alliance.SharedXp) != 0);
            var hero = MakeHero(0f, 1);
            var friend = (Hero)MakeHeroOf(Player.Three, 100f, 1);
            Assert.Equal(16, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(16, friend.Experience);
            friend.Teleport(1300.0f, 0.0f);
            Assert.Equal(16, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(32, friend.Experience);
            friend.Teleport(1400.0f, 0.0f);
            Assert.Equal(32, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(32, friend.Experience);
            friend.Teleport(100.0f, 0.0f);

            var off = Alliance.Allied & ~Alliance.SharedXp;
            Player.One.SetAlliance(Player.Three, off);
            Assert.Equal(32, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(32, friend.Experience);

            Player.One.SetAlliance(Player.Three, off);
            Player.Three.SetAlliance(Player.One, Alliance.Allied);
            Assert.Equal(32, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
            Assert.Equal(32, friend.Experience);

            Player.One.SetAlliance(Player.Three, Alliance.Allied);
            friend.Kill();
            Assert.Equal(32, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
        }

        /// <summary>A footman's kill goes to the ally's hero alone when its player gives Shared Experience: 32 of the troll's 40 at 80 percent, and none without it (seen 12-16).</summary>
        [Fact]
        public void AFootmansKillGoesToTheAlliesHero()
        {
            Simulation.Start(new AlliedMap());
            var friend = (Hero)MakeHeroOf(Player.Three, -300f, 1);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0f, 0f, Game.Instance);
            footman.Damage(Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance), 99999f);
            Assert.Equal(32, friend.Experience);
            Player.One.SetAlliance(Player.Three, Alliance.Allied & ~Alliance.SharedXp);
            footman.Damage(Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance), 99999f);
            Assert.Equal(32, friend.Experience);
        }

        /// <summary>The switch turns it off, for a map whose tests give the experience by hand.</summary>
        [Fact]
        public void TheSwitchTurnsItOff()
        {
            var sim = Simulation.Start();
            sim.World.KillsGiveExperience = false;
            var hero = MakeHero(0f, 1);

            Assert.Equal(0, KillBy(hero, Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance)));
        }

        /// <summary>A unit of the hero's own player and a unit killed with no killer give none; a building gives none, as the standard constants have it (not measured).</summary>
        [Fact]
        public void OnlyAnEnemysKillByAKillerGives()
        {
            var sim = Simulation.Start();
            var hero = MakeHero(0f, 1);
            var own = Unit.Create<Moonwell.Objects.Human.Units.Footman>(Player.One, 100f, 0f, Game.Instance);
            var troll = Unit.Create<Creeps.Units.ForestTroll>(Player.NeutralAggressive, 150f, 0f, Game.Instance);

            Assert.Equal(0, KillBy(hero, own));
            troll.Kill();
            Assert.Equal(0, hero.Experience);
            var farm = Unit.Create<Moonwell.Objects.Human.Units.Farm>(Player.Two, 200f, 0f, Game.Instance);
            Assert.Equal(0, KillBy(hero, farm));
        }
    }
}
