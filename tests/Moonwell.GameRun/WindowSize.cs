using System.Globalization;

namespace Moonwell.GameRun;

/// <summary>
/// A client size for the game's window: the size of the part the game draws in, which is what <c>BlzGetLocalClientWidth</c> and
/// <c>BlzGetLocalClientHeight</c> report (game facts: 1900 by 1013 in a window whose frame took 10 pixels each side and 33 above).
/// </summary>
/// <param name="Width">The client width in pixels.</param>
/// <param name="Height">The client height in pixels.</param>
public readonly record struct WindowSize(int Width, int Height)
{
    /// <summary>The smallest side given to <c>--window</c>.</summary>
    public const int Smallest = 200;

    /// <summary>The largest side given to <c>--window</c>.</summary>
    public const int Largest = 16384;

    /// <summary>Reads <c>1280x720</c> (also with an upper-case X).</summary>
    /// <exception cref="ArgumentException">The text is not two whole numbers of pixels between <see cref="Smallest"/> and <see cref="Largest"/> joined by x.</exception>
    public static WindowSize Parse(string text)
    {
        var parts = text.Split('x', 'X');
        if (parts.Length != 2
            || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var width)
            || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var height))
        {
            throw new ArgumentException($"--window needs a client size as <width>x<height> in pixels, such as 1280x720, not \"{text}\"");
        }

        return width is < Smallest or > Largest || height is < Smallest or > Largest
            ? throw new ArgumentException($"--window {width}x{height}: each side must be between {Smallest} and {Largest} pixels")
            : new WindowSize(width, height);
    }

    /// <summary>The size as <c>1280x720</c>.</summary>
    public override string ToString()
    {
        return string.Create(CultureInfo.InvariantCulture, $"{Width}x{Height}");
    }
}

/// <summary>What the game's window measures now: the whole window with its frame, and the client part inside it.</summary>
/// <param name="OuterWidth">The window's width with its frame.</param>
/// <param name="OuterHeight">The window's height with its frame and title bar.</param>
/// <param name="ClientWidth">The client width.</param>
/// <param name="ClientHeight">The client height.</param>
public readonly record struct WindowReading(int OuterWidth, int OuterHeight, int ClientWidth, int ClientHeight)
{
    /// <summary>The client part as a size.</summary>
    public WindowSize Client => new(ClientWidth, ClientHeight);

    /// <summary>
    /// The size of the whole window that gives the client the size asked for: the client size plus what the frame takes now, read as
    /// the difference between the window and its client. No style or DPI arithmetic: the difference is the frame as it stands.
    /// </summary>
    public WindowSize OuterFor(WindowSize client)
    {
        return new WindowSize(client.Width + OuterWidth - ClientWidth, client.Height + OuterHeight - ClientHeight);
    }
}

/// <summary>
/// Gives the game's window a client size and holds it: each look reads the window, and a window of another client size is set again
/// (the game may set its own at its start, when it loads the map or when it reads its settings; what it does is counted and said). The
/// system or the game may refuse a size (one larger than the screen, say): that is reported with the size the window kept, never
/// dropped. A size set is judged on the next look, as the window is set without waiting for the game to handle it.
/// </summary>
public sealed class WindowSizing
{
    /// <summary>How many times a window is set again while it keeps the same size it had at the last try, before it is given up on.</summary>
    public const int TriesPerReading = 3;

    /// <summary>
    /// How long a set window is left to take its size before it is judged or set again: the call is asynchronous and the game's window is busy
    /// during its start (seen: a set at 2.1 s took until 3.7 s to show). A size is called refused only after this long, <see cref="TriesPerReading"/> times.
    /// </summary>
    public static readonly TimeSpan Settle = TimeSpan.FromSeconds(4);

    private readonly WindowSize target;
    private readonly Func<WindowReading?> read;
    private readonly Func<WindowSize, bool> setOuter;
    private readonly Action<string> say;
    private WindowReading? last;
    private WindowSize? tried;
    private int triesOfThatReading;
    private bool held;
    private int sets;
    private int resets;
    private bool everHeld;
    private bool saidRefusal;
    private TimeSpan? firstHeldAt;
    private TimeSpan? lastSetAt;
    private string? note;

