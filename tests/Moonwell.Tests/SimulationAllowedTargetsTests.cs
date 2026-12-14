using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>Whom a unit may attack, as the game showed (12-15, 3.0.1.24371): what its enabled weapons' allowed targets admit decides what it acquires, what attack-move stops for, and what an order on it does. The units are the standard ones, so the lists are the object data's: a footman takes no flyer, a flying machine only flyers, a siege engine only buildings.</summary>
    public class SimulationAllowedTargetsTests
    {
        /// <summary>Whether an idle attacker of a type, at the origin, has taken an enemy of another type that far away on its first step.</summary>
        private static bool Acquires<TAttacker, TTarget>(float distance)
            where TAttacker : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<TAttacker>(Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create<TTarget>(Player.Two, distance, 0.0f, Game.Instance);
            target.Order("holdposition");
            sim.Run(0.02f);
            return attacker.CurrentOrder == "attack";
        }

        /// <summary>A footman never acquired a gryphon rider or a dragonhawk rider standing in its range, where a rifleman did. Without the lists it took the flyer as it took any enemy.</summary>
        [Fact]
        public void AFootmanAcquiresNoFlyerWhereARiflemanDoes()
        {
            Assert.False(Acquires<Human.Units.Footman, Human.Units.GryphonRider>(200.0f));
            Assert.False(Acquires<Human.Units.Footman, Human.Units.DragonhawkRider>(200.0f));
            Assert.True(Acquires<Human.Units.Rifleman, Human.Units.GryphonRider>(200.0f));
            Assert.True(Acquires<Human.Units.Footman, Human.Units.Footman>(200.0f));
        }

        /// <summary>A footman with a gryphon rider at 200 and a footman at 400 took the footman: what it may not attack is skipped and does not block the farther one. Without the lists it stayed on the gryphon rider, the nearer.</summary>
        [Fact]
        public void ANearerFlyerDoesNotBlockAFartherFootman()
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var flyer = Unit.Create<Human.Units.GryphonRider>(Player.Two, 200.0f, 0.0f, Game.Instance);
            Unit.Create<Human.Units.Footman>(Player.Two, 0.0f, 400.0f, Game.Instance);
            flyer.Order("holdposition");
            sim.Run(1.0f);
            Assert.Equal("attack", footman.CurrentOrder);
            Assert.Equal(0.0f, footman.X);
            Assert.True(footman.Y > 100.0f);
            Assert.Equal(flyer.MaxLife, flyer.Life);
        }

        /// <summary>A siege engine (structures and debris only) ignored a footman and took a farm. Without the lists it took the footman.</summary>
        [Fact]
        public void ASiegeEngineAcquiresABuildingAndNoFootman()
        {
            Assert.False(Acquires<Human.Units.SiegeEngine, Human.Units.Footman>(200.0f));
            Assert.True(Acquires<Human.Units.SiegeEngine, Human.Units.Farm>(200.0f));
        }

        /// <summary>A flying machine (its first weapon, the only one on, takes flyers only) ignored a footman and a farm and took a gryphon rider. Without the enabled weapons it took them all.</summary>
        [Fact]
        public void AFlyingMachineAcquiresOnlyFlyers()
        {
            Assert.False(Acquires<Human.Units.FlyingMachine, Human.Units.Footman>(200.0f));
            Assert.False(Acquires<Human.Units.FlyingMachine, Human.Units.Farm>(200.0f));
            Assert.True(Acquires<Human.Units.FlyingMachine, Human.Units.GryphonRider>(200.0f));
        }

        /// <summary>A cannon tower (ground on its first weapon, structures on its second) never acquired a gryphon rider and did a footman.</summary>
        [Fact]
        public void ACannonTowerAcquiresNoFlyer()
        {
            Assert.False(Acquires<Human.Units.CannonTower, Human.Units.GryphonRider>(300.0f));
            Assert.True(Acquires<Human.Units.CannonTower, Human.Units.Footman>(300.0f));
        }

        /// <summary>An invulnerable enemy is never acquired, and a neutral passive unit neither (the play did so before; this pins it).</summary>
        [Fact]
        public void AnInvulnerableEnemyAndANeutralPassiveUnitAreNotAcquired()
        {
            var sim = Simulation.Start();
            var first = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var shielded = Unit.Create<Human.Units.Footman>(Player.Two, 200.0f, 0.0f, Game.Instance);
            shielded.IsInvulnerable = true;
            var second = Unit.Create<Human.Units.Footman>(Player.Three, 0.0f, 3000.0f, Game.Instance);
            Unit.Create<Human.Units.Footman>(Player.NeutralPassive, 200.0f, 3000.0f, Game.Instance);
            sim.Run(0.02f);
            Assert.Equal("", first.CurrentOrder);
            Assert.Equal("", second.CurrentOrder);
        }

        /// <summary>An idle footman of a player never acquired a hostile creep, awake or asleep, where the creep took the footman. Without the rule the footman acquired it too.</summary>
        [Fact]
        public void AnIdleUnitDoesNotAcquireAHostileCreep()
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var creep = Unit.Create<Human.Units.Footman>(Player.NeutralAggressive, 200.0f, 0.0f, Game.Instance);
            sim.Run(0.02f);
            Assert.Equal("", footman.CurrentOrder);
            Assert.Equal("attack", creep.CurrentOrder);
        }

        /// <summary>The time a footman takes to attack-move 900 along a road, with a held gryphon rider 250 beside it or none.</summary>
        private static float Crossing(bool withFlyer)
        {
            var sim = Simulation.Start();
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            if (withFlyer)
            {
                var flyer = Unit.Create<Human.Units.GryphonRider>(Player.Two, 450.0f, 250.0f, Game.Instance);
                flyer.Order("holdposition");
            }

            footman.OrderAt("attack", 900.0f, 0.0f);
            Assert.True(sim.RunUntil(() => footman.X == 900.0f, 10.0f));
            Assert.Equal(0.0f, footman.Y);
            return sim.Time;
        }

        /// <summary>Attack-move ignores a gryphon rider a footman may not attack, and arrives at the time of an empty road. Without the lists the footman stopped to fight it.</summary>
        [Fact]
        public void AttackMoveWalksPastAFlyerAFootmanMayNotAttack()
        {
            Assert.Equal(Crossing(false), Crossing(true));
        }
    }
}
