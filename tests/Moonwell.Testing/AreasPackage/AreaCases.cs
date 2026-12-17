using System;
using System.Collections.Generic;
using Moonwell.Engine;

namespace Moonwell.Testing
{
    /// <summary>Cases for areas: units entering, staying in and leaving, on the fake game.</summary>
    public static class AreaCases
    {
        /// <summary>Installs the package on a fake world with no World Editor regions and returns it.</summary>
        private static FakeAreaWorld Fresh()
        {
            var fake = new FakeAreaWorld();
            AreaSystem.Install(fake, new string[0], new float[0]);
            return fake;
        }

        /// <summary>An area added and ended in one instant ends its own first sweep without the never-ran report: no line of the map named its scope.</summary>
        public static void EndedAsAddedIsQuiet(FakeWorld world)
        {
            Fresh();
            var area = new LogArea(Square(), 1f);
            Game.Instance.Add(area);
            area.End();
            Expect.True(area.HasEnded, "the area has ended");
            Expect.Equal(0, ScopeCases.NeverRanReports(world), "the reports: " + string.Join(" | ", world.Logged));
        }

        /// <summary>A pooled class that logs its OnCreated.</summary>
        private sealed class Pooled : Unit
        {
            protected override void OnCreated() => TestLog.Lines.Add("created");
        }

        /// <summary>A pooled class whose OnCreated makes a unit of the type in Inner (0 for none) at the same place.</summary>
        private sealed class Maker : Unit
        {
            public static int Inner;

            protected override void OnCreated()
            {
                TestLog.Lines.Add("created");
                if (Inner != 0)
                {
                    var type = Inner;
                    Inner = 0;
                    Unit.Create(type, Player.Get(1), 120.0f, 120.0f, Game.Instance);
                }
            }
        }

        /// <summary>A second pooled class, which the first one's OnCreated makes.</summary>
        private sealed class Inner : Unit
        {
            protected override void OnCreated() => TestLog.Lines.Add("inner");
        }

        /// <summary>Logs the map's OnUnitCreated, and listens for orders and owner changes, as a map that makes the pool's units take part in them.</summary>
        private sealed class PoolWatch : GameComponent
        {
            /// <summary>A type the map makes a unit of in its next OnUnitCreated, once; 0 for none.</summary>
            public static int MakeNext;

            public override void OnUnitCreated(Unit createdUnit)
            {
                TestLog.Lines.Add("unitCreated");
                if (MakeNext != 0)
                {
                    var type = MakeNext;
                    MakeNext = 0;
                    Unit.Create(type, Player.Get(1), 120.0f, 120.0f, Game.Instance);
                }
            }

            public override void OnUnitOrdered(Order order) => TestLog.Lines.Add("ordered");

            public override void OnUnitOwnerChanged(Unit unit, Player previous) => TestLog.Lines.Add("owner changed");
        }

        private static LogArea PoolSetup(FakeWorld world, string label = "")
        {
            TestLog.Lines.Clear();
            SimulatedAreaWorld.Install(world);
            var footman = ObjectTypes.FourCC("hfoo");
            ObjectTypes.Unit(footman, () => new Pooled());
            ObjectTypes.Pooled(footman);

            // The fake makes a unit with no life, which the pool would give out dead and so with no place: note a footman's as the game makes it.
            var model = world.NewUnit(footman, slot: 0);
            world.SetMaxLife(model, 420.0f);
            world.SetLife(model, 420.0f);
            UnitPool.Made(footman, model);
            world.MoveUnit(model, 5000.0f, 5000.0f);
            Game.Instance.Add(new PoolWatch());
            var area = new LogArea(Square());
            area.WhenEntered = unit => TestLog.Lines.Add("entered" + label);
            area.WhenLeft = unit => TestLog.Lines.Add("left" + label);
            Game.Instance.Add(area);
            world.Advance(0.1f);
            return area;
        }

        /// <summary>A pooled unit given out inside its area, whose OnCreated makes another unit (pooled kept inside, or never pooled): both enter once.</summary>
        public static void PooledUnitMakingAnotherUnit(FakeWorld world)
        {
            PoolSetup(world);
            var maker = ObjectTypes.FourCC("hpea");
            var footman = ObjectTypes.FourCC("hfoo");
            ObjectTypes.Unit(maker, () => new Maker());
            ObjectTypes.Pooled(maker);
            var model = world.NewUnit(maker, slot: 0);
            world.SetMaxLife(model, 420.0f);
            world.SetLife(model, 420.0f);
            UnitPool.Made(maker, model);
            world.MoveUnit(model, 5000.0f, 5000.0f);
            var first = Unit.Create(maker, Player.Get(0), 100.0f, 100.0f, Game.Instance);
            world.Advance(0.1f);
            first.Remove();
            world.Advance(0.1f);
            TestLog.Lines.Clear();
            Maker.Inner = footman;
            var again = Unit.Create(maker, Player.Get(0), 110.0f, 110.0f, Game.Instance);
            Expect.Same(first.Handle, again.Handle, "the kept unit given out");
            world.Advance(0.1f);
            world.Advance(1.0f);
            var heard = Heard().Split(", ");
            Expect.Equal(2, Array.FindAll(heard, line => line == "entered").Length, "the outer and the inner unit enter once each: " + string.Join(", ", heard));
        }

        /// <summary>A pooled unit given out inside its area, while the map's OnUnitCreated makes another unit: both enter once.</summary>
        public static void PooledUnitWhileTheMapMakesAnother(FakeWorld world)
        {
            PoolSetup(world);
            KeptInside(world);
            PoolWatch.MakeNext = ObjectTypes.FourCC("hfoo");
            Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 110.0f, 110.0f, Game.Instance);
            world.Advance(0.1f);
            world.Advance(1.0f);
            var heard = Heard().Split(", ");
            Expect.Equal(2, Array.FindAll(heard, line => line == "entered").Length, "both enter once each: " + string.Join(", ", heard));
        }

        /// <summary>A second area over the same square, whose lines end in B.</summary>
        private static LogArea SecondArea(FakeWorld world)
        {
            var area = new LogArea(Square());
            area.WhenEntered = unit => TestLog.Lines.Add("enteredB");
            area.WhenLeft = unit => TestLog.Lines.Add("leftB");
            Game.Instance.Add(area);
            world.Advance(0.1f);
            return area;
        }

        /// <summary>Makes a pooled unit inside the area and ends it, so it is kept inside; gives its handle.</summary>
        private static unit KeptInside(FakeWorld world)
        {
            var footman = ObjectTypes.FourCC("hfoo");
            var first = Unit.Create(footman, Player.Get(0), 100.0f, 100.0f, Game.Instance);
            world.Advance(0.1f);
            first.Remove();
            world.Advance(0.1f);
            TestLog.Lines.Clear();
            return first.Handle;
        }

