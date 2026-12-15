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

        /// <summary>A footman of a move speed, a distance from a glaive thrower, hit once (the glaive thrower is paused after the hit, and may be freed with IsPaused): the simulation, the footman, the glaive thrower and the time of the hit.</summary>
        private static (Simulation Sim, Unit Footman, Unit Glaive, float Hit) HitFrom(float distance, float speed)
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(Player.One, distance, 0.0f, Game.Instance);
            footman.MoveSpeed = speed;
            var glaive = Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            Assert.True(sim.RunUntil(() => footman.Life < footman.MaxLife, 5.0f));
            glaive.IsPaused = true;
            return (sim, footman, glaive, sim.Time);
        }

        /// <summary>The chase that answers a hit lasts by the victim's move speed (seen 12-15, hit once from 1100): 11.0 s at 150, 9.0 s at 270, 7.0 s at 350. Before, 9.0 s for every speed.</summary>
        [Theory]
        [InlineData(150.0f, 11.0f)]
        [InlineData(270.0f, 9.0f)]
        [InlineData(350.0f, 7.0f)]
        public void TheChaseThatAnswersAHitLastsByTheVictimsSpeed(float speed, float seconds)
        {
            var (sim, footman, _, hit) = HitFrom(1100.0f, speed);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "move", 14.0f));
            Assert.InRange(sim.Time - hit, seconds - 0.02f, seconds + 0.05f);
        }

        /// <summary>A later hit by the attacker pushes the end to 5.0 s after it, when that is later than the window's end, and does not when it is earlier (seen 12-15: hits at 0.98 and 4.20 s with an 11 s window ended at 12.0). Before, no hit moved the end.</summary>
        [Fact]
        public void ALaterHitPushesTheEndToFiveSecondsAfterItAnEarlyOneDoesNot()
        {
            var (sim, footman, glaive, hit) = HitFrom(900.0f, 270.0f);
            sim.Run(1.0f);
            glaive.IsPaused = false;
            var life = footman.Life;
            Assert.True(sim.RunUntil(() => footman.Life < life, 4.0f));
            glaive.IsPaused = true;
            Assert.True(sim.Time - hit < 4.0f);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "move", 14.0f));
            Assert.InRange(sim.Time - hit, 8.98f, 9.05f);

            (sim, footman, glaive, hit) = HitFrom(900.0f, 270.0f);
            sim.Run(7.5f);
            glaive.IsPaused = false;
            life = footman.Life;
            Assert.True(sim.RunUntil(() => footman.Life < life, 4.0f));
            glaive.IsPaused = true;
            var later = sim.Time;
            Assert.True(later - hit > 4.0f);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "move", 14.0f));
            Assert.InRange(sim.Time - later, 4.98f, 5.05f);
        }

        /// <summary>Hits that keep coming, closer than 5 s apart, never end the chase (seen 12-15: 24 s). Before, it gave up at 9 s.</summary>
        [Fact]
        public void HitsThatKeepComingKeepTheChaseGoing()
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 900.0f, 0.0f, Game.Instance);
            Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
            for (var i = 0; i < 20; i++)
            {
                sim.Run(1.0f);
                Assert.NotEqual("move", footman.CurrentOrder);
            }
        }

        /// <summary>A hit while the unit walks home is ignored, and one after it stands idle again is answered anew (seen 12-15). Held before; this pins it.</summary>
        [Fact]
        public void AHitOnTheWalkHomeIsIgnoredAndOneAtHomeIsAnswered()
        {
            var (sim, footman, glaive, _) = HitFrom(900.0f, 270.0f);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "move", 14.0f));
            glaive.IsPaused = false;
            sim.Run(0.5f);
            Assert.Equal("move", footman.CurrentOrder);
            Assert.True(sim.RunUntil(() => footman.CurrentOrder == "attack", 14.0f));
            Assert.True(footman.X > 880.0f);
        }

        /// <summary>An attacker 600 away at the hit is chased with no limit (seen 12-15: none at 500, 650 and 700, 24 s). Before, the chase ended at 9 s.</summary>
        [Fact]
        public void AnAttackerWithin750IsChasedWithNoLimit()
        {
            var (sim, footman, _, hit) = HitFrom(600.0f, 270.0f);
            sim.RunUntil(() => sim.Time - hit > 20.0f, 25.0f);
            Assert.Equal("attack", footman.CurrentOrder);
        }

        /// <summary>An attacker removed from the game at the hit leaves the unit where it is (seen 12-15: 18 of 18). Held before; this pins it, for the times of removal at which the hit still landed.</summary>
        [Fact]
        public void AnAttackerRemovedAtTheHitMovesNothing()
        {
            var landed = 0;
            for (var t = 0.2f; t < 2.5f; t += 0.1f)
            {
                var sim = Simulation.Start();
                var footman = Unit.Create<Human.Units.Footman>(Player.One, 900.0f, 0.0f, Game.Instance);
                var glaive = Unit.Create<NightElf.Units.GlaiveThrower>(Player.Two, 0.0f, 0.0f, Game.Instance);
                sim.Run(t);
                if (footman.Life < footman.MaxLife)
                {
                    break;
                }

                glaive.Remove();
                sim.Run(3.0f);
                if (footman.Life < footman.MaxLife)
                {
                    landed++;
                    Assert.Equal(900.0f, footman.X);
                }
            }

            Assert.True(landed > 0);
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
