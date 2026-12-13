using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// How wide and tall a text is drawn, worked out from a width for each letter of its font: Label.Measure, Tooltip.FitText
    /// and Label.Overflow add up letters, which every machine works out alike (a frame's size read from the game is this
    /// machine's own). The game's own font has a table of the widths the game draws (seen 12-11, 12-13); a font of the map's own has
    /// the game's table until it is given its own with Register. The game's font is the font's own widths in thousandths of the em, drawn as the game
    /// draws them: at the text height as a whole number of pixels, each letter's advance rounded up to a whole pixel, with the pairs'
    /// kerning; a registered font's widths are in multiples of the text's height.
    /// </summary>
    public static class TextMetrics
    {
        /// <summary>How tall a line is, in multiples of the text's height; 1 unless set (seen 12-11: a label of 1, 2 and 3 lines is 1, 2 and 3 times its text height).</summary>
        public static float LineSpacing = 1.0f;

        /// <summary>The width of a letter a font's table does not list, and of the game's font's; in multiples of the text's height.</summary>
        private const float UnlistedWidth = 0.55f;

        private static Dictionary<string, Dictionary<string, float>> tables = new Dictionary<string, Dictionary<string, float>>();

        private static Dictionary<string, float> unlisted = new Dictionary<string, float>();

        /// <summary>One screen pixel of the machine the game's widths were measured on (12-13, 3.0.1.24371, a hidden window; about 0.6 over 1013.3, in the game's units; any value from 0.00059184 to 0.00059259 fits the measurements), in the game's units. The game draws a text at a whole number of pixels: its height over a pixel, rounded.</summary>
        private const float Pixel = 0.00059215f;

        /// <summary>The largest text size in pixels the game rasterises its font at: a text of a larger size (height above about 0.0384, 65 pixels and up) is drawn from the 64-pixel size, every width scaled up by the size over 64 (seen 12-13 at 68: every advance 17/16 of the 64-pixel one).</summary>
        private const int MaxPixels = 64;

        /// <summary>
        /// The game's font's advances of the letters 32 (a space) to 126, in thousandths of the em (seen 12-13 in 3.0.1.24371, probe p43-text-px:
        /// the width of each letter alone at the 35 template sizes from 0.005 to 0.038, in pixels over the pixel size, to the whole thousandth).
        /// A letter's advance in pixels is its size in pixels times this, over 1000, rounded to a sixty-fourth and then up to a whole pixel; a text is
        /// as wide as its letters' advances added up, but for the last letter, whose width is the unrounded size times this over 1000
        /// (seen at all 35 sizes: all 3,325 advances measured and the 3,325 widths alone, to 0.009 of a pixel).
        /// </summary>
        private static readonly int[] GameUnits =
        {
            261, 426, 640, 640, 556, 738, 852, 426, 322, 325, 640, 640, 257, 393, 257, 430, 640, 640, 640,
            640, 640, 640, 640, 640, 640, 640, 257, 257, 521, 640, 521, 532, 889, 767, 633, 670, 743, 550,
            469, 793, 791, 304, 290, 657, 552, 1003, 788, 856, 577, 855, 633, 580, 538, 752, 655, 1002, 722,
            638, 654, 333, 374, 328, 521, 521, 521, 545, 588, 521, 624, 582, 333, 619, 589, 256, 254, 528,
            252, 926, 593, 631, 627, 625, 349, 467, 347, 589, 568, 833, 552, 561, 517, 333, 521, 333, 695,
        };

        /// <summary>
        /// The pairs of letters the game's font draws closer than their advances say (seen 12-13, probe p43-text-kerning at 16 pixels and p43-text-px at
        /// 16, 24, 32, 40 and 51: every ordered pair of ASCII 32 to 126; 225 of the 9,025 pairs), by the first letter's advance: the game adds the kerning, in
        /// thousandths of the em, to the first letter's advance before it rounds, so the kerning in pixels is the difference of the two rounded advances. The value is the middle of the
        /// thousandths that fit the five sizes (up to 19 wide: where a size not measured falls inside, a pair can be a pixel off). Six characters each, the two letters,
        /// a sign and three digits, as in "AV-062".
        /// </summary>
        private const string GameKerning = ",1-086-T-041-V-030-W-019-Y-064.1-08601-08407-0431,-0751.-07510-07511-13512-08413-11014-09515-09516-09517-12318-08419-09521-10427-06831-10437-06841-09547-06851-10457-06861-10467-0757,-0957.-09571-09572-06173-06174-09575-04976-06877-04978-0437:-08481-07587-04391-07594-03697-043AC-054AG-054AO-054AQ-054AT-045AU-054AV-073AW-073AY-073Ac-032Ad-032Ae-032Ag-054Ao-032Aq-032At-032Au-032Av-054Aw-045Ay-060BA-042BV-036BW-036BY-054DY-062F,-066F.-066FA-066Fa-048Fr-035Fu-041K--053KC-053KG-053KO-053Ke-041Ko-041Ky-078LT-069LV-079LW-069LY-108Ly-057OA-048OX-048OY-060P,-104P--032P.-104PA-082PJ-021Pa-050Pe-041Po-041R--036RC-029RG-029RO-029RT-017RU-029RV-047RW-054RY-054Re-017Ro-017Ru-017Ry-017SA-035T,-055T--043T.-055T:-069T;-065TA-043Ta-075Tc-069Te-065Tg-094To-069Tr-065Ts-065Tu-065Tv-065Tw-065Ty-065Um-004Un-004Ur-004V,-069V.-064V:-039V;-039VA-076VG-039VO-039Va-058Ve-051Vg-064Vo-051W,-048W--012W.-048W:-038W;-038WA-063WC-012WG-012WO-012WS-012Wa-043We-038Wg-056Wi-012Wo-038Wr-012Wu-012X--051XC-051XO-051XQ-051Xe-051Xo-041Xu-035Xy-069Y,-082Y--066Y.-082Y:-082Y;-082YA-073YC-052YG-052YO-052YS-022Ya-082Ye-082Yg-102Yo-082Yp-047Yu-052Yv-022Zv-050Zy-057bv-032by-032ev-026ew-026ey-032fa-027hy-033k--045ke-033kg-045ko-033nT-066nv-037ny-037oT-066ot-015ov-034ow-015ox-027oy-034pt-011py-030r,-043r.-043v,-051v.-051va-032vc-023ve-023vg-032vo-023vs-012w,-045w.-045wa-025wg-025";

        /// <summary>The two pairs that are a pixel wider in every size from 16 to 51 pixels, kept in pixels (seen 12-13): "1l" and "l1", four characters each, the two letters, a sign and the pixels.</summary>
        private const string GamePixelKerning = "1l+1l1+1";

        /// <summary>How much more than its drawn width a line may hold before the game breaks it, in multiples of the em (seen 12-12 and 12-13): "aaaaa", drawn 2.825 high, fit a frame of 2.805 and one of 2.8, and "aaaaa aaaaa", drawn 5.983, did not fit one of 5.902, so the slack is between 0.025 and 0.081. 0.05 is the middle of that; where it lies within is not seen.</summary>
        private const float WrapSlack = 0.05f;

        /// <summary>The kerning in thousandths of the em for each ordered pair of letters 32 to 126, by (first - 32) * 95 + (second - 32), read from GameKerning once.</summary>
        private static readonly float[] kerning = Kerning(GameKerning, 6, 3);

        /// <summary>The kerning in pixels of the pairs that have it as a pixel, by the same index.</summary>
        private static readonly float[] kernPixels = Kerning(GamePixelKerning, 4, 1);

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

        /// <summary>A letter's width in multiples of the text's height in a font given to Register: its entry, or the font's unlisted width.</summary>
        internal static float WidthOf(string font, string letter)
        {
            var key = font.ToLowerInvariant();
            if (!tables.ContainsKey(key))
            {
                return UnlistedWidth;
            }

            return tables[key].ContainsKey(letter) ? tables[key][letter] : unlisted[key];
        }

        private static float[] Kerning(string source, int size, int digits)
        {
            var table = new float[95 * 95];
            for (var i = 0; i + size <= source.Length; i += size)
            {
                var amount = 0;
                for (var d = 0; d < digits; d++)
                {
                    amount = (amount * 10) + (int)source[i + 3 + d] - 48;
                }

                table[(((int)source[i] - 32) * 95) + (int)source[i + 1] - 32] = source[i + 2] == '-' ? -amount : amount;
            }

            return table;
        }

        /// <summary>The size in whole pixels the game draws a text height at: the height over a pixel, rounded; at least 1.</summary>
        internal static int Pixels(float height)
        {
            var pixels = (int)((height / Pixel) + 0.5f);
            return pixels < 1 ? 1 : pixels;
        }

        /// <summary>A letter's advance in whole pixels at a size: its thousandths of the em times the size in pixels, rounded to a sixty-fourth of a pixel and then up (seen 12-13: no letter of the 3,325 measured differs). Whole numbers all the way but the last division, so the Lua of a map and the .NET one agree.</summary>
        internal static float Advance(int units, int pixels)
        {
            var sixtyFourths = Math.Floor(((units * pixels * 64.0f) + 500.0f) / 1000.0f);
            return (float)Math.Ceiling(sixtyFourths / 64.0f);
        }

        /// <summary>The em the game draws a text height at: the height rounded to a whole number of pixels, for the game's font (a font given to Register takes the height as it is).</summary>
        internal static float Em(string font, float height)
        {
            if (tables.ContainsKey(font.ToLowerInvariant()))
            {
                return height;
            }

            return Pixels(height) * Pixel;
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

            /// <summary>The letter's thousandths of the em in the game's font (0 for a font given to Register).</summary>
            internal int Units;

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

        /// <summary>How much wider the atom before is drawn for the letter that follows it, in screen units: in the game's font the difference of its advance with and without the pair's kerning, and the pair's pixels; 0 when that is not a letter, or the font is a registered one.</summary>
        private static float KernAfter(List<Atom> atoms, int code, string font, int pixels, float unit)
        {
            if (atoms.Count == 0 || code < 32 || code > 126 || tables.ContainsKey(font.ToLowerInvariant()))
            {
                return 0.0f;
            }

            var before = atoms[atoms.Count - 1];
            if (before.Code < 32)
            {
                return 0.0f;
            }

            var at = ((before.Code - 32) * 95) + code - 32;
            var wider = Advance(before.Units + (int)kerning[at], pixels) - Advance(before.Units, pixels) + kernPixels[at];
            return wider * unit;
        }

        /// <summary>A letter's atom: in the game's font its advance in pixels at the size (the text height over a pixel, rounded, the font taken at 64 pixels at most and its widths scaled from there) with the trail that makes the last letter its unrounded size; in a registered font its width times the height.</summary>
        private static Atom Letter(List<Atom> atoms, string raw, int code, string font, float height)
        {
            var atom = new Atom { Raw = raw, Code = code, Kind = raw == " " ? 1 : 0 };
            if (tables.ContainsKey(font.ToLowerInvariant()))
            {
                atom.Width = WidthOf(font, raw) * height;
                return atom;
            }

            var size = Pixels(height);
            var pixels = Math.Min(size, MaxPixels);
            var unit = Pixel * size / pixels;
            var units = code >= 32 && code <= 126 ? GameUnits[code - 32] : (int)(UnlistedWidth * 1000.0f);
            var advance = Advance(units, pixels);
            atom.Units = units;
            atom.Width = advance * unit;
            atom.Trail = (advance - (units * pixels / 1000.0f)) * unit;
            atom.Kern = KernAfter(atoms, code, font, pixels, unit);
            return atom;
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
                    var bar = Letter(atoms, "|", 124, font, height);
                    bar.Raw = "||";
                    atoms.Add(bar);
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
                    atoms.Add(Letter(atoms, c, (int)text[i], font, height));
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
