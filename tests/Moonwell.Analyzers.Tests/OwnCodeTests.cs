using Xunit.Abstractions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The check of Moonwell's own code: what a map may call inside Local.For, and branches on a value of one machine. It
/// compiles every package's source, so `--filter "Checks!=OwnCode"` leaves it out while working on another rule
/// (docs/contributing.md).
/// </summary>
[Trait("Checks", "OwnCode")]
public class OwnCodeTests(ITestOutputHelper output)
{
    /// <summary>
    /// The reports left open, each by a piece of its text and why: a report holding one is expected, and each must still
    /// be reported, so one fixed comes off here.
    /// </summary>
    private static readonly Dictionary<string, string> Left = new()
    {
        ["Frame.Add > Frame.MakeTree > Frame.Make"] = "a frame's or Kit window's constructor adds frames it made to frames it made (a field of the object, "
            + "or the object given to KitTicks.Place), which have no frame in the game yet, so MakeTree does not run there; the check tells an object made "
            + "only when it is this, and cannot tell that the frame's handle is still null. Seen once Scope.Adopt's ending of a child was taken off",
    };

    [Fact]
    public void moonwells_own_code_keeps_the_machines_in_step()
    {
        var report = OwnCode.CheckSource();

        var read = $"checked {report.Members} members a map may call in a block, {report.Constructors} constructors, {report.Statics} static parts "
            + $"in {report.MembersSeconds:0.0} s, and {report.Branches} branches on a value of one machine and {report.Calls} calls given one in {report.BranchesSeconds:0.0} s; "
            + $"{report.Accepted.Count} taken on [InStep]'s reason";
        output.WriteLine(read);
        output.WriteLine(string.Join("\n", report.Faults));
        var open = report.Faults.Where(fault => !Left.Keys.Any(fault.Contains)).ToList();
        Assert.True(open.Count == 0, read + "\n" + open.Count + " places:\n" + string.Join("\n", open));
        var gone = Left.Keys.Where(left => !report.Faults.Any(fault => fault.Contains(left))).ToList();
        Assert.True(gone.Count == 0, "no longer reported, so take them off OwnCodeTests.Left: " + string.Join(", ", gone));
    }

    [Fact]
    public void the_check_reads_every_package_under_src_but_the_tools()
    {
        // What runs on .NET only: the analyzer, the build and its parts, and the fake world of the tests.
        var tools = new[] { "Moonwell.Analyzers", "Moonwell.Build", "Moonwell.BuildTime", "Moonwell.Cli", "Moonwell.GameData", "Moonwell.MapFiles", "Moonwell.Simulation" };
        var projects = Directory.GetDirectories(Path.Combine(OwnCode.Root(), "src")).Select(Path.GetFileName).Where(name => !tools.Contains(name));

        Assert.Equal(projects.OrderBy(name => name, StringComparer.Ordinal), OwnCode.Packages.OrderBy(name => name, StringComparer.Ordinal));
    }

    // The shape of GameUi() before 0.25.0: a [LocalSafe] member whose first call listened for loads through a private
    // helper and the world, so one machine got a trigger the others lacked.
    private const string LazyListen = """
        using System.Collections.Generic;

        namespace Moonwell
        {
            internal sealed class InStepAttribute : System.Attribute
            {
                public InStepAttribute(string why)
                {
                }
            }
        }

        namespace Moonwell.Piece
        {
            internal interface IWorld
            {
                void Listen();
            }

            internal sealed class GameWorld : IWorld
            {
                public void Listen()
                {
                    Natives.CreateTrigger();
                }
            }

            public sealed class Ui
            {
            }

            public static class Frames
            {
                internal static IWorld World = new GameWorld();

                [InStep("holds each player's view, made on the machine that first asks; nothing every machine runs reads it")]
                private static Dictionary<int, Ui> uis = new Dictionary<int, Ui>();

                public static void Install()
                {
                    LISTEN_AT_INSTALL
                }

                [LocalSafe]
                public static Ui GameUi(int slot)
                {
                    if (!uis.TryGetValue(slot, out var ui))
                    {
                        LISTEN_AT_FIRST_USE
                        ui = new Ui();
                        uis[slot] = ui;
                    }

                    return ui;
                }

                private static void ListenForLoads()
                {
                    World.Listen();
                }
            }
        }
        """;

    [Fact]
    public void a_local_safe_member_that_registers_through_a_private_helper_at_its_first_call_is_reported()
    {
        var report = OwnCode.CheckPiece(LazyListen.Replace("LISTEN_AT_INSTALL", string.Empty).Replace("LISTEN_AT_FIRST_USE", "ListenForLoads();"));

        Assert.Equal(new[] { "Piece.cs:45: Frames.GameUi > Frames.ListenForLoads > IWorld.Listen > GameWorld.Listen > CreateTrigger creates a handle" }, report.Faults);
    }

    [Fact]
    public void listening_when_the_package_is_installed_is_not_reported()
    {
        var report = OwnCode.CheckPiece(LazyListen.Replace("LISTEN_AT_INSTALL", "ListenForLoads();").Replace("LISTEN_AT_FIRST_USE", string.Empty));

        Assert.Empty(report.Faults);
    }

