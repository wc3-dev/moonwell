using Xunit.Abstractions;

namespace Moonwell.Analyzers.Tests;

/// <summary>The check of Moonwell's own code: what a map may call inside Local.For, and branches on a value of one machine.</summary>
public class OwnCodeTests(ITestOutputHelper output)
{
    /// <summary>
    /// The reports left open, each by a piece of its text and why: a report holding one is expected, and each must still
    /// be reported, so one fixed comes off here.
    /// </summary>
    private static readonly Dictionary<string, string> Left = new()
    {
        ["StatFormula.Read > read"] = "a stat's formula is the map's own delegate, run by Unit.Get and Player.Get inside Local.For, and neither "
            + "check reads it as code of one machine",
        ["ObjectTypes.DefaultOf > ObjectTypes.DefaultUnit > maker"] = "the default object of a unit class is made by the map's constructor, "
            + "which Unit.Default runs inside Local.For on its first read there, and neither check reads it as code of one machine",
        ["ObjectTypes.DefaultOf > ObjectTypes.DefaultItem > maker"] = "as for a unit class's default object, for an item class's",
        ["Scope.Adopt > Scoped.End > Scoped.OnEnd"] = "a frame's or Kit window's constructor adds its own new frames; the check follows "
            + "the End that Adopt gives a child of a scope already ended, which a new frame never is, and then every override of OnEnd",
        ["SlotGrid.Fit > Frame.Add"] = "SlotGrid's Count and indexer getters are [LocalSafe] and call Fit, which adds or ends slot frames when "
            + "their number is off; Columns and Rows Fit at once, so it should add none there, but nothing stops a first read inside Local.For",
        ["Stat.Register > Stat.made"] = "a stat made first inside Local.For (a ready-made one at its first use there) is registered on that "
            + "machine first, and Stat.Named finds it there and not on the others until they make it",
        ["IconSlot() > IconSlot > Frame.Draggable"] = "an IconSlot's constructor sets Draggable, whose first set listens for every player's "
            + "mouse releases and Esc (Drags.Listen) on the machine that runs it; the catcher frame on the path is made only once the "
            + "frame is, which the check cannot tell",
    };

    [Fact]
    public void moonwells_own_code_keeps_the_machines_in_step()
    {
        var report = OwnCode.CheckSource();

        var read = $"checked {report.Members} members a map may call in a block, {report.Constructors} constructors, {report.Statics} static parts "
            + $"in {report.MembersSeconds:0.0} s, and {report.Branches} branches on a value of one machine in {report.BranchesSeconds:0.0} s; "
            + $"{report.Accepted.Count} taken on [InStep]'s reason";
        output.WriteLine(read);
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
