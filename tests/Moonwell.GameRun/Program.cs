using System.Globalization;
using System.Text;
using Moonwell.GameRun;

// moonwell-gamerun <map.w3x> --file <run file> [options]: plays the map in the game with nobody at the keyboard, prints the
// run's lines and then one verdict line, and exits 0 when it passed, 1 when it failed, 2 for arguments it does not
// understand, 3 when it could not play (no game, no map, another game that runs) and 130 when Ctrl+C cut it off.
Console.OutputEncoding = new UTF8Encoding(false);
const string Usage = """
    usage: Moonwell.GameRun <map.w3x> --file <run file> [--over <line>] [--loading <line>] [--fail <start>]... [--expect <start>]...
                            [--limit <s>] [--load-limit <s>] [--stall <s>] [--focus-stall <s>]
                            [--wait-free <s>] [--hidden] [--hd <0|2>] [--window <width>x<height>] [--game <exe>] [--docs <folder>]
                            [--kept-in <folder>] [--lock <file>] [--put-back-wait <s>] [--capture <start>]...
                            [--capture-by <window|key>] [--capture-wait <s>] [--allow-blank-captures]
      --file        the run's Preload file, relative to Documents\Warcraft III\CustomMapData; GameRun reads only
                    lines framed via Preload("\")\n" + line + "\n//") and ignores plain Preload(line) calls
      --over        the line that ends the run (default "-- run over")
      --loading     a line the map may write while it loads (default "-- loading"); space is posted while it is the last
      --fail        a start of a line that fails the run; repeatable (default ERROR and FAIL)
      --expect      a start of a line the run must write; repeatable. The run fails if no line starts with it, so a
                    scenario whose lines show a failure only in numbers can be judged. A scenario can fail itself
                    by writing a line that starts with one of the --fail starts
      --limit       seconds the whole run may take (default 300)
      --load-limit  seconds the file may take to come (default 120)
      --stall       seconds the file may stay the same before the game is resumed once (default 60)
      --focus-stall seconds the file may stay the same, when shorter than --stall, if it last changed at most 2 s after
                    the game was seen to start and the game had lost the focus before that and not got it back
                    (default 10; 0 uses --stall). Give a map that writes nothing from its start a longer one, or 0
      --wait-free   seconds to wait for another Warcraft III, or another run of this runner, to end first (default 0:
                    give up at once, as a run that waits takes over the screen the moment a person quits their game)
      --hidden      play on a hidden desktop of the runner's own: the game neither shows on the screen nor takes or
                    loses the focus there. A crash dialog there can't be seen or answered: the run fails with the crash
      --hd          start the game in a graphics mode: 0 is classic, 2 is Reforged, which reads the Definitive Edition art (the game's -hd)
      --window      the game's window client size, as 1280x720: what BlzGetLocalClientWidth and BlzGetLocalClientHeight report. It
                    is set as soon as the window exists and held: set again if the game changes it (said, and counted). A size the
                    system or the game refuses (larger than the screen, say) is reported with the size the window kept, and
                    the run goes on. The line "window:" before the verdict says the size asked for, set and read back at the end
      --kept-in     where the copy of the settings file is kept (default %LOCALAPPDATA%\Moonwell\runs)
      --lock        the lock file held while the settings file may change, the same for every project's runs so that two
                    runners never change the file at once (default %LOCALAPPDATA%\Moonwell\War3Preferences.lock). A run
                    waits for it as long as --wait-free says. Another program takes part by opening that file with no sharing
      --put-back-wait  seconds to wait for a Warcraft III or its crash dialog to close before the settings file is put back,
                    at the run's end and for a copy an earlier run left (default 60). When it runs out the copy is kept and
                    the message names the command that puts it back: --put-back
      --put-back    put back the kept copy of the settings file without starting a game, and end: it takes the lock, waits
                    --put-back-wait seconds for the game to close, writes the file and says what it did. It writes only if
                    the file differs from the copy in the lines a game changes (hd, windowmode, windowwidth, windowheight,
                    windowx, windowy, gamespeed), never over what you edited. Needs no map or --file; takes --kept-in, --lock and --docs.
                    Exits 0 when the file is put back or no copy is kept, 1 when it was not put back, 3 when the lock is held
      --capture     a start of a line the map writes: when the run's file gets a line that starts with it, a picture is saved
                    beside the run's file, named after it and the start (run.txt and "shot a" give run.shot_a.png, or the
                    game's own extension); repeatable, one picture for each. Each is said before the verdict ("capture:"
                    lines) with its size in bytes and pixels, and when it is black inside the window's client area or the
                    same as an earlier one. When none of the pictures shows anything the run says so plainly and FAILS
      --capture-by  how the picture is taken. key: the game's own screenshot key (Print Screen) is posted to the game's window
                    only, never pressed on your desktop, and the file the game writes to Documents\Warcraft III\ScreenShots
                    (png, jpg or tga, whatever it makes) is moved beside the run's file; files that were there stay, and a
                    ScreenShots folder the game made for the run is removed again once it is empty. window: a picture of the
                    game's window (PrintWindow), which on a hidden desktop is black inside its frame (game facts). Default:
                    key with --hidden, window without
      --capture-wait seconds to wait for the game's screenshot file after its key, for each picture (default 10)
      --allow-blank-captures  do not fail a run whose pictures show nothing (none saved, all black inside the window, or all one
                    picture); it is still said

    Usage of --put-back alone: Moonwell.GameRun --put-back [--put-back-wait <s>] [--kept-in <folder>] [--lock <file>] [--docs <folder>]

    The game saves --hd, --hidden's windowmode=0 and --window's size (windowwidth, windowheight, windowx, windowy) and gamespeed to Documents\Warcraft III\War3Preferences.txt, which is your own setting.
    A run with either keeps an exact byte copy of that file first, in %LOCALAPPDATA%\Moonwell\runs, and puts it back once the
    game has closed, however the run ends: it fails, times out, crashes, is cut off by Ctrl+C or the console's closing. If the
    runner itself is killed, the next run puts the copy back first and says so, unless you changed the file in between (in more
    than the lines of those settings): then the file is left as you have it, the copy is moved aside to a dated name beside it
    and the lines that differ are said. The file is never written while a Warcraft III
    or its crash dialog is open: the runner waits up to --put-back-wait seconds (60) for them to go, and if they do not, it leaves the copy
    where it is, fails, and says where the copy is and the command that puts it back (--put-back). What the game changed in the file (hd=0 -> hd=2) is
    printed before the verdict, as "preferences:" lines. A file that did not exist is left as the game made it, and that is said.
    """;

