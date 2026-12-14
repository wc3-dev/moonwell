using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>Where the simulation's fights begin, as the game measured them (12-14, 3.0.1.24371): an idle unit acquires an enemy within its acquisition range plus both collision sizes, and a swing starts within the attack range plus both sizes. The units are the standard ones, so their sizes are the object data's.</summary>
    public class SimulationRangeTests
    {
        /// <summary>Whether an idle attacker of a type, at the origin, has taken an enemy of another type that far away on its first step.</summary>
        private static bool Acquires<TAttacker, TTarget>(float distance)
            where TAttacker : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<TAttacker>(Player.One, 0.0f, 0.0f, Game.Instance);
            Unit.Create<TTarget>(Player.Two, distance, 0.0f, Game.Instance);
            sim.Run(0.02f);
            return attacker.CurrentOrder == "attack";
        }

        /// <summary>A footman (range 500, size 31) acquired a peasant (16) up to 547 and not at 550. Without the sizes it stopped at 500.</summary>
        [Fact]
        public void AFootmanAcquiresAPeasantUpTo547()
        {
            Assert.True(Acquires<Human.Units.Footman, Human.Units.Peasant>(547.0f));
            Assert.False(Acquires<Human.Units.Footman, Human.Units.Peasant>(550.0f));
        }

        /// <summary>A footman acquired a tauren (48) up to 579 and not at 582.</summary>
        [Fact]
        public void AFootmanAcquiresATaurenUpTo579()
        {
            Assert.True(Acquires<Human.Units.Footman, Orc.Units.Tauren>(579.0f));
            Assert.False(Acquires<Human.Units.Footman, Orc.Units.Tauren>(582.0f));
        }

        /// <summary>A dragonhawk rider (range 600, size 8) acquired a tauren up to 656 and not at 659.</summary>
        [Fact]
        public void ADragonhawkAcquiresATaurenUpTo656()
        {
            Assert.True(Acquires<Human.Units.DragonhawkRider, Orc.Units.Tauren>(656.0f));
            Assert.False(Acquires<Human.Units.DragonhawkRider, Orc.Units.Tauren>(659.0f));
        }

        /// <summary>An enemy its owner cannot see is not acquired, where the same enemy at the same place is.</summary>
        [Fact]
        public void AnEnemyItsOwnerCannotSeeIsNotAcquired()
        {
            var sim = Simulation.Start();
            var seen = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            Unit.Create<Human.Units.Footman>(Player.Two, 200.0f, 0.0f, Game.Instance);
            var blind = Unit.Create<Human.Units.Footman>(Player.Three, 0.0f, 3000.0f, Game.Instance);
            var hidden = Unit.Create<Human.Units.Footman>(Player.Four, 200.0f, 3000.0f, Game.Instance);
            sim.World.Dummies.Hide(Player.Three.Handle, hidden.Handle);
            sim.Run(0.02f);
            Assert.Equal("attack", seen.CurrentOrder);
            Assert.Equal("", blind.CurrentOrder);
        }

        /// <summary>The attacker of a type, at the origin, and a held enemy of another type a distance away, run for two seconds: how far the attacker walked, and whether the enemy was hurt.</summary>
        private static (float Walked, bool Hurt) Fights<TAttacker, TTarget>(float distance)
            where TAttacker : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<TAttacker>(Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create<TTarget>(Player.Two, distance, 0.0f, Game.Instance);
            target.Order("holdposition");
            var life = target.Life;
            attacker.OrderOn("attack", target);
            sim.Run(2.0f);
            return (attacker.X, target.Life < life);
        }

        /// <summary>A footman (range 90, size 31) swings at a peasant (16) from 137 apart where it stands, and from 140 it walks in to 137 first. Without the sizes it walked to 90.</summary>
        [Fact]
        public void AMeleeSwingStartsAtRangeAndBothSizes()
        {
            var there = Fights<Human.Units.Footman, Human.Units.Peasant>(137.0f);
            Assert.Equal(0.0f, there.Walked);
            Assert.True(there.Hurt);

            var walking = Fights<Human.Units.Footman, Human.Units.Peasant>(140.0f);
            Assert.InRange(walking.Walked, 2.99f, 3.01f);
            Assert.True(walking.Hurt);
        }

        /// <summary>A rifleman (range 400, size 32) swings at a footman (31) from 463 apart where it stands, and from 466 it walks in to 463 first: a ranged attacker starts where a melee one does.</summary>
        [Fact]
        public void ARangedSwingStartsAtRangeAndBothSizes()
        {
            var there = Fights<Human.Units.Rifleman, Human.Units.Footman>(463.0f);
            Assert.Equal(0.0f, there.Walked);
            Assert.True(there.Hurt);

            var walking = Fights<Human.Units.Rifleman, Human.Units.Footman>(466.0f);
            Assert.InRange(walking.Walked, 2.99f, 3.01f);
            Assert.True(walking.Hurt);
        }
    }
}
