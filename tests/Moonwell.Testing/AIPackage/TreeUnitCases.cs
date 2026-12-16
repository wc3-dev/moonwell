using System.Collections.Generic;
using Moonwell.AI;
using static Moonwell.AI.Nodes;

namespace Moonwell.Testing
{
    /// <summary>Cases for the behaviour trees' unit actions: MoveTo, Attack, Cast, FollowRoute and UseItem, each ordering the unit through its brain.</summary>
    public static class TreeUnitCases
    {
        /// <summary>The type id of the cases' units.</summary>
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        /// <summary>A written unit, which may be null.</summary>
        private static readonly Fact<Unit?> Raider = new Fact<Unit?>("raider");

        /// <summary>The game's id of "holybolt" in the fake, a spell on a unit.</summary>
        private const int HolyBoltId = 852092;

        /// <summary>A unit of player 0 at a place, with a brain that never thinks by itself, for a case to run trees on pass by pass.</summary>
        private static StepBrain BrainAt(FakeWorld world, float x, float y)
        {
            var handle = world.NewUnit(Footman, slot: 0);
            world.PlaceUnit(handle, x, y);
            var brain = Unit.Of(handle)!.Add(new StepBrain());
            world.Orders.Clear();
            return brain;
        }

        /// <summary>Checks a status.</summary>
        private static void Is(Status expected, Status actual, string what)
        {
            Expect.Equal((int)expected, (int)actual, what);
        }

        /// <summary>A node on a game brain's tree: Failed, with its Unit reported once and no order given.</summary>
        private static void RefusedOnAGameBrain(FakeWorld world, Node node, string name)
        {
            world.Logged.Clear();
            var orders = world.Orders.Count;
            Is(Status.Failed, new Tree(Game.Instance.Add(new StepGameBrain()), node).Run(), "Failed on a game brain's tree");
            Expect.Equal(1, world.Logged.Count, "reported once");
            Expect.Equal("Moonwell: " + name + ".Unit failed: the tree is run by a player or game brain, which has no unit", world.Logged[0], "the logged line");
            Expect.Equal(orders, world.Orders.Count, "and no order given");
        }

        /// <summary>MoveTo orders a move once while the unit carries it, follows a place that moves beyond 32, succeeds within 64 with no order, sends the repeat to a unit idle short of a place that moved within 32, fails once a jammed unit has had its one more try or the order is refused, and fails for a dead unit.</summary>
        public static void MoveTo(FakeWorld world)
        {
            var brain = BrainAt(world, 0f, 0f);
            var unit = brain.Unit;
            var toX = 500f;
            var tree = new Tree(brain, Nodes.MoveTo(() => toX, () => 0f));

            Is(Status.Running, tree.Run(), "it walks");
            Expect.Equal("point move", string.Join(", ", world.Orders), "the move");
            Is(Status.Running, tree.Run(), "it walks on");
            toX = 520f;
            Is(Status.Running, tree.Run(), "the place moved within 32");
            Expect.Equal(1, world.Orders.Count, "no repeat reaches the game while the unit carries it");
            toX = 600f;
            tree.Run();
            Expect.Equal(2, world.Orders.Count, "the place moved beyond 32: sent again");
            Expect.Near(600f, world.OrderPoints[2], "to the place read at that pass");

            world.PlaceUnit(unit.Handle, 560f, 0f);
            Is(Status.Succeeded, tree.Run(), "within 64");
            Expect.Equal(2, world.Orders.Count, "with no order");

            toX = 630f;
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Running, tree.Run(), "the place moved within 32, and the unit stopped within 64 of the old one but short of the new");
            Expect.Equal(3, world.Orders.Count, "the repeat is sent, as the brain measures from the place asked for");
            Expect.Near(630f, world.OrderPoints[4], "to the new place");

