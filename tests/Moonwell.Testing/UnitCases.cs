using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check object ids, and units: their classes, their components, entering, removal and the sweep.</summary>
    public static class UnitCases
    {
        /// <summary>A unit that adds a Tally when it leaves.</summary>
        private sealed class AddingUnit : Unit
        {
            /// <summary>The Tally added when the unit leaves.</summary>
            public Tally? Added;

            /// <summary>Adds a Tally, which ends with the unit.</summary>
            protected override void OnLeave()
            {
                Added = Add(new Tally());
            }
        }

        /// <summary>A game component that keeps the last unit it was told entered.</summary>
        private sealed class EnterWatcher : GameComponent
        {
            /// <summary>The unit the last OnUnitCreated was given.</summary>
            public Unit? Seen;

            /// <summary>Keeps the unit.</summary>
            public override void OnUnitCreated(Unit unit)
            {
                Seen = unit;
            }
        }

        /// <summary>Checks that the log is exactly the expected lines, in order.</summary>
        private static void ExpectLog(string[] expected, string what)
        {
            Expect.Equal(expected.Length, TestLog.Lines.Count, what + ": line count");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Equal(expected[i], TestLog.Lines[i], what + ": line " + i);
            }
        }

        /// <summary>Checks that the log ends with the expected lines, in order.</summary>
        private static void ExpectLogEnds(string[] expected, string what)
        {
            var start = TestLog.Lines.Count - expected.Length;
            Expect.True(start >= 0, what + ": enough lines");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Equal(expected[i], TestLog.Lines[start + i], what + ": line " + i);
            }
        }

        /// <summary>FourCC packs four characters, the first one highest, into one int.</summary>
        public static void FourCC(FakeWorld world)
        {
            Expect.Equal(0x68666F6F, ObjectTypes.FourCC("hfoo"), "the id of hfoo");
            Expect.Equal(0x48303031, ObjectTypes.FourCC("H001"), "the id of H001");
        }

        /// <summary>Registering an id a second time throws.</summary>
        public static void Duplicate(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            Expect.Throws<MoonwellException>(() => ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero()), "a second H001");
        }

        /// <summary>IdOf gives the id a class is registered with, and throws for a class never registered.</summary>
        public static void IdOf(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            Expect.Equal(ObjectTypes.FourCC("H001"), ObjectTypes.IdOf<TestHero>(), "the id of TestHero");
            Expect.Throws<MoonwellException>(() => ObjectTypes.IdOf<Unregistered>(), "the id of an unregistered class");
        }

        /// <summary>A unit of a registered type is an object of its class, with its type id, and Of gives the same object again.</summary>
        public static void RegisteredClass(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            var handle = world.NewUnit(ObjectTypes.FourCC("H001"), hero: true);
            var found = Unit.Of(handle);
            Expect.True(found is TestHero, "the unit is a TestHero");
            Expect.Equal(ObjectTypes.FourCC("H001"), found!.TypeId, "the type id");
            Expect.Same(found, Unit.Of(handle), "the unit asked for again");
        }

        /// <summary>An unregistered unit is a Unit, and an unregistered hero a Hero.</summary>
        public static void FallbackClass(FakeWorld world)
        {
            Expect.Equal("Unit", Names.NameOf(Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!), "an unregistered unit");
            Expect.Equal("Hero", Names.NameOf(Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), hero: true))!), "an unregistered hero");
        }

        /// <summary>Taking in a unit adds its starting components before OnCreated runs.</summary>
        public static void ComponentsBeforeEnter(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            TestLog.Lines.Clear();
            Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true));
            ExpectLog(new string[] { "tally added", "enter" }, "the log");
        }

        /// <summary>A unit that vanishes is ended by the sweep: OnLeave runs, its components end, and the game is not asked to remove it.</summary>
        public static void SweepDetectsRemoval(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            var handle = world.NewUnit(ObjectTypes.FourCC("H001"), hero: true);
            TestLog.Lines.Clear();
            var hero = Unit.Of(handle)!;
            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(hero.HasEnded, "the vanished unit has ended");
            Expect.True(hero.IsGone, "the vanished unit is gone");
            ExpectLogEnds(new string[] { "leave", "tally removed" }, "the log");
            Expect.Equal(0, world.RemovedUnits.Count, "the units the game was asked to remove");
        }

        /// <summary>A unit the game has removed still reads its owner, which the game no longer gives.</summary>
        public static void PlayerAfterRemoval(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var unit = Unit.Of(handle)!;
            world.VanishUnit(handle);
            Expect.Equal(1, unit.Owner.Slot, "the owner's slot before the sweep");
            world.Advance(0.3f);
            Expect.Equal(1, unit.Owner.Slot, "the owner's slot after the sweep");
        }

        /// <summary>A unit's player is set in the game, with the unit's colour changed to the new player's; once the unit is gone, setting does nothing.</summary>
        public static void PlayerSet(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            var unit = Unit.Of(handle)!;

            unit.Owner = Player.Get(3);

            Expect.Equal(3, unit.Owner.Slot, "the new player");
            Expect.Equal(3, world.SlotOf(world.OwnerOf(handle)), "the game's player");
            Expect.Equal("owner 3 True", world.UnitCalls[world.UnitCalls.Count - 1], "the call changes the colour");

            unit.Remove();
            var calls = world.UnitCalls.Count;
            unit.Owner = Player.Get(5);
            Expect.Equal(3, unit.Owner.Slot, "the last player once gone");
            Expect.Equal(calls, world.UnitCalls.Count, "no call once gone");
        }

        /// <summary>A unit's life, most life, mana and most mana are the game's: read and set, each apart.</summary>
        public static void LifeAndMana(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.Near(0.0f, unit.Life, "the game's life before");

            unit.MaxLife = 420.0f;
            unit.Life = 300.5f;
            unit.MaxMana = 100.0f;
            unit.Mana = 40.0f;

            Expect.Near(300.5f, unit.Life, "the new life");
            Expect.Near(420.0f, unit.MaxLife, "the new most life");
            Expect.Near(40.0f, unit.Mana, "the new mana");
            Expect.Near(100.0f, unit.MaxMana, "the new most mana");
            Expect.Near(300.5f, world.LifeOf(handle), "the game's life");
            Expect.Near(420.0f, world.MaxLifeOf(handle), "the game's most life");
            Expect.Near(40.0f, world.ManaOf(handle), "the game's mana");
            Expect.Near(100.0f, world.MaxManaOf(handle), "the game's most mana");

            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.Near(0.0f, other.Life, "another unit's life");
            Expect.Near(0.0f, other.Mana, "another unit's mana");
        }

        /// <summary>PlaceAt puts the unit at a place without the game's pathing, and X and Y read it.</summary>
        public static void Position(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.Near(0.0f, unit.X, "x before");
            Expect.Near(0.0f, unit.Y, "y before");

            unit.PlaceAt(128.5f, -64.0f);

            Expect.Near(128.5f, unit.X, "the new x");
            Expect.Near(-64.0f, unit.Y, "the new y");
            Expect.Equal(1, world.UnitCalls.Count, "calls to the game");
            Expect.Equal("place", world.UnitCalls[0], "the call was a place");
            Expect.Near(128.5f, world.UnitX(handle), "the game's x");
            Expect.Near(-64.0f, world.UnitY(handle), "the game's y");
        }

        /// <summary>MoveTo moves the unit through the game's pathing, which is another call than PlaceAt.</summary>
        public static void MoveTo(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;

            unit.MoveTo(512.0f, 256.0f);

            Expect.Equal(1, world.UnitCalls.Count, "calls to the game");
            Expect.Equal("move", world.UnitCalls[0], "the call was a move");
            Expect.Near(512.0f, unit.X, "the new x");
            Expect.Near(256.0f, unit.Y, "the new y");
        }

        /// <summary>Setting Facing orders a turn at the turn rate, which does not change the facing at once; FaceNow does.</summary>
        public static void Facing(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.FaceNow(90.0f);
            Expect.Near(90.0f, unit.Facing, "the facing after FaceNow");

            unit.Facing = 180.0f;

            Expect.Near(90.0f, unit.Facing, "the facing is not turned at once");
            Expect.Near(180.0f, world.TurnTargets[handle], "the facing the unit was ordered to");
            Expect.Equal(2, world.UnitCalls.Count, "calls to the game");
            Expect.Equal("face-now", world.UnitCalls[0], "the first call");
            Expect.Equal("turn", world.UnitCalls[1], "the second call");

            unit.FaceNow(270.0f);

            Expect.Near(270.0f, unit.Facing, "the facing after the second FaceNow");
        }

        /// <summary>A unit's level is the game's: a hero's hero level.</summary>
        public static void Level(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true);
            var unit = Unit.Of(handle)!;
            Expect.Equal(1, unit.Level, "the level before");

            world.SetLevel(handle, 7);

            Expect.Equal(7, unit.Level, "the level the game gives");
            Expect.Equal(1, Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!.Level, "another unit's level");
        }

        /// <summary>Kill goes through the game; the death comes back as the game's own event, once, with no killer, and the unit is no longer alive.</summary>
        public static void Kill(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var dummy = (Dummy)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000")))!;
            TestLog.Lines.Clear();
            Expect.True(dummy.IsAlive, "alive before");

            dummy.Kill();

            Expect.Equal(1, world.KillCalls, "calls to the game's KillUnit");
            Expect.Equal(2, TestLog.Lines.Count, "reactions to the death");
            Expect.Equal("dummy died", TestLog.Lines[0], "the unit's reaction, once");
            Expect.Equal("dummy comp died", TestLog.Lines[1], "the component's reaction, once");
            Expect.True(dummy.LastKiller == null, "the killer given to OnDeath");
            Expect.True(!dummy.IsAlive, "alive after");
            Expect.True(!dummy.HasEnded, "a death is not an end");
        }

        /// <summary>Explodes reaches the game when set and reads back what the map set, false before; Kill(bool) sets it before the kill, and leaves the flag set.</summary>
        public static void Explodes(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.True(!unit.Explodes, "false until set");
            unit.Explodes = true;
            Expect.True(unit.Explodes, "reads back true");
            Expect.True(world.ExplodedUnit(handle), "the game was told");
            unit.Explodes = false;
            Expect.True(!unit.Explodes, "reads back false");
            Expect.True(!world.ExplodedUnit(handle), "the game was told it was undone");

            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            other.Kill(true);
            Expect.Equal(1, world.KillCalls, "one kill");
            Expect.True(world.KillsExploding[0], "the flag was set when the kill came");
            Expect.True(!other.IsAlive, "dead");
            Expect.True(other.Explodes, "still set");

            var plain = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            plain.Explodes = true;
            plain.Kill(false);
            Expect.True(!world.KillsExploding[1], "set false before the kill");
        }

        /// <summary>Once the unit is gone, Explodes reads the last value set, setting it does nothing, and Kill(bool) does nothing.</summary>
        public static void ExplodesGone(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.Explodes = true;
            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(unit.IsGone, "the sweep found the unit gone");
            Expect.True(unit.Explodes, "the last value");
            unit.Explodes = false;
            Expect.True(unit.Explodes, "setting does nothing");
            Expect.True(world.ExplodedUnit(handle), "the game was not told");
            unit.Kill(false);
            Expect.Equal(0, world.KillCalls, "no kill");
            Expect.True(unit.Explodes, "Kill(bool) set nothing");
        }

        /// <summary>A second Kill on a dead unit fires no death event (seen 10-21): the unit's reaction runs once.</summary>
        public static void KillTwice(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var dummy = (Dummy)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000")))!;
            TestLog.Lines.Clear();

            dummy.Kill();
            dummy.Kill();

            Expect.Equal(2, world.KillCalls, "calls to the game's KillUnit");
            Expect.Equal(2, TestLog.Lines.Count, "reactions to the death, once for the unit and its component");
            Expect.True(!dummy.IsAlive, "alive after");
        }

        /// <summary>After a Kill the life is 0 (seen 10-21), also the last life a unit gives once the game has removed it, whatever was read before.</summary>
        public static void KillLeavesNoLife(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.Life = 100.0f;
            Expect.Near(100.0f, unit.Life, "life before");

            unit.Kill();
            world.VanishUnit(handle);
            world.Advance(0.3f);

            Expect.True(unit.IsGone, "the sweep found the unit gone");
            Expect.Near(0.0f, unit.Life, "the life a killed then removed unit gives");
        }

        /// <summary>A life of 0.405 or less kills the unit and reads 0 (seen 10-20: 0.405 kills, 0.406 does not); the last life is 0 then too.</summary>
        public static void LifeBelowThreshold(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var survivor = (Dummy)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000")))!;
            survivor.Life = 100.0f;
            TestLog.Lines.Clear();

            survivor.Life = 0.406f;

            Expect.True(survivor.IsAlive, "0.406 does not kill");
            Expect.Near(0.406f, survivor.Life, "the life kept");
            Expect.Equal(0, TestLog.Lines.Count, "no reaction");

            var handle = world.NewUnit(ObjectTypes.FourCC("h000"));
            var victim = (Dummy)Unit.Of(handle)!;
            victim.Life = 100.0f;
            Expect.Near(100.0f, victim.Life, "life before");
            TestLog.Lines.Clear();

            victim.Life = 0.405f;

            Expect.True(!victim.IsAlive, "0.405 kills");
            Expect.Equal(2, TestLog.Lines.Count, "the death, once for the unit and its component");
            Expect.Near(0.0f, victim.Life, "the life of the dead unit");

            var removed = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            removed.Life = 100.0f;
            removed.Life = 0.405f;
            world.VanishUnit(removed.Handle);
            world.Advance(0.3f);
            Expect.True(removed.IsGone, "the sweep found the unit gone");
            Expect.Near(0.0f, removed.Life, "the last life after a kill by life");
        }

        /// <summary>A unit the game has removed is not alive, and Kill does not reach the game.</summary>
        public static void KillGone(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var handle = world.NewUnit(ObjectTypes.FourCC("h000"));
            var dummy = (Dummy)Unit.Of(handle)!;
            TestLog.Lines.Clear();
            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(dummy.IsGone, "the sweep found the unit gone");
            world.GoneCalls = 0;

            dummy.Kill();

            Expect.True(!dummy.IsAlive, "a gone unit is not alive");
            Expect.Equal(0, world.KillCalls, "calls to the game's KillUnit");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone unit");
            Expect.Equal(0, TestLog.Lines.Count, "no reaction");
        }

        /// <summary>IsPaused pauses and unpauses the unit in the game, and reads the game.</summary>
        public static void Pause(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.True(!unit.IsPaused, "not paused before");

            unit.IsPaused = true;

            Expect.True(unit.IsPaused, "paused");
            Expect.True(world.PausedUnits.Contains(handle), "the game has the unit paused");

            unit.IsPaused = false;

            Expect.True(!unit.IsPaused, "unpaused");
            Expect.True(!world.PausedUnits.Contains(handle), "the game has the unit unpaused");
        }

        /// <summary>Scale sets the size of the unit's model in the game, and reads back.</summary>
        public static void Scale(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.Near(1.0f, unit.Scale, "the scale before");

            unit.Scale = 1.75f;

            Expect.Near(1.75f, unit.Scale, "the new scale");
            Expect.Equal(1, world.ScaleCalls, "calls to the game");
            Expect.Near(1.75f, world.ScaleOf(handle), "the game's scale");
        }

        /// <summary>SetTeamColor hands the player colour's number to the game, and nothing once the unit is gone.</summary>
        public static void TeamColor(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;

            unit.SetTeamColor(PlayerColor.Blue);
            Expect.Equal((int)PlayerColor.Blue, world.TeamColors[handle], "the game's colour");

            unit.Remove();
            unit.SetTeamColor(PlayerColor.Red);
            Expect.Equal((int)PlayerColor.Blue, world.TeamColors[handle], "nothing asked once gone");
        }

        /// <summary>Tint hands the four values to the game; the alpha is opaque when left out.</summary>
        public static void Tint(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;

            unit.Tint(255, 128, 0, 64);

            Expect.Equal(1, world.Tints.Count, "units tinted");
            Expect.Equal(4, world.Tints[handle].Length, "values");
            Expect.Equal(255, world.Tints[handle][0], "red");
            Expect.Equal(128, world.Tints[handle][1], "green");
            Expect.Equal(0, world.Tints[handle][2], "blue");
            Expect.Equal(64, world.Tints[handle][3], "alpha");

            unit.Tint(10, 20, 30);

            Expect.Equal(10, world.Tints[handle][0], "red, second call");
            Expect.Equal(20, world.Tints[handle][1], "green, second call");
            Expect.Equal(30, world.Tints[handle][2], "blue, second call");
            Expect.Equal(255, world.Tints[handle][3], "alpha defaults to opaque");
        }

        /// <summary>FlyHeight is set in the game and read from it.</summary>
        public static void FlyHeight(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            Expect.Near(0.0f, unit.FlyHeight, "the height before");

            unit.FlyHeight = 250.5f;

            Expect.Near(250.5f, unit.FlyHeight, "the new height");
            Expect.Near(250.5f, world.FlyHeightOf(handle), "the game's height");
        }

        /// <summary>Order and Stop give the game an order string with no place and no target, and return the game's answer.</summary>
        public static void OrderImmediate(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;

            Expect.True(unit.Order("holdposition"), "the game accepts the order");
            Expect.Equal(1, world.Orders.Count, "orders given");
            Expect.Equal("immediate holdposition", world.Orders[0], "the order as given");

            world.OrderAnswer = false;
            Expect.True(!unit.Order("stop"), "the game's refusal is returned");

            world.OrderAnswer = true;
            unit.Stop();
            Expect.Equal(3, world.Orders.Count, "orders given after Stop");
            Expect.Equal("immediate stop", world.Orders[2], "Stop is the stop order");
        }

        /// <summary>OrderAt gives the game an order string and a place, and returns the game's answer.</summary>
        public static void OrderPoint(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;

            Expect.True(unit.OrderAt("move", 100.5f, -200.0f), "the game accepts the order");
            Expect.Equal(1, world.Orders.Count, "orders given");
            Expect.Equal("point move", world.Orders[0], "the order as given");
            Expect.Near(100.5f, world.OrderPoints[0], "x");
            Expect.Near(-200.0f, world.OrderPoints[1], "y");

            world.OrderAnswer = false;
            Expect.True(!unit.OrderAt("attack", 1.0f, 2.0f), "the game's refusal is returned");
            Expect.Equal("point attack", world.Orders[1], "the second order as given");
        }

        /// <summary>OrderOn gives the game the widget of a unit, an item or a destructable, and returns the game's answer.</summary>
        public static void OrderTarget(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var targetHandle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var target = Unit.Of(targetHandle)!;
            var itemHandle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(itemHandle)!;
            var treeHandle = world.NewDestructable(ObjectTypes.FourCC("LTlt"));
            var tree = Destructable.Of(treeHandle)!;

            Expect.True(unit.OrderOn("attack", target), "the game accepts the order on a unit");
            Expect.True(unit.OrderOn("smart", item), "the game accepts the order on an item");
            Expect.True(unit.OrderOn("harvest", tree), "the game accepts the order on a destructable");

            Expect.Equal(3, world.Orders.Count, "orders given");
            Expect.Equal("target attack", world.Orders[0], "the order on the unit");
            Expect.Equal("target smart", world.Orders[1], "the order on the item");
            Expect.Equal("target harvest", world.Orders[2], "the order on the destructable");
            Expect.Same(targetHandle, world.OrderTargets[0], "the unit's handle reached the game");
            Expect.Same(itemHandle, world.OrderTargets[1], "the item's handle reached the game");
            Expect.Same(treeHandle, world.OrderTargets[2], "the destructable's handle reached the game");

            world.OrderAnswer = false;
            Expect.True(!unit.OrderOn("attack", target), "the game's refusal is returned");
        }

        /// <summary>A removed unit takes no order and a removed target is not ordered on: false, and the game is not called.</summary>
        public static void OrderGone(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var targetHandle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var target = Unit.Of(targetHandle)!;
            var itemHandle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(itemHandle)!;
            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;

            world.VanishUnit(targetHandle);
            world.VanishItem(itemHandle);
            world.Advance(0.3f);
            Expect.True(target.IsGone && item.IsGone, "the sweep found the target and the item gone");
            world.GoneCalls = 0;

            Expect.True(!other.OrderOn("attack", target), "no order on a removed unit");
            Expect.True(!other.OrderOn("smart", item), "no order on a removed item");
            Expect.Equal(0, world.Orders.Count, "no order reached the game for a removed target");

            other.Remove();
            world.GoneCalls = 0;

            Expect.True(!other.Order("stop"), "a removed unit takes no immediate order");
            Expect.True(!other.OrderAt("move", 1.0f, 2.0f), "a removed unit takes no point order");
            Expect.True(!other.OrderOn("attack", unit), "a removed unit takes no target order");
            other.Stop();
            Expect.Equal(0, world.Orders.Count, "no order reached the game from a removed unit");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone unit");
        }

        /// <summary>UseItem, UseItemAt and UseItemOn give the game the item, a place or the widget of a unit, an item or a destructable, and return its answer; a gone unit, item or target calls nothing and gives false.</summary>
        public static void UseItem(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var potion = Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!;
            var targetHandle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var target = Unit.Of(targetHandle)!;
            var itemHandle = world.NewItem(ObjectTypes.FourCC("ofoo"));
            var item = Item.Of(itemHandle)!;
            var treeHandle = world.NewDestructable(ObjectTypes.FourCC("LTlt"));
            var tree = Destructable.Of(treeHandle)!;
            unit.Give(potion, 2);

            Expect.True(unit.UseItem(potion), "the game takes the use");
            Expect.Equal(852010, world.CurrentOrderOf(unit.Handle), "the fake reads the third slot's order, 852008 and two");
            Expect.True(unit.UseItemAt(potion, 100.5f, -200f), "at a place");
            Expect.True(unit.UseItemOn(potion, target), "on a unit");
            Expect.True(unit.UseItemOn(potion, item), "on an item");
            Expect.True(unit.UseItemOn(potion, tree), "on a destructable");
            Expect.Equal("useitem, useitem point, useitem target, useitem target, useitem target", string.Join(", ", world.Orders), "the calls");
            Expect.Near(100.5f, world.OrderPoints[0], "x");
            Expect.Near(-200f, world.OrderPoints[1], "y");
            Expect.Same(targetHandle, world.OrderTargets[0], "the unit's handle reached the game");
            Expect.Same(itemHandle, world.OrderTargets[1], "the item's handle reached the game");
            Expect.Same(treeHandle, world.OrderTargets[2], "the destructable's handle reached the game");

            world.OrderAnswer = false;
            Expect.True(!unit.UseItem(potion), "the game's refusal is returned");
            world.OrderAnswer = true;
            world.Orders.Clear();

            world.VanishUnit(targetHandle);
            world.VanishItem(itemHandle);
            world.Advance(0.3f);
            Expect.True(!unit.UseItemOn(potion, target), "no use on a removed unit");
            Expect.True(!unit.UseItemOn(potion, item), "no use on a removed item");
            Expect.True(!unit.UseItemOn(item, unit), "no use of a removed item");
            Expect.True(!unit.UseItem(item), "nor with no target");
            Expect.Equal(0, world.Orders.Count, "nothing reached the game for a removed item or target");

            unit.Remove();
            world.GoneCalls = 0;
            Expect.True(!unit.UseItem(potion), "a removed unit uses nothing");
            Expect.True(!unit.UseItemAt(potion, 0f, 0f), "at a place");
            Expect.True(!unit.UseItemOn(potion, unit), "or on a target");
            Expect.Equal(0, world.Orders.Count, "nothing reached the game from a removed unit");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone unit");
        }

        /// <summary>A unit's name is the game's: read inside Local.For, set for every machine; once the unit is gone, the last name set (a read keeps nothing, as it differs by machine), and a set calls nothing.</summary>
        public static void NameReadAndSet(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            var unset = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            world.RenameUnit(handle, "Footman");
            world.UnitCalls.Clear();
            var seen = "";

            Local.For(Player.Get(0), () => seen = unit.Name);
            Expect.Equal("Footman", seen, "the game's name");

            unit.Name = "Renamed";

            Local.For(Player.Get(0), () => seen = unit.Name);
            Expect.Equal("Renamed", seen, "the new name");
            Expect.Equal("Renamed", world.UnitNameOf(handle), "the game's name after the set");
            Expect.Equal(1, world.UnitCalls.Count, "calls that changed the unit");
            Expect.Equal("rename", world.UnitCalls[0], "the call");

            unit.Remove();
            unit.Name = "Later";
            Local.For(Player.Get(0), () => seen = unit.Name);
            Expect.Equal("Renamed", seen, "the gone unit's last name set");
            Expect.Equal(1, world.UnitCalls.Count, "no call for the gone unit");

            world.RenameUnit(unset.Handle, "Read only");
            Local.For(Player.Get(0), () => seen = unset.Name);
            unset.Remove();
            Local.For(Player.Get(0), () => seen = unset.Name);
            Expect.Equal("", seen, "a gone unit whose name was only read");
        }

        /// <summary>GivenName is the last name the map set, empty when none, readable on every machine (J491).</summary>
        public static void GivenNameRead(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            world.RenameUnit(handle, "Footman");
            Expect.Equal("", unit.GivenName, "none set: the game's own name is not read");

            unit.Name = "Guard";
            Expect.Equal("Guard", unit.GivenName, "the name the map set");
            var inside = "";
            Local.For(Player.Get(0), () => inside = unit.GivenName);
            Expect.Equal("Guard", inside, "readable in Local.For");

            unit.Name = "Captain";
            Expect.Equal("Captain", unit.GivenName, "the last one");

            unit.Remove();
            Expect.Equal("Captain", unit.GivenName, "a gone unit's last name set");
        }

        /// <summary>A unit's icon is its type's, read inside Local.For: a morph changes it, there is no setter, and a gone unit gives its last type's.</summary>
        public static void IconRead(FakeWorld world)
        {
            var footman = ObjectTypes.FourCC("hfoo");
            var knight = ObjectTypes.FourCC("hkni");
            world.SetIcon(footman, "BTNFootman");
            world.SetIcon(knight, "BTNKnight");
            var handle = world.NewUnit(footman);
            var unit = Unit.Of(handle)!;
            world.UnitCalls.Clear();
            var seen = "";

            Local.For(Player.Get(0), () => seen = unit.Icon);
            Expect.Equal("BTNFootman", seen, "the type's icon");

            Expect.Equal(0, world.UnitCalls.Count, "the read called nothing that changes the unit");

            world.MorphUnit(handle, knight);
            Local.For(Player.Get(0), () => seen = unit.Icon);
            Expect.Equal("BTNKnight", seen, "the morphed type's icon");
            Expect.Equal(knight, unit.TypeId, "the morphed type, read outside Local.For");

            unit.Remove();
            Local.For(Player.Get(0), () => seen = unit.Icon);
            Expect.Equal("BTNKnight", seen, "a gone unit's last type's icon");
        }

        /// <summary>ObjectTypes.NameOf and IconOf read a type by its id: what the world was given, else the declared values, and nothing for an unknown id.</summary>
        public static void ObjectNameAndIconById(FakeWorld world)
        {
            var footman = ObjectTypes.FourCC("hfoo");
            var strike = ObjectTypes.FourCC("A000");
            var item = ObjectTypes.FourCC("I000");
            var upgrade = ObjectTypes.FourCC("R000");
            var unknown = ObjectTypes.FourCC("zzzz");
            world.SetObjectName(footman, "Footman");
            world.SetIcon(footman, "BTNFootman");
            world.SetTypeValue(strike, "anam", "Flame Strike");
            world.SetTypeValue(strike, "aart", "BTNFlame");
            world.SetTypeValue(item, "unam", "Potion");
            world.SetTypeValue(item, "iico", "BTNPotion");
            world.SetTypeValue(upgrade, "gnam", "Armor");
            var seen = new string[7];

            Local.For(Player.Get(0), () =>
            {
                seen[0] = ObjectTypes.NameOf(footman);
                seen[1] = ObjectTypes.IconOf(footman);
                seen[2] = ObjectTypes.NameOf(strike);
                seen[3] = ObjectTypes.IconOf(strike);
                seen[4] = ObjectTypes.NameOf(item) + "/" + ObjectTypes.IconOf(item);
                seen[5] = ObjectTypes.NameOf(upgrade) + "/" + ObjectTypes.IconOf(upgrade);
                seen[6] = ObjectTypes.NameOf(unknown) + "|" + ObjectTypes.IconOf(unknown);
            });

            Expect.Equal("Footman", seen[0], "a name the world was given");
            Expect.Equal("BTNFootman", seen[1], "an icon the world was given");
            Expect.Equal("Flame Strike", seen[2], "an ability's declared name");
            Expect.Equal("BTNFlame", seen[3], "an ability's declared icon");
            Expect.Equal("Potion/BTNPotion", seen[4], "an item's declared name and icon");
            Expect.Equal("Armor/", seen[5], "an upgrade's declared name, no icon declared");
            Expect.Equal("|", seen[6], "an unknown id has no name and no icon");
        }

        /// <summary>Puts one buff of each kind on a unit: a positive magic one, a negative magic one, a negative physical one, one that is neither magic nor physical, and an aura's, a timed life's and an auto-dispel one, each negative magic besides its flag.</summary>
        private static void GiveKinds(FakeWorld world, Unit unit)
        {
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Bpos"), 0.0f, true);
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Bneg"));
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Bphy"), 0.0f, false, false, physical: true);
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Bnon"), 0.0f, false, false);
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Baur"), 0.0f, false, true, true);
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Btlf"), 0.0f, false, true, false, true);
            world.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("Badp"), 0.0f, false, true, false, false, true);
        }

        /// <summary>RemoveGameBuffs and CountGameBuffs pass the seven filters of UnitRemoveBuffsEx and UnitCountBuffsEx in order, and the simulation reads them as the game does (seen 12-05): magic, physical and autoDispel narrow, aura and timedLife add, and with no polarity a count takes both and a removal nothing. A gone unit counts 0 and ignores the removal.</summary>
        public static void GameBuffFilters(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            GiveKinds(world, unit);

            Expect.Equal(5, unit.CountGameBuffs(), "defaults: both polarities, any kind, no aura and no timed life");
            Expect.Equal(1, unit.CountGameBuffs(negative: false, magic: true), "positive magic only");
            Expect.Equal(4, unit.CountGameBuffs(positive: false), "negative only");
            Expect.Equal(3, unit.CountGameBuffs(magic: true), "magic only");
            Expect.Equal(1, unit.CountGameBuffs(physical: true), "physical only");
            Expect.Equal(0, unit.CountGameBuffs(magic: true, physical: true), "no buff is both");
            Expect.Equal(1, unit.CountGameBuffs(autoDispel: true), "auto-dispel only");
            Expect.Equal(6, unit.CountGameBuffs(aura: true), "the aura flag adds the aura's buff");
            Expect.Equal(6, unit.CountGameBuffs(timedLife: true), "the timed life flag adds the timed life's buff");
            Expect.Equal(5, unit.CountGameBuffs(positive: false, negative: false), "a count with no polarity takes both");
            unit.RemoveGameBuffs(positive: false, negative: false);
            Expect.Equal(5, unit.CountGameBuffs(), "a removal with none takes nothing");

            unit.RemoveGameBuffs(negative: false, magic: true);
            Expect.Equal(0, world.AbilityLevel(unit.Handle, ObjectTypes.FourCC("Bpos")), "the positive magic buff is off");
            Expect.Equal(1, world.AbilityLevel(unit.Handle, ObjectTypes.FourCC("Bneg")), "the negative magic buff stays");
            Expect.Equal(4, unit.CountGameBuffs(), "and the rest");

            unit.RemoveGameBuffs(physical: true);
            Expect.Equal(0, world.AbilityLevel(unit.Handle, ObjectTypes.FourCC("Bphy")), "a physical removal takes the physical buff");
            Expect.Equal(1, world.AbilityLevel(unit.Handle, ObjectTypes.FourCC("Bnon")), "and leaves the one that is neither");

            unit.RemoveGameBuffs();
            Expect.Equal(0, unit.CountGameBuffs(), "the defaults take every kind");
            Expect.Equal(1, world.AbilityLevel(unit.Handle, ObjectTypes.FourCC("Baur")), "but an aura's buff stays");
            unit.RemoveGameBuffs(timedLife: true, aura: true);
            Expect.Equal(0, unit.CountGameBuffs(timedLife: true, aura: true), "all gone with the flags");

            var gone = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            GiveKinds(world, gone);
            gone.Remove();
            gone.RemoveGameBuffs();
            Expect.Equal(0, gone.CountGameBuffs(), "a gone unit counts 0");
        }

        /// <summary>A unit the game has removed, found by the sweep or removed by Remove, gives the values it last read, ignores setters and actions, and the game is not asked.</summary>
        public static void GoneReadsLast(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var swept = Unit.Of(handle)!;
            SetAndRead(world, swept);
            var calls = world.UnitCalls.Count;

            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(swept.IsGone, "the sweep found the unit gone");
            world.GoneCalls = 0;
            ExpectGoneIsQuiet(world, swept, calls, "swept");

            var removed = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            SetAndRead(world, removed);
            calls = world.UnitCalls.Count;
            removed.Remove();
            world.GoneCalls = 0;
            ExpectGoneIsQuiet(world, removed, calls, "removed");

            // Values set and never read: the setters keep them, so they are what a gone unit gives.
            var unread = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unread.MaxLife = 500.0f;
            unread.Life = 450.0f;
            unread.MaxMana = 200.0f;
            unread.Mana = 150.0f;
            unread.Facing = 45.0f;
            unread.IsPaused = true;
            unread.Scale = 2.5f;
            unread.FlyHeight = 120.0f;
            unread.Remove();
            Expect.Near(450.0f, unread.Life, "unread: life");
            Expect.Near(500.0f, unread.MaxLife, "unread: most life");
            Expect.Near(150.0f, unread.Mana, "unread: mana");
            Expect.Near(200.0f, unread.MaxMana, "unread: most mana");
            Expect.Near(45.0f, unread.Facing, "unread: facing");
            Expect.True(unread.IsPaused, "unread: paused");
            Expect.Near(2.5f, unread.Scale, "unread: scale");
            Expect.Near(120.0f, unread.FlyHeight, "unread: fly height");
        }

        /// <summary>Sets a unit's life, mana, place, facing, pause, scale and fly height and reads each back, so the unit has seen them; the game gives it level 3.</summary>
        private static void SetAndRead(FakeWorld world, Unit unit)
        {
            world.SetLevel(unit.Handle, 3);
            unit.IsPaused = true;
            unit.Scale = 2.5f;
            unit.FlyHeight = 120.0f;
            unit.MaxLife = 500.0f;
            unit.Life = 450.0f;
            unit.MaxMana = 200.0f;
            unit.Mana = 150.0f;
            unit.PlaceAt(10.0f, 20.0f);
            unit.FaceNow(45.0f);
            Expect.Near(450.0f, unit.Life, "life read");
            Expect.Near(500.0f, unit.MaxLife, "most life read");
            Expect.Near(150.0f, unit.Mana, "mana read");
            Expect.Near(200.0f, unit.MaxMana, "most mana read");
            Expect.Near(10.0f, unit.X, "x read");
            Expect.Near(20.0f, unit.Y, "y read");
            Expect.Near(45.0f, unit.Facing, "facing read");
            Expect.True(unit.IsPaused, "paused read");
            Expect.Near(2.5f, unit.Scale, "scale read");
            Expect.Near(120.0f, unit.FlyHeight, "fly height read");
            Expect.Equal(3, unit.Level, "level read");
            Expect.True(unit.IsAlive, "alive read");
        }

        /// <summary>Checks that a gone unit gives the values SetAndRead left and that its setters and actions do not reach the game.</summary>
        private static void ExpectGoneIsQuiet(FakeWorld world, Unit unit, int calls, string what)
        {
            Expect.Near(450.0f, unit.Life, what + ": life");
            Expect.Near(500.0f, unit.MaxLife, what + ": most life");
            Expect.Near(150.0f, unit.Mana, what + ": mana");
            Expect.Near(200.0f, unit.MaxMana, what + ": most mana");
            Expect.Near(10.0f, unit.X, what + ": x");
            Expect.Near(20.0f, unit.Y, what + ": y");
            Expect.Near(45.0f, unit.Facing, what + ": facing");
            Expect.True(unit.IsPaused, what + ": paused");
            Expect.Near(2.5f, unit.Scale, what + ": scale");
            Expect.Near(120.0f, unit.FlyHeight, what + ": fly height");
            Expect.Equal(3, unit.Level, what + ": level");
            Expect.True(!unit.IsAlive, what + ": a gone unit is not alive");

            unit.Life = 1.0f;
            unit.MaxLife = 1.0f;
            unit.Mana = 1.0f;
            unit.MaxMana = 1.0f;
            unit.PlaceAt(99.0f, 99.0f);
            unit.MoveTo(99.0f, 99.0f);
            unit.Facing = 99.0f;
            unit.FaceNow(99.0f);
            unit.IsPaused = false;
            unit.Scale = 9.0f;
            unit.FlyHeight = 9.0f;
            unit.Tint(1, 2, 3, 4);
            unit.Kill();

            Expect.Near(450.0f, unit.Life, what + ": life after a set");
            Expect.True(unit.IsPaused, what + ": paused after a set");
            Expect.Near(2.5f, unit.Scale, what + ": scale after a set");
            Expect.Near(120.0f, unit.FlyHeight, what + ": fly height after a set");
            Expect.Equal(0, world.Tints.Count, what + ": no tint reached the game");
            Expect.Equal(0, world.KillCalls, what + ": no kill reached the game");
            Expect.Near(10.0f, unit.X, what + ": x after PlaceAt");
            Expect.Near(45.0f, unit.Facing, what + ": facing after a set");
            Expect.Equal(0, world.GoneCalls, what + ": no call to the game for the gone unit");
            Expect.Equal(calls, world.UnitCalls.Count, what + ": no action reached the game");
        }

        /// <summary>A static dictionary keyed by the unit object loads, and finds a unit by its object.</summary>
        public static void DictionaryKey(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            KeyedNames.Names[unit] = "footman";
            Expect.Equal("footman", KeyedNames.Names[unit], "the unit's name");
            KeyedNames.Names.Remove(unit);
        }

        /// <summary>Remove ends the unit once, removes it from the game, and forgets it.</summary>
        public static void Remove(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var found = Unit.Of(handle)!;
            found.Remove();
            found.Remove();
            Expect.True(found.HasEnded, "the removed unit has ended");
            Expect.Equal(1, world.RemovedUnits.Count, "the units the game was asked to remove");
            Expect.Same(handle, world.RemovedUnits[0], "the handle removed");
            Expect.True(Unit.Of(handle) == null, "the unit is forgotten after removal");
        }

        /// <summary>A unit created for an owner has that owner, and ends with it.</summary>
        public static void OwnedByOwner(FakeWorld world)
        {
            var log = new List<string>();
            var owner = new TestScope("owner", log);
            var made = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 0f, 0f, owner, 0f);
            Expect.Same(owner, made.Parent, "the owner of the unit");
            owner.End();
            Expect.Equal(1, world.RemovedUnits.Count, "the units the game was asked to remove");
            Expect.Same(made.Handle, world.RemovedUnits[0], "the handle removed");
        }

        /// <summary>A unit is in the scope its Create line names, and outlives another scope that ends.</summary>
        public static void NotOwnedByCurrent(FakeWorld world)
        {
            var log = new List<string>();
            var owner = new TestScope("owner", log);
            var kept = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 0f, 0f, Game.Instance, 0f);
            Expect.Same(Game.Instance, kept.Parent, "the unit is in the scope its line names");
            owner.End();
            Expect.True(!kept.HasEnded, "the unit outlives another scope");
        }

        /// <summary>Create of a class gives an object of that class, made from its registered id.</summary>
        public static void CreateGeneric(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            var made = Unit.Create<TestHero>(Player.Get(0), 0f, 0f, Game.Instance, 0f);
            Expect.Equal(ObjectTypes.FourCC("H001"), made.TypeId, "the type id");
        }

        /// <summary>Unit.Create puts the unit at the x and y it is given, made by its class or by its type id.</summary>
        public static void CreatePlace(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            var made = Unit.Create<TestHero>(Player.Get(0), 30f, -40f, Game.Instance);
            Expect.Near(30f, made.X, "the x of Create<T>");
            Expect.Near(-40f, made.Y, "the y of Create<T>");
            var plain = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(1), -75f, 120f, Game.Instance);
            Expect.Near(-75f, plain.X, "the x of Create with a type id");
            Expect.Near(120f, plain.Y, "the y of Create with a type id");
        }

        /// <summary>When two units' OnLeave throw, the sweep still ends both, and the error is logged.</summary>
        public static void SweepContinuesAfterError(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h002"), () => new ThrowingLeave());
            var first = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h002")))!;
            var second = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h002")))!;
            world.VanishUnit(first.Handle);
            world.VanishUnit(second.Handle);
            world.Advance(0.3f);
            Expect.True(first.HasEnded, "the first unit has ended");
            Expect.True(second.HasEnded, "the second unit has ended");
            Expect.True(world.Logged.Contains("Moonwell: ThrowingLeave.OnLeave failed: boom"), "the logged error");
        }

        /// <summary>A component added inside OnLeave is added, then ends with its unit, and leaves nothing behind.</summary>
        public static void AddInOnLeave(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h003"), () => new AddingUnit());
            var made = (AddingUnit)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h003")))!;
            TestLog.Lines.Clear();
            made.Remove();
            Expect.True(made.Added != null && made.Added.HasEnded, "the tally added in OnLeave has ended");
            ExpectLog(new string[] { "tally added", "tally removed" }, "the log");
        }

        /// <summary>A unit entering is taken in when its type is registered, or once a game component wants OnUnitCreated.</summary>
        public static void Enter(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());

            var registered = world.NewUnit(ObjectTypes.FourCC("H001"), hero: true);
            Inbound.Entered(registered);
            Expect.True(KnownUnits.Find(registered) != null, "a registered unit is taken in");

            var plain = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            Inbound.Entered(plain);
            Expect.True(KnownUnits.Find(plain) == null, "an unregistered unit is not taken in");

            var watcher = Game.Instance.Add(new EnterWatcher());
            var later = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            Inbound.Entered(later);
            Expect.True(KnownUnits.Find(later) != null, "the unit is taken in once a component wants it");
            Expect.Same(KnownUnits.Find(later), watcher.Seen, "the unit given to OnUnitCreated");
        }

        /// <summary>A ground unit's fly height shows only after Amrf is added and removed (seen 10-21): FlyHeight does that once per unit, the first time it sets, and one native call per set after; a unit that flies gets no trick.</summary>
        public static void FlyHeightGroundUnit(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            var amrf = FakeWorld.CrowForm;

            unit.FlyHeight = 150.0f;

            Expect.True(world.Floats(handle), "the ground unit floats after the first set");
            Expect.Equal(2, world.AbilityCalls.Count, "ability calls for the trick");
            Expect.Equal("add " + amrf, world.AbilityCalls[0], "the trick adds Amrf");
            Expect.Equal("remove " + amrf, world.AbilityCalls[1], "the trick removes Amrf");
            Expect.Near(150.0f, unit.FlyHeight, "the height");

            unit.FlyHeight = 300.0f;
            unit.FlyHeight = 0.0f;
            unit.FlyHeight = 80.0f;

            Expect.Equal(2, world.AbilityCalls.Count, "no second trick");
            Expect.True(world.Floats(handle), "still floating");
            Expect.Near(80.0f, unit.FlyHeight, "the last height");

            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            other.FlyHeight = 10.0f;
            Expect.Equal(4, world.AbilityCalls.Count, "another unit gets its own trick");

            var birdHandle = world.NewUnit(ObjectTypes.FourCC("hgry"));
            world.MakeFlying(birdHandle);
            var bird = Unit.Of(birdHandle)!;
            bird.FlyHeight = 200.0f;
            Expect.Equal(4, world.AbilityCalls.Count, "a unit that flies gets no trick");
            Expect.True(world.Floats(birdHandle), "the flyer floats");
        }

        /// <summary>A unit's most life and most mana are whole numbers the game clamps the life and mana down to (BlzSetUnitMaxHP, seen 10-21).</summary>
        public static void MaxClampsLifeAndMana(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unit.MaxLife = 500.0f;
            unit.Life = 450.0f;
            unit.MaxMana = 200.0f;
            unit.Mana = 150.0f;

            unit.MaxLife = 400.0f;
            unit.MaxMana = 300.0f;

            Expect.Near(400.0f, unit.MaxLife, "most life");
            Expect.Near(400.0f, unit.Life, "life clamped down to the new most");
            Expect.Near(300.0f, unit.MaxMana, "most mana");
            Expect.Near(150.0f, unit.Mana, "mana kept when the most rises");

            unit.MaxLife = 400.7f;
            unit.MaxMana = 300.9f;

            Expect.Near(400.0f, unit.MaxLife, "most life truncated to a whole number");
            Expect.Near(300.0f, unit.MaxMana, "most mana truncated to a whole number");
        }

        /// <summary>What a setter stored is what a unit gives after the game removed it, unread: the whole number the game keeps for the most, and a life or mana clamped to it.</summary>
        public static void MaxLastValues(FakeWorld world)
        {
            var first = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(first)!;
            unit.MaxLife = 400.7f;
            unit.MaxMana = 90.9f;
            unit.Life = 450.0f;
            unit.Mana = 100.0f;
            world.VanishUnit(first);
            Expect.Near(400.0f, unit.MaxLife, "most life: the whole number");
            Expect.Near(90.0f, unit.MaxMana, "most mana: the whole number");
            Expect.Near(400.0f, unit.Life, "life: clamped to the most");
            Expect.Near(90.0f, unit.Mana, "mana: clamped to the most");

            var second = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var lowered = Unit.Of(second)!;
            lowered.MaxLife = 500.0f;
            lowered.Life = 450.0f;
            lowered.MaxMana = 200.0f;
            lowered.Mana = 150.0f;
            lowered.MaxLife = 300.5f;
            lowered.MaxMana = 100.0f;
            world.VanishUnit(second);
            Expect.Near(300.0f, lowered.Life, "life: falls to the lowered most");
            Expect.Near(100.0f, lowered.Mana, "mana: falls to the lowered most");

            var third = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var manaless = Unit.Of(third)!;
            manaless.MaxMana = 0.0f;
            manaless.Mana = -5.0f;
            world.VanishUnit(third);
            Expect.Near(0.0f, manaless.Mana, "mana of a unit without mana: 0, not negative");
        }

        /// <summary>A unit that already has Amrf gets no add and remove (the remove would take its own ability away), and floats at once.</summary>
        public static void FlyHeightWithAmrf(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.SetAbilityLevel(handle, FakeWorld.CrowForm, 1);
            var unit = Unit.Of(handle)!;

            unit.FlyHeight = 150.0f;

            Expect.Equal(0, world.AbilityCalls.Count, "no ability call");
            Expect.True(world.Floats(handle), "the unit floats");
            Expect.Near(150.0f, unit.FlyHeight, "the height");
        }

        /// <summary>A removed unit reads false for IsPaused before the sweep (every getter gives 0, seen 10-21): the last value stays.</summary>
        public static void PausedGoneBeforeSweep(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.IsPaused = true;
            Expect.True(unit.IsPaused, "paused read");

            world.VanishUnit(handle);

            Expect.True(unit.IsPaused, "paused before the sweep");
            world.Advance(0.3f);
            Expect.True(unit.IsGone, "the sweep found the unit gone");
            Expect.True(unit.IsPaused, "paused after the sweep");

            var live = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            live.IsPaused = true;
            Expect.True(live.IsPaused, "a live unit reads true");
            live.IsPaused = false;
            Expect.True(!live.IsPaused, "a live unit reads false");
        }

        /// <summary>The game removes a unit and every getter reads 0 before the sweep finds it (seen 10-21): the last values stay, and a real 0 of a live unit is still read.</summary>
        public static void GoneBeforeSweep(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            SetAndRead(world, unit);
            Expect.Equal(6, unit.InventorySize, "inventory size read");

            world.VanishUnit(handle);

            Expect.True(!unit.IsGone, "the sweep has not run");
            ExpectLastValues(unit, "before the sweep");
            world.Advance(0.3f);
            Expect.True(unit.IsGone, "the sweep found the unit gone");
            ExpectLastValues(unit, "after the sweep");

            // A unit never read keeps nothing to give back, and the zero it reads is the last value.
            var unread = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            world.VanishUnit(unread.Handle);
            Expect.Near(0.0f, unread.Life, "unread: life");
            Expect.Near(1.0f, unread.Scale, "unread: scale stays the default, not 0");
            Expect.True(!unread.IsGone, "unread: still not swept");

            // A live unit whose value really is 0 is read as 0.
            var live = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            live.PlaceAt(10.0f, 20.0f);
            live.Life = 50.0f;
            Expect.Near(10.0f, live.X, "live: x read");
            Expect.Near(50.0f, live.Life, "live: life read");
            live.PlaceAt(0.0f, 0.0f);
            live.Life = 0.0f;
            Expect.Near(0.0f, live.X, "live: x is 0");
            Expect.Near(0.0f, live.Y, "live: y is 0");
            Expect.Near(0.0f, live.Life, "live: life is 0");
        }

        /// <summary>A read inside Local.For of a unit the game removed gives the last value as well, and leaves it as it was.</summary>
        public static void GoneBeforeSweepInLocal(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;
            unit.PlaceAt(10.0f, 20.0f);
            Expect.Near(10.0f, unit.X, "x read");
            world.VanishUnit(handle);

            var inside = 0.0f;
            Local.For(Player.Get(0), () => inside = unit.X);

            Expect.Near(10.0f, inside, "inside Local.For");
            Expect.Near(10.0f, unit.X, "outside");

            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var lively = Unit.Of(other)!;
            lively.Life = 50.0f;
            lively.Scale = 2.5f;
            Expect.Near(50.0f, lively.Life, "life read");
            var untouched = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            world.VanishUnit(other);
            world.VanishUnit(untouched.Handle);

            var life = 0.0f;
            var scale = 0.0f;
            var plain = 0.0f;
            Local.For(Player.Get(0), () =>
            {
                life = lively.Life;
                scale = lively.Scale;
                plain = untouched.Scale;
            });

            Expect.Near(50.0f, life, "life inside Local.For");
            Expect.Near(2.5f, scale, "scale inside Local.For");
            Expect.Near(1.0f, plain, "an unset scale inside Local.For is the default, not 0");
            Expect.Near(50.0f, lively.Life, "life outside");
            Expect.Near(1.0f, untouched.Scale, "an unset scale outside");
        }

        /// <summary>A read, after a unit, item or destructable left the game, of a member Moonwell kept no value for is reported in a development build, once; one read or set while it was in the game is not (decision 270).</summary>
        public static void UnkeptReadReported(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unit.PlaceAt(10.0f, 20.0f);
            Expect.Near(10.0f, unit.X, "x read while the unit is in the game");
            unit.Facing = 45.0f;
            world.VanishUnit(unit.Handle);
            var before = world.Printed.Count;

            Expect.Near(10.0f, unit.X, "the x read before");
            Expect.Near(45.0f, unit.Facing, "the facing set before");
            Expect.Equal(before, world.Printed.Count, "a value read or set before is not reported");

            // One line reads it both times, as a report is counted by the line it comes from.
            float ReadY() => unit.Y;
            Expect.Near(0.0f, ReadY(), "a y never read, before the sweep");
            world.Advance(0.3f);
            Expect.True(unit.IsGone, "the sweep found the unit gone");
            Expect.Near(0.0f, ReadY(), "a y never read, after the sweep");
#if DEBUG
            Expect.Equal(before + 1, world.Printed.Count, "a value never read is reported, once");
            Expect.True(world.Printed[before].Contains("Unit.Y"), "the report names the member and the unit: " + world.Printed[before]);
#else
            Expect.Equal(before, world.Printed.Count, "a release build reports nothing");
#endif

            var removed = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var item = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var tree = Destructable.Of(world.NewDestructable(ObjectTypes.FourCC("dfoo")))!;
            removed.Remove();
            world.VanishItem(item.Handle);
            world.VanishDestructable(tree.Handle);
            before = world.Printed.Count;

            Expect.Equal(0, removed.Level, "a level never read, of a unit Moonwell removed");
            Expect.Equal(0, item.Charges, "an item's charges never read");
            Expect.Near(0.0f, tree.MaxLife, "a destructable's most life never read");
#if DEBUG
            Expect.Equal(before + 3, world.Printed.Count, "each is reported");
            Expect.True(world.Printed[before].Contains("Unit.Level"), "the unit's: " + world.Printed[before]);
            Expect.True(world.Printed[before + 1].Contains("Item.Charges"), "the item's: " + world.Printed[before + 1]);
            Expect.True(world.Printed[before + 2].Contains("Destructable.MaxLife"), "the destructable's: " + world.Printed[before + 2]);
#else
            Expect.Equal(before, world.Printed.Count, "a release build reports none of them");
#endif
        }

        /// <summary>Where a unit died is kept at a death Moonwell hears, so a timer that first reads the place once the corpse is gone gets it, with nothing reported (decision 270).</summary>
        public static void DeathKeepsPlace(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var dummy = (Dummy)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000")))!;
            dummy.PlaceAt(300.0f, -200.0f);
            dummy.Kill();
            world.VanishUnit(dummy.Handle);
            world.Advance(0.3f);
            var before = world.Printed.Count;

            Expect.True(dummy.IsGone, "the corpse is gone");
            Expect.Near(300.0f, dummy.X, "the x of the death");
            Expect.Near(-200.0f, dummy.Y, "the y of the death");
            Expect.Equal(before, world.Printed.Count, "and nothing is reported");
        }

        /// <summary>A unit's TypeId is the game's type now: a morph or a building's upgrade changes it, while the unit keeps the object, the class and the default object it came in with; once the unit is gone it reads the type it last had, also when that was never read (decision 274).</summary>
        public static void TypeIdFollowsMorph(FakeWorld world)
        {
            var hall = ObjectTypes.FourCC("h000");
            var keep = ObjectTypes.FourCC("hkee");
            ObjectTypes.Unit(hall, () => new Dummy());
            var unit = Unit.Of(world.NewUnit(hall))!;
            var first = unit.Default;

            world.MorphUnit(unit.Handle, keep);

            Expect.Equal(keep, unit.TypeId, "the type after the morph");
            Expect.True(unit is Dummy, "the class it came in as");
            Expect.Same(unit, Unit.Of(unit.Handle)!, "the same object for the handle");
            Expect.Same(first, unit.Default, "its default object stays its class's");
            Expect.Equal(hall, unit.Default.TypeId, "which has the type it came in as");
            var local = 0;
            Local.For(Player.Get(0), () => local = unit.TypeId);
            Expect.Equal(keep, local, "the type inside Local.For");

            world.MorphUnit(unit.Handle, hall);
            Expect.Equal(hall, unit.TypeId, "the type after the morph back");

            world.MorphUnit(unit.Handle, keep);
            world.Advance(0.3f);
            world.VanishUnit(unit.Handle);
            world.Advance(0.3f);
            Expect.True(unit.IsGone, "the sweep found the unit gone");
            Expect.Equal(keep, unit.TypeId, "a gone unit reads the type it last had, though it was never read while it had it");
        }

        /// <summary>A unit's default reads its type's declared values, whatever the unit's own are now, and is no unit: a hero's is a HeroDefault.</summary>
        public static void DefaultReadsTypeValues(FakeWorld world)
        {
            var paladin = ObjectTypes.FourCC("Hpal");
            world.SetTypeValue(paladin, "umpm", 300);
            world.SetTypeValue(paladin, "ustr", 22);
            var unit = Unit.Of(world.NewUnit(paladin, hero: true))!;

            unit.MaxMana = 50.0f;

            Expect.Near(50.0f, unit.MaxMana, "the unit's own most mana");
            Expect.Near(300.0f, unit.Default.MaxMana, "the default's most mana");
            Expect.True(unit.Default is HeroDefault, "a hero's default is a HeroDefault");
            Expect.Equal(22, ((HeroDefault)unit.Default).Strength, "the hero default's strength");
            Expect.Equal(1, unit.Default.Level, "a hero's default level");
            Expect.Equal(paladin, unit.Default.TypeId, "the default's type id");
        }

        /// <summary>There is one default per type: units of a type share it, a registered class's is made by its maker and is the one Default gives for the class, and a class never registered has one of its own.</summary>
        public static void DefaultOncePerType(FakeWorld world)
        {
            var footman = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var knight = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hkni")))!;
            Expect.Same(footman.Default, other.Default, "two footmen's default");
            Expect.True(!object.ReferenceEquals(footman.Default, knight.Default), "a knight's default is its own");
            Expect.Equal("UnitDefault", Names.NameOf(footman.Default), "a footman's default reads the type");

            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new TestHero());
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), hero: true))!;
            var declared = Hero.DefaultOf<TestHero>();
            Expect.Same(declared, hero.Default, "a registered class's default and its unit's");
            Expect.Same(declared, new TestHero().Default, "the default of a TestHero made with no handle");
            Expect.Same(declared, Unit.DefaultOf<TestHero>(), "the class's default from Unit and from Hero");
            Expect.Equal(ObjectTypes.FourCC("H001"), declared.TypeId, "the registered default's type id");

            var unregistered = Unit.DefaultOf<Unregistered>();
            Expect.Same(unregistered, Unit.DefaultOf<Unregistered>(), "an unregistered class's default asked again");
            Expect.Equal(0, unregistered.TypeId, "the unregistered default has no type id");

            ObjectTypes.Item(ObjectTypes.FourCC("I001"), () => new TestOrb());
            var orb = Item.Of(world.NewItem(ObjectTypes.FourCC("I001")))!;
            Expect.Same(Item.DefaultOf<TestOrb>(), orb.Default, "a registered item class's default and its item's");
            var potion = Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!;
            Expect.Same(potion.Default, Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!.Default, "two potions' default");
            Expect.Equal("ItemDefault", Names.NameOf(potion.Default), "a potion's default reads the type");
            Expect.Equal(ObjectTypes.FourCC("phea"), potion.Default.TypeId, "the potion default's type id");
        }

        /// <summary>A unit class whose constructor counts the objects made of it.</summary>
        private class CountedUnit : Unit
        {
            /// <summary>The constructions so far.</summary>
            public static int Made;

            /// <summary>Counts.</summary>
            public CountedUnit()
            {
                Made++;
            }
        }

        /// <summary>A class under CountedUnit, which runs its constructor too.</summary>
        private sealed class CountedVeteran : CountedUnit
        {
        }

        /// <summary>
        /// When a class's constructor runs, as the game's Lua and .NET both run it: when the class is registered (once, on an object that
        /// is not kept), for each unit made, and once more, on an object that is not kept, for the first read of the class's default
        /// through a plain Unit (Default, TypeDefault, Unit.DefaultOf&lt;T&gt;()); never for a later read, nor for a unit type no class
        /// declares. A class under another runs its base's constructor too.
        /// </summary>
        public static void DefaultConstructorRuns(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("h0c1");
            var under = ObjectTypes.FourCC("h0c2");
            CountedUnit.Made = 0;

            ObjectTypes.Unit(type, () => new CountedUnit());
            Expect.Equal(1, CountedUnit.Made, "registering a class runs its constructor once");
            ObjectTypes.Unit(under, () => new CountedVeteran());
            Expect.Equal(2, CountedUnit.Made, "registering the class under it runs the base's constructor once more");

            var first = Unit.Of(world.NewUnit(type))!;
            var second = Unit.Of(world.NewUnit(type))!;
            Expect.Equal(4, CountedUnit.Made, "a constructor runs for each unit");

            Expect.Near(0.0f, first.Default.MaxLife, "a default");
            Expect.Equal(5, CountedUnit.Made, "the first read of the class's default runs its constructor once");
            Expect.Near(0.0f, second.Default.MaxLife, "another unit's default");
            Expect.Near(0.0f, first.TypeDefault.MaxLife, "the type's default");
            Expect.Near(0.0f, Unit.DefaultOf<CountedUnit>().MaxLife, "the class's default");
            Expect.Equal(5, CountedUnit.Made, "a later read of it runs none");

            var veteran = Unit.Of(world.NewUnit(under))!;
            Expect.Equal(6, CountedUnit.Made, "a unit of the class under it runs the base's constructor once");
            Expect.Same(veteran.Default, Unit.DefaultOf<CountedVeteran>(), "the class under it has a default of its own");
            Expect.Equal(7, CountedUnit.Made, "its first default read runs the base's constructor once more");

            Expect.Equal(type, Unit.DefaultOf<CountedUnit>().TypeId, "the first class's default is still its own");
            var footman = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.Near(0.0f, footman.Default.MaxLife, "a type no class declares");
            Expect.Equal(7, CountedUnit.Made, "its default runs no constructor");
        }

        /// <summary>The default object of a unit the runtime or the game has removed still reads its type's values, not the unit's last ones.</summary>
        public static void DefaultOfRemovedUnit(FakeWorld world)
        {
            var footman = ObjectTypes.FourCC("hfoo");
            world.SetTypeValue(footman, "uhpm", 420);
            var removed = Unit.Of(world.NewUnit(footman))!;
            var handle = world.NewUnit(footman);
            var vanished = Unit.Of(handle)!;
            removed.MaxLife = 100.0f;
            vanished.MaxLife = 200.0f;

            removed.Remove();
            world.VanishUnit(handle);

            Expect.Near(100.0f, removed.MaxLife, "the removed unit's last most life");
            Expect.Near(420.0f, removed.Default.MaxLife, "the removed unit's default");
            Expect.Near(420.0f, vanished.Default.MaxLife, "the vanished unit's default before the sweep");
            world.Advance(0.3f);
            Expect.True(vanished.IsGone, "the sweep found the unit gone");
            Expect.Near(420.0f, vanished.Default.MaxLife, "the vanished unit's default after the sweep");
        }

        /// <summary>A default is values only: reading one calls no native and makes no unit, and it never changes the unit it came from.</summary>
        public static void DefaultMakesNoUnit(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("h0lv");
            world.SetTypeValue(id, "uhpm", 600);
            ObjectTypes.Unit(id, () => new LeavingUnit());
            var unit = Unit.Of(world.NewUnit(id))!;
            var item = Item.Of(world.NewItem(ObjectTypes.FourCC("phea")))!;
            var units = world.RemovedUnits.Count;
            TestLog.Lines.Clear();
            // Which type a unit or an item is takes the game's word; the values of its default do not.
            var typeDefault = unit.TypeDefault;
            var itemDefault = item.Default;
            world.CallsThrow = true;

            var life = unit.Default.MaxLife;
            var again = typeDefault.MaxLife;
            var charges = itemDefault.Charges;

            world.CallsThrow = false;
            Expect.Near(600.0f, life, "the default's most life");
            Expect.Near(600.0f, again, "the type's default's most life");
            Expect.Equal(0, charges, "an item type the table does not hold");
            Expect.Equal(0, TestLog.Lines.Count, "OnLeave runs");
            Expect.Equal(0, world.Logged.Count, "errors reported");
            Expect.Equal(units, world.RemovedUnits.Count, "units the game was asked to remove");
            Expect.Same(unit, Unit.Of(unit.Handle), "the unit is still known");
            Expect.True(unit.IsAlive, "the unit is still alive");
        }

        /// <summary>A unit that logs when it leaves.</summary>
        private sealed class LeavingUnit : Unit
        {
            /// <summary>Logs leave.</summary>
            protected override void OnLeave()
            {
                TestLog.Lines.Add("leave");
            }
        }

        /// <summary>A unit whose constructor reads its own default object.</summary>
        private sealed class ReadsDefault : Unit
        {
            /// <summary>Reads the default's most life.</summary>
            public ReadsDefault()
            {
                MaxMana = Default.MaxLife;
            }
        }

        /// <summary>A unit whose constructor reads its class's default object.</summary>
        private sealed class ReadsDefaultOfClass : Unit
        {
            /// <summary>Reads the class's default's most life.</summary>
            public ReadsDefaultOfClass()
            {
                MaxMana = Unit.DefaultOf<ReadsDefaultOfClass>().MaxLife;
            }
        }

        /// <summary>Fails unless the action throws a MoonwellException that says the class's default object is read while its constructor runs. In Lua a nested class's name starts with its outer class's (UnitCases+ReadsDefault).</summary>
        private static void ExpectReadWhileMade(string className, System.Action action, string what)
        {
            var message = "";
            try
            {
                action();
            }
            catch (MoonwellException error)
            {
                message = error.Message;
            }

            var expected = className + "'s default object is read while its constructor runs; read the field itself";
            Expect.True(message.EndsWith(expected, System.StringComparison.Ordinal), what + ": expected " + expected + ", got " + message);
        }

        /// <summary>A class's default object read while its constructor runs is what the constructor is making: it fails with a message, not by making the default again and again.</summary>
        public static void DefaultReadInItsConstructor(FakeWorld world)
        {
            ExpectReadWhileMade("ReadsDefault", () => new ReadsDefault(), "Default in the constructor of a class not registered");
            ExpectReadWhileMade("ReadsDefaultOfClass", () => Unit.DefaultOf<ReadsDefaultOfClass>(), "Unit.DefaultOf<T>() in T's constructor");

            // A registration reports its constructor's error, so the classes after it still register.
            var before = world.Logged.Count;
            ObjectTypes.Unit(ObjectTypes.FourCC("h0rd"), () => new ReadsDefault());
            var expected = "ReadsDefault's default object is read while its constructor runs; read the field itself";
            Expect.True(world.Logged.Count > before && world.Logged[before].Contains(expected), "Default in the constructor of a registered class, logged: " + (world.Logged.Count > before ? world.Logged[before] : "nothing"));

            // Nothing is left half made: a later ask gives the same message, not a default.
            ExpectReadWhileMade("ReadsDefault", () => new ReadsDefault(), "Default in the constructor, asked again");
        }

        /// <summary>A unit whose constructor reads the default object of a class registered after it, as Drillmaster's reads Lancer's.</summary>
        private sealed class ReadsLaterDefault : Unit
        {
            /// <summary>The default object the last constructor read.</summary>
            public static UnitDefault? Seen;

            /// <summary>Reads RegisteredLater's default object.</summary>
            public ReadsLaterDefault()
            {
                Seen = Unit.DefaultOf<RegisteredLater>();
            }
        }

        /// <summary>A unit class registered after ReadsLaterDefault.</summary>
        private sealed class RegisteredLater : Unit
        {
        }

        /// <summary>A constructor that reads the default object of a class registered after its own, as the build's registry runs them, gets the one default of that class: its maker's object, with its type id, whatever the order.</summary>
        public static void DefaultOfClassRegisteredLater(FakeWorld world)
        {
            var first = ObjectTypes.FourCC("h0ra");
            var later = ObjectTypes.FourCC("h0rb");
            ReadsLaterDefault.Seen = null;

            // As the build's registry: every id first, then the makers in the order of the classes' names.
            Runtime.Install(new TestMap(), () =>
            {
                ObjectTypes.Id<ReadsLaterDefault>(first);
                ObjectTypes.Id<RegisteredLater>(later);
                ObjectTypes.Unit(first, () => new ReadsLaterDefault());
                ObjectTypes.Unit(later, () => new RegisteredLater());
            });

            var seen = ReadsLaterDefault.Seen;
            Expect.True(seen != null, "the default was read");
            Expect.Same(seen, Unit.DefaultOf<RegisteredLater>(), "the class's default");
            Expect.Same(seen, Unit.Of(world.NewUnit(later))!.Default, "the default of a unit of the type");
            Expect.Equal(later, seen!.TypeId, "the default's type id");
        }

        /// <summary>A setup of its own (not the build's registry, which Runtime.Install runs) that registers a class whose constructor reads the default object of a class whose id is registered and whose maker is not yet: that class's own object, kept as its type's one default.</summary>
        public static void DefaultOfClassWithoutItsMakerYet(FakeWorld world)
        {
            var first = ObjectTypes.FourCC("h0rc");
            var later = ObjectTypes.FourCC("h0rd");
            ReadsLaterDefault.Seen = null;

            ObjectTypes.Id<ReadsLaterDefault>(first);
            ObjectTypes.Id<RegisteredLater>(later);
            ObjectTypes.Unit(first, () => new ReadsLaterDefault());
            ObjectTypes.Unit(later, () => new RegisteredLater());

            var seen = ReadsLaterDefault.Seen;
            Expect.True(seen != null, "the default was read");
            Expect.Same(seen, Unit.DefaultOf<RegisteredLater>(), "the class's default");
            Expect.Same(seen, Unit.Of(world.NewUnit(later))!.Default, "the default of a unit of the type");
            Expect.Equal(later, seen!.TypeId, "the default's type id");
        }

        /// <summary>A unit class that is never registered, whose default is first asked for from an object of it.</summary>
        private sealed class AskedFromObject : Unit
        {
        }

        /// <summary>A kind base as Moonwell.Objects writes one: <c>Default</c> hidden by a view of the class's values over this object, so two objects of a class have two views.</summary>
        private class ViewedUnit : Unit
        {
            private ViewedFields? view;

            public new ViewedFields Default => view ??= new ViewedFields(this);

            protected internal override UnitDefault? DeclaredDefault() => Default;
        }

        private sealed class ViewedFields : UnitDefault
        {
            public ViewedFields(Unit owner)
                : base(owner)
            {
            }
        }

        private sealed class ViewedFootman : ViewedUnit
        {
        }

        private sealed class ViewedKnight : ViewedUnit
        {
        }

        /// <summary>A class's default is one thing: any two reads of it are equal, also from two objects of the class and from the class, for == and !=, Equals and a key of a dictionary, and the default of another class is not equal to it.</summary>
        public static void DefaultsOfOneClassAreEqual(FakeWorld world)
        {
            var first = new ViewedFootman();
            var second = new ViewedFootman();
            Unit core = first;
            Expect.True(first.Default == first.Default, "one object's default read twice");
            Expect.True(first.Default == second.Default, "the default of two objects of a class");
            Expect.True(first.Default == core.Default, "the kind base's default and the core's");
            Expect.True(first.Default == Unit.DefaultOf<ViewedFootman>(), "an object's default and the class's");
            Expect.True(Unit.DefaultOf<ViewedFootman>() == Unit.DefaultOf<ViewedFootman>(), "the class's default read twice");
            Expect.True(first.Default.Equals(second.Default), "Equals of the defaults of two objects");
            Expect.True(!(first.Default != second.Default), "!= of the defaults of two objects");
            Expect.True(first.Default.GetHashCode() == second.Default.GetHashCode(), "one hash for a class's default");
            var counted = new Dictionary<UnitDefault, int> { [first.Default] = 1 };
            Expect.Equal(1, counted[second.Default], "a default of the class is the dictionary's key");
            Expect.True(first.Default != new ViewedKnight().Default, "the default of another class");
            Expect.True(Unit.DefaultOf<ViewedFootman>() != Unit.DefaultOf<ViewedKnight>(), "the defaults of two classes");
            Expect.True(first.Default != null, "a default is not null");

            var footman = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.True(footman.Default == Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!.Default, "a plain type's default read from two units");
            Expect.True(footman.Default == footman.Default, "a plain type's default read twice");
            Expect.True(footman.Default != Unit.Of(world.NewUnit(ObjectTypes.FourCC("hkni")))!.Default, "the defaults of two plain types");
        }

        /// <summary>An item class that is never registered, whose default is first asked for from an object of it.</summary>
        private sealed class ItemAskedFromObject : Item
        {
        }

        /// <summary>The default of a class that is not registered is the same whether it is first asked for from an object of the class or from the class.</summary>
        public static void DefaultOfUnregisteredFromObject(FakeWorld world)
        {
            var first = new AskedFromObject().Default;
            Expect.Same(first, Unit.DefaultOf<AskedFromObject>(), "the class's default");

            var item = new ItemAskedFromObject().Default;
            Expect.Same(item, Item.DefaultOf<ItemAskedFromObject>(), "the item class's default");
        }

        /// <summary>A type no class declares and the build's table does not hold has an empty name on its default, not none.</summary>
        public static void DefaultNameOfUnknownTypeIsEmpty(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h0we")))!;
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("H0we"), hero: true))!;

            Expect.Equal("", unit.Default.Name, "the unit's default name");
            Expect.Equal("", hero.Default.Name, "the hero's default name");
            Expect.Equal("Made in World Editor: ", "Made in World Editor: " + unit.Default.Name, "the name in a string");
        }

        /// <summary>A unit of a class registered for a type, made with no handle.</summary>
        private sealed class TypedUnit : Unit
        {
        }

        /// <summary>A unit with no handle, as one is while its constructor runs, calls no native for its members: a set does nothing and a read gives 0 (the scale 1, a name empty); what its type declares is on its Default.</summary>
        public static void SharedWithoutHandle(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("h0rc");
            ObjectTypes.Unit(id, () => new TypedUnit());
            world.SetTypeValue(id, "umpm", 300);
            world.SetTypeValue(id, "usca", 1.5f);
            world.SetTypeValue(id, "unam", "Recorder");
            var unit = new TypedUnit();
            world.CallsThrow = true;

            unit.MaxLife = 800.7f;
            unit.MaxMana = 5.0f;
            unit.Mana = 4.0f;
            unit.Scale = 2.5f;
            unit.FlyHeight = 150.5f;
            unit.Name = "Champion";
            var maxMana = unit.MaxMana;
            var maxLife = unit.MaxLife;
            var mana = unit.Mana;
            var level = unit.Level;
            var scale = unit.Scale;
            var flyHeight = unit.FlyHeight;
            var name = "x";
            Local.For(Player.Get(0), () => name = unit.Name);
            var icon = unit.Icon;
            var given = unit.GivenName;
            var defaultMana = unit.Default.MaxMana;
            var defaultScale = unit.Default.Scale;
            var defaultName = "";
            Local.For(Player.Get(0), () => defaultName = unit.Default.Name);

            world.CallsThrow = false;
            Expect.Near(0.0f, maxMana, "most mana with no handle");
            Expect.Near(0.0f, maxLife, "most life");
            Expect.Near(0.0f, mana, "mana");
            Expect.Equal(0, level, "level");
            Expect.Near(1.0f, scale, "scale");
            Expect.Near(0.0f, flyHeight, "fly height");
            Expect.Equal("", name, "name");
            Expect.Equal("", icon, "icon");
            Expect.Equal("", given, "given name");
            Expect.Near(300.0f, defaultMana, "the most mana its type declares, on its default");
            Expect.Near(1.5f, defaultScale, "the scale its type declares, on its default");
            Expect.Equal("Recorder", defaultName, "the name its type declares, on its default");
        }

        /// <summary>A unit's level is the game's: it reads the level the game has, which no member sets.</summary>
        public static void LevelSetWithHandleDoesNothing(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            var unit = Unit.Of(handle)!;

            Expect.Equal(1, unit.Level, "the level");
            Expect.Equal(1, world.LevelOf(handle), "the game's level");
        }

        /// <summary>A replace whose new unit cannot be made leaves the unit as it was, shown or hidden, and the failure still reaches the caller.</summary>
        public static void ReplaceThatFailsKeepsTheUnit(FakeWorld world)
        {
            var unmade = ObjectTypes.FourCC("zzzz");
            world.Unmakeable.Add(unmade);
            var shown = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 10.0f, 20.0f, Player.One);
            Expect.Throws<MoonwellException>(() => shown.Replace(unmade, Player.One), "no unit of the type");
            Expect.Equal(false, shown.HasEnded, "the unit is still there");
            Expect.Equal(false, shown.IsHidden, "and shown");
            Expect.Equal(false, world.HiddenUnits.Contains(shown.Handle), "the game does not hold it hidden");

            var hidden = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 10.0f, 20.0f, Player.One);
            hidden.IsHidden = true;
            Expect.Throws<MoonwellException>(() => hidden.Replace(unmade, Player.One), "no unit of the type for a hidden one");
            Expect.Equal(true, hidden.IsHidden, "a hidden unit stays hidden");
            Expect.Equal(false, hidden.HasEnded, "and there");
        }

        /// <summary>The values SetAndRead left, as a unit the game removed gives them.</summary>
        private static void ExpectLastValues(Unit unit, string what)
        {
            Expect.Near(450.0f, unit.Life, what + ": life");
            Expect.Near(500.0f, unit.MaxLife, what + ": most life");
            Expect.Near(150.0f, unit.Mana, what + ": mana");
            Expect.Near(200.0f, unit.MaxMana, what + ": most mana");
            Expect.Near(10.0f, unit.X, what + ": x");
            Expect.Near(20.0f, unit.Y, what + ": y");
            Expect.Near(45.0f, unit.Facing, what + ": facing");
            Expect.Near(2.5f, unit.Scale, what + ": scale");
            Expect.Near(120.0f, unit.FlyHeight, what + ": fly height");
            Expect.Equal(3, unit.Level, what + ": level");
            Expect.Equal(6, unit.InventorySize, what + ": inventory size");
        }
    }
}
