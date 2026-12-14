using Moonwell.AI;

namespace Moonwell.Testing
{
    /// <summary>Cases for build and train orders (J54): the unit's and the brain's Build and Train, the game's order to raise a building under full control, and the Build node. The order of events is the game's (probe 11-29).</summary>
    public static class BuilderCases
    {
        private static readonly int Peasant = ObjectTypes.FourCC("hpea");
        private static readonly int Farm = ObjectTypes.FourCC("hhou");
        private static readonly int Hall = ObjectTypes.FourCC("htow");

        /// <summary>A worker of player 0 at a place, with a brain that never thinks by itself.</summary>
        private static StepBrain Worker(FakeWorld world, float x, float y)
        {
            var handle = world.NewUnit(Peasant, slot: 0);
            world.PlaceUnit(handle, x, y);
            var brain = Unit.Of(handle)!.Add(new StepBrain());
            world.Orders.Clear();
            return brain;
        }

        /// <summary>A farm of a player's is laid down at a place, as the game does it: its start event comes while its builder still reads the build.</summary>
        private static Unit Lay(FakeWorld world, float x, float y, int slot = 0)
        {
            var handle = world.NewUnit(Farm, slot: slot);
            world.PlaceUnit(handle, x, y);
            Constructing.FromGame(handle, Constructing.Started);
            return Unit.Of(handle)!;
        }

        /// <summary>A farm is laid down for a human's worker, whom the game then orders to raise it, outside any call.</summary>
        private static Unit LayAndRaise(FakeWorld world, Unit worker, float x, float y)
        {
            var farm = Lay(world, x, y);
            world.PlayerOrdersOn(worker.Handle, Orders.Repair, farm.Handle);
            return farm;
        }

        /// <summary>The orders given through the world so far, in one line.</summary>
        private static string Given(FakeWorld world)
        {
            return string.Join(", ", world.Orders.ToArray());
        }

        /// <summary>Checks a status.</summary>
        private static void Is(Status expected, Status actual, string what)
        {
            Expect.Equal((int)expected, (int)actual, what);
        }

        /// <summary>The unit's Build and Train go by the type's id, a class's or a given one, give the game's answer, run the order reactions inside the call, and make no call for a unit that is gone.</summary>
        public static void UnitCalls(FakeWorld world)
        {
            ObjectTypes.Unit(Farm, () => new PlainFarm());
            var worker = Unit.Of(world.NewUnit(Peasant, slot: 0))!;
            var hall = Unit.Of(world.NewUnit(Hall, slot: 0))!;
            var ear = worker.Add(new OrderEar());
            var hallEar = hall.Add(new OrderEar());
            world.Orders.Clear();
            world.OrderPoints.Clear();

            Expect.True(worker.Build<PlainFarm>(300f, 400f), "taken");
            Expect.True(worker.Build(Farm, 500f, 600f), "by its id too");
            Expect.Equal("build hhou, build hhou", Given(world), "the game's build orders");
            Expect.Near(300f, world.OrderPoints[0], "at the place's x");
            Expect.Near(600f, world.OrderPoints[3], "and y");
            Expect.Equal("hhou, hhou", string.Join(", ", ear.Heard.ToArray()), "the reactions hear the type's id");
            Expect.Equal("hhou", worker.CurrentOrder, "which the worker reads");

            world.Orders.Clear();
            Expect.True(hall.Train<PlainFarm>(), "a class");
            Expect.True(hall.Train(Peasant), "an id");
            Expect.Equal("id hhou, id hpea", Given(world), "the game's train orders");
            Expect.Equal("hhou, hpea", string.Join(", ", hallEar.Heard.ToArray()), "heard");
            Expect.Equal("", hall.CurrentOrder, "a building that trains reads no order");

            world.OrderAnswer = false;
            Expect.True(!worker.Build(Farm, 0f, 0f), "the game's no to a build");
            Expect.True(!hall.Train(Peasant), "and to a training");
            world.OrderAnswer = true;
            world.Orders.Clear();
            worker.Remove();
            hall.Remove();
            world.Orders.Clear();
            Expect.True(!worker.Build(Farm, 0f, 0f), "a gone worker");
            Expect.True(!hall.Train(Peasant), "a gone building");
            Expect.Equal(0, world.Orders.Count, "no call to the game");
        }

