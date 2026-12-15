using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>What an idle unit does when an attack hits it from outside its acquisition range, as the game showed (12-14, 3.0.1.24371): a Glaive Thrower (range 1150) hit idle units 700 to 1100 away; a footman turned, walked to the attacker and attacked it, and a peasant moved 285 directly away and stopped.</summary>
    public class SimulationHitAnswerTests
    {
        /// <summary>A footman 900 from a glaive thrower stands until the hit lands, then walks to the attacker and hurts it. Without the answer it stood where it was, hit again and again.</summary>
        [Fact]
        public void AnIdleFootmanHitFromFarWalksToItsAttackerAndAttacksIt()
        {
            var sim = Simulation.Start();
            var glaive = Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 900.0f, 0.0f, Game.Instance);
            sim.Run(0.5f);
            Assert.Equal(900.0f, footman.X);
            Assert.Equal("", footman.CurrentOrder);

            Assert.True(sim.RunUntil(() => footman.Life < footman.MaxLife, 5.0f));
            sim.Run(6.0f);
            Assert.True(footman.X < 200.0f);
            Assert.Equal("attack", footman.CurrentOrder);
            Assert.True(glaive.Life < glaive.MaxLife);
        }

        /// <summary>A peasant 800 from the glaive thrower moves directly away 285 when the hit lands, stops there, and never attacks back (it read 1085 away in the game).</summary>
        [Fact]
        public void AnIdlePeasantHitFromFarMovesAwayAndStops()
        {
            var sim = Simulation.Start();
            var glaive = Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            var peasant = Unit.Create<Human.Units.Peasant>(Player.One, 800.0f, 0.0f, Game.Instance);
            Assert.True(sim.RunUntil(() => peasant.Life < peasant.MaxLife, 5.0f));
            sim.Run(1.8f);
            Assert.InRange(peasant.X, 1084.0f, 1086.0f);
            Assert.Equal(0.0f, peasant.Y);
            Assert.Equal("", peasant.CurrentOrder);
            Assert.Equal(glaive.MaxLife, glaive.Life);
        }

        /// <summary>An idle footman hit by a dragonhawk rider, which it may not attack (a flyer), does not take it as a target: it runs 292 straight away, its order reading attack during the run, and stands idle there (seen 12-15: about 292, one run for each hit). Without the rule it walked to the dragonhawk rider.</summary>
        [Fact]
        public void AnIdleFootmanHitByAFlyerRunsAwayAbout292()
        {
            var sim = Simulation.Start();
            var flyer = Unit.Create<Human.Units.DragonhawkRider>(Player.Two, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 300.0f, 0.0f, Game.Instance);
            flyer.Order("holdposition");
            Assert.True(sim.RunUntil(() => footman.Life < footman.MaxLife, 5.0f));
            sim.Run(0.2f);
            Assert.Equal("attack", footman.CurrentOrder);
            Assert.True(footman.X > 300.0f);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "", 5.0f));
            Assert.InRange(footman.X, 591.0f, 593.0f);
            Assert.Equal(0.0f, footman.Y);
            Assert.Equal(flyer.MaxLife, flyer.Life);
        }

        /// <summary>A footman on hold position is left standing (seen 12-15: no move, no turn, no event, hit from outside its range); the play keeps its order. This held before 0.53.0, and the test pins it.</summary>
        [Fact]
        public void AHeldFootmanHitFromFarStaysWhereItIs()
        {
            var sim = Simulation.Start();
            Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 900.0f, 0.0f, Game.Instance);
            footman.Order("holdposition");
            Assert.True(sim.RunUntil(() => footman.Life < footman.MaxLife, 5.0f));
            sim.Run(3.0f);
            Assert.Equal(900.0f, footman.X);
        }

        /// <summary>A footman of an owner at 900, hit by a glaive thrower of the other (the creep's is ordered at it, as a player's unit never acquires a creep) until its first hit lands: the simulation, the footman, the glaive thrower and the time of the hit. The glaive thrower is paused after the hit, so that it hits no more.</summary>
        private static (Simulation Sim, Unit Footman, Unit Glaive, float Hit) HitOnce(bool creep)
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(creep ? Player.NeutralAggressive : Player.One, 900.0f, 0.0f, Game.Instance);
            var glaive = Unit.Create<NightElf.Units.GlaiveThrower>(creep ? Player.One : Player.Two, 0.0f, 0.0f, Game.Instance);
            if (creep)
            {
                glaive.OrderOn("attack", footman);
            }

            Assert.True(sim.RunUntil(() => footman.Life < footman.MaxLife, 5.0f));
            glaive.IsPaused = true;
            return (sim, footman, glaive, sim.Time);
        }

        /// <summary>The chase that answers a hit ends 9.0 s after the hit, even in melee with the attacker: the footman then walks back to where it stood (order move) and reads idle there (seen 12-15: 9.00, 9.01, 9.00 and 9.01 s, no leash by distance; a creep did the same). The attacker took only the hits of the time it was reached. Without the limit the footman fought on until the glaive thrower died.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheChaseThatAnswersAHitEndsAfterNineSecondsAndWalksHome(bool creep)
        {
            var (sim, footman, glaive, hit) = HitOnce(creep);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "move", 12.0f));
            Assert.InRange(sim.Time - hit, 8.98f, 9.04f);
            var life = glaive.Life;
            Assert.InRange(glaive.MaxLife - life, 1.0f, 7 * 14.0f);
            Assert.True(footman.X < 300.0f);

            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "", 8.0f));
            Assert.Equal(900.0f, footman.X);
            Assert.Equal(0.0f, footman.Y);
            sim.Run(3.0f);
            Assert.Equal(900.0f, footman.X);
            Assert.Equal(life, glaive.Life);
        }

        /// <summary>A fight a unit acquired itself has no such limit: two idle footmen fight on past 9 s (16 s were seen in the game). The play did so before; this pins it.</summary>
        [Fact]
        public void AFightAUnitAcquiredItselfRunsPastNineSeconds()
        {
            var sim = Simulation.Start();
            var one = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var two = Unit.Create<Human.Units.Footman>(Player.Two, 300.0f, 0.0f, Game.Instance);
            sim.Run(16.0f);
            Assert.Equal("attack", one.CurrentOrder);
            Assert.Equal("attack", two.CurrentOrder);
            Assert.True(one.X > 20.0f && one.X < 280.0f);
        }

        /// <summary>A peasant on hold position stands where it is when hit from far, too (seen 12-15), where an idle one runs 285.</summary>
        [Fact]
        public void AHeldPeasantHitFromFarStaysWhereItIs()
        {
            var sim = Simulation.Start();
            Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            var peasant = Unit.Create<Human.Units.Peasant>(Player.One, 900.0f, 0.0f, Game.Instance);
            peasant.Order("holdposition");
            Assert.True(sim.RunUntil(() => peasant.Life < peasant.MaxLife, 5.0f));
            sim.Run(3.0f);
            Assert.Equal(900.0f, peasant.X);
        }
    }
}
