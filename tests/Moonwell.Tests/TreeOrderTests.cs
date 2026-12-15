namespace Moonwell.Tests
{
    /// <summary>The orders on a tree a unit that cannot harvest gives, as the game takes them (seen 12-15 with a Paladin, a Peasant and a gate).</summary>
    public class TreeOrderTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>Logs the order events of the map with their kind, whether they have a target and the target's class name.</summary>
        private sealed class OrderLog : GameComponent
        {
            public readonly List<string> Lines = new List<string>();

            public override void OnUnitOrdered(Order order)
            {
                Lines.Add(order.Id + " " + order.Kind + " " + (order.Target == null ? "none" : "target") + " " + order.X + "," + order.Y);
            }
        }

        private static Simulation Start(OrderLog log)
        {
            var sim = Simulation.Start(new EmptyMap(), 1, new List<GameComponent> { log });
            sim.World.TreeTypes.Add(ObjectTypes.FourCC("LTlt"));
            return sim;
        }

        /// <summary>A smart order on a tree by a hero is false with no event; a peasant's is a target order on the tree.</summary>
        [Fact]
        public void ASmartOrderOnATreeIsRefusedForAUnitThatCannotHarvest()
        {
            var log = new OrderLog();
            Start(log);
            var hero = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0f, 0f, Game.Instance);
            var peasant = Unit.Create(ObjectTypes.FourCC("hpea"), Player.One, 0f, 100f, Game.Instance);
            var tree = Destructable.Create(ObjectTypes.FourCC("LTlt"), 300f, 300f, Game.Instance);

            Assert.False(hero.OrderOn(Orders.Smart, tree));
            Assert.Empty(log.Lines);
            Assert.True(peasant.OrderOn(Orders.Smart, tree));
            Assert.Single(log.Lines);
            Assert.StartsWith("851971 Target target", log.Lines[0]);
        }

        /// <summary>An attack order on a tree by a hero is one to the tree's place, with no target.</summary>
        [Fact]
        public void AnAttackOrderOnATreeIsAnOrderToItsPlaceForAUnitThatCannotHarvest()
        {
            var log = new OrderLog();
            Start(log);
            var hero = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0f, 0f, Game.Instance);
            var tree = Destructable.Create(ObjectTypes.FourCC("LTlt"), 300f, 300f, Game.Instance);

            Assert.True(hero.OrderOn("attack", tree));
            Assert.Single(log.Lines);
            Assert.Equal("851983 Place none " + tree.X + "," + tree.Y, log.Lines[0]);
        }

        /// <summary>A gate is no tree: a smart order on it is a target order, whoever gives it.</summary>
        [Fact]
        public void AGateTakesASmartOrderAsATargetOrder()
        {
            var log = new OrderLog();
            Start(log);
            var hero = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0f, 0f, Game.Instance);
            var gate = Destructable.Create(ObjectTypes.FourCC("LTg1"), 300f, 300f, Game.Instance);

            Assert.True(hero.OrderOn(Orders.Smart, gate));
            Assert.StartsWith("851971 Target target", log.Lines[0]);
        }
    }
}
