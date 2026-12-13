namespace Moonwell.Objects.Tests
{
    /// <summary>Ids in lists and references, a reference cleared to none, lists that keep repeats and the list of one level (J253 to J255).</summary>
    [Collection(StandardValuesCollection.Name)]
    public class ListAndReferenceTests : IDisposable
    {
        public ListAndReferenceTests()
        {
            StandardValues.Read = null;
        }

        public void Dispose()
        {
            StandardValues.Read = null;
        }

        [Fact]
        public void a_list_takes_an_id()
        {
            var list = new ObjectList<Moonwell.Unit>();

            list.Add("tec1");
            list.Add("tec1");
            list.Add<Footman>();

            Assert.Equal(new object[] { "tec1", typeof(Footman) }, list.Entries);
            Assert.True(list.Contains("tec1"));
            Assert.False(list.Contains("tec2"));
        }

        [Fact]
        public void a_list_takes_an_id_out()
        {
            var list = new ObjectList<Moonwell.Unit>();
            list.Add("tec1");
            list.Add<Footman>();

            list.Remove("tec1");

            Assert.Equal(new object[] { typeof(Footman) }, list.Entries);
            Assert.Equal(new[] { "add", "add", "remove" }, list.Changes.Select(change => (string)change[0]));
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        public void an_id_is_not_empty(string? id)
        {
            var list = new ObjectList<Moonwell.Unit>();

            Assert.Throws<ArgumentException>(() => list.Add(id!));
            Assert.Throws<ArgumentException>(() => list.Append(id!));
            Assert.Throws<ArgumentException>(() => list.Remove(id!));
            Assert.Throws<ArgumentException>(() => new ObjectRef<Moonwell.Unit>().Set(id!));
        }

        [Fact]
        public void a_reference_takes_an_id()
        {
            var reference = new ObjectRef<Moonwell.Unit>();

            reference.Set("tec1");

            Assert.True(reference.Is("tec1"));
            Assert.False(reference.Is<Footman>());
            Assert.Null(reference.Type);
            Assert.Equal("tec1", reference.Entry);
        }

        [Fact]
        public void a_reference_is_cleared_to_none()
        {
            var reference = new ObjectRef<Moonwell.Unit>();
            reference.Set<Footman>();

            reference.Clear();

            Assert.True(reference.IsNone());
            Assert.False(reference.Is<Footman>());
            Assert.Equal(string.Empty, reference.Entry);
            reference.Set<Footman>();
            Assert.False(reference.IsNone());
        }

        [Fact]
        public void a_reference_not_set_is_not_none()
        {
            Assert.False(new ObjectRef<Moonwell.Unit>().IsNone());
        }

        [Fact]
        public void append_keeps_a_repeat()
        {
            var list = new ObjectList<Moonwell.Unit>();

            list.Append<Footman>();
            list.Append<Footman>();
            list.Append("tec1");
            list.Append("tec1");

            Assert.Equal(new object[] { typeof(Footman), typeof(Footman), "tec1", "tec1" }, list.Entries);
            Assert.Equal(4, list.Count);
        }

        [Fact]
        public void add_after_append_adds_nothing_new()
        {
            var list = new ObjectList<Moonwell.Unit>();
            list.Append<Footman>();
            list.Append<Footman>();

            list.Add<Footman>();

            Assert.Equal(2, list.Count);
        }

        [Fact]
        public void a_repeat_counts_toward_the_most_entries()
        {
            var counts = new List<int>();
            var list = new ObjectList<Moonwell.Unit> { Grew = counts.Add };

            list.Append<Footman>();
            list.Append<Footman>();

            Assert.Equal(new[] { 1, 2 }, counts);
        }

        [Fact]
        public void a_standard_list_with_a_repeat_keeps_it()
        {
            StandardValues.Read = (id, field, level) => id == "Hpal" && field == "utra" && level == 0 ? "hfoo,hfoo,zzzz" : null;

            var trains = new Paladin().Default.Trains;

            Assert.Equal(3, trains.Count);
            Assert.Equal(3, trains.Entries.Count);
        }

        [Fact]
        public void a_level_has_a_list_of_its_own()
        {
            var list = new ObjectList<Moonwell.Unit>();
            list.Add<Footman>();

            list.At(2).Set<Arthas>();
            list.At(3).Add("tec1");

            Assert.Equal(new object[] { typeof(Footman) }, list.Entries);
            Assert.Equal(new object[] { typeof(Arthas) }, list.At(2).Entries);
            Assert.Equal(new[] { 2, 3 }, list.LevelChanges.Keys.OrderBy(level => level));
            Assert.Equal("set", (string)list.LevelChanges[2][0][0]);
            Assert.Same(list.At(2), list.At(2));
        }

        [Fact]
        public void a_level_starts_as_the_standard_list_of_that_level()
        {
            StandardValues.Read = (id, field, level) => id == "Hpal" && field == "utra" ? (level == 2 ? "hfoo,hkni" : "hfoo") : null;

            var trains = new Paladin().Default.Trains;

            Assert.Equal(2, trains.At(2).Count);
            Assert.Equal(1, trains.At(1).Count);
        }

        [Fact]
        public void a_level_counts_from_one()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ObjectList<Moonwell.Unit>().At(0));
        }

        [Fact]
        public void a_cleared_standard_reference_reads_as_none()
        {
            StandardValues.Read = (id, field, level) => id == "Hpal" && field == "uupt" ? "hfoo" : null;
            var reference = new Paladin().Default.UpgradesTo;
            Assert.False(reference.IsNone());

            reference.Clear();

            Assert.True(reference.IsNone());
        }

        [Fact]
        public void a_reference_of_each_level_set_with_no_level_sets_every_level()
        {
            var summon = new SummonsEveryLevel();

            Assert.All(new[] { 1, 2, 3 }, level => Assert.True(summon.Default.SummonedUnitType[level].Is<Footman>()));
        }

        [Fact]
        public void a_level_set_after_the_call_wins_and_a_call_after_a_level_wins_over_it()
        {
            var after = new SummonsEveryLevelThenOne();
            Assert.True(after.Default.SummonedUnitType[1].Is<Footman>());
            Assert.True(after.Default.SummonedUnitType[2].Is<Arthas>());
            Assert.True(after.Default.SummonedUnitType[3].Is<Footman>());

            var before = new SummonsOneThenEveryLevel();
            Assert.All(new[] { 1, 2, 3 }, level => Assert.True(before.Default.SummonedUnitType[level].Is<Footman>()));
        }

        [Fact]
        public void every_level_follows_the_level_count_whenever_it_is_set()
        {
            var counted = new SummonsEveryLevelThenCounts();

            counted.Default.SummonedUnitType.Resolve(counted.Default.LevelCount);

            Assert.Equal(5, counted.Default.SummonedUnitType.Count);
            Assert.All(new[] { 1, 2, 3, 4, 5 }, level => Assert.True(counted.Default.SummonedUnitType[level].Is<Footman>()));
        }

        [Fact]
        public void a_set_of_every_level_takes_only_a_reference_of_the_fields_kind()
        {
            var summon = new Moonwell.Objects.Human.Abilities.SummonWaterElemental();

            Assert.Throws<ArgumentException>(() => summon.Default.SummonedUnitType.Set<SomeAbility>());
        }

        private sealed class SomeAbility
        {
        }

        private sealed class SummonsEveryLevel : Moonwell.Objects.Human.Abilities.SummonWaterElemental
        {
            public SummonsEveryLevel()
            {
                Default.SummonedUnitType.Set<Footman>();
            }
        }

        private sealed class SummonsEveryLevelThenOne : Moonwell.Objects.Human.Abilities.SummonWaterElemental
        {
            public SummonsEveryLevelThenOne()
            {
                Default.SummonedUnitType.Set<Footman>();
                Default.SummonedUnitType[2].Set<Arthas>();
            }
        }

        private sealed class SummonsOneThenEveryLevel : Moonwell.Objects.Human.Abilities.SummonWaterElemental
        {
            public SummonsOneThenEveryLevel()
            {
                Default.SummonedUnitType[2].Set<Arthas>();
                Default.SummonedUnitType.Set<Footman>();
            }
        }

        private sealed class SummonsEveryLevelThenCounts : Moonwell.Objects.Human.Abilities.SummonWaterElemental
        {
            public SummonsEveryLevelThenCounts()
            {
                Default.SummonedUnitType.Set<Footman>();
                Default.LevelCount = 5;
            }
        }
    }
}
