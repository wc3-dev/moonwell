namespace Moonwell.Objects.Tests
{
    [ObjectId("H0l1")]
    public sealed class LeveledHero : Human.Units.Paladin
    {
        public LeveledHero() { Default.Set("ulev", 3); }
    }

    [ObjectId("H0l2")]
    public sealed class UnleveledHero : Human.Units.Paladin
    {
        public UnleveledHero() { Default.GoldCost = 9; }
    }

    [ObjectId("h0l1")]
    public sealed class LeveledFoot : Human.Units.Footman
    {
        public LeveledFoot() { Default.Level = 5; }
    }

    /// <summary>A hero's default has no declared level: it reads 1, whatever <c>ulev</c> (the level the game uses for kill experience) a class sets by id; a unit's reads the level it declares.</summary>
    [Collection(StandardValuesCollection.Name)]
    public class HeroDefaultLevelTests
    {
        [Fact]
        public void a_heros_default_level_is_one_whether_or_not_a_class_sets_ulev()
        {
            var hero = new LeveledHero();
            Assert.Equal(1, hero.Default.Level);
            Assert.Equal(1, Hero.DefaultOf<LeveledHero>().Level);
            Assert.Equal(1, ((HeroDefault)StandardHero.DefaultOf<LeveledHero>()).Level);
            Assert.Equal(1, ((UnitDefault)Unit.DefaultOf<LeveledHero>()).Level);
            Assert.Equal(1, new UnleveledHero().Default.Level);
            Assert.Equal(1, Hero.DefaultOf<UnleveledHero>().Level);
            Assert.Equal(1, StandardHero.DefaultOf<UnleveledHero>().Level);
            Assert.Equal(1, Hero.DefaultOf<Human.Units.Paladin>().Level);
        }

        [Fact]
        public void a_units_default_level_is_the_one_it_declares()
        {
            Assert.Equal(5, new LeveledFoot().Default.Level);
            Assert.Equal(5, Unit.DefaultOf<LeveledFoot>().Level);
            Assert.Equal(5, StandardUnit.DefaultOf<LeveledFoot>().Level);
            Assert.Equal(2, Unit.DefaultOf<Human.Units.Footman>().Level);
        }
    }
}
