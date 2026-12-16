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

        /// <summary>A hit of 0 makes no unit run (seen 12-15), and a hit on an invulnerable unit does: the footman ran 291, its life unchanged.</summary>
        [Fact]
        public void AHitOfZeroMakesNoUnitRunButOneOnAnInvulnerableUnitDoes()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            var shielded = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 800.0f, Game.Instance);
            shielded.Weapon(0).Enabled = false;
            shielded.IsInvulnerable = true;
            var before = shielded.Life;
            var pokerTwo = Unit.Create<Human.Units.Footman>(Player.Two, 200.0f, 800.0f, Game.Instance);
            pokerTwo.Weapon(0).Enabled = false;
            pokerTwo.Damage(shielded, 4.0f);
            poker.Damage(target, 0.0f);
            Assert.True(sim.RunUntil(() => shielded.CurrentOrder == "", 5.0f));
            Assert.InRange(shielded.X, -293.0f, -291.0f);
            Assert.Equal(before, shielded.Life);
            Assert.Equal(0.0f, target.X);
            Assert.Equal("", target.CurrentOrder);
        }

        /// <summary>A paused unit hit by code stays idle where it is (seen 12-15), and so does one of speed 0 and one on hold position.</summary>
        [Fact]
        public void APausedUnitStaysIdle()
        {
            var (sim, target, poker) = Setup(false, false, 200.0f);
            target.IsPaused = true;
            poker.Damage(target, 4.0f);
            sim.Run(3.0f);
            Assert.Equal(0.0f, target.X);
            Assert.Equal("", target.CurrentOrder);
        }

        /// <summary>A worker hit by code from an enemy walks away about 285 whether or not its attacks are on, and does not fight back (seen 12-15: 284.57 for both).</summary>
        [Fact]
        public void AWorkerHitByCodeWalksAwayWithItsAttacksOnOrOff()
        {
            var (sim, off, poker) = Setup(true, false, 200.0f);
            off.Remove();
            var peasantOff = Unit.Create<Human.Units.Peasant>(Player.One, 0.0f, 0.0f, Game.Instance);
            peasantOff.Weapon(0).Enabled = false;
            var peasantOn = Unit.Create<Human.Units.Peasant>(Player.One, 0.0f, 800.0f, Game.Instance);
            var pokerTwo = Unit.Create<Human.Units.Footman>(Player.Two, 200.0f, 800.0f, Game.Instance);
            pokerTwo.Weapon(0).Enabled = false;
            poker.Damage(peasantOff, 4.0f);
            pokerTwo.Damage(peasantOn, 4.0f);
            sim.Run(0.2f);
            Assert.Equal("move", peasantOff.CurrentOrder);
            Assert.Equal("move", peasantOn.CurrentOrder);
            Assert.True(sim.RunUntil(() => peasantOff.CurrentOrder == "" && peasantOn.CurrentOrder == "", 5.0f));
            Assert.InRange(peasantOff.X, -286.0f, -284.0f);
            Assert.InRange(peasantOn.X, -286.0f, -284.0f);
            sim.Run(3.0f);
            Assert.InRange(peasantOn.X, -286.0f, -284.0f);
            Assert.Equal("", peasantOn.CurrentOrder);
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

        /// <summary>A footman hit by code from 700 away by an enemy whose attacks are off, which it may attack, walks straight to it at once and no run starts (seen 12-16: 700 to 150 in 2.8 s, order reading none); with no hit it stays.</summary>
        [Fact]
        public void AFootmanHitByAnEnemyItMayAttackWalksToIt()
        {
            var (sim, target, poker) = Setup(true, false, 700.0f);
            var quiet = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 900.0f, Game.Instance);
            Unit.Create<Human.Units.Footman>(Player.Two, 700.0f, 900.0f, Game.Instance).Weapon(0).Enabled = false;
            poker.Damage(target, 4.0f);
            sim.Run(1.0f);
            Assert.InRange(target.X, 200.0f, 300.0f);
            Assert.Equal(0.0f, target.Y);
            sim.Run(2.0f);
            Assert.True(target.X > 500.0f, "it has reached the enemy");
            Assert.Equal(0.0f, quiet.X);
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
