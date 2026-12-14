using System.Collections.Generic;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>
    /// A simulation of a map whose assembly names RealTime shares the start date, as a built map's start does with
    /// Runtime.ShareStartDate: RealTime.Now read 1970-01-01 and reported the date as not arrived, whenever the test set
    /// sim.World.RealSeconds (seen on 0.46.0). The map's assembly here is Moonwell.Testing, which names RealTime (StartLogger,
    /// RealTimeProbe); the assembly of these tests does not, which is why they read it through those and never name it.
    /// </summary>
    public class SimulatedDateTests
    {
        private sealed class EmptyMap : Map
        {
        }

        private static int Report(Simulation sim)
        {
            var found = 0;
            foreach (var line in sim.World.Printed)
            {
                if (line.Contains("not arrived"))
                {
                    found++;
                }
            }

            return found;
        }

        /// <summary>The start reads the date the test gave, the start does not wait for it, and nothing is reported.</summary>
        [Fact]
        public void AMapThatNamesRealTimeReadsTheDateInItsStart()
        {
            var starts = new List<int>();
            var sim = Simulation.Start(new SaveMap(), components: new List<GameComponent> { new StartLogger(starts) }, realSeconds: 1793664000);
            Assert.Single(starts);
            Assert.Equal(1793664000, starts[0]);
            Assert.Equal(1793664000, RealTimeProbe.Seconds());
            Assert.Equal(0, Report(sim));
        }

        /// <summary>The date goes on with the game's time, and a later RealSeconds is the date from then on.</summary>
        [Fact]
        public void TheDateMovesWithTheGameAndCanBeSetAfterTheStart()
        {
            var sim = Simulation.Start(new SaveMap(), realSeconds: 1000);
            sim.Run(10.0f);
            Assert.Equal(1010, RealTimeProbe.Seconds());
            sim.World.RealSeconds = 90000;
            Assert.Equal(90000, RealTimeProbe.Seconds());
            sim.Run(5.0f);
            Assert.Equal(90005, RealTimeProbe.Seconds());
            Assert.Equal(0, Report(sim));
        }

        /// <summary>A map whose assembly names no RealTime shares no date: the start runs at once, and the read gives 1970 and, in a development build, the report.</summary>
        [Fact]
        public void AMapThatNamesNoRealTimeIsAsBefore()
        {
            var starts = new List<int>();
            var sim = Simulation.Start(new EmptyMap(), components: new List<GameComponent> { new StartLogger(starts) }, realSeconds: 1793664000);
            Assert.Single(starts);
            Assert.Equal(0, starts[0]);
            sim.World.RealSeconds = 5000;
            Assert.Equal(0, RealTimeProbe.Seconds());
#if DEBUG
            Assert.True(Report(sim) >= 2, "each read before a date is reported");
#endif
        }
    }
}
