using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: Label.Measure, Tooltip.FitText
    /// and Label.Overflow add up letters, which every machine works out alike (a frame's size read from the game is this
    /// machine's own). The game's own font has a table of the widths the game draws (seen 12-11); a font of the map's own has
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

        /// <summary>The game's font's widths, of the letters 32 (a space) to 126, as the game draws them (seen 12-11 in 3.0.1.24371, the same at
        /// two sizes and at once and 1 s later; a | is the width of one drawn by ||).</summary>
        private static readonly float[] GameWidths =
        {
            0.312f, 0.435f, 0.681f, 0.681f, 0.560f, 0.747f, 0.870f, 0.435f, 0.369f, 0.369f,
            0.681f, 0.681f, 0.306f, 0.432f, 0.306f, 0.436f, 0.681f, 0.569f, 0.681f, 0.681f,
            0.681f, 0.681f, 0.681f, 0.625f, 0.681f, 0.681f, 0.306f, 0.306f, 0.557f, 0.681f,
            0.557f, 0.558f, 0.930f, 0.806f, 0.680f, 0.684f, 0.747f, 0.560f, 0.496f, 0.808f,
            0.808f, 0.311f, 0.309f, 0.683f, 0.560f, 1.054f, 0.808f, 0.871f, 0.619f, 0.871f,
            0.680f, 0.619f, 0.559f, 0.804f, 0.682f, 1.054f, 0.745f, 0.681f, 0.682f, 0.370f,
            0.374f, 0.369f, 0.557f, 0.557f, 0.557f, 0.559f, 0.620f, 0.557f, 0.623f, 0.619f,
            0.370f, 0.623f, 0.620f, 0.306f, 0.306f, 0.558f, 0.306f, 0.934f, 0.620f, 0.680f,
            0.680f, 0.623f, 0.371f, 0.495f, 0.371f, 0.620f, 0.618f, 0.868f, 0.560f, 0.561f,
            0.556f, 0.370f, 0.552f, 0.370f, 0.743f,
        };

        private static readonly Dictionary<string, float> game = Game();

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
        private static Dictionary<string, float> Game()
        {
            var table = new Dictionary<string, float>();
            for (var i = 0; i < GameWidths.Length; i++)
            {
                table[((char)(32 + i)).ToString()] = GameWidths[i];
            }

            return table;
        }

        /// <summary>A piece of a text: a letter, a space, a colour code (|cAARRGGBB or |r, no width) or a line break.</summary>
        private sealed class Atom
        {
            internal string Raw = "";

            internal float Width;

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
                    atoms.Add(new Atom { Raw = "||", Width = WidthOf(font, "|") * height });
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
                    atoms.Add(new Atom { Raw = c, Width = WidthOf(font, c) * height, Kind = c == " " ? 1 : 0 });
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
        /// left off the next line, which is no line at all when nothing else is left. A line with no space to break at, other
        /// than leading ones, breaks before the letter that passes the width, a space too: "aaaaa " in a width of five letters
        /// is 2 lines, the second a space. The game's width for a text can be a little more than the table's sum (about 1.5%),
        /// so a line may still break one word earlier in the game when the width is exactly the predicted one. An empty text
        /// has no lines.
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
            var letters = false;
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
                    letters = false;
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

                while (maxWidth > 0.0f && width > 0.0f && width + atom.Width > maxWidth + 0.00001f)
                {
                    if (breakAt >= 0)
                    {
                        lines.Add(Make(atoms, start, breakAt, code));
                        code = before[breakAt];
                        start = breakAt + 1;
                        while (start <= i && atoms[start].Kind == 1)
                        {
                            start++;
                        }

                        breakAt = -1;
                        letters = false;
                        for (var j = start; j < i; j++)
                        {
                            if (atoms[j].Kind == 1 && letters)
                            {
                                breakAt = j;
                            }
                            else if (atoms[j].Kind == 0)
                            {
                                letters = true;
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
                        letters = false;
                    }
                }

                if (skipping)
                {
                    continue;
                }

                if (atom.Kind == 1)
                {
                    if (letters)
                    {
                        breakAt = i;
                    }
                }
                else
                {
                    letters = true;
                }

                width += atom.Width;
            }

            return lines;
        }

        private static TextLine Make(List<Atom> atoms, int start, int end, string code)
        {
            var line = new TextLine { Code = code };
            for (var i = start; i < end; i++)
            {
                line.Raw += atoms[i].Raw;
                line.Width += atoms[i].Width;
            }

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
