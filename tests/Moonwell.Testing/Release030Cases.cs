using System;
using System.Collections.Generic;
using Moonwell.AI;

namespace Moonwell.Testing
{
    /// <summary>Cases for the low-cost fixes and additions landed on release/0.30.0.</summary>
    public static class Release030Cases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        private sealed class GameRemovalWatcher : GameComponent
        {
            public readonly List<Unit> Removed = new List<Unit>();

            public override void OnUnitRemoved(Unit removedUnit)
            {
                Removed.Add(removedUnit);
            }
        }

        private sealed class PlayerRemovalWatcher : PlayerComponent
        {
            public readonly List<Unit> Removed = new List<Unit>();

            public override void OnUnitRemoved(Unit removedUnit)
            {
                Removed.Add(removedUnit);
            }
        }

        private sealed class DelayedBrain : UnitBrain
        {
            public readonly List<int> Steps = new List<int>();

            protected override void OnAdded()
            {
                ThinkEvery = 0.20f;
                FirstThink = 0.06f;
            }

            protected override void Think()
            {
                Steps.Add(Minds.Current().Step);
            }
        }

        private sealed class ConstructionWatcher : GameComponent
        {
            public readonly List<string> Events = new List<string>();

            public override void OnConstructionStarted(Unit building)
            {
                Events.Add("started");
            }

            public override void OnConstructionCancelled(Unit building)
            {
                Events.Add("cancelled");
            }

            public override void OnConstructionFinished(Unit building)
            {
                Events.Add("finished");
            }
        }

        /// <summary>J441: Unit.Expire(seconds, buffId) applies timed life with the chosen buff id.</summary>
        public static void UnitExpireWithBuffId(FakeWorld world)
        {
            var customBuff = ObjectTypes.FourCC("B021");
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;

            unit.Expire(2.5f, customBuff);

            Expect.Equal(customBuff, world.TimedLifeBuffs[handle], "custom buff id recorded");
            Expect.Near(2.5f, world.TimedLives[handle], "duration recorded");
            world.Advance(2.6f);
            Expect.True(!unit.IsAlive, "unit dies when timed life runs out");
        }

        /// <summary>J442: Ability.Permanent toggles permanence and reads back what Moonwell set.</summary>
        public static void AbilityPermanentProperty(FakeWorld world)
        {
            var abilityId = ObjectTypes.FourCC("AHhb");
            var handle = world.NewUnit(Footman);
            world.SetAbilityLevel(handle, abilityId, 1);
            var unit = Unit.Of(handle)!;
            var ability = unit.AbilityOf(abilityId);

            Expect.True(!ability.Permanent, "false by default");
            ability.Permanent = true;
            Expect.True(ability.Permanent, "true once set");
            Expect.True(world.AbilityCalls.Contains("permanent " + abilityId), "recorded permanent");

            ability.Permanent = false;
            Expect.True(!ability.Permanent, "false once unset");
            Expect.True(world.AbilityCalls.Contains("unpermanent " + abilityId), "recorded unpermanent");
        }

        /// <summary>J443: Unit.SetOwner(player, changeColor: false) keeps colour, and AddKind adds classifications.</summary>
        public static void UnitSetOwnerNoRecolorAndAddKind(FakeWorld world)
        {
            var handle = world.NewUnit(Footman, slot: 0);
            var unit = Unit.Of(handle)!;

            unit.SetOwner(Player.Two, changeColor: false);
            Expect.Same(Player.Two, unit.Owner, "owner changed");
            Expect.True(world.UnitCalls.Contains("owner 1 False"), "changeColor false passed to world");

            Expect.True(!unit.IsSummoned, "not summoned yet");
            unit.AddKind(UnitKind.Summoned);
            Expect.True(unit.IsSummoned, "summoned classification added");
        }

        /// <summary>J444: MapComponent.OnUnitRemoved runs on game and owner player components when a unit leaves.</summary>
        public static void MapOnUnitRemoved(FakeWorld world)
        {
            var gameWatch = Game.Instance.Add(new GameRemovalWatcher());
            var ownerWatch = Player.Two.Add(new PlayerRemovalWatcher());
            var otherWatch = Player.One.Add(new PlayerRemovalWatcher());
            var unit = Unit.Of(world.NewUnit(Footman, slot: 1))!;

            unit.Remove();

            Expect.Equal(1, gameWatch.Removed.Count, "game watcher heard removal");
            Expect.Same(unit, gameWatch.Removed[0], "game watcher got the unit");
            Expect.Equal(1, ownerWatch.Removed.Count, "owner watcher heard removal");
            Expect.Same(unit, ownerWatch.Removed[0], "owner watcher got the unit");
            Expect.Equal(0, otherWatch.Removed.Count, "other player watcher stayed quiet");
        }

