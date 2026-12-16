using System;
using System.Collections.Generic;
using Moonwell.AI;

namespace Moonwell.Testing
{
    /// <summary>Cases for Unit.Stun and Unit.Root: the hold, the time and the scope, one buff for all the stuns, the walk a root stops and a brain that waits.</summary>
    public static class UnitHoldCases
    {
        /// <summary>The type of the walkers.</summary>
        private static readonly int WalkerType = ObjectTypes.FourCC("s0hd");

        /// <summary>A footman at a place.</summary>
        private static Unit Footman(FakeWorld world, float x, float y)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            unit.PlaceAt(x, y);
            return unit;
        }

        /// <summary>A stun holds the unit for its seconds and lets go, leaving the map's pause as it is; one with no seconds and no scope does nothing; a longer one stuns on and a shorter one changes nothing; a scope's stun ends with the scope, and the last of two ends the stun.</summary>
        public static void Stuns(FakeWorld world)
        {
            var unit = Footman(world, 0f, 0f);
            Expect.True(!unit.IsStunned, "not stunned");
            unit.Stun(0f);
            Expect.True(!unit.IsStunned && unit.CurrentOrderId == 0, "no seconds and no scope: nothing");

            unit.Stun(2f);
            Expect.True(unit.IsStunned && !unit.IsPaused, "stunned, and the map's pause is not touched");
            Expect.Equal(851973, unit.CurrentOrderId, "it reads the stunned order");
            Expect.True(unit.OrderAt(Orders.Move, 500f, 0f), "a stunned unit takes an order, which waits");
            world.Advance(1f);
            unit.Stun(0.5f);
            world.Advance(0.6f);
            Expect.True(unit.IsStunned, "a shorter stun adds nothing and ends nothing: 1.6 s of 2");
            world.Advance(0.5f);
            Expect.True(!unit.IsStunned && unit.CurrentOrderId != 851973, "over after 2 s");
            Expect.True(unit.Order(Orders.Stop), "orders again");

            unit.Stun(1f);
            world.Advance(0.5f);
            unit.Stun(2f);
            world.Advance(1.4f);
            Expect.True(unit.IsStunned, "a longer stun in the first: on until the last ends, 1.9 s after the first, the second ends at 2.5");
            world.Advance(0.7f);
            Expect.True(!unit.IsStunned && unit.CurrentOrderId != 851973, "2.6 s after, the second one's 2 s from 0.5");

            var log = new List<string>();
            var scope = new TestScope("scope", log);
            unit.Stun(0f, heldBy: scope);
            world.Advance(5f);
            Expect.True(unit.IsStunned, "a scope's stun lasts as long as the scope");
            unit.Stun(1f);
            scope.End();
            Expect.True(unit.IsStunned, "a stun of seconds from another is still on");
            world.Advance(1.1f);
            Expect.True(!unit.IsStunned && unit.CurrentOrderId != 851973, "the scope ended and the seconds ran out");

            unit.IsPaused = true;
            unit.Stun(1f);
            world.Advance(1.1f);
            Expect.True(unit.IsPaused && unit.CurrentOrderId == 851973, "the stun over, the map's pause still holds the unit");
            unit.IsPaused = false;
            Expect.True(unit.CurrentOrderId != 851973, "and the pause over, it is free");
            unit.Stun(3f);
            unit.IsPaused = true;
            unit.IsPaused = false;
            Expect.True(unit.CurrentOrderId == 851973, "the map's pause over, the stun still holds");

            unit.Stun(10f);
            unit.Kill();
            Expect.True(!unit.IsStunned, "a death ends the stun");
        }