        private static string Heard()
        {
            var lines = string.Join(", ", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            return lines;
        }

        /// <summary>Two areas over the unit's place: it enters both, in the order they were added, once each.</summary>
        public static void PooledUnitGivenOutIntoTwoAreas(FakeWorld world)
        {
            PoolSetup(world, "A");
            SecondArea(world);
            KeptInside(world);
            Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(1), 110.0f, 110.0f, Game.Instance);
            Expect.Equal("created, unitCreated", Heard(), "nothing of the areas inside the call");
            world.Advance(0.1f);
            Expect.Equal("enteredA, enteredB", Heard(), "each area once, after the call");
            world.Advance(1.0f);
            Expect.Equal("", Heard(), "and no second");
        }

        /// <summary>A unit given out and ended again before the late check does not enter; one killed does not either.</summary>
        public static void PooledUnitGivenOutAndEndedBeforeTheCheck(FakeWorld world)
        {
            PoolSetup(world);
            KeptInside(world);
            var footman = ObjectTypes.FourCC("hfoo");
            var again = Unit.Create(footman, Player.Get(1), 110.0f, 110.0f, Game.Instance);
            again.Remove();
            world.Advance(0.1f);
            Expect.Equal("created, unitCreated", Heard(), "ended at once: no enter, and no leave");
            var third = Unit.Create(footman, Player.Get(1), 110.0f, 110.0f, Game.Instance);
            Expect.Same(again.Handle, third.Handle, "kept again, given out again");
            third.Kill();
            world.Advance(0.1f);
            Expect.Equal("created, unitCreated", Heard(), "killed at once: no enter");
        }