        /// <summary>J447: Unit.Exists is true while live in the game and false once vanished or removed.</summary>
        public static void UnitExistsProperty(FakeWorld world)
        {
            var a = world.NewUnit(Footman);
            var b = world.NewUnit(Footman);
            var unitA = Unit.Of(a)!;
            var unitB = Unit.Of(b)!;

            Expect.True(unitA.Exists && unitB.Exists, "both exist initially");
            world.VanishUnit(a);
            Expect.True(!unitA.Exists, "false once vanished in the game before sweep");
            unitB.Remove();
            Expect.True(!unitB.Exists, "false once removed");
        }

        /// <summary>J448 + J497: SetFlyHeight passes rate and ResetFlyHeight resets to type default without Amrf.</summary>
        public static void UnitFlyHeightRateAndReset(FakeWorld world)
        {
            var ground = Unit.Of(world.NewUnit(Footman))!;
            ground.SetFlyHeight(120f, 85f);
            Expect.Near(120f, ground.FlyHeight, "height set");
            Expect.Near(85f, world.LastFlyRate, "rate passed");

            var flyerHandle = world.NewUnit(ObjectTypes.FourCC("hgry"));
            world.MakeFlying(flyerHandle, defaultHeight: 240f);
            var flyer = Unit.Of(flyerHandle)!;
            flyer.SetFlyHeight(100f, 50f);
            Expect.Near(100f, flyer.FlyHeight, "flyer height changed");
            world.AbilityCalls.Clear();
            flyer.ResetFlyHeight(40f);
            Expect.Near(240f, flyer.FlyHeight, "reset to default fly height");
            Expect.Near(40f, world.LastFlyRate, "reset rate passed");
            Expect.Equal(0, world.AbilityCalls.Count, "ResetFlyHeight did not add Amrf");
        }

        /// <summary>J449: Unit.CurrentOrderId returns raw order id and 0 when idle or gone.</summary>
        public static void UnitCurrentOrderId(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;

            Expect.Equal(0, unit.CurrentOrderId, "0 when idle");
            world.SetCurrentOrder(handle, 851986);
            Expect.Equal(851986, unit.CurrentOrderId, "raw order id read");
            unit.Remove();
            Expect.Equal(0, unit.CurrentOrderId, "0 once gone");
        }

        /// <summary>J450: Unit.RemoveBuffs(positive, negative) removes matching game buffs.</summary>
        public static void UnitRemoveBuffsByPolarity(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;
            var good = ObjectTypes.FourCC("B001");
            var bad = ObjectTypes.FourCC("B002");
            world.GameBuffs.Give(handle, good, positive: true, magic: true);
            world.GameBuffs.Give(handle, bad, positive: false, magic: true);

            unit.RemoveBuffs(positive: true, negative: false);

            Expect.Equal(0, world.AbilityLevel(handle, good), "positive buff removed");
            Expect.Equal(1, world.AbilityLevel(handle, bad), "negative buff kept");
        }

        /// <summary>J452: Cast.Finish clears Caster.ActiveCast and Caster.Starting when cast ends.</summary>
        public static void CastClearsCasterActiveCastOnEnd(FakeWorld world)
        {
            var abilityId = ObjectTypes.FourCC("AHhb");
            var casterHandle = world.NewUnit(Footman);
            var targetHandle = world.NewUnit(Footman);
            world.SetAbilityLevel(casterHandle, abilityId, 1);
            var caster = Unit.Of(casterHandle)!;
            var target = Unit.Of(targetHandle)!;

            Inbound.SpellEffect(casterHandle, abilityId, targetHandle, 0f, 0f);
            Expect.True(caster.ActiveCast != null, "ActiveCast set during cast");
            Inbound.SpellEnded(casterHandle, abilityId);
            Expect.True(caster.ActiveCast == null, "ActiveCast cleared after cast ends");
            Expect.True(caster.Starting == null, "Starting cleared after cast ends");
            Expect.True(!target.IsGone, "target untouched");
        }

