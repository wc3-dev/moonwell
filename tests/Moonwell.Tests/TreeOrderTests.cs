using Moonwell.Objects;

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

        /// <summary>A harvest ability of the map's own, under an id no standard one has.</summary>
        [ObjectId("A0h1")]
        private sealed class OwnHarvest : Other.Abilities.HarvestAhar
        {
        }

        /// <summary>A worker of the map's own: a footman that harvests by the map's own ability.</summary>
        [ObjectId("h0w1")]
        private sealed class OwnWorker : Human.Units.Footman
        {
            public OwnWorker()
            {
                Default.Abilities.Add<OwnHarvest>();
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

        /// <summary>A worker of the map's own built on a harvest ability takes the smart order as a target order, as a Peasant does.</summary>
        [Fact]
        public void AWorkerOfTheMapsOwnHarvestsATree()
        {
            var log = new OrderLog();
            Start(log);
            var worker = Unit.Create<OwnWorker>(Player.One, 0f, 0f, Game.Instance);
            var tree = Destructable.Create(ObjectTypes.FourCC("LTlt"), 300f, 300f, Game.Instance);

            Assert.True(worker.OrderOn(Orders.Smart, tree));
            Assert.StartsWith("851971 Target target", log.Lines[0]);
        }

        /// <summary>A unit whose type the simulation has no numbers for takes the order on a tree as before.</summary>
        [Fact]
        public void AUnitWithNoKnownAbilitiesIsNotRefusedATree()
        {
            var log = new OrderLog();
            Start(log);
            var stranger = Unit.Create(ObjectTypes.FourCC("h0zz"), Player.One, 0f, 0f, Game.Instance);
            var tree = Destructable.Create(ObjectTypes.FourCC("LTlt"), 300f, 300f, Game.Instance);

            Assert.True(stranger.OrderOn(Orders.Smart, tree));
            Assert.StartsWith("851971 Target target", log.Lines[0]);
        }
    }
}
