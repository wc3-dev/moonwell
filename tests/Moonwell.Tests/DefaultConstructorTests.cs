using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>When the constructor of a class of Moonwell.Objects runs on .NET (the simulation, the build, a test): a class runs once when it is registered and once for each object, and no read of a default runs it, as in the game (ObjectLuaTests, DefaultRunCases).</summary>
    public class DefaultConstructorTests
    {
        private sealed class EmptyMap : Map
        {
        }

        [ObjectId("h0c1")]
        private sealed class CountedFoot : Human.Units.Footman
        {
            public static int Made;

            public CountedFoot()
            {
                Made++;
                Default.GoldCost = 12;
            }
        }

        [ObjectId("h0c4")]
        private class CountedBase : Human.Units.Footman
        {
            public static int Made;

            public CountedBase()
            {
                Made++;
                Default.GoldCost = 12;
            }
        }

        [ObjectId("h0c3")]
        private sealed class CountedSergeant : CountedBase
        {
            public static int SergeantMade;

            public CountedSergeant()
            {
                SergeantMade++;
            }
        }

        [ObjectId("h0c2")]
        private sealed class CountedKnight : Human.Units.Knight
        {
            public static int Made;

            public CountedKnight()
            {
                Made++;
            }
        }

        [Fact]
        public void no_read_of_a_default_runs_the_constructor_whichever_comes_first()
        {
            CountedKnight.Made = 0;
            Simulation.Start(new EmptyMap());
            var registered = CountedKnight.Made;
            Expect.Equal(1, registered, "registering the class runs it once");

            Expect.True(StandardUnit.DefaultOf<CountedKnight>().GoldCost > 0, "the class's default with every field");
            Expect.Equal(1, CountedKnight.Made, "the class's default runs none");
            Expect.True(Unit.DefaultOf<CountedKnight>().MaxLife > 0, "through the plain Unit");
            Expect.Equal(1, CountedKnight.Made, "the plain Unit's read runs none");
        }

        [Fact]
        public void a_unit_runs_its_own_constructor_only_and_its_default_reads_run_none()
        {
            CountedFoot.Made = 0;
            Simulation.Start(new EmptyMap());
            Expect.Equal(1, CountedFoot.Made, "registering the class runs it once");

            var unit = Unit.Create<CountedFoot>(Player.One, 0f, 0f, Game.Instance);
            Expect.Equal(2, CountedFoot.Made, "the unit's constructor only, as the simulation reads the registered class's default for the unit's numbers");
            Expect.Equal(12, unit.Default.GoldCost, "a unit's Default, the kind base's");
            Expect.Equal(12, StandardUnit.DefaultOf<CountedFoot>().GoldCost, "the class's default with every field");
            Expect.True(Unit.DefaultOf<CountedFoot>().MaxLife > 0, "the plain Unit's read");
            Expect.Equal(2, CountedFoot.Made, "runs none");
            Unit.Create<CountedFoot>(Player.One, 100f, 0f, Game.Instance);
            Expect.Equal(3, CountedFoot.Made, "a second unit runs its own only");
        }

        [Fact]
        public void a_class_under_a_declared_class_runs_the_base_for_each_object_and_reads_run_none()
        {
            CountedBase.Made = 0;
            CountedSergeant.SergeantMade = 0;
            Simulation.Start(new EmptyMap());
            Expect.Equal(2, CountedBase.Made, "registering each class runs the base's constructor");
            Expect.Equal(1, CountedSergeant.SergeantMade, "the class under it ran once");

            Expect.Equal(12, StandardUnit.DefaultOf<CountedSergeant>().GoldCost, "its default has the base's value");
            Unit.Create<CountedSergeant>(Player.One, 0f, 0f, Game.Instance);
            Expect.Equal(3, CountedBase.Made, "a unit runs the base's once");
            Expect.Equal(2, CountedSergeant.SergeantMade, "and its own once");
        }
    }
}
