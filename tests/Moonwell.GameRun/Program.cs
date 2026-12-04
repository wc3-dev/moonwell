using System.Globalization;
using System.Text;
using Moonwell.GameRun;

// moonwell-gamerun <map.w3x> --file <run file> [options]: plays the map in the game with nobody at the keyboard, prints the
// run's lines and then one verdict line, and exits 0 when it passed, 1 when it failed, 2 for arguments it does not
// understand and 3 when it could not play (no game, no map, another game that runs).
Console.OutputEncoding = new UTF8Encoding(false);
const string Usage = """
    usage: Moonwell.GameRun <map.w3x> --file <run file> [--over <line>] [--loading <line>] [--fail <start>]... [--expect <start>]...
                            [--limit <s>] [--load-limit <s>] [--stall <s>] [--focus-stall <s>]
                            [--wait-free <s>] [--hidden] [--game <exe>] [--docs <folder>]
      --file        the run's Preload file, relative to Documents\Warcraft III\CustomMapData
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
                    The game then writes windowmode=0 to War3Preferences.txt: keep a copy and put it back
    """;

string? map = null;
string? file = null;
var rules = new RunRules { Stall = TimeSpan.FromSeconds(60) };
var fail = new List<string>();
var expect = new List<string>();
var program = GameRunOptions.DefaultProgram;
string? docs = null;
var waitFree = TimeSpan.Zero;
var hidden = false;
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
            case "--hidden": hidden = true; break;
            case "--game": program = Value(); break;
            case "--docs": docs = Value(); break;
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

if (map == null || file == null)
{
    Console.Error.WriteLine(map == null ? "give the map" : "give the run's file with --file");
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
    Progress = line => Console.Error.WriteLine("gamerun: " + line),
};
if (docs != null)
{
    options = options with { Documents = docs };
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

foreach (var line in result.Lines)
{
    Console.WriteLine(line);
}

Console.WriteLine(result.Verdict);
Console.Error.WriteLine("gamerun: " + result.Detail);
return result.Passed ? 0 : 1;
