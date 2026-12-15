namespace Moonwell.Tests
{
    /// <summary>An order on a destructable reaches OnOrdered with it as the target, for the code's own order and a player's.</summary>
    public class SimulationDestructableOrderTests
    {
        private sealed class Watch : UnitComponent
        {
            public readonly List<Widget?> Targets = new List<Widget?>();

            public override void OnOrdered(Order order)
            {
                Targets.Add(order.Target);
            }
        }

        private sealed class WatchMap : Map
        {
            public WatchMap()
            {
            }
        }

        /// <summary>The target of an order on a destructable reads the destructable.</summary>
        [Fact]
        public void The_destructable_is_the_target()
        {
            var watch = new Watch();
            var sim = Simulation.Start(new WatchMap());
            var vein = Destructable.Create(ObjectTypes.FourCC("LTlt"), 100f, 0f, Game.Instance);
            var hero = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0f, 0f, Game.Instance);
            hero.Add(watch);
            hero.OrderOn("smart", vein);
            sim.World.PlayerOrdersOn(hero.Handle, "smart", vein.Handle);
            Assert.Equal(2, watch.Targets.Count);
            Assert.Same(vein, watch.Targets[0]);
            Assert.Same(vein, watch.Targets[1]);
        }
    }
}