    // The shape of FramesSystem.CinematicChanged before 0.25.0: it left early on a machine that showed a letterbox, so a
    // repeating timer started on the other machines only.
    private const string LetterboxBranch = """
        namespace Moonwell.Piece
        {
            public static class Screens
            {
                internal static player? Watcher;

                internal static framehandle? Portrait;

                // As Cinematic.LetterboxHere: what it returns depends on a test of this machine's player, not the value returned.
                private static bool LetterboxHere()
                {
                    if (Watcher != null && Natives.GetLocalPlayer() == Watcher)
                    {
                        return true;
                    }

                    return false;
                }

                internal static void Changed()
                {
                    BRANCH
                    var again = Natives.CreateTimer();
                    Natives.TimerStart(again, 0.03f, true, Restore);
                }

                private static void Restore()
                {
                    Natives.BlzFrameSetVisible(Portrait!, true);
                }
            }
        }
        """;

    [Fact]
    public void leaving_early_on_a_value_of_one_machine_before_a_timer_starts_is_reported()
    {
        var report = OwnCode.CheckPiece(LetterboxBranch.Replace("BRANCH", "if (LetterboxHere()) { return; }"));

        Assert.Equal(new[] { "Piece.cs:22: Screens.Changed branches on LetterboxHere(), read on this machine, and one side: CreateTimer creates a handle" }, report.Faults);
    }

    [Fact]
    public void choosing_on_a_value_of_one_machine_only_what_it_shows_is_not_reported()
    {
        var report = OwnCode.CheckPiece(LetterboxBranch.Replace("BRANCH", "if (!LetterboxHere()) { Restore(); }"));

        Assert.Empty(report.Faults);
    }

    // The shape of the terrain package's load look before 0.25.0 (Changes.Walk): a height read on this machine, rounded by
    // a helper of its own, decided a correction that went through the shared crater pace, so the pace's count, its queue
    // and its timer differed between machines. The fix sends the correction through a member of one machine.
    private const string LoadLook = """
        using System.Collections.Generic;

        namespace Moonwell
        {
            internal sealed class InStepAttribute : System.Attribute
            {
                public InStepAttribute(string why)
                {
                }
            }
        }

        namespace Moonwell.Piece
        {
            public static class Look
            {
                internal static location? Spot;

                private static readonly List<float> waiting = new List<float>();

                private static float allowance;

                private static float Quarter(float amount)
                {
                    return (float)System.Math.Floor(amount * 4f + 0.5f) / 4f;
                }

                private static void Crater(float by)
                {
                    if (allowance >= 1f)
                    {
                        allowance -= 1f;
                        return;
                    }

                    waiting.Add(by);
                }

                [InStep("changes only this machine's own ground")]
                private static void SetRight(float by)
                {
                }

                internal static void Walk()
                {
                    var off = Quarter(1f - Natives.GetLocationZ(Spot!));
                    if (off != 0f)
                    {
                        CORRECT
                    }
                }
            }
        }
        """;

    [Fact]
    public void a_value_of_one_machine_through_a_helper_that_decides_a_shared_pace_is_reported_at_the_branch_and_the_call()
    {
        var report = OwnCode.CheckPiece(LoadLook.Replace("CORRECT", "Crater(off);"));

        Assert.Equal(new[]
        {
            "Piece.cs:47: Look.Walk branches on off, read on this machine, and one side: Look.Crater > Look.allowance is changed",
            "Piece.cs:49: Look.Walk gives off, read on this machine, to Look.Crater > Look.waiting, which is changed",
        }, report.Faults);
    }

    [Fact]
    public void a_correction_through_a_member_of_one_machine_is_not_reported()
    {
        var report = OwnCode.CheckPiece(LoadLook.Replace("CORRECT", "SetRight(off);"));

        Assert.Empty(report.Faults);
    }

    [Fact]
    public void a_loop_run_as_often_as_a_value_of_one_machine_says_is_reported()
    {
        var report = OwnCode.CheckPiece("""
            namespace Moonwell.Piece
            {
                public static class Loops
                {
                    internal static location? Spot;

                    internal static void Make()
                    {
                        for (var i = 0; i < Natives.GetLocationZ(Spot!); i++)
                        {
                            Natives.CreateTimer();
                        }
                    }
                }
            }
            """);

        Assert.Equal(new[] { "Piece.cs:9: Loops.Make branches on Natives.GetLocationZ(Spot!), read on this machine, and one side: CreateTimer creates a handle" }, report.Faults);
    }

    private const string Members = """
        using System.Collections.Generic;

        namespace Moonwell.Piece
        {
            public sealed class Box
            {
                private readonly List<int> items = new List<int>();
                private bool locked;
                private bool draggable;

                public Box()
                {
                    Fill(3);
                }

                private void Fill(int count)
                {
                    for (var i = 0; i < count; i++)
                    {
                        items.Add(i);
                    }
                }

                [LocalSafe]
                public void Lock()
                {
                    locked = true;
                }

                [LocalSafe]
                public bool Draggable
                {
                    get => draggable;
                    set
                    {
                        draggable = value;
                        Natives.CreateTimer();
                    }
                }

                public bool Covered
                {
                    get => locked;
                    [LocalSafe] set => Natives.CreateTimer();
                }
            }
        }
        """;

    [Fact]
    public void a_plain_field_written_by_a_local_safe_member_and_a_setter_its_own_mark_covers_are_reported_and_a_new_objects_own_list_is_not()
    {
        var report = OwnCode.CheckPiece(Members);

        Assert.Equal(new[]
        {
            "Piece.cs:25: Box.Lock > Box.locked is changed",
            "Piece.cs:44: Box.Covered.set > CreateTimer creates a handle",
        }, report.Faults);
    }
}
