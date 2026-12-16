namespace Moonwell.Tests
{
    /// <summary>What a simulation says when a switch it needs is off or a unit type has no pathing row.</summary>
    public class SimulationSwitchesTests
    {
        private static readonly int Bolt = ObjectTypes.FourCC("A0sw");

        private sealed class EmptyMap : Map
        {
        }

        private sealed class Spy : Ability
        {
            public bool Cast;

            public override void OnCast(Cast cast)
            {
                Cast = true;
            }
        }

        /// <summary>A played cast of a class of the map with PlaySpellEvents off says so once, naming the switch, and runs no reaction.</summary>
        [Fact]
        public void A_cast_with_spell_events_off_says_so_once()
        {
            var sim = Simulation.Start(new EmptyMap());
            sim.SetNumbers(ObjectTypes.FourCC("hfoo"), new UnitNumbers { Life = 500f, MoveSpeed = 300f });
            sim.World.SetAbilityOrder(Bolt, "thunderbolt");
            ObjectTypes.Ability(Bolt, () => new Spy());
            var caster = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
            var foe = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 300f, 0f, Game.Instance);
            caster.MaxMana = 200f;
            caster.Mana = 200f;
            var spy = (Spy)caster.AddAbility(Bolt);
            Assert.True(caster.OrderOn("thunderbolt", foe));
            sim.Run(2f);
            Assert.False(spy.Cast);
            Assert.Single(sim.World.Printed, line => line.Contains("PlaySpellEvents"));
            caster.OrderOn("thunderbolt", foe);
            sim.Run(2f);
            Assert.Single(sim.World.Printed, line => line.Contains("PlaySpellEvents"));

            // sim.Errors keeps it too, once, so a test that ends with ExpectNone fails on it.
            var kept = Assert.Single(sim.Errors);
            Assert.Equal("Simulation.PlaySpellEvents", kept.Label);
            Assert.Contains("set sim.World.PlaySpellEvents = true", kept.Message);
            Assert.Throws<ExpectationFailed>(() => sim.Errors.ExpectNone());
        }

        /// <summary>With FailOnError a played cast of a class of the map with PlaySpellEvents off fails the run, and with the switch on it does not.</summary>
        [Fact]
        public void A_cast_with_spell_events_off_fails_a_run_with_FailOnError()
        {
            foreach (var on in new[] { false, true })
            {
                var sim = Simulation.Start(new EmptyMap(), 1, null, 0, null, new StartOptions { FailOnError = true });
                sim.SetNumbers(ObjectTypes.FourCC("hfoo"), new UnitNumbers { Life = 500f, MoveSpeed = 300f });
                sim.World.SetAbilityOrder(Bolt, "thunderbolt");
                sim.World.PlaySpellEvents = on;
                ObjectTypes.Ability(Bolt, () => new Spy());
                var caster = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
                var foe = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 300f, 0f, Game.Instance);
                caster.MaxMana = 200f;
                caster.Mana = 200f;
                caster.AddAbility(Bolt);
                Assert.True(caster.OrderOn("thunderbolt", foe));
                if (on)
                {
                    sim.Run(2f);
                    sim.Errors.ExpectNone();
                }
                else
                {
                    var failure = Assert.Throws<ExpectationFailed>(() => sim.Run(2f));
                    Assert.Contains("PlaySpellEvents", failure.Message);
                }
            }
        }

        /// <summary>A unit of a type with no pathing row has no route, where it used to get a one point route, and a row given by hand makes it work.</summary>
        [Fact]
        public void A_route_for_a_type_with_no_row_throws()
        {
            var sim = Simulation.Start(new EmptyMap());
            var ground = sim.InstallPathing();
            var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
            var error = Assert.Throws<InvalidOperationException>(() => unit.FindPath(1500f, 0f));
            Assert.Contains("ground.UnitType(\"hfoo\"", error.Message);
            ground.UnitType("hfoo", 31f);
            Assert.True(unit.FindPath(1500f, 0f).Reaches);
        }

        /// <summary>Terrain.IsInstalled tells before the package is installed, and after; a game with no map installs nothing by itself, and the start of a map that references the physics package installs the ground.</summary>
        [Fact]
        public void Terrain_says_whether_it_is_installed()
        {
            var sim = Simulation.Start();
            Assert.False(Terrain.IsInstalled);
            sim.InstallPathing();
            Assert.True(Terrain.IsInstalled);
            Simulation.Start(new EmptyMap());
            Assert.True(Terrain.IsInstalled);
        }
    }
}
