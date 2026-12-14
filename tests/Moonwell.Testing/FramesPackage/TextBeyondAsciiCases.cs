using System;

namespace Moonwell.Testing
{
    /// <summary>
    /// Text beyond ASCII, as the game drew it (12-14, Warcraft III 3.0.1.24371, probes p051lat and p051mc, hidden, a window 1000 high): the font is Windows-1252's, every accented letter of it as wide as its base letter, a character with no glyph (Cyrillic, CJK, the euro sign,
    /// most of Latin Extended-A) no width at all. A letter is one code point whether the runtime holds it as UTF-16 or as the UTF-8 bytes of the game's Lua, so the cases run on both sides and must give the same widths. The characters are written as escapes.
    /// </summary>
    public static class TextBeyondAsciiCases
    {
        private const float Px40 = 0.024f;

        private const float Px64 = 0.0385f;

        private static float Pixels(string text, float height)
        {
            return TextMetrics.Measure(text, "", height, 0.0f).X / (0.6f / 1000.0f);
        }

        private static void Window()
        {
            FrameCases.Installed();
            TextMetrics.ScreenHeight = 1000;
        }

        /// <summary>A letter alone is as wide as the drawn width of its thousandths of the em at the size in pixels.</summary>
        private static float Alone(int units, int pixels)
        {
            return TextMetrics.Drawn(units, pixels);
        }

        /// <summary>An accented letter is as wide as its base letter (å as a at 40 and 64 pixels, 22 and 35 pixels of advance), and a word of Latin-1 letters is the sum of the measured advances, the last letter's width drawn alone.</summary>
        public static void Latin1Widths(FakeWorld world)
        {
            Window();
            var heights = new[] { Px40, Px64 };
            var sizes = new[] { 40, 64 };
            for (var h = 0; h < 2; h++)
            {
                Expect.Near(Pixels("a", heights[h]), Pixels("\u00E5", heights[h]), "a-ring is as wide as a at " + sizes[h] + " pixels");
                Expect.Near(Pixels("aa", heights[h]), Pixels("\u00E5\u00E4", heights[h]), "a-ring and a-diaeresis are as wide as aa");
                Expect.Near(Pixels("A", heights[h]), Pixels("\u00C5", heights[h]), "A-ring is as wide as A");
                Expect.Near(Pixels("o", heights[h]), Pixels("\u00F6", heights[h]), "o-diaeresis is as wide as o");
                Expect.Near(Pixels("e", heights[h]), Pixels("\u00E9", heights[h]), "e-acute is as wide as e");
                Expect.Near(Pixels(" ", heights[h]), Pixels("\u00A0", heights[h]), "the no-break space is as wide as the space");

                // A-ring, a-diaeresis, o-diaeresis, e-acute, u-diaeresis (advances 31, 22, 26, 24, 24 at 40 pixels; 50, 35, 41, 38, 38 at 64), then sharp s alone.
                var advances = h == 0 ? 127.0f : 202.0f;
                Expect.Near(advances + Alone(596, sizes[h]), Pixels("\u00C5\u00E4\u00F6\u00E9\u00FC\u00DF", heights[h]), "a word of Latin-1 letters at " + sizes[h] + " pixels is the sum of the measured advances");
                Expect.Near(Alone(596, sizes[h]), Pixels("\u00DF", heights[h]), "sharp s has a width of its own, 596 thousandths");
                Expect.Near(Alone(992, sizes[h]), Pixels("\u00C6", heights[h]), "AE has a width of its own, 992 thousandths");
                Expect.Near(Alone(563, sizes[h]), Pixels("\u00A3", heights[h]), "the pound sign: 563 thousandths");
                Expect.Near(Alone(770, sizes[h]), Pixels("\u2026", heights[h]), "the ellipsis: 770 thousandths");
                Expect.Near(Alone(494, sizes[h]), Pixels("\u2013", heights[h]), "the en dash: 494 thousandths");
                Expect.Near(Alone(845, sizes[h]), Pixels("\u2014", heights[h]), "the em dash: 845 thousandths");
                Expect.Near(Alone(820, sizes[h]), Pixels("\u2122", heights[h]), "the trade mark: 820 thousandths");
                Expect.Near(Alone(1118, sizes[h]), Pixels("\u0152", heights[h]), "OE: 1118 thousandths");
                Expect.Near(Alone(467, sizes[h]), Pixels("\u0161", heights[h]), "s with caron is as wide as s");
            }

            Expect.Equal(767, TextMetrics.UnitsOf(0xC5), "A-ring at 767 thousandths");
            Expect.Equal(261, TextMetrics.UnitsOf(0xA0), "the no-break space, the first of the 96, as the space");
            Expect.Equal(561, TextMetrics.UnitsOf(0xFF), "y-diaeresis, the last of the 96, as y");
        }

