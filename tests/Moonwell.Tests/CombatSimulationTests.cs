using Moonwell.AI;
using Moonwell.AI.Combat;
using static Moonwell.AI.Combat.CombatNodes;
using static Moonwell.AI.Nodes;

namespace Moonwell.Tests
{
    /// <summary>Lane walkers in the fast simulation, on .NET: units made by id walk their lanes, fight what they meet, cast and pull back, with their repeated orders kept from the game.</summary>
    public class CombatSimulationTests
    {
        private static readonly int Walker = ObjectTypes.FourCC("s0lw");
        private static readonly int Grunt = ObjectTypes.FourCC("s0lg");
        private static readonly int Brute = ObjectTypes.FourCC("s0lb");
        private static readonly int Runner = ObjectTypes.FourCC("s0lr");
        private static readonly int MountainKing = ObjectTypes.FourCC("Hmkg");
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int StormBolt = ObjectTypes.FourCC("AHtb");

        /// <summary>A lane walker that counts its thinks.</summary>
        private sealed class CountingWalker : LaneWalker
        {
            public int Thinks;

            public CountingWalker(Route route)
                : base(route)
            {
            }

            protected override void Think()
            {
                Thinks++;
                base.Think();
            }
        }

        /// <summary>A brain with a tree of the map's own and full control, as the guide's CampGuard: it fights what it meets, else walks home, to HomeX on the line y 0.</summary>
        private sealed class Guard : UnitBrain
        {
            public readonly Fighter Fighter;
            public float HomeX;
            private readonly Tree tree;

            public Guard()
            {
                Fighter = new Fighter(this);
                tree = new Tree(this, Select(When(Fighter.Meets, Fight(Fighter)), MoveTo(() => HomeX, () => 0.0f)));
            }

            public override void OnDamaged(Damage damage)
            {
                Fighter.Hurt(damage);
            }

            protected override void OnAdded()
            {
                ThinkEvery = 0.25f;
                FullControl = true;
            }

            protected override void Think()
            {
                tree.Run();
            }
        }

        /// <summary>A straight lane from one x to another at a y.</summary>
        private static Route Lane(float fromX, float toX, float y)
        {
            return new Route(new List<Vector2> { new Vector2(fromX, y), new Vector2(toX, y) }, true);
        }

