using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>A unit hurt by code from an enemy it does not fight back against walks straight away from it, as the game did (12-15, 3.0.1.24371): a footman with its attacks off, or hit by a Locust unit, ran 290 for each hit; hits during the run did not lengthen it; a farm and a unit whose life was lowered stayed.</summary>
    public class SimulationCodeHitTests
    {
        /// <summary>A footman of Player One at 0, 0 (attacks off when asked) and a footman of Player Two a distance east that does not swing, with Locust when asked.</summary>
        private static (Simulation Sim, Unit Target, Unit Poker) Setup(bool targetAttacks, bool locust, float distance)
        {
            var sim = Simulation.Start();
            var target = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var poker = Unit.Create<Human.Units.Footman>(Player.Two, distance, 0.0f, Game.Instance);
            poker.Weapon(0).Enabled = false;
            if (!targetAttacks)
            {
                target.Weapon(0).Enabled = false;
            }

            if (locust)
            {
                sim.World.AddAbility(poker.Handle, ObjectTypes.FourCC("Aloc"));
            }

            return (sim, target, poker);
        }

        /// <summary>A footman with its attacks off, hit once by code, runs about 292 straight away from the hit with its order reading attack, then stands idle there.</summary>
        [Fact]
        public void AUnitWithItsAttacksOffRunsAwayFromACodeHit()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            poker.Damage(target, 4.0f);
            sim.Run(0.3f);
            Assert.Equal("attack", target.CurrentOrder);
            Assert.True(target.X < 0.0f);

            Assert.True(sim.RunUntil(() => target.CurrentOrder == "", 5.0f));
            Assert.InRange(target.X, -293.0f, -291.0f);
            Assert.Equal(0.0f, target.Y);
        }

        /// <summary>Hits while it runs do not lengthen the run, and a hit after it stops starts another (seen 12-15).</summary>
        [Fact]
        public void HitsDuringTheRunDoNotLengthenItAndTheNextAfterItStartsAnother()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            poker.Damage(target, 4.0f);
            sim.Run(0.5f);
            poker.Damage(target, 4.0f);
            sim.Run(0.5f);
            poker.Damage(target, 4.0f);
            Assert.True(sim.RunUntil(() => target.CurrentOrder == "", 5.0f));
            Assert.InRange(target.X, -293.0f, -291.0f);

            sim.Run(0.5f);
            poker.Damage(target, 4.0f);
            Assert.True(sim.RunUntil(() => target.CurrentOrder == "attack", 2.0f));
            Assert.True(sim.RunUntil(() => target.CurrentOrder == "", 5.0f));
            Assert.InRange(target.X, -585.0f, -583.0f);
        }

        /// <summary>A hit that did not land makes no unit run: one on an invulnerable unit, and one of 0 (not measured; the run follows a hit that hurt).</summary>
        [Fact]
        public void AHitThatDidNotLandMakesNoUnitRun()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            var shielded = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 800.0f, Game.Instance);
            shielded.Weapon(0).Enabled = false;
            shielded.IsInvulnerable = true;
            poker.Damage(shielded, 4.0f);
            poker.Damage(target, 0.0f);
            sim.Run(2.0f);
            Assert.Equal(0.0f, shielded.X);
            Assert.Equal(0.0f, target.X);
            Assert.Equal("", target.CurrentOrder);
        }

        /// <summary>A footman with its attacks on, hit by a unit with Locust, which it cannot attack, runs away as well (seen 12-15).</summary>
        [Fact]
        public void AFootmanHitByALocustUnitRunsAway()
        {
            var (sim, target, poker) = Setup(true, true, 700.0f);
            poker.Damage(target, 4.0f);
            Assert.True(sim.RunUntil(() => target.CurrentOrder == "attack", 1.0f));
            Assert.True(sim.RunUntil(() => target.CurrentOrder == "", 5.0f));
            Assert.InRange(target.X, -293.0f, -291.0f);
        }

        /// <summary>A unit hit by code from an enemy it may attack is not turned by it in the simulation (not measured from afar): the footman stays where it stood.</summary>
        [Fact]
        public void AFootmanHitByAnEnemyItMayAttackStays()
        {
            var (sim, target, poker) = Setup(true, false, 700.0f);
            poker.Damage(target, 4.0f);
            sim.Run(2.0f);
            Assert.Equal(0.0f, target.X);
        }

        /// <summary>A farm stays, a unit whose life is lowered in place of damage stays, and a unit on hold position stays (a farm and the life seen 12-15; hold position not measured for code).</summary>
        [Fact]
        public void AFarmALoweredLifeAndAHeldUnitStay()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            var farm = Unit.Create<Human.Units.Farm>(Player.One, 0.0f, 800.0f, Game.Instance);
            var lowered = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, -800.0f, Game.Instance);
            lowered.Weapon(0).Enabled = false;
            var held = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 1600.0f, Game.Instance);
            held.Weapon(0).Enabled = false;
            held.Order("holdposition");
            poker.Damage(farm, 4.0f);
            poker.Damage(held, 4.0f);
            lowered.Life -= 4.0f;
            sim.Run(3.0f);
            Assert.Equal(800.0f, farm.Y);
            Assert.Equal(0.0f, lowered.X);
            Assert.Equal(-800.0f, lowered.Y);
            Assert.Equal(0.0f, held.X);
            Assert.Equal(1600.0f, held.Y);
        }
    }
}