        /// <summary>The glyphs the font file has that none of the 241 characters was measured at have its advances (U+0192 f with hook 584, U+03C0 pi 549, U+2030 per mille 1086 thousandths of the em), as all 215 that were measured have; not seen in the game.</summary>
        public static void FontFileGlyphs(FakeWorld world)
        {
            Window();
            var heights = new[] { Px40, Px64 };
            var sizes = new[] { 40, 64 };
            for (var h = 0; h < 2; h++)
            {
                Expect.Near(Alone(584, sizes[h]), Pixels("\u0192", heights[h]), "f with hook at " + sizes[h] + " pixels");
                Expect.Near(Alone(549, sizes[h]), Pixels("\u03C0", heights[h]), "pi at " + sizes[h] + " pixels");
                Expect.Near(Alone(1086, sizes[h]), Pixels("\u2030", heights[h]), "per mille at " + sizes[h] + " pixels");
            }

            Expect.Equal(584, TextMetrics.UnitsOf(0x192), "f with hook, from the font file");
            Expect.Equal(580, TextMetrics.UnitsOf(0xF002), "the last private-use glyph");
        }
        /// <summary>A character with no glyph in the game's font has no width and no advance: Cyrillic, CJK, the euro sign and the Latin Extended-A letters the font lacks; one the font was never measured at is 0 too.</summary>
        public static void NoGlyphNoWidth(FakeWorld world)
        {
            Window();
            var none = new[] { "\u0416", "\u0434", "\u4E2D", "\u65E5", "\u20AC", "\u0100", "\u0101", "\u017F", "\u2032", "\uD83D\uDE00" };
            var heights = new[] { Px40, Px64 };
            for (var h = 0; h < 2; h++)
            {
                for (var i = 0; i < none.Length; i++)
                {
                    Expect.Near(0.0f, Pixels(none[i], heights[h]), "character " + i + " of the ones with no glyph has no width");
                    Expect.Near(Pixels("aa", heights[h]), Pixels("a" + none[i] + "a", heights[h]), "and no advance between two letters");
                }

                Expect.Near(Pixels("aa", heights[h]), Pixels("a\u4E2D\u65E5\u0416a", heights[h]), "several of them in a row");
            }

            Expect.Equal(0, TextMetrics.UnitsOf(0x416), "Cyrillic Zhe has no width");
            Expect.Equal(0, TextMetrics.UnitsOf(0x20AC), "the euro sign has none");
            Expect.Equal(0, TextMetrics.UnitsOf(0x1F600), "a code point beyond the BMP has none");
        }

        /// <summary>The width of a text in the game, from the p051v probe (12-14, a window 1000 high): at 40 pixels and at 64. Within 0.15 of a pixel, as the long texts are; a pair kerned or not is a whole pixel or more.</summary>
        private static void Game(string text, float at40, float at64, string what)
        {
            Expect.True(Math.Abs(Pixels(text, Px40) - at40) < 0.15f, what + " at 40 pixels: the game drew " + at40 + ", this gives " + Pixels(text, Px40));
            Expect.True(Math.Abs(Pixels(text, Px64) - at64) < 0.15f, what + " at 64 pixels: the game drew " + at64 + ", this gives " + Pixels(text, Px64));
        }

