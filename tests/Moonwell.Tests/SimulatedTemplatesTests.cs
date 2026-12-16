using Moonwell.Objects;
using Moonwell.Spells;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The spell templates that fly a missile or push their caster, in a simulation started the way a test of a map starts it (<c>Simulation.Start</c> of the map, with nothing else installed): the ground a missile and a push read is there.</summary>
    public class SimulatedTemplatesTests
    {
        private static readonly int CasterType = ObjectTypes.FourCC("h0sc");
        private static readonly int FoeType = ObjectTypes.FourCC("h0sf");
        private static readonly int BoltSpell = ObjectTypes.FourCC("A0sb");
        private static readonly int DashSpell = ObjectTypes.FourCC("A0sd");

        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A map whose start asks the terrain and the paths, as code of a map does.</summary>
        private sealed class AskingMap : Map
        {
            public AskingMap()
            {
                Components.Add(new Asker());
            }
        }

        private sealed class Asker : GameComponent
        {
            public override void OnGameStart()
            {
                TestLog.Lines.Add("installed " + Terrain.IsInstalled);
                TestLog.Lines.Add("walkable " + Terrain.IsWalkable(0.0f, 0.0f));
                TestLog.Lines.Add("stand " + Paths.CanStand(16.0f, 0.0f, 0.0f));
            }
        }

        private sealed class FlyingBolt : Bolt
        {
            public FlyingBolt()
            {
                Damage = 25.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("bolt " + (int)target.X);
        }

        private sealed class PushingDash : Dash
        {
            public PushingDash()
            {
                Damage = 40.0f;
                Distance = 500.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("dash " + (int)target.X);
        }

        /// <summary>A bolt at a unit hits it, and a dash moves its caster to the place and hits what it passes, with no call but the start: the simulation installs the ground a map that uses the physics package needs.</summary>
        [Fact]
        public void ABoltAndADashFlyInASimulationStartedAsAMapIsStarted()
        {
            var sim = Simulation.Start(new EmptyMap());
            sim.World.PlaySpellEvents = true;
            sim.SetNumbers(CasterType, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, MaxMana = 200.0f, Mana = 200.0f });
            sim.SetNumbers(FoeType, new UnitNumbers { Life = 500.0f });
            ObjectTypes.Ability(BoltSpell, () => new FlyingBolt());
            ObjectTypes.Ability(DashSpell, () => new PushingDash());
            sim.World.SetAbilityOrder(BoltSpell, "thunderbolt");
            sim.World.SetAbilityOrder(DashSpell, "blizzard");
            TestLog.Lines.Clear();
            Assert.True(Terrain.IsInstalled);

            var caster = Unit.Create(CasterType, Player.One, 0.0f, 0.0f, Game.Instance);
            var foe = Unit.Create(FoeType, Player.Two, 300.0f, 0.0f, Game.Instance);
            caster.AddAbility(BoltSpell);
            caster.AddAbility(DashSpell);
            Assert.True(caster.OrderOn("thunderbolt", foe));
            sim.Run(3.0f);
            Assert.Equal(new[] { "bolt 300" }, TestLog.Lines);
            Assert.True(foe.Life < 500.0f);

            TestLog.Lines.Clear();
            foe.Remove();
            var near = Unit.Create(FoeType, Player.Two, 200.0f, 0.0f, Game.Instance);
            Assert.True(caster.OrderAt("blizzard", 400.0f, 0.0f));
            sim.Run(3.0f);
            Assert.Equal(new[] { "dash 200" }, TestLog.Lines);
            Assert.True(caster.X > 300.0f, "the caster went most of the way: " + caster.X);
            Assert.Empty(sim.Errors);
        }

        /// <summary>The ground is there from the first OnGameStart, and what the map's code asks of the terrain and the paths is answered; a test that installs it again gets a fresh ground, which sim.Ground is, and loses what was shaped on the one before.</summary>
        [Fact]
        public void TheGroundIsThereFromTheFirstOnGameStartAndAnInstallMakesItAfresh()
        {
            TestLog.Lines.Clear();
            var sim = Simulation.Start(new AskingMap());
            Assert.Equal(new[] { "installed True", "walkable True", "stand True" }, TestLog.Lines);
            var first = sim.Ground;
            Assert.NotNull(first);
            first!.Block(-100.0f, -100.0f, 100.0f, 100.0f);
            Assert.False(Terrain.IsWalkable(0.0f, 0.0f));
            var second = sim.InstallPathing();
            Assert.NotSame(first, second);
            Assert.Same(second, sim.Ground);
            Assert.True(Terrain.IsWalkable(0.0f, 0.0f));
        }
    }
}