        /// <summary>An area whose Accepts refuses the unit does not hear of it.</summary>
        public static void PooledUnitGivenOutRefusedByAccepts(FakeWorld world)
        {
            var area = PoolSetup(world);
            KeptInside(world);
            area.Accept = unit => false;
            Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(1), 110.0f, 110.0f, Game.Instance);
            world.Advance(1.0f);
            Expect.Equal("created, unitCreated", Heard(), "refused");
        }

        /// <summary>A pooled unit made again inside an area, which was away when it was kept: the game tells its entry after the move, so OnCreated, OnUnitCreated and the area's OnUnitEntered run once each, in that order, and nothing of the stop and owner change that give it out.</summary>
        public static void PooledUnitGivenOutIntoAnArea(FakeWorld world)
        {
            PoolSetup(world);
            var footman = ObjectTypes.FourCC("hfoo");
            var first = Unit.Create(footman, Player.Get(0), 1000.0f, 1000.0f, Game.Instance);
            world.Advance(0.1f);
            first.Remove();
            world.Advance(0.1f);
            TestLog.Lines.Clear();
            var second = Unit.Create(footman, Player.Get(1), 100.0f, 100.0f, Game.Instance);
            Expect.Same(first.Handle, second.Handle, "the kept unit given out");
            world.Advance(0.1f);
            Expect.Equal("created, unitCreated, entered", string.Join(", ", TestLog.Lines.ToArray()), "once each, in order");
        }

        /// <summary>A pooled unit kept inside an area and given out again inside it: it left when it ended and enters when it is made again.</summary>
        public static void PooledUnitGivenOutIntoTheSameArea(FakeWorld world)
        {
            PoolSetup(world);
            var footman = ObjectTypes.FourCC("hfoo");
            var first = Unit.Create(footman, Player.Get(0), 100.0f, 100.0f, Game.Instance);
            world.Advance(0.1f);
            TestLog.Lines.Clear();
            first.Remove();
            world.Advance(0.1f);
            var ended = string.Join(", ", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            var second = Unit.Create(footman, Player.Get(1), 110.0f, 110.0f, Game.Instance);
            Expect.Same(first.Handle, second.Handle, "the kept unit given out");
            world.Advance(0.1f);
            Expect.Equal("left", ended, "it left when it ended");
            Expect.Equal("created, unitCreated, entered", string.Join(", ", TestLog.Lines.ToArray()), "and enters once when made again");
        }

        /// <summary>A rect from (0, 0) to (256, 256).</summary>
        private static AreaShape Square()
        {
            return AreaShape.Rect(Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(256f, 256f)));
        }

        /// <summary>Makes a unit of the game at a place and takes it in; a hero when asked.</summary>
        private static Unit UnitAt(FakeWorld world, float x, float y, bool hero = false)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC(hero ? "Hpal" : "hfoo"), 0, hero);
            world.MoveUnit(handle, x, y);
            return Unit.Of(handle)!;
        }

        /// <summary>Adds a labelled area to the game and lets its first, 0 second timer run.</summary>
        private static LogArea Added(FakeWorld world, LogArea area)
        {
            Game.Instance.Add(area);
            world.Advance(0f);
            return area;
        }

        /// <summary>Fails unless the area's log is exactly these lines.</summary>
        private static void ExpectLog(LogArea area, string[] expected, string what)
        {
            var actual = string.Join(", ", area.Log.ToArray());
            Expect.Equal(string.Join(", ", expected), actual, what);
        }

        /// <summary>A unit enters, stays three ticks of a second and leaves: the reactions run in that order, and Since is 3 at the last tick.</summary>
        public static void EnterStayLeave(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square(), 1f));
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            Expect.True(!area.Has(unit), "not inside yet");
            Expect.Near(0f, area.Since(unit), "Since is 0 while not inside");
            fake.Enter(fake.Regions[0], unit.Handle);
            Expect.True(area.Has(unit), "inside after the enter event");
            world.Advance(1f);
            world.Advance(1f);
            world.Advance(1f);
            fake.Leave(fake.Regions[0], unit.Handle);
            ExpectLog(area, new[] { "entered a", "stays a", "stays a", "stays a", "left a" }, "the reactions in order");
            Expect.Near(1f, area.SinceAtStay[0], "Since at the first tick");
            Expect.Near(3f, area.SinceAtStay[2], "Since at the last tick");
            Expect.True(!area.Has(unit), "outside after the leave event");
            Expect.Near(0f, area.Since(unit), "Since is 0 again");
            world.Advance(2f);
            Expect.Equal(5, area.Log.Count, "nothing runs after the unit left");
        }

        /// <summary>With RecheckAccepts off, Accepts decides as a unit comes inside: a footman is refused, a hero accepted, and the footman enters at its next enter event once the area accepts it (with it on, the default, the place check asks again: audit.areas.recheck-*).</summary>
        public static void Accepts(FakeWorld world)
        {
            var fake = Fresh();
            var area = new LogArea(Square());
            area.SetRecheck(false);
            Added(world, area);
            area.Accept = u => u is Hero;
            var footman = UnitAt(world, 10f, 10f);
            var hero = UnitAt(world, 20f, 20f, true);
            area.Labels[footman] = "f";
            area.Labels[hero] = "h";
            fake.Enter(fake.Regions[0], footman.Handle);
            fake.Enter(fake.Regions[0], hero.Handle);
            ExpectLog(area, new[] { "entered h" }, "only the hero entered");
            Expect.True(!area.Has(footman), "the footman is not inside");
            area.Accept = null;
            world.Advance(1f);
            Expect.True(!area.Has(footman), "nothing asks again by itself");
            fake.Enter(fake.Regions[0], footman.Handle);
            ExpectLog(area, new[] { "entered h", "entered f" }, "the footman at its next enter event");
        }

        /// <summary>Units inside when the area is added enter after its 0 second timer, in Moonwell's order of units and not the game's.</summary>
        public static void AlreadyInside(FakeWorld world)
        {
            var fake = Fresh();
            var first = UnitAt(world, 10f, 10f);
            var second = UnitAt(world, 20f, 20f);
            var outside = UnitAt(world, 900f, 900f);
            fake.Stand(second.Handle, 20f, 20f);
            fake.Stand(first.Handle, 10f, 10f);
            fake.Stand(outside.Handle, 900f, 900f);
            var area = new LogArea(Square());
            area.Labels[first] = "first";
            area.Labels[second] = "second";
            Game.Instance.Add(area);
            fake.Regions[0].Inside.Add(second.Handle);
            fake.Regions[0].Inside.Add(first.Handle);
            Expect.Equal(0, area.Log.Count, "nothing enters before the 0 second timer");
            world.Advance(0f);
            ExpectLog(area, new[] { "entered first", "entered second" }, "in the order of KnownUnits.Live");
            Expect.Equal(2, area.Units.Count, "two units inside");
            Expect.Same(first, area.Units[0], "the first entered is first");
        }

        /// <summary>
        /// A unit inside when the area is added enters although it stands in the area's top-right cell, beyond the last whole
        /// cell of the area's bounds: the first sweep looks at every cell the area touches.
        /// </summary>
        public static void AlreadyInsideEdge(FakeWorld world)
        {
            var fake = Fresh();
            var corner = UnitAt(world, 98f, 98f);
            fake.Stand(corner.Handle, 98f, 98f);
            var area = new LogArea(AreaShape.Rect(Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(100f, 100f))));
            area.Labels[corner] = "corner";
            Game.Instance.Add(area);
            fake.Regions[0].Inside.Add(corner.Handle);
            world.Advance(0f);
            ExpectLog(area, new[] { "entered corner" }, "the unit in the top-right cell");
        }

        /// <summary>A unit the sweep and an enter event both find enters once, whichever comes first.</summary>
        public static void SweepAndEvent(FakeWorld world)
        {
            var fake = Fresh();
            var early = UnitAt(world, 10f, 10f);
            var late = UnitAt(world, 20f, 20f);
            fake.Stand(early.Handle, 10f, 10f);
            fake.Stand(late.Handle, 20f, 20f);
            var area = new LogArea(Square());
            area.Labels[early] = "early";
            area.Labels[late] = "late";
            Game.Instance.Add(area);
            var made = fake.Regions[0];
            made.Inside.Add(early.Handle);
            made.Inside.Add(late.Handle);
            fake.Enter(made, early.Handle);
            world.Advance(0f);
            fake.Enter(made, late.Handle);
            ExpectLog(area, new[] { "entered early", "entered late" }, "each once");
        }

        /// <summary>A unit that dies inside leaves; a hero revived inside enters again, and one that is not a hero is not entered again by anything.</summary>
        public static void Death(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var hero = UnitAt(world, 10f, 10f, true);
            var footman = UnitAt(world, 20f, 20f);
            area.Labels[hero] = "h";
            area.Labels[footman] = "f";
            fake.Enter(fake.Regions[0], hero.Handle);
            fake.Enter(fake.Regions[0], footman.Handle);
            fake.NoPlace.Add(hero.Handle);
            fake.NoPlace.Add(footman.Handle);
            fake.Die(hero.Handle);
            fake.Die(footman.Handle);
            ExpectLog(area, new[] { "entered h", "entered f", "left h", "left f" }, "both left");
            world.Advance(1f);
            Expect.Equal(4, area.Log.Count, "a corpse does not come back by itself");
            fake.NoPlace.Remove(hero.Handle);
            fake.Revive(hero.Handle);
            ExpectLog(area, new[] { "entered h", "entered f", "left h", "left f", "entered h" }, "the hero entered again");
            Expect.True(area.Has(hero), "the hero is inside");
            fake.Revive(footman.Handle);
            Expect.Equal(5, area.Log.Count, "a revive of a unit that is still dead does nothing");
            fake.Leave(fake.Regions[0], hero.Handle);
            fake.Die(hero.Handle);
            fake.Revive(hero.Handle);
            Expect.Equal(6, area.Log.Count, "left, died and revived outside: no enter");
            Expect.True(!area.Has(hero), "the hero stays outside");
        }

        /// <summary>A unit removed from the game while inside leaves once, through the ending hook.</summary>
        public static void Removed(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square(), 1f));
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            fake.Enter(fake.Regions[0], unit.Handle);
            unit.Remove();
            ExpectLog(area, new[] { "entered a", "left a" }, "left once");
            world.Advance(2f);
            Expect.Equal(2, area.Log.Count, "no stay after");
            Expect.Equal(0, area.Units.Count, "nothing inside");
        }

        /// <summary>Ending an area with two units inside lets both leave in the order they entered, destroys the region, and nothing later reaches a reaction.</summary>
        public static void AreaEnds(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square(), 1f));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            var c = UnitAt(world, 30f, 30f);
            area.Labels[a] = "a";
            area.Labels[b] = "b";
            area.Labels[c] = "c";
            var made = fake.Regions[0];
            fake.Enter(made, b.Handle);
            fake.Enter(made, a.Handle);
            area.End();
            ExpectLog(area, new[] { "entered b", "entered a", "left b", "left a" }, "both left in entering order");
            Expect.True(made.Destroyed, "the region is destroyed");
            Expect.True(area.HasEnded, "the area ended");
            fake.Enter(made, c.Handle);
            fake.Leave(made, a.Handle);
            fake.Die(b.Handle);
            fake.Revive(b.Handle);
            world.Advance(3f);
            Expect.Equal(4, area.Log.Count, "later events reach no reaction");
            Expect.True(!AreaTracker.Running, "the package timer is not running");
        }

        /// <summary>Ending the area from inside OnUnitEntered lets that unit leave once, and nothing runs after.</summary>
        public static void EndInsideEnter(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square(), 1f));
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            area.WhenEntered = u => area.End();
            fake.Enter(fake.Regions[0], unit.Handle);
            ExpectLog(area, new[] { "entered a", "left a" }, "entered and left once");
            world.Advance(3f);
            Expect.Equal(2, area.Log.Count, "nothing runs after");
            Expect.True(area.HasEnded, "the area ended");
        }

        /// <summary>A unit removed from inside OnUnitLeft does not leave a second time.</summary>
        public static void RemoveInsideLeft(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            area.WhenLeft = u => u.Remove();
            fake.Enter(fake.Regions[0], unit.Handle);
            fake.Leave(fake.Regions[0], unit.Handle);
            ExpectLog(area, new[] { "entered a", "left a" }, "left once");
            Expect.True(unit.HasEnded, "the unit was removed");
        }

        /// <summary>A reaction that throws is reported under the area's class name and the reaction's, and the unit stays inside.</summary>
        public static void Throwing(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 10f, 10f);
            area.WhenEntered = u => throw new InvalidOperationException("boom");
            fake.Enter(fake.Regions[0], unit.Handle);
            Expect.Equal(1, world.Logged.Count, "one line logged");
            Expect.Equal("Moonwell: LogArea.OnUnitEntered failed: boom", world.Logged[0], "the logged line");
            Expect.True(area.Has(unit), "the unit is still inside");
            area.WhenLeft = u => throw new InvalidOperationException("bang");
            fake.Leave(fake.Regions[0], unit.Handle);
            Expect.Equal("Moonwell: LogArea.OnUnitLeft failed: bang", world.Logged[1], "a throwing OnUnitLeft");
            Expect.True(!area.Has(unit), "and the unit is out");
            area.Accept = u => throw new InvalidOperationException("no");
            fake.Enter(fake.Regions[0], unit.Handle);
            Expect.Equal("Moonwell: LogArea.Accepts failed: no", world.Logged[2], "a throwing Accepts");
            Expect.True(!area.Has(unit), "refuses the unit");
        }

        /// <summary>A circle area makes the cells of the shape and no rect; a region area makes one rect and no cells; a union makes both; each region is listened to once, and the deaths once for the package.</summary>
        public static void Cells(FakeWorld world)
        {
            var fake = Fresh();
            var circle = AreaShape.Circle(new Vector2(0f, 0f), 48f);
            Game.Instance.Add(new LogArea(circle));
            var wanted = new List<float>();
            AreaCells.Of(circle, wanted);
            var made = fake.Regions[0];
            Expect.Equal(0, made.Rects.Count, "a circle adds no rect");
            Expect.Equal(8, made.Cells.Count, "a circle of radius 48 is 4 cells");
            for (var i = 0; i < wanted.Count; i++)
            {
                Expect.Near(wanted[i], made.Cells[i], "the cells are the Task 3 cells");
            }

            Expect.True(made.Listening, "the region is listened to");
            AreaSystem.Install(fake, new[] { "Shop" }, new[] { 0f, 0f, 256f, 128f });
            Game.Instance.Add(new LogArea(AreaShape.Region("Shop")));
            var shop = fake.Regions[1];
            Expect.Equal(4, shop.Rects.Count, "a region is one rect");
            Expect.Near(240f, shop.Rects[2], "its right edge: the middle of its last cell, so that the cell past 256 is not the game's");
            Expect.Near(112f, shop.Rects[3], "its top edge: the middle of its last cell");
            Expect.Equal(0, shop.Cells.Count, "a region adds no cells");
            Game.Instance.Add(new LogArea(AreaShape.Of(AreaShape.Rect(Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(64f, 64f))), circle)));
            Expect.Equal(4, fake.Regions[2].Rects.Count, "a union holds its rect");
            Expect.Equal(8, fake.Regions[2].Cells.Count, "and its circle's cells");
            Expect.True(shop.Listening && fake.Regions[2].Listening, "each region is listened to");
            Expect.Equal(1, fake.DeathListens, "the deaths are listened to once");
        }

        /// <summary>An area added without a Shape is reported as an error from OnAdded and makes no region.</summary>
        public static void NoShape(FakeWorld world)
        {
            var fake = Fresh();
            Game.Instance.Add(new ShapelessArea());
            Expect.Equal(1, world.Logged.Count, "one line logged");
            Expect.Equal("Moonwell: ShapelessArea.OnAdded failed: An area needs a Shape: set it in its constructor.", world.Logged[0], "the logged line");
            Expect.Equal(0, fake.Regions.Count, "no region was made");
            Expect.True(Game.Instance.Get<ShapelessArea>() != null, "the component stays on the game");
            Game.Instance.Get<ShapelessArea>()!.End();
            Expect.Equal(1, world.Logged.Count, "and ends without a further error");
        }

        /// <summary>An area whose constructor sets a region shape, made before the package is installed and added after, enters units as a rect area does; an unknown name is reported from OnAdded and makes no region.</summary>
        public static void RegionBeforeInstall(FakeWorld world)
        {
            AreaSystem.Uninstall();
            var area = new LogArea(AreaShape.Region("Shop"), 1f);
            var lost = new LogArea(AreaShape.Region("Bank"));
            var fake = new FakeAreaWorld();
            AreaSystem.Install(fake, new[] { "Shop" }, new[] { 0f, 0f, 256f, 128f });
            Added(world, area);
            Expect.Equal(1, fake.Regions.Count, "the region is made when the area is added");
            Expect.Near(240f, fake.Regions[0].Rects[2], "its right edge: the middle of its last cell");
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            fake.Enter(fake.Regions[0], unit.Handle);
            world.Advance(1f);
            ExpectLog(area, new[] { "entered a", "stays a" }, "it enters and stays as a rect area does");
            Expect.True(area.Contains(10f, 10f) && !area.Contains(300f, 10f), "Contains is the region's");

            Game.Instance.Add(lost);
            Expect.Equal(1, world.Logged.Count, "the unknown name is logged once");
            Expect.Equal("Moonwell: LogArea.OnAdded failed: No World Editor region is named 'Bank'.", world.Logged[0], "the logged line");
            Expect.Equal(1, fake.Regions.Count, "and no region is made for it");
        }

        /// <summary>The shape is fixed once the area is added.</summary>
        public static void FixedOnceAdded(FakeWorld world)
        {
            Fresh();
            var area = Added(world, new LogArea(Square()));
            Expect.Throws<InvalidOperationException>(() => area.SetShape(Square()), "Shape after adding");
        }

        /// <summary>Reads: Units in entering order, Has, Contains, Bounds.</summary>
        public static void Reads(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            fake.Enter(fake.Regions[0], b.Handle);
            fake.Enter(fake.Regions[0], a.Handle);
            Expect.Same(b, area.Units[0], "the first to enter is first");
            Expect.Same(a, area.Units[1], "the second to enter is second");
            Expect.True(area.Has(a) && area.Has(b), "both are inside");
            Expect.True(area.Contains(100f, 100f) && area.Contains(new Vector2(256f, 256f)), "Contains takes the shape's test");
            Expect.True(!area.Contains(257f, 100f), "and is false outside");
            Expect.True(area.Bounds == Bounds.FromCorners(new Vector2(0f, 0f), new Vector2(256f, 256f)), "Bounds are the shape's");
            world.Advance(2f);
            Expect.Near(2f, area.Since(a), "Since counts game seconds");
        }

        /// <summary>The package has one step and one check: none while no area has a unit, both when an area with a Tick has, the first area's OnUnitStays twice for the second's once, a Tick of 0.04 every 2 steps, and a Tick of 0 never.</summary>
        public static void SharedTimer(FakeWorld world)
        {
            var fake = Fresh();
            var half = Added(world, new LogArea(Square(), 0.5f));
            var one = Added(world, new LogArea(Square(), 1f));
            var fast = Added(world, new LogArea(Square(), 0.04f));
            var none = Added(world, new LogArea(Square(), 0f));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            var c = UnitAt(world, 30f, 30f);
            var d = UnitAt(world, 40f, 40f);
            Expect.True(!AreaTracker.Running, "no timer while no area has a unit");
            var owned = Game.Instance.ChildCount;
            fake.Enter(fake.Regions[0], a.Handle);
            Expect.True(AreaTracker.Running, "a timer once an area has a unit");
            Expect.Equal(owned + 2, Game.Instance.ChildCount, "two timers more, the step and the check");
            fake.Enter(fake.Regions[1], b.Handle);
            fake.Enter(fake.Regions[2], c.Handle);
            fake.Enter(fake.Regions[3], d.Handle);
            Expect.Equal(owned + 2, Game.Instance.ChildCount, "still two timers for four areas");
            world.Advance(2f);
            Expect.Equal(4, half.SinceAtStay.Count, "Tick 0.5 over 2 seconds");
            Expect.Equal(2, one.SinceAtStay.Count, "Tick 1 over 2 seconds");
            Expect.Equal(32, fast.SinceAtStay.Count, "Tick 0.04 is 2 steps: 32 in 2 seconds");
            Expect.Near(0.0625f, fast.SinceAtStay[0], "its first stay after 2 steps");
            Expect.Equal(0, none.SinceAtStay.Count, "Tick 0 never stays");
            fake.Leave(fake.Regions[0], a.Handle);
            fake.Leave(fake.Regions[1], b.Handle);
            fake.Leave(fake.Regions[2], c.Handle);
            Expect.True(AreaTracker.Running, "the fourth area still has a unit");
            fake.Leave(fake.Regions[3], d.Handle);
            Expect.True(!AreaTracker.Running, "the timer ends when no area has a unit");
            Expect.Equal(owned, Game.Instance.ChildCount, "and is not owned any more");
            world.Advance(2f);
            Expect.Equal(4, half.SinceAtStay.Count, "nothing ran after");
        }

        /// <summary>An OnUnitStays that ends both areas ends the step: the other area's stays do not run, and the package timer is gone.</summary>
        public static void StepEndsBothAreas(FakeWorld world)
        {
            var fake = Fresh();
            var first = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var second = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            first.Labels[a] = "a";
            second.Labels[b] = "b";
            fake.Enter(fake.Regions[0], a.Handle);
            fake.Enter(fake.Regions[1], b.Handle);
            first.WhenStays = u =>
            {
                first.End();
                second.End();
            };
            world.Advance(AreaTracker.Interval);
            ExpectLog(first, new[] { "entered a", "stays a", "left a" }, "the first area stays once, then ends");
            ExpectLog(second, new[] { "entered b", "left b" }, "the second ended before its stay was due");
            Expect.True(!AreaTracker.Running, "the package timer is gone");
            world.Advance(1f);
            Expect.Equal(3, first.Log.Count, "nothing runs after");
            Expect.Equal(2, second.Log.Count, "nothing runs after");
        }

        /// <summary>A unit that leaves the one area with a unit and enters the other, inside the first one's OnUnitStays: the timer stops and restarts under the step, which ends there; each area stays its unit once per due step, none twice or skipped.</summary>
        public static void StepHandsOverAndRestarts(FakeWorld world)
        {
            var fake = Fresh();
            var from = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var to = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var a = UnitAt(world, 10f, 10f);
            from.Labels[a] = "a";
            to.Labels[a] = "a";
            fake.Enter(fake.Regions[0], a.Handle);
            from.WhenStays = u =>
            {
                fake.Leave(fake.Regions[0], a.Handle);
                fake.Enter(fake.Regions[1], a.Handle);
            };
            var owned = Game.Instance.ChildCount;
            world.Advance(AreaTracker.Interval);
            ExpectLog(from, new[] { "entered a", "stays a", "left a" }, "the first area stayed once and the unit left it");
            ExpectLog(to, new[] { "entered a" }, "the unit entered the second, which is not due in the step the timer restarted in");
            Expect.True(AreaTracker.Running, "the timer runs again for the second area");
            Expect.Equal(owned, Game.Instance.ChildCount, "as one timer, the old one gone");
            world.Advance(AreaTracker.Interval);
            ExpectLog(to, new[] { "entered a", "stays a" }, "the second stays at the new timer's first step");
            world.Advance(AreaTracker.Interval * 2f);
            ExpectLog(to, new[] { "entered a", "stays a", "stays a", "stays a" }, "and at each step after");
            Expect.Equal(3, from.Log.Count, "the first has nothing more");
            fake.Leave(fake.Regions[1], a.Handle);
            Expect.True(!AreaTracker.Running, "the timer ends with the last unit");
        }

        /// <summary>The same hand-over with the unit entering the second area before it leaves the first: the timer never stops, and the second area's stay waits for the step after.</summary>
        public static void StepHandsOverAndKeepsRunning(FakeWorld world)
        {
            var fake = Fresh();
            var from = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var to = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var a = UnitAt(world, 10f, 10f);
            from.Labels[a] = "a";
            to.Labels[a] = "a";
            fake.Enter(fake.Regions[0], a.Handle);
            from.WhenStays = u =>
            {
                fake.Enter(fake.Regions[1], a.Handle);
                fake.Leave(fake.Regions[0], a.Handle);
            };
            var owned = Game.Instance.ChildCount;
            world.Advance(AreaTracker.Interval);
            ExpectLog(from, new[] { "entered a", "stays a", "left a" }, "the first area stayed once and the unit left it");
            ExpectLog(to, new[] { "entered a" }, "the unit entered the second, which is not due in the step it entered in");
            Expect.True(AreaTracker.Running, "the timer kept running");
            Expect.Equal(owned, Game.Instance.ChildCount, "as the same one timer");
            world.Advance(AreaTracker.Interval);
            ExpectLog(to, new[] { "entered a", "stays a" }, "the second stays at the next step");
            world.Advance(AreaTracker.Interval * 2f);
            ExpectLog(to, new[] { "entered a", "stays a", "stays a", "stays a" }, "and at each step after");
            Expect.Equal(3, from.Log.Count, "the first has nothing more");
        }

        /// <summary>A unit that leaves and comes back inside its OnUnitStays leaves, then enters, once, and goes last among the units inside; the other unit still stays in that step, and the unit it stays for is not run twice.</summary>
        public static void StepLeavesAndReenters(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square(), AreaTracker.Interval));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            area.Labels[a] = "a";
            area.Labels[b] = "b";
            fake.Enter(fake.Regions[0], a.Handle);
            fake.Enter(fake.Regions[0], b.Handle);
            area.WhenStays = u =>
            {
                if (u == a)
                {
                    fake.Leave(fake.Regions[0], a.Handle);
                    fake.Enter(fake.Regions[0], a.Handle);
                }
            };
            world.Advance(AreaTracker.Interval);
            ExpectLog(area, new[] { "entered a", "entered b", "stays a", "left a", "entered a", "stays b" }, "a stays, leaves and enters; b still stays in the step");
            Expect.Equal(2, area.Units.Count, "both are inside, each once");
            Expect.Same(b, area.Units[0], "b is first now");
            Expect.Same(a, area.Units[1], "a entered last");
            Expect.True(AreaTracker.Running, "the timer runs on");
            area.WhenStays = null;
            world.Advance(AreaTracker.Interval);
            Expect.Equal("stays b, stays a", string.Join(", ", new[] { area.Log[6], area.Log[7] }), "the next step stays them in the new order");
            Expect.Equal(8, area.Log.Count, "and nothing else");
        }

        /// <summary>An area counts from its own first unit: the first stay comes a Tick after it, however long the timer has been running for another area.</summary>
        public static void CountsFromFirstUnit(FakeWorld world)
        {
            var fake = Fresh();
            var early = Added(world, new LogArea(Square(), 1f));
            var late = Added(world, new LogArea(Square(), 1f));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            fake.Enter(fake.Regions[0], a.Handle);
            world.Advance(0.5f);
            fake.Enter(fake.Regions[1], b.Handle);
            world.Advance(0.5f);
            Expect.Equal(1, early.SinceAtStay.Count, "the first area stays at 1 second");
            Expect.Equal(0, late.SinceAtStay.Count, "the second has not been inside for a second");
            world.Advance(0.5f);
            Expect.Equal(1, late.SinceAtStay.Count, "the second stays a second after its unit entered");
            Expect.Near(1f, late.SinceAtStay[0], "and Since agrees");
        }

        /// <summary>A hidden unit and a loaded one leave at the next place check and enter again when they have a place; a unit that is not inside the region when it is back stays out, and a timer keeps running while only they remain.</summary>
        public static void Hidden(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var hidden = UnitAt(world, 10f, 10f);
            var loaded = UnitAt(world, 20f, 20f);
            var moved = UnitAt(world, 30f, 30f);
            var kept = UnitAt(world, 40f, 40f);
            area.Labels[hidden] = "hidden";
            area.Labels[loaded] = "loaded";
            area.Labels[moved] = "moved";
            area.Labels[kept] = "kept";
            var made = fake.Regions[0];
            fake.Enter(made, hidden.Handle);
            fake.Enter(made, loaded.Handle);
            fake.Enter(made, moved.Handle);
            fake.Enter(made, kept.Handle);
            fake.NoPlace.Add(hidden.Handle);
            fake.NoPlace.Add(loaded.Handle);
            fake.NoPlace.Add(moved.Handle);
            world.Advance(0.21875f);
            Expect.Equal(4, area.Log.Count, "nothing before the pass, 7 steps in");
            world.Advance(0.03125f);
            ExpectLog(area, new[] { "entered hidden", "entered loaded", "entered moved", "entered kept", "left hidden", "left loaded", "left moved" }, "the three leave at the pass, in entering order");
            Expect.True(area.Has(kept), "the one with a place stays");
            fake.Leave(made, kept.Handle);
            Expect.True(AreaTracker.Running, "the three away keep the timer running");
            made.Inside.Remove(moved.Handle);
            fake.NoPlace.Remove(hidden.Handle);
            fake.NoPlace.Remove(moved.Handle);
            world.Advance(0.25f);
            ExpectLog(area, new[] { "entered hidden", "entered loaded", "entered moved", "entered kept", "left hidden", "left loaded", "left moved", "left kept", "entered hidden" }, "the hidden one is back; the moved one is not inside, the loaded one has no place");
            fake.NoPlace.Remove(loaded.Handle);
            world.Advance(0.25f);
            Expect.Equal("entered loaded", area.Log[area.Log.Count - 1], "the loaded one enters at the next pass");
            Expect.Equal(10, area.Log.Count, "and nothing else");
            world.Advance(1f);
            Expect.Equal(10, area.Log.Count, "no more");
        }

        /// <summary>A unit hidden inside the area when it first meets it (at the sweep, or at an enter event) does not enter then; shown, it enters at the next place check; one that has walked out meanwhile is forgotten without OnUnitLeft.</summary>
        public static void HiddenAtStart(FakeWorld world)
        {
            var fake = Fresh();
            var hidden = UnitAt(world, 10f, 10f);
            var walks = UnitAt(world, 20f, 20f);
            var arriving = UnitAt(world, 30f, 30f);
            fake.Stand(hidden.Handle, 10f, 10f);
            fake.Stand(walks.Handle, 20f, 20f);
            fake.NoPlace.Add(hidden.Handle);
            fake.NoPlace.Add(walks.Handle);
            fake.NoPlace.Add(arriving.Handle);
            var seen = new List<unit>();
            fake.UnitsIn(0f, 0f, 256f, 256f, seen);
            Expect.True(seen.Contains(hidden.Handle), "the query finds a hidden unit, as the real one does");
            var area = new LogArea(Square());
            area.Labels[hidden] = "hidden";
            area.Labels[walks] = "walks";
            area.Labels[arriving] = "event";
            Game.Instance.Add(area);
            var made = fake.Regions[0];
            made.Inside.Add(hidden.Handle);
            made.Inside.Add(walks.Handle);
            world.Advance(0f);
            fake.Enter(made, arriving.Handle);
            Expect.Equal(0, area.Log.Count, "none enters while hidden");
            Expect.True(AreaTracker.Running, "the timer runs for the units away");
            made.Inside.Remove(walks.Handle);
            fake.NoPlace.Remove(hidden.Handle);
            fake.NoPlace.Remove(walks.Handle);
            world.Advance(0.25f);
            ExpectLog(area, new[] { "entered hidden" }, "the shown one enters at the check; the one that walked out is forgotten; the one still hidden waits");
            fake.NoPlace.Remove(arriving.Handle);
            world.Advance(0.25f);
            ExpectLog(area, new[] { "entered hidden", "entered event" }, "the one hidden at its enter event enters when shown");
            fake.Leave(made, hidden.Handle);
            fake.Leave(made, arriving.Handle);
            Expect.True(!AreaTracker.Running, "nothing is away or inside: the timer stopped");
        }

        /// <summary>A unit away because it was hidden that ends is not entered again, and one that dies stays among the units away while it is in the region (the timer keeps running), until it is forgotten as it is no longer there.</summary>
        public static void HiddenThenGone(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var dies = UnitAt(world, 10f, 10f);
            var ends = UnitAt(world, 20f, 20f);
            area.Labels[dies] = "dies";
            area.Labels[ends] = "ends";
            fake.Enter(fake.Regions[0], dies.Handle);
            fake.Enter(fake.Regions[0], ends.Handle);
            fake.NoPlace.Add(dies.Handle);
            fake.NoPlace.Add(ends.Handle);
            world.Advance(0.25f);
            Expect.Equal(4, area.Log.Count, "both are away");
            fake.Die(dies.Handle);
            dies.Kill();
            ends.Remove();
            fake.NoPlace.Remove(ends.Handle);
            world.Advance(1f);
            Expect.Equal(4, area.Log.Count, "neither came back");
            Expect.True(AreaTracker.Running, "the corpse in the region keeps the timer running");
            fake.Regions[0].Inside.Remove(dies.Handle);
            world.Advance(0.25f);
            Expect.Equal(4, area.Log.Count, "and still nothing");
            Expect.True(!AreaTracker.Running, "the corpse is no longer in the region: forgotten, and the timer stopped");
        }

        /// <summary>A unit that is not a hero and dies inside leaves; brought back to life with no event (a Resurrection), it enters again at the next place check, once.</summary>
        public static void ResurrectedReenters(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var footman = UnitAt(world, 10f, 10f);
            area.Labels[footman] = "f";
            fake.Enter(fake.Regions[0], footman.Handle);
            fake.NoPlace.Add(footman.Handle);
            fake.Die(footman.Handle);
            ExpectLog(area, new[] { "entered f", "left f" }, "left when it died");
            world.Advance(1f);
            Expect.Equal(2, area.Log.Count, "a corpse does not enter");
            Expect.True(AreaTracker.Running, "the corpse keeps the timer running");
            fake.NoPlace.Remove(footman.Handle);
            world.Advance(0.25f);
            ExpectLog(area, new[] { "entered f", "left f", "entered f" }, "entered at the next place check");
            Expect.True(area.Has(footman), "inside again");
            world.Advance(2f);
            Expect.Equal(3, area.Log.Count, "once");
        }

        /// <summary>A hero that dies and is revived inside, with the revive event, enters once, and the place check does not enter it a second time.</summary>
        public static void ReviveNotTwice(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var hero = UnitAt(world, 10f, 10f, true);
            area.Labels[hero] = "h";
            fake.Enter(fake.Regions[0], hero.Handle);
            fake.NoPlace.Add(hero.Handle);
            fake.Die(hero.Handle);
            world.Advance(0.25f);
            fake.NoPlace.Remove(hero.Handle);
            fake.Revive(hero.Handle);
            ExpectLog(area, new[] { "entered h", "left h", "entered h" }, "entered by the revive event");
            world.Advance(2f);
            Expect.Equal(3, area.Log.Count, "not a second time");
            Expect.True(area.Has(hero), "inside");
        }

        /// <summary>A unit that dies inside and then ends does not leave a second time, and the timer stops when nothing is left.</summary>
        public static void CorpseRemoved(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 10f, 10f);
            area.Labels[unit] = "a";
            fake.Enter(fake.Regions[0], unit.Handle);
            fake.NoPlace.Add(unit.Handle);
            fake.Die(unit.Handle);
            Expect.True(AreaTracker.Running, "the corpse keeps the timer running");
            unit.Remove();
            ExpectLog(area, new[] { "entered a", "left a" }, "left once, when it died");
            Expect.True(!AreaTracker.Running, "nothing is left: the timer stopped");
            fake.NoPlace.Remove(unit.Handle);
            world.Advance(2f);
            Expect.Equal(2, area.Log.Count, "nothing after");
        }

        /// <summary>A buff held by a unit's stay, and a timer made on it, end when the unit leaves, after OnUnitLeft; the stay is the same scope at every read, and a new one the next time the unit enters (decision 266).</summary>
        public static void StayEndsOnLeaving(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 10f, 10f);
            var ticks = 0;
            var heldAtLeft = false;
            Scope? first = null;
            area.WhenEntered = u =>
            {
                u.Apply(new Lasting(), heldBy: area.Stay(u));
                area.Stay(u).Every(1f, () => ticks++);
            };
            area.WhenLeft = u => heldAtLeft = u.Has<Lasting>() && !first!.HasEnded;
            fake.Enter(fake.Regions[0], unit.Handle);
            first = area.Stay(unit);
            Expect.Same(first, area.Stay(unit), "the same scope at every read");
            Expect.Same(area, first.Parent!, "the stay is the area's");
            Expect.True(unit.Has<Lasting>(), "the buff is on while the unit is inside");
            world.Advance(2f);
            Expect.Equal(2, ticks, "the stay's timer ran");
            fake.Leave(fake.Regions[0], unit.Handle);
            Expect.True(heldAtLeft, "in OnUnitLeft the stay and what it holds are still there");
            Expect.True(first.HasEnded, "the stay ended as the unit left");
            Expect.True(!unit.Has<Lasting>(), "and the buff with it");
            Expect.Equal(0, area.ChildCount, "the area holds nothing more");
            world.Advance(2f);
            Expect.Equal(2, ticks, "and the timer");
            fake.Enter(fake.Regions[0], unit.Handle);
            Expect.True(!area.Stay(unit).HasEnded && area.Stay(unit) != first, "a new stay the next time it enters");
            Expect.True(unit.Has<Lasting>(), "which holds the buff again");
        }

        /// <summary>Two areas give a unit one buff class, each held by its own stay: the buff stays until the unit has left both, where a Remove in OnUnitLeft would take it at the first (the two auras trap).</summary>
        public static void StayTwoAreas(FakeWorld world)
        {
            var fake = Fresh();
            var one = Added(world, new LogArea(Square()));
            var two = Added(world, new LogArea(Square()));
            one.WhenEntered = u => u.Apply(new Lasting(), heldBy: one.Stay(u));
            two.WhenEntered = u => u.Apply(new Lasting(), heldBy: two.Stay(u));
            var unit = UnitAt(world, 10f, 10f);
            fake.Enter(fake.Regions[0], unit.Handle);
            fake.Enter(fake.Regions[1], unit.Handle);
            Expect.Equal(1, unit.GetAll<Lasting>().Count, "one buff from two areas");
            fake.Leave(fake.Regions[0], unit.Handle);
            Expect.True(unit.Has<Lasting>(), "still on after leaving the first");
            fake.Leave(fake.Regions[1], unit.Handle);
            Expect.True(!unit.Has<Lasting>(), "gone after leaving both");
        }

        /// <summary>An area that ends ends the stay of every unit inside, after its OnUnitLeft: what the stays hold ends, and their timers.</summary>
        public static void StayAreaEnds(FakeWorld world)
        {
            var fake = Fresh();
            var area = Added(world, new LogArea(Square()));
            var a = UnitAt(world, 10f, 10f);
            var b = UnitAt(world, 20f, 20f);
            var ticks = 0;
            var heldAtLeft = 0;
            area.WhenEntered = u =>
            {
                u.Add(new Tally(), heldBy: area.Stay(u));
                area.Stay(u).Every(1f, () => ticks++);
            };
            area.WhenLeft = u => heldAtLeft += u.Has<Tally>() ? 1 : 0;
            fake.Enter(fake.Regions[0], a.Handle);
            fake.Enter(fake.Regions[0], b.Handle);
            var stayOfA = area.Stay(a);
            var stayOfB = area.Stay(b);
            Expect.True(stayOfA != stayOfB, "a stay for each unit");
            area.End();
            Expect.Equal(2, heldAtLeft, "each unit still had its component in OnUnitLeft");
            Expect.True(stayOfA.HasEnded && stayOfB.HasEnded, "both stays ended with the area");
            Expect.True(!a.Has<Tally>() && !b.Has<Tally>(), "and what they held");
            world.Advance(2f);
            Expect.Equal(0, ticks, "and their timers");
        }

        /// <summary>The stay of a unit that is not inside has ended, so what it would hold is not added.</summary>
        public static void StayNotInside(FakeWorld world)
        {
            Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 900f, 900f);
            var stay = area.Stay(unit);
            Expect.True(stay.HasEnded, "the scope given has ended");
            Expect.True(unit.Add(new Tally(), heldBy: stay).HasEnded && !unit.Has<Tally>(), "nothing is held by it");
            Expect.Equal(0, area.ChildCount, "and the area keeps none");
        }

        /// <summary>Makes a unit with a raw native inside the square, as the game spawns one: nothing in Moonwell has taken it in.</summary>
        private static unit SpawnedInside(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.MoveUnit(handle, 10f, 10f);
            return handle;
        }

        /// <summary>The game runs the area's region enter before the world's enter of a unit it spawned inside the area (it runs one event's triggers in no fixed order): the area takes the unit in, and OnUnitCreated runs once, when the world's enter arrives; the area heard the unit enter.</summary>
        public static void CreatedOnceWhenAreaEnterComesFirst(FakeWorld world)
        {
            var fake = Fresh();
            var watch = Game.Instance.Add(new CreatedWatch());
            var area = Added(world, new LogArea(Square()));
            var handle = SpawnedInside(world);
            fake.Enter(fake.Regions[0], handle);
            var unit = KnownUnits.Find(handle)!;
            Expect.True(unit != null && area.Has(unit), "the area took the unit in and it is inside");
            Expect.Equal(0, watch.Seen.Count, "OnUnitCreated has not run before the world's enter");
            Inbound.Entered(handle);
            Expect.Equal(1, watch.Seen.Count, "OnUnitCreated's runs once the world's enter arrived");
            Expect.True(watch.Seen[0] == unit, "the unit it was given");
            Expect.Equal(1, area.Log.Count, "the area's reactions: " + string.Join(", ", area.Log.ToArray()));
            Expect.Equal("entered ?", area.Log[0], "the area heard the unit enter");
            world.Advance(AreaTracker.Interval * 3f);
            Expect.Equal(1, watch.Seen.Count, "and no run after");
        }

        /// <summary>The world's enter of a unit comes before the area's: OnUnitCreated runs once, with the world's enter, and not again when the area takes the known unit in; the area heard the unit enter.</summary>
        public static void CreatedOnceWhenWorldEnterComesFirst(FakeWorld world)
        {
            var fake = Fresh();
            var watch = Game.Instance.Add(new CreatedWatch());
            var area = Added(world, new LogArea(Square()));
            var handle = SpawnedInside(world);
            Inbound.Entered(handle);
            Expect.Equal(1, watch.Seen.Count, "OnUnitCreated's runs at the world's enter");
            fake.Enter(fake.Regions[0], handle);
            Expect.Equal(1, watch.Seen.Count, "OnUnitCreated's runs after the area's enter");
            Expect.Equal("entered ?", string.Join(", ", area.Log.ToArray()), "the area's reactions");
        }

        /// <summary>A unit the area takes in with no world enter coming (one that was in the world long before) runs no OnUnitCreated, and a unit Unit.Create made, which the game then sends a world enter for, runs one only when it was made.</summary>
        public static void CreatedNotRunForUnitsNotEntering(FakeWorld world)
        {
            var fake = Fresh();
            var watch = Game.Instance.Add(new CreatedWatch());
            var area = Added(world, new LogArea(Square()));
            var old = SpawnedInside(world);
            fake.Enter(fake.Regions[0], old);
            Expect.True(KnownUnits.Find(old) != null && area.Has(KnownUnits.Find(old)!), "the area took the old unit in");
            var made = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 20f, 20f, Game.Instance);
            Expect.Equal(1, watch.Seen.Count, "OnUnitCreated's runs: the one Unit.Create made");
            Expect.True(watch.Seen[0] == made, "the unit it was given");
            Inbound.Entered(made.Handle);
            Expect.Equal(1, watch.Seen.Count, "the world's enter of the unit Unit.Create made runs none again");
            world.Advance(AreaTracker.Interval * 3f);
            Expect.Equal(1, watch.Seen.Count, "and nothing runs for the old unit");
        }

#if DEBUG
        /// <summary>The stay of a unit that is not inside is reported in a development build.</summary>
        public static void StayNotInsideReported(FakeWorld world)
        {
            Fresh();
            var area = Added(world, new LogArea(Square()));
            var unit = UnitAt(world, 900f, 900f);
            var before = world.Printed.Count;
            area.Stay(unit);
            Expect.Equal(before + 1, world.Printed.Count, "the lines printed");
            Expect.True(world.Printed[before].Contains("LogArea.Stay") && world.Printed[before].Contains("not inside"), "the report says why: " + world.Printed[before]);
        }
#endif
    }
}