string? map = null;
string? file = null;
var rules = new RunRules { Stall = TimeSpan.FromSeconds(60) };
var fail = new List<string>();
var expect = new List<string>();
var program = GameRunOptions.DefaultProgram;
string? docs = null;
string? keptIn = null;
string? lockFile = null;
var capture = new List<string>();
var captureBy = CaptureMethod.Auto;
var captureWait = TimeSpan.FromSeconds(10);
var allowBlank = false;
var waitFree = TimeSpan.Zero;
var putBackWait = TimeSpan.FromSeconds(60);
var putBack = false;
var hidden = false;
int? hd = null;
WindowSize? window = null;
for (var i = 0; i < args.Length; i++)
{
    var argument = args[i];
    string Value() => i + 1 < args.Length ? args[++i] : throw new ArgumentException(argument + " needs a value");
    TimeSpan SecondsValue(bool orNone = false) => double.TryParse(Value(), NumberStyles.Float, CultureInfo.InvariantCulture, out var s) && (s > 0 || (orNone && s == 0))
        ? TimeSpan.FromSeconds(s)
        : throw new ArgumentException(argument + " needs a number of seconds");
    try
    {
        switch (argument)
        {
            case "--file": file = Value(); break;
            case "--over": rules = rules with { OverLine = Value() }; break;
            case "--loading": rules = rules with { LoadingLine = Value() }; break;
            case "--fail": fail.Add(Value()); break;
            case "--expect": expect.Add(Value()); break;
            case "--limit": rules = rules with { Limit = SecondsValue() }; break;
            case "--load-limit": rules = rules with { LoadLimit = SecondsValue() }; break;
            case "--stall": rules = rules with { Stall = SecondsValue() }; break;
            case "--focus-stall": rules = rules with { FocusStall = SecondsValue(orNone: true) }; break;
            case "--wait-free": waitFree = SecondsValue(orNone: true); break;
            case "--put-back-wait": putBackWait = SecondsValue(orNone: true); break;
            case "--put-back": putBack = true; break;
            case "--hidden": hidden = true; break;
            case "--hd": hd = Value() switch { "0" => 0, "2" => 2, _ => throw new ArgumentException("--hd needs 0 (classic) or 2 (Reforged)") }; break;
            case "--window": window = WindowSize.Parse(Value()); break;
            case "--game": program = Value(); break;
            case "--docs": docs = Value(); break;
            case "--kept-in": keptIn = Value(); break;
            case "--lock": lockFile = Value(); break;
            case "--capture": capture.Add(Value()); break;
            case "--capture-by": captureBy = Value() switch { "key" => CaptureMethod.Key, "window" => CaptureMethod.Window, _ => throw new ArgumentException("--capture-by needs key or window") }; break;
            case "--capture-wait": captureWait = SecondsValue(); break;
            case "--allow-blank-captures": allowBlank = true; break;
            default:
                if (argument.StartsWith("--", StringComparison.Ordinal) || map != null)
                {
                    throw new ArgumentException("unexpected " + argument);
                }

                map = argument;
                break;
        }
    }
    catch (ArgumentException problem)
    {
        Console.Error.WriteLine(problem.Message);
        Console.Error.WriteLine(Usage);
        return 2;
    }
}

