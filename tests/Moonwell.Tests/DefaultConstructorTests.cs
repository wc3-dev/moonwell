using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>When the constructor of a class of Moonwell.Objects runs on .NET (the simulation, the build, a test): the kind base's reads of a default and the plain Unit's, which the game's Lua does not run alike (ObjectLuaTests).</summary>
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
        public void a_default_is_made_by_the_constructor_once_whichever_read_comes_first()
        {
            CountedKnight.Made = 0;
            Simulation.Start(new EmptyMap());
            var registered = CountedKnight.Made;
            Expect.Equal(1, registered, "registering the class runs it once");

            Expect.True(StandardUnit.DefaultOf<CountedKnight>().GoldCost > 0, "the class's default with every field");
            Expect.Equal(registered + 1, CountedKnight.Made, "the first read of the class's default runs the constructor once, as the plain Unit's read does");
            Expect.True(Unit.DefaultOf<CountedKnight>().MaxLife > 0, "through the plain Unit");
            Expect.Equal(registered + 1, CountedKnight.Made, "a later read runs none");
        }

        [Fact]
        public void the_simulation_reads_the_default_for_the_first_unit_of_a_class_and_a_units_own_default_reads_run_none()
        {
            CountedFoot.Made = 0;
            Simulation.Start(new EmptyMap());
            var registered = CountedFoot.Made;

            var unit = Unit.Create<CountedFoot>(Player.One, 0f, 0f, Game.Instance);
            Expect.Equal(registered + 2, CountedFoot.Made, "the unit's constructor, and the class's default the simulation reads for the unit's numbers");
            Expect.Equal(12, unit.Default.GoldCost, "a unit's Default, the kind base's");
            Expect.Equal(12, StandardUnit.DefaultOf<CountedFoot>().GoldCost, "the class's default with every field");
            Expect.Equal(registered + 2, CountedFoot.Made, "runs none");
            Unit.Create<CountedFoot>(Player.One, 100f, 0f, Game.Instance);
            Expect.Equal(registered + 3, CountedFoot.Made, "a second unit runs its own only");
        }
    }
}
