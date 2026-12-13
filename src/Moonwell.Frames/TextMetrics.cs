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

        /// <summary>The window's height the game's widths are worked out for, in pixels: the game draws a text at a whole number of the player's own pixels, a pixel being 0.6 of the game's height over the window's height (seen 12-13: the client window 1013 high drew 16 pixels for the text height 0.0095, 24 for 0.014, 32, 40 and 51 for 0.019, 0.0235 and 0.03). 1080, the commonest, unless a map sets it; set it once, before measuring, to the same value on every machine. Refused unless between 200 and 8640.</summary>
        public static int ScreenHeight
        {
            get { return screenHeight; }
            set
            {
                if (value >= 200 && value <= 8640)
                {
                    screenHeight = value;
                }
                else
                {
                    Errors.Refuse("TextMetrics.ScreenHeight", value + " is not between 200 and 8640: kept at " + screenHeight);
                }
            }
        }

        private static int screenHeight = 1080;

        /// <summary>
        /// The window height a test measured the game's widths in, when the game's own pixel was not exactly 0.6 over the client height (seen 12-14: 0.6 over 1013.25 in
        /// the 1900 by 1013 window the game made, 0.6 over 1056.75 in a client of 1057 the system clamped a window to, and exactly 0.6 over the client height, to 8 digits, in the 720 and 900
        /// high windows the runner set). 0 unless a test sets it; it replaces ScreenHeight in the pixel only, so that the numbers measured can be pinned to the digit. Not for a map: nothing in a
        /// map can know the game's own pixel more exactly than the window's height.
        /// </summary>
        internal static float ExactWindow;

        /// <summary>The heights of window common among players, in pixels; the widest measure counts the widest text over them and ScreenHeight.</summary>
        private static int[] CommonHeights()
        {
            return new[] { 720, 768, 900, 1080, 1200, 1440, 2160 };
        }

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
        /// The pairs of letters the game's font draws closer than their advances say (seen 12-14, probe p44-text-kern: every ordered pair of ASCII 32 to 126 but "|", at the 19 pixel sizes 7, 10, 11, 13, 14,
        /// 16, 17, 19, 20, 23, 24, 28, 30, 32, 36, 42, 46, 51 and 64 in two windows; 338 pairs kern at some size), by the first letter's advance: the game adds the kerning, in whole
        /// thousandths of the em, to the first letter's advance before it rounds, so the kerning in pixels is the difference of the two rounded advances. One whole number of thousandths fits all 19 sizes for 332 of the 340
        /// pairs that ever kern (6,432 of the 6,460 readings with the first letter's width at its table value; the value is the middle of the whole numbers that fit, 4 wide on average, up to 16). Six characters
        /// each, the two letters, a sign and three digits, as in "AV-062".
        /// </summary>
        private const string GameKerning = ",1-084-A-009-T-041-V-025-W-019-Y-065.1-08401-08104-00107-0451,-0721.-07210-07611-13512-08713-10914-09115-09516-09117-12718-08119-09721-10227-06431-10234-00737-06441-09547-07051-10254-00457-06461-10267-0767,-0977.-09771-09372-05873-05874-09175-04976-07077-04978-0457:-08181-07687-04291-07494-03697-042A--011AC-049AG-050AO-050AQ-050AT-046AU-055AV-078AW-075AY-075Aa-011Ac-029Ad-028Ae-028Ag-050Ao-028Aq-029At-036Au-028Av-055Aw-043Ay-059BA-042BO-006BV-038BW-035BY-051CH-008CK-008CO-015DA-054DJ-007DT-016DV-031DW-031DX-045DY-061F,-066F--005F.-066FA-072FO-021Fa-050Fe-028Fi-003Fj-001Fo-028Fr-036Fu-038GA-002GT-029GV-037GW-037GY-029JA-010K--053KC-053KG-053KO-053KT-010Ke-034Ko-034Ku-024Ky-081LC-014LG-019LO-017LT-074LU-019LV-080LW-070LY-101Lu-007Ly-056NA-014NC-004NG-008NO-008Na-014Ne-008No-008Nu-008OA-053OT-011OV-036OW-033OX-045OY-057P,-103P--032P.-103PA-081PJ-018Pa-050Pe-039Po-039R--038RC-029RG-029RO-029RT-015RU-029RV-047RW-051RY-051Re-025Ro-022Ru-010Ry-010SA-035ST-005SV-010SW-010SY-004St-016T,-056T--042T.-056T:-068T;-066TA-042TC-025TG-033TO-033TS-003Ta-072Tc-068Te-066Tg-087To-068Tr-062Ts-062Tu-066Tv-064Tw-062Ty-064Um-004Un-004Ur-004V,-069V--026V.-064V:-047V;-044VA-073VC-028VG-032VO-032VS-015Va-057Ve-051Vg-064Vi-006Vo-051Vr-026Vu-026W,-047W--009W.-044W:-036W;-036WA-063WC-019WG-019WO-019WS-009Wa-042We-036Wg-056Wi-009Wo-036Wr-019Wu-019X--045XC-045XO-049XQ-049Xa-007Xe-049Xo-045Xu-035Xy-067Y,-079Y--068Y.-079Y:-079Y;-079YA-070YC-052YG-052YO-052YS-024Ya-085Ye-079Yg-097Yi-009Yo-077Yp-047Yu-052Yv-024Zv-050Zy-050aj-004av-040aw-026ay-040bv-029bw-018by-035et-018ev-029ew-023ey-032fa-022fe-009fo-014ga-021ge-028hy-036k--040ka-009ke-032kg-050ko-032ku-009mp-003mv-033mw-020my-036nT-064nv-034nw-017ny-034oT-067ot-013ov-033ow-020ox-027oy-036pt-009py-032r,-042r--034r.-042ra-025rc-018rd-010re-010rg-010rh-003rk-003rl-003ro-010rq-018st-009te-008to-008v,-049v.-049v:-004v;-004va-027vc-023ve-021vg-027vo-022vs-009w,-042w.-042wa-025wc-017we-017wg-025wo-017ws-010xc-027xe-027xo-027xq-027y,-042y.-042y:-008ya-026yc-020ye-018yg-026yo-018ys-012";

        /// <summary>
        /// The readings the whole thousandths above do not give (12 of the 6,460 of the probe, and one of a text at 21 pixels): the pair, the size in pixels (two digits), a sign and the kerning in whole pixels the game drew, six characters each, as in "1119-2". They stand for
        /// that size only; a size between the measured ones takes the pair's thousandths. "11" is the one pair with many (8 of 20 sizes: the digit 1 beside itself is not the same as beside other digits).
        /// </summary>
        private const string GameKernExceptions = "1107+01111-11113-11117-11119-21121-21146-71164-97607+0KT17+0OA51-2Zy20-2vo11+0";

        /// <summary>The two pairs that are a pixel wider in every size from 7 to 64 pixels, kept in pixels (seen 12-13, 12-14): "1l" and "l1", four characters each, the two letters, a sign and the pixels.</summary>
        private const string GamePixelKerning = "1l+1l1+1";

        /// <summary>How much more than its drawn width a line may hold before the game breaks it, in multiples of the em (seen 12-12 and 12-13): "aaaaa", drawn 2.825 high, fit a frame of 2.805 and one of 2.8, and "aaaaa aaaaa", drawn 5.983, did not fit one of 5.902, so the slack is between 0.025 and 0.081. 0.05 is the middle of that; where it lies within is not seen.</summary>
        private const float WrapSlack = 0.05f;

        /// <summary>The kerning in thousandths of the em for each ordered pair of letters 32 to 126, by (first - 32) * 95 + (second - 32), read from GameKerning once.</summary>
        private static readonly float[] kerning = Kerning(GameKerning, 6, 3);

        /// <summary>The kerning in pixels of the pairs that have it as a pixel, by the same index.</summary>
        private static readonly float[] kernPixels = Kerning(GamePixelKerning, 4, 1);

        /// <summary>The kerning in pixels of the readings in GameKernExceptions, by pair index times 100 plus the size in pixels.</summary>
        private static readonly Dictionary<int, float> exceptions = Exceptions(GameKernExceptions);

        private static Dictionary<int, float> Exceptions(string source)
        {
            var table = new Dictionary<int, float>();
            for (var i = 0; i + 6 <= source.Length; i += 6)
            {
                var size = (((int)source[i + 2] - 48) * 10) + (int)source[i + 3] - 48;
                var amount = (int)source[i + 5] - 48;
                table[(((((int)source[i] - 32) * 95) + (int)source[i + 1] - 32) * 100) + size] = source[i + 4] == '-' ? -amount : amount;
            }

            return table;
        }

        /// <summary>Forgets the fonts given with Register, as the frames package is installed: register them in a component's OnGameStart, not before.</summary>
        internal static void Reset()
        {
            tables = new Dictionary<string, Dictionary<string, float>>();
            unlisted = new Dictionary<string, float>();
            screenHeight = 1080;
            ExactWindow = 0.0f;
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

        /// <summary>The size in whole pixels the game draws a text height at on a window of a height: the height over a pixel, rounded; at least 1.</summary>
        internal static int Pixels(float height, float window)
        {
            // A half rounds down (seen 12-14 at a window 900 high: 0.019 and 0.025 are 28.5 and 37.5 pixels and the game drew 28 and 37); the small amount keeps a half that a float works out a hair over.
            var pixels = (int)Math.Ceiling((height * window / 0.6f) - 0.5f - 0.0005f);
            return pixels < 1 ? 1 : pixels;
        }

        /// <summary>The window height the pixel is worked out from at a view: the view itself, or ExactWindow for ScreenHeight when a test gave one.</summary>
        private static float WindowOf(int view)
        {
            return ExactWindow > 0.0f && view == screenHeight ? ExactWindow : view;
        }

        /// <summary>A letter's advance in whole pixels at a size: its thousandths of the em times the size in pixels, rounded to a sixty-fourth of a pixel and then up (seen 12-13: no letter of the 3,325 measured differs). Whole numbers all the way but the last division, so the Lua of a map and the .NET one agree.</summary>
        internal static float Advance(int units, int pixels)
        {
            return (float)Math.Ceiling(Drawn(units, pixels));
        }

        /// <summary>A letter's width in pixels at a size, to a sixty-fourth of a pixel: the width the game draws a letter alone, or the last letter of a text, at (seen 12-14, probe p44-text-units: 760 widths at 8 sizes and 24 more at 720 and 900, every one, exact in sixty-fourths).</summary>
        internal static float Drawn(int units, int pixels)
        {
            return (float)Math.Floor(((units * pixels * 64.0f) + 500.0f) / 1000.0f) / 64.0f;
        }

        /// <summary>A piece of a text: a letter, a space, a colour code (|cAARRGGBB or |r, no width) or a line break.</summary>
        private sealed class Atom
        {
            internal string Raw = "";

            /// <summary>The letter as the font's table has it ("|" for a drawn bar).</summary>
            internal string Letter = "";

            /// <summary>The letter's code (32 to 126), or -1 for anything else: the key of its kerning.</summary>
            internal int Code = -1;

            /// <summary>0 for a letter, 1 a space, 2 a colour code, 3 a line break.</summary>
            internal int Kind;
        }

        /// <summary>
        /// What each atom is drawn as at each window height counted (the views), in screen units, one flat array each so a text makes three
        /// of them, not three for each letter: the advance, how far the last letter on a line draws short of it (its trail), and how much wider
        /// the atom is drawn after the atom before it (a kerned pair). Atom i at view v is at i * Views + v.
        /// </summary>
        private sealed class Pass
        {
            internal int Views;

            /// <summary>How many letter advances were worked out (a pair's kerning works out two more): what the cost grows with.</summary>
            internal int Advances;

            internal float[] Advance = new float[0];

            internal float[] Trail = new float[0];

            internal float[] Kern = new float[0];

            /// <summary>How much more than its drawn width a line may hold at each view, before the game breaks it.</summary>
            internal float[] Slack = new float[0];
        }

        /// <summary>One line of a text laid out: its words with their codes, its width, and the colour code in force where it starts, which the text over it must be given again if the line is shown alone.</summary>
        internal sealed class TextLine
        {
            internal string Raw = "";

            internal float Width;

            internal string Code = "";
        }

        /// <summary>The window heights a layout counts: the one ScreenHeight, or with <c>widest</c> the common ones and ScreenHeight too; a font given to Register has no pixels, so one view.</summary>
        private static int[] Views(string font, bool widest)
        {
            if (!widest || tables.ContainsKey(font.ToLowerInvariant()))
            {
                return new[] { screenHeight };
            }

            var common = CommonHeights();
            var present = false;
            for (var i = 0; i < common.Length; i++)
            {
                present = present || common[i] == screenHeight;
            }

            var views = new int[present ? common.Length : common.Length + 1];
            for (var i = 0; i < common.Length; i++)
            {
                views[i] = common[i];
            }

            if (!present)
            {
                views[common.Length] = screenHeight;
            }

            return views;
        }

        /// <summary>The kerning of a pair in the game's font at a size, in pixels: the difference of the first letter's advance with and without the pair's thousandths, and the pair's own pixels; 0 for most pairs, with no advance worked out for them.</summary>
        private static float KernPixels(Atom before, Atom now, int pixels)
        {
            if (before.Code < 32 || now.Code < 32 || before.Code > 126 || now.Code > 126)
            {
                return 0.0f;
            }

            var at = ((before.Code - 32) * 95) + now.Code - 32;
            if (exceptions.ContainsKey((at * 100) + pixels))
            {
                return exceptions[(at * 100) + pixels];
            }

            if (kerning[at] == 0.0f && kernPixels[at] == 0.0f)
            {
                return 0.0f;
            }

            var units = GameUnits[before.Code - 32];
            return Advance(units + (int)kerning[at], pixels) - Advance(units, pixels) + kernPixels[at];
        }

        /// <summary>Works out every atom's advance, trail and kerning at every view: in the game's font its size in pixels at the window height (the text height over a pixel, rounded, the font taken at 64 pixels at most and its widths scaled from there), in a registered font its width times the height.</summary>
        private static Pass Work(List<Atom> atoms, string font, float height, int[] views)
        {
            var pass = new Pass { Views = views.Length };
            var count = atoms.Count * views.Length;
            pass.Advance = new float[count];
            pass.Trail = new float[count];
            pass.Kern = new float[count];
            pass.Slack = new float[views.Length];
            var registered = tables.ContainsKey(font.ToLowerInvariant());
            for (var v = 0; v < views.Length; v++)
            {
                var window = WindowOf(views[v]);
                var size = Pixels(height, window);
                var pixels = Math.Min(size, MaxPixels);
                var unit = 0.6f / window * size / pixels;
                pass.Slack[v] = registered ? WrapSlack * height : WrapSlack * size * 0.6f / window;
                for (var i = 0; i < atoms.Count; i++)
                {
                    var atom = atoms[i];
                    if (atom.Kind > 1)
                    {
                        continue;
                    }

                    var at = (i * views.Length) + v;
                    if (registered)
                    {
                        pass.Advance[at] = WidthOf(font, atom.Letter) * height;
                        continue;
                    }

                    var units = atom.Code >= 32 && atom.Code <= 126 ? GameUnits[atom.Code - 32] : (int)(UnlistedWidth * 1000.0f);
                    var advance = Advance(units, pixels);
                    pass.Advances++;
                    pass.Advance[at] = advance * unit;
                    pass.Trail[at] = (advance - Drawn(units, pixels)) * unit;
                    if (i > 0 && atoms[i - 1].Kind <= 1)
                    {
                        pass.Kern[at] = KernPixels(atoms[i - 1], atom, pixels) * unit;
                    }
                }
            }

            return pass;
        }

        private static List<Atom> Atoms(string text)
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
                    atoms.Add(new Atom { Raw = "||", Letter = "|", Code = 124 });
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
                    atoms.Add(new Atom { Raw = c, Letter = c, Code = (int)text[i], Kind = c == " " ? 1 : 0 });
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
        /// "_aaaaa" too narrow for the word is the space alone and then the word. An empty text has no lines. The game's font is laid out as the game draws it on a window ScreenHeight high.
        /// </summary>
        internal static List<TextLine> Layout(string text, string font, float height, float maxWidth)
        {
            return Lay(text, font, height, maxWidth, false);
        }

        /// <summary>The same layout for every window height in the common ones and ScreenHeight at once: a line breaks where it would at any of them, so every line fits the width at all of them, and a line's width is its widest.</summary>
        internal static List<TextLine> LayoutWidest(string text, string font, float height, float maxWidth)
        {
            return Lay(text, font, height, maxWidth, true);
        }

        private static List<TextLine> Lay(string text, string font, float height, float maxWidth, bool widest)
        {
            var atoms = Atoms(text);
            var lines = new List<TextLine>();
            if (atoms.Count == 0)
            {
                return lines;
            }

            var pass = Work(atoms, font, height, Views(font, widest));
            var width = new float[pass.Views];
            var code = "";
            var running = "";
            var before = new List<string>();
            var start = 0;
            var breakAt = -1;
            var skipping = false;
            for (var i = 0; i <= atoms.Count; i++)
            {
                if (i == atoms.Count || atoms[i].Kind == 3)
                {
                    if (!(skipping && start >= i))
                    {
                        lines.Add(Make(atoms, pass, start, i, code));
                    }

                    code = running;
                    start = i + 1;
                    Clear(width);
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

                while (maxWidth > 0.0f && width[0] > 0.0f && Passes(pass, width, i, i > start, maxWidth))
                {
                    if (breakAt >= 0)
                    {
                        var onlySpaces = true;
                        for (var j = start; j < breakAt; j++)
                        {
                            onlySpaces = onlySpaces && atoms[j].Kind != 0;
                        }

                        lines.Add(Make(atoms, pass, start, onlySpaces ? breakAt + 1 : breakAt, code));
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
                            Clear(width);
                            skipping = true;
                            code = running;
                            break;
                        }

                        Sum(pass, width, start, i);
                    }
                    else
                    {
                        lines.Add(Make(atoms, pass, start, i, code));
                        code = running;
                        start = i;
                        Clear(width);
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

                for (var v = 0; v < pass.Views; v++)
                {
                    width[v] += pass.Advance[(i * pass.Views) + v] + (i > start ? pass.Kern[(i * pass.Views) + v] : 0.0f);
                }
            }

            return lines;
        }

        private static void Clear(float[] width)
        {
            for (var v = 0; v < width.Length; v++)
            {
                width[v] = 0.0f;
            }
        }

        /// <summary>Whether adding atom i to the line, which is <c>width</c> wide at each view, passes the width at any view (the kerning with the atom before counts when the line has one).</summary>
        private static bool Passes(Pass pass, float[] width, int i, bool kerned, float maxWidth)
        {
            for (var v = 0; v < pass.Views; v++)
            {
                var at = (i * pass.Views) + v;
                if (width[v] + pass.Advance[at] + (kerned ? pass.Kern[at] : 0.0f) - pass.Trail[at] > maxWidth + pass.Slack[v] + 0.00001f)
                {
                    return true;
                }
            }

            return false;
        }

        private static TextLine Make(List<Atom> atoms, Pass pass, int start, int end, string code)
        {
            var line = new TextLine { Code = code };
            for (var i = start; i < end; i++)
            {
                line.Raw += atoms[i].Raw;
            }

            var widths = new float[pass.Views];
            Sum(pass, widths, start, end);
            var last = -1;
            for (var i = start; i < end; i++)
            {
                if (atoms[i].Kind != 2)
                {
                    last = i;
                }
            }

            for (var v = 0; v < pass.Views; v++)
            {
                var trail = last >= 0 ? pass.Trail[(last * pass.Views) + v] : 0.0f;
                line.Width = Math.Max(line.Width, widths[v] - trail);
            }

            return line;
        }

        /// <summary>The advances of atoms start to end less one, with their kerning, at each view, into <c>width</c>.</summary>
        private static void Sum(Pass pass, float[] width, int start, int end)
        {
            Clear(width);
            for (var i = start; i < end; i++)
            {
                for (var v = 0; v < pass.Views; v++)
                {
                    width[v] += pass.Advance[(i * pass.Views) + v] + (i > start ? pass.Kern[(i * pass.Views) + v] : 0.0f);
                }
            }
        }

        /// <summary>A text's size at a font and text height: the widest line, and the lines' count times the line's height; wrapped at <c>maxWidth</c> when it is above 0. An empty text is 0 by 0. As the game draws it on a window ScreenHeight high.</summary>
        internal static Vector2 Measure(string text, string font, float height, float maxWidth)
        {
            return Size(Layout(text, font, height, maxWidth), height);
        }

        /// <summary>The size a text needs on any window of the common heights and ScreenHeight: its widest line over them, and the lines' count of the layout that fits all of them, wrapped at <c>maxWidth</c> when it is above 0.</summary>
        internal static Vector2 MeasureWidest(string text, string font, float height, float maxWidth)
        {
            return Size(LayoutWidest(text, font, height, maxWidth), height);
        }

        /// <summary>How many letter advances a layout of a text works out, one for each letter at each window height it counts: what the cases pin to keep the cost linear in the letters and the heights.</summary>
        internal static int Cost(string text, string font, float height, bool widest)
        {
            var atoms = Atoms(text);
            return Work(atoms, font, height, Views(font, widest)).Advances;
        }

        private static Vector2 Size(List<TextLine> lines, float height)
        {
            var widest = 0.0f;
            for (var i = 0; i < lines.Count; i++)
            {
                widest = Math.Max(widest, lines[i].Width);
            }

            return new Vector2(widest, lines.Count * height * LineSpacing);
        }
    }
}
