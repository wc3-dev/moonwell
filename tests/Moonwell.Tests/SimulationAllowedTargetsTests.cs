using System;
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

        /// <summary>Whether an acquirer at the origin took the far candidate (500 away, to the right) over the near one (100 away, to the left), by which way it went in 0.3 s; the near one may be set up first, and the acquirer attack-moves up the road when asked. Both candidates hold their position.</summary>
        private static bool TakesFar<TAcquirer, TNear, TFar>(Action<Simulation, Unit>? setUp = null, bool attackMove = false)
            where TAcquirer : Unit, new()
            where TNear : Unit, new()
            where TFar : Unit, new()
        {
            var sim = Simulation.Start();
            var acquirer = Unit.Create<TAcquirer>(Player.One, 0.0f, 0.0f, Game.Instance);
            var near = Unit.Create<TNear>(Player.Two, -100.0f, 0.0f, Game.Instance);
            var far = Unit.Create<TFar>(Player.Two, 500.0f, 0.0f, Game.Instance);
            setUp?.Invoke(sim, near);
            if (attackMove)
            {
                acquirer.OrderAt("attack", 0.0f, 1000.0f);
            }

            sim.Run(0.3f);
            return acquirer.X > 0.0f;
        }

        /// <summary>A footman takes a footman 500 away over a peasant, a Guard Tower, a farm or a Serpent Ward 100 away (seen 12-15: the tiers fighters, workers, buildings, wards). Without the tiers it took the nearer.</summary>
        [Fact]
        public void AFighterIsTakenOverANearerWorkerBuildingOrWard()
        {
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Peasant, Human.Units.Footman>());
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.GuardTower, Human.Units.Footman>());
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Farm, Human.Units.Footman>());
            Assert.True(TakesFar<Human.Units.Footman, Orc.Units.SerpentWard, Human.Units.Footman>());
        }

        /// <summary>An attack-move takes the fighter over the nearer peasant as an idle unit does.</summary>
        [Fact]
        public void AnAttackMoveTakesAFighterOverANearerWorker()
        {
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Peasant, Human.Units.Footman>(null, true));
        }

        /// <summary>Within a tier the nearest wins: a rifleman takes a footman at 100 over one at 500, and a footman a gnoll (priority 1) at 100 over a footman (priority 6) at 500, so priority plays no part. Both held before the tiers; this pins them.</summary>
        [Fact]
        public void WithinATierTheNearestWins()
        {
            Assert.False(TakesFar<Human.Units.Rifleman, Human.Units.Footman, Human.Units.Footman>());
            Assert.False(TakesFar<Human.Units.Footman, Creeps.Units.Gnoll, Human.Units.Footman>());
        }

        /// <summary>The lower tiers in order: a peasant at 500 over a Guard Tower and a farm at 100; a Guard Tower over a farm; a farm over a Serpent Ward. Without the tiers the nearer was taken each time.</summary>
        [Fact]
        public void WorkersComeBeforeBuildingsAndBuildingsBeforeWards()
        {
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.GuardTower, Human.Units.Peasant>());
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Farm, Human.Units.Peasant>());
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Farm, Human.Units.GuardTower>());
            Assert.True(TakesFar<Human.Units.Footman, Orc.Units.SerpentWard, Human.Units.Farm>());
        }

        /// <summary>A held rifleman at the origin with a near candidate 150 to the left and a far one 400 to the right, run for a second: whether the far one was hurt, and the near one.</summary>
        private static (bool Far, bool Near) HeldPicks<TNear, TFar>()
            where TNear : Unit, new()
            where TFar : Unit, new()
        {
            var sim = Simulation.Start();
            var acquirer = Unit.Create<Human.Units.Rifleman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var near = Unit.Create<TNear>(Player.Two, -150.0f, 0.0f, Game.Instance);
            var far = Unit.Create<TFar>(Player.Two, 400.0f, 0.0f, Game.Instance);
            acquirer.Order("holdposition");
            near.Order("holdposition");
            far.Order("holdposition");
            sim.Run(1.0f);
            return (far.Life < far.MaxLife, near.Life < near.MaxLife);
        }

        /// <summary>A held rifleman swings at a footman at 400 over a peasant at 150, and at a peasant over a farm (seen 12-15). It took the nearest before.</summary>
        [Fact]
        public void AHeldUnitPicksByTheTiers()
        {
            var fighter = HeldPicks<Human.Units.Peasant, Human.Units.Footman>();
            Assert.True(fighter.Far);
            Assert.False(fighter.Near);

            var worker = HeldPicks<Human.Units.Farm, Human.Units.Peasant>();
            Assert.True(worker.Far);
            Assert.False(worker.Near);
        }

        /// <summary>A held rifleman takes the nearer of two footmen.</summary>
        [Fact]
        public void AHeldUnitTakesTheNearestWithinATier()
        {
            var picked = HeldPicks<Human.Units.Footman, Human.Units.Footman>();
            Assert.True(picked.Near);
            Assert.False(picked.Far);
        }

        /// <summary>A hostile creep takes an idle unit of a player within its acquisition range, not beyond (seen 12-15: at 300 and 500, not 700). It walks up to it and hurts it.</summary>
        [Fact]
        public void ACreepTakesAnIdleUnitOfAPlayerInItsAcquisitionRange()
        {
            Assert.True(CreepHurts(500.0f));
            Assert.False(CreepHurts(700.0f));
        }

        private static bool CreepHurts(float distance)
        {
            var sim = Simulation.Start();
            var creep = Unit.Create<Creeps.Units.Gnoll>(Player.NeutralAggressive, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, distance, 0.0f, Game.Instance);
            sim.Run(15.0f);
            return footman.Life < footman.MaxLife;
        }

        /// <summary>A hippogryph (air only) cannot hit a rifleman's ground, so a footman at 500 is taken over it at 100; a footman with its attacks off, near, loses to a Guard Tower at 500. Without the tiers the nearer was taken.</summary>
        [Fact]
        public void AUnitThatCannotHitTheAcquirerOrIsUnarmedComesAfterAFighter()
        {
            Assert.True(TakesFar<Human.Units.Rifleman, NightElf.Units.Hippogryph, Human.Units.Footman>());
            Assert.True(TakesFar<Human.Units.Footman, Human.Units.Footman, Human.Units.GuardTower>((sim, near) =>
            {
                sim.World.DisableWeapon(near.Handle, 0);
                sim.World.DisableWeapon(near.Handle, 1);
            }));
        }

        /// <summary>An attacker of a type at the origin, ordered to attack a target of another type 600 away that cannot hurt it: whether the order was taken, the attacker, the target, the simulation.</summary>
        private static (bool Taken, TAttacker Attacker, TTarget Target, Simulation Sim) Ordered<TAttacker, TTarget>(string order)
            where TAttacker : Unit, new()
            where TTarget : Unit, new()
        {
            var sim = Simulation.Start();
            var attacker = Unit.Create<TAttacker>(Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create<TTarget>(Player.Two, 600.0f, 0.0f, Game.Instance);
            sim.World.DisableWeapon(target.Handle, 0);
            sim.World.DisableWeapon(target.Handle, 1);
            return (attacker.OrderOn(order, target), attacker, target, sim);
        }

        /// <summary>Ordered to attack a gryphon rider it may not attack, a footman takes the order, walks all the way to it, reads idle there and never swings (seen 12-15; a siege engine on a footman and a flying machine on a footman the same). Without the lists it swung at the gryphon rider from 137 away and hurt it.</summary>
        [Fact]
        public void AnAttackOrderOnWhatAUnitMayNotAttackWalksUpAndEndsIdle()
        {
            var footman = Ordered<Human.Units.Footman, Human.Units.GryphonRider>("attack");
            Assert.True(footman.Taken);
            Assert.Equal("attack", footman.Attacker.CurrentOrder);
            Assert.True(footman.Sim.RunUntil(() => footman.Attacker.CurrentOrder == "", 5.0f));
            Assert.InRange(footman.Attacker.X, 591.0f, 593.0f);
            Assert.Equal(footman.Target.MaxLife, footman.Target.Life);
            footman.Sim.Run(2.0f);
            Assert.Equal("", footman.Attacker.CurrentOrder);
            Assert.Equal(footman.Target.MaxLife, footman.Target.Life);

            var engine = Ordered<Human.Units.SiegeEngine, Human.Units.Footman>("attack");
            Assert.True(engine.Taken);
            Assert.True(engine.Sim.RunUntil(() => engine.Attacker.CurrentOrder == "", 8.0f));
            engine.Sim.Run(2.0f);
            Assert.Equal(engine.Target.MaxLife, engine.Target.Life);

            var machine = Ordered<Human.Units.FlyingMachine, Human.Units.Footman>("attack");
            Assert.True(machine.Taken);
            Assert.True(machine.Sim.RunUntil(() => machine.Attacker.CurrentOrder == "", 5.0f));
            machine.Sim.Run(2.0f);
            Assert.Equal(machine.Target.MaxLife, machine.Target.Life);
        }

        /// <summary>A smart order on such an enemy answered false and gave no order; an attack order by a cannon tower, which cannot walk, answered false too. Without the lists both were taken.</summary>
        [Fact]
        public void ASmartOrderOnWhatAUnitMayNotAttackIsRefused()
        {
            var smart = Ordered<Human.Units.Footman, Human.Units.GryphonRider>("smart");
            Assert.False(smart.Taken);
            Assert.Equal("", smart.Attacker.CurrentOrder);
            smart.Sim.Run(1.0f);
            Assert.Equal(0.0f, smart.Attacker.X);

            var tower = Ordered<Human.Units.CannonTower, Human.Units.GryphonRider>("attack");
            Assert.False(tower.Taken);
            Assert.Equal("", tower.Attacker.CurrentOrder);
        }

        /// <summary>A smart order on an enemy the unit may attack is taken and fights, as before.</summary>
        [Fact]
        public void ASmartOrderOnWhatAUnitMayAttackFights()
        {
            var smart = Ordered<Human.Units.Footman, Human.Units.Footman>("smart");
            Assert.True(smart.Taken);
            smart.Sim.Run(4.0f);
            Assert.True(smart.Target.Life < smart.Target.MaxLife);
        }

        /// <summary>An attack order on an ally is taken and the unit attacks it (the play did before; this pins it), and one on an invulnerable enemy walks up and ends with no damage.</summary>
        [Fact]
        public void AnAttackOrderOnAnAllyAttacksAndOnAnInvulnerableEnemyDoesNot()
        {
            var sim = Simulation.Start();
            Player.One.MakeAllies(Player.Two);
            var attacker = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var ally = Unit.Create<Human.Units.Footman>(Player.Two, 300.0f, 0.0f, Game.Instance);
            Assert.True(attacker.OrderOn("attack", ally));
            sim.Run(4.0f);
            Assert.True(ally.Life < ally.MaxLife);

            var other = Unit.Create<Human.Units.Footman>(Player.Three, 0.0f, 3000.0f, Game.Instance);
            var shielded = Unit.Create<Human.Units.Footman>(Player.Four, 300.0f, 3000.0f, Game.Instance);
            shielded.IsInvulnerable = true;
            Assert.True(other.OrderOn("attack", shielded));
            sim.Run(4.0f);
            Assert.Equal(shielded.MaxLife, shielded.Life);
        }
    }
}