        /// <summary>The game's own hold is a count: on twice and off once still holds, a hold keeps the map's pause as it was, the unit reads the stunned order and stands, an order given while held waits and the last of them runs at the end, and with none the order from before runs on; an extra off adds nothing.</summary>
        public static void Holds(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(WalkerType, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f });
            var unit = Unit.Create(WalkerType, Player.One, 0f, 0f, Game.Instance);
            var handle = unit.Handle;
            unit.OrderAt(Orders.Move, 3000f, 0f);
            sim.Run(0.5f);
            sim.World.HoldUnit(handle, true);
            sim.World.HoldUnit(handle, true);
            Expect.True(!unit.IsPaused, "the map's pause is not touched");
            Expect.Equal(851973, unit.CurrentOrderId, "the stunned order");
            var stoodAt = unit.X;
            sim.Run(0.5f);
            Expect.Near(stoodAt, unit.X, "it stands");
            sim.World.HoldUnit(handle, false);
            Expect.Equal(851973, unit.CurrentOrderId, "one off of two: still held");
            sim.Run(0.5f);
            Expect.Near(stoodAt, unit.X, "still standing");
            sim.World.HoldUnit(handle, false);
            sim.World.HoldUnit(handle, false);
            Expect.Equal(Orders.Move, unit.CurrentOrder, "let go: the order from before goes on");
            sim.Run(0.5f);
            Expect.True(unit.X > stoodAt + 100f, "walking again");