        /// <summary>A simulation whose walkers take 4 swings to kill a grunt, which hits back for 5.</summary>
        private static Simulation Start()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Walker, new UnitNumbers { Life = 400.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 25, AcquisitionRange = 500.0f });
            sim.SetNumbers(Grunt, new UnitNumbers { Life = 100.0f, MoveSpeed = 200.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 5, AcquisitionRange = 300.0f });
            sim.SetNumbers(Brute, new UnitNumbers { Life = 2000.0f, AttackRange = 150.0f, AttackCooldown = 0.5f, Damage = 20, AcquisitionRange = 500.0f });
            sim.SetNumbers(Runner, new UnitNumbers { Life = 5000.0f, MoveSpeed = 200.0f });
            return sim;
        }

        /// <summary>A walker meets a grunt beside its lane, kills it and walks on to the lane's end, and the game gets one order for each thing it did, not one for each think.</summary>
        [Fact]
        public void AWalkerFightsWhatItMeetsAndGoesOn()
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var brain = walker.Add(new CountingWalker(Lane(0.0f, 3000.0f, 0.0f)));
            var grunt = Unit.Create(Grunt, Player.Two, 1500.0f, 200.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => walker.X == 3000.0f, 60.0f), "the walker reaches its lane's end, at " + walker.X);
            Assert.False(grunt.IsAlive, "it killed the grunt it met");
            Assert.True(walker.IsAlive, "and lives");
            Assert.True(walker.Life < 400.0f, "hit back on the way: " + walker.Life);
            // A move to the end, the attack on the grunt, and the move on after the kill.
            Assert.Equal(3, sim.OrdersOf(walker));
            Assert.True(brain.Thinks > 30, "it thought " + brain.Thinks + " times");
        }

        /// <summary>A walker chases an enemy fleeing from its lane, as an attack from code has no chase limit of the game's (game facts, 11-14), until the enemy is beyond its leash of 2,100 from where it left the lane; then it drops it and walks on to the lane's end.</summary>
        [Fact]
        public void AWalkerDropsAFleeingEnemyAtItsLeash()
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var brain = walker.Add(new CountingWalker(Lane(0.0f, 3000.0f, 0.0f)));
            var runner = Unit.Create(Runner, Player.Two, 600.0f, 0.0f, Game.Instance);
            runner.OrderAt(Orders.Move, 600.0f, 10000.0f);

            Assert.True(sim.RunUntil(() => brain.Fighter.Target == runner, 10.0f), "it meets the runner");
            var fighter = brain.Fighter;
            var farthest = 0.0f;
            Assert.True(sim.RunUntil(() => { farthest = Math.Max(farthest, walker.Y); return fighter.Target == null; }, 30.0f), "it drops the runner");
            Assert.True(runner.IsAlive, "which got away");
            var dx = runner.X - fighter.spotX;
            var dy = runner.Y - fighter.spotY;
            Assert.True(dx * dx + dy * dy > 2100.0f * 2100.0f, "beyond the leash from where it left its lane");
            Assert.True(farthest < 2200.0f, "it went no farther than its leash and its reach: " + farthest);
            Assert.True(sim.RunUntil(() => walker.X == 3000.0f, 60.0f), "then it walks on to its lane's end, at " + walker.X);
        }

        /// <summary>A guard in a tree of the map's own kills the grunt it meets where it stands, then its tree walks it 4,000 away, beyond its leash of 2,100 from that fight, and it fights the grunt it meets there: the spot its leash counts from is forgotten when the fight is over (J101).</summary>
        [Fact]
        public void AGuardInItsOwnTreeFightsAgainFarFromItsFirstFight()
        {
            var sim = Start();
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var guard = unit.Add(new Guard());
            var first = Unit.Create(Grunt, Player.Two, 400.0f, 0.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => !first.IsAlive, 30.0f), "it kills the grunt it meets where it stands");
            guard.HomeX = 4000.0f;
            Assert.True(sim.RunUntil(() => unit.X >= 3990.0f, 30.0f), "its tree walks it to its new home, at " + unit.X);
            // 400 from the guard: in its meet range of 500, beyond the grunt's own 300, so only the brain starts this fight.
            var second = Unit.Create(Grunt, Player.Two, unit.X + 400.0f, 0.0f, Game.Instance);
            Assert.True(sim.RunUntil(() => !second.IsAlive, 30.0f), "4,400 from its first fight, it fights the grunt it meets: target " + (guard.Fighter.Target == null ? "none" : "kept"));
        }

        /// <summary>A guard in a tree of the map's own still drops a fleeing enemy at its leash: with the runner in its meet range beyond the leash the fight is not over, so the spot is kept and its tree walks it home.</summary>
        [Fact]
        public void AGuardInItsOwnTreeDropsAFleeingEnemyAtItsLeash()
        {
            var sim = Start();
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var guard = unit.Add(new Guard());
            var runner = Unit.Create(Runner, Player.Two, 400.0f, 0.0f, Game.Instance);
            runner.OrderAt(Orders.Move, 400.0f, 10000.0f);

            Assert.True(sim.RunUntil(() => guard.Fighter.Target == runner, 10.0f), "it meets the runner");
            var farthest = 0.0f;
            Assert.True(sim.RunUntil(() => { farthest = Math.Max(farthest, unit.Y); return guard.Fighter.Target == null; }, 30.0f), "it drops the runner");
            Assert.True(sim.RunUntil(() => { farthest = Math.Max(farthest, unit.Y); return unit.X == 0.0f && unit.Y == 0.0f; }, 30.0f), "its tree walks it home, at " + unit.X + ", " + unit.Y);
            Assert.True(runner.IsAlive, "the runner got away");
            Assert.True(farthest < 2200.0f, "it went no farther than its leash and its reach: " + farthest);
        }

        /// <summary>
        /// A guard whose Fights rules out two grunts of the enemy 400 away and one of its own player's beside it, as an arena
        /// leaves out units outside its battle, neither targets the grunts nor counts any of the three (J132); with no filter
        /// it targets one and counts them all; ruling out only its ally leaves it outnumbered two to one.
        /// </summary>
        [Fact]
        public void AGuardLeavesOutTheUnitsItsFilterRulesOut()
        {
            var sim = Start();
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var guard = unit.Add(new Guard());
            var fighter = guard.Fighter;
            // 400 away: in the guard's meet range of 500, beyond the grunts' own 300, so they never start a fight.
            var north = Unit.Create(Grunt, Player.Two, 400.0f, 50.0f, Game.Instance);
            var south = Unit.Create(Grunt, Player.Two, 400.0f, -50.0f, Game.Instance);
            var ally = Unit.Create(Grunt, Player.One, -200.0f, 0.0f, Game.Instance);
            fighter.Fights = u => u != north && u != south && u != ally;

            sim.Run(2.0f);
            Assert.Null(fighter.Target);
            Assert.Equal(0, fighter.EnemiesNear);
            Assert.Equal(1, fighter.AlliesNear);
            Assert.False(fighter.ShouldPullBack(), "not outnumbered");
            Assert.Equal(100.0f, north.Life);
            Assert.Equal(100.0f, south.Life);

            fighter.Fights = null;
            sim.Run(0.25f);
            Assert.True(fighter.Target == north || fighter.Target == south, "with no filter it targets a grunt");
            Assert.Equal(2, fighter.EnemiesNear);
            Assert.Equal(2, fighter.AlliesNear);
            Assert.False(fighter.ShouldPullBack(), "two to two");

            fighter.Fights = u => u != ally;
            sim.Run(0.25f);
            Assert.Equal(2, fighter.EnemiesNear);
            Assert.Equal(1, fighter.AlliesNear);
            Assert.True(fighter.ShouldPullBack(), "two to one");
        }

        /// <summary>A grunt a guard's Fights rules out is not met even once it hits the guard: an attacker is asked too.</summary>
        [Fact]
        public void AGuardDoesNotMeetAnAttackerItsFilterRulesOut()
        {
            var sim = Start();
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var guard = unit.Add(new Guard());
            // 200 away, in the grunt's own range of 300, so it attacks.
            var grunt = Unit.Create(Grunt, Player.Two, 200.0f, 0.0f, Game.Instance);
            guard.Fighter.Fights = u => u != grunt;

            Assert.True(sim.RunUntil(() => unit.Life < 400.0f, 10.0f), "the grunt hits the guard");
            sim.Run(0.5f);
            Assert.Null(guard.Fighter.Target);
            Assert.Equal(0, guard.Fighter.EnemiesNear);
        }

        /// <summary>A walker fighting a brute it cannot beat pulls back below 30% of its life, walks back to its lane's start with moves, and stands there, still pulled back below 70%.</summary>
        [Fact]
        public void AWalkerPullsBackWhenHurt()
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var brain = walker.Add(new CountingWalker(Lane(0.0f, 3000.0f, 0.0f)));
            Unit.Create(Brute, Player.Two, 1500.0f, 0.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => brain.Fighter.PullingBack, 60.0f), "it pulls back");
            Assert.True(walker.Life < 120.0f, "below 30% of 400: " + walker.Life);
            Assert.True(sim.RunUntil(() => walker.X <= 64.0f, 30.0f), "it walks back to its lane's start, at " + walker.X);
            sim.Run(5.0f);
            Assert.True(walker.IsAlive, "it lives");
            Assert.True(walker.X <= 64.0f, "and stands there: " + walker.X);
            Assert.True(brain.Fighter.PullingBack, "still back, below 70%");
        }

        /// <summary>A walker pulling back hurt, its Below set to 0 on the way, lets go at its next check, far from its lane's start, and fights again (J102).</summary>
        [Fact]
        public void AWalkerPullingBackLetsGoWhenBelowIsSetTo0()
        {
            var sim = Start();
            var walker = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var brain = walker.Add(new CountingWalker(Lane(0.0f, 3000.0f, 0.0f)));
            var brute = Unit.Create(Brute, Player.Two, 1500.0f, 0.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => brain.Fighter.PullingBack, 60.0f), "it pulls back");
            brain.Fighter.PullBack.Below = 0.0f;
            Assert.True(sim.RunUntil(() => !brain.Fighter.PullingBack, 1.0f), "it lets go");
            Assert.True(walker.X > 500.0f, "far from its lane's start: " + walker.X);
            Assert.True(sim.RunUntil(() => brain.Fighter.Target == brute, 2.0f), "and meets the brute again");
        }

        /// <summary>A guard leaves out a unit of Neutral Passive beside it, which is no enemy as in the game, by its default Fights (J98): no target and none counted beside the guard itself; with Fights set to null it counts it as an ally, and still has no target.</summary>
        [Fact]
        public void AGuardLeavesOutNeutralPassiveByDefault()
        {
            var sim = Start();
            var unit = Unit.Create(Walker, Player.One, 0.0f, 0.0f, Game.Instance);
            var guard = unit.Add(new Guard());
            var critter = Unit.Create(Runner, Player.NeutralPassive, 300.0f, 0.0f, Game.Instance);
            Assert.True(!Player.One.IsEnemy(Player.NeutralPassive), "Neutral Passive is no enemy");

            sim.Run(2.0f);
            Assert.Null(guard.Fighter.Target);
            Assert.Equal(0, guard.Fighter.EnemiesNear);
            Assert.Equal(1, guard.Fighter.AlliesNear);
            Assert.Equal(5000.0f, critter.Life);

            guard.Fighter.Fights = null;
            sim.Run(0.25f);
            Assert.Null(guard.Fighter.Target);
            Assert.Equal(0, guard.Fighter.EnemiesNear);
            Assert.Equal(2, guard.Fighter.AlliesNear);
        }

        /// <summary>Four walkers of each side walk lanes toward each other and fight, never pulling back, until one side falls; the same seed gives the same fight.</summary>
        [Fact]
        public void TwoLanesFightToAWinner()
        {
            var first = Lanes(5);
            var again = Lanes(5);
            Assert.Equal(first, again);
        }

        /// <summary>A Mountain King with Storm Bolt, as their object data give them (the order "thunderbolt", a cooldown of 9 and 75 mana), and a lane walker whose spells hold it, meets a footman and casts at it: the cast is counted, its cooldown runs and its mana is spent when it goes off, and the hero attacks again within a few steps.</summary>
        [Fact]
        public void AHeroCastsAtWhatItMeets()
        {
            var sim = Simulation.Start();
            var hero = BoltHero();
            var bolt = hero.AbilityOf(StormBolt);
            var footman = Unit.Create(Footman, Player.Two, 600.0f, 0.0f, Game.Instance);

            var before = 0;
            Assert.True(sim.RunUntil(() => { var casting = hero.CurrentOrder == "thunderbolt"; before = casting ? before : sim.OrdersOf(hero); return casting; }, 10.0f), "it casts");
            Assert.Equal(before + 1, sim.OrdersOf(hero));
            Assert.Equal("target thunderbolt", sim.World.Orders.Last());
            Assert.Same(footman.Handle, sim.World.OrderTargets.Last());
            Assert.Equal(300.0f, hero.Mana);

            Assert.True(sim.RunUntil(() => bolt.CooldownLeft > 0.0f, 1.0f), "the cast goes off");
            Assert.Equal(9.0f, bolt.CooldownLeft, 3);
            Assert.Equal(225.0f, hero.Mana);
            Assert.Equal("", hero.CurrentOrder);
            Assert.True(sim.RunUntil(() => hero.CurrentOrder == Orders.Attack, 0.1f), "it attacks again within 5 steps");
            Assert.Equal("target attack", sim.World.Orders.Last());
            Assert.Same(footman.Handle, sim.World.OrderTargets.Last());
        }

        /// <summary>While Storm Bolt's cooldown runs the walker skips it and attacks, ordering it no more; once it is over the walker casts it again.</summary>
        [Fact]
        public void AHeroSkipsItsSpellWhileItsCooldownRuns()
        {
            var sim = Simulation.Start();
            var hero = BoltHero();
            var bolt = hero.AbilityOf(StormBolt);
            Unit.Create(Footman, Player.Two, 600.0f, 0.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => bolt.CooldownLeft > 0.0f, 10.0f), "it casts");
            var wentOff = sim.Time;
            Assert.True(sim.RunUntil(() => bolt.CooldownLeft <= 0.0f, 10.0f), "the cooldown runs out");
            Assert.Equal(1, Casts(sim));
            Assert.True(sim.World.Orders.Count(order => order == "target attack") >= 1, "it attacked meanwhile");
            Assert.True(sim.RunUntil(() => Casts(sim) == 2, 1.0f), "then it casts again");
            Assert.True(sim.Time >= wentOff + 9.0f, "not before the cooldown's 9 s: " + (sim.Time - wentOff));
            Assert.True(sim.RunUntil(() => hero.Mana == 150.0f, 0.2f), "and its 75 mana spent again: " + hero.Mana);
        }

        /// <summary>With less mana than Storm Bolt's 75 the walker never casts it and attacks, and the cast given by code is refused: false, not counted, nothing spent.</summary>
        [Fact]
        public void ACastWithTooLittleManaIsRefused()
        {
            var sim = Simulation.Start();
            var hero = BoltHero();
            hero.Mana = 74.0f;
            var footman = Unit.Create(Footman, Player.Two, 600.0f, 0.0f, Game.Instance);

            Assert.True(sim.RunUntil(() => hero.CurrentOrder == Orders.Attack, 10.0f), "it attacks");
            sim.Run(2.0f);
            Assert.Equal(0, Casts(sim));
            var orders = sim.OrdersOf(hero);
            Assert.False(hero.OrderOn("thunderbolt", footman), "refused");
            Assert.Equal(orders, sim.OrdersOf(hero));
            Assert.Equal(Orders.Attack, hero.CurrentOrder);
            sim.Run(1.0f);
            Assert.Equal(74.0f, hero.Mana);
            Assert.Equal(0.0f, hero.AbilityOf(StormBolt).CooldownLeft);
        }

        /// <summary>A Mountain King of player 1 at the start of a lane east, with Storm Bolt and a lane walker that casts it, 2,000 life so that no footman kills it, and 300 mana: the simulation applies no attributes, so a hero has its base numbers.</summary>
        private static Unit BoltHero()
        {
            var hero = Unit.Create(MountainKing, Player.One, 0.0f, 0.0f, Game.Instance);
            hero.MaxLife = 2000.0f;
            hero.Life = 2000.0f;
            hero.MaxMana = 300.0f;
            hero.Mana = 300.0f;
            hero.AddAbility(StormBolt);
            hero.Add(new LaneWalker(Lane(0.0f, 3000.0f, 0.0f)) { Spells = { Spell.On(StormBolt, "thunderbolt") } });
            return hero;
        }

        /// <summary>How many Storm Bolts were ordered so far.</summary>
        private static int Casts(Simulation sim)
        {
            return sim.World.Orders.Count(order => order == "target thunderbolt");
        }

        /// <summary>Plays four walkers of player 1 east and four of player 2 west on lanes 150 apart, until one side is gone: the winner's slot, its walkers left and the time.</summary>
        private static (int Winner, int Left, float Time) Lanes(int seed)
        {
            var sim = Simulation.Start(seed);
            sim.SetNumbers(Walker, new UnitNumbers { Life = 300.0f, MoveSpeed = 270.0f, AttackRange = 100.0f, AttackCooldown = 1.2f, Damage = 10, DamageDice = 2, DamageSides = 6, AcquisitionRange = 500.0f });
            for (var i = 0; i < 4; i++)
            {
                var y = i * 150.0f;
                // With no regeneration in the simulation, walkers that pull back never come back, so they fight to the end.
                Unit.Create(Walker, Player.One, 0.0f, y, Game.Instance).Add(new LaneWalker(Lane(0.0f, 3000.0f, y)) { PullBack = { Below = 0.0f, Outnumbered = 0.0f } });
                Unit.Create(Walker, Player.Two, 3000.0f, y, Game.Instance).Add(new LaneWalker(Lane(3000.0f, 0.0f, y)) { PullBack = { Below = 0.0f, Outnumbered = 0.0f } });
            }

            Assert.True(sim.RunUntil(() => sim.Alive(Player.One) == 0 || sim.Alive(Player.Two) == 0, 300.0f), "one side falls within 300 s: " + sim.Alive(Player.One) + " to " + sim.Alive(Player.Two));
            var west = sim.Alive(Player.One);
            var east = sim.Alive(Player.Two);
            return (west > 0 ? 1 : 2, west + east, sim.Time);
        }
    }
}
