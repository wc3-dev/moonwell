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

        /// <summary>An accent on the first letter of a pair keeps the base pair's kerning (A-ring, A-grave and A-acute before V, A-diaeresis before W as AV and AW); an accent on the second letter drops it (T o-diaeresis is the plain sum, 3 pixels wider than To at 40, 4 at 64).</summary>
        public static void Latin1Kerning(FakeWorld world)
        {
            Window();
            var heights = new[] { Px40, Px64 };
            var sizes = new[] { 40, 64 };
            for (var h = 0; h < 2; h++)
            {
                Expect.Near(Pixels("AV", heights[h]), Pixels("\u00C5V", heights[h]), "A-ring V is as wide as AV at " + sizes[h] + " pixels");
                Expect.Near(Pixels("AV", heights[h]), Pixels("\u00C0V", heights[h]), "A-grave V is as wide as AV");
                Expect.Near(Pixels("AV", heights[h]), Pixels("\u00C1V", heights[h]), "A-acute V is as wide as AV");
                Expect.Near(Pixels("AW", heights[h]), Pixels("\u00C4W", heights[h]), "A-diaeresis W is as wide as AW");
                var plain = TextMetrics.Advance(TextMetrics.UnitsOf(84), sizes[h]) + Alone(631, sizes[h]);
                Expect.Near(plain, Pixels("T\u00F6", heights[h]), "T o-diaeresis is the sum of the letters at " + sizes[h] + " pixels");
                Expect.Near(Pixels("To", heights[h]) + (h == 0 ? 3.0f : 4.0f), Pixels("T\u00F6", heights[h]), "and wider than To, which kerns");
                Expect.Near(Pixels("Te", heights[h]) + (h == 0 ? 3.0f : 4.0f), Pixels("T\u00E9", heights[h]), "T e-acute is wider than Te by the kerning");
                Expect.True(Pixels("\u00C5V", heights[h]) < Pixels("A", heights[h]) + Pixels("V", heights[h]) - 2.0f, "the kerned pair is narrower than the two letters");
            }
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
