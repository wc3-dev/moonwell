using Moonwell.Hosting;
using Moonwell.Testing;

namespace Moonwell.Tests;

/// <summary>
/// Runs every case as two machines, one after the other: first as written, then as the machine of the next player
/// (FakeWorld.MachineShift). The calls that change the game (GameChanging) must be the same on both, in the same order
/// and with the same values, or the two would fall out of step in a real game. So must the timers each starts
/// (Scheduler.Started): a start asks the world for a wake only when the timer is the next due, so most make no world
/// call. The second machine's own checks are
/// kept, not thrown (Expect.Kept): a case checks what the player at its own machine sees.
///
/// The package worlds (frames, input, terrain and the rest) are recorded with IWorld, in one list: each package's Install
/// passes the world it is given through Worlds.Around. It is not a network: the second machine gets no shared message
/// from the first.
/// </summary>
public class TwinTests
{
    /// <summary>The reviewed list of cases whose two machines differ, each with why. A case here must still differ.</summary>
    private static readonly Dictionary<string, string> Differing = new()
    {
        // On purpose: an effect shown to one player is made on every machine, so the handle is the same, with no model at the others.
        ["effects.shown-to"] = "MakeEffect gets the model at the player's machine and an empty one at the others",
        ["effects.shown-to-other"] = "MakeEffect and MakeEffectOn get the model at the player's machine and an empty one at the others",

        // On purpose: the case sets Draggable inside Local.For to check where the triggers land, so only that machine has a draggable frame to listen for.
        ["frames.drag-listen-where-made"] = "Draggable is set inside Local.For, so the frame is draggable at the player's machine only and the listens come at different calls",

        // Not a network: what the first person's machine reads and shares never reaches the second machine here.
        ["sounds.music-play-once"] = "a music file's length is read at the first person's machine and shared; with no message from it, the second machine's playlist clock never starts",
        ["sounds.music-playlist-loops"] = "a music file's length is read at the first person's machine and shared; with no message from it, the second machine never starts the timer of the playlist's next file",
        ["sounds.music-missing-file"] = "the same: the first machine's timer for the next file, after the missing one, starts on the shared length",
        ["sounds.music-replaced-and-stopped"] = "the same: each music's timer starts on the length the first machine shares",
        ["sounds.music-label"] = "the same, for the file played once over the label: its length is read at the first person's machine and shared, so the second machine's clock never starts",
        ["sounds.music-shuffle-heard-by"] = "the same: each shuffled file's timer starts on the length the first machine shares",
        ["transmissions.voice"] = "the voice's length is read at the first person's machine and shared; with no message from it, the line never starts at the second machine, and the case stops at a sound never made",

        // On purpose: a change inside Local.For, for its report in a development build (Local.Changed).
        ["local.guard.timer-start"] = "a timer is started inside Local.For, so only player 0's machine asks the world for a wake",
        ["local.guard.event-listen"] = "an event is first listened for inside Local.For, so only player 0's machine registers it",
        ["local.guard.nested-block"] = "timers are started inside Local.For, so only player 0's machine has them",
        ["local.guard.first-use-listens"] = "a load is first listened for inside Local.For, so only player 0's machine registers it",

        // Not a network: a selection made by Player.One reaches the selection events at player 0's machine only, and the second machine gets none of what the first does.
        ["simulation.select-raises-reactions"] = "Player.One's selection is made at the first machine, whose events the second machine never gets",

        // The case's own code cannot go on at the second machine, so its later calls are missing there.
        ["interactions.find.local-untracked"] = "the case reads a list its Local.For never filled at the second machine, and stops before the synced Find that starts the tracking",
        ["save.load-edited"] = "the case edits the file its save wrote, which only the saving player's machine writes, and stops at the second machine, where there is none",

        // On purpose: a load's look reads each machine's own ground; the rest of the two runs is checked the same by A_loads_look_differs_only_by_its_reads.
        ["terrain.change.load-reads-differ-by-machine"] = "the second machine's load dropped the raises, so its look reads other ground (LocationZ) there",
    };

    public static IEnumerable<object[]> Names() => CaseTests.Names();

