using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace Moonwell.Testing
{
#if DEBUG
    /// <summary>A game component that only holds what the cases make in it.</summary>
    public sealed class LeakHolder : GameComponent
    {
    }

    /// <summary>A map that sets how many children a scope may hold before the leak report, and starts a leak holder.</summary>
    public sealed class BudgetMap : Map
    {
        /// <summary>Makes the map with a budget.</summary>
        public BudgetMap(int budget)
        {
            ScopeLeakBudget = budget;
            Components.Add(new LeakHolder());
        }
    }

    /// <summary>A list in a static field, which the leak report names as what holds the units in it.</summary>
    public static class LeakKeeper
    {
        /// <summary>The units kept.</summary>
        public static List<Unit>? Units;

        /// <summary>A closure that keeps a list of units it captured.</summary>
        public static Func<int>? Closure;
    }

    /// <summary>A page of units, each with a text, made in the component and ended with it, as survival-harmony's model viewer does (J184).</summary>
    public sealed class LeakPage : GameComponent
    {
        /// <summary>The newest page, the only one the map keeps.</summary>
        public static LeakPage? Newest;

        protected override void OnAdded()
        {
            for (var i = 0; i < 50; i++)
            {
                var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, i * 64.0f, 0.0f, this, 270.0f);
                unit.AddText("" + i, this);
            }
        }
    }

    /// <summary>A unit component that only hangs from its unit, for what the leak report names under a held unit.</summary>
    public sealed class LeakPart : UnitComponent
    {
    }

    /// <summary>A unit class of the map that keeps two of its components in fields, as a map's creature keeps its brain.</summary>
    public sealed class PartedUnit : Unit
    {
        /// <summary>The first component kept.</summary>
        public LeakPart? First;

        /// <summary>The second component kept.</summary>
        public LeakPart? Second;
    }

    /// <summary>A unit component whose OnAdded takes 3 ms of the fake debug world's clock, for the profiler's reactions.</summary>
    public sealed class SlowPart : UnitComponent
    {
        /// <summary>The fake debug world whose clock OnAdded moves on.</summary>
        public static FakeDebugWorld? Debug;

        protected override void OnAdded()
        {
            Debug!.ClockSeconds += 0.003f;
        }
    }

    /// <summary>Cases for the debug tools of 0.11 (decisions 261 to 265): leak tracking, the profiler, the panel's sections, the cheats and the map's own debug commands.</summary>
    public static class ToolsCases
    {
        /// <summary>A unit of the footman type taken in at a place.</summary>
        private static Unit UnitAt(FakeWorld world, float x, float y)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"));
            world.PlaceUnit(handle, x, y);
            return Unit.Of(handle)!;
        }

        /// <summary>Installs the fake debug world and turns the mode on with -debug.</summary>
        private static FakeDebugWorld On(FakeWorld world)
        {
            var debug = FakeDebugWorld.Install(world);
            debug.Chat(0, "-debug");
            return debug;
        }

        private static void Nothing()
        {
        }

        /// <summary>Whether any logged line holds the text.</summary>
        private static int Logged(FakeWorld world, string text)
        {
            var found = 0;
            for (var i = 0; i < world.Logged.Count; i++)
            {
                // IndexOf, not Contains: the fork's CoreSystem 2.0.3-moonwell.12 starts Contains's search past the start when the text holds a Lua magic character.
                if (world.Logged[i].IndexOf(text) >= 0)
                {
                    found++;
                }
            }

            return found;
        }

        /// <summary>The last line logged, for a failure's message.</summary>
        private static string Last(FakeWorld world)
        {
            return world.Logged.Count > 0 ? world.Logged[world.Logged.Count - 1] : "nothing logged";
        }

        /// <summary>Whether a line of the panel holds the text.</summary>
        private static bool Shows(FakeDebugWorld debug, string text)
        {
            var lines = debug.PanelLines();
            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i].IndexOf(text) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>A full collection: Lua's, which the host keeps for the cases, or .NET's.</summary>
        /// @CSharpLua.Template = "LuaHostCollectGarbage('collect')"
        private static void Collect()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        /// <summary>True in Lua, where the profiler wraps the map's reactions.</summary>
        /// @CSharpLua.Template = "true"
        private static bool InLua()
        {
            return false;
        }

        /// <summary>Makes units and removes them, keeping them in the list when one is given; out of line, so .NET keeps no reference to them in the case.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeAndRemove(FakeWorld world, int count, List<Unit>? kept)
        {
            for (var i = 0; i < count; i++)
            {
                var unit = UnitAt(world, i * 10.0f, 0.0f);
                kept?.Add(unit);
                unit.Remove();
            }
        }

        /// <summary>Moonwell's own timers (OwnAfter, OwnEvery, OwnClose) are not counted by a scope's leak report: 700 of them make none, and the map's own timers past 500 do (J434).</summary>
        public static void OwnTimersNotCounted(FakeWorld world)
        {
            var holder = Game.Instance.Add(new LeakHolder());
            for (var i = 0; i < 700; i++)
            {
                holder.OwnAfter(1000.0f, Nothing);
                holder.OwnClose(1000.0f, Nothing);
                holder.OwnEvery(1000.0f, Nothing);
            }

            Expect.Equal(0, Logged(world, "LeakHolder.Leak"), "no report for 2,100 own timers: " + Last(world));
            for (var i = 0; i < 499; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(0, Logged(world, "LeakHolder.Leak"), "none at 499 of the map's");
            holder.After(1000.0f, Nothing);
            Expect.Equal(1, Logged(world, "Moonwell: LeakHolder.Leak failed: holds 500 things it has not ended (Timer 500)"), "the report at 500, own timers left out: " + Last(world));
        }

        /// <summary>A scope is reported when it holds 500 children, with what it holds, and again at 1,000, not between (decision 262).</summary>
        public static void ScopeGrows(FakeWorld world)
        {
            var holder = Game.Instance.Add(new LeakHolder());
            for (var i = 0; i < 499; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(0, Logged(world, "LeakHolder.Leak"), "reports at 499");
            holder.After(1000.0f, Nothing);
            Expect.Equal(1, Logged(world, "Moonwell: LeakHolder.Leak failed: holds 500 things it has not ended (Timer 500)"), "the report at 500: " + Last(world));
            for (var i = 0; i < 499; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(1, Logged(world, "LeakHolder.Leak"), "reports at 999");
            holder.After(1000.0f, Nothing);
            Expect.Equal(1, Logged(world, "holds 1,000 things it has not ended (Timer 1,000)"), "the report at 1,000");
        }

        /// <summary>A map's ScopeLeakBudget moves the first report, and the doubling follows it; a new game has the 500 again, and a budget under 1 is reported and leaves it.</summary>
        public static void ScopeLeakBudgetRaised(FakeWorld world)
        {
            var raised = Simulation.Start(new BudgetMap(1000));
            var holder = Game.Instance.Get<LeakHolder>()!;
            for (var i = 0; i < 999; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(0, Logged(raised.World, "LeakHolder.Leak"), "no report at 999, past the 500 of before: " + Last(raised.World));
            holder.After(1000.0f, Nothing);
            Expect.Equal(1, Logged(raised.World, "Moonwell: LeakHolder.Leak failed: holds 1,000 things it has not ended (Timer 1,000)"), "the report at the budget: " + Last(raised.World));

            var lowered = Simulation.Start(new BudgetMap(20));
            holder = Game.Instance.Get<LeakHolder>()!;
            for (var i = 0; i < 19; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(0, Logged(lowered.World, "LeakHolder.Leak"), "none at 19");
            holder.After(1000.0f, Nothing);
            Expect.Equal(1, Logged(lowered.World, "holds 20 things it has not ended"), "the report at 20");

            var plain = Simulation.Start(new BudgetMap(500));
            holder = Game.Instance.Get<LeakHolder>()!;
            for (var i = 0; i < 500; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(1, Logged(plain.World, "holds 500 things it has not ended"), "the default is 500");

            var bad = Simulation.Start(new BudgetMap(0));
            Expect.Equal(1, Logged(bad.World, "Map.ScopeLeakBudget"), "a budget under 1 is reported: " + Last(bad.World));
            holder = Game.Instance.Get<LeakHolder>()!;
            for (var i = 0; i < 500; i++)
            {
                holder.After(1000.0f, Nothing);
            }

            Expect.Equal(1, Logged(bad.World, "holds 500 things it has not ended"), "and the 500 stays");
        }

        /// <summary>
        /// Ended units a list still holds count once two canaries dropped one after the other, the first after their end,
        /// have been collected and a minute has passed; those let go of don't; 100 are reported with their class (decision 262).
        /// </summary>
        public static void HeldCounted(FakeWorld world)
        {
            var kept = new List<Unit>();
            MakeAndRemove(world, 100, kept);
            MakeAndRemove(world, 50, null);
            world.Advance(10.5f);
            Collect();
            world.Advance(10.0f);
            Collect();
            world.Advance(10.0f);
            Expect.Equal(0, Leaks.Held, "held before a minute");
            world.Advance(30.0f);
            Expect.Equal(100, Leaks.Held, "held a minute on");
            Expect.Equal("Unit 100", HeldObjects.Summary(), "by class");
            var holder = InLua() ? "; 100 may be held where the walk cannot see" : string.Empty;
            Expect.Equal(1, Logged(world, "Moonwell: Moonwell.Leak failed: 100 objects that ended over a minute ago are still held by code (Unit 100" + holder + ")"), "the report: " + Last(world));
            Expect.Equal(100, kept.Count, "the list still holds them");
        }

        /// <summary>One canary collected after an object's end is not enough, as Lua's incremental collector may let an object that ended after it was marked survive the collection that takes the canary: nothing counts until a canary made after that one was seen collected has been collected too.</summary>
        public static void HeldNeedsTwoCanaries(FakeWorld world)
        {
            var kept = new List<Unit>();
            MakeAndRemove(world, 100, kept);
            world.Advance(10.5f);
            Collect();
            world.Advance(60.0f);
            Expect.Equal(0, Leaks.Held, "one canary collected, and a minute gone: " + HeldObjects.Summary());
            Expect.Equal(0, Logged(world, "Moonwell.Leak"), "no report: " + Last(world));
            Collect();
            world.Advance(10.0f);
            Expect.Equal(100, Leaks.Held, "the second canary collected too");
            Expect.Equal(100, kept.Count, "the list still holds them");
        }

        /// <summary>An object that ended after a canary was made counts only with a canary made after that one was seen collected: the canary collected after its end, as the old count took, is not enough.</summary>
        public static void HeldEndedAfterACanary(FakeWorld world)
        {
            var kept = new List<Unit>();
            world.Advance(10.5f);
            Collect();
            world.Advance(10.0f);
            MakeAndRemove(world, 100, kept);
            Collect();
            world.Advance(10.0f);
            Collect();
            world.Advance(10.0f);
            world.Advance(60.0f);
            Expect.Equal(0, Leaks.Held, "the canaries made after the end, one collected: " + HeldObjects.Summary());
            Collect();
            world.Advance(10.0f);
            Expect.Equal(100, Leaks.Held, "a canary made after one seen collected is collected too");
            Expect.Equal(100, kept.Count, "the list still holds them");
        }

        /// <summary>Ends the newest page, if any, and adds a new one in its place; out of line, so .NET keeps no reference to the pages in the case.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void TurnPage()
        {
            LeakPage.Newest?.End();
            LeakPage.Newest = Game.Instance.Add(new LeakPage());
        }

        /// <summary>Units made in a component and ended with it, each with a text over it, are let go once the game has removed them: pages ended a minute ago are not reported as held (J184).</summary>
        public static void EndedPagesLetGo(FakeWorld world)
        {
            TurnPages(world);
        }

        /// <summary>Moonwell holds no ended unit while the game still reads a removed unit's type id: it keeps only the handle, so its own table is no holder (J184).</summary>
        public static void EndedPagesLetGoWhileTypeReads(FakeWorld world)
        {
            world.RemovedUnitsStay = true;
            TurnPages(world);
        }

        /// <summary>Turns six pages, ten seconds apart, and checks two minutes on that no ended page or unit is held.</summary>
        private static void TurnPages(FakeWorld world)
        {
            // A page of a run before, on another world, is not ended here.
            LeakPage.Newest = null;
            for (var i = 0; i < 6; i++)
            {
                TurnPage();
                world.Advance(10.0f);
            }

            for (var i = 0; i < 12; i++)
            {
                Collect();
                world.Advance(10.0f);
            }

            Expect.Equal(0, Leaks.Held, "held: " + HeldObjects.Summary());
            Expect.Equal(0, Logged(world, "Moonwell.Leak"), "no report: " + Last(world));
            LeakPage.Newest = null;
        }

        /// <summary>Makes units in an owner that lives on and removes each one at once or after a timer; out of line, so .NET keeps no reference to them in the case.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeInOwnerAndRemove(Scope owner, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var unit = Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, i * 10.0f, 0.0f, owner, 270.0f);
                // A long timer that names the unit, still in the scheduler's heap when the unit ends.
                unit.After(600.0f, unit.Remove);
                if (i % 2 == 0)
                {
                    unit.Remove();
                }
                else
                {
                    unit.After(1.0f, unit.Remove);
                }
            }
        }

        /// <summary>Units made with an owner that lives on, and removed, are held by nothing of Moonwell's: no ended unit is counted a minute on and the owner holds no child (J420).</summary>
        public static void RemovedOwnedUnitsLetGo(FakeWorld world)
        {
            var owner = Game.Instance.Add(new LeakHolder());
            MakeInOwnerAndRemove(owner, 200);
            world.Advance(10.5f);
            for (var i = 0; i < 12; i++)
            {
                Collect();
                world.Advance(10.0f);
            }

            Expect.Equal(0, owner.ChildCount, "the owner's children");
            Expect.Equal(0, Leaks.Held, "held: " + HeldObjects.Summary());
            Expect.Equal(0, Logged(world, "Moonwell.Leak"), "no report: " + Last(world));
        }

        /// <summary>The report names the table that holds the ended objects, in Lua, where it walks the tables from the globals; .NET names none (J184).</summary>
        public static void HeldNamesHolder(FakeWorld world)
        {
            LeakKeeper.Units = new List<Unit>();
            MakeAndRemove(world, 100, LeakKeeper.Units);
            world.Advance(10.5f);
            Collect();
            world.Advance(10.0f);
            Collect();
            world.Advance(40.0f);
            Expect.Equal(100, Leaks.Held, "held a minute on");
            var holder = InLua() ? "; held by Moonwell.Testing.LeakKeeper.Units 100" : string.Empty;
            Expect.Equal(1, Logged(world, "still held by code (Unit 100" + holder + "); let go of what has ended"), "the report: " + Last(world));
            LeakKeeper.Units = null;
        }

        /// <summary>Components that hang from a held unit are named under the table that holds the unit, with their count, in Lua; .NET names none.</summary>
        public static void HeldNamesWhatHangs(FakeWorld world)
        {
            LeakKeeper.Units = new List<Unit>();
            MakeAndRemoveWithParts(world, 40, LeakKeeper.Units);
            world.Advance(10.5f);
            Collect();
            world.Advance(10.0f);
            Collect();
            world.Advance(40.0f);
            Expect.Equal(120, Leaks.Held, "the units and their components");
            var holder = InLua() ? "; held by Moonwell.Testing.LeakKeeper.Units 40 with 80 held through them" : string.Empty;
            Expect.Equal(1, Logged(world, "still held by code (" + HeldObjects.Summary() + holder + "); let go of what has ended"), "the report: " + Last(world));
            LeakKeeper.Units = null;
        }

        /// <summary>Makes units with two components each and removes them, keeping the units in a list; out of line, so .NET keeps no reference to them in the case.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void MakeAndRemoveWithParts(FakeWorld world, int count, List<Unit> kept)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h0pt"), () => new PartedUnit());
            for (var i = 0; i < count; i++)
            {
                var handle = world.NewUnit(ObjectTypes.FourCC("h0pt"));
                world.PlaceUnit(handle, i * 10.0f, 0.0f);
                var unit = (PartedUnit)Unit.Of(handle)!;
                unit.First = unit.Add(new LeakPart());
                unit.Second = unit.Add(new LeakPart());
                kept.Add(unit);
                unit.Remove();
            }
        }

        /// <summary>A unit kept by a closure's upvalue (a captured list) is named by the table that holds the closure, where the Lua has a debug library; in .NET there is no holder (J510).</summary>
        public static void HeldNamesClosureHolder(FakeWorld world)
        {
            LeakKeeper.Closure = Capture(world, 100);
            world.Advance(10.5f);
            Collect();
            world.Advance(10.0f);
            Collect();
            world.Advance(40.0f);
            Expect.Equal(100, Leaks.Held, "held a minute on");
            var holder = InLua() ? "; held by Moonwell.Testing.LeakKeeper.Closure.(upvalue " : "); let go";
            Expect.Equal(1, Logged(world, "still held by code (Unit 100" + holder), "the report: " + Last(world));
            LeakKeeper.Closure = null;
        }

        /// <summary>Makes and removes units, keeping them in a list that a returned closure captures; out of line, so .NET keeps no reference to them in the case.</summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static Func<int> Capture(FakeWorld world, int count)
        {
            var kept = new List<Unit>();
            MakeAndRemove(world, count, kept);
            return () => kept.Count;
        }

        /// <summary>The profiler times a timer's runs and a map's section, shows them in the panel, and writes every line to profile.txt at its stop (decision 263).</summary>
        public static void ProfileTimersAndSections(FakeWorld world)
        {
            var debug = On(world);
            debug.Chat(0, "-profile");
            Expect.True(Profiler.On, "on after -profile");
            Expect.True(Shows(debug, "PROFILE  running"), "the panel's profile");
            Game.Instance.Every(1.0f, () => debug.ClockSeconds += 0.002f);
            debug.Advance(3.0f);
            DebugMode.StartTiming("Pathing");
            debug.ClockSeconds += 0.005f;
            DebugMode.StopTiming("Pathing");
            DebugMode.StopTiming("Pathing");
            debug.Chat(0, "-profile");
            Expect.True(!Profiler.On, "off after -profile again");
            var lines = debug.Files[Profiler.FilePath];
            Expect.True(lines[0].StartsWith("Moonwell profile: "), "the file's heading");
            Expect.Equal("what | calls | total ms | ms a second | average us", lines[1], "the columns");
            // The sweep, Moonwell's own timer every 0.25 s, took no time, so its line comes last.
            Expect.Equal(5, lines.Count, "the lines");
            Expect.True(lines[2].StartsWith("Every 1.0 s at ") || lines[2].StartsWith("Moonwell: Game, every 1.0 s"), "the timer's line names it: " + lines[2]);
            Expect.True(lines[2].IndexOf(" | 3 | 6.0 | ") >= 0, "three runs, 6 ms: " + lines[2]);
            Expect.True(lines[3].StartsWith("Pathing | 1 | 5.0 | "), "the section, once, 5 ms: " + lines[3]);
            Expect.Equal("0.03", Profiler.Seconds(1.0f / 32.0f), "1/32 s in hundredths");
            Expect.Equal("0.1", Profiler.Seconds(0.1f), "0.1 s in tenths");
            Expect.True(lines[4].StartsWith("Moonwell: Game, every ") && lines[4].IndexOf(" | 0.0 | ") >= 0, "the sweep: " + lines[4]);
        }

        /// <summary>In Lua the profiler wraps a map's class's reactions while it runs, and puts them back at its stop.</summary>
        public static void ProfileReactions(FakeWorld world)
        {
            var debug = On(world);
            SlowPart.Debug = debug;
            var unit = UnitAt(world, 0.0f, 0.0f);
            unit.Add(new SlowPart());
            debug.Chat(0, "-profile");
            unit.Add(new SlowPart());
            debug.Chat(0, "-profile");
            unit.Add(new SlowPart());
            if (!InLua())
            {
                return;
            }

            var lines = debug.Files[Profiler.FilePath];
            Expect.True(lines[2].StartsWith("SlowPart.OnAdded | 1 | 3.0 | "), "the reaction, once, 3 ms: " + lines[2]);
        }

        /// <summary>The new commands answer only while the mode is on; a map's command of the same name wins, with a report; a map's debug command is heard all game and -help lists it (decisions 261 and 265).</summary>
        public static void MapCommandWins(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var debug = FakeDebugWorld.Install(world);
            var player = Player.Get(0);
            var gold = player.Gold;
            debug.Chat(0, "-gold 100");
            Expect.Equal(gold, player.Gold, "-gold while off");
            var waves = 0;
            DebugMode.Command("wave", "starts the next wave", (who, rest) => waves++);
            world.Chat(Player.Get(0), "-wave");
            Expect.Equal(1, waves, "the map's debug command while off");
            debug.Chat(0, "-debug");
            debug.Chat(0, "-gold 100");
            Expect.Equal(gold + 100, player.Gold, "-gold while on");
            var heard = 0;
            Game.Instance.Command("gold", (who, rest) => heard++);
            Expect.Equal(1, Logged(world, "-gold is the map's command; the debug -gold steps aside in this development build"), "the clash's note");
            Expect.Equal(0, Logged(world, "failed"), "the clash is no failure");
            var shown = 0;
            for (var i = 0; i < world.Printed.Count; i++)
            {
                if (world.Printed[i].IndexOf("-gold is the map's command") >= 0)
                {
                    shown++;
                    Expect.Equal("Moonwell: -gold is the map's command; the debug -gold steps aside in this development build", world.Printed[i], "a plain line, not the red one of a failure");
                }
            }

            Expect.Equal(1, shown, "shown once");
            Game.Instance.Command("gold", (who, rest) => heard += 0);
            Expect.Equal(1, Logged(world, "-gold is the map's command"), "a second command of the name does not note it again");
            world.Chat(Player.Get(0), "-gold 100");
            debug.Chat(0, "-gold 100");
            Expect.Equal(1, heard, "the map's -gold");
            Expect.Equal(gold + 100, player.Gold, "the debug -gold stepped aside");
            debug.Chat(0, "-help");
            Expect.True(Shows(debug, "-wave: starts the next wave"), "-help lists the map's debug command");
            Expect.True(Shows(debug, "The map's: -gold"), "-help lists the map's own commands");
        }

        /// <summary>DebugMode.Command with a scope is heard and listed by -help until the scope ends (since 0.60.0); without one, all game.</summary>
        public static void MapCommandInScope(FakeWorld world)
        {
            world.SetSlot(0, SlotState.Playing, Controller.User);
            var debug = FakeDebugWorld.Install(world);
            var scope = new TestScope("round", new System.Collections.Generic.List<string>());
            var heard = 0;
            var always = 0;
            DebugMode.Command("round", "starts a round", (who, rest) => heard++, scope);
            DebugMode.Command("forever", "stays", (who, rest) => always++);
            world.Chat(Player.Get(0), "-round");
            Expect.Equal(1, heard, "heard while the scope lasts");
            debug.Chat(0, "-debug");
            debug.Chat(0, "-help");
            Expect.True(Shows(debug, "-round: starts a round"), "listed while the scope lasts");
            scope.End();
            world.Chat(Player.Get(0), "-round");
            world.Chat(Player.Get(0), "-forever");
            Expect.Equal(1, heard, "not heard once the scope ended");
            Expect.Equal(1, always, "the one with no scope is heard all game");
            debug.Chat(0, "-help");
            debug.Chat(0, "-help");
            Expect.True(Shows(debug, "-forever: stays"), "the other is listed");
            Expect.True(!Shows(debug, "-round: starts a round"), "and the ended one is not");
        }

        /// <summary>J501: Map's -debug and -stats commands step DebugSession aside without running both.</summary>
        public static void BuiltInDebugCommandsStepAside(FakeWorld world)
        {
            var debug = FakeDebugWorld.Install(world);
            var debugCount = 0;
            var statsCount = 0;
            Game.Instance.Command("debug", (who, rest) => debugCount++);
            Game.Instance.Command("stats", (who, rest) => statsCount++);

            world.SetSlot(0, SlotState.Playing, Controller.User);
            world.Chat(Player.Get(0), "-debug");
            debug.Chat(0, "-debug");
            Expect.Equal(1, debugCount, "map -debug ran");
            Expect.Equal(false, DebugSession.IsOn, "DebugSession stayed off");

            world.Chat(Player.Get(0), "-stats");
            debug.Chat(0, "-stats");
            Expect.Equal(1, statsCount, "map -stats ran");
        }

        /// <summary>The cheats on the selection and the typer: -kill, -heal, -god, -spawn, -lumber, -find (decision 265).</summary>
        public static void Cheats(FakeWorld world)
        {
            var debug = On(world);
            var unit = UnitAt(world, 100.0f, 0.0f);
            debug.Chat(0, "-kill");
            Expect.True(unit.IsAlive, "-kill with nothing selected");
            Expect.True(world.PrintedTexts[world.PrintedTexts.Count - 1].IndexOf("Select a unit first") >= 0, "-kill asks for a selection");
            debug.CtrlClick(0, 100.0f, 0.0f);
            unit.Life = 10.0f;
            debug.Chat(0, "-heal");
            Expect.Near(unit.MaxLife, unit.Life, "-heal");
            debug.Chat(0, "-god");
            Expect.True(debug.Invulnerable.Contains(unit.Handle), "-god");
            debug.Chat(0, "-god");
            Expect.True(!debug.Invulnerable.Contains(unit.Handle), "-god again");
            var before = KnownUnits.Live.Count;
            debug.Chat(0, "-spawn hfoo 3");
            Expect.Equal(before + 3, KnownUnits.Live.Count, "-spawn hfoo 3");
            var lumber = Player.Get(0).Lumber;
            debug.Chat(0, "-lumber 50");
            Expect.Equal(lumber + 50, Player.Get(0).Lumber, "-lumber 50");
            debug.Chat(0, "-find unit");
            Expect.True(DebugMode.Selected != null && DebugMode.Selected != unit, "-find selects the next unit");
            debug.CtrlClick(0, 100.0f, 0.0f);
            debug.Chat(0, "-kill");
            Expect.True(!unit.IsAlive, "-kill");
        }

        /// <summary>With nothing Ctrl + click selected, -hurt, -kill and -god act on the units the typer selected in the game (J166); -hurt takes an amount.</summary>
        public static void CheatsOnTheSelection(FakeWorld world)
        {
            var debug = On(world);
            var first = UnitAt(world, 1000.0f, 0.0f);
            var second = UnitAt(world, 1100.0f, 0.0f);
            var other = UnitAt(world, 1200.0f, 0.0f);
            world.PlayerSelects(first.Handle, 0);
            world.PlayerSelects(second.Handle, 0);
            world.PlayerSelects(other.Handle, 1);
            debug.Chat(0, "-hurt");
            Expect.True(world.PrintedTexts[world.PrintedTexts.Count - 1].IndexOf("-hurt takes an amount") >= 0, "-hurt asks for an amount");
            first.Life = 300.0f;
            second.Life = 300.0f;
            other.Life = 300.0f;
            var life = first.Life;
            debug.Chat(0, "-hurt 100");
            Expect.Near(life - 100.0f, first.Life, "-hurt 100 on the first");
            Expect.Near(life - 100.0f, second.Life, "and on the second");
            Expect.Near(life, other.Life, "not on another player's selection");
            debug.Chat(0, "-god");
            Expect.True(debug.Invulnerable.Contains(first.Handle) && debug.Invulnerable.Contains(second.Handle), "-god on both");
            debug.Chat(0, "-god");
            Expect.True(!debug.Invulnerable.Contains(first.Handle) && !debug.Invulnerable.Contains(second.Handle), "-god again on both");
            debug.Chat(0, "-kill");
            Expect.True(!first.IsAlive && !second.IsAlive, "-kill kills the selection");
            Expect.True(other.IsAlive, "and not another player's");
            debug.CtrlClick(0, 1200.0f, 0.0f);
            debug.Chat(0, "-kill");
            Expect.True(!other.IsAlive, "a Ctrl + click selection comes first");
        }

        /// <summary>-timers lists the next timers; -leaks the scopes holding most and the counts; -scopes the tree (decisions 262 and 265).</summary>
        public static void Sections(FakeWorld world)
        {
            var debug = On(world);
            var holder = Game.Instance.Add(new LeakHolder());
            holder.After(5.0f, Nothing);
            holder.After(7.0f, Nothing);
            debug.Chat(0, "-timers");
            Expect.True(Shows(debug, "TIMERS"), "-timers shows");
            Expect.True(Shows(debug, "in 5.0 s · once"), "the timer due in 5 s");
            debug.Chat(0, "-leaks");
            Expect.True(!Shows(debug, "TIMERS"), "-leaks replaces -timers");
            Expect.True(Shows(debug, "LEAKS"), "-leaks shows");
            Expect.True(Shows(debug, "ended but held over a minute: 0"), "the held line");
            debug.Chat(0, "-scopes");
            Expect.True(Shows(debug, "SCOPES  of Game"), "-scopes shows the game's");
            Expect.True(Shows(debug, "  LeakHolder 1: 2 (Timer 2)"), "the holder's line: " + debug.PanelText);
            debug.Chat(0, "-scopes");
            Expect.True(!Shows(debug, "SCOPES"), "-scopes again hides it");
        }
    }
#endif
}