        /// <summary>The unit's Cancel orders 851976 by id, gives the game's answer, runs the order reactions inside the call, leaves the building on the order it had, and makes no call for a unit that is gone.</summary>
        public static void CancelCall(FakeWorld world)
        {
            var hall = Unit.Of(world.NewUnit(Hall, slot: 0))!;
            var ear = hall.Add(new OrderEar());
            world.Orders.Clear();

            Expect.True(hall.Cancel(), "taken");
            Expect.Equal("id cancel", Given(world), "the game's cancel order, by its id");
            Expect.Equal("cancel", string.Join(", ", ear.Heard.ToArray()), "heard");
            Expect.Equal("", hall.CurrentOrder, "the building reads the order it had, as the game's reads 0");

            ear.Heard.Clear();
            Expect.True(!hall.Order("cancel"), "the string \"cancel\" is no order of the game's");
            Expect.True(!hall.OrderAt("cancel", 1f, 2f) && !hall.OrderOn("cancel", hall), "at a place or a target too");
            Expect.Equal(0, ear.Heard.Count, "nothing is issued");
            Expect.Equal("", hall.CurrentOrder, "and the building keeps its order");

            world.OrderAnswer = false;
            Expect.True(!hall.Cancel(), "the game's no");
            world.OrderAnswer = true;
            world.Orders.Clear();
            hall.Remove();
            world.Orders.Clear();
            Expect.True(!hall.Cancel(), "a gone building");
            Expect.Equal(0, world.Orders.Count, "no call to the game");
        }

        /// <summary>The brain's Build drops a repeat while the unit goes there and once its building is laid down, finished or not; sends it with nothing laid down, after a refusal, after the building died, at another place, and after a change of owner.</summary>
        public static void BrainBuild(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;

            Expect.True(brain.Build(Farm, 500f, 500f), "taken");
            Expect.True(brain.Build(Farm, 510f, 490f), "a repeat within 32 gives true");
            Expect.Equal(1, world.Orders.Count, "and is dropped while the unit goes there");
            world.SetCurrentOrder(unit.Handle, 0);
            brain.Build(Farm, 500f, 500f);
            world.SetCurrentOrder(unit.Handle, 0);
            brain.Build(Farm, 500f, 500f);
            Expect.Equal(3, world.Orders.Count, "idle with nothing laid down, as with too little gold, it is sent each time");

            var farm = LayAndRaise(world, unit, 448f, 448f);
            Expect.Same(farm, brain.site!.Building, "the farm laid down on its grid is the order's");
            Expect.True(brain.Build(Farm, 500f, 500f), "raising it gives true");
            world.SetCurrentOrder(unit.Handle, 0);
            Constructing.FromGame(farm.Handle, Constructing.Finished);
            Expect.True(brain.Build(Farm, 500f, 500f), "and so does finished");
            Expect.Equal(3, world.Orders.Count, "neither sends anything");
            farm.Kill();
            Expect.True(brain.Build(Farm, 500f, 500f), "destroyed");
            Expect.Equal(4, world.Orders.Count, "it is built again");

            brain.Build(Farm, 900f, 500f);
            Expect.Equal(5, world.Orders.Count, "another place is sent");
            unit.Owner = Player.Get(2);
            brain.Build(Farm, 900f, 500f);
            Expect.Equal(6, world.Orders.Count, "and again after a change of owner");

            world.OrderAnswer = false;
            Expect.True(!brain.Build(Farm, 2000f, 0f), "a refused order gives false");
            world.OrderAnswer = true;
            brain.Build(Farm, 2000f, 0f);
            Expect.Equal(8, world.Orders.Count, "and is sent again");
        }

        /// <summary>A refused Build elsewhere keeps the building under way: its own Build still sends nothing.</summary>
        public static void RefusedKeepsSite(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            brain.Build(Farm, 500f, 500f);
            var farm = LayAndRaise(world, brain.Unit, 448f, 448f);
            world.OrderAnswer = false;
            Expect.True(!brain.Build(Farm, 2000f, 0f), "refused elsewhere");
            world.OrderAnswer = true;
            world.Orders.Clear();
            Expect.Same(farm, brain.site!.Building, "the farm is kept");
            Constructing.FromGame(farm.Handle, Constructing.Finished);
            Expect.True(brain.Build(Farm, 500f, 500f), "its finish is still heard");
            Expect.Equal(0, world.Orders.Count, "and nothing is sent");
        }

