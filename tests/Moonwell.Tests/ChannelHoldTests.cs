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

        /// <summary>A channel of 3 s that keeps the field's default and refuses its own cast.</summary>
        [ObjectId("A0QB")]
        private sealed class Refusing : Creeps.Abilities.Channel
        {
            public static int Cast;

            public static int Finished;

            public Refusing()
            {
                Default.TargetType = ChannelType.UnitTarget;
                Default.FollowThroughTime = 3.0f;
            }

            public override void OnCasting(Cast cast)
            {
                cast.Refuse("no");
            }

            public override void OnCast(Cast cast)
            {
                Cast++;
            }

            public override void OnFinished(Cast cast)
            {
                Finished++;
            }
        }

        /// <summary>A channel that takes a point.</summary>
        [ObjectId("A0Q9")]
        private sealed class Pointing : Creeps.Abilities.Channel
        {
            public static int Cast;

            public Pointing()
            {
                Default.TargetType = ChannelType.PointTarget;
                Default.DisableOtherAbilities = false;
            }

            public override void OnCast(Cast cast)
            {
                Cast++;
            }
        }

        /// <summary>A channel that takes a unit.</summary>
        [ObjectId("A0QA")]
        private sealed class Unitary : Creeps.Abilities.Channel
        {
            public static int Cast;

            public Unitary()
            {
                Default.TargetType = ChannelType.UnitTarget;
                Default.DisableOtherAbilities = false;
            }

            public override void OnCast(Cast cast)
            {
                Cast++;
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

        /// <summary>A refusal in OnCasting stops a channel that keeps the field on too (seen 12-16, a channel of 2 s): no cast, no finish, nothing spent, the unit idle at once.</summary>
        [Fact]
        public void ARefusedChannelIsStoppedWhateverTheField()
        {
            var unit = Caster(out var sim);
            Refusing.Cast = 0;
            Refusing.Finished = 0;
            var refusing = unit.AddAbility<Refusing>();
            unit.MaxMana = 300.0f;
            unit.Mana = 300.0f;
            refusing.LiveManaCost = 50;
            refusing.LiveCooldown = 6.0f;
            var other = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 400.0f, 0.0f, Game.Instance);
            Assert.True(unit.OrderOn<Refusing>(other));
            sim.Run(1.0f);
            Assert.Equal(0, Refusing.Cast);
            Assert.Equal(300.0f, unit.Mana);
            Assert.Equal(0.0f, refusing.CooldownLeft);
            Assert.Equal("", unit.CurrentOrder);
            sim.Run(4.0f);
            Assert.Equal(0, Refusing.Finished);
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

        /// <summary>The game refuses an order at a place for a class with no target or a unit target, and an order on a unit for one with no target; an order with none for a class that takes a target is taken, and an order of the right kind is too (seen 12-15).</summary>
        [Fact]
        public void AnOrderOfTheWrongKindIsRefusedAsTheGameRefusesIt()
        {
            var unit = Caster(out var sim);
            var point = unit.AddAbility<Pointing>();
            var other = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 400.0f, 0.0f, Game.Instance);
            unit.AddAbility<Unitary>();
            Assert.False(unit.OrderAt<Locking>(300.0f, 0.0f));
            Assert.False(unit.OrderOn<Locking>(other));
            Assert.False(unit.OrderAt<Unitary>(300.0f, 0.0f));
            Assert.True(unit.OrderOn<Unitary>(other));
            Assert.True(unit.Order<Unitary>());
            Assert.True(unit.Order<Pointing>());
            Assert.True(unit.OrderAt<Pointing>(300.0f, 0.0f));
            Assert.True(unit.OrderOn<Pointing>(other));
            Assert.NotNull(point);
            Assert.True(unit.Order<Breakable>());
        }

        /// <summary>Two classes of different kinds that share a base order each take their own kind of order, the one added last of those that take it casting (seen 12-13): a point order goes to the point class added first, a unit order to the unit class, and a kind neither takes is refused.</summary>
        [Fact]
        public void TwoKindsOnOneOrderEachTakeTheirOwn()
        {
            var unit = Caster(out var sim);
            Pointing.Cast = 0;
            Unitary.Cast = 0;
            sim.World.SetAbilityOrder(ObjectTypes.FourCC("A0Q9"), "blizzard");
            sim.World.SetAbilityOrder(ObjectTypes.FourCC("A0QA"), "blizzard");
            unit.AddAbility<Pointing>();
            unit.AddAbility<Unitary>();
            var other = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Two, 400.0f, 0.0f, Game.Instance);
            Assert.True(unit.OrderAt("blizzard", 300.0f, 0.0f));
            sim.Run(1.0f);
            Assert.Equal(1, Pointing.Cast);
            Assert.Equal(0, Unitary.Cast);
            Assert.True(unit.OrderOn("blizzard", other));
            sim.Run(1.0f);
            Assert.Equal(1, Pointing.Cast);
            Assert.Equal(1, Unitary.Cast);
        }
    }
}