if (putBack)
{
    var putting = new GameRunOptions
    {
        Map = "",
        File = "",
        Program = program,
        PutBackWithin = putBackWait,
        StandInGame = Environment.GetEnvironmentVariable("MOONWELL_GAMERUN_STAND_IN") == "1",
        Progress = line => Console.Error.WriteLine("gamerun: " + line),
    };
    if (docs != null)
    {
        putting = putting with { Documents = docs };
    }

    if (keptIn != null)
    {
        putting = putting with { PreferencesKeptIn = keptIn };
    }

    if (lockFile != null)
    {
        putting = putting with { PreferencesLockFile = lockFile };
    }

    try
    {
        var report = GameRunner.PutBack(putting);
        if (report == null)
        {
            Console.WriteLine("preferences: no copy of the settings file is kept: nothing to put back");
            return 0;
        }

        foreach (var line in report.Lines)
        {
            Console.WriteLine("preferences: " + line);
        }

        return report.Ok ? 0 : 1;
    }
    catch (InvalidOperationException problem)
    {
        Console.Error.WriteLine("gamerun: " + problem.Message);
        return 3;
    }
}

if (map == null || file == null)
{
    Console.Error.WriteLine(map == null ? "give the map" : "give the run's file with --file");
    Console.Error.WriteLine(Usage);
    return 2;
}

IReadOnlyList<CaptureStage> stages;
try
{
    stages = CaptureStage.ParseAll(capture);
}
catch (ArgumentException problem)
{
    Console.Error.WriteLine(problem.Message);
    Console.Error.WriteLine(Usage);
    return 2;
}

var options = new GameRunOptions
{
    Map = map,
    File = file,
    Program = program,
    Rules = rules,
    FailWhen = fail.Count > 0 ? fail : new[] { "ERROR", "FAIL" },
    Expect = expect,
    WaitForFree = waitFree,
    WaitForTurn = waitFree,
    Hidden = hidden,
    Hd = hd,
    Window = window,
    PutBackWithin = putBackWait,
    Capture = stages,
    CaptureBy = captureBy,
    CaptureWait = captureWait,
    AllowBlankCaptures = allowBlank,
    StandInGame = Environment.GetEnvironmentVariable("MOONWELL_GAMERUN_STAND_IN") == "1",
    Progress = line => Console.Error.WriteLine("gamerun: " + line),
};
if (docs != null)
{
    options = options with { Documents = docs };
}

if (keptIn != null)
{
    options = options with { PreferencesKeptIn = keptIn };
}

if (lockFile != null)
{
    options = options with { PreferencesLockFile = lockFile };
}

GameRunResult result;
try
{
    result = GameRunner.Run(options);
}
catch (InvalidOperationException problem)
{
    Console.Error.WriteLine("gamerun: " + problem.Message);
    return 3;
}
catch (OperationCanceledException problem)
{
    Console.Error.WriteLine("gamerun: " + problem.Message);
    return 130;
}

foreach (var line in result.Lines)
{
    Console.WriteLine(line);
}

foreach (var note in result.PreferencesNotes)
{
    Console.WriteLine("preferences: " + note);
}

if (result.WindowNote != null)
{
    Console.WriteLine("window: " + result.WindowNote);
}

foreach (var line in result.CaptureLines)
{
    Console.WriteLine("capture: " + line);
}

Console.WriteLine(result.Verdict);
Console.Error.WriteLine("gamerun: " + result.Detail);
return result.Passed ? 0 : 1;