    /// <summary>Makes the holder of one size.</summary>
    /// <param name="target">The client size to give the window.</param>
    /// <param name="read">Reads the window now; null while there is none (not yet, or minimised).</param>
    /// <param name="setOuter">Sets the whole window's size, without waiting for the game to handle it; false when Windows refused the call.</param>
    /// <param name="say">Where it says what it does.</param>
    public WindowSizing(WindowSize target, Func<WindowReading?> read, Func<WindowSize, bool> setOuter, Action<string> say)
    {
        this.target = target;
        this.read = read;
        this.setOuter = setOuter;
        this.say = say;
    }

    /// <summary>The client size asked for.</summary>
    public WindowSize Target => target;

    /// <summary>How many times the window was set.</summary>
    public int Sets => sets;

    /// <summary>How many times the window had the size asked for and then did not: the game, or the system, changed it.</summary>
    public int Resets => resets;

    /// <summary>The line <see cref="Finish"/> gave: what was asked, set and read back; null before it.</summary>
    public string? Note => note;

    /// <summary>Whether the window had the size asked for at the last look.</summary>
    public bool Held => held;

    /// <summary>Looks at the window and sets it when it is not the size asked for.</summary>
    /// <param name="at">How long into the run it is, for what is said.</param>
    public void Look(TimeSpan at)
    {
        var now = read();
        if (now is not { } reading)
        {
            return;
        }

        last = reading;
        if (reading.Client == target)
        {
            if (!held)
            {
                held = true;
                everHeld = true;
                firstHeldAt ??= at;
                say($"{Seconds(at)}: the window's client is {target}");
            }

            tried = null;
            triesOfThatReading = 0;
            saidRefusal = false;
            return;
        }

        if (held)
        {
            held = false;
            resets++;
            say($"{Seconds(at)}: the window's client became {reading.Client} after it was {target}: setting it again");
        }

        if (lastSetAt is { } setAt && at - setAt < Settle)
        {
            return;
        }

        if (tried == reading.Client)
        {
            if (triesOfThatReading >= TriesPerReading)
            {
                if (!saidRefusal)
                {
                    saidRefusal = true;
                    say($"{Seconds(at)}: the window stays {reading.Client} after {triesOfThatReading} tries to give it {target}: the system or the game refuses that size; no more tries while it stays");
                }

                return;
            }

            triesOfThatReading++;
        }
        else
        {
            tried = reading.Client;
            triesOfThatReading = 1;
            saidRefusal = false;
        }

        var outer = reading.OuterFor(target);
        sets++;
        lastSetAt = at;
        say($"{Seconds(at)}: the window's client is {reading.Client}: setting the window to {outer} for a client of {target}{(setOuter(outer) ? "" : " (Windows refused the call)")}");
    }

    /// <summary>
    /// One more look, for the end of the run, and the line that says what was asked, what was set and what was read back. It says the size
    /// that was read back, whether it is the size asked for or not.
    /// </summary>
    /// <param name="at">How long into the run it is.</param>
    public string Finish(TimeSpan at)
    {
        note = Describe(at);
        return note;
    }

    private string Describe(TimeSpan at)
    {
        var now = read();
        if (now is { } reading)
        {
            last = reading;
            held = reading.Client == target;
            everHeld |= held;
            if (held)
            {
                firstHeldAt ??= at;
            }
        }

        var counts = string.Create(CultureInfo.InvariantCulture, $"set {sets} time(s), changed by the game or system {resets} time(s)");
        if (last is not { } back)
        {
            return $"asked for a client of {target}; the game's window was never seen, so nothing was set: NOT the size asked for";
        }

        var readBack = now is null ? "read back at the last look (the window was gone or minimised at the end)" : "read back at the end";
        if (held)
        {
            return $"asked for a client of {target}; set a client of {target} ({counts}, first held {Seconds(firstHeldAt!.Value)}); {readBack}: {back.Client}";
        }

        return everHeld
            ? $"asked for a client of {target}; set it, but it did not stay: {counts}; {readBack}: {back.Client}, NOT the size asked for: the run's numbers are for that size, not {target}"
            : $"asked for a client of {target}; NOT SET: {counts}; {readBack}: {back.Client}, NOT the size asked for (the window with its frame is {back.OuterWidth}x{back.OuterHeight}); the run's numbers are for that size, not {target}";
    }

    private static string Seconds(TimeSpan at)
    {
        return at.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + " s";
    }
}