            sim.World.HoldUnit(handle, true);
            Expect.True(unit.OrderAt(Orders.Move, 0f, 3000f), "an order given while held is taken");
            sim.World.HoldUnit(handle, false);
            sim.Run(0.5f);
            Expect.True(unit.Y > 100f, "and carried out at the end");
        }

        /// <summary>A unit removed while stunned and rooted lets go of both with no call on the gone unit; a pooled one is given out again free, with the window it had; a hero that dies stunned and rooted is free when revived.</summary>
        public static void HoldsEndWithTheUnit(FakeWorld world)
        {
            var window = 1.0471976f;
            var gone = Footman(world, 0f, 0f);
            var goneHandle = gone.Handle;
            gone.Stun(10f);
            gone.Root(10f);
            Expect.Equal(1, world.HeldCount(goneHandle), "held");
            Expect.Near(0f, world.PropWindowOf(goneHandle), "its window is 0");
            world.GoneCalls = 0;
            gone.Remove();
            Expect.Equal(0, world.HeldCount(goneHandle), "let go on removal");
            Expect.Equal(0, world.GoneCalls, "nothing asked of the unit once it is gone");

            ObjectTypes.Pooled(ObjectTypes.FourCC("hfoo"));
            var first = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 10f, 20f, Game.Instance);
            var handle = first.Handle;
            first.Stun(10f);
            first.Root(10f);
            first.Remove();
            Expect.Equal(0, world.HeldCount(handle), "a pooled unit is let go as it is put away");
            Expect.Near(window, world.PropWindowOf(handle), "with its window back");
            var second = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.Get(0), 30f, 40f, Game.Instance);
            Expect.Same(handle, second.Handle, "given out again");
            Expect.True(!second.IsStunned && !second.IsRooted, "free");
            Expect.True(second.CurrentOrderId != 851973, "and not held");
            Expect.Near(window, world.PropWindowOf(handle), "its window as before");

            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var heroHandle = hero.Handle;
            hero.Stun(10f);
            hero.Root(10f);
            hero.Kill();
            Expect.Equal(0, world.HeldCount(heroHandle), "a hero that dies is let go");
            Expect.True(hero.Revive(1f, 2f), "revived");
            Expect.True(!hero.IsStunned && !hero.IsRooted && hero.CurrentOrderId != 851973, "free once revived");
            Expect.Near(window, world.PropWindowOf(heroHandle), "its window as before");
        }

        /// <summary>A stunned walker stands where it is and carries out the last order it was given when the stun ends, and a rooted one does not walk with its orders going on, keeps a place the map gives it and walks again when the root is over.</summary>
        public static void Walkers(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(WalkerType, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f });
            var stunned = Unit.Create(WalkerType, Player.One, 0f, 0f, Game.Instance);
            stunned.OrderAt(Orders.Move, 1000f, 0f);
            sim.Run(0.1f);
            stunned.Stun(1f);
            var stoodAt = stunned.X;
            sim.Run(0.9f);
            Expect.Near(stoodAt, stunned.X, "a stunned walker stands");
            stunned.OrderAt(Orders.Move, 0f, 1000f);
            sim.Run(0.5f);
            Expect.True(!stunned.IsStunned, "over");
            sim.Run(1f);
            Expect.True(stunned.Y > 100f, "the last order it was given while stunned is carried out");

            var unit = Unit.Create(WalkerType, Player.One, 0f, 500f, Game.Instance);
            unit.Root(2f);
            Expect.True(unit.IsRooted && !unit.IsStunned && !unit.IsPaused, "rooted, not stunned, not paused");
            Expect.Near(300f, unit.MoveSpeed, "its move speed is not touched");
            unit.OrderAt(Orders.Move, 1000f, 500f);
            sim.Run(1f);
            Expect.True(Math.Abs(unit.X) <= 1f, "it does not leave its place");
            Expect.Equal(Orders.Move, unit.CurrentOrder, "its order goes on");
            unit.PlaceAt(300f, 500f);
            sim.Run(0.1f);
            Expect.Near(300f, unit.X, "a place the map gives it is kept");
            sim.Run(1.1f);
            Expect.True(!unit.IsRooted, "over after 2 s");
            sim.Run(1f);
            Expect.True(unit.X > 500f, "it walks on with its order");
        }

        /// <summary>A brain on a stunned unit does not think while the stun lasts, and forgets its last order, so that the unit is ordered anew when it ends; a brain with no tick wakes itself; a rooted unit's brain is refused a move to a place.</summary>
        public static void BrainsWait(FakeWorld world)
        {
            var unit = Footman(world, 0f, 0f);
            var brain = unit.Add(new StepBrain());
            brain.ThinkEvery = 0.1f;
            var thoughts = 0;
            brain.During = () => thoughts++;
            world.Advance(0.5f);
            var before = thoughts;
            Expect.True(before >= 4, "it thinks each 0.1 s");
            unit.Stun(1f);
            world.Advance(0.9f);
            Expect.Equal(before, thoughts, "no think while stunned");
            world.Advance(0.3f);
            Expect.True(thoughts > before, "it thinks again after");

            var woken = Footman(world, 500f, 0f).Add(new StepBrain());
            var wakes = 0;
            woken.During = () => wakes++;
            woken.Wake();
            world.Advance(0.1f);
            Expect.Equal(1, wakes, "a woken brain thinks once");
            woken.Unit.Stun(0.5f);
            world.Advance(0.05f);
            wakes = 0;
            woken.Wake();
            world.Advance(0.3f);
            Expect.Equal(0, wakes, "stunned, it does not think, though woken");
            world.Advance(0.4f);
            Expect.True(wakes >= 1, "and it thinks once the stun is over, with no wake of its own after");
            Expect.True(!woken.Unit.IsStunned, "over");

            var paused = Footman(world, 700f, 0f).Add(new StepBrain());
            paused.ThinkEvery = 0.1f;
            var pausedThoughts = 0;
            paused.During = () => pausedThoughts++;
            world.Advance(0.3f);
            paused.Unit.IsPaused = true;
            world.Advance(0.1f);
            var pausedBefore = pausedThoughts;
            world.Advance(0.5f);
            Expect.Equal(pausedBefore, pausedThoughts, "a unit the map paused is waited for too");
            paused.Unit.IsPaused = false;
            world.Advance(0.3f);
            Expect.True(pausedThoughts > pausedBefore, "and thought of again when it is free");

            var rooted = Footman(world, 900f, 0f).Add(new StepBrain());
            rooted.Unit.Root(1f);
            Expect.True(!rooted.OrderAt(Orders.Move, 0f, 0f), "a rooted unit's brain is refused a move to a place");
            Expect.True(rooted.Order(Orders.Stop), "and not an order with no place");
            Expect.True(rooted.Unit.OrderAt(Orders.Move, 0f, 0f), "a map's own order is not the brain's");
            world.Advance(1.1f);
            Expect.True(rooted.OrderAt(Orders.Move, 0f, 0f), "the root over, the brain's move is sent");
        }
    }
}
