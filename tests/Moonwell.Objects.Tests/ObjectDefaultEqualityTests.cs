namespace Moonwell.Objects.Tests
{
    [ObjectId("h0e1")]
    public sealed class EqFoot : Human.Units.Footman
    {
        public EqFoot() { Default.GoldCost = 7; }
    }

    [ObjectId("h0e2")]
    public sealed class EqKnight : Human.Units.Knight
    {
    }

    [ObjectId("H0e1")]
    public sealed class EqHero : Human.Units.Paladin
    {
        public EqHero() { Default.GoldCost = 7; }
    }

    [ObjectId("I0e1")]
    public sealed class EqItem : Items.PotionOfHealing
    {
        public EqItem() { Default.GoldCost = 7; }
    }

    [ObjectId("I0e2")]
    public sealed class EqOtherItem : Items.PotionOfMana
    {
    }

    /// <summary>A class's default is one thing: any two reads of it are equal, as the game's Lua has one object for it.</summary>
    [Collection(StandardValuesCollection.Name)]
    public class ObjectDefaultEqualityTests
    {
        [Fact]
        public void the_defaults_of_one_unit_class_are_equal_however_they_are_read()
        {
            var a = new EqFoot();
            var b = new EqFoot();
            Unit core = a;

            Assert.True(a.Default == a.Default);
            Assert.True(a.Default == b.Default);
            Assert.True(a.Default == core.Default);
            Assert.True(a.Default == Unit.DefaultOf<EqFoot>());
            Assert.True(core.Default == Unit.DefaultOf<EqFoot>());
            Assert.True(a.Default == StandardUnit.DefaultOf<EqFoot>());
            Assert.True(StandardUnit.DefaultOf<EqFoot>() == StandardUnit.DefaultOf<EqFoot>());
            Assert.True(a.Default.Equals(b.Default));
            Assert.Equal(a.Default.GetHashCode(), b.Default.GetHashCode());
            Assert.Equal(1, new Dictionary<UnitDefault, int> { [a.Default] = 1 }[Unit.DefaultOf<EqFoot>()]);
            Assert.False(a.Default != b.Default);
        }

        [Fact]
        public void the_defaults_of_two_classes_are_not_equal()
        {
            Assert.True(new EqFoot().Default != new EqKnight().Default);
            Assert.True(Unit.DefaultOf<EqFoot>() != Unit.DefaultOf<EqKnight>());
            Assert.False(new EqFoot().Default.Equals(new EqKnight().Default));
            Assert.False(new EqFoot().Default == null);
        }

        [Fact]
        public void the_defaults_of_one_hero_class_and_of_one_item_class_are_equal_however_they_are_read()
        {
            var hero = new EqHero();
            var other = new EqHero();
            Assert.True(hero.Default == other.Default);
            Assert.True(hero.Default == Hero.DefaultOf<EqHero>());
            Assert.True(hero.Default == Unit.DefaultOf<EqHero>());
            Assert.True(hero.Default == StandardHero.DefaultOf<EqHero>());
            Assert.Equal(1, new Dictionary<UnitDefault, int> { [hero.Default] = 1 }[other.Default]);

            var item = new EqItem();
            var another = new EqItem();
            Assert.True(item.Default == another.Default);
            Assert.True(item.Default == Item.DefaultOf<EqItem>());
            Assert.True(item.Default == StandardItem.DefaultOf<EqItem>());
            Assert.Equal(1, new Dictionary<ItemDefault, int> { [item.Default] = 1 }[Item.DefaultOf<EqItem>()]);
            Assert.True(item.Default != Item.DefaultOf<EqOtherItem>());
            Assert.True(item.Default.Equals(another.Default));
        }
    }
}
