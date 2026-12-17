using System;
using System.Collections.Generic;
using System.ComponentModel;
using Moonwell.Engine;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The runtime's static state: the world it talks to, and the state each task adds.</summary>
    public static class Runtime
    {
#if MOONWELL_LUA
        /// <summary>The world the runtime talks to; set by Reset.</summary>
        internal static IWorld World = null!;
#else
        private static IWorld? world;

        /// <summary>
        /// The world the runtime talks to; set by Reset. On .NET there is none while the build constructs the map's classes,
        /// before any game exists, and reading it then throws <see cref="NoGameException"/>, which the build names as the
        /// class calling the game. The game's Lua keeps a plain field.
        /// </summary>
        internal static IWorld World
        {
            get => world ?? throw new NoGameException("the game's world");
            set => world = value;
        }

        /// <summary>Whether there is a world: not while the build constructs the map's classes.</summary>
        internal static bool HasWorld => world != null;
#endif

        /// <summary>The scheduler that runs the timers; set by Reset.</summary>
        internal static Scheduler Scheduler = null!;

#if DEBUG
        /// <summary>Moonwell's clock in a development build, which the world's Now and WakeIn go through; set by Reset.</summary>
        internal static DebugClock Clock = null!;
#endif

        /// <summary>Makes a world the runtime's world and clears the state of every task.</summary>
        internal static void Reset(IWorld world)
        {
            World = world;
#if DEBUG
            Clock = new DebugClock();
#endif
            Errors.Reset();
            Scheduler = new Scheduler();
            Hooks.Reset();
            Events.Reset();
            Game.Instance = new Game();
            Player.Reset();
            Team.Reset();
            Inbound.ResetAlliances();
            Inbound.ResetNesting();
            Inbound.ResetUnpaused();
            StatSheet.ResetNesting();
            Inbound.CodeOrders = 0;
            Inbound.QueueLevel = 0;
            Sharing.Reset();
            W3Mmd.Reset();
            ChatCommand.Reset();
            ChatListener.Reset();
            RealClock.Reset();
            ReplayGuard.Reset();
            SaveGame.Reset();
            FileMemory.Reset();
            Seal.Reset();
            PlayerFile.Folder = "Map";
            KnownUnits.Reset();
            UnitPool.Reset();
            People.Reset();
            KnownItems.Reset();
            KnownDestructables.Reset();
            PlacedDestructables.Reset();
            ObjectTypes.Reset();
            Dummies.Reset();
            HeroTable.Reset();
            KillTable.Reset();
            RoundIcons.Reset();
            DayConstants.Reset();
            DayChange.Reset();
            FloatingTexts.Reset();
            MovingTexts.Reset();
            SelectionChanges.Reset();
            Delivering.Reset();
            Spending.Reset();
            LastingLightning.Reset();
            Music.Reset();
            Cinematic.Reset();
            ScreenFades.Reset();
            Boards.Reset();
            TimerWindow.TimerRow.Reset();
            Leaderboards.Reset();
            Dialogs.Reset();
            Transmission.Reset();
            FileLengths.Reset();
            LiveVisions.Reset();
            PathingHook.Reset();
#if DEBUG
            DebugSession.Reset();
            DebugViews.Reset();
            DebugPanel.Reset();
            DebugStats.Reset();
            Leaks.Reset();
            Profiler.Reset();
            DebugTools.Reset();
            LoopGuard.Reset();
#endif
            Game.Instance.Every(0.25f, Sweep.Run);
        }

        /// <summary>Called when a wake request is due; runs the timers that are due.</summary>
        internal static void Wake()
        {
            Inbound.ResetNesting();
            Scheduler.Wake();
        }

        /// <summary>Starts the runtime on the game; the map's Main calls it once, with the setup that registers its types and components. Started hidden (the map class's StartHidden), the HUD is hidden and the screen covered black here, before the setup and before the game has drawn.</summary>
        internal static void Start(Action setup, bool startHidden = false)
        {
#if DEBUG
            Leaks.CountHandles();
#endif
            Reset(new NativeWorld());
            if (startHidden)
            {
                Game.Instance.Cover();
            }

#if DEBUG
            DebugSession.Install(new NativeDebugWorld((NativeWorld)World));
#endif
            if (RealClock.Wanted)
            {
                RealClock.Share();
            }

            ReplayGuard.Start();
            if (Spending.Watched)
            {
                NativeWorld.WatchSpending();
            }

            NativeWorld.Later(() => Begin(setup));
        }

        /// <summary>Puts the map's player files in a folder of CustomMapData named for the map: the map's Main calls it, in the register step, from the map's SaveFolder or name.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallSaveFolder(string folder)
        {
            PlayerFile.Folder = folder;
        }

        /// <summary>Shares the first person's date with every machine before the game's start: the map's Main calls it while the map loads, when the map's code names RealTime, so the loading screen hides the wait.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ShareStartDate()
        {
            RealClock.Wanted = true;
        }

        /// <summary>Watches every player's gold and lumber from the runtime's start, so that GoldSpent and LumberSpent count from the first moment: the map's Main calls it while the map loads, when the map's code names one of them.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void WatchSpending()
        {
            Spending.Watched = true;
        }

        /// <summary>Gives heroes the map's experience table, from level 1's total (0) to the top level's; the map's Main calls it, before anything registers, when the map's gameplay constants change the standard table.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallHeroExperience(int[] experience)
        {
            HeroTable.Install(experience);
        }

        /// <summary>Gives a simulation the experience constants of the map's gameplay: the lists and formulas of a kill's experience for a unit and for a hero, the top unit level, the percent each hero level gets of a share, the range, whether a building's death counts, and the factor of a summoned unit's. The build writes the call into the simulation's start, not the map's, when the constants change the standard ones.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallKillExperience(float[] normal, float[] normalFormula, int topUnitLevel, float[] hero, float[] heroFormula, float[] factors, float range, bool buildings, float summoned)
        {
            KillTable.Install(normal, normalFormula, topUnitLevel, hero, heroFormula, factors, range, buildings, summoned);
        }

        /// <summary>Gives the game the icons a looks row has a round copy of; the map's Main calls it, in the register step, for each name of such rows.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallRoundIcons(string name, string[] icons)
        {
            RoundIcons.Install(name, icons);
        }

        /// <summary>The round copy of an icon, else its path as it is: the map's Looks.Round calls it.</summary>
        [LocalSafe]
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static string RoundIcon(string path)
        {
            return RoundIcons.Of(path);
        }

        /// <summary>Listens for every unit's orders from the start, so that LastOrder and Reissue have them: the map's Main calls it, in the register step, when the map's code reads them.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListenForOrders()
        {
            Events.Need(Hook.OnUnitOrdered);
        }

        /// <summary>Listens for the game's summons from the start, so that Summoner and Summons have them: the map's Main calls it, in the register step, when the map's code reads them.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListenForSummons()
        {
            Events.Need(Hook.OnSummon);
        }

        /// <summary>Listens for every player's selections from the start, so that Player.Selection has them: the map's Main calls it, in the register step, when the map's code reads it.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListenForSelection()
        {
            Events.Need(Hook.OnSelection);
        }

        /// <summary>Listens for loads and unloads from the start, so that Unit.Transport and Cargo have them: the map's Main calls it, in the register step, when the map's code reads them.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListenForTransports()
        {
            Events.Need(Hook.OnTransport);
        }

        /// <summary>Listens for constructions from the start, so that Unit.IsUnderConstruction is true for the map's first building too: the map's Main calls it, in the register step, when the map's code reads it.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListenForConstruction()
        {
            Events.Listen(GameEvent.Construction);
        }

        /// <summary>Gives the day the map's dawn, dusk and hours; the map's Main calls it, before anything registers, when the map's gameplay constants change the standard ones.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void InstallDay(float dawn, float dusk, float hours)
        {
            DayConstants.Install(dawn, dusk, hours);
        }

        /// <summary>Starts the runtime on the game with a map and a register step: the register step runs first, before the map's components are added; <see cref="Start(Func{Map}, Action)"/> calls it with the map it made.</summary>
        internal static void Start(Map map, Action register)
        {
            Start(() => Install(map, register), map.StartHidden);
            ((NativeWorld)World).OpenLog(map.Name);
        }

        /// <summary>Starts the runtime on the game with a map the runtime makes, and a register step. The map's Main calls it, so that an error in the map class's constructor, its static constructor, a field's initializer or a component made there is caught: the runtime starts first, the error goes to the log and, as every error does, to the screen at the game's first moment, and the game goes on with no map.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Start(Func<Map> make, Action register)
        {
            Map map;
            try
            {
                map = make();
            }
            catch (Exception error)
            {
                StartFailed("Moonwell.Map", error);
                return;
            }

            try
            {
                Start(map, register);
            }
            catch (Exception error)
            {
                StartFailed("Moonwell.Start", error);
            }
        }

        /// <summary>Reports an error that stopped the start: the world is made if the start did not get that far, and the log is opened, which Start does after the setup, so that the error has a place to go.</summary>
        private static void StartFailed(string label, Exception error)
        {
#if MOONWELL_LUA
            if (World == null)
#else
            if (!HasWorld)
#endif
            {
                Reset(new NativeWorld());
            }

            ((NativeWorld)World).OpenLog(string.Empty);
            Errors.ReportEarly(label, error);
        }

        /// <summary>Runs the register step, with every maker registered before any class's constructor runs (ObjectTypes.Registering), then adds the map's starting components to the game, in list order, or those given in their place (a Simulation's), and its player components to each player in the game; Start runs it as the setup.</summary>
        internal static void Install(Map map, Action register, List<GameComponent>? startComponents = null, List<Slot>? slots = null)
        {
            SaveGame.Key = map.SaveKey;
#if DEBUG
            Leaks.SetScopeBudget(map.ScopeLeakBudget);
#endif
            Team.Install(slots ?? map.StartSlots);
            ObjectTypes.Registering(register);
            var components = startComponents ?? map.StartComponents;
            for (var i = 0; i < components.Count; i++)
            {
                Game.Instance.Add(components[i]);
            }

            if (map.StartPlayerComponents.Count > 0)
            {
                AddPlayerComponents(map.StartPlayerComponents);
            }
        }

        /// <summary>Gives each player in the game, in slot order, its own object from each maker, in list order; a maker that throws is reported and the others run.</summary>
        private static void AddPlayerComponents(List<Func<PlayerComponent>> makers)
        {
            var players = Player.Playing;
            for (var p = 0; p < players.Count; p++)
            {
                for (var m = 0; m < makers.Count; m++)
                {
                    try
                    {
                        players[p].Add(makers[m]());
                    }
                    catch (Exception error)
                    {
                        Errors.Report("Moonwell.Setup", error);
                    }
                }
            }
        }

        /// <summary>Listens for pick-ups and drops, which is how an item's carrier is kept (Item.Carrier). Begin does it before the setup, where every machine runs the same code, and not when the first item is taken in, which Local.For code may do. Tests that make a world without Begin call it themselves.</summary>
        internal static void ListenForCarriers()
        {
            Events.Need(Hook.OnPickedUp | Hook.OnDropped);
        }

        /// <summary>Runs the setup, then takes in what is already in the world and starts the game's components; internal for the cases.</summary>
        internal static void Begin(Action setup)
        {
            // Before the map's setup runs, in the game's first instant on every machine, while the slots are as the game began.
            People.Several();
            ListenForCarriers();
            PlacedDestructables.Match();
            try
            {
                setup();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Setup", error);
            }

            foreach (var handle in World.UnitsInWorld())
            {
                try
                {
                    KnownUnits.TakeIn(handle, null, true);
                }
                catch (Exception error)
                {
                    Errors.Report("Moonwell.Start", error);
                }
            }

            foreach (var handle in World.ItemsInWorld())
            {
                if (ObjectTypes.ItemMaker(World.ItemTypeId(handle)) != null)
                {
                    try
                    {
                        KnownItems.TakeIn(handle, null);
                    }
                    catch (Exception error)
                    {
                        Errors.Report("Moonwell.Start", error);
                    }
                }
            }

            foreach (var handle in World.DestructablesInWorld())
            {
                if (ObjectTypes.DestructableMaker(World.DestructableTypeId(handle)) != null)
                {
                    try
                    {
                        KnownDestructables.TakeIn(handle, null);
                    }
                    catch (Exception error)
                    {
                        Errors.Report("Moonwell.Start", error);
                    }
                }
            }

            SpellBuffs.Begin();
            RealClock.WhenReady(StartGame);
        }

        private static void StartGame()
        {
            try
            {
                Inbound.GameStarted();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Start", error);
            }
        }
    }
}