        /// <summary>
        /// The kerning of a pair with an accented letter is the font's own pair by pair, not a rule (12-14, p051v): of the capitals that start a pair O-grave, O-acute, O-tilde, O-diaeresis, U-acute, U-diaeresis, A-ring, A-grave and A-diaeresis kern as their bases
        /// but O-circumflex, U-grave, U-circumflex, Y-acute, Y-diaeresis, S-caron, Z-caron, C-cedilla and N-tilde do not, and O-slash kerns as O; of the lower-case ones a-grave, a-acute, e-acute, o-diaeresis and a-ring kern and o-circumflex, y-acute,
        /// y-diaeresis, n-tilde and a-tilde do not; an accented second letter keeps the kerning (g a-ring, r o-diaeresis, T O-acute, V A-diaeresis) or loses it (T o-diaeresis, T e-acute, Y e-acute, A y-diaeresis, A Y-acute).
        /// </summary>
        public static void Latin1Kerning(FakeWorld world)
        {
            Window();

            // An accented capital first: kerned as its base (the same width as OT, AV, AW, OA)
            Game("\u00D2T", 55.529f, 89.460f, "O-grave T is as wide as OT");
            Game("\u00D6T", 55.529f, 89.460f, "O-diaeresis T is as wide as OT");
            Game("\u00C5V", 54.217f, 86.944f, "A-ring V is as wide as AV");
            Game("\u00D8A", 63.703f, 101.119f, "O-slash A kerns as OA");

            // and not kerned: a pixel or more wider than its base
            Game("\u00D4W", 75.097f, 119.155f, "O-circumflex W does not kern, 2 pixels wider than OW");
            Game("\u00DDA", 56.702f, 90.116f, "Y-acute A does not kern, 3 and 4 pixels wider than YA");
            Game("\u0160T", 45.527f, 72.456f, "S-caron T does not kern");
            Game("\u00D9n", 54.732f, 86.975f, "U-grave n does not kern");
            Game("\u00C7O", 61.250f, 97.806f, "C-cedilla O does not kern: a pixel wider than CO at 64 pixels (the kerning of CO is under a pixel at 40)");

            // A lower-case accented first letter
            Game("\u00E0v", 43.730f, 69.377f, "a-grave v is as wide as av");
            Game("\u00F6y", 46.449f, 74.925f, "o-diaeresis y kerns as oy");
            Game("\u00F4v", 48.731f, 77.379f, "o-circumflex v does not kern, 2 pixels wider than ov");
            Game("\u00FDo", 48.246f, 76.410f, "y-acute o does not kern, a pixel wider than yo");
            Game("\u00F1y", 46.449f, 73.925f, "n-tilde y does not kern, a pixel wider than ny");

            // An accented second letter
            Game("g\u00E5", 45.808f, 73.894f, "g a-ring keeps the kerning of ga");
            Game("T\u00D3", 55.248f, 87.803f, "T O-acute keeps the kerning of TO");
            Game("V\u00C4", 54.701f, 87.115f, "V A-diaeresis keeps the kerning of VA");
            Game("T\u00F6", 47.246f, 75.409f, "T o-diaeresis does not kern: 3 pixels wider than To");
            Game("T\u00E9", 45.293f, 72.268f, "T e-acute does not kern");
            Game("A\u00FF", 53.451f, 85.928f, "A y-diaeresis does not kern");
            Game("A\u00DD", 56.530f, 90.851f, "A Y-acute does not kern");
        }

        /// <summary>Smorgasbord with its two accented letters: the g a-ring pair kerns, as the game draws it (256.017 pixels at 40, 406.039 at 64; without that pair it is 0.9 pixel wider).</summary>
        public static void Smorgasbord(FakeWorld world)
        {
            Window();
            Game("Sm\u00F6rg\u00E5sbord", 256.017f, 406.039f, "Smorgasbord with its umlaut and ring");
        }