        /// <summary>J460: Tooltip.ShowLocal updates the tooltip's text on the local machine inside Local.For.</summary>
        public static void TooltipShowLocal(FakeWorld world)
        {
            world.LocalSlot = 0;
            var frames = FrameCases.Installed();
            var label = Screen.Add(new Label { Text = "label" }, Game.Instance);
            var tip = new Tooltip { Text = "shared" };
            label.Tooltip = tip;

            Local.For(Player.One, () => tip.ShowLocal("For player one"));
            Local.For(Player.Two, () => tip.ShowLocal("For player two"));

            var shown = frames.FrameOf(tip.Handle!);
            Expect.Equal("shared", tip.Text, "Text keeps the shared text");
            Expect.True(frames.Frames.Exists(f => f.Parent == shown && f.Text == "For player one"), "local machine draws its own text");
        }

        /// <summary>J465: Weather.Create supports shown: false and Weather.Visible toggles visibility.</summary>
        public static void WeatherShownToggle(FakeWorld world)
        {
            var snow = Weather.Create(WeatherKind.NorthrendLightSnow, Game.Instance, shown: false);
            Expect.Equal(false, snow.Visible, "created off");
            Expect.Equal(false, world.Weathers[0].Shown, "game weather starts off");

            snow.Visible = true;
            Expect.Equal(true, snow.Visible, "toggled on");
            Expect.Equal(true, world.Weathers[0].Shown, "game weather turned on");

            snow.Visible = false;
            Expect.Equal(false, world.Weathers[0].Shown, "game weather turned off again");
        }

        /// <summary>J482: Brain.FirstThink schedules the initial think at the asked delay instead of phase spread.</summary>
        public static void BrainFirstThinkDelay(FakeWorld world)
        {
            var brains = new List<DelayedBrain>();
            for (var i = 0; i < 4; i++)
            {
                var unit = Unit.Of(world.NewUnit(Footman))!;
                brains.Add(unit.Add(new DelayedBrain()));
            }

            BrainCases.Steps(world, 15);

            for (var i = 0; i < brains.Count; i++)
            {
                Expect.Equal("3 13", string.Join(" ", brains[i].Steps), "brain " + i + " ticked at step 3 (0.06s) then step 13 (+0.20s)");
            }
        }

        /// <summary>J486: Hit.MaxChain lets a map override the nested reaction chain limit.</summary>
        public static void HitMaxChainConfigurable(FakeWorld world)
        {
            StageCases.Arena(world, out _, out var target);
            var damage = StageCases.Fake;
            var other = (TargetUnit)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h001"), slot: 0))!;
            var hits = 0;
            target.Taken = hit =>
            {
                hits++;
                target.Damage(hit.Source!, 1f, DamageKind.Normal);
            };
            other.Taken = hit =>
            {
                hits++;
                other.Damage(hit.Source!, 1f, DamageKind.Normal);
            };

            Expect.Equal(8, Hit.MaxChain, "default MaxChain is 8");
            Hit.MaxChain = 3;
            Expect.Equal(3, Hit.MaxChain, "updated MaxChain");

            damage.Hit(other.Handle, target.Handle, 1f, damageType: 4);

            Expect.Equal(3, hits, "chain stopped after 3 hits");
            Expect.Equal(1, world.Logged.Count, "one error is reported");
            Expect.True(world.Logged[0].Contains("a chain of 3"), "error reports configured cap");
        }

        /// <summary>Hit.MaxChain takes up to Hit.MaxChainLimit: a development build refuses more, a release build holds it at the limit.</summary>
        public static void HitMaxChainLimit(FakeWorld world)
        {
            StageCases.Arena(world, out _, out _);
            Expect.Equal(16, Hit.MaxChainLimit, "the limit is 16");
            Hit.MaxChain = Hit.MaxChainLimit;
            Expect.Equal(16, Hit.MaxChain, "the limit itself is taken");
            Hit.MaxChain = 5;
#if DEBUG
            Expect.Throws<MoonwellException>(() => Hit.MaxChain = 17, "17 is refused");
            Expect.Equal(5, Hit.MaxChain, "a refused number changes nothing");
#else
            Hit.MaxChain = 17;
            Expect.Equal(16, Hit.MaxChain, "17 is held at the limit");
            Hit.MaxChain = 5000;
            Expect.Equal(16, Hit.MaxChain, "5000 is held at the limit");
#endif
        }

