namespace Moonwell.Analyzers.Tests;

/// <summary>MW0001 and MW0002: what may run inside Local.For, and what may run only there.</summary>
public class LocalTests
{
    [Fact]
    public void natives_that_create_or_change_are_rejected_inside()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Natives.CreateUnit(p.Handle, 0, 0f, 0f, 0f);
                Natives.KillUnit(u);
                Natives.GetRandomInt(0, 9);
                Natives.DisplayTextToPlayer(p.Handle, 0f, 0f, "hi");
                Natives.SetCameraPosition(0f, 0f);
                Natives.GetUnitX(u);
            });
            """);

        Assert.Equal(new[]
        {
            "MW0001: Natives.CreateUnit(p.Handle, 0, 0f, 0f, 0f)",
            "MW0001: Natives.KillUnit(u)",
            "MW0001: Natives.GetRandomInt(0, 9)",
        }, found);
    }

    [Fact]
    public void enumerating_with_a_callback_is_rejected_inside()
    {
        // Hive thread 317486: ForGroup or ForForce in local code desyncs whatever it does (Insanity_AI).
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Natives.ForGroup(null!, () => { });
                Natives.ForForce(null!, () => { });
                Natives.EnumItemsInRect(null!, null!, () => { });
                Natives.EnumDestructablesInRect(null!, null!, () => { });
                Natives.SelectUnit(u, true);
            });
            """);

        Assert.Equal(new[]
        {
            "MW0001: Natives.ForGroup(null!, () => { })",
            "MW0001: Natives.ForForce(null!, () => { })",
            "MW0001: Natives.EnumItemsInRect(null!, null!, () => { })",
            "MW0001: Natives.EnumDestructablesInRect(null!, null!, () => { })",
        }, found);
    }

    [Fact]
    public void the_same_natives_are_allowed_outside()
    {
        Assert.Empty(MapCode.Check("""
            Natives.KillUnit(u);
            Local.For(Player.Get(Natives.GetRandomInt(0, 3)), () => { });
            """));
    }

    [Fact]
    public void setting_a_game_global_is_rejected_inside()
    {
        Assert.Equal(new[] { "MW0001: Natives.bj_lastCreatedUnit" },
            MapCode.Check("Local.For(p, () => { Natives.bj_lastCreatedUnit = u; var read = Natives.bj_lastCreatedUnit; });"));
    }

    [Fact]
    public void runtime_members_need_local_safe()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                var slot = p.Slot;
                var handle = unit.Handle;
                var owner = unit.Owner;
                var map = new OrderedMap<int, int>();
                map[1] = slot;
                unit.Remove();
                unit.After(1f, () => { });
            });
            """);

        Assert.Equal(new[] { "MW0001: unit.Remove()", "MW0001: unit.After(1f, () => { })" }, found);
    }

    [Fact]
    public void debug_mode_select_and_halt_are_rejected_inside()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                var on = DebugMode.IsOn;
                var selected = DebugMode.Selected;
                var mine = DebugMode.IsSelected(unit);
                DebugMode.Select(unit);
                DebugMode.Halt();
            });
            """);

        Assert.Equal(new[] { "MW0001: DebugMode.Select(unit)", "MW0001: DebugMode.Halt()" }, found);
    }

    [Fact]
    public void damage_package_members_need_local_safe()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                var amount = Hit!.Amount + Hit.Original;
                var tag = Hit.Tag;
                var spell = Hit.IsSpell;
                unit.Damage(unit, 1f);
            });
            """, "public static Hit? Hit;");

        Assert.Equal(new[] { "MW0001: unit.Damage(unit, 1f)" }, found);
    }

    [Fact]
    public void physics_readers_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            var unit = Unit.Of(u)!;
            var bolt = new Bolt();
            Local.For(p, () =>
            {
                var x = bolt.X + bolt.Speed + bolt.Radius + bolt.Velocity.X;
                var pushed = unit.PushVelocity();
                var is_pushed = unit.IsPushed();
                var ground = Physics.GroundHeight(x, x);
                var solved = Ballistics.Velocity(Vector3.Zero, Vector3.Zero, 100f, false, 800f, out var velocity);
            });
            """, "public class Bolt : Missile { }"));
    }

    [Fact]
    public void fire_is_rejected_inside()
    {
        Assert.Equal(new[] { "MW0001: unit.Fire(new Bolt(), 0f, 0f, unit)" }, MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                unit.Fire(new Bolt(), 0f, 0f, unit);
            });
            """, "public class Bolt : Missile { }"));
    }

    [Fact]
    public void push_is_rejected_inside()
    {
        Assert.Equal(new[] { "MW0001: unit.Push(100f, 0f)", "MW0001: unit.StopPush()" }, MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                unit.Push(100f, 0f);
                unit.StopPush();
            });
            """));
    }

    [Fact]
    public void destructable_damage_is_rejected_inside()
    {
        Assert.Equal(new[] { "MW0001: unit.Damage(tree, 10f)" }, MapCode.Check("""
            var unit = Unit.Of(u)!;
            var tree = Destructable.Of(null)!;
            Local.For(p, () =>
            {
                unit.Damage(tree, 10f);
            });
            """));
    }

    [Fact]
    public void maths_package_readers_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            var a = Unit.Of(u)!;
            var b = Unit.Of(u)!;
            Local.For(p, () =>
            {
                var d = a.DistanceTo(b) + a.AngleToPoint(b) + Maths.Lerp(0f, 1f, 0.5f) + Angles.Normalize(-90f);
                var v = Vector2.Up.Rotated(30f) + a.Position();
                var inside = new Polygon(Vector2.Zero, Vector2.Right, Vector2.Up).Contains(v);
                var hit = Raycast.Circle(Vector2.Zero, v, Vector2.One, 2f, out var first);
            });
            """));
    }

    [Fact]
    public void maths_package_moves_are_rejected_inside()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                unit.PlaceAt(Vector2.Zero);
                unit.FaceNow(Vector2.Up);
            });
            """);

        Assert.Equal(new[] { "MW0001: unit.PlaceAt(Vector2.Zero)", "MW0001: unit.FaceNow(Vector2.Up)" }, found);
    }

    [Fact]
    public void interactions_readers_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            var well = new Well();
            Local.For(p, () =>
            {
                var near = Find.InRange<Unit>(0f, 0f, 100f);
                var x = well.X + well.Position.X;
            });
            """, "public sealed class Well : Gizmo { }"));
    }

    [Fact]
    public void a_dummy_cast_is_rejected_inside()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                unit.CastOn(0, unit, Game.Instance);
                p.CastAt(0, 0f, 0f, Game.Instance);
            });
            """);

        Assert.Equal(new[] { "MW0001: unit.CastOn(0, unit, Game.Instance)", "MW0001: p.CastAt(0, 0f, 0f, Game.Instance)" }, found);
    }

    [Fact]
    public void gizmo_create_is_rejected_inside()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () =>
            {
                Gizmo.Create(new Well(), 0f, 0f, unit);
            });
            """, "public sealed class Well : Gizmo { }");

        Assert.Equal(new[] { "MW0001: Gizmo.Create(new Well(), 0f, 0f, unit)" }, found);
    }

    [Fact]
    public void interact_is_rejected_inside()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            var aura = new FireAura();
            Local.For(p, () =>
            {
                unit.Interact(aura, unit);
            });
            """, """
            public sealed class FireAura : Interaction<Unit, Unit>
            {
                public FireAura()
                {
                    Range = 100f;
                }
            }
            """);

        Assert.Equal(new[] { "MW0001: unit.Interact(aura, unit)" }, found);
    }

    [Fact]
    public void interactions_settings_are_read_inside_and_not_set()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var slack = Interactions.Slack + Interactions.CellSize + Interactions.CellCheck + Interactions.Step;
            });
            """));

        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Interactions.Slack = 32f;
            });
            """);

        Assert.Equal(new[] { "MW0001: Interactions.Slack" }, found);
    }

    [Fact]
    public void ai_package_changes_are_rejected_inside_and_its_readers_allowed()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            var brain = unit.Add(new Guard());
            Local.For(p, () =>
            {
                var every = brain.ThinkEvery;
                var board = brain.Blackboard;
                brain.Wake();
                board.Set(Food, 1);
                brain.OrderAt(Orders.Move, 0f, 0f);
            });
            """, """
            public static readonly Moonwell.AI.Fact<int> Food = new Moonwell.AI.Fact<int>("food");

            public sealed class Guard : Moonwell.AI.UnitBrain
            {
                protected override void Think()
                {
                }
            }
            """);

        Assert.Equal(new[] { "MW0001: brain.Wake()", "MW0001: board.Set(Food, 1)", "MW0001: brain.OrderAt(Orders.Move, 0f, 0f)" }, found);
    }

    [Fact]
    public void ai_combat_package_changes_are_rejected_inside_and_its_readers_allowed()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            var walker = unit.Add(new Moonwell.AI.Combat.LaneWalker());
            Local.For(p, () =>
            {
                var fighter = walker.Fighter;
                var target = fighter.Target;
                var near = fighter.EnemiesNear + fighter.AlliesNear;
                var below = walker.PullBack.Below;
                var rule = Moonwell.AI.Combat.Target.Weakest.Weight(2f);
                fighter.Meets();
                walker.MeetRange = 300f;
                walker.Targets.Add(Moonwell.AI.Combat.Target.Nearest);
            });
            """);

        Assert.Equal(new[] { "MW0001: fighter.Meets()", "MW0001: walker.MeetRange", "MW0048: walker.Targets", "MW0001: walker.Targets" }, found);
    }

    [Fact]
    public void terrain_package_readers_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var z = Terrain.Height(0f, 0f);
                var walk = Terrain.IsWalkable(0f, 0f);
                var n = Terrain.Normal(0f, 0f);
                var steep = Terrain.Slope(0f, 0f);
                var cliff = Terrain.IsCliff(0f, 0f);
                var fly = Terrain.IsFlyable(0f, 0f);
                var build = Terrain.IsBuildable(0f, 0f);
                var water = Terrain.IsWater(0f, 0f);
                var area = Terrain.Playable;
                var hits = Terrain.Raycast(new Vector3(0f, 0f, 9f), new Vector3(9f, 0f, 0f), out var hit);
            });
            """));
    }

    [Fact]
    public void terrain_can_stand_is_rejected_inside()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Terrain.CanStand(0f, 0f, out _);
            });
            """);

        Assert.Equal(new[] { "MW0001: Terrain.CanStand(0f, 0f, out _)" }, found);
    }

    [Fact]
    public void terrain_refresh_is_rejected_inside()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Terrain.Refresh(Bounds.FromCorners(Vector2.Zero, Vector2.One));
            });
            """);

        Assert.Equal(new[] { "MW0001: Terrain.Refresh(Bounds.FromCorners(Vector2.Zero, Vector2.One))" }, found);
    }

    [Fact]
    public void terrain_local_height_is_rejected_outside()
    {
        var found = MapCode.Check("""
            var z = Terrain.LocalHeight(0f, 0f);
            Local.For(p, () =>
            {
                var y = Terrain.LocalHeight(0f, 0f);
            });
            """);

        Assert.Equal(new[] { "MW0002: Terrain.LocalHeight(0f, 0f)" }, found);
    }

    [Fact]
    public void mouse_position_is_allowed_outside()
    {
        Assert.Empty(MapCode.Check("""
            var at = p.Mouse().Position;
            var down = p.Mouse().IsDown(MouseButton.Left);
            """));
    }

    [Fact]
    public void mouse_focus_is_rejected_outside()
    {
        var found = MapCode.Check("""
            var focus = p.Mouse().FocusUnit;
            """);

        Assert.Equal(new[] { "MW0002: p.Mouse().FocusUnit" }, found);
    }

    [Fact]
    public void keyboard_state_is_allowed_outside()
    {
        Assert.Empty(MapCode.Check("""
            var down = p.Keyboard().IsDown(Key.W);
            var shift = p.Keyboard().Shift && p.Keyboard().Control && p.Keyboard().Alt;
            var who = p.Keyboard().Player;
            """));
    }

    [Fact]
    public void key_held_now_is_rejected_outside()
    {
        var found = MapCode.Check("""
            var held = p.Keyboard().IsHeldNow(Key.W);
            Local.For(p, () =>
            {
                var inside = p.Keyboard().IsHeldNow(Key.W);
            });
            """);

        Assert.Equal(new[] { "MW0002: p.Keyboard().IsHeldNow(Key.W)" }, found);
    }

    [Fact]
    public void camera_read_is_rejected_outside()
    {
        var found = MapCode.Check("""
            var far = p.Camera().Distance;
            """);

        Assert.Equal(new[] { "MW0002: p.Camera().Distance" }, found);
    }

    [Fact]
    public void camera_read_is_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var far = p.Camera().Distance;
            });
            """));
    }

    [Fact]
    public void camera_change_is_allowed_anywhere()
    {
        Assert.Empty(MapCode.Check("""
            p.Camera().PanTo(Vector2.Zero);
            Local.For(p, () =>
            {
                p.Camera().PanTo(Vector2.One, 1f);
            });
            """));
    }

    [Fact]
    public void camera_locks_and_model_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                p.Camera().LockZoom();
                p.Camera().AllowHotkeyLock(false);
                p.Camera().PlayModel("x.mdx");
                p.Camera().ResetBounds();
            });
            """));
    }

    [Fact]
    public void camera_shake_and_follow_cameras_are_rejected_inside()
    {
        // Each keeps a timer or a scope, which is game state.
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                p.Camera().Shake(3f, 1f);
                ThirdPersonCamera.Start(p, null!, Game.Instance);
                CameraSetup.Create(0f, 0f);
            });
            """);

        Assert.Equal(new[]
        {
            "MW0001: p.Camera().Shake(3f, 1f)",
            "MW0001: ThirdPersonCamera.Start(p, null!, Game.Instance)",
            "MW0001: CameraSetup.Create(0f, 0f)",
        }, found);
    }

    [Fact]
    public void area_reaction_is_rejected_inside()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                new Zone().OnUnitLeft(null!);
            });
            """, "private sealed class Zone : Area { }");

        Assert.Equal(new[] { "MW0001: new Zone().OnUnitLeft(null!)", "MW0047: new Zone().OnUnitLeft(null!)" }, found);
    }

    [Fact]
    public void area_reads_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var b = Bounds.FromCorners(Vector2.Zero, Vector2.One);
                var inside = AreaShape.Rect(b).Contains(0f, 0f);
            });
            """));
    }

    [Fact]
    public void player_reads_are_local_safe()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var one = Player.One;
                var enemy = Player.NeutralAggressive;
                var x = one.StartX + enemy.StartY;
            });
            """));
    }

    [Fact]
    public void who_is_playing_reads_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var playing = Player.Playing.Count + Player.Users.Count;
                var left = p.SlotState == SlotState.Left || p.Controller == Controller.Computer;
            });
            """));
    }

    [Fact]
    public void printing_is_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                p.Print("hi");
                p.Print("hi", 5f);
                Game.Print("everyone");
            });
            """));
    }

    [Fact]
    public void logging_is_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                Game.Log("seen by " + p.Name);
            });
            """));
    }

    [Fact]
    public void reading_the_clock_and_the_day_inside_is_fine()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var late = Game.Time > 600f && Game.IsDay && !Game.DayStopped;
                var hour = Game.TimeOfDay * Game.DaySpeed;
            });
            """));
    }

    [Fact]
    public void setting_the_day_inside_is_rejected()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                Game.TimeOfDay = 12f;
                Game.DaySpeed = 2f;
                Game.DayStopped = true;
            });
            """);

        Assert.Equal(new[] { "MW0001: Game.TimeOfDay", "MW0001: Game.DaySpeed", "MW0001: Game.DayStopped" }, found);
    }

    [Fact]
    public void colours_and_text_are_allowed_inside()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var gold = Color.FromHtml("#ffcc00").Lerp(Color.Of(p.Color), 0.5f);
                p.Print(p.ColoredName + " " + "Win".Rainbow() + "x".Gradient(gold, Color.Red) + "y".Colored(gold));
                p.Print("z".Alternate(Color.Red) + "v".Confetti() + "w".Sweep(gold, Color.White, 1f, SweepShape.Comet));
                p.Print(Text.Clock(125f) + Text.TimeOfDay(6.5f) + "a".Highlight("a", Color.White.Darkened(0.5f)));
            });
            """));
    }

    [Fact]
    public void reading_gold_inside_is_fine()
    {
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var gold = p.Gold + p.Lumber + p.FoodUsed;
            });
            """));
    }

    [Fact]
    public void setting_gold_inside_is_rejected()
    {
        var found = MapCode.Check("""
            Local.For(p, () =>
            {
                p.Gold = 1000;
                p.Lumber += 5;
            });
            """);

        Assert.Equal(new[] { "MW0001: p.Gold", "MW0001: p.Lumber" }, found);
    }

    [Fact]
    public void map_methods_are_followed()
    {
        var found = MapCode.Check(
            """
            Local.For(p, () => Spawn(p));
            Local.For(p, Kill);
            Local.For(p, () => Show(p));
            """,
            """
                private static void Spawn(Player p) => Make(p);
                private static void Make(Player p) => Natives.CreateUnit(p.Handle, 0, 0f, 0f, 0f);
                private static void Kill() => Natives.KillUnit(Natives.GetTriggerUnit());
                private static void Show(Player p) => Natives.DisplayTextToPlayer(p.Handle, 0f, 0f, "hi");
            """);

        Assert.Equal(new[] { "MW0001: Spawn(p)", "MW0001: Kill" }, found);
    }

    [Fact]
    public void a_followed_finding_names_its_path()
    {
        var message = MapCode.Message("Local.For(p, () => Spawn(p));", """
                private static void Spawn(Player p) => Make(p);
                private static void Make(Player p) => Natives.CreateUnit(p.Handle, 0, 0f, 0f, 0f);
            """);

        Assert.Equal("'Code.Spawn' creates a handle (through Code.Spawn > Code.Make > CreateUnit); inside Local.For it runs on one machine only, which desyncs the game", message);
    }

    [Fact]
    public void machine_local_getters_are_rejected_outside()
    {
        var found = MapCode.Check("""
            var local = Natives.GetLocalPlayer();
            var x = Natives.GetCameraTargetPositionX();
            Local.For(p, () =>
            {
                var y = Natives.GetCameraTargetPositionY();
                Natives.DisplayTextToPlayer(Natives.GetLocalPlayer(), 0f, 0f, "hi");
            });
            """);

        Assert.Equal(new[] { "MW0002: Natives.GetLocalPlayer()", "MW0002: Natives.GetCameraTargetPositionX()" }, found);
    }

    [Fact]
    public void localised_tooltips_and_filter_states_are_machine_local()
    {
        var found = MapCode.Check("""
            var a = Natives.BlzGetItemTooltip(null!);
            var b = Natives.BlzGetItemDescription(null!);
            var c = Natives.BlzGetItemExtendedTooltip(null!);
            var d = Natives.BlzGetAbilityTooltip(0, 0);
            var e = Natives.BlzGetAbilityActivatedExtendedTooltip(0, 0);
            var f = Natives.BlzGetAbilityResearchTooltip(0, 0);
            var g = Natives.GetAllyColorFilterState();
            var h = Natives.GetCreepCampFilterState();
            """);

        Assert.Equal(new[]
        {
            "MW0002: Natives.BlzGetItemTooltip(null!)",
            "MW0002: Natives.BlzGetItemDescription(null!)",
            "MW0002: Natives.BlzGetItemExtendedTooltip(null!)",
            "MW0002: Natives.BlzGetAbilityTooltip(0, 0)",
            "MW0002: Natives.BlzGetAbilityActivatedExtendedTooltip(0, 0)",
            "MW0002: Natives.BlzGetAbilityResearchTooltip(0, 0)",
            "MW0002: Natives.GetAllyColorFilterState()",
            "MW0002: Natives.GetCreepCampFilterState()",
        }, found);
    }

    [Fact]
    public void a_machine_local_method_is_checked_as_a_block_and_called_only_inside_one()
    {
        var found = MapCode.Check(
            """
            Hud(p);
            Local.For(p, () => Hud(p));
            Local.For(p, () => Mark());
            """,
            """
                [MachineLocal]
                private static void Hud(Player p)
                {
                    var x = Natives.GetCameraTargetPositionX();
                    Natives.DisplayTextToPlayer(p.Handle, 0f, 0f, "x " + x);
                    Natives.KillUnit(Natives.GetTriggerUnit());
                }

                private static void Mark()
                {
                    var unused = 0;
                }
            """);

        Assert.Equal(new[] { "MW0002: Hud(p)", "MW0001: Natives.KillUnit(Natives.GetTriggerUnit())" }, found);
    }

    [Fact]
    public void sync_unchecked_silences_a_method_and_is_still_followed_from_local_for()
    {
        var found = MapCode.Check(
            """
            Local.For(p, () => Trusted());
            Local.For(p, [SyncUnchecked] () => Trusted());
            Unchecked(p);
            """,
            """
                [SyncUnchecked]
                private static void Trusted() => Natives.KillUnit(Natives.GetTriggerUnit());

                [SyncUnchecked]
                private static void Unchecked(Player p)
                {
                    Local.For(p, () => Natives.KillUnit(Natives.GetTriggerUnit()));
                    var local = Natives.GetLocalPlayer();
                    var id = Natives.GetHandleId(local);
                    long big = 1L;
                    foreach (var pair in new Dictionary<int, int>())
                    {
                    }
                }
            """);

        // The attribute silences the method's own body; a block that runs it is silenced on the block.
        Assert.Equal(new[] { "MW0001: Trusted()" }, found);
    }

    [Fact]
    public void sync_unchecked_for_a_double_does_not_hide_a_unit_made_inside_local_for()
    {
        var found = MapCode.Check("Local.For(p, () => Average(p));", """
                [SyncUnchecked]
                private static float Average(Player who)
                {
                    double total = 0;
                    Natives.CreateUnit(who.Handle, 0, 0f, 0f, 0f);
                    return (float)total;
                }
            """);

        Assert.Equal(new[] { "MW0001: Average(p)" }, found);
    }

    [Fact]
    public void sync_unchecked_does_not_silence_decimal()
    {
        var found = MapCode.Check("Money();", """
                [SyncUnchecked]
                private static decimal Money()
                {
                    decimal m = 0.1m;
                    var n = (decimal)2;
                    long big = 1L;
                    return m + n;
                }
            """);

        Assert.Equal(new[] { "MW0005: Money", "MW0005: m", "MW0005: 0.1m", "MW0005: n", "MW0005: (decimal)2" }, found);
    }

    [Fact]
    public void name_read_outside_local_for_is_mw0002()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            var hero = (Hero)Unit.Of(u)!;
            var outside = unit.Name;
            var proper = hero.ProperName;
            Local.For(p, () => { var inside = unit.Name + hero.ProperName; });
            """);

        Assert.Equal(new[] { "MW0002: unit.Name", "MW0002: hero.ProperName" }, found);
    }

    [Fact]
    public void given_name_is_read_anywhere()
    {
        Assert.Empty(MapCode.Check("""
            var unit = Unit.Of(u)!;
            var hero = (Hero)Unit.Of(u)!;
            var outside = unit.GivenName + hero.GivenName;
            Local.For(p, () => { var inside = unit.GivenName; });
            """));
    }

    [Fact]
    public void name_read_inside_local_for_is_accepted()
    {
        Assert.Empty(MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () => { var inside = unit.Name; });
            """));
    }

    [Fact]
    public void a_name_read_outside_local_for_names_the_declared_name()
    {
        // 0.2.2's Name read the declared value outside the constructor; the message says where that is now.
        var found = MapCode.MessagesOfFile("""
            using Moonwell;

            namespace Map
            {
                public static class Use
                {
                    public static string Run(Unit unit, Hero hero)
                    {
                        return unit.Name + hero.Name + hero.ProperName + Natives.GetUnitName(unit.Handle);
                    }
                }
            }
            """);

        Assert.Equal(new[]
        {
            "'Unit.Name' gives a different answer on each machine; use it only inside Local.For(player, ...) or a [MachineLocal] method; the declared name is Default.Name",
            "'Unit.Name' gives a different answer on each machine; use it only inside Local.For(player, ...) or a [MachineLocal] method; the declared name is Default.Name",
            "'Hero.ProperName' gives a different answer on each machine; use it only inside Local.For(player, ...) or a [MachineLocal] method",
            "'GetUnitName' gives a different answer on each machine; use it only inside Local.For(player, ...) or a [MachineLocal] method",
        }, found);
    }

    [Fact]
    public void name_set_outside_local_for_is_accepted()
    {
        Assert.Empty(MapCode.Check("""
            var unit = Unit.Of(u)!;
            var hero = (Hero)Unit.Of(u)!;
            unit.Name = "Guard";
            hero.ProperName = "Arthas";
            """));
    }

    [Fact]
    public void name_set_inside_local_for_is_mw0001()
    {
        Assert.Equal(new[] { "MW0001: unit.Name" }, MapCode.Check("""
            var unit = Unit.Of(u)!;
            Local.For(p, () => { unit.Name = "Guard"; });
            """));
    }

    [Fact]
    public void name_read_on_default_is_accepted_whatever_holds_the_default()
    {
        // A default is values only: its Name is the type's declared name, the same on every machine, in a variable too.
        Assert.Empty(MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Default.Name = "Mage";
                        Default.Tooltip = Default.Name + " " + this.Default.Name + " " + base.Default.Name;
                    }
                }

                public class Champion : Human.Units.Paladin
                {
                    public Champion()
                    {
                        Default.Tooltip = Default.Name;
                    }
                }

                public static class Use
                {
                    public static string Run(Unit unit, Hero hero, Item item)
                    {
                        var copy = unit.Default;
                        return unit.Default.Name + hero.Default.Name + unit.TypeDefault.Name + copy.Name + item.Default.Name + Unit.DefaultOf<Mage>().Name
                            + Hero.DefaultOf<Champion>().Name + StandardUnit.DefaultOf<Mage>().Name;
                    }
                }
            }
            """));
    }

    [Fact]
    public void name_read_in_a_constructor_is_the_live_name_and_is_mw0002_beside_mw0012()
    {
        // Name there is the object's own: the declared name is Default.Name.
        var found = MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage()
                    {
                        Default.Tooltip = Name;
                    }
                }
            }
            """);

        Assert.Equal(new[] { "MW0002: Name", "MW0012: Name" }, found.OrderBy(line => line, StringComparer.Ordinal).ToList());
    }

    [Fact]
    public void name_read_in_a_lambda_in_a_constructor_or_on_another_unit_is_mw0002()
    {
        Assert.Equal(new[] { "MW0002: Name", "MW0002: other.Name" }, MapCode.CheckFile("""
            using System;
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage(Unit other)
                    {
                        Action later = () => Console.WriteLine(Name);
                        Default.Tooltip = other.Name;
                    }
                }
            }
            """));
    }

    [Fact]
    public void the_sync_natives_are_allowed_inside()
    {
        // Sending this machine's value to every machine is what they are for.
        Assert.Empty(MapCode.Check("""
            Local.For(p, () =>
            {
                var sent = Natives.BlzSendSyncData("cam", Natives.R2S(Natives.GetCameraTargetPositionX()));
                Natives.SyncStoredInteger(null!, "a", "b");
                Natives.SyncStoredReal(null!, "a", "b");
                Natives.SyncStoredBoolean(null!, "a", "b");
                Natives.SyncStoredUnit(null!, "a", "b");
                Natives.SyncStoredString(null!, "a", "b");
                Natives.SyncSelections();
            });
            """));
    }

    [Fact]
    public void a_pattern_on_another_units_name_in_a_constructor_is_mw0002()
    {
        // Wave 1: every pattern input counted as the object itself. The object itself is MW0012 as well, as it is live there.
        Assert.Equal(new[] { "MW0002: Name", "MW0002: Name", "MW0002: Name", "MW0002: Name", "MW0012: Name" }, MapCode.CheckFile("""
            using Moonwell;
            using Moonwell.Objects;

            namespace Map
            {
                public class Mage : Human.Units.Footman
                {
                    public Mage(Unit other, Unit[] party)
                    {
                        var guard = other is Unit { Name: "Guard" };
                        var kind = other switch { { Name: "Guard" } => 1, _ => 0 };
                        var first = party is [{ Name: "Guard" }, ..];
                        var self = this is { Name: "Mage" };
                    }
                }
            }
            """));
    }

    [Fact]
    public void helpers_whose_result_is_the_same_on_every_machine_are_allowed_outside()
    {
        // AddLightningLoc's lightning is the same handle everywhere (only its z differs), MoveLightningLoc gives
        // MoveLightningEx's success and the dialogue functions return true.
        Assert.Empty(MapCode.Check("""
            var bolt = Natives.AddLightningLoc("CLPB", null!, null!);
            var moved = Natives.MoveLightningLoc(bolt, null!, null!);
            var said = Natives.PlayDialogueFromSpeakerEx(null!, u, 0, null!, 0, 0f, false);
            var told = Natives.PlayDialogueFromSpeakerTypeEx(null!, p.Handle, 0, null!, null!, 0, 0f, false);
            """));
    }

    [Fact]
    public void helpers_whose_result_is_the_same_on_every_machine_still_change_the_game_inside()
    {
        Assert.Equal(new[] { "MW0001: Natives.AddLightningLoc(\"CLPB\", null!, null!)", "MW0001: Natives.MoveLightningLoc(null!, null!, null!)" }, MapCode.Check("""
            Local.For(p, () =>
            {
                Natives.AddLightningLoc("CLPB", null!, null!);
                Natives.MoveLightningLoc(null!, null!, null!);
            });
            """));
    }

    [Fact]
    public void a_compound_or_coalescing_write_of_a_name_outside_local_for_is_mw0002()
    {
        var found = MapCode.Check("""
            var unit = Unit.Of(u)!;
            var hero = (Hero)Unit.Of(u)!;
            unit.Name += " the Brave";
            hero.ProperName += "!";
            unit.Name ??= "x";
            unit.Name = "x";
            """);

        Assert.Equal(new[] { "MW0002: unit.Name", "MW0002: hero.ProperName", "MW0002: unit.Name" }, found);
    }

    // AnimatedImage's Frames, Interval, Loop, Preload and Index decide when its timer is made, how long it runs and when it ends,
    // which every machine must do alike, so none may be set on one machine; only the reads are local-safe. The [LocalSafe] on each
    // property covers its getter only.
    [Fact]
    public void setting_an_animated_image_inside_local_for_is_refused_and_reading_it_is_not()
    {
        var found = MapCode.Check("""
            var image = new AnimatedImage();
            Local.For(p, () =>
            {
                image.Frames = new[] { "a.blp", "b.blp" };
                image.Index = 1;
                image.Loop = false;
                image.Interval = 0.2f;
                image.Preload = false;
                var frames = image.Frames;
                var index = image.Index;
                var playing = image.IsPlaying;
                var loop = image.Loop;
                var interval = image.Interval;
                var preload = image.Preload;
            });
            """);

        Assert.Equal(new[] { "MW0001: image.Frames", "MW0001: image.Index", "MW0001: image.Loop", "MW0001: image.Interval", "MW0001: image.Preload" }, found);
    }

    [Fact]
    public void setting_a_property_marked_local_safe_says_the_mark_covers_the_getter_only()
    {
        var message = MapCode.Message("""
            var image = new AnimatedImage();
            Local.For(p, () => image.Index = 1);
            """, "");

        Assert.Contains("[LocalSafe] on a property covers its getter only", message);
    }

    [Fact]
    public void playing_and_stopping_an_animated_image_inside_local_for_is_refused()
    {
        var found = MapCode.Check("""
            var image = new AnimatedImage();
            Local.For(p, () =>
            {
                image.Play();
                image.Stop();
                image.Visible = false;
            });
            """);

        Assert.Equal(new[] { "MW0001: image.Play()", "MW0001: image.Stop()" }, found);
    }
}