        /// <summary>A tab has no width and does not break a pair's kerning (12-14, p051v): a tab between a and b is as wide as ab, and between A and V as wide as the kerned AV; a tab alone is 0 wide. The other control characters were not measured: they are taken to have no glyph either.</summary>
        public static void TabHasNoWidth(FakeWorld world)
        {
            Window();
            Game("a\tb", 45.527f, 72.643f, "a tab between a and b");
            Game("A\tV", 54.217f, 86.944f, "a tab between A and V keeps the kerning");
            Game("AV\tAV", 106.230f, 169.964f, "two kerned pairs with a tab between them");
            Game("\t", 0.0f, 0.0f, "a tab alone");
            Expect.Equal(0, TextMetrics.UnitsOf(9), "a tab has no advance");
            Expect.Equal(0, TextMetrics.UnitsOf(1), "a control character not measured is taken to have none either");
            Expect.Equal(0, TextMetrics.UnitsOf(127), "and the delete character");
        }

        /// <summary>A character with no glyph is skipped as if it were not there when the game looks for the letter a letter kerns with (12-14, p051v: A, U+0085, V is as wide as AV, and the same seen for U+0080 and U+009F).</summary>
        public static void NoGlyphKeepsKerning(FakeWorld world)
        {
            Window();
            Game("A\u0085V", 54.217f, 86.944f, "a character with no glyph between A and V");
            Game("A\u0080V", 54.217f, 86.944f, "U+0080 between A and V");
            Game("A\u009FV", 54.217f, 86.944f, "U+009F between A and V");
            Game("a\u0085b", 45.527f, 72.643f, "and between a and b, which do not kern");
        }
        /// <summary>A text with letters beyond ASCII wraps and is cut in whole letters, the same lines as the text with their ASCII twins: no line holds half a letter (in the game's Lua, half of its bytes), and a letter takes its width once, not once for each byte.</summary>
        public static void BeyondAsciiWraps(FakeWorld world)
        {
            Window();
            var ascii = "aaa eee aaa ccc";
            var accented = "\u00E5\u00E5\u00E5 \u00E9\u00E9\u00E9 \u00E5\u00E5\u00E5 \u00E7\u00E7\u00E7";
            var wide = Pixels("aaa eee", Px40) * 0.6f / 1000.0f;
            var plain = TextMetrics.Layout(ascii, "", Px40, wide);
            var latin = TextMetrics.Layout(accented, "", Px40, wide);
            Expect.True(plain.Count >= 2, "the text wraps");
            Expect.Equal(plain.Count, latin.Count, "the same number of lines");
            for (var i = 0; i < plain.Count; i++)
            {
                Expect.Near(plain[i].Width / (0.6f / 1000.0f), latin[i].Width / (0.6f / 1000.0f), "line " + i + " of the accented text is as wide as its twin's");
            }

            var again = TextMetrics.LayoutWidest(accented, "", Px40, wide);
            var raw = "";
            for (var i = 0; i < again.Count; i++)
            {
                raw += again[i].Raw;
            }

            Expect.Equal("\u00E5\u00E5\u00E5\u00E9\u00E9\u00E9\u00E5\u00E5\u00E5\u00E7\u00E7\u00E7", raw.Replace(" ", ""), "no letter is cut: the lines hold the letters whole");
            Expect.Equal(Cost("aaaa"), Cost("\u00E5\u00E5\u00E5\u00E5"), "a letter costs one advance each, whatever its bytes");
        }

        private static int Cost(string text)
        {
            return TextMetrics.Cost(text, "", Px40, false);
        }

        /// <summary>A font of the map's own is given its letters by character, not by char or byte.</summary>
        public static void BeyondAsciiRegister(FakeWorld world)
        {
            FrameCases.Installed();
            TextMetrics.Register("test-latin.ttf", "\u00E9a\u4E2D", new[] { 1.0f, 2.0f, 3.0f }, 5.0f);
            Expect.Near(3.0f, TextMetrics.Measure("\u00E9a", "test-latin.ttf", 1.0f, 0.0f).X, "e-acute is 1 and a is 2");
            Expect.Near(3.0f, TextMetrics.Measure("\u4E2D", "test-latin.ttf", 1.0f, 0.0f).X, "the third character of the table is 3");
            Expect.Near(5.0f, TextMetrics.Measure("\u00E8", "test-latin.ttf", 1.0f, 0.0f).X, "a letter the table lacks is the unlisted width");
        }
    }
}