        /// <summary>A human's worker that left its unfinished building is sent back once with repair, not while it raises it as the game had it; one inside its building, which reads the build, is sent nothing.</summary>
        public static void SentBack(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;
            brain.Build(Farm, 500f, 500f);
            var farm = LayAndRaise(world, unit, 448f, 448f);
            brain.Build(Farm, 500f, 500f);
            Expect.Equal(1, world.Orders.Count, "the worker raises it: nothing sent");

            brain.OrderAt(Orders.Move, 0f, 0f);
            brain.Build(Farm, 500f, 500f);
            brain.Build(Farm, 500f, 500f);
            Expect.Equal("build hhou, point move, target repair", Given(world), "sent back after fleeing, once");
            Expect.Same(farm.Handle, world.OrderTargets[0], "to its farm");

            world.OrderAnswer = false;
            world.SetCurrentOrder(unit.Handle, 0);
            Expect.True(brain.Build(Farm, 500f, 500f), "a refused repair, as an acolyte's, still gives true");
            world.OrderAnswer = true;

            world.Orders.Clear();
            world.SetCurrentOrder(unit.Handle, Farm);
            Expect.True(brain.Build(Farm, 500f, 500f), "inside its building, as a peon");
            Expect.Equal(0, world.Orders.Count, "nothing sent");
        }

        /// <summary>A building goes to the order of its type, place and player whose worker is nearest and still reads it; one laid down by others goes to none.</summary>
        public static void WhoseBuilding(FakeWorld world)
        {
            var far = Worker(world, 0f, 0f);
            var near = Worker(world, 400f, 448f);
            var left = Worker(world, 440f, 448f);
            far.Build(Farm, 500f, 500f);
            near.Build(Farm, 500f, 500f);
            left.Build(Farm, 500f, 500f);
            left.OrderAt(Orders.Move, 0f, 0f);

            Lay(world, 448f, 448f, slot: 1);
            Lay(world, 576f, 448f);
            Expect.True(far.site!.Building == null && near.site!.Building == null && left.site!.Building == null, "another player's, and one 76 away, are nobody's");
            var farm = Lay(world, 448f, 448f);
            Expect.Same(farm, near.site!.Building, "the nearest worker still on the order has it");
            Expect.True(far.site!.Building == null, "not the farther");
            Expect.True(left.site!.Building == null, "not the one sent away");
        }

        /// <summary>The brain's Train sends every call and leaves what the brain sent before as it was.</summary>
        public static void BrainTrain(FakeWorld world)
        {
            var brain = Unit.Of(world.NewUnit(Hall, slot: 0))!.Add(new StepBrain());
            world.Orders.Clear();
            brain.Order(Orders.Stop);
            Expect.True(brain.Train(Peasant), "one");
            Expect.True(brain.Train(Peasant), "and one more");
            brain.Order(Orders.Stop);
            Expect.Equal("immediate stop, id hpea, id hpea", Given(world), "two units, and the stop is still a repeat");
            world.OrderAnswer = false;
            Expect.True(!brain.Train(Peasant), "the game's no");
        }

