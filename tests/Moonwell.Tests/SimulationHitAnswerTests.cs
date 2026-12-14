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

        /// <summary>A footman on hold position is left standing: the game was not measured for one, and the play keeps its order.</summary>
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
    }
}
