using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>
    /// A played channel of a declared Channel class reads its Follow Through Time and Disable Other Abilities from the class: with
    /// the field on, its default, a stop and a move do nothing until the channel has run its time; with it off a stop ends it.
    /// </summary>
    public class ChannelHoldTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A channel of 3 s with no target that keeps the field's default.</summary>
        [ObjectId("A0Q7")]
        private sealed class Locking : Creeps.Abilities.Channel
        {
            public static int Finished;

            public Locking()
            {
                Default.TargetType = ChannelType.InstantNoTarget;
                Default.FollowThroughTime = 3.0f;
            }

            public override void OnFinished(Cast cast)
            {
                Finished++;
            }
        }

        /// <summary>The same with the field off.</summary>
        [ObjectId("A0Q8")]
        private sealed class Breakable : Creeps.Abilities.Channel
        {
            public static int Finished;

            public Breakable()
            {
                Default.TargetType = ChannelType.InstantNoTarget;
                Default.FollowThroughTime = 3.0f;
                Default.DisableOtherAbilities = false;
            }

            public override void OnFinished(Cast cast)
            {
                Finished++;
            }
        }

        private static Unit Caster(out Simulation sim)
        {
            sim = Simulation.Start(new EmptyMap());
            sim.World.PlaySpellEvents = true;
            var footman = ObjectTypes.FourCC("hfoo");
            sim.SetNumbers(footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, CastPoint = 0.5f });
            Locking.Finished = 0;
            Breakable.Finished = 0;
            var unit = Unit.Create(footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.AddAbility<Locking>();
            unit.AddAbility<Breakable>();
            return unit;
        }

        /// <summary>A class that leaves the field on takes the stop and goes on to its finish after the 3 s, whatever the order.</summary>
        [Fact]
        public void TheDefaultHoldsTheChannelToItsEnd()
        {
            var unit = Caster(out var sim);
            Assert.True(unit.Order<Locking>());
            sim.Run(1.7f);
            Assert.True(unit.Order(Orders.Stop));
            Assert.False(unit.OrderAt(Orders.Move, 300.0f, 0.0f));
            Assert.Equal(0, Locking.Finished);
            sim.Run(2.0f);
            Assert.Equal(1, Locking.Finished);
        }

        /// <summary>A class that sets the field off is stopped at once, with no finish.</summary>
        [Fact]
        public void TheFieldOffLetsAStopEndIt()
        {
            var unit = Caster(out var sim);
            Assert.True(unit.Order<Breakable>());
            sim.Run(1.7f);
            Assert.True(unit.Order(Orders.Stop));
            sim.Run(3.0f);
            Assert.Equal(0, Breakable.Finished);
        }
    }
}
