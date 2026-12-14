#if DEBUG
using System;

namespace Moonwell.Tests
{
    /// <summary>
    /// A simulation registers the casting dummy's type and each spell's order from the class the map's last build writes into its
    /// assembly (SimulatedStart). A map's assembly with none, never built or built before it was written, has none registered: a
    /// cast through the dummy stops the next run with a message that says to build the map, where it made no dummy write and no
    /// effect before. Development builds only, as the report it reads is.
    /// </summary>
    public class DummyRegistrationTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>
        /// What the build writes into a map's assembly, written by hand as the build writes it: the experience table of the map's
        /// gameplay constants, and the registrations that name only ids and strings.
        /// </summary>
        private static class BuiltStart
        {
            public static void InstallConstants()
            {
                Runtime.InstallHeroExperience(new int[] { 0, 200, 500, 900, 1400, 2000, 2700, 3500, 4400, 5400, 6500, 7700 });
            }

            public static void Register()
            {
                ObjectTypes.DummyType(ObjectTypes.FourCC("hMWd"));
                ObjectTypes.CastOrder(ObjectTypes.FourCC("AHtb"), "thunderbolt", false);
                ObjectTypes.Requires(ObjectTypes.FourCC("AHtb"), ObjectTypes.FourCC("Rhst"), 2);
                ObjectTypes.TargetsAllowed(ObjectTypes.FourCC("AHtb"), new string[] { "air,ground,enemy" });
                ObjectTypes.RegisterTrains(ObjectTypes.FourCC("hbar"), "hfoo,hrif");
            }
        }

        private static void RunBuiltStart()
        {
            ObjectTypes.Registering(() =>
            {
                Registry.RunBuilt(typeof(BuiltStart), "InstallConstants");
                Registry.RunBuilt(typeof(BuiltStart), "Register");
            });
        }

        /// <summary>A register step that runs the class the build wrote has the cast reach its effect, TrainsOf and CanTarget's lists answer, and a hero level past the standard top.</summary>
        [Fact]
        public void ARegisterStepThatRunsTheBuiltStartRegistersWhatTheBuildWorkedOut()
        {
            var sim = Simulation.Start(new EmptyMap());
            RunBuiltStart();

            var effects = 0;
            sim.World.Dummies.Spell(ObjectTypes.FourCC("AHtb"), "thunderbolt", SpellKind.Target, (caster, target, x, y) => effects++);
            var from = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0.0f, 0.0f, Game.Instance);
            var to = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 50.0f, 0.0f, Game.Instance);
            Assert.True(from.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(to, Game.Instance));
            Assert.Equal(1, effects);
            sim.Run(0.1f);

            var trains = ObjectTypes.TrainsOf(ObjectTypes.FourCC("hbar"));
            Assert.Equal(2, trains.Count);
            Assert.Equal(ObjectTypes.FourCC("hfoo"), trains[0]);
            Assert.Equal(ObjectTypes.FourCC("hrif"), trains[1]);
            Assert.Equal(1, ObjectTypes.RequirementsOf(ObjectTypes.FourCC("AHtb")).Count);

            var hero = (Hero)Unit.Create<Moonwell.Objects.Human.Units.Paladin>(Player.One, 0.0f, 0.0f, Game.Instance);
            hero.Experience = 6500;
            Assert.Equal(11, hero.Level);
        }

        /// <summary>Every start resets the registrations, so a Requires in the built class is not made twice, and a start of a map with no such class has none of it.</summary>
        [Fact]
        public void EachStartHasTheBuiltRegistrationsOnceAndAMapWithNoneHasNone()
        {
            Simulation.Start(new EmptyMap());
            RunBuiltStart();
            Simulation.Start(new EmptyMap());
            RunBuiltStart();
            Assert.Equal(1, ObjectTypes.RequirementsOf(ObjectTypes.FourCC("AHtb")).Count);

            Simulation.Start(new EmptyMap());
            Assert.Equal(0, ObjectTypes.RequirementsOf(ObjectTypes.FourCC("AHtb")).Count);
            Assert.Equal(0, ObjectTypes.DummyTypeId);
            Assert.Throws<InvalidOperationException>(() => ObjectTypes.TrainsOf(ObjectTypes.FourCC("hbar")));
        }

        /// <summary>Registry.RunBuilt does nothing for a map whose assembly has no such class, and for a class that lacks the method.</summary>
        [Fact]
        public void ARunOfAMissingBuiltStartDoesNothing()
        {
            Simulation.Start(new EmptyMap());
            Registry.RunBuilt(null, "Register");
            Registry.RunBuilt(typeof(EmptyMap), "Register");
            Assert.Equal(0, ObjectTypes.DummyTypeId);
        }

        /// <summary>CastOn with no dummy type registered throws at the next run, saying the map's last build writes it and to build the map and compile the tests again.</summary>
        [Fact]
        public void ACastWithNoDummyTypeNamesWhatToRegister()
        {
            var sim = Simulation.Start(new EmptyMap());
            var caster = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 50.0f, 0.0f, Game.Instance);

            Assert.False(caster.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(target, Game.Instance));

            var error = Assert.Throws<InvalidOperationException>(() => sim.Run(0.1f));
            Assert.Contains("moonwell build", error.Message);
            Assert.Contains("SimulatedStart.g.cs", error.Message);
            Assert.Contains("compile the tests again", error.Message);
            sim.Run(0.1f);
        }
    }
}
#endif
