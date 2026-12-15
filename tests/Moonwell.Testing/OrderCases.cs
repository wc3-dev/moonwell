namespace Moonwell.Testing
{
    /// <summary>Cases for orders: the reactions, refusing and replacing an order, the last orders and the current one, on the fake game.</summary>
    public static class OrderCases
    {
        /// <summary>The type id the order cases register OrderedUnit for.</summary>
        private static readonly int OrderedType = ObjectTypes.FourCC("h0or");

        /// <summary>Fails unless the log is exactly these lines.</summary>
        private static void ExpectLog(string[] expected, string what)
        {
            Expect.Equal(string.Join(", ", expected), string.Join(", ", TestLog.Lines.ToArray()), what);
        }

        /// <summary>Registers OrderedUnit and NestingUnit, adds a game and a Player 1 watcher, and makes an OrderedUnit of Player 1 with an OrderedComponent; the log is cleared.</summary>
        private static OrderedUnit Arena(FakeWorld world, out OrderedGame game)
        {
            ObjectTypes.Unit(OrderedType, () => new OrderedUnit());
            ObjectTypes.Unit(ObjectTypes.FourCC("h0ns"), () => new NestingUnit());
            game = new OrderedGame();
            Game.Instance.Add(game);
            Player.Get(0).Add(new OrderedPlayer());
            var unit = (OrderedUnit)Unit.Of(world.NewUnit(OrderedType, slot: 0))!;
            unit.Add(new OrderedComponent());
            TestLog.Lines.Clear();
            return unit;
        }

        /// <summary>The constants are the game's order strings.</summary>
        public static void Constants(FakeWorld world)
        {
            Expect.Equal("move", Orders.Move, "Move");
            Expect.Equal("smart", Orders.Smart, "Smart");
            Expect.Equal("holdposition", Orders.HoldPosition, "HoldPosition");
            Expect.Equal("returnresources", Orders.ReturnResources, "ReturnResources");
            Expect.Equal("attackground", Orders.AttackGround, "AttackGround");
        }

        /// <summary>An order runs the unit's class, its components, the game's components, then the unit's player's.</summary>
        public static void ReactionsOrder(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            ExpectLog(new[] { "unit move", "component move", "game move", "player move" }, "the reactions in order");
        }

        /// <summary>A place order has its place; a target order its target and the target's place; one with neither the unit's place. A target Moonwell had not taken in is taken in.</summary>
        public static void PlaceAndTarget(FakeWorld world)
        {
            var unit = Arena(world, out var game);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            var place = game.Heard!;
            Expect.True(place.Kind == OrderKind.Place, "a place order");
            Expect.Near(100f, place.X, "its X");
            Expect.Near(200f, place.Y, "its Y");
            Expect.True(place.Target == null, "no target");
            Expect.Same(unit, place.Unit, "the unit");
            Expect.Equal(851986, place.Id, "the id");
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlaceUnit(other, 300f, 400f);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            var target = game.Heard!;
            Expect.True(target.Kind == OrderKind.Target, "a target order");
            Expect.Same(Unit.Of(other), target.Target, "the target, taken in");
            Expect.Near(300f, target.X, "the target's X");
            Expect.Near(400f, target.Y, "the target's Y");
            world.PlaceUnit(unit.Handle, 50f, 60f);
            world.PlayerOrdersNone(unit.Handle, Orders.HoldPosition);
            var none = game.Heard!;
            Expect.True(none.Kind == OrderKind.None, "an order with neither");
            Expect.Near(50f, none.X, "the unit's X");
            Expect.Near(60f, none.Y, "the unit's Y");
            Expect.Equal("holdposition", none.Name, "its name");
        }

        /// <summary>An order given in code runs its reactions inside the call, as the game fires the event inside it.</summary>
        public static void InsideTheCall(FakeWorld world)
        {
            var unit = Arena(world, out _);
            unit.OrderAt(Orders.Move, 1f, 2f);
            TestLog.Lines.Add("returned");
            ExpectLog(new[] { "unit move", "component move", "game move", "player move", "returned" }, "heard before the call returned");
        }

        /// <summary>The game's own orders, the stunned order, run nothing.</summary>
        public static void GamesOwn(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrdersId(unit.Handle, 851973, OrderKind.Target);
            ExpectLog(new string[0], "nothing heard");
        }

        /// <summary>Undefend (852056) from a unit that stays, alive and not paused, runs the reactions as any order does; the game's own, just before a death and as a pause begins or ends, run nothing (J509).</summary>
        public static void Undefend(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrdersId(unit.Handle, 852056, OrderKind.None);
            ExpectLog(new[] { "unit undefend", "component undefend", "game undefend", "player undefend" }, "a living unit's undefend is heard");
            TestLog.Lines.Clear();
            world.SetPaused(unit.Handle, true);
            world.PlayerOrdersId(unit.Handle, 852056, OrderKind.None);
            ExpectLog(new string[0], "a paused unit's is not");
            world.SetPaused(unit.Handle, false);
            unit.Kill();
            TestLog.Lines.Clear();
            world.PlayerOrdersId(unit.Handle, 852056, OrderKind.None);
            ExpectLog(new string[0], "a dead unit's is not");
        }

        /// <summary>The undefend the game gives about 0.01 s after Moonwell un-pauses a unit (Unit.Paused, seen 12-09) is not heard; one after the 0.05 s window is.</summary>
        public static void UndefendAfterUnpause(FakeWorld world)
        {
            var unit = Arena(world, out _);
            unit.IsPaused = true;
            unit.IsPaused = false;
            world.Advance(0.01f);
            world.PlayerOrdersId(unit.Handle, 852056, OrderKind.None);
            ExpectLog(new string[0], "the game's undefend just after an un-pause is not heard");
            unit.IsPaused = true;
            unit.IsPaused = false;
            world.Advance(0.2f);
            world.PlayerOrdersId(unit.Handle, 852056, OrderKind.None);
            ExpectLog(new[] { "unit undefend", "component undefend", "game undefend", "player undefend" }, "a later one is heard");
        }

        /// <summary>With no order reaction written, the world is not asked to listen for orders.</summary>
        public static void OnlyWhenWanted(FakeWorld world)
        {
            Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0));
            Expect.True(!world.Listening.Contains(Moonwell.Hosting.GameEvent.Order), "not listening");
            ObjectTypes.Unit(OrderedType, () => new OrderedUnit());
            Unit.Of(world.NewUnit(OrderedType, slot: 0));
            Expect.True(world.Listening.Contains(Moonwell.Hosting.GameEvent.Order), "listening once a unit writes OnOrdered");
        }

        /// <summary>A cancelled order is refused by giving the unit's last order back, inside the event; no reaction hears it, and the cancelled order is not kept.</summary>
        public static void CancelGivesBack(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            var patrol = unit.LastOrder;
            TestLog.Lines.Clear();
            world.Orders.Clear();
            world.OrderPoints.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            ExpectLog(new[] { "unit move", "component move", "game move", "cancel", "player move" }, "the move heard and cancelled, the patrol unheard");
            Expect.Equal("point patrol", string.Join(", ", world.Orders.ToArray()), "the patrol given back");
            Expect.Near(10f, world.OrderPoints[0], "to its X");
            Expect.Near(20f, world.OrderPoints[1], "to its Y");
            Expect.Same(patrol, unit.LastOrder, "the cancelled move not kept, the patrol not kept again");
        }

        /// <summary>A cancelled order of a unit with no last order is refused by a stop a moment later, which no reaction hears.</summary>
        public static void CancelWithNone(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.Equal(0, world.Orders.Count, "nothing given inside the event");
            TestLog.Lines.Clear();
            world.Advance(0.01f);
            Expect.Equal("immediate stop", string.Join(", ", world.Orders.ToArray()), "a stop a moment later");
            ExpectLog(new string[0], "the stop unheard");
            Expect.True(unit.LastOrder == null, "nothing kept");
        }

        /// <summary>A reaction cancels an order and another replaces it: the replacement holds, and nothing is given back.</summary>
        public static void CancelAndReplace(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            Game.Instance.Add(new ReplacesMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            world.Advance(0.01f);
            Expect.Equal("point move", string.Join(", ", world.Orders.ToArray()), "only the replacement");
            Expect.Near(-100f, unit.LastOrder!.X, "the replacement kept");
        }

        /// <summary>The reactions after a cancel still run, and read IsCancelled.</summary>
        public static void OtherReactionsRun(FakeWorld world)
        {
            Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            Game.Instance.Add(new ReadsCancelled());
            var unit = (OrderedUnit)Unit.Of(world.NewUnit(OrderedType, slot: 0))!;
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.True(TestLog.Lines.Contains("cancelled true"), "a later reaction reads the cancel");
        }

        /// <summary>A unit removed by its own order reaction runs no later reaction, and nothing is given back.</summary>
        public static void RemovedInReaction(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h0rm"), () => new RemovingUnit());
            Game.Instance.Add(new OrderedGame());
            Game.Instance.Add(new CancelsMovesEast());
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h0rm"), slot: 0))!;
            TestLog.Lines.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            world.Advance(0.01f);
            ExpectLog(new[] { "removing" }, "nothing after the removal");
            Expect.Equal(0, world.Orders.Count, "nothing given");
        }

        /// <summary>After a stop, a refused order gives nothing old back: the unit was standing, and a stop a moment later keeps it so.</summary>
        public static void StopThenRefuse(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Move, -50f, 0f);
            world.PlayerOrdersNone(unit.Handle, Orders.Stop);
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.Equal(0, world.Orders.Count, "the old move not given back");
            world.Advance(0.01f);
            Expect.Equal("immediate stop", string.Join(", ", world.Orders.ToArray()), "a stop a moment later");
        }

        /// <summary>After an order not worth giving again that replaced what the unit did (a build, by unit type), a refused order gives nothing old back.</summary>
        public static void BuildThenRefuse(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.PlayerOrdersId(unit.Handle, ObjectTypes.FourCC("hhou"), OrderKind.Place);
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            world.Advance(0.01f);
            Expect.Equal("immediate stop", string.Join(", ", world.Orders.ToArray()), "a stop, not the patrol");
        }

        /// <summary>An instant order (using an item, a toggle) does not change what the unit does: a refused order after it gives the earlier one back.</summary>
        public static void InstantThenRefuse(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.PlayerOrdersId(unit.Handle, 852008, OrderKind.None);
            world.PlayerOrdersNone(unit.Handle, "immolation");
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.Equal("point patrol", string.Join(", ", world.Orders.ToArray()), "the patrol given back");
        }

        /// <summary>A stop given inside an order reaction, which the game does not hold there, is made to hold by Moonwell's own stop a moment later, with the order cancelled or not.</summary>
        public static void StopInReaction(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new StopsMovesEast(false));
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            world.Advance(0.01f);
            Expect.Equal("immediate stop, immediate stop", string.Join(", ", world.Orders.ToArray()), "the reaction's stop, then Moonwell's a moment later");
            Expect.Equal("patrol", unit.LastOrder!.Name, "the move not kept");
        }

        /// <summary>Cancel and a stop in the reaction: a stop a moment later too, not the earlier order.</summary>
        public static void CancelAndStop(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new StopsMovesEast(true));
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            world.Advance(0.01f);
            Expect.Equal("immediate stop, immediate stop", string.Join(", ", world.Orders.ToArray()), "the stops, no patrol");
        }

        /// <summary>A target order is given back on its target; when the target died, a stop a moment later instead.</summary>
        public static void TargetGivenBack(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Game.Instance.Add(new CancelsMovesEast());
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            world.Orders.Clear();
            TestLog.Lines.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.Equal("target attack", string.Join(", ", world.Orders.ToArray()), "the attack given back");
            Expect.Same(Unit.Of(other), Unit.Of((unit)world.OrderTargets[world.OrderTargets.Count - 1]), "on its target");
            Expect.True(!TestLog.Lines.Contains("unit attack"), "unheard");
            Unit.Of(other)!.Kill();
            world.Orders.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 600f, 0f);
            world.Advance(0.01f);
            Expect.Equal("immediate stop", string.Join(", ", world.Orders.ToArray()), "a dead target: a stop instead");
        }

        /// <summary>A patrol under way reads the game's nameless 851991 (seen 11-03): CurrentOrder names it patrol.</summary>
        public static void PatrolUnderWay(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.SetCurrentOrder(unit.Handle, 851991);
            Expect.Equal("patrol", unit.CurrentOrder, "a patrol under way");
        }

        /// <summary>A worker going to lay a building down reads the building's type id, which the game names with nothing (seen 11-28): CurrentOrder gives the type's four characters.</summary>
        public static void Building(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.SetCurrentOrder(unit.Handle, ObjectTypes.FourCC("hhou"));
            Expect.Equal("hhou", unit.CurrentOrder, "walking to lay a Farm down");
            world.SetCurrentOrder(unit.Handle, 852008);
            Expect.Equal(world.OrderName(852008), unit.CurrentOrder, "an order's own id keeps the game's name");
        }

        /// <summary>A Shift-queued order is marked queued; cancelled, the earlier order is given back, as for any.</summary>
        public static void QueuedCancel(FakeWorld world)
        {
            var unit = Arena(world, out var game);
            Game.Instance.Add(new CancelsMovesEast());
            world.PlayerOrders(unit.Handle, Orders.Patrol, 10f, 20f);
            world.Orders.Clear();
            world.SetQueued(unit.Handle, 2);
            world.PlayerOrders(unit.Handle, Orders.Move, 500f, 0f);
            Expect.True(game.Heard!.IsQueued, "queued");
            Expect.Equal("point patrol", string.Join(", ", world.Orders.ToArray()), "the earlier given back");
            world.PlayerOrders(unit.Handle, Orders.Move, -5f, 0f);
            Expect.True(!game.Heard!.IsQueued, "a fresh order is not");
        }

        /// <summary>The last three orders worth giving again are kept, the newest first, each reaching back with Previous.</summary>
        public static void LastThree(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlayerOrders(unit.Handle, Orders.Move, 1f, 1f);
            world.PlayerOrders(unit.Handle, Orders.Patrol, 2f, 2f);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            world.PlayerOrdersNone(unit.Handle, Orders.HoldPosition);
            var last = unit.LastOrder!;
            Expect.Equal("holdposition", last.Name, "the newest");
            Expect.Equal("attack", last.Previous!.Name, "the one before");
            Expect.Equal("patrol", last.Previous!.Previous!.Name, "the oldest kept");
            Expect.True(last.Previous!.Previous!.Previous == null, "only three kept");
            Expect.Equal("patrol", unit.Heard!.Previous!.Previous!.Name, "a reaction reads the order's Previous");
        }

        /// <summary>An order that repeats the last one takes its place, so the two before it are still kept.</summary>
        public static void RepeatTakesPlace(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlayerOrders(unit.Handle, Orders.Move, 1f, 1f);
            world.PlayerOrders(unit.Handle, Orders.Patrol, 2f, 2f);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            var attack = unit.LastOrder;
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            var last = unit.LastOrder!;
            Expect.True(last != attack, "the repeat is the last");
            Expect.Equal("patrol", last.Previous!.Name, "the one before the first attack");
            Expect.Equal("move", last.Previous!.Previous!.Name, "and the oldest still kept");
            Expect.Equal("patrol", unit.Heard!.Previous!.Name, "a reaction reads the same Previous");
        }

        /// <summary>Stop, toggles and item slots are not kept: they are not worth giving again.</summary>
        public static void NotWorthIt(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 1f, 1f);
            var move = unit.LastOrder;
            world.PlayerOrdersNone(unit.Handle, Orders.Stop);
            world.PlayerOrdersNone(unit.Handle, "defend");
            world.PlayerOrdersNone(unit.Handle, "immolation");
            world.PlayerOrdersId(unit.Handle, 852008, OrderKind.None);
            world.PlayerOrdersId(unit.Handle, 852512, OrderKind.None);
            world.PlayerOrdersId(unit.Handle, 852166, OrderKind.None);
            Expect.Same(move, unit.LastOrder, "the move is still the last");
            Expect.Equal(7, TestLog.Lines.Count / 4, "all seven were heard");
        }

        /// <summary>Reissue gives the last order again and gives the game's answer.</summary>
        public static void Reissue(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            world.Orders.Clear();
            world.OrderPoints.Clear();
            Expect.True(unit.Reissue(), "the game's answer");
            Expect.Equal("point move", string.Join(", ", world.Orders.ToArray()), "the move given again");
            Expect.Near(100f, world.OrderPoints[0], "to its X");
            Expect.Near(200f, world.OrderPoints[1], "to its Y");
            world.OrderAnswer = false;
            Expect.True(!unit.Reissue(), "the game's no");
        }

        /// <summary>Reissue of a target order whose target died answers false and gives no order; so does Reissue of a dead unit, and of a unit with no last order.</summary>
        public static void ReissueGone(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Expect.True(!unit.Reissue(), "no last order");
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, other);
            Unit.Of(other)!.Kill();
            world.Orders.Clear();
            Expect.True(!unit.Reissue(), "a dead target");
            Expect.Equal(0, world.Orders.Count, "no order given");
            world.PlayerOrders(unit.Handle, Orders.Move, 1f, 1f);
            unit.Kill();
            Expect.True(!unit.Reissue(), "a dead unit");
            Expect.Equal(0, world.Orders.Count, "still no order given");
        }

        /// <summary>An order's target is the object while the target is in the game and null once it has ended, in the last order and in the one before it, so a unit's last order holds no ended unit; the order is still given back when its target has not ended, and not when it has.</summary>
        public static void TargetLetGoWhenEnded(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var first = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var second = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, first);
            world.PlayerOrdersOn(unit.Handle, Orders.Attack, second);
            var last = unit.LastOrder!;
            Expect.Same(Unit.Of(second), last.Target, "the target while it is in the game");
            Expect.Same(Unit.Of(first), last.Previous!.Target, "and the earlier order's");
            Unit.Of(first)!.Kill();
            Expect.Same(Unit.Of(first), last.Previous!.Target, "a dead target is still in the game");
            Unit.Of(first)!.Remove();
            Unit.Of(second)!.Remove();
            Expect.True(last.Target == null, "null once it has ended");
            Expect.True(last.Previous!.Target == null, "and for the earlier order");
            world.Orders.Clear();
            Expect.True(!unit.Reissue(), "not given again");
            Expect.Equal(0, world.Orders.Count, "no order given");
        }

        /// <summary>A spell order whose spell was cast is done: Reissue does not cast it again.</summary>
        public static void SpellDone(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0);
            world.PlayerOrdersOn(unit.Handle, "holybolt", other);
            Inbound.SpellEffect(unit.Handle, ObjectTypes.FourCC("AHhb"), other, 0f, 0f);
            world.Orders.Clear();
            Expect.True(!unit.Reissue(), "not cast again");
            Expect.Equal(0, world.Orders.Count, "no order given");
        }

        /// <summary>A potion drunk on the way to a cast does not make the cast done: its effect comes while the unit carries out the item's order.</summary>
        public static void PotionOnTheWay(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0);
            world.PlayerOrdersOn(unit.Handle, "holybolt", other);
            world.PlayerOrdersId(unit.Handle, 852008, OrderKind.None);
            Inbound.SpellEffect(unit.Handle, ObjectTypes.FourCC("AIh1"), null, 0f, 0f);
            world.Orders.Clear();
            Expect.True(unit.Reissue(), "cast again");
            Expect.Equal("target holybolt", string.Join(", ", world.Orders.ToArray()), "the spell given again");
        }

        /// <summary>The order the game gives back when a stun ends, the same as the one before it, is not heard and not kept again.</summary>
        public static void AfterStun(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            var move = unit.LastOrder;
            TestLog.Lines.Clear();
            world.SetQueued(unit.Handle, 1);
            world.PlayerOrdersId(unit.Handle, 851973, OrderKind.Target);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            ExpectLog(new string[0], "the move given back is not heard");
            Expect.Same(move, unit.LastOrder, "and not kept again");
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            Expect.Equal(4, TestLog.Lines.Count, "the same move given after that is heard");
        }

        /// <summary>An idle unit's stun gives no order back at its end (its stunned order counts 1, seen 11-05), so the same order after it is heard.</summary>
        public static void AfterIdleStun(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            world.PlayerOrdersId(unit.Handle, 851973, OrderKind.Target);
            TestLog.Lines.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            Expect.Equal(4, TestLog.Lines.Count, "heard");
        }

        /// <summary>A different order after a stun is heard.</summary>
        public static void AfterStunOther(FakeWorld world)
        {
            var unit = Arena(world, out _);
            world.PlayerOrders(unit.Handle, Orders.Move, 100f, 200f);
            world.PlayerOrdersId(unit.Handle, 851973, OrderKind.Target);
            TestLog.Lines.Clear();
            world.PlayerOrders(unit.Handle, Orders.Move, 300f, 200f);
            Expect.Equal(4, TestLog.Lines.Count, "heard");
            Expect.Near(300f, unit.LastOrder!.X, "and kept");
        }

        /// <summary>CurrentOrder names what the game says the unit does now; "" when idle.</summary>
        public static void Current(FakeWorld world)
        {
            var unit = Arena(world, out _);
            Expect.Equal("", unit.CurrentOrder, "idle");
            world.PlayerOrders(unit.Handle, Orders.Move, 1f, 1f);
            Expect.Equal("move", unit.CurrentOrder, "moving");
            unit.Stop();
            Expect.Equal("", unit.CurrentOrder, "idle after a stop");
        }

        /// <summary>An order given by its id goes to the game with its place or target, is recorded by the fake as the order's name (or its number when the fake knows none), answers what the game answers, and fires the order event with its kind and id.</summary>
        public static void ById(FakeWorld world)
        {
            var unit = Arena(world, out var game);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlaceUnit(other, 300f, 400f);

            Expect.True(unit.Order(851974), "taken, with no place and no target");
            var none = game.Heard!;
            Expect.True(none.Kind == OrderKind.None, "no place and no target");
            Expect.Equal(851974, none.Id, "the id");
            Expect.Equal(851974, world.CurrentOrderOf(unit.Handle), "the unit's order");

            Expect.True(unit.OrderAt(852092, 10f, 20f), "taken, at a place");
            var place = game.Heard!;
            Expect.True(place.Kind == OrderKind.Place, "a place order");
            Expect.Equal(852092, place.Id, "the place order's id");
            Expect.Near(10f, place.X, "its X");
            Expect.Near(20f, place.Y, "its Y");

            Expect.True(unit.OrderOn(851983, Unit.Of(other)!), "taken, on a unit");
            var target = game.Heard!;
            Expect.True(target.Kind == OrderKind.Target, "a target order");
            Expect.Equal(851983, target.Id, "the target order's id");
            Expect.Same(Unit.Of(other), target.Target, "the target");

            Expect.Equal("id 851974, point id holybolt, target id attack", string.Join(", ", world.Orders.ToArray()), "the calls recorded");
            Expect.Equal(2, world.OrderPoints.Count, "the place");
            Expect.Equal(1, world.OrderTargets.Count, "the target");
            Expect.Near(20f, world.OrderPoints[1], "the place's y");

            world.OrderAnswer = false;
            TestLog.Lines.Clear();
            Expect.True(!unit.Order(851974), "refused");
            Expect.True(!unit.OrderAt(852092, 1f, 2f), "refused at a place");
            Expect.True(!unit.OrderOn(851983, Unit.Of(other)!), "refused on a unit");
            ExpectLog(new string[0], "no order event for a refused order");
        }

        /// <summary>An order by its id does nothing, and gives false, once the unit is gone, or the target of a target order is.</summary>
        public static void ByIdGone(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var gone = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var goneUnit = Unit.Of(gone)!;
            world.VanishUnit(gone);
            world.Advance(0.3f);
            Expect.True(goneUnit.IsGone, "the target is gone");
            world.Orders.Clear();

            Expect.True(!unit.OrderOn(851983, goneUnit), "no order on a gone target");
            Expect.Equal(0, world.Orders.Count, "nothing given for a gone target");

            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var self = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.VanishUnit(self.Handle);
            world.Advance(0.3f);
            Expect.True(self.IsGone, "the unit is gone");
            Expect.True(!self.Order(851974), "no order from a gone unit");
            Expect.True(!self.OrderAt(851974, 1f, 2f), "no order at a place from a gone unit");
            Expect.True(!self.OrderOn(851974, Unit.Of(other)!), "no order on a target from a gone unit");
            Expect.Equal(0, world.Orders.Count, "nothing given");
        }

        /// <summary>Orders.NameOf gives the game's string of an order id, the type's four characters for a building's, and "" for one with no string.</summary>
        public static void NameOfId(FakeWorld world)
        {
            Expect.Equal("holybolt", Orders.NameOf(852092), "a spell's order");
            Expect.Equal("move", Orders.NameOf(851986), "a base order");
            Expect.Equal("hhou", Orders.NameOf(ObjectTypes.FourCC("hhou")), "a building's");
            Expect.Equal("", Orders.NameOf(851974), "an id with no string");
        }

        /// <summary>
        /// A queued order on an idle unit starts at once, with its event; on a busy unit it waits, with no event, and the fake keeps
        /// it in the unit's queue in order, with its kind, id, name, place and target, whether by string or by id. Each call is
        /// recorded as "queue point", "queue target" or "queue immediate" and the order's name (or its number, for one the fake
        /// has no name for), with the place in OrderPoints and the target in OrderTargets. A string the game has no id for gives
        /// false and no call; a refused order is not queued and fires nothing.
        /// </summary>
        public static void Queued(FakeWorld world)
        {
            var unit = Arena(world, out var game);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlaceUnit(other, 300f, 400f);

            Expect.True(unit.QueueAt(Orders.Move, 10f, 20f), "taken on an idle unit");
            var first = game.Heard!;
            Expect.Equal(851986, first.Id, "it starts at once: its id");
            Expect.True(first.Kind == OrderKind.Place, "as a place order");
            Expect.Near(10f, first.X, "its X");
            Expect.True(!first.IsQueued, "with nothing queued after it");
            Expect.Equal(851986, world.CurrentOrderOf(unit.Handle), "it is the unit's order");
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "and nothing waits");

            world.Advance(0.0f);
            Expect.True(unit.QueueAt(Orders.Attack, 30f, 40f), "queued at a place");
            Expect.Equal(851983, world.CurrentOrderOf(unit.Handle), "a queued order starts at once");
            Expect.Near(30f, game.Heard!.X, "with its event");
            Expect.True(game.Heard!.IsQueued, "told as one with an order behind it");
            Expect.Equal(851986, world.QueueOf(unit.Handle)[0].Id, "the order it was on waits behind");

            Expect.True(unit.QueueOn(Orders.Attack, Unit.Of(other)!), "queued on a unit");
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "an attack on a unit drops what it would put behind");
            Expect.True(unit.Queue(Orders.HoldPosition), "queued with no place and no target");
            Expect.Equal(851983, world.CurrentOrderOf(unit.Handle), "a queued hold ends at once, and the order comes back");
            Expect.Same(Unit.Of(other), game.Heard!.Target, "with its event");
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "nothing waits");
            Expect.True(unit.QueueAt(852092, 50f, 60f), "queued at a place by id");
            Expect.True(unit.QueueOn(851971, Unit.Of(other)!), "queued on a unit by id");
            Expect.True(unit.Queue(851974), "queued by an id with no string");

            var queue = world.QueueOf(unit.Handle);
            Expect.Equal(3, queue.Length, "three wait");
            Expect.Equal(851971, queue[0].Id, "the one put behind last comes back first");
            Expect.True(queue[0].Kind == OrderKind.Target, "kind");
            Expect.Same(Unit.Of(other), queue[0].Target, "its target");
            Expect.Near(300f, queue[0].X, "its target's X");
            Expect.Near(400f, queue[0].Y, "its target's Y");
            Expect.True(queue[0].IsQueued, "more wait after it");
            Expect.Equal(852092, queue[1].Id, "then the one by id");
            Expect.Equal("holybolt", queue[1].Name, "named");
            Expect.True(queue[1].Kind == OrderKind.Place, "a place order");
            Expect.Near(60f, queue[1].Y, "its Y");
            Expect.Equal(851983, queue[2].Id, "the attack last");
            Expect.True(!queue[2].IsQueued, "and nothing after it");
            Expect.Equal(851974, world.CurrentOrderOf(unit.Handle), "the last queued is the unit's order");

            Expect.Equal(
                "queue point move, queue point attack, queue target attack, queue immediate holdposition, queue point holybolt, queue target smart, queue immediate 851974",
                string.Join(", ", world.Orders.ToArray()),
                "the calls recorded");
            Expect.Equal(6, world.OrderPoints.Count, "three places");
            Expect.Equal(2, world.OrderTargets.Count, "two targets");
            Expect.Near(60f, world.OrderPoints[5], "the last place's y");

            world.Orders.Clear();
            Expect.True(!unit.Queue("nosuchorder"), "a string the game has no id for");
            Expect.True(!unit.QueueAt("nosuchorder", 1f, 2f), "at a place");
            Expect.True(!unit.QueueOn("nosuchorder", Unit.Of(other)!), "on a unit");
            Expect.Equal(0, world.Orders.Count, "gives no call to the game");

            world.OrderAnswer = false;
            Expect.True(!unit.Queue(Orders.HoldPosition), "refused");
            Expect.True(!unit.QueueAt(Orders.Move, 1f, 2f), "refused at a place");
            Expect.True(!unit.QueueOn(Orders.Attack, Unit.Of(other)!), "refused on a unit");
            Expect.Equal(3, world.QueueOf(unit.Handle).Length, "a refused order is not queued");
            Expect.Equal(3, world.Orders.Count, "but the call is recorded");
            world.OrderAnswer = true;

            var idle = (OrderedUnit)Unit.Of(world.NewUnit(OrderedType, slot: 0))!;
            TestLog.Lines.Clear();
            world.OrderAnswer = false;
            Expect.True(!idle.QueueAt(Orders.Move, 1f, 2f), "refused on an idle unit");
            world.OrderAnswer = true;
            Expect.Equal(0, world.CurrentOrderOf(idle.Handle), "it does not start");
            ExpectLog(new string[0], "and fires nothing");
        }

        /// <summary>Queued orders do nothing, and give false, once the unit is gone, or the target of a target order is; ClearOrders does nothing for a gone unit.</summary>
        public static void QueuedGone(FakeWorld world)
        {
            var unit = Arena(world, out _);
            var gone = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var goneUnit = Unit.Of(gone)!;
            world.VanishUnit(gone);
            world.Advance(0.3f);
            Expect.True(goneUnit.IsGone, "the target is gone");
            world.Orders.Clear();

            Expect.True(!unit.QueueOn(Orders.Attack, goneUnit), "no order on a gone target");
            Expect.True(!unit.QueueOn(851983, goneUnit), "nor by id");
            Expect.Equal(0, world.Orders.Count, "nothing given for a gone target");

            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var self = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.VanishUnit(self.Handle);
            world.Advance(0.3f);
            Expect.True(self.IsGone, "the unit is gone");
            Expect.True(!self.Queue(Orders.Stop), "no queued order from a gone unit");
            Expect.True(!self.QueueAt(Orders.Move, 1f, 2f), "no queued order at a place from a gone unit");
            Expect.True(!self.QueueOn(Orders.Attack, Unit.Of(other)!), "no queued order on a target from a gone unit");
            Expect.True(!self.Queue(851974), "nor by id");
            Expect.True(!self.QueueAt(851986, 1f, 2f), "nor by id at a place");
            Expect.True(!self.QueueOn(851983, Unit.Of(other)!), "nor by id on a target");
            self.ClearOrders();
            self.ClearOrders(true);
            Expect.Equal(0, world.Orders.Count, "nothing given");
        }

        /// <summary>ClearOrders(true) empties a unit's queue and leaves its current order; ClearOrders() also ends the current order (it reads 0), with no order event. Each call is recorded as "clear queued" or "clear". An order not queued replaces the current order and drops the queue.</summary>
        public static void ClearQueue(FakeWorld world)
        {
            var unit = Arena(world, out var game);
            unit.OrderAt(Orders.Move, 1f, 2f);
            unit.QueueAt(Orders.Move, 3f, 4f);
            unit.QueueAt(Orders.Attack, 4f, 5f);
            Expect.Equal(2, world.QueueOf(unit.Handle).Length, "two wait");
            unit.ClearOrders();
            unit.OrderAt(Orders.Move, 1f, 2f);
            unit.QueueAt(Orders.Move, 3f, 4f);
            unit.QueueAt(Orders.Move, 4f, 5f);
            world.Orders.Clear();
            TestLog.Lines.Clear();

            unit.ClearOrders(true);
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "the queue is empty");
            Expect.Equal(851986, world.CurrentOrderOf(unit.Handle), "the current order stays");
            Expect.Equal("move", unit.CurrentOrder, "as the unit reads it");

            unit.QueueAt(Orders.Move, 5f, 6f);
            Expect.Equal(1, world.QueueOf(unit.Handle).Length, "one waits again");
            TestLog.Lines.Clear();
            unit.ClearOrders();
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "cleared: no queue");
            Expect.Equal(0, world.CurrentOrderOf(unit.Handle), "and no current order");
            Expect.Equal("", unit.CurrentOrder, "idle");
            ExpectLog(new string[0], "no order event");
            Expect.Equal("clear queued, queue point move, clear", string.Join(", ", world.Orders.ToArray()), "the calls recorded");

            unit.QueueAt(Orders.Move, 7f, 8f);
            Expect.Equal(851986, world.CurrentOrderOf(unit.Handle), "an idle unit starts the next at once");
            unit.QueueAt(Orders.Move, 9f, 10f);
            unit.QueueAt(Orders.Move, 11f, 12f);
            Expect.Equal(2, world.QueueOf(unit.Handle).Length, "two wait");
            Expect.True(unit.OrderAt(Orders.Attack, 13f, 14f), "an order not queued");
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "drops the queue");
            Expect.Equal(851983, world.CurrentOrderOf(unit.Handle), "and is the current order");
            Expect.True(!game.Heard!.IsQueued, "told as one with nothing queued after it");

            unit.QueueAt(Orders.Move, 15f, 16f);
            unit.Order(Orders.HoldPosition);
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "an order with no place drops it too");
            unit.QueueAt(Orders.Move, 17f, 18f);
            Expect.Equal(0, world.QueueOf(unit.Handle).Length, "queued on a unit holding its position, which reads 0, it starts at once");
            Expect.Equal(851986, world.CurrentOrderOf(unit.Handle), "and is its order");

            var enemy = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.PlaceUnit(enemy, 500f, 600f);
            unit.OrderAt(Orders.Move, 19f, 20f);
            world.SlayUnit(enemy);
            Expect.True(!unit.QueueOn(Orders.Smart, Unit.Of(enemy)!), "smart on a dead unit is refused");
            Expect.True(unit.QueueOn(Orders.Attack, Unit.Of(enemy)!), "an attack on a dead unit is taken");
            Expect.True(game.Heard!.Kind == OrderKind.Place, "as an attack-move");
            Expect.Near(500f, game.Heard!.X, "to its place");
            Expect.Equal(1, world.QueueOf(unit.Handle).Length, "with the order behind kept");
        }

        /// <summary>An order given inside an order reaction runs its reactions nested; past 16 deep it is reported and runs nothing.</summary>
        public static void Nested(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h0ns"), () => new NestingUnit());
            var unit = (NestingUnit)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h0ns"), slot: 0))!;
            world.PlayerOrders(unit.Handle, Orders.Move, 0f, 0f);
            Expect.Equal(16, unit.Heard, "16 reactions, one for each depth");
            Expect.Equal(1, world.Logged.Count, "one line logged");
            Expect.True(world.Logged[0].StartsWith("Moonwell: Moonwell.Orders"), "reported: " + world.Logged[0]);
        }
    }
}