            world.PlaceUnit(unit.Handle, 0f, 0f);
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Running, tree.Run(), "idle far from the place, the brain sends the repeat once");
            Expect.Equal(4, world.Orders.Count, "sent");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Failed, tree.Run(), "idle again where it stood, jammed: the repeat is dropped and the unit is idle just after");
            Expect.Equal(4, world.Orders.Count, "nothing sent");

            world.OrderAnswer = false;
            toX = 2000f;
            Is(Status.Failed, tree.Run(), "a refused order");
            world.OrderAnswer = true;
            unit.Kill();
            Is(Status.Failed, tree.Run(), "a dead unit");
            Expect.Equal(5, world.Orders.Count, "and no order from a dead unit");

            RefusedOnAGameBrain(world, Nodes.MoveTo(() => 0f, () => 0f), "MoveToNode");
        }

        /// <summary>Attack orders the attack once while carried, follows a new target, succeeds once the target dies at a later pass, fails for a null target, a target dead at its first pass, a unit that gave up, and a refused order; and reads a fact's target.</summary>
        public static void Attack(FakeWorld world)
        {
            var brain = BrainAt(world, 0f, 0f);
            var unit = brain.Unit;
            var foe = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            var other = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            Unit? aim = foe;
            var tree = new Tree(brain, Nodes.Attack(() => aim));

            Is(Status.Running, tree.Run(), "it attacks");
            Is(Status.Running, tree.Run(), "and goes on");
            Expect.Equal("target attack", string.Join(", ", world.Orders), "once: the repeat is dropped while carried");
            aim = other;
            Is(Status.Running, tree.Run(), "a new target");
            Expect.Same(other.Handle, world.OrderTargets[1], "is followed");
            other.Kill();
            Is(Status.Succeeded, tree.Run(), "the target died at a later pass");
            Is(Status.Failed, tree.Run(), "started again on a dead target");
            aim = null;
            Is(Status.Failed, tree.Run(), "a null target");
            Expect.Equal(2, world.Orders.Count, "neither ordered");

            aim = foe;
            Is(Status.Running, tree.Run(), "at the foe again");
            Expect.Equal(3, world.Orders.Count, "sent, as the last was on another target");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Failed, tree.Run(), "idle with the target alive: it gave up");
            Expect.Equal(3, world.Orders.Count, "with no order");
            world.OrderAnswer = false;
            Is(Status.Failed, tree.Run(), "a refused order");
            world.OrderAnswer = true;

            var fromFact = new Tree(brain, Nodes.Attack(Raider));
            Is(Status.Failed, fromFact.Run(), "nothing holds the fact");
            Player.Get(0).Blackboard().Set(Raider, foe);
            Is(Status.Running, fromFact.Run(), "the player's fact, up the chain");
            Expect.Same(foe.Handle, world.OrderTargets[world.OrderTargets.Count - 1], "on its unit");

            RefusedOnAGameBrain(world, Nodes.Attack(() => foe), "AttackNode");
        }

        /// <summary>Cast of an ability class orders the spell by the order registered for the class, or the engine's for a standard spell whose data has none, as the string form does; a class with no order known throws.</summary>
        public static void CastTyped(FakeWorld world)
        {
            ObjectTypes.Id<EchoBolt>(ObjectTypes.FourCC("A0E1"));
            ObjectTypes.CastOrder(ObjectTypes.FourCC("A0E1"), "holybolt", false);
            ObjectTypes.Id<GivenAbility>(ObjectTypes.FourCC("ANdr"));
            ObjectTypes.Id<LearnedAbility>(ObjectTypes.FourCC("A0E2"));
            var brain = BrainAt(world, 0f, 0f);
            var foe = Unit.Of(world.NewUnit(Footman, slot: 1))!;

            Is(Status.Running, new Tree(brain, Nodes.Cast<EchoBolt>(() => foe)).Run(), "on the foe, by the registered order");
            Expect.Same(foe.Handle, world.OrderTargets[0], "the target reached the game");
            Expect.Equal("target holybolt", world.Orders[world.Orders.Count - 1], "the registered order");

            world.SetCurrentOrder(brain.Unit.Handle, 0);
            new Tree(brain, Nodes.Cast<GivenAbility>(() => foe)).Run();
            Expect.Equal("target drain", world.Orders[world.Orders.Count - 1], "the engine's order");

            var threw = false;
            try
            {
                Nodes.Cast<LearnedAbility>();
            }
            catch (MoonwellException)
            {
                threw = true;
            }

            Expect.True(threw, "a class with no order known throws");

            ObjectTypes.AbilityOrder(ObjectTypes.FourCC("A0E2"), "shockwave");
            world.SetCurrentOrder(brain.Unit.Handle, 0);
            new Tree(brain, Nodes.Cast<LearnedAbility>(() => foe)).Run();
            Expect.Equal("target shockwave", world.Orders[world.Orders.Count - 1], "the order registered for the class, as a Channel class's or a stock ability's is, with no dummy order");
        }

        /// <summary>Cast orders the spell, then runs while the unit's order id is the one read just after and succeeds once it differs, or at once when it was 0; a second cast of the same plain spell is sent; a unit still carrying it out as the brain gave it is only watched, but the same spell on another target is sent; a null or dead target and a refused cast fail.</summary>
        public static void Cast(FakeWorld world)
        {
            var brain = BrainAt(world, 0f, 0f);
            var unit = brain.Unit;
            var foe = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            var tree = new Tree(brain, Nodes.Cast("immolation"));

            Is(Status.Running, tree.Run(), "the unit carries the cast");
            Is(Status.Running, tree.Run(), "still");
            Expect.Equal("immediate immolation", string.Join(", ", world.Orders), "sent once");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Succeeded, tree.Run(), "the unit stopped carrying it");
            Is(Status.Running, tree.Run(), "cast again");
            Expect.Equal(2, world.Orders.Count, "the second cast of the same plain spell is sent, not dropped as a repeat");

            var watch = new Tree(brain, Nodes.Cast("immolation"));
            Is(Status.Running, watch.Run(), "a unit already carrying the order string");
            Expect.Equal(2, world.Orders.Count, "is not ordered again");
            world.SetCurrentOrder(unit.Handle, 851986);
            Is(Status.Succeeded, watch.Run(), "another order took over");

            var own = ObjectTypes.FourCC("A0N1");
            world.SetAbilityOrder(own, "nosuchorder");
            world.SetAbilityLevel(unit.Handle, own, 1);
            Is(Status.Succeeded, new Tree(brain, Nodes.Cast("nosuchorder", () => 100f, () => 0f)).Run(), "an order the unit reads 0 just after succeeds at once");
            Expect.Equal("point nosuchorder", world.Orders[2], "at the place");

            Unit? aim = null;
            var bolt = new Tree(brain, Nodes.Cast("holybolt", () => aim));
            Is(Status.Failed, bolt.Run(), "a null target");
            aim = foe;
            Is(Status.Running, bolt.Run(), "on the foe");
            Expect.Same(foe.Handle, world.OrderTargets[0], "the target reached the game");
            Expect.Equal(HolyBoltId, world.CurrentOrderOf(unit.Handle), "the unit carries it");
            var second = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            Is(Status.Running, new Tree(brain, Nodes.Cast("holybolt", () => second)).Run(), "the same spell on a second target");
            Expect.Same(second.Handle, world.OrderTargets[1], "is sent while the unit carries it out on the first");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Succeeded, bolt.Run(), "done");
            foe.Kill();
            Is(Status.Failed, bolt.Run(), "a dead target");
            Expect.Equal(5, world.Orders.Count, "neither the null nor the dead target was ordered");

            world.OrderAnswer = false;
            Is(Status.Failed, new Tree(brain, Nodes.Cast("immolation")).Run(), "a refused cast");
            world.OrderAnswer = true;
            unit.Remove();
            Is(Status.Failed, new Tree(brain, Nodes.Cast("immolation")).Run(), "a removed unit");

            RefusedOnAGameBrain(world, Nodes.Cast("immolation"), "CastNode");
        }

        /// <summary>FollowRoute walks the points in turn, skipping those within 64, and succeeds past the last; it takes up a new route at the end of the stretch nearest the unit; Orders.Attack attack-moves; a null or empty route, a refused order and a unit idle just after fail.</summary>
        public static void FollowRoute(FakeWorld world)
        {
            var brain = BrainAt(world, 0f, 0f);
            var unit = brain.Unit;
            var east = new Route(new List<Vector2> { new Vector2(0f, 0f), new Vector2(500f, 0f), new Vector2(1000f, 0f) }, true);
            var north = new Route(new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 500f), new Vector2(0f, 1000f), new Vector2(0f, 1500f) }, true);
            Route? walked = east;
            var tree = new Tree(brain, Nodes.FollowRoute(() => walked));

            Is(Status.Running, tree.Run(), "it walks");
            Is(Status.Running, tree.Run(), "and goes on");
            Expect.Equal("point move", string.Join(", ", world.Orders), "once, to the end of the stretch it is on");
            Expect.Near(500f, world.OrderPoints[0], "x");
            world.PlaceUnit(unit.Handle, 470f, 0f);
            Is(Status.Running, tree.Run(), "within 64 of it");
            Expect.Near(1000f, world.OrderPoints[2], "on to the next");
            world.PlaceUnit(unit.Handle, 990f, 0f);
            Is(Status.Succeeded, tree.Run(), "past the last");
            Expect.Equal(2, world.Orders.Count, "with no order");

            world.PlaceUnit(unit.Handle, 10f, 480f);
            walked = north;
            Is(Status.Running, tree.Run(), "a new route");
            Expect.Near(1000f, world.OrderPoints[5], "taken up at the end of the stretch nearest the unit, 500, and within 64 of that, on");
            world.PlaceUnit(unit.Handle, 0f, 0f);
            walked = east;
            tree.Run();
            Expect.Near(500f, world.OrderPoints[6], "another route object is new again");
            world.PlaceUnit(unit.Handle, 1000f, 1400f);
            walked = north;
            tree.Run();
            Expect.Near(1500f, world.OrderPoints[9], "on the last stretch: it aims at the last");

            walked = null;
            Is(Status.Failed, tree.Run(), "a null route");
            walked = new Route(new List<Vector2>(), false);
            Is(Status.Failed, tree.Run(), "a route with no points");
            walked = east;
            world.OrderAnswer = false;
            Is(Status.Failed, tree.Run(), "a refused order");
            world.OrderAnswer = true;

            world.Orders.Clear();
            Is(Status.Running, new Tree(brain, Nodes.FollowRoute(() => east, Orders.Attack)).Run(), "an attack-move");
            Expect.Equal("point attack", world.Orders[0], "with the attack order");
            // The fake knows no "nosuchorder", so the unit reads idle at once after it, as after an order cancelled in its event.
            Is(Status.Failed, new Tree(brain, Nodes.FollowRoute(() => east, "nosuchorder")).Run(), "idle short of the point just after the order");

            RefusedOnAGameBrain(world, Nodes.FollowRoute(() => east), "FollowRouteNode");
        }

        /// <summary>The stretch of a route nearest a place, as a route is taken up by (J211): past half way to a corner the one that ends there, the later or the earlier of two equally near, at a corner and beyond its outside; with repeated points, and 0 for one point. FollowRoute goes to its end, or on when the unit is within 64 of it.</summary>
        public static void NearestStretch(FakeWorld world)
        {
            var corner = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1500f, 0f), new Vector2(1500f, 1500f) };
            Expect.Equal(0, Stretches.Nearest(corner, 1010f, 57f, true), "past half way to the corner");
            Expect.Equal(0, Stretches.Nearest(corner, -500f, 0f, true), "before the start");
            Expect.Equal(1, Stretches.Nearest(corner, 1557f, 1010f, true), "on the last stretch");
            Expect.Equal(1, Stretches.Nearest(corner, 1500f, 2000f, true), "past the end");
            foreach (var at in new[] { new Vector2(1500f, 0f), new Vector2(1900f, 0f), new Vector2(1900f, -300f), new Vector2(2021f, 0f) })
            {
                Expect.Equal(1, Stretches.Nearest(corner, at.X, at.Y, true), "at the corner or beyond its outside, the later: " + at);
            }

            Expect.Equal(0, Stretches.Nearest(corner, 1500f, 0f, false), "at the corner, the earlier");
            Expect.Equal(0, Stretches.Nearest(corner, 1900f, -300f, false), "beyond its outside too");
            Expect.Equal(1, Stretches.Nearest(corner, 1558f, 309f, false), "just past the corner");
            var slant = new List<Vector2> { new Vector2(-1003.7f, 517.3f), new Vector2(1499.9f, 333.1f), new Vector2(2100.3f, 1703.7f) };
            Expect.Equal(1, Stretches.Nearest(slant, 1900.7f, -300.3f, true), "beyond the outside of a corner whose coordinates round");
            var repeated = new List<Vector2> { new Vector2(0f, 0f), new Vector2(1500f, 0f), new Vector2(1500f, 0f), new Vector2(1500f, 1500f) };
            Expect.Equal(0, Stretches.Nearest(repeated, 1100f, 0f, true), "before a repeated point");
            Expect.Equal(2, Stretches.Nearest(repeated, 1500f, 0f, true), "at it, the stretch after");
            Expect.Equal(0, Stretches.Nearest(new List<Vector2> { new Vector2(500f, 0f) }, 0f, 0f, true), "one point");

            var brain = BrainAt(world, 1010f, 57f);
            var route = new Route(corner, true);
            Is(Status.Running, new Tree(brain, Nodes.FollowRoute(() => route)).Run(), "it walks");
            Expect.Near(1500f, world.OrderPoints[0], "to the corner, x");
            Expect.Near(0f, world.OrderPoints[1], "and y");
            world.PlaceUnit(brain.Unit.Handle, 1470f, 0f);
            Is(Status.Running, new Tree(brain, Nodes.FollowRoute(() => route)).Run(), "within 64 of the corner");
            Expect.Near(1500f, world.OrderPoints[3], "on to the end, y");
        }

        /// <summary>UseItem uses the item through the unit's calls, then runs while the unit's order id is its slot's and succeeds once it differs; a use the unit still carries out is only watched; at a place and on a target too; a null or gone item, a null or removed target, an item the unit does not carry and a refused use fail.</summary>
        public static void UseItem(FakeWorld world)
        {
            var brain = BrainAt(world, 0f, 0f);
            var unit = brain.Unit;
            var foe = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            var removed = Unit.Of(world.NewUnit(Footman, slot: 1))!;
            removed.Remove();
            var potion = Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!;
            var elsewhere = Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!;
            unit.Give(potion, 1);
            Item? used = potion;
            var tree = new Tree(brain, Nodes.UseItem(() => used));

            Is(Status.Succeeded, tree.Run(), "a potion's use leaves no order, so the node is done at once");
            Expect.Equal(0, world.CurrentOrderOf(unit.Handle), "the unit reads no order");
            Expect.Equal("useitem", string.Join(", ", world.Orders), "used once");

            Is(Status.Running, new Tree(brain, Nodes.UseItem(() => potion, () => 10f, () => 20f)).Run(), "at a place");
            Expect.Equal(852009, world.CurrentOrderOf(unit.Handle), "the second slot's order");
            Expect.Near(20f, world.OrderPoints[1], "the place reached the game");
            Is(Status.Running, new Tree(brain, Nodes.UseItem(() => potion)).Run(), "a use of the item the unit carries out");
            Expect.Equal(2, world.Orders.Count, "is watched, not sent again");
            world.SetCurrentOrder(unit.Handle, 0);

            Unit? aim = null;
            var onFoe = new Tree(brain, Nodes.UseItem(() => potion, () => aim));
            Is(Status.Failed, onFoe.Run(), "a null target");
            aim = foe;
            Is(Status.Running, onFoe.Run(), "on a target");
            Expect.Same(foe.Handle, world.OrderTargets[0], "the target reached the game");
            Expect.Equal("useitem, useitem point, useitem target", string.Join(", ", world.Orders), "the calls");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Succeeded, onFoe.Run(), "done");
            aim = removed;
            Is(Status.Failed, onFoe.Run(), "a removed target");

            used = null;
            Is(Status.Failed, tree.Run(), "a null item");
            used = elsewhere;
            Is(Status.Failed, tree.Run(), "an item the unit does not carry: the game refuses it");
            used = potion;
            world.OrderAnswer = false;
            Is(Status.Failed, tree.Run(), "a refused use");
            world.OrderAnswer = true;
            potion.Remove();
            Is(Status.Failed, tree.Run(), "a gone item");
            Expect.Equal(5, world.Orders.Count, "only the uses of an item not carried and the refused use reached the game");

            RefusedOnAGameBrain(world, Nodes.UseItem(() => potion), "UseItemNode");
        }
    }
}