    [Theory]
    [MemberData(nameof(Names))]
    public void Same_on_both_machines(string name)
    {
        var difference = Difference(Cases.All().Single(c => c.Name == name));
        if (Differing.ContainsKey(name))
        {
            Assert.True(difference != null, "the two machines now make the same calls: take " + name + " off TwinTests.Differing");
        }
        else
        {
            Assert.True(difference == null, difference + Environment.NewLine + "If they differ on purpose, add " + name + " to TwinTests.Differing with why.");
        }
    }

    [Fact]
    public void A_change_inside_Local_For_is_found()
    {
        var difference = Difference(new Case { Run = world => Local.For(Player.Get(0), () => Player.Get(0).Gold = 5) });
        Assert.Contains("SetState(slot 0, Gold, 5)", difference);
    }

    [Fact]
    public void A_package_worlds_change_inside_Local_For_is_found()
    {
        var difference = Difference(new Case
        {
            Run = world =>
            {
                AreaSystem.Install(new FakeAreaWorld(), [], []);
                Local.For(Player.Get(0), () => AreaSystem.World.NewRegion());
            },
        });
        Assert.Contains("IAreaWorld.NewRegion() -> region 1", difference);
    }

    [Fact]
    public void A_loads_look_differs_only_by_its_reads()
    {
        // Two machines whose loads left different ground: the reads differ, and nothing else may, timers included.
        var testCase = Cases.All().Single(c => c.Name == "terrain.change.load-reads-differ-by-machine");
        var first = Calls(testCase, 0).Where(call => !call.StartsWith("ITerrainWorld.LocationZ(", StringComparison.Ordinal)).ToList();
        var second = Calls(testCase, 1).Where(call => !call.StartsWith("ITerrainWorld.LocationZ(", StringComparison.Ordinal)).ToList();
        Assert.Equal(first, second);
        Assert.Contains(first, call => call.StartsWith("StartTimer(", StringComparison.Ordinal));
    }
    [Fact]
    public void A_check_of_what_one_player_sees_is_no_difference()
    {
        Assert.Null(Difference(new Case
        {
            Run = world =>
            {
                Expect.True(Runtime.World.IsLocal(Player.Get(0).Handle), "at player 0's machine");
                Player.Get(0).Gold = 5;
            },
        }));
    }

    [Fact]
    public void The_reviewed_lists_name_what_exists()
    {
        var cases = Cases.All().Select(c => c.Name).ToHashSet();
        Assert.DoesNotContain(Differing.Keys, name => !cases.Contains(name));

        // A member no longer marked needs no entry, and one that never was has a wrong name.
        var marked = GameChanging.OneMachineMembers.Keys.Select(GameChanging.Name).ToHashSet();
        Assert.DoesNotContain(GameChanging.OneMachine.Keys, name => !marked.Contains(name));
    }

    [Fact]
    public void The_marks_follow_the_natives_tags()
    {
        var marked = GameChanging.Members.Keys.Select(member => member.Name).ToHashSet();
        Assert.Contains(nameof(IWorld.SetLife), marked);
        Assert.Contains(nameof(IWorld.SpawnUnit), marked);
        Assert.Contains(nameof(IWorld.WakeIn), marked);
        Assert.DoesNotContain(nameof(IWorld.LifeOf), marked);
        Assert.DoesNotContain(nameof(IWorld.IsLocal), marked);
        Assert.DoesNotContain(nameof(IWorld.PrintTo), marked);
    }

