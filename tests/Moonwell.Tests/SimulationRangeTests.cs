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

        /// <summary>A held attacker of a type, at the origin, and a held enemy of another type a distance away, run for three seconds: how far the attacker walked, and whether the enemy was hurt.</summary>
        private static (float Walked, bool Hurt) HeldFights<TAttacker, TTarget>(float distance)
            where TAttacker : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<TAttacker>(Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create<TTarget>(Player.Two, distance, 0.0f, Game.Instance);
            attacker.Order("holdposition");
            target.Order("holdposition");
            var life = target.Life;
            sim.Run(3.0f);
            return (attacker.X, target.Life < life);
        }

        /// <summary>A held footman (range 90, size 31) swung at a held footman from 152 apart and not from 155, and never moved (seen 12-14). Without the sizes it swung only to 90.</summary>
        [Fact]
        public void AHeldMeleeSwingStartsAtRangeAndBothSizes()
        {
            var near = HeldFights<Human.Units.Footman, Human.Units.Footman>(152.0f);
            Assert.True(near.Hurt);
            Assert.Equal(0.0f, near.Walked);

            var far = HeldFights<Human.Units.Footman, Human.Units.Footman>(155.0f);
            Assert.False(far.Hurt);
            Assert.Equal(0.0f, far.Walked);
        }

        /// <summary>A held rifleman (range 400, size 32) swung at a footman from 463 apart and not from 466.</summary>
        [Fact]
        public void AHeldRangedSwingStartsAtRangeAndBothSizes()
        {
            Assert.True(HeldFights<Human.Units.Rifleman, Human.Units.Footman>(463.0f).Hurt);
            Assert.False(HeldFights<Human.Units.Rifleman, Human.Units.Footman>(466.0f).Hurt);
        }

        /// <summary>A held dragonhawk rider (range 300, size 8) swung at a tauren (48) from 356 apart and not from 359.</summary>
        [Fact]
        public void AHeldDragonhawkSwingsAtATaurenUpTo356()
        {
            Assert.True(HeldFights<Human.Units.DragonhawkRider, Orc.Units.Tauren>(356.0f).Hurt);
            Assert.False(HeldFights<Human.Units.DragonhawkRider, Orc.Units.Tauren>(359.0f).Hurt);
        }

        /// <summary>A held footman swung at a farm (size 72) from 193 apart and not from 196.</summary>
        [Fact]
        public void AHeldFootmanSwingsAtAFarmUpTo193()
        {
            Assert.True(HeldFights<Human.Units.Footman, Human.Units.Farm>(193.0f).Hurt);
            Assert.False(HeldFights<Human.Units.Footman, Human.Units.Farm>(196.0f).Hurt);
        }

        /// <summary>A later swing starts only if the target is still within the range and both sizes: a target that stood at 152 and was moved to 155 took no more hits after the swing under way landed.</summary>
        [Fact]
        public void AHeldUnitsLaterSwingsNeedTheTargetStillInReach()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create<Human.Units.Footman>(Player.Two, 152.0f, 0.0f, Game.Instance);
            attacker.Order("holdposition");
            target.Order("holdposition");
            sim.Run(3.0f);
            var first = target.Life;
            Assert.True(first < target.MaxLife - 12.0f);

            target.Teleport(155.0f, 0.0f);
            sim.Run(1.0f);
            var settled = target.Life;
            sim.Run(5.0f);
            Assert.Equal(settled, target.Life);
            Assert.Equal(0.0f, attacker.X);
        }

        /// <summary>Whether an idle tower of a type at the origin, with its acquisition range set when given, has taken an enemy of another type that far away on its first step.</summary>
        private static bool TowerAcquires<TTower, TTarget>(float distance, float acquisition = 0.0f)
            where TTower : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var tower = Unit.Create<TTower>(Player.One, 0.0f, 0.0f, Game.Instance);
            if (acquisition > 0.0f)
            {
                tower.AcquireRange = acquisition;
            }

            Unit.Create<TTarget>(Player.Two, distance, 0.0f, Game.Instance);
            sim.Run(0.02f);
            return tower.CurrentOrder == "attack";
        }

        /// <summary>A Guard Tower (range 700, acquisition 700, size 72) acquired a footman up to 803 and not at 806, a tauren (48) up to 820 and not at 823; a Cannon Tower (800) a peasant up to 888 and not at 891.</summary>
        [Fact]
        public void ATowerAcquiresAtItsRangeAndBothSizes()
        {
            Assert.True(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(803.0f));
            Assert.False(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(806.0f));
            Assert.True(TowerAcquires<Human.Units.GuardTower, Orc.Units.Tauren>(820.0f));
            Assert.False(TowerAcquires<Human.Units.GuardTower, Orc.Units.Tauren>(823.0f));
            Assert.True(TowerAcquires<Human.Units.CannonTower, Human.Units.Peasant>(888.0f));
            Assert.False(TowerAcquires<Human.Units.CannonTower, Human.Units.Peasant>(891.0f));
        }

        /// <summary>A tower acquires up to the less of its acquisition range and its attack range, as it cannot walk up: a Guard Tower with its acquisition range set to 500 took a footman at 603 and not 606, and set to 1000 at 803 and not 806. Without the less it took one at 1103.</summary>
        [Fact]
        public void ATowerAcquiresByTheLessOfItsTwoRanges()
        {
            Assert.True(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(603.0f, 500.0f));
            Assert.False(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(606.0f, 500.0f));
            Assert.True(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(803.0f, 1000.0f));
            Assert.False(TowerAcquires<Human.Units.GuardTower, Human.Units.Footman>(806.0f, 1000.0f));
        }

        /// <summary>A Guard Tower acquired a building too: a farm (72) at 844 and not at 847, as the simulation takes the buildings of its play as it takes units.</summary>
        [Fact]
        public void ATowerAcquiresAFarm()
        {
            Assert.True(TowerAcquires<Human.Units.GuardTower, Human.Units.Farm>(844.0f));
            Assert.False(TowerAcquires<Human.Units.GuardTower, Human.Units.Farm>(847.0f));
        }

        /// <summary>A Scout Tower has no attack and never acquires.</summary>
        [Fact]
        public void AScoutTowerNeverAcquires()
        {
            Assert.False(TowerAcquires<Human.Units.ScoutTower, Human.Units.Footman>(100.0f));
        }
    }
}
