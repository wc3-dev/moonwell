using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: Label.Measure, Tooltip.FitText
    /// and Label.Overflow add up letters, which every machine works out alike (a frame's size read from the game is this
    /// machine's own). The game's own font has a table of the widths the game draws (seen 12-11, 12-13); a font of the map's own has
    /// the game's table until it is given its own with Register. The game's font's table is in steps of a sixteenth of the em, the
    /// text height drawn at a whole number of pixels, with a kerning of the pairs measured; a registered font's widths are in
    /// multiples of the text's height.
    /// </summary>
    public static class TextMetrics
    {
        /// <summary>How tall a line is, in multiples of the text's height; 1 unless set (seen 12-11: a label of 1, 2 and 3 lines is 1, 2 and 3 times its text height).</summary>
        public static float LineSpacing = 1.0f;

        /// <summary>The width of a letter a font's table does not list, and of the game's font's; in multiples of the text's height.</summary>
        private const float UnlistedWidth = 0.55f;

        private static Dictionary<string, Dictionary<string, float>> tables = new Dictionary<string, Dictionary<string, float>>();

        private static Dictionary<string, float> unlisted = new Dictionary<string, float>();

        /// <summary>One screen pixel of the machine the game's widths were measured on (12-13, 3.0.1.24371, a hidden window; 0.6 over 1013.25), in the game's units. The game draws a text at a whole number of pixels, 16 of them for the text height 0.0095 and the default 0.009375, 24 for 0.014, 32 for 0.019, 51 for 0.03, and its letters are widths of that size: a letter's advance in pixels grew with the size as the font does, rounded up to a whole pixel, so only the 16-pixel and the 32-pixel sizes are exact multiples of one table (seen with p43-text-sizes). Whether the pixel is the window's own on another screen is not seen.</summary>
        private const float Pixel = 0.00059215f;

        /// <summary>How many steps make one em: the game draws every advance, trail and kerning of its font at 16 pixels as a whole number of steps of a sixteenth of the em (seen 12-13).</summary>
        private const float StepsPerEm = 16.0f;

        /// <summary>
        /// The game's font's advances, of the letters 32 (a space) to 126, in steps of a sixteenth of the em (the text's height as the
        /// game draws it, 16 pixels at 0.0095), as the game drew them (seen 12-13 in 3.0.1.24371, probes p43-text-widths and p43-text-kerning):
        /// (width of the letter ten times in a row minus its width alone) over 9, in the run's own width over the line height 0.009375,
        /// over a step of 0.063163 of it, a whole number for all 95; the digits 1 and 7 are 11, as the digit 1 against any letter
        /// and the 7 against any letter showed, their run of ten being narrower by the kerning of the pair.
        /// </summary>
        private static readonly int[] GameAdvances =
        {
            5, 7, 11, 11, 9, 12, 14, 7, 6, 6, 11, 11, 5, 7, 5, 7, 11, 11, 11,
            11, 11, 11, 11, 11, 11, 11, 5, 5, 9, 11, 9, 9, 15, 13, 11, 11, 12, 9,
            8, 13, 13, 5, 5, 11, 9, 17, 13, 14, 10, 14, 11, 10, 9, 13, 11, 17, 12,
            11, 11, 6, 6, 6, 9, 9, 9, 9, 10, 9, 10, 10, 6, 10, 10, 5, 5, 9,
            5, 15, 10, 11, 11, 10, 6, 8, 6, 10, 10, 14, 9, 9, 9, 6, 9, 6, 12,
        };

        /// <summary>
        /// How far the last letter of a text draws short of its advance, in steps, for the letters 32 to 126 (seen 12-13): the advance
        /// minus the letter's width alone, so a text is drawn as wide as its advances added up, less the last letter's entry
        /// (a negative one would overhang). Only the last letter counts: "a", "a_a" and "_a" end in the one a, and "a_" and "_a_" in the same space.
        /// Not listed for a font given to Register.
        /// </summary>
        private static readonly float[] GameTrails =
        {
            0.829f, 0.188f, 0.766f, 0.766f, 0.109f, 0.187f, 0.375f, 0.188f,
            0.844f, 0.797f, 0.766f, 0.766f, 0.891f, 0.720f, 0.891f, 0.125f,
            0.766f, 0.766f, 0.766f, 0.766f, 0.766f, 0.766f, 0.766f, 0.766f,
            0.766f, 0.766f, 0.891f, 0.891f, 0.656f, 0.766f, 0.656f, 0.484f,
            0.781f, 0.735f, 0.874f, 0.281f, 0.109f, 0.203f, 0.500f, 0.312f,
            0.344f, 0.141f, 0.359f, 0.484f, 0.171f, 0.953f, 0.390f, 0.297f,
            0.766f, 0.313f, 0.874f, 0.719f, 0.391f, 0.969f, 0.516f, 0.969f,
            0.452f, 0.797f, 0.531f, 0.672f, 0.015f, 0.750f, 0.656f, 0.656f,
            0.656f, 0.281f, 0.594f, 0.656f, 0.016f, 0.688f, 0.672f, 0.094f,
            0.578f, 0.906f, 0.937f, 0.546f, 0.969f, 0.188f, 0.516f, 0.906f,
            0.969f, -0.001f, 0.422f, 0.531f, 0.452f, 0.578f, 0.906f, 0.672f,
            0.171f, 0.031f, 0.734f, 0.672f, 0.656f, 0.672f, 0.874f,
        };

        /// <summary>
        /// The pairs of letters the game's font draws closer or further than their advances say (seen 12-13, probe p43-text-kerning: every
        /// ordered pair of ASCII 32 to 126, measured as two-letter texts; 227 of the 9,025 differ from the sum of advances and the second's
        /// trail by a third of a step or more, all by whole steps): four characters each, the two letters, a sign and the steps, as in "AV-1".
        /// The first letters of a text are drawn without it: only a pair of neighbours on a line has it, as the game breaks a line between two.
        /// A font given to Register has none.
        /// </summary>
        private const string GameKerning = ",1-2-T-1-V-1-W-1-Y-1.1-201-207-11,-11.-110-111-212-213-214-215-216-217-218-219-21l+121-227-131-237-141-247-151-257-161-267-17,-27.-271-272-173-174-275-176-177-178-17:-281-187-191-194-197-1AC-1AG-1AO-1AQ-1AT-1AU-1AV-1AW-1AY-1Ac-1Ad-1Ae-1Ag-1Ao-1Aq-1At-1Au-1Av-1Aw-1Ay-1BA-1BV-1BW-1BY-1DY-1F,-1F.-1FA-1Fa-1Fr-1Fu-1K--1KC-1KG-1KO-1Ke-1Ko-1Ky-1LT-1LV-1LW-1LY-1Ly-1OA-1OX-1OY-1P,-2P--1P.-2PA-2PJ-1Pa-1Pe-1Po-1R--1RC-1RG-1RO-1RT-1RU-1RV-1RW-1RY-1Re-1Ro-1Ru-1Ry-1SA-1T,-1T--1T.-1T:-1T;-1TA-1Ta-1Tc-1Te-1Tg-1To-1Tr-1Ts-1Tu-1Tv-1Tw-1Ty-1Um-1Un-1Ur-1V,-1V.-1V:-1V;-1VA-1VG-1VO-1Va-1Ve-1Vg-1Vo-1W,-1W--1W.-1W:-1W;-1WA-1WC-1WG-1WO-1WS-1Wa-1We-1Wg-1Wi-1Wo-1Wr-1Wu-1X--1XC-1XO-1XQ-1Xe-1Xo-1Xu-1Xy-1Y,-2Y--1Y.-2Y:-2Y;-2YA-1YC-1YG-1YO-1YS-1Ya-2Ye-2Yg-2Yo-2Yp-1Yu-1Yv-1Zv-1Zy-1bv-1by-1ev-1ew-1ey-1fa-1hy-1k--1ke-1kg-1ko-1l1+1nT-1nv-1ny-1oT-1ot-1ov-1ow-1ox-1oy-1pt-1py-1r,-1r.-1v,-1v.-1va-1vc-1ve-1vg-1vo-1vs-1w,-1w.-1wa-1wg-1";

        /// <summary>How much more than its drawn width a line may hold before the game breaks it, in multiples of the em (seen 12-12 and 12-13): "aaaaa", drawn 2.825 high, fit a frame of 2.805 and one of 2.8, and "aaaaa aaaaa", drawn 5.983, did not fit one of 5.902, so the slack is between 0.025 and 0.081. 0.05 is the middle of that; where it lies within is not seen.</summary>
        private const float WrapSlack = 0.05f;

        private static readonly Dictionary<string, float> game = Game(GameAdvances);

        private static readonly Dictionary<string, float> gameTrails = Game(GameTrails);

        /// <summary>The steps of kerning for each ordered pair of letters 32 to 126, by (first - 32) * 95 + (second - 32), read from GameKerning once.</summary>
        private static readonly float[] kerning = Kerning();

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

        private static Dictionary<string, float> Game(int[] steps)
        {
            var table = new Dictionary<string, float>();
            for (var i = 0; i < steps.Length; i++)
            {
                table[((char)(32 + i)).ToString()] = steps[i] / StepsPerEm;
            }

            return table;
        }

        private static Dictionary<string, float> Game(float[] steps)
        {
            var table = new Dictionary<string, float>();
            for (var i = 0; i < steps.Length; i++)
            {
                table[((char)(32 + i)).ToString()] = steps[i] / StepsPerEm;
            }

            return table;
        }

        private static float[] Kerning()
        {
            var table = new float[95 * 95];
            for (var i = 0; i + 3 < GameKerning.Length; i += 4)
            {
                var steps = (int)GameKerning[i + 3] - 48;
                table[(((int)GameKerning[i] - 32) * 95) + (int)GameKerning[i + 1] - 32] = GameKerning[i + 2] == '-' ? -steps : steps;
            }

            return table;
        }

        /// <summary>The em the game draws a text height at: the height rounded to a whole number of pixels, for the game's font (a font given to Register takes the height as it is).</summary>
        internal static float Em(string font, float height)
        {
            if (tables.ContainsKey(font.ToLowerInvariant()))
            {
                return height;
            }

            var pixels = (int)((height / Pixel) + 0.5f);
            return pixels < 1 ? height : pixels * Pixel;
        }

        /// <summary>A piece of a text: a letter, a space, a colour code (|cAARRGGBB or |r, no width) or a line break.</summary>
        private sealed class Atom
        {
            internal string Raw = "";

            internal float Width;

            /// <summary>How far this atom's last drawn width is short of Width (TrailOf), times the em.</summary>
            internal float Trail;

            /// <summary>How much wider this atom is drawn after the atom before it (negative for a pair drawn closer), times the em; 0 for a font given to Register and for the first atom of a line, which the layout leaves off.</summary>
            internal float Kern;

            /// <summary>The letter's code (32 to 126), or -1 for anything else: the key of its kerning.</summary>
            internal int Code = -1;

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

        /// <summary>The kerning of a letter after the atom before it, in the width of an em: 0 when that is not a letter, or the font is a registered one.</summary>
        private static float KernAfter(List<Atom> atoms, int code, string font, float em)
        {
            if (atoms.Count == 0 || code < 32 || code > 126 || tables.ContainsKey(font.ToLowerInvariant()))
            {
                return 0.0f;
            }

            var before = atoms[atoms.Count - 1].Code;
            return before < 32 ? 0.0f : kerning[((before - 32) * 95) + code - 32] / StepsPerEm * em;
        }

        private static List<Atom> Atoms(string text, string font, float height)
        {
            var em = Em(font, height);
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
                    atoms.Add(new Atom { Raw = "||", Width = WidthOf(font, "|") * em, Trail = TrailOf(font, "|") * em, Code = 124, Kern = KernAfter(atoms, 124, font, em) });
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
                    var code = (int)text[i];
                    atoms.Add(new Atom { Raw = c, Width = WidthOf(font, c) * em, Trail = TrailOf(font, c) * em, Code = code, Kern = KernAfter(atoms, code, font, em), Kind = c == " " ? 1 : 0 });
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
        /// advances added up less the last letter's trail (seen 12-13). Kerning acts between neighbours on a line, not across a break or a colour code. A line that starts with spaces breaks at them (seen 12-13):
        /// "_aaaaa" too narrow for the word is the space alone and then the word. An empty text has no lines.
        /// </summary>
        internal static List<TextLine> Layout(string text, string font, float height, float maxWidth)
        {
            var atoms = Atoms(text, font, height);
            var slack = WrapSlack * Em(font, height);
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

                while (maxWidth > 0.0f && width > 0.0f && width + atom.Width + (i > start ? atom.Kern : 0.0f) - atom.Trail > maxWidth + slack + 0.00001f)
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

                width += atom.Width + (i > start ? atom.Kern : 0.0f);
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
                line.Width += atoms[i].Width + (i > start ? atoms[i].Kern : 0.0f);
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
                width += atoms[i].Width + (i > start ? atoms[i].Kern : 0.0f);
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