    [Fact]
    public void Every_world_is_recorded()
    {
        // Every world interface of the runtime and the packages, so one added since is recorded too, or fails here.
        var found = typeof(TwinTests).Assembly.GetReferencedAssemblies()
            .Concat(typeof(Cases).Assembly.GetReferencedAssemblies())
            .Where(name => name.Name!.StartsWith("Moonwell", StringComparison.Ordinal))
            .Select(System.Reflection.Assembly.Load)
            .Distinct()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsInterface && type.Namespace == "Moonwell.Hosting" && type.Name.StartsWith('I') && type.Name.EndsWith("World", StringComparison.Ordinal))
            .ToHashSet();
        Assert.Empty(found.Except(GameChanging.AllWorlds).Select(type => type.Name + ": add it to GameChanging.AllWorlds"));
        Assert.All(GameChanging.AllWorlds, world => Assert.NotNull(GameChanging.NativeOf(world)));
    }

    /// <summary>
    /// The reviewed list of world interfaces that have no class in Moonwell.Simulation, each with why. Their cases run on the
    /// scripted fake of tests/Moonwell.Testing only.
    /// </summary>
    private static readonly Dictionary<string, string> WithoutSimulatedSide = new()
    {
        ["IInputWorld"] = "not simulated: its cases use FakeInputWorld in tests/Moonwell.Testing",
        ["IKeyWorld"] = "not simulated: its cases use FakeKeyWorld in tests/Moonwell.Testing",
#if DEBUG
        ["IDebugWorld"] = "not simulated: it is in a development build only, and its cases use FakeDebugWorld in tests/Moonwell.Testing",
#endif
    };

    [Fact]
    public void Every_world_has_a_simulated_side_or_a_reason()
    {
        var worlds = typeof(TwinTests).Assembly.GetReferencedAssemblies()
            .Concat(typeof(Cases).Assembly.GetReferencedAssemblies())
            .Where(name => name.Name!.StartsWith("Moonwell", StringComparison.Ordinal))
            .Select(System.Reflection.Assembly.Load)
            .Distinct()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => type.IsInterface && type.Namespace == "Moonwell.Hosting" && type.Name.StartsWith('I') && type.Name.EndsWith("World", StringComparison.Ordinal))
            .ToList();
        var simulation = typeof(FakeWorld).Assembly.GetTypes().Where(type => type.IsClass && !type.IsAbstract).ToList();
        bool Simulated(Type world) => simulation.Any(type => world.IsAssignableFrom(type));

        Assert.Empty(worlds
            .Where(world => !Simulated(world) && !WithoutSimulatedSide.ContainsKey(world.Name))
            .Select(world => world.Name + ": no class in Moonwell.Simulation implements it; add a simulated world there (see SimulatedAreaWorld), or add it to TwinTests.WithoutSimulatedSide with the reason it has none"));
        Assert.Empty(WithoutSimulatedSide.Keys
            .Where(name => worlds.All(world => world.Name != name) || worlds.Where(world => world.Name == name).Any(Simulated))
            .Select(name => name + ": on TwinTests.WithoutSimulatedSide, but it is no world interface or has a simulated class now; take it off the list"));
    }

    /// <summary>Where the two machines' calls part, with the calls around it; null when they are the same.</summary>
    private static string? Difference(Case testCase)
    {
        var first = Calls(testCase, 0);
        var second = Calls(testCase, 1);
        var at = 0;
        while (at < first.Count && at < second.Count && first[at] == second[at])
        {
            at++;
        }

        if (at == first.Count && at == second.Count)
        {
            return null;
        }

        var lines = new List<string> { "The two machines part at call " + (at + 1) + ":" };
        for (var i = Math.Max(0, at - 3); i < at; i++)
        {
            lines.Add("  both:   " + first[i]);
        }

        for (var i = at; i < at + 4; i++)
        {
            lines.Add("  first:  " + (i < first.Count ? first[i] : "(no more calls)"));
            lines.Add("  second: " + (i < second.Count ? second[i] : "(no more calls)"));
        }

        return string.Join(Environment.NewLine, lines);
    }

    /// <summary>The game-changing calls of one run of a case, as the first machine or the second.</summary>
    private static List<string> Calls(Case testCase, int machine)
    {
        var calls = new List<string>();
        var recording = new Recording(calls);
        FakeWorld.MachineShift = machine;
        FakeWorld.Around = recording.Around;
        Worlds.Around = recording.Wrap;
        Scheduler.Started = timer => calls.Add("StartTimer(" + recording.Show(timer.due - timer.start) + ", " + (timer.IsPeriodic ? "repeating" : "once") + ")");
        Expect.Kept = machine == 0 ? null : new List<string>();
        try
        {
            testCase.Run(FakeWorld.Install());
        }
        catch (Exception) when (machine != 0)
        {
            // The case's own code could not go on at the second machine, as after a list a Local.For never filled: its calls so far are compared.
        }
        finally
        {
            FakeWorld.MachineShift = 0;
            FakeWorld.Around = null;
            Worlds.Around = null;
            Scheduler.Started = null;
            Expect.Kept = null;
        }

        return calls;
    }
}