        /// <summary>J487: Game and Player FadeOut/FadeIn honour Color.A.</summary>
        public static void FadeAlphaFromColor(FakeWorld world)
        {
            Game.FadeOut(1f, new Color(0, 0, 0, 240));
            Expect.Equal("filter 0 to 240", string.Join("|", world.ScreenCalls), "Game.FadeOut uses Color.A");

            world.ScreenCalls.Clear();
            Game.FadeIn(1f, new Color(0, 0, 0, 180));
            Expect.Equal("filter 180 to 0", string.Join("|", world.ScreenCalls), "Game.FadeIn uses Color.A");

            world.ScreenCalls.Clear();
            Player.One.FadeOut(1f, new Color(10, 20, 30, 128));
            Expect.Equal("filter 0 to 128", string.Join("|", world.ScreenCalls), "Player.FadeOut uses Color.A");
        }

        /// <summary>J459 + J461: Simulation.ShownTo honours Local.For visibility on the local slot and returns false once ended.</summary>
        public static void ShownToLocalAndEnded(FakeWorld world)
        {
            var sim = Simulation.Start();
            var window = Screen.Add(new Panel { Visible = false }, Game.Instance);
            var button = window.Add(new Button { Text = "Go" });
            var clicks = 0;
            button.Clicked += player => clicks++;

            Expect.Equal(false, sim.ShownTo(button, Player.One), "hidden initially");
            Local.For(Player.One, () => window.Visible = true);

            Expect.Equal(true, sim.ShownTo(button, Player.One), "shown locally to player one");
            Expect.Equal(false, sim.ShownTo(button, Player.Two), "not shown to player two");

            sim.Click(button, Player.One);
            Expect.Equal(1, clicks, "local click runs handler");

            button.End();
            Expect.Equal(false, sim.ShownTo(button, Player.One), "ended child returns false");

            var button2 = window.Add(new Button { Text = "Two" });
            window.End();
            Expect.Equal(false, sim.ShownTo(button2, Player.One), "ended window makes child return false");
        }

        /// <summary>J468 + J469: GameOrders names cancel and setrally, and FakeWorld.OrderUnits tracks each order's unit.</summary>
        public static void GameOrdersAndUnits(FakeWorld world)
        {
            Expect.Equal("cancel", Orders.NameOf(851976), "851976 is cancel");
            Expect.Equal("setrally", Orders.NameOf(851980), "851980 is setrally");

            var first = Unit.Of(world.NewUnit(Footman))!;
            var second = Unit.Of(world.NewUnit(Footman))!;

            first.Order(851976);
            second.OrderAt(Orders.Move, 100f, 200f);
            first.OrderOn(Orders.Attack, second);

            Expect.Equal(world.Orders.Count, world.OrderUnits.Count, "OrderUnits matches Orders length");
            Expect.Equal("id cancel", world.Orders[0], "first order uses cancel name");
            Expect.Same(first.Handle, world.OrderUnits[0], "first order recorded first unit");
            Expect.Same(second.Handle, world.OrderUnits[1], "second order recorded second unit");
            Expect.Same(first.Handle, world.OrderUnits[2], "third order recorded first unit");
        }

        /// <summary>J508: MakeIllusion updates already-taken-in Unit.IsIllusion and construction hooks fire on GameComponent.</summary>
        public static void MakeIllusionAndConstruction(FakeWorld world)
        {
            var watcher = new ConstructionWatcher();
            Game.Instance.Add(watcher);

            var footmanHandle = world.NewUnit(Footman);
            var footman = Unit.Of(footmanHandle)!;
            Expect.Equal(false, footman.IsIllusion, "not an illusion before MakeIllusion");
            world.MakeIllusion(footmanHandle);
            Expect.Equal(true, footman.IsIllusion, "already-known Unit reflects MakeIllusion");

            var building = world.NewUnit(ObjectTypes.FourCC("hbar"));
            world.StartConstruction(building);
            world.CancelConstruction(building);
            world.FinishConstruction(building);
            Expect.Equal("started|cancelled|finished", string.Join("|", watcher.Events), "construction events delivered");
        }

        /// <summary>J503: FakeWorld.MinMoveSpeed and MaxMoveSpeed configure the simulated clamp.</summary>
        public static void FakeWorldMoveSpeedBounds(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;

            unit.MoveSpeed = 50f;
            Expect.Near(150f, unit.MoveSpeed, "default clamp floor is 150");
            unit.MoveSpeed = 520f;
            Expect.Near(400f, unit.MoveSpeed, "default clamp ceiling is 400");

            world.MinMoveSpeed = 1f;
            world.MaxMoveSpeed = 522f;
            unit.MoveSpeed = 50f;
            Expect.Near(50f, unit.MoveSpeed, "custom MinMoveSpeed honoured");
            unit.MoveSpeed = 520f;
            Expect.Near(520f, unit.MoveSpeed, "custom MaxMoveSpeed honoured");
        }
    }
}