        /// <summary>Under full control a build and a training from code are not answered, nor is the game's repair on the building just laid down, whether the brain or the unit gave the build. That repair a second time, on another building, or after a build not from code is answered with hold.</summary>
        public static void FullControl(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;
            brain.FullControl = true;
            world.Orders.Clear();
            brain.Build(Farm, 500f, 500f);
            BrainCases.Steps(world, 2);
            var farm = LayAndRaise(world, unit, 448f, 448f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou", Given(world), "the build and the repair the game gives are left");
            Expect.Equal(0, brain.Thought.Count, "and wake nothing");
            world.PlayerOrdersOn(unit.Handle, Orders.Repair, farm.Handle);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, immediate holdposition", Given(world), "a click on it later is held");
            brain.Build(Farm, 500f, 500f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, immediate holdposition, target repair", Given(world), "and the brain sends the worker back");

            world.Orders.Clear();
            unit.Build(Farm, 900f, 500f);
            LayAndRaise(world, unit, 896f, 448f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou", Given(world), "the unit's own Build the same");

            world.Orders.Clear();
            unit.Build(Farm, 1500f, 500f);
            world.PlayerOrdersOn(unit.Handle, Orders.Repair, farm.Handle);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, immediate holdposition", Given(world), "a repair on another farm is held");

            world.Orders.Clear();
            unit.Build(Farm, 2100f, 500f);
            world.PlayerOrdersId(unit.Handle, Farm, OrderKind.Place);
            BrainCases.Steps(world, 1);
            LayAndRaise(world, unit, 2048f, 448f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, immediate holdposition, immediate holdposition", Given(world), "a person's build in its place is held, and so is the repair after it");

            world.Orders.Clear();
            var hall = Unit.Of(world.NewUnit(Hall, slot: 0))!.Add(new StepBrain { FullControl = true });
            world.Orders.Clear();
            hall.Train(Peasant);
            BrainCases.Steps(world, 2);
            Expect.Equal("id hpea", Given(world), "a training is left");
        }

        /// <summary>A Build from code with a queued order from code in front keeps its tracking: the build that comes back, and the repair the game gives after it, are not held under full control.</summary>
        public static void QueuedInFront(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;
            brain.FullControl = true;
            world.Orders.Clear();
            unit.Build(Farm, 500f, 500f);
            Expect.True(unit.QueueAt(Orders.Move, 100f, 0f), "a move queued in front of it");
            world.PlayerOrdersId(unit.Handle, Farm, OrderKind.Place);
            LayAndRaise(world, unit, 448f, 448f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, queue point move", Given(world), "the build comes back, and the repair after it, with no hold");
        }

        /// <summary>A refused Build leaves the unit on the one it had, whose repair still counts as code's.</summary>
        public static void RefusedKeepsMark(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            brain.FullControl = true;
            world.Orders.Clear();
            brain.Build(Farm, 500f, 500f);
            world.OrderAnswer = false;
            brain.Unit.Build(Hall, 2000f, 0f);
            world.OrderAnswer = true;
            LayAndRaise(world, brain.Unit, 448f, 448f);
            BrainCases.Steps(world, 2);
            Expect.Equal("build hhou, build htow", Given(world), "no hold");
        }

        /// <summary>The Build node reads the place at its start, sends one order, runs while the unit goes there and while the building is raised, and succeeds once it is finished, at once when run again there.</summary>
        public static void Node(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;
            var toX = 500f;
            var tree = new Tree(brain, Nodes.Build(Farm, () => toX, () => 500f));
            Is(Status.Running, tree.Run(), "it goes");
            toX = 2000f;
            Is(Status.Running, tree.Run(), "to the place read at the start");
            Expect.Equal("build hhou", Given(world), "one order");
            var farm = LayAndRaise(world, unit, 448f, 448f);
            Is(Status.Running, tree.Run(), "it is raised");
            Expect.Equal(1, world.Orders.Count, "with no more orders");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Running, tree.Run(), "the worker stopped");
            Expect.Equal("build hhou, target repair", Given(world), "it is sent back");
            world.SetCurrentOrder(unit.Handle, 0);
            Constructing.FromGame(farm.Handle, Constructing.Finished);
            Is(Status.Succeeded, tree.Run(), "finished");
            toX = 500f;
            Is(Status.Succeeded, tree.Run(), "run again there, it stands");
            Expect.Equal(2, world.Orders.Count, "with no order");

            toX = 900f;
            Is(Status.Running, tree.Run(), "another place");
            var second = Lay(world, 896f, 448f);
            Constructing.FromGame(second.Handle, Constructing.Finished);
            unit.Kill();
            Is(Status.Succeeded, tree.Run(), "finished as its worker was used up, as a wisp by its ancient");
        }

        /// <summary>The Build node fails for a refused order, a unit idle just after it, one idle with nothing laid down a second time, a building cancelled, a dead unit, and on a game brain's tree, where it is reported.</summary>
        public static void NodeFails(FakeWorld world)
        {
            var brain = Worker(world, 0f, 0f);
            var unit = brain.Unit;
            var tree = new Tree(brain, Nodes.Build(Farm, () => 500f, () => 500f));
            world.OrderAnswer = false;
            Is(Status.Failed, tree.Run(), "a refused order");
            world.OrderAnswer = true;

            var ear = unit.Add(new OrderEar { During = order => world.SetCurrentOrder(unit.Handle, 0) });
            Is(Status.Failed, tree.Run(), "idle just after, as with too little gold");
            ear.During = null;

            world.Orders.Clear();
            Is(Status.Running, tree.Run(), "it goes");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Running, tree.Run(), "idle with nothing laid down, it is sent once more");
            Expect.Equal(2, world.Orders.Count, "sent");
            world.SetCurrentOrder(unit.Handle, 0);
            Is(Status.Failed, tree.Run(), "a second time it fails");
            Expect.Equal(2, world.Orders.Count, "with no order");

            Is(Status.Running, tree.Run(), "it goes again");
            var farm = LayAndRaise(world, unit, 448f, 448f);
            Is(Status.Running, tree.Run(), "and raises it");
            farm.Kill();
            Constructing.FromGame(farm.Handle, Constructing.Cancelled);
            Is(Status.Failed, tree.Run(), "cancelled");

            unit.Kill();
            Is(Status.Failed, tree.Run(), "a dead unit");

            world.Logged.Clear();
            Is(Status.Failed, new Tree(Game.Instance.Add(new StepGameBrain()), Nodes.Build(Farm, () => 0f, () => 0f)).Run(), "on a game brain's tree");
            Expect.Equal("Moonwell: BuildNode.Unit failed: the tree is run by a player or game brain, which has no unit", world.Logged[0], "the logged line");
        }

        /// <summary>A building class with nothing of its own.</summary>
        private sealed class PlainFarm : Unit
        {
        }
    }
}
