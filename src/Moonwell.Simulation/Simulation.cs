using System;
using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>
    /// A game run flat out on the fake world, in steps of 0.02 s. Units of a type with numbers walk straight at their move
    /// speed, chase and swing at what they attack, attack the nearest enemy in reach when idle, cast, spending the cooldown
    /// and mana, and stand 0.16 s at each order, while Moonwell's timers and reactions run as in the game. Each swing and
    /// each hit from code goes through the damage package's stages over the fake's armor, and a swing reads its unit's damage and
    /// attack speed bonus as they are then. The same seed gives the same run. Pathing, collision, missiles' flight, what spells
    /// do, buffs, vision and turning are left to the game, and a hero's attributes add no damage, armor or attack speed. Find and
    /// the interactions package answer from the fake's units. Its life counts its strength in a game started with a built map.
    /// </summary>
    public sealed partial class Simulation
    {
        private Simulation(FakeWorld world)
        {
            World = world;
        }

        /// <summary>Every error and refusal the map's game reported, kept whole and in order, whatever the build; empty for a game with no map. <c>sim.Errors.ExpectNone()</c> at a test's end fails it when the map reported any, and <see cref="StartOptions.FailOnError"/> fails it at once.</summary>
        public SimulatedErrors Errors { get; } = new SimulatedErrors();

        /// <summary>Whether a report fails the step it came in; the options' FailOnError.</summary>
        private bool failOnError;

#if !MOONWELL_LUA
        /// <summary>The first raw native's failure reported in the map's reactions and not yet thrown, with the native's name and the reaction; null for none.</summary>
        private Exception? nativeFailure;

        private string nativeName = string.Empty;

        private string nativeWhere = string.Empty;

        /// <summary>The first cast through a dummy that found no dummy type or no order registered and was not yet thrown; null for none.</summary>
        private string? unregisteredCast;

        /// <summary>The class the map's last build wrote into its assembly (SimulatedStart); null for none or for a game started with no map.</summary>
        private Type? builtStart;
#endif

        /// <summary>The fake world the game runs on. Its own Advance moves time without the play: units neither walk nor fight, and the steps Run counts fall behind, so it is not to be mixed with Run.</summary>
        public FakeWorld World { get; }

        /// <summary>The game's seconds so far.</summary>
        public float Time => World.Time;

        /// <summary>Starts an empty game on a fresh fake world, which becomes the runtime's, with the damage and stats packages running on it and every standard class of Moonwell.Objects registered by its game id on .NET. The seed gives the dice of the attacks' damage, and the seed after it the map's own random numbers (Game.Random and a Dice made without a seed). With no map there is no build's hero bonus, so a hero's life is its base field: its attributes add nothing.</summary>
        public static Simulation Start(int seed = 1)
        {
#if !MOONWELL_LUA
            ObjectNumbers.UseHeroBonus(null);
#endif
            var simulation = Begin(seed);
            simulation.InstallFrames();
#if !MOONWELL_LUA
            Registry.RegisterStandard();
            simulation.ThrowNative();
#endif
            return simulation;
        }

        /// <summary>
        /// Starts the map's game on a fresh fake world as the game would: its slots playing (slot 0 as a person when it lists
        /// none), each team's slots allied, the slots it does not list as the game has them (0 to 23 empty with no controller, 24 to 27 playing as the creeps), then its register step, its starting components, its player components on each
        /// playing slot, and every OnGameStart. On .NET the register step registers the object classes the map uses, as its
        /// build would, then every other standard class as an empty game does; in Lua it registers nothing. World Editor's placed units, and the terrain, input and physics
        /// systems, are left out; the damage, stats and areas packages run, as in a map that uses them. On .NET a hero's MaxLife, MaxMana and Mana read their totals by the hero bonus the map's last
        /// build wrote into its assembly, as the build reads them, so a hero starts with the life its strength gives; a map not
        /// built yet has none, and they read their base fields. A hero's attributes add no damage or armor. Components given
        /// start in place of the map's own starting components, in list order, each hearing OnGameStart, for a test of a part of
        /// the map its start leaves out; the map's slots, classes and player components stay. An empty list starts none. Such components are made before the map, so a static <c>Current</c> a component's constructor sets is the map's own discarded one when the map's constructor makes another of the class: <see cref="StartOptions.ComponentsBefore"/> is for that. The options also choose who plays (<see cref="StartOptions.People"/>, <see cref="StartOptions.Slots"/>), the files in front of each person (<see cref="StartOptions.Files"/>) and whether an error fails the test at once (<see cref="StartOptions.FailOnError"/>).
        /// On .NET, a map whose assembly names RealTime has the date shared before its start, as a built map's start does, so that RealTime.Now reads
        /// realSeconds (seconds since 1970; 0 reads 1970-01-01) from the first OnGameStart on, with no report; sim.World.RealSeconds set later gives the date from then on.
        /// names gives slots their names before the map starts, by slot (0 is player one), where the others read "Player 1", "Player 2" and so on: the name a save is sealed with (<c>Player.StartName</c>)
        /// is read at the start, so <c>names: new Dictionary&lt;int, string&gt; { [0] = "Local Player" }</c> makes player one's code the one a single-player game makes; sim.World.Rename after the start does not change it.
        /// </summary>
        public static Simulation Start(Map map, int seed = 1, List<GameComponent>? components = null, int realSeconds = 0, Dictionary<int, string>? names = null, StartOptions? options = null)
        {
            return Start(() => map, seed, components, realSeconds, names, options);
        }

        /// <summary>
        /// Starts the map of a class as Start(map) does, but makes the map itself, in the game's
        /// order: on the fresh game, with no object class registered, and then registers them. The game makes the map as the argument of
        /// <c>Runtime.Start</c>, before its register step, so a static field set from <c>ObjectTypes.IdOf&lt;T&gt;()</c> in the map's class, or in a
        /// class its constructor makes or first touches, throws here as it does there; a map made before the call
        /// (<c>Start(new Settings())</c>) is made before the fresh game, when an earlier start's classes may still be registered, and passes.
        /// </summary>
        public static Simulation Start<TMap>(int seed = 1, List<GameComponent>? components = null, int realSeconds = 0, Dictionary<int, string>? names = null, StartOptions? options = null)
            where TMap : Map, new()
        {
            return Start(
                () =>
                {
#if !MOONWELL_LUA
                    // .NET sets a static field when it is first read, where CSharp.lua sets it when the class is first made.
                    System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(typeof(TMap).TypeHandle);
#endif
                    return new TMap();
                },
                seed,
                components,
                realSeconds,
                names,
                options);
        }

        /// <summary>Starts a game, makes the map on it with the function, and registers the map's classes and starts it.</summary>
        private static Simulation Start(Func<Map> make, int seed, List<GameComponent>? components, int realSeconds, Dictionary<int, string>? names, StartOptions? options)
        {
            var simulation = Begin(seed);
            simulation.failOnError = options != null && options.FailOnError;
            var map = make();
#if !MOONWELL_LUA
            ObjectNumbers.UseHeroBonus(map);
            simulation.builtStart = map.GetType().Assembly.GetType(Moonwell.Build.SimulatedStartNames.Class);
            simulation.World.MapCameraBounds = MapBounds.Read(map.GetType().Assembly);
#endif
            var slots = SlotsFor(map, options, out var listed);
            simulation.TakeInSize(map, options);
            Seat(simulation.World, slots, listed);
            if (names != null)
            {
                foreach (var pair in names)
                {
                    simulation.World.Rename(simulation.World.PlayerAt(pair.Key), pair.Value);
                }
            }

            simulation.World.RealSeconds = realSeconds;
            simulation.InstallFrames();
            Runtime.InstallSaveFolder(FolderOf(map));
            simulation.PutFiles(options);
            if (options != null && options.ComponentsBefore != null)
            {
                var before = new List<GameComponent>(options.ComponentsBefore(map));
                before.AddRange(components ?? map.StartComponents);
                components = before;
            }

#if MOONWELL_LUA
            Runtime.Begin(() => Runtime.Install(map, () => { }, components, listed));
#else
            // What the built map's register step does with SaveData.Register; here before the step, which reports a throw and goes on, so that a member's type the build refuses stops the start.
            SaveCodecs.Register(map);
            Runtime.Begin(() => Runtime.Install(map, () =>
            {
                // The map's Main installs the packages first, in the register step: the input world is in place before any OnGameStart.
                simulation.InstallInputFor(map);
                Registry.Register(map);
                Registry.RegisterStandard();
            }, components, listed));
            simulation.ThrowNative();
#endif
            simulation.ThrowErrors();
            return simulation;
        }

        /// <summary>A fresh fake world, made the runtime's, with the play started.</summary>
        private static Simulation Begin(int seed)
        {
            var world = FakeWorld.Install();
            world.StartPlay(seed);
            world.KillsGiveExperience = true;
            world.InstallDamage();
            SimulatedInteractionWorld.Install(world);
            SimulatedPhysicsWorld.Install(world);
            SimulatedAreaWorld.Install(world);
            // The stats package acts on a unit only for a stat the map set, so a map that does not use it sees no change.
            StatsSystem.Install();
            // A test reads LastOrder of a map whose own code never does, which the build's and the registry's listens would miss.
            Runtime.ListenForOrders();
            // An earlier game's input world is let go, so no later game reads one gone by.
            InputSystem.Uninstall();
            // An earlier game's terrain package is let go too, so Terrain.IsInstalled tells of this game's.
            Terrain.Uninstall();
            var simulation = new Simulation(world);
            Sharing.OtherMachine = simulation.ReadOnMachineOf;
            Moonwell.Errors.Reported = simulation.Noted;
            return simulation;
        }

        /// <summary>
        /// Runs the seconds in whole steps. The seconds are rounded to whole milliseconds and added to the time asked for so
        /// far; the steps run are those that time comes to in whole steps, with a half step up. So a run's rounding is never
        /// lost or doubled: 27 calls of <c>Run(0.25f)</c> play as many steps as one <c>Run(6.75f)</c> (338). None for 0 or
        /// less; a run shorter than half a step plays none until the runs before it add up to one. Each step's time is its
        /// number of steps since the start, so a World.Advance between runs, which moves time without the play, is not to be mixed with it.
        /// </summary>
        public void Run(float seconds)
        {
            CheckCurrent();
            var steps = Budget(seconds);
            for (var i = 0; i < steps; i++)
            {
                PlayStep();
            }
        }

        /// <summary>Runs step by step, for at most the seconds as Run counts them, until the check holds: true when it held, before the first step too; false when it never did.</summary>
        public bool RunUntil(Func<bool> check, float seconds)
        {
            CheckCurrent();
            if (Holds(check))
            {
                return true;
            }

            var steps = Budget(seconds);
            for (var i = 0; i < steps; i++)
            {
                PlayStep();
                if (Holds(check))
                {
                    // The time not run is not asked for.
                    askedMilliseconds = World.PlayedSteps * 20;
                    return true;
                }
            }

            return false;
        }

        /// <summary>The milliseconds Run and RunUntil have been asked for since the start, each rounded to whole milliseconds.</summary>
        private int askedMilliseconds;

        /// <summary>Adds the seconds to the time asked for, and gives the steps still to play to reach it: its whole steps with a half step up, less those already played.</summary>
        private int Budget(float seconds)
        {
            if (!(seconds > 0.0f))
            {
                return 0;
            }

            // Past 1,000,000 s the milliseconds would no longer fit an int.
            if (seconds > 1000000.0f)
            {
                seconds = 1000000.0f;
            }

            // Kept under 2,000,000,000 ms (23 days of game time), where an int would wrap.
            var added = (int)(seconds * 1000.0f + 0.5f);
            askedMilliseconds = askedMilliseconds > 1000000000 || added > 1000000000 ? 2000000000 : askedMilliseconds + added;

            var wanted = (askedMilliseconds + 10) / 20;
            var left = wanted - World.PlayedSteps;
            return left < 0 ? 0 : left;
        }

        /// <summary>Throws when a later Simulation.Start has taken the runtime: this simulation's calls would run on the later game and give answers of neither.</summary>
        private void CheckCurrent()
        {
            // Each start, and each fresh world of a case, takes the runtime's state, so a simulation before it can no longer be played.
            if (FakeWorld.Latest != World)
            {
                throw new InvalidOperationException("This simulation was replaced by a later Simulation.Start: the game's state is shared, so only one simulation runs at a time. End the first one (stop using it) before starting a second, and run tests that start simulations one at a time ([assembly: CollectionBehavior(DisableTestParallelization = true)]).");
            }
        }

        /// <summary>Plays one step; on .NET a raw native's failure in it, thrown or reported by a reaction, is thrown again with the native's name and the way round it.</summary>
        private void PlayStep()
        {
#if MOONWELL_LUA
            World.PlayOneStep();
            ThrowErrors();
#else
            try
            {
                World.PlayOneStep();
            }
            catch (BadImageFormatException error) when (RawNatives.NameOf(error) != null)
            {
                throw RawNatives.Explained(RawNatives.NameOf(error)!, string.Empty, error);
            }

            ThrowNative();
            ThrowErrors();
#endif
        }

        /// <summary>Whether a RunUntil's check holds; on .NET a raw native's failure in it is thrown again as PlayStep throws one.</summary>
        private static bool Holds(Func<bool> check)
        {
#if MOONWELL_LUA
            return check();
#else
            try
            {
                return check();
            }
            catch (BadImageFormatException error) when (RawNatives.NameOf(error) != null)
            {
                throw RawNatives.Explained(RawNatives.NameOf(error)!, string.Empty, error);
            }
#endif
        }

        /// <summary>Keeps each error the runtime reports, which it shows and goes on from; on .NET the first raw native's failure too, for the next ThrowNative.</summary>
        private void Noted(string label, Exception error, bool isRefusal)
        {
            Errors.Add(new SimulatedError(label, error, WhereOf(error), isRefusal, World.Time));
#if !MOONWELL_LUA
            if (unregisteredCast == null && error is MoonwellException && (label.EndsWith(".CastAt", StringComparison.Ordinal) || label.EndsWith(".CastOn", StringComparison.Ordinal)))
            {
                var registered = error.Message.StartsWith("no dummy type is registered", StringComparison.Ordinal) || error.Message.StartsWith("no order is known for", StringComparison.Ordinal);
                if (registered)
                {
                    unregisteredCast = label + " cast nothing: " + error.Message + ". A simulation registers the casting dummy's type and each spell's order from the map's last moonwell build, which writes them into the map's assembly (build/generated/SimulatedStart.g.cs): this map's assembly has none, so build the map with moonwell build, then compile the tests again. The spell still needs an effect, given with sim.World.Dummies.Spell(...).";
                }
            }

            if (nativeFailure != null)
            {
                return;
            }

            var name = RawNatives.NameOf(error);
            if (name != null)
            {
                nativeFailure = error;
                nativeName = name;
                nativeWhere = label;
            }
#endif
        }

        /// <summary>Where an error came from: in Lua what its traceback recorded, on .NET the methods running when it was reported, innermost first, those of the runtime's error reporting left out.</summary>
        private static string WhereOf(Exception error)
        {
#if MOONWELL_LUA
            return Moonwell.Errors.Where(error);
#else
            var frames = new System.Diagnostics.StackTrace(2, false).GetFrames();
            var text = new StringBuilder();
            for (var i = 0; i < frames.Length && i < 12; i++)
            {
                var method = frames[i].GetMethod();
                var type = method?.DeclaringType;
                if (method == null || type == null || type == typeof(Moonwell.Errors) || type == typeof(Dev) || type == typeof(Simulation))
                {
                    continue;
                }

                text.Append(text.Length == 0 ? string.Empty : "\n").Append(type.Name).Append('.').Append(method.Name);
            }

            return text.ToString();
#endif
        }

        /// <summary>After a call that may have run the map's code: throws a raw native's failure and, when the options asked, the errors it reported.</summary>
        private void Settle()
        {
#if !MOONWELL_LUA
            ThrowNative();
#endif
            ThrowErrors();
        }

        /// <summary>Throws the errors reported since the last throw, with every line, when the options asked for a test to fail at once.</summary>
        private void ThrowErrors()
        {
            if (!failOnError || Errors.Count <= Errors.Thrown)
            {
                return;
            }

            var from = Errors.Thrown;
            Errors.Thrown = Errors.Count;
            throw new ExpectationFailed(Errors.Describe(from) + "\nStartOptions.FailOnError makes a test fail at the first report; sim.Errors keeps them without it.");
        }

#if !MOONWELL_LUA

        /// <summary>Throws the raw native's failure kept since the last, with the native's name, the reaction it failed in and the way round it; first a cast that found no dummy type or order registered, and what to register.</summary>
        private void ThrowNative()
        {
            if (unregisteredCast != null)
            {
                var message = unregisteredCast;
                unregisteredCast = null;
                throw new InvalidOperationException(message);
            }

            if (nativeFailure == null)
            {
                return;
            }

            var error = nativeFailure;
            nativeFailure = null;
            throw RawNatives.Explained(nativeName, nativeWhere, error);
        }
#endif

        /// <summary>Gives a unit type its numbers, for the units of the type made from now on; on .NET they replace what its object data gives. A unit takes its range, cooldown, damage, dice and acquisition range when it is made, though a swing adds the unit's green damage bonus and divides the cooldown by 1 + its attack speed bonus as they are then; its move speed and armor are read as they are at each step.</summary>
        public void SetNumbers(int typeId, UnitNumbers numbers)
        {
            CheckCurrent();
            World.SetNumbers(typeId, numbers);
        }

        /// <summary>Gives a unit type what it costs, how long it takes and what a building of it trains, researches and upgrades to (since 0.62.0), for <c>sim.World.RunProduction</c>; on .NET they replace what its object data gives, in Lua they are all there is.</summary>
        public void SetProduction(int typeId, ProductionNumbers numbers)
        {
            CheckCurrent();
            World.SetProduction(typeId, numbers);
        }

        /// <summary>Gives an upgrade the cost, time and requirements of each of its levels (since 0.62.0), for <c>sim.World.RunProduction</c>; on .NET they replace what its object data gives, in Lua they are all there is.</summary>
        public void SetUpgrade(int upgradeId, UpgradeNumbers numbers)
        {
            CheckCurrent();
            World.SetUpgrade(upgradeId, numbers);
        }

        /// <summary>How many orders the unit was given, a repeat included and an order the fake does not know left out; 0 for a unit not played.</summary>
        public int OrdersOf(Unit unit)
        {
            CheckCurrent();
            var unitPlay = World.PlayedOf(unit.Handle);
            return unitPlay == null ? 0 : unitPlay.Orders;
        }

        /// <summary>The seconds the unit stood at its orders before carrying them out; 0 for a unit not played.</summary>
        public float StoodOf(Unit unit)
        {
            CheckCurrent();
            var unitPlay = World.PlayedOf(unit.Handle);
            return unitPlay == null ? 0.0f : unitPlay.Stood / 50.0f;
        }

        /// <summary>How many units the player owns that the fake made, alive and not removed, whether played or not; Moonwell's dummies and helper units are left out.</summary>
        public int Alive(Player player)
        {
            CheckCurrent();
            return World.AliveOf(player.Slot);
        }

        /// <summary>Sets up the map's slots as the game does from its war3map.w3i: each playing, with its controller and race, on its team, numbered in the order the slots first name them, and allied to the others on it as the built map's config makes them: each gives each other what its team gives (Allied, plus shared vision and shared control when the team has them).</summary>
        private static void Seat(FakeWorld world, List<Slot> slots, List<Slot> listed)
        {
            // The slots the map does not list, as the game has them: 0 to 23 empty with no controller, 24 to 27 playing as the creeps (game-facts, probe `players`).
            for (var unlisted = 0; unlisted < Player.MaxSlots; unlisted++)
            {
                if (unlisted >= Player.PlayableSlots)
                {
                    world.SetSlot(unlisted, SlotState.Playing, Controller.Creep);
                }
                else
                {
                    world.SetSlot(unlisted, SlotState.Empty, Controller.None);
                }
            }

            if (slots.Count == 0)
            {
                world.SetSlot(0, SlotState.Playing, Controller.User);
                return;
            }

            var teams = new List<Team>();
            for (var i = 0; i < slots.Count; i++)
            {
                var slot = slots[i];
                // A neutral player's slot reads Empty with its controller, as a game started on its own has it (seen 12-15); a test sets its state itself.
                world.SetSlot(slot.Number, slot.Controller == Controller.None || slot.Controller == Controller.Neutral ? SlotState.Empty : SlotState.Playing, slot.Controller);
                if (slot.Start.HasValue)
                {
                    world.SetStart(slot.Number, slot.Start.Value.X, slot.Start.Value.Y);
                }

                // Only a computer's slot reads its war3map.w3i name in the game; a person's is their own (game-facts, probe `lobby`).
                if (slot.Controller == Controller.Computer && slot.Name.Length > 0)
                {
                    world.Rename(world.PlayerAt(slot.Number), slot.Name);
                }

                if (slot.Race.HasValue)
                {
                    world.SetRace(slot.Number, slot.Race.Value);
                }

                if (!teams.Contains(slot.Team))
                {
                    teams.Add(slot.Team);
                }

                world.MoveToTeam(world.PlayerAt(slot.Number), teams.IndexOf(slot.Team));
                if (slot.Team.AlliedVictory)
                {
                    ((Moonwell.Hosting.IWorld)world).SetState(world.PlayerAt(slot.Number), Moonwell.Hosting.PlayerState.AlliedVictory, 1);
                }

                for (var j = 0; j < i; j++)
                {
                    var other = slots[j];
                    if (other.Team == slot.Team && other.Number != slot.Number)
                    {
                        world.SetAllianceOf(world.PlayerAt(slot.Number), world.PlayerAt(other.Number), (int)slot.Team.Gives);
                        world.SetAllianceOf(world.PlayerAt(other.Number), world.PlayerAt(slot.Number), (int)slot.Team.Gives);
                    }
                }
            }

            // A person the test left out (People) keeps the slot's controller and reads Empty, in neither Playing nor Users (seen 12-15).
            for (var i = 0; i < listed.Count; i++)
            {
                if (!slots.Contains(listed[i]))
                {
                    world.SetSlot(listed[i].Number, SlotState.Empty, listed[i].Controller);
                }
            }
        }

        /// <summary>The map's save folder as the build picks it (FileStore.FolderOf): its SaveFolder, else its name, else its project's, in letters and digits only, and hyphens and underscores in a SaveFolder the map sets; "Map" with none. In Lua the project's name is not known.</summary>
        private static string FolderOf(Map map)
        {
#if MOONWELL_LUA
            var names = new[] { map.SaveFolder, map.Name };
#else
            var names = new[] { map.SaveFolder, map.Name, map.GetType().Assembly.GetName().Name ?? "" };
#endif
            for (var i = 0; i < names.Length; i++)
            {
                var folder = new StringBuilder();
                for (var j = 0; j < names[i].Length; j++)
                {
                    var c = names[i][j];
                    if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || (i == 0 && (c == '-' || c == '_')))
                    {
                        folder.Append(c);
                    }
                }

                if (folder.Length > 0)
                {
                    return folder.ToString();
                }
            }

            return "Map";
        }

        /// <summary>The steps of a time, as the brains count a ThinkEvery: rounded to whole milliseconds, then to whole steps with a half step up, and at least 1; 0 for none.</summary>
        internal static int StepsOf(float seconds)
        {
            if (!(seconds > 0.0f))
            {
                return 0;
            }

            // Past 1,000,000 s the milliseconds would no longer fit an int.
            if (seconds > 1000000.0f)
            {
                seconds = 1000000.0f;
            }

            var milliseconds = (int)(seconds * 1000.0f + 0.5f);
            var steps = (milliseconds + 10) / 20;
            return steps < 1 ? 1 : steps;
        }
    }
}
