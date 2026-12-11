using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: the game has no native that
    /// measures a text, so Label.Measure, Tooltip.FitText and Label.Overflow add up letters. The game's own font has a table
    /// built in, an estimate that is not checked in the game (the probe map p35-text-measure prints what the game draws, to
    /// replace it); a font of the map's own has the game's table until it is given its own with Register. Widths are in
    /// multiples of the text's height, so one table serves every size.
    /// </summary>
    public static class TextMetrics
    {
        /// <summary>How tall a line is, in multiples of the text's height; 1.15 unless set (an estimate, not checked in the game).</summary>
        public static float LineSpacing = 1.15f;

        /// <summary>The width of a letter a font's table does not list, and of the game's font's; in multiples of the text's height.</summary>
        private const float UnlistedWidth = 0.55f;

        private static Dictionary<string, Dictionary<string, float>> tables = new Dictionary<string, Dictionary<string, float>>();

        private static Dictionary<string, float> unlisted = new Dictionary<string, float>();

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
        /// <summary>The game's font's estimated widths.</summary>
        private static Dictionary<string, float> Game()
        {
            var table = new Dictionary<string, float>();
            Give(table, " ", 0.28f);
            Give(table, "ijl.,:;'!|", 0.27f);
            Give(table, "tfIr", 0.36f);
            Give(table, "()[]{}-/\\\"*", 0.37f);
            Give(table, "abcdeghknopqsuvxyz", 0.52f);
            Give(table, "0123456789#$?_~^=+<>", 0.56f);
            Give(table, "w", 0.74f);
            Give(table, "m", 0.82f);
            Give(table, "%&@", 0.85f);
            Give(table, "ABCDEGHKNOPQRSUVXYZ", 0.68f);
            Give(table, "FLTJ", 0.58f);
            Give(table, "MW", 0.9f);
            return table;
        }

        private static void Give(Dictionary<string, float> table, string letters, float width)
        {
            for (var i = 0; i < letters.Length; i++)
            {
                table[letters.Substring(i, 1)] = width;
            }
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
        /// <c>maxWidth</c> is above 0, wrapped at the last space before a letter would pass it, or in the word when it has none.
        /// An empty text has no lines. The game's own wrapping is not checked, so a line may differ by a word.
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
            var runAtBreak = "";
            var start = 0;
            var breakAt = -1;
            var width = 0.0f;
            for (var i = 0; i <= atoms.Count; i++)
            {
                if (i == atoms.Count || atoms[i].Kind == 3)
                {
                    lines.Add(Make(atoms, start, i, code));
                    code = running;
                    start = i + 1;
                    width = 0.0f;
                    breakAt = -1;
                    continue;
                }

                var atom = atoms[i];
                if (atom.Kind == 2)
                {
                    running = atom.Raw == "|r" ? "" : atom.Raw;
                    continue;
                }

                if (maxWidth > 0.0f && width > 0.0f && width + atom.Width > maxWidth + 0.00001f)
                {
                    if (atom.Kind == 1)
                    {
                        lines.Add(Make(atoms, start, i, code));
                        code = running;
                        start = i + 1;
                        width = 0.0f;
                        breakAt = -1;
                        continue;
                    }

                    var end = breakAt >= 0 ? breakAt : i;
                    lines.Add(Make(atoms, start, end, code));
                    if (breakAt >= 0)
                    {
                        code = runAtBreak;
                        start = breakAt + 1;
                    }
                    else
                    {
                        code = running;
                        start = i;
                    }

                    breakAt = -1;
                    width = Sum(atoms, start, i);
                }

                if (atom.Kind == 1)
                {
                    breakAt = i;
                    runAtBreak = running;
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
