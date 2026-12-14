#if DEBUG
using System;

namespace Moonwell.Tests
{
    /// <summary>
    /// A simulation does not run a built map's generated ObjectRegistry, so the casting dummy's type and each spell's order are not
    /// registered in it: a cast through the dummy stops the next run with a message that says what to register, where it made no
    /// dummy write and no effect before. Development builds only, as the report it reads is.
    /// </summary>
    public class DummyRegistrationTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>CastOn with no dummy type registered throws at the next run, naming ObjectTypes.DummyType and CastOrder and the registry file.</summary>
        [Fact]
        public void ACastWithNoDummyTypeNamesWhatToRegister()
        {
            var sim = Simulation.Start(new EmptyMap());
            var caster = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 50.0f, 0.0f, Game.Instance);

            Assert.False(caster.CastOn<Moonwell.Objects.Human.Abilities.StormBolt>(target, Game.Instance));

            var error = Assert.Throws<InvalidOperationException>(() => sim.Run(0.1f));
            Assert.Contains("ObjectTypes.DummyType", error.Message);
            Assert.Contains("ObjectTypes.CastOrder", error.Message);
            Assert.Contains("ObjectRegistry.g.cs", error.Message);
            sim.Run(0.1f);
        }
    }
}
#endif
