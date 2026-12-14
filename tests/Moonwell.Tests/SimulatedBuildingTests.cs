using System;
using Farm = Moonwell.Objects.Human.Units.Farm;

namespace Moonwell.Generated
{
    /// <summary>
    /// A hand-written class of the shape the build writes into a map's assembly (SimulatedStart.g.cs), beside the tests that read it:
    /// the pathing tables as strings behind members of Moonwell's core. A test sets the strings, and a null is no table, as a map
    /// whose build wrote none has no such member. Without the members of the register step it registers nothing for the other tests.
    /// </summary>
    public static class SimulatedStart
    {
        public static string? UnitTypes;

        public static string? Buildings;

        public static string? PathingUnitTypes()
        {
            return UnitTypes;
        }

        public static string? PathingBuildings()
        {
            return Buildings;
        }
    }
}

namespace Moonwell.Tests
{
    /// <summary>
    /// A simulation answers Paths.CanBuild, BuildPlace and BuildSpots for a building type: from the tables the map's last build
    /// wrote into its assembly, which sim.InstallPathing() applies after the install that clears them, or from
    /// sim.Ground.Building(...) by hand. Without either the type's row is missing and each of them throws (seen on 0.46.0).
    /// </summary>
    public class SimulatedBuildingTests
    {
        private sealed class EmptyMap : Map
        {
        }

        private static void Clear()
        {
            Moonwell.Generated.SimulatedStart.UnitTypes = null;
            Moonwell.Generated.SimulatedStart.Buildings = null;
        }

        /// <summary>The build's building table reaches CanBuild, BuildPlace and BuildSpots by sim.InstallPathing(), with no hand row.</summary>
        [Fact]
        public void TheBuildsBuildingTableAnswersCanBuildBuildPlaceAndBuildSpots()
        {
            try
            {
                Moonwell.Generated.SimulatedStart.Buildings = "hhou4x4,2,0,-;htow16x16,2,0,g";
                var sim = Simulation.Start(new EmptyMap());
                var ground = sim.InstallPathing();

                Assert.True(Paths.CanBuild<Farm>(0.0f, 0.0f));
                Assert.True(Paths.BuildPlace<Farm>(100.0f, -100.0f) == new Vector2(64.0f, -64.0f));
                ground.Block(-200.0f, -200.0f, 200.0f, 200.0f, GroundKinds.Build);
                Assert.False(Paths.CanBuild<Farm>(0.0f, 0.0f));
                var spots = Paths.BuildSpots<Farm>(0.0f, 0.0f, 3);
                Assert.Equal(3, spots.Count);
                foreach (var spot in spots)
                {
                    Assert.True(Paths.CanBuild<Farm>(spot.X, spot.Y));
                }

                // A second install clears the tables and takes the build's in again.
                sim.InstallPathing();
                Assert.True(Paths.CanBuild<Farm>(0.0f, 0.0f));
            }
            finally
            {
                Clear();
            }
        }

        /// <summary>The build's unit types' table reaches CollisionOf and MovementOf, and a type given by hand comes on top of it.</summary>
        [Fact]
        public void TheBuildsUnitTypesAreKnownAndAHandTypeWinsOverThem()
        {
            try
            {
                Moonwell.Generated.SimulatedStart.UnitTypes = "hfoog31,hgryy8";
                var sim = Simulation.Start(new EmptyMap());
                var ground = sim.InstallPathing();
                Assert.Equal(31.0f, Paths.CollisionOf(ObjectTypes.FourCC("hfoo")));
                Assert.Equal(Movement.Fly, Paths.MovementOf(ObjectTypes.FourCC("hgry")));
                ground.UnitType("hfoo", 40.0f);
                Assert.Equal(40.0f, Paths.CollisionOf(ObjectTypes.FourCC("hfoo")));
                Assert.Equal(Movement.Fly, Paths.MovementOf(ObjectTypes.FourCC("hgry")));
            }
            finally
            {
                Clear();
            }
        }

        /// <summary>A building given by hand answers where the build wrote no table, and a hand row for a type of the build's replaces it and keeps the others.</summary>
        [Fact]
        public void ABuildingGivenByHandAnswersAndComesOnTopOfTheBuildsTable()
        {
            try
            {
                var sim = Simulation.Start(new EmptyMap());
                var ground = sim.InstallPathing();
                Assert.Throws<ArgumentException>(() => Paths.CanBuild<Farm>(0.0f, 0.0f));

                ground.Building("hhou", 4, 4);
                Assert.True(Paths.CanBuild<Farm>(0.0f, 0.0f));
                Assert.True(Paths.BuildPlace<Farm>(100.0f, -100.0f) == new Vector2(64.0f, -64.0f));
                ground.Block(-200.0f, -200.0f, 200.0f, 200.0f, GroundKinds.Build);
                Assert.False(Paths.CanBuild<Farm>(0.0f, 0.0f));
                Assert.Equal(3, Paths.BuildSpots<Farm>(0.0f, 0.0f, 3).Count);

                Moonwell.Generated.SimulatedStart.Buildings = "hhou4x4,2,0,-;htow16x16,2,0,g";
                sim = Simulation.Start(new EmptyMap());
                ground = sim.InstallPathing();
                ground.Building("hhou", 2, 2);
                Assert.True(Paths.BuildPlace<Farm>(100.0f, -100.0f) == new Vector2(96.0f, -96.0f));
                Assert.True(Paths.CanBuild(ObjectTypes.FourCC("htow"), 0.0f, 0.0f));
            }
            finally
            {
                Clear();
            }
        }

        /// <summary>A building given by hand refuses an id that is not four characters and a side outside 1 to 64.</summary>
        [Fact]
        public void ABuildingGivenByHandIsChecked()
        {
            var sim = Simulation.Start(new EmptyMap());
            var ground = sim.InstallPathing();
            Assert.Throws<ArgumentException>(() => ground.Building("hho", 4, 4));
            Assert.Throws<ArgumentException>(() => ground.Building("hhou", 0, 4));
            Assert.Throws<ArgumentException>(() => ground.Building("hhou", 4, 65));
        }
    }
}
