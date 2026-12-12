using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: Label.Measure, Tooltip.FitText
    /// and Label.Overflow add up letters, which every machine works out alike (a frame's size read from the game is this
    /// machine's own). The game's own font has a table of the widths the game draws (seen 12-11, 12-13); a font of the map's own has
    /// the game's table until it is given its own with Register. Widths are in multiples of the text's height, so one table
    /// serves every size.
    /// </summary>
    public static class TextMetrics
    {
        /// <summary>How tall a line is, in multiples of the text's height; 1 unless set (seen 12-11: a label of 1, 2 and 3 lines is 1, 2 and 3 times its text height).</summary>
        public static float LineSpacing = 1.0f;

        /// <summary>The width of a letter a font's table does not list, and of the game's font's; in multiples of the text's height.</summary>
        private const float UnlistedWidth = 0.55f;

        private static Dictionary<string, Dictionary<string, float>> tables = new Dictionary<string, Dictionary<string, float>>();

        private static Dictionary<string, float> unlisted = new Dictionary<string, float>();

        /// <summary>
        /// The game's font's advances, of the letters 32 (a space) to 126, in multiples of the text's height (seen 12-13 in 3.0.1.24371,
        /// probe p43-text-widths, at the one text height the game gave all three templates): (width of the letter ten times in a row minus
        /// its width alone) over 9, each in the run's own width over the line height 0.009375. A letter's advance is a whole number of
        /// 0.06316 (the game draws on a grid of that step) and the table lists none by chance. A pair of letters can be drawn one
        /// step (0.06316) closer than their advances say, AV, VA, To, Ty, WA, AW and r. among the 24 measured; that is left out.
        /// </summary>
        private static readonly float[] GameWidths =
        {
            0.31582f, 0.44215f, 0.69480f, 0.69480f, 0.56846f, 0.75795f, 0.88429f, 0.44215f,
            0.37899f, 0.37897f, 0.69480f, 0.69480f, 0.31582f, 0.44215f, 0.31582f, 0.44215f,
            0.69480f, 0.56847f, 0.69480f, 0.69480f, 0.69480f, 0.69480f, 0.69480f, 0.63163f,
            0.69480f, 0.69480f, 0.31582f, 0.31582f, 0.56846f, 0.69480f, 0.56846f, 0.56846f,
            0.94744f, 0.82112f, 0.69479f, 0.69479f, 0.75796f, 0.56847f, 0.50530f, 0.82112f,
            0.82112f, 0.31582f, 0.31582f, 0.69479f, 0.56846f, 1.07378f, 0.82112f, 0.88429f,
            0.63163f, 0.88429f, 0.69479f, 0.63163f, 0.56847f, 0.82112f, 0.69480f, 1.07378f,
            0.75795f, 0.69479f, 0.69479f, 0.37897f, 0.37897f, 0.37897f, 0.56846f, 0.56846f,
            0.56846f, 0.56846f, 0.63163f, 0.56846f, 0.63163f, 0.63163f, 0.37897f, 0.63163f,
            0.63163f, 0.31582f, 0.31582f, 0.56846f, 0.31582f, 0.94745f, 0.63163f, 0.69479f,
            0.69479f, 0.63162f, 0.37897f, 0.50530f, 0.37897f, 0.63163f, 0.63163f, 0.88429f,
            0.56846f, 0.56846f, 0.56846f, 0.37897f, 0.56846f, 0.37897f, 0.75795f,
        };

        /// <summary>
        /// How far the last letter of a text draws short of its advance, in multiples of the text's height, for the letters 32 to 126
        /// (seen 12-13): the advance minus the letter's width alone, so a text is drawn as wide as its advances added up, less the
        /// last letter's entry (a negative one overhangs). Only the last letter counts: "a", "a_a" and "_a" end in the one a, the
        /// same 0.0178 short, and "a_" and "_a_" end in the same space, 0.0523 short. Not listed for a font given to Register.
        /// </summary>
        private static readonly float[] GameTrails =
        {
            0.05235f, 0.01185f, 0.04840f, 0.04840f, 0.00686f, 0.01182f, 0.02370f, 0.01185f,
            0.05333f, 0.05033f, 0.04840f, 0.04840f, 0.05630f, 0.04545f, 0.05630f, 0.00791f,
            0.04840f, -0.07793f, 0.04840f, 0.04840f, 0.04840f, 0.04840f, 0.04840f, -0.01477f,
            0.04840f, 0.04840f, 0.05630f, 0.05630f, 0.04142f, 0.04840f, 0.04142f, 0.03054f,
            0.04930f, 0.04640f, 0.05522f, 0.01778f, 0.00692f, 0.01285f, 0.03160f, 0.01973f,
            0.02176f, 0.00894f, 0.02270f, 0.03058f, 0.01081f, 0.06023f, 0.02464f, 0.01880f,
            0.04838f, 0.01976f, 0.05522f, 0.04539f, 0.02469f, 0.06123f, 0.03262f, 0.06119f,
            0.02856f, 0.05031f, 0.03356f, 0.04244f, 0.00095f, 0.04735f, 0.04142f, 0.04142f,
            0.04142f, 0.01774f, 0.03750f, 0.04142f, 0.00102f, 0.04347f, 0.04244f, 0.00593f,
            0.03654f, 0.05726f, 0.05918f, 0.03449f, 0.06120f, 0.01188f, 0.03259f, 0.05724f,
            0.06119f, -0.00006f, 0.02665f, 0.03352f, 0.02857f, 0.03654f, 0.05723f, 0.04248f,
            0.01081f, 0.00196f, 0.04633f, 0.04244f, 0.04142f, 0.04244f, 0.05523f,
        };

        /// <summary>How much more than its drawn width a line may hold before the game breaks it, in multiples of the text's height (seen 12-12 and 12-13): "aaaaa", drawn 2.825 high, fit a frame of 2.805 and one of 2.8, and "aaaaa aaaaa", drawn 5.983, did not fit one of 5.902, so the slack is between 0.025 and 0.081. 0.05 is the middle of that; where it lies within is not seen.</summary>
        private const float WrapSlack = 0.05f;

        private static readonly Dictionary<string, float> game = Game(GameWidths);

        private static readonly Dictionary<string, float> gameTrails = Game(GameTrails);

        /// <summary>Forgets the fonts given with Register, as the frames package is installed: register them in a component's OnGameStart, not before.</summary>
        internal static void Reset()
        {
            tables = new Dictionary<string, Dictionary<string, float>>();
            unlisted = new Dictionary<string, float>();
        }

        /// <summary>
        /// Gives a font of the map's own, by the path its Label.Font takes, the width of each letter in <c>characters</c>: the
        /// same-numbered entry of <c>widths</c>, in multiples of the text's height, as the probe prints them. A letter not listed
        /// is <c>unlisted</c> wide. Setting a font again replaces its table.
        /// </summary>
        public static void Register(string font, string characters, float[] widths, float unlistedWidth = UnlistedWidth)
        {
            var table = new Dictionary<string, float>();
            for (var i = 0; i < characters.Length && i < widths.Length; i++)
            {
                table[characters.Substring(i, 1)] = widths[i];
            }

            var key = font.ToLowerInvariant();
            tables[key] = table;
            unlisted[key] = unlistedWidth;
        }

        /// <summary>A letter's width in multiples of the text's height, in a font's table or the game's.</summary>
        internal static float WidthOf(string font, string letter)
        {
            var key = font.ToLowerInvariant();
            var table = tables.ContainsKey(key) ? tables[key] : game;
            if (table.ContainsKey(letter))
            {
                return table[letter];
            }

            return tables.ContainsKey(key) ? unlisted[key] : UnlistedWidth;
        }

        /// <summary>How far a letter's last drawn width is short of its advance: the game's font's entry, and 0 for a font given to Register.</summary>
        internal static float TrailOf(string font, string letter)
        {
            if (tables.ContainsKey(font.ToLowerInvariant()))
            {
                return 0.0f;
            }

            return gameTrails.ContainsKey(letter) ? gameTrails[letter] : 0.0f;
        }

        private static Dictionary<string, float> Game(float[] values)
        {
            var table = new Dictionary<string, float>();
            for (var i = 0; i < values.Length; i++)
            {
                table[((char)(32 + i)).ToString()] = values[i];
            }

            return table;
        }

        /// <summary>A piece of a text: a letter, a space, a colour code (|cAARRGGBB or |r, no width) or a line break.</summary>
        private sealed class Atom
        {
            internal string Raw = "";

            internal float Width;

            /// <summary>How far this atom's last drawn width is short of Width (TrailOf), times the text height.</summary>
            internal float Trail;

            /// <summary>0 for a letter, 1 a space, 2 a colour code, 3 a line break.</summary>
            internal int Kind;
        }

        /// <summary>One line of a text laid out: its words with their codes, its width, and the colour code in force where it starts, which the text over it must be given again if the line is shown alone.</summary>
        internal sealed class TextLine
        {
            internal string Raw = "";

            internal float Width;

            internal string Code = "";
        }

        private static List<Atom> Atoms(string text, string font, float height)
        {
            var atoms = new List<Atom>();
            var i = 0;
            while (i < text.Length)
            {
                var c = text.Substring(i, 1);
                var next = i + 1 < text.Length ? text.Substring(i + 1, 1) : "";
                if (c == "|" && (next == "c" || next == "C") && i + 10 <= text.Length)
                {
                    atoms.Add(new Atom { Raw = text.Substring(i, 10), Kind = 2 });
                    i += 10;
                }
                else if (c == "|" && (next == "r" || next == "R"))
                {
                    atoms.Add(new Atom { Raw = "|r", Kind = 2 });
                    i += 2;
                }
                else if (c == "|" && (next == "n" || next == "N"))
                {
                    atoms.Add(new Atom { Kind = 3 });
                    i += 2;
                }
                else if (c == "|" && next == "|")
                {
                    atoms.Add(new Atom { Raw = "||", Width = WidthOf(font, "|") * height, Trail = TrailOf(font, "|") * height });
                    i += 2;
                }
                else if (c == "\n")
                {
                    atoms.Add(new Atom { Kind = 3 });
                    i++;
                }
                else if (c == "\r")
                {
                    i++;
                }
                else
                {
                    atoms.Add(new Atom { Raw = c, Width = WidthOf(font, c) * height, Trail = TrailOf(font, c) * height, Kind = c == " " ? 1 : 0 });
                    i++;
                }
            }

            return atoms;
        }

        /// <summary>
        /// Lays a text out in lines at a font and a text height: broken at its line breaks (a newline, or |n), and, when
        /// <c>maxWidth</c> is above 0, wrapped as the game wraps (seen 12-11 and 12-12): letters, spaces included, are laid on a
        /// line, and when one passes the width the line breaks at the last space on it (a word only fits with the space after
        /// it: "aaaa bbbb cccc dddd" 0.05 wide is 3 lines, "aaaa", "bbbb" and "cccc dddd"), and the spaces after that break are
        /// left off the next line, which is no line at all when nothing else is left. A line with no space to break at
        /// breaks before the letter that passes the width, a space too: "aaaaa " in a width of five letters
        /// is 2 lines, the second a space. A line holds what is drawn within WrapSlack of the width, a text drawn as wide as its
        /// advances added up less the last letter's trail (seen 12-13). A line that starts with spaces breaks at them (seen 12-13):
        /// "_aaaaa" too narrow for the word is the space alone and then the word. An empty text has no lines.
        /// </summary>
        internal static List<TextLine> Layout(string text, string font, float height, float maxWidth)
        {
            var atoms = Atoms(text, font, height);
            var lines = new List<TextLine>();
            if (atoms.Count == 0)
            {
                return lines;
            }

            var code = "";
            var running = "";
            var before = new List<string>();
            var start = 0;
            var breakAt = -1;
            var skipping = false;
            var width = 0.0f;
            for (var i = 0; i <= atoms.Count; i++)
            {
                if (i == atoms.Count || atoms[i].Kind == 3)
                {
                    if (!(skipping && start >= i))
                    {
                        lines.Add(Make(atoms, start, i, code));
                    }

                    code = running;
                    start = i + 1;
                    width = 0.0f;
                    breakAt = -1;
                    skipping = false;
                    if (i < atoms.Count)
                    {
                        before.Add(running);
                    }

                    continue;
                }

                before.Add(running);
                var atom = atoms[i];
                if (atom.Kind == 2)
                {
                    running = atom.Raw == "|r" ? "" : atom.Raw;
                    if (skipping)
                    {
                        start = i + 1;
                        code = running;
                    }

                    continue;
                }

                if (skipping)
                {
                    if (atom.Kind == 1)
                    {
                        start = i + 1;
                        code = running;
                        continue;
                    }

                    skipping = false;
                }

                while (maxWidth > 0.0f && width > 0.0f && width + atom.Width - atom.Trail > maxWidth + WrapSlack * height + 0.00001f)
                {
                    if (breakAt >= 0)
                    {
                        var onlySpaces = true;
                        for (var j = start; j < breakAt; j++)
                        {
                            onlySpaces = onlySpaces && atoms[j].Kind != 0;
                        }

                        lines.Add(Make(atoms, start, onlySpaces ? breakAt + 1 : breakAt, code));
                        code = before[breakAt];
                        start = breakAt + 1;
                        while (start <= i && atoms[start].Kind == 1)
                        {
                            start++;
                        }

                        breakAt = -1;
                        for (var j = start; j < i; j++)
                        {
                            if (atoms[j].Kind == 1)
                            {
                                breakAt = j;
                            }
                        }

                        if (start > i)
                        {
                            width = 0.0f;
                            skipping = true;
                            code = running;
                            break;
                        }

                        width = Sum(atoms, start, i);
                    }
                    else
                    {
                        lines.Add(Make(atoms, start, i, code));
                        code = running;
                        start = i;
                        width = 0.0f;
                        }
                }

                if (skipping)
                {
                    continue;
                }

                if (atom.Kind == 1)
                {
                    breakAt = i;
                }

                width += atom.Width;
            }

            return lines;
        }

        private static TextLine Make(List<Atom> atoms, int start, int end, string code)
        {
            var line = new TextLine { Code = code };
            var trail = 0.0f;
            for (var i = start; i < end; i++)
            {
                line.Raw += atoms[i].Raw;
                line.Width += atoms[i].Width;
                if (atoms[i].Kind != 2)
                {
                    trail = atoms[i].Trail;
                }
            }

            line.Width -= trail;

            return line;
        }

        private static float Sum(List<Atom> atoms, int start, int end)
        {
            var width = 0.0f;
            for (var i = start; i < end; i++)
            {
                width += atoms[i].Width;
            }

            return width;
        }

        /// <summary>A text's size at a font and text height: the widest line, and the lines' count times the line's height; wrapped at <c>maxWidth</c> when it is above 0. An empty text is 0 by 0.</summary>
        internal static Vector2 Measure(string text, string font, float height, float maxWidth)
        {
            var lines = Layout(text, font, height, maxWidth);
            var widest = 0.0f;
            for (var i = 0; i < lines.Count; i++)
            {
                widest = Math.Max(widest, lines[i].Width);
            }

            return new Vector2(widest, lines.Count * height * LineSpacing);
        }
    }
}
