namespace Moonwell.Testing
{
    /// <summary>Cases that check measuring text, fitting tooltips to it, and a label's overflow.</summary>
    public static class TextFitCases
    {
        private const string Font = "test-fit.ttf";

        private const int Wheel = 6;

        /// <summary>The line height the game reads for its default text, 0.009375, which the probes' widths are in; the label's own text height 0.0095 draws on the same pixel size.</summary>
        private const float GameHeight = 0.009375f;

        private const float LabelHeight = 0.0095f;

        /// <summary>The window height the probes' widths were measured in (the client area, 12-13): the cases that pin them set TextMetrics.ScreenHeight to it; the next case's FrameCases.Installed puts it back.</summary>
        private const int MeasuredWindow = 1013;

        /// <summary>
        /// Sets the window the probes of 12-13 measured: the client 1013 high, in which the game's pixel was 0.6 over 1013.25 (seen 12-13, probe p44-text-units, 760 widths of one pixel to 8 digits).
        /// </summary>
        private static void Measured()
        {
            TextMetrics.ScreenHeight = MeasuredWindow;
            TextMetrics.ExactWindow = 1013.25f;
        }

        /// <summary>A text's width in the game's font at a label's text height, in multiples of the game's line height 0.009375 as the probes print it.</summary>
        private static float Wide(string text)
        {
            return TextMetrics.Measure(text, "", LabelHeight, 0.0f).X / GameHeight;
        }

        /// <summary>A test font whose letters a to j and the space are half a text height wide and the rest, listed or not, a whole one.</summary>
        private static Label Plain()
        {
            TextMetrics.Register(Font, "abcdefghij ", new[] { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f }, 1.0f);
            return new Label { Font = Font, Size = 12 };
        }

        /// <summary>Label.Measure adds up the letters of the label's font at its text height: the widest line by the lines' count times a line, with colour codes and the empty text taking no room.</summary>
        public static void Measure(FakeWorld world)
        {
            FrameCases.Installed();
            var label = Plain();
            var h = label.FontHeight();
            var one = label.Measure("aaaa");
            Expect.Near(2.0f * h, one.X, "four half-height letters");
            Expect.Near(h * TextMetrics.LineSpacing, one.Y, "one line");
            var two = label.Measure("aa\nbbbbbb|nc");
            Expect.Near(3.0f * h, two.X, "the widest line: six letters");
            Expect.Near(3.0f * h * TextMetrics.LineSpacing, two.Y, "three lines, a newline or |n each");
            Expect.Near(1.0f * h, label.Measure("|cffff0000aa|r").X, "colour codes take no room");
            Expect.Near(1.5f * h, label.Measure("aZ").X, "a letter not listed is a whole height");
            Expect.Near(0.0f, label.Measure("").X + label.Measure("").Y, "no text, no size");
            label.Scale = 2.0f;
            Expect.Near(4.0f * h, label.Measure("aaaa").X, "Scale makes the text bigger");
        }

        /// <summary>Measure with a width wraps at the last space before a letter, or a word's following space, passes it, or in the word when there is none; the game's font as the game wrapped it.</summary>
        public static void MeasureWraps(FakeWorld world)
        {
            FrameCases.Installed();
            var label = Plain();
            var h = label.FontHeight();
            var wrapped = label.Measure("aaaa bbbb cccc", 4.5f * h);
            Expect.Near(4.5f * h, wrapped.X, "two lines, the first nine letters wide");
            Expect.Near(2.0f * h * TextMetrics.LineSpacing, wrapped.Y, "two lines");
            var long_ = label.Measure("aaaaaaaaaaaa", 3.0f * h);
            Expect.Near(2.0f * h * TextMetrics.LineSpacing, long_.Y, "a word with no space breaks in the word: 6 and 6 letters");
            Measured();
            var game = new Label { Size = 0.0095f };
            var g = game.FontHeight();
            var seen = game.Measure("aaaa bbbb cccc dddd", 5.263f * GameHeight);
            Expect.Near(3.0f * g, seen.Y, "the game's font wraps as the game did (12-11): aaaa, bbbb, cccc dddd, a word's following space counted");
        }

        /// <summary>FitText sizes the tooltip to its text with Padding round it, and Padding moves the text in from the edge.</summary>
        public static void TooltipFitText(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Plain();
            var made = new Tooltip { Text = "aaaa bbbb" };
            made.words.Font = Font;
            var tip = Screen.Add(made, Game.Instance);
            Expect.Near(0.024f, tip.Padding, "0.024 unless set");
            var fake = frames.FrameOf(tip.words.Handle!);
            Expect.Near(0.024f, fake.Points[0].X, "the text 0.024 in");
            tip.Padding = 0.01f;
            Expect.Near(0.01f, frames.FrameOf(tip.words.Handle!).Points[0].X, "the text 0.01 in");
            Expect.Equal(2, frames.FrameOf(tip.words.Handle!).Points.Count, "tied by its two corners, once each");
            Expect.Near(0.2f, tip.Width, "0.2 wide until fitted");
            tip.FitText();
            var text = tip.words.Measure("aaaa bbbb");
            Expect.Near(text.X + 0.02f, tip.Width, "as wide as its text and the padding");
            Expect.Near(text.Y + 0.02f, tip.Height, "as tall as its line and the padding");
            Expect.Near(text.X + 0.02f, frames.FrameOf(tip.Handle!).Width, "given to the game");
            tip.FitText(text.X * 0.6f + 0.02f);
            Expect.Near(2.0f * text.Y + 0.02f, tip.Height, "no wider than the most given: two lines");
            Expect.True(tip.Width <= text.X * 0.6f + 0.02f + 0.0001f, "within the width given");
            tip.Text = "";
            tip.FitText();
            Expect.Near(0.02f, tip.Width, "no text: the padding alone");
        }

        /// <summary>A rich tooltip's FitText counts its title, icon, text and cost, and Padding moves them in.</summary>
        public static void RichTooltipFitText(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var tip = new RichTooltip { Title = "aa", Text = "aaaa", Cost = "bb", Padding = 0.01f };
            tip.words.Font = Font;
            Plain();
            tip.title.Font = Font;
            tip.cost.Font = Font;
            Screen.Add(tip, Game.Instance);
            Expect.Near(0.01f, tip.title.Offset.X, "the title in by the padding");
            Expect.Near(-0.01f, tip.cost.Offset.X, "the cost in by the padding");
            tip.FitText();
            var body = tip.words.Measure("aaaa");
            var title = tip.title.Measure("aa");
            var cost = tip.cost.Measure("bb");
            Expect.Near(System.Math.Max(body.X, System.Math.Max(title.X, cost.X)) + 0.02f, tip.Width, "as wide as its widest part");
            Expect.Near(RichTooltip.TitleLine + 0.004f + body.Y + cost.Y + 0.004f + 0.02f, tip.Height, "title, text and cost stacked");
            tip.Icon = "sword.blp";
            tip.FitText();
            Expect.Near(RichTooltip.IconSize + RichTooltip.Gap + body.Y + cost.Y + 0.004f + 0.02f, tip.Height, "the icon is taller than the title");
            Expect.True(frames.FrameOf(tip.Handle!).Width > 0.0f, "given to the game");
        }

        /// <summary>A label with Overflow Clip wraps at its width and draws the lines that fit its height, from the first; Show draws all.</summary>
        public static void OverflowClip(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Plain();
            var h = plain.FontHeight();
            var label = Screen.Add(new Label { Font = Font, Size = 12, Width = 3.2f * h, Height = 2.5f * h * TextMetrics.LineSpacing, Text = "aaaaa bbbbb ccccc" }, Game.Instance);
            var fake = frames.FrameOf(label.Handle!);
            Expect.Equal("aaaaa bbbbb ccccc", fake.Text, "Show: all of it, as set");
            Expect.True(label.Overflow == TextOverflow.Show, "Show unless set");
            label.Overflow = TextOverflow.Clip;
            Expect.Equal("aaaaa\nbbbbb", fake.Text, "two lines fit");
            Expect.Equal(3, label.LineCount, "three lines");
            Expect.Equal(2, label.VisibleLines, "two fit");
            Expect.Equal("aaaaa bbbbb ccccc", label.Text, "Text reads what was set");
            label.Height = 1.2f * h * TextMetrics.LineSpacing;
            Expect.Equal("aaaaa", fake.Text, "a new height cuts it again");
            label.Text = "aa";
            Expect.Equal("aa", fake.Text, "a short text is all drawn");
            label.Overflow = TextOverflow.Show;
            label.Text = "aaaaa bbbbb ccccc";
            Expect.Equal("aaaaa bbbbb ccccc", fake.Text, "Show again");
            var unsized = Screen.Add(new Label { Font = Font, Text = "aaaaa bbbbb", Overflow = TextOverflow.Clip }, Game.Instance);
            Expect.Equal("aaaaa bbbbb", frames.FrameOf(unsized.Handle!).Text, "a label with no width shows it all");
        }

        /// <summary>A colour code in force where a shown line starts is given again at its start, as the line over it is cut away.</summary>
        public static void OverflowKeepsColour(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Plain();
            var h = plain.FontHeight();
            var label = Screen.Add(new Label { Font = Font, Size = 12, Width = 3.2f * h, Height = 1.2f * h * TextMetrics.LineSpacing, Overflow = TextOverflow.Scroll, Text = "|cffff0000aaaaa bbbbb|r" }, Game.Instance);
            var fake = frames.FrameOf(label.Handle!);
            Expect.Equal("|cffff0000aaaaa", fake.Text, "the first line");
            label.ScrollLine = 1;
            Expect.Equal("|cffff0000bbbbb|r", fake.Text, "the second, in the colour still in force");
        }

        /// <summary>Scroll draws from ScrollLine, kept within the lines, and the wheel moves it.</summary>
        public static void OverflowScroll(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Plain();
            var h = plain.FontHeight();
            var label = Screen.Add(new Label { Font = Font, Size = 12, Width = 3.2f * h, Height = 2.5f * h * TextMetrics.LineSpacing, Text = "aaaaa bbbbb ccccc ddddd", Overflow = TextOverflow.Scroll }, Game.Instance);
            var fake = frames.FrameOf(label.Handle!);
            Expect.Equal("aaaaa\nbbbbb", fake.Text, "from the first line");
            label.ScrollLine = 1;
            Expect.Equal("bbbbb\nccccc", fake.Text, "from the second");
            label.ScrollLine = 9;
            Expect.Equal(2, label.ScrollLine, "kept within the lines: the last two");
            Expect.Equal("ccccc\nddddd", fake.Text, "the last two");
            frames.Fire(fake, Wheel, 1, 120.0f);
            Expect.Equal(1, label.ScrollLine, "a notch up goes up a line");
            frames.Fire(fake, Wheel, 1, -120.0f);
            Expect.Equal("ccccc\nddddd", fake.Text, "a notch down goes down");
            label.Overflow = TextOverflow.Clip;
            Expect.Equal("aaaaa\nbbbbb", fake.Text, "Clip draws from the first line again");
            frames.Fire(fake, Wheel, 1, -120.0f);
            Expect.Equal("aaaaa\nbbbbb", fake.Text, "and the wheel no longer scrolls it");
        }

        /// <summary>A ScrollLine set before the text, the width, the height or the size reads and draws the same as one set last, and a label that grows gives the asked line back.</summary>
        public static void ScrollLineBeforeTheText(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var plain = Plain();
            var h = plain.FontHeight();
            var first = Screen.Add(new Label { ScrollLine = 2, Overflow = TextOverflow.Scroll, Font = Font, Size = 12, Width = 3.2f * h, Height = 2.5f * h * TextMetrics.LineSpacing, Text = "aaaaa bbbbb ccccc ddddd" }, Game.Instance);
            Expect.Equal(2, first.ScrollLine, "the line first");
            Expect.Equal("ccccc\nddddd", frames.FrameOf(first.Handle!).Text, "draws from it");
            var last = Screen.Add(new Label { Overflow = TextOverflow.Scroll, Font = Font, Size = 12, Width = 3.2f * h, Height = 2.5f * h * TextMetrics.LineSpacing, Text = "aaaaa bbbbb ccccc ddddd", ScrollLine = 2 }, Game.Instance);
            Expect.Equal(2, last.ScrollLine, "the line last");
            var short_ = Screen.Add(new Label { ScrollLine = 3, Overflow = TextOverflow.Scroll, Font = Font, Size = 12, Width = 3.2f * h, Height = 2.5f * h * TextMetrics.LineSpacing, Text = "aaaaa bbbbb" }, Game.Instance);
            Expect.Equal(0, short_.ScrollLine, "read within the lines");
            short_.Text = "aaaaa bbbbb ccccc ddddd eeeee";
            Expect.Equal(3, short_.ScrollLine, "more text gives the asked line back");
            Expect.Equal("ddddd\neeeee", frames.FrameOf(short_.Handle!).Text, "and draws it");
            short_.Height = 4.5f * h * TextMetrics.LineSpacing;
            Expect.Equal(1, short_.ScrollLine, "a taller label holds it within its lines");
            short_.Height = 2.5f * h * TextMetrics.LineSpacing;
            Expect.Equal(3, short_.ScrollLine, "and a shorter one gives it back");
        }

        /// <summary>A space that passes the width where the line has no space before it starts a new line, as in the game (12-12); a word still needs its following space to fit (12-11), and "a b c d" in three letters is a, b, c d (12-11).</summary>
        public static void TrailingSpace(FakeWorld world)
        {
            FrameCases.Installed();
            TextMetrics.Register("test-mono.ttf", "abcd ", new[] { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }, 1.0f);
            var wrapped = TextMetrics.Layout("a b c d", "test-mono.ttf", 1.0f, 3.0f);
            Expect.Equal(3, wrapped.Count, "a word needs its following space: a, b, c d");
            Expect.Equal("c d", wrapped[2].Raw, "the last line");
            var trailing = TextMetrics.Layout("abc ", "test-mono.ttf", 1.0f, 3.0f);
            Expect.Equal(2, trailing.Count, "the space that passes the width, with no space before it on the line, starts a line");
            Expect.Equal("abc", trailing[0].Raw, "the first line");
            Expect.Equal(" ", trailing[1].Raw, "the second line is the space");
            var swallowed = TextMetrics.Layout("abc  ", "test-mono.ttf", 1.0f, 4.0f);
            Expect.Equal(1, swallowed.Count, "a break at a space swallows the spaces after it: no new line when nothing is left");
            Expect.Equal("abc", swallowed[0].Raw, "the first line");
        }

        /// <summary>The widths the game drew unwrapped (12-13, probe p43-text-widths, 3.0.1.24371), in line heights of the game's font: a text is its letters' advances added up less the last letter's trail, so a lone letter is narrower than its advance and a run of them grows by the advance.</summary>
        public static void GameWidths(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var texts = new[]
            {
                "a", "aaaaa", "aaaaaaaaaa", "aaaaaaaaaaaaaaaaaaaa", "i", "iiiiiiiiii", "iiiiiiiiiiiiiiiiiiii",
                "W", "WWWWW", "WWWWWWWWWWWWWWWWWWWW", "m", "mmmmmmmmmmmmmmmmmmmm", "e", "eeeeeeeeeeeeeeeeeeee",
                "0", "0000000000", " ", "   ", "          ", "                    ",
                "a ", "a  ", " a", "  a", " a ", "a a", "a   a", "aaaaa aaaaa", "aaaaa  aaaaa", "a a a a a", "aa aa",
                "||", "||||||||||||||||||||", "||||||||||||||||||||||||||||||||||||||||",
                "7", "7777777777", "1", "1111111111",
                "ff", "fi", "ll", "AA", "WW", "yo", "ay", "rt", "y,",
            };
            var widths = new[]
            {
                0.5507f, 2.8246f, 5.6669f, 11.3516f, 0.2586f, 3.1009f, 6.2591f,
                1.0126f, 5.3077f, 21.4143f, 0.9356f, 18.9371f, 0.5882f, 12.5892f,
                0.6464f, 6.8996f, 0.2635f, 0.8951f, 3.1058f, 6.2640f,
                0.8320f, 1.1478f, 0.8665f, 1.1823f, 1.1478f, 1.4350f, 2.0666f, 5.9827f, 6.2985f, 4.0878f, 2.5719f,
                0.5270f, 5.6432f, 11.3279f,
                0.6464f, 6.3311f, 0.6464f, 5.7627f,
                0.7155f, 0.6376f, 0.5704f, 1.5959f, 2.0864f, 1.2060f, 1.1350f, 0.7293f, 0.8280f,
            };
            for (var i = 0; i < texts.Length; i++)
            {
                Expect.Near(widths[i], Wide(texts[i]), "'" + texts[i] + "' is " + widths[i] + " high wide");
            }
        }

        /// <summary>A sample of the 95 printable letters, each alone and ten in a row, as the game drew them (12-13, probe p43-text-widths), in line heights: letters whose advance and trail differ most from each other.</summary>
        public static void GameLetters(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var letters = "!$&(,-/1:AEJKLMTVYbgjkqtwxz~";
            var alone = new[]
            {
                0.4303f, 0.5616f, 0.8606f, 0.3257f, 0.2595f, 0.3967f, 0.4342f, 0.6464f, 0.2595f, 0.7747f, 0.5556f, 0.2931f, 0.6642f, 0.5577f,
                1.0135f, 0.5438f, 0.6622f, 0.6445f, 0.5941f, 0.6257f, 0.2566f, 0.5340f, 0.6317f, 0.3504f, 0.8418f, 0.5577f, 0.5221f, 0.7027f,
            };
            var ten = new[]
            {
                4.4096f, 5.6778f, 8.8192f, 3.7365f, 3.1019f, 4.3760f, 4.4135f, 5.7627f, 3.1019f, 8.1648f, 5.6719f, 3.1355f, 6.9173f, 5.6738f,
                10.6775f, 5.6601f, 6.9154f, 6.8976f, 6.2788f, 6.3104f, 3.0990f, 5.6501f, 6.3163f, 3.7612f, 8.8004f, 5.6738f, 5.6383f, 7.5243f,
            };
            Expect.Equal(alone.Length, letters.Length, "one width alone for each letter");
            Expect.Equal(ten.Length, letters.Length, "one width of ten for each letter");
            for (var i = 0; i < letters.Length; i++)
            {
                var c = letters.Substring(i, 1);
                Expect.Near(alone[i], Wide(c), "'" + c + "' alone");
                Expect.Near(ten[i], Wide(c + c + c + c + c + c + c + c + c + c), "'" + c + "' ten times");
            }
        }

        /// <summary>The widths of pairs of letters the game drew (12-13, probe p43-text-kerning, every ordered pair of ASCII 32 to 126), in line heights of 0.009375: AV, To and 9 more pairs one step (0.0632) narrower than their letters' advances, Yo and PA two, AA, VV and 7 more not; the digit 1 against every digit; and a sample of 46 of the 378 pairs the probe found differing.</summary>
        public static void GameKerning(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var control = new[]
            {
                "AV", "VA", "To", "oT", "Ty", "WA", "AW", "LT",
                "r.", "Yo", "PA", "AA", "VV", "TT", "WW", "ff",
                "fi", "ll", "yo", "av"
            };
            var controlWidth = new[]
            {
                1.4202f, 1.4064f, 1.1429f, 1.1754f, 1.0718f, 1.7853f, 1.7705f, 1.0491f,
                0.5754f, 1.2060f, 1.2800f, 1.5959f, 1.3570f, 1.1123f, 2.0864f, 0.7155f,
                0.6376f, 0.5704f, 1.2060f, 1.1429f
            };
            for (var i = 0; i < control.Length; i++)
            {
                Expect.Near(controlWidth[i], Wide(control[i]), "'" + control[i] + "' as the game drew it");
            }

            var digits = new[]
            {
                "10", "01", "11", "11", "12", "21", "13", "31",
                "14", "41", "15", "51", "16", "61", "17", "71",
                "18", "81", "19", "91", "70", "07", "71", "17",
                "72", "27", "73", "37", "74", "47", "75", "57",
                "76", "67", "77", "77", "78", "87", "79", "97"
            };
            var digitWidth = new[]
            {
                1.2781f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f,
                1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f, 1.2149f,
                1.2149f, 1.2781f, 1.2149f, 1.2781f, 1.3412f, 1.2781f, 1.2149f, 1.2149f,
                1.2781f, 1.2781f, 1.2781f, 1.2781f, 1.2149f, 1.2781f, 1.2781f, 1.2781f,
                1.2781f, 1.2781f, 1.2781f, 1.2781f, 1.2781f, 1.2781f, 1.3412f, 1.2781f
            };
            for (var i = 0; i < digits.Length; i++)
            {
                Expect.Near(digitWidth[i], Wide(digits[i]), "'" + digits[i] + "', the digit 1 against a digit");
            }

            var sampled = new[]
            {
                ",1", "1(", "10", "1A", "1I", "1Q", "1Y", "1a",
                "1i", "1q", "1y", "31", "7(", "70", "7>", "7F",
                "7N", "7V", "7^", "7f", "7n", "7v", "7~", "AO",
                "Ad", "Aw", "F.", "KO", "Ly", "PJ", "RT", "Ry",
                "Ta", "Tv", "V:", "Vo", "WG", "Wr", "Xu", "YC",
                "Yp", "ew", "l1", "ox", "va", "wa"
            };
            var sampledWidth = new[]
            {
                0.8359f, 1.0205f, 1.2781f, 1.4695f, 1.0017f, 1.5593f, 1.3393f, 1.2455f,
                0.9534f, 1.3264f, 1.2613f, 1.2149f, 1.0205f, 1.3412f, 1.2218f, 1.1685f,
                1.4912f, 1.3570f, 1.2218f, 1.0313f, 1.2939f, 1.2692f, 1.3975f, 1.6235f,
                1.3886f, 1.5998f, 0.7017f, 1.4972f, 1.0718f, 0.8616f, 1.1754f, 1.1981f,
                1.0560f, 1.0797f, 0.8912f, 1.2692f, 1.8120f, 1.3629f, 1.2899f, 1.3087f,
                1.2652f, 1.4103f, 1.0254f, 1.1892f, 1.1192f, 1.3718f
            };
            for (var i = 0; i < sampled.Length; i++)
            {
                Expect.Near(sampledWidth[i], Wide(sampled[i]), "'" + sampled[i] + "' of the kerned sample");
            }

            var many = "";
            var fewer = "";
            for (var i = 0; i < 200; i++)
            {
                fewer = many;
                many += "AV";
            }

            Expect.Near(Wide("AVAV") - Wide("AV"), Wide(many) - Wide(fewer), "a long text of kerned pairs grows by the same each pair: 200 of AV");
        }

        /// <summary>A text's width in the game's own pixels on a window 1000 high, at a text height.</summary>
        private static float Pixels(string text, float height)
        {
            return TextMetrics.Measure(text, "", height, 0.0f).X / (0.6f / 1000.0f);
        }

        /// <summary>
        /// A colour code has no width and keeps the kerning of the pair it stands in (12-14, probe p051mc, hidden, a window 1000 high): "A|cffff0000V|r", "T|cffff0000o|r", "1|cffff00001|r" and "A|rV" are as wide as "AV", "To" and "11" at 40 pixels (a text height of 0.024) and
        /// 64 (0.0385); a pair split by a line break is no pair.
        /// </summary>
        public static void KerningAcrossColourCode(FakeWorld world)
        {
            FrameCases.Installed();
            TextMetrics.ScreenHeight = 1000;
            var heights = new[] { 0.024f, 0.0385f };
            var plain = new[] { "AV", "To", "11" };
            var split = new[] { "A|cffff0000V|r", "T|cffff0000o|r", "1|cffff00001|r" };
            for (var h = 0; h < heights.Length; h++)
            {
                for (var i = 0; i < plain.Length; i++)
                {
                    var alone = Pixels(plain[i], heights[h]);
                    Expect.Near(alone, Pixels(split[i], heights[h]), split[i] + " is as wide as " + plain[i] + " at " + (h == 0 ? 40 : 64) + " pixels");
                    Expect.Near(alone, Pixels("|cffff0000" + plain[i] + "|r", heights[h]), "a code around the pair is no width");
                }

                Expect.Near(Pixels("AV", heights[h]), Pixels("A|rV", heights[h]), "A|rV is as wide as AV");
                Expect.Near(Pixels("AV", heights[h]), Pixels("A|cffff0000|cff00ff00V|r", heights[h]), "two codes in a row are no width either");
                var broken = TextMetrics.Measure("A|nV", "", heights[h], 0.0f);
                var wider = Pixels("A", heights[h]) > Pixels("V", heights[h]) ? Pixels("A", heights[h]) : Pixels("V", heights[h]);
                Expect.Near(wider, broken.X / (0.6f / 1000.0f), "a pair split by a line break is two lines, the width of the wider");
                Expect.Near(Pixels("A |cffff0000V", heights[h]), Pixels("A |cffff0000V|r", heights[h]), "a space between the letters has no kerning with either");
            }

            Expect.Near(54.203f, Pixels("AV", 0.024f), "AV at 40 pixels: 54.2 pixels");
            Expect.Near(86.922f, Pixels("AV", 0.0385f), "AV at 64 pixels: 86.9 pixels");
        }

        /// <summary>The widths the game drew at four text sizes through Moonwell's labels (12-13, probe p43-text-sizes): each at the size the game draws it in whole pixels (16, 24, 32 and 51): every width within 0.05%.</summary>
        public static void GameSizes(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var texts = new[] { "a", "aaaaa", "aaaaaaaaaa", "W", "WWWWWWWWWW", "a a", "AV", "To" };
            var heights = new[] { 0.0095f, 0.014f, 0.019f, 0.03f };
            var widths = new[]
            {
                new[] { 0.005163f, 0.026480f, 0.053127f, 0.009493f, 0.100093f, 0.013453f, 0.013314f, 0.010714f },
                new[] { 0.007744f, 0.040905f, 0.082356f, 0.014239f, 0.147474f, 0.020179f, 0.019375f, 0.016071f },
                new[] { 0.010326f, 0.052961f, 0.106255f, 0.018986f, 0.194856f, 0.026314f, 0.026027f, 0.021429f },
                new[] { 0.016460f, 0.082781f, 0.165683f, 0.030265f, 0.307393f, 0.041330f, 0.041099f, 0.033272f },
            };
            for (var s = 0; s < heights.Length; s++)
            {
                for (var t = 0; t < texts.Length; t++)
                {
                    var predicted = TextMetrics.Measure(texts[t], "", heights[s], 0.0f).X;
                    var off = System.Math.Abs((predicted / widths[s][t]) - 1.0f);
                    Expect.True(off <= 0.0005f, "'" + texts[t] + "' at " + heights[s] + " as drawn, off by " + off);
                }
            }

            Expect.Near(1.0f, TextMetrics.Measure("a", "", 0.009375f, 0.0f).X / 0.005163f, "the default's 0.009375 is drawn on the same pixel size as 0.0095");
        }

        /// <summary>The advance of each letter in whole pixels and its width alone at seven template sizes of the game's font (12-13, probe p43-text-px: 10, 24, 38, 53, 64 and 76 are 8, 20, 32, 45, 54 and 64 pixels, 80 is 68 pixels drawn from the 64-pixel size): the advance is the width of the letter between two spaces less that of two spaces, the width alone is the letter's unrounded size.</summary>
        public static void GamePixelAdvances(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var letters = " aeimWw0171,.?$@&mATVfy";
            var steps = new[] { 10, 24, 38, 53, 64, 76, 80 };
            var advances = new[]
            {
                new[] { 2.999f, 5.0f, 5.0f, 2.999f, 8.0f, 8.999f, 7.0f, 6.0f, 6.0f, 6.0f, 6.0f, 2.999f, 2.999f, 5.0f, 5.0f, 8.0f, 7.0f, 8.0f, 7.0f, 5.0f, 6.0f, 2.999f, 5.0f },
                new[] { 6.0f, 11.001f, 12.0f, 6.0f, 19.0f, 21.0f, 17.001f, 13.0f, 13.0f, 13.0f, 13.0f, 6.0f, 6.0f, 11.001f, 12.0f, 18.001f, 18.001f, 19.0f, 15.999f, 11.001f, 14.0f, 7.0f, 12.0f },
                new[] { 8.999f, 18.001f, 19.0f, 8.999f, 30.001f, 33.0f, 27.0f, 21.0f, 21.0f, 21.0f, 21.0f, 8.999f, 8.999f, 18.001f, 18.001f, 28.999f, 28.0f, 30.001f, 25.0f, 18.001f, 21.0f, 11.001f, 18.001f },
                new[] { 12.0f, 25.0f, 27.0f, 12.0f, 41.999f, 46.0f, 38.001f, 28.999f, 28.999f, 28.999f, 28.999f, 12.0f, 12.0f, 24.001f, 26.0f, 40.0f, 39.0f, 41.999f, 35.0f, 25.0f, 30.001f, 15.0f, 26.0f },
                new[] { 15.0f, 30.001f, 32.0f, 14.0f, 50.001f, 55.0f, 45.0f, 35.0f, 35.0f, 35.0f, 35.0f, 14.0f, 14.0f, 28.999f, 31.001f, 48.0f, 47.0f, 50.001f, 41.999f, 30.001f, 36.001f, 18.001f, 31.001f },
                new[] { 17.001f, 35.0f, 38.001f, 17.001f, 60.0f, 65.0f, 54.0f, 41.0f, 41.0f, 41.0f, 41.0f, 17.001f, 17.001f, 35.0f, 36.001f, 57.001f, 55.0f, 60.0f, 50.001f, 35.0f, 41.999f, 21.999f, 36.001f },
                new[] { 18.063f, 37.188f, 40.375f, 18.063f, 63.751f, 69.064f, 57.376f, 43.563f, 43.563f, 43.563f, 43.563f, 18.063f, 18.063f, 37.188f, 38.25f, 60.562f, 58.438f, 63.751f, 53.125f, 37.188f, 44.626f, 23.376f, 38.25f },
            };
            var alone = new[]
            {
                new[] { 2.09f, 4.36f, 4.66f, 2.05f, 7.41f, 8.01f, 6.66f, 5.13f, 5.13f, 5.13f, 5.13f, 2.06f, 2.06f, 4.25f, 4.45f, 7.11f, 6.81f, 7.41f, 6.14f, 4.3f, 5.24f, 2.66f, 4.48f },
                new[] { 5.22f, 10.91f, 11.64f, 5.13f, 18.52f, 20.05f, 16.66f, 12.8f, 12.8f, 12.8f, 12.8f, 5.14f, 5.14f, 10.64f, 11.13f, 17.78f, 17.05f, 18.52f, 15.34f, 10.77f, 13.09f, 6.66f, 11.22f },
                new[] { 8.36f, 17.44f, 18.63f, 8.19f, 29.63f, 32.06f, 26.66f, 20.48f, 20.48f, 20.48f, 20.48f, 8.22f, 8.22f, 17.03f, 17.8f, 28.45f, 27.27f, 29.63f, 24.55f, 17.22f, 20.95f, 10.66f, 17.95f },
                new[] { 11.75f, 24.53f, 26.19f, 11.52f, 41.67f, 45.09f, 37.49f, 28.8f, 28.8f, 28.8f, 28.8f, 11.56f, 11.56f, 23.94f, 25.02f, 40.0f, 38.34f, 41.67f, 34.52f, 24.2f, 29.47f, 14.98f, 25.25f },
                new[] { 14.09f, 29.44f, 31.42f, 13.83f, 50.0f, 54.11f, 44.99f, 34.56f, 34.56f, 34.56f, 34.56f, 13.87f, 13.87f, 28.73f, 30.03f, 48.0f, 46.02f, 50.0f, 41.42f, 29.05f, 35.37f, 17.99f, 30.3f },
                new[] { 16.7f, 34.87f, 37.25f, 16.39f, 59.27f, 64.13f, 53.31f, 40.95f, 40.95f, 40.95f, 40.95f, 16.45f, 16.45f, 34.05f, 35.58f, 56.89f, 54.53f, 59.27f, 49.09f, 34.44f, 41.92f, 21.31f, 35.91f },
                new[] { 17.75f, 37.05f, 39.58f, 17.41f, 62.97f, 68.13f, 56.64f, 43.51f, 43.51f, 43.51f, 43.51f, 17.48f, 17.48f, 36.17f, 37.8f, 60.45f, 57.94f, 62.97f, 52.16f, 36.59f, 44.54f, 22.64f, 38.15f },
            };
            for (var s = 0; s < steps.Length; s++)
            {
                var height = steps[s] * 0.0005f;
                for (var i = 0; i < letters.Length; i++)
                {
                    var c = letters.Substring(i, 1);
                    var between = (TextMetrics.Measure(" " + c + " ", "", height, 0.0f).X - TextMetrics.Measure("  ", "", height, 0.0f).X) / (0.6f / 1013.25f);
                    Expect.True(System.Math.Abs(between - advances[s][i]) < 0.02f, "'" + c + "' advance at " + height + " is " + advances[s][i] + " pixels, got " + between);
                    var one = TextMetrics.Measure(c, "", height, 0.0f).X / (0.6f / 1013.25f);
                    Expect.True(System.Math.Abs(one - alone[s][i]) < 0.02f, "'" + c + "' alone at " + height + " is " + alone[s][i] + " pixels, got " + one);
                }
            }
        }

        /// <summary>A long run of mixed letters with 16 kerned pairs at four of the sizes the game was measured at (16, 24, 32 and 51 pixels), its width the sum of the advances and kerning of the probes' own numbers and the width alone of the last letter, in pixels. 12-13 moved two of them: p44-text-kern shows `ro` (-1 at 32), `yo` (-1 at 51) kern at sizes the 12-13 probes did not see them at, so 32 is 1339.49 where 12-13 summed 1340.48, and 51 is 2110.64 where it summed 2111.64; the 40-pixel size (not measured in 12-13) is dropped.</summary>
        public static void GameLongRun(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var text = "The quick brown fox jumps over 13 lazy dogs: 7 AVAs, To Wa. 1l1! WAVE Yo-yo, PA 7.7";
            var steps = new[] { 19, 28, 38, 60 };
            var pixels = new[] { 701.26f, 1026.35f, 1339.49f, 2110.64f };
            for (var s = 0; s < steps.Length; s++)
            {
                var width = TextMetrics.Measure(text, "", steps[s] * 0.0005f, 0.0f).X / (0.6f / 1013.25f);
                Expect.True(System.Math.Abs(width - pixels[s]) < 0.1f, "the run at " + steps[s] * 0.0005f + " is " + pixels[s] + " pixels, got " + width);
            }
        }

        /// <summary>TextMetrics.ScreenHeight is 1080 unless set, refuses nonsense (kept, reported), and a reset puts it back; the game's pixel is 0.6 over it, so the same text is another size of pixels on another height: a lone a at 0.0095 is 17 pixels at 1080 (545 thousandths of 17: 9.265) and 16 at 1013.</summary>
        public static void ScreenHeightSetting(FakeWorld world)
        {
            FrameCases.Installed();
            Expect.Equal(1080, TextMetrics.ScreenHeight, "1080 unless set");
            var pixel1080 = 0.6f / 1080.0f;
            Expect.Near(9.265f, TextMetrics.Measure("a", "", LabelHeight, 0.0f).X / pixel1080, "a alone at 0.0095 on 1080: 17 pixels");
            TextMetrics.ScreenHeight = 720;
            Expect.Equal(720, TextMetrics.ScreenHeight, "set");
            Expect.Near(6.0f, TextMetrics.Measure("a", "", LabelHeight, 0.0f).X / (0.6f / 720.0f), "a alone at 0.0095 on 720: 11 pixels, 384 sixty-fourths");
            TextMetrics.ScreenHeight = 0;
            Expect.Equal(720, TextMetrics.ScreenHeight, "0 refused, 720 kept");
            TextMetrics.ScreenHeight = 100000;
            Expect.Equal(720, TextMetrics.ScreenHeight, "100000 refused");
            Expect.True(world.Logged.Exists(line => line.Contains("ScreenHeight")), "reported: " + string.Join(" | ", world.Logged));
            FrameCases.Installed();
            Expect.Equal(1080, TextMetrics.ScreenHeight, "a reset puts 1080 back");
        }

        /// <summary>The model's width of a long text of the game's font on each window height, against 1080 (the guide's table): the game rounds every letter to the player's own pixels, so the same text is 2% to 4% off for another height. 1013 is the measured one (0.4152, p43-text-px); the others are the model's prediction.</summary>
        public static void WidthsOnOtherWindows(FakeWorld world)
        {
            FrameCases.Installed();
            var text = "The quick brown fox jumps over 13 lazy dogs: 7 AVAs, To Wa. 1l1! WAVE Yo-yo, PA 7.7";
            var windows = new[] { 720, 1013, 1080, 1440 };
            var widths = new[] { 0.398263f, 0.415237f, 0.405939f, 0.399883f };
            for (var i = 0; i < windows.Length; i++)
            {
                TextMetrics.ScreenHeight = windows[i];
                var width = TextMetrics.Measure(text, "", LabelHeight, 0.0f).X;
                Expect.True(System.Math.Abs((width / widths[i]) - 1.0f) < 0.0005f, "the text on " + windows[i] + " is " + widths[i] + ", got " + width);
            }

            TextMetrics.ScreenHeight = 1080;
            var wide = TextMetrics.MeasureWidest(text, "", LabelHeight, 0.0f).X;
            var every = new[] { 720, 768, 900, 1013, 1080, 1200, 1440, 2160 };
            for (var i = 0; i < every.Length; i++)
            {
                TextMetrics.ScreenHeight = every[i];
                Expect.True(TextMetrics.Measure(text, "", LabelHeight, 0.0f).X <= wide + 0.00001f, "the widest measure is not narrower than the text on " + every[i]);
            }
        }

        /// <summary>The widest measure counts every common window height and ScreenHeight: a text of the game's font is as wide as on the widest, wraps where it would on any of them, and a Label's LineCount, Overflow and a tooltip's FitText use it; a font given to Register has no pixels and one reading.</summary>
        public static void WidestMeasure(FakeWorld world)
        {
            FrameCases.Installed();
            var text = "aaaaa bbbbb ccccc ddddd eeeee fffff ggggg";
            var label = new Label { Size = 0.0095f };
            var exact = label.Measure(text);
            var widest = label.MeasureWidest(text);
            Expect.True(widest.X > exact.X, "wider than 1080's: " + widest.X + " against " + exact.X);
            var windows = new[] { 720, 768, 900, 1080, 1200, 1440, 2160 };
            var most = 0.0f;
            for (var i = 0; i < windows.Length; i++)
            {
                TextMetrics.ScreenHeight = windows[i];
                most = System.Math.Max(most, label.Measure(text).X);
            }

            TextMetrics.ScreenHeight = 1080;
            Expect.Near(most, widest.X, "the widest over the common heights");
            var narrow = widest.X * 0.5f;
            var cut = label.MeasureWidest(text, narrow);
            for (var i = 0; i < windows.Length; i++)
            {
                TextMetrics.ScreenHeight = windows[i];
                var lines = TextMetrics.Layout(text, "", LabelHeight, narrow);
                Expect.True(lines.Count <= cut.Y / LabelHeight + 0.001f, "no more lines than the widest layout on " + windows[i]);
                var wide = TextMetrics.LayoutWidest(text, "", LabelHeight, narrow);
                for (var j = 0; j < wide.Count; j++)
                {
                    Expect.True(TextMetrics.Measure(wide[j].Raw, "", LabelHeight, 0.0f).X <= narrow + 0.0001f, "each line of the widest layout fits on " + windows[i] + ": " + wide[j].Raw);
                }
            }

            TextMetrics.ScreenHeight = 1080;
            var counted = new Label { Size = 0.0095f, Width = exact.X * 0.99f + 0.0f, Text = "aaaaa bbbbb ccccc ddddd eeeee fffff ggggg" };
            Expect.Equal(TextMetrics.LayoutWidest(text, "", LabelHeight, counted.Width).Count, counted.LineCount, "LineCount counts the widest layout");
            Plain();
            var plain = new Label { Font = Font, Size = 12 };
            Expect.Near(plain.Measure("aaaa bbbb").X, plain.MeasureWidest("aaaa bbbb").X, "a registered font's widest is its one reading");
        }

        /// <summary>The cost of the widest measure stays linear in the letters and in the heights counted: one advance for each letter and view (the heights and ScreenHeight when it is not one of them), and twice the letters is twice the advances.</summary>
        public static void WidestMeasureCost(FakeWorld world)
        {
            FrameCases.Installed();
            var hundred = "";
            for (var i = 0; i < 10; i++)
            {
                hundred += "abcdefghij";
            }

            var views = 7;
            Expect.Equal(100, TextMetrics.Cost(hundred, "", LabelHeight, false), "100 letters, one view: 100 advances");
            Expect.Equal(100 * views, TextMetrics.Cost(hundred, "", LabelHeight, true), "100 letters, " + views + " views: " + (100 * views) + " advances");
            Expect.Equal(200 * views, TextMetrics.Cost(hundred + hundred, "", LabelHeight, true), "twice the letters, twice the advances");
            TextMetrics.ScreenHeight = 1013;
            Expect.Equal(100 * (views + 1), TextMetrics.Cost(hundred, "", LabelHeight, true), "a ScreenHeight that is not a common one is one view more");
        }

        /// <summary>The line counts the game gave at the widths of the first round (12-12, probe p42-wrap-trailing-space, the width in line heights, 36 texts), 7 of which differed from a table that made each letter narrower: the game's font at one line height.</summary>
        public static void GameWrapCounts(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var texts = new[]
            {
                "aaaaa", "aaaaa ", "aaaaa  ",
                "aaaaa   ", "aaaaa", "aaaaa ",
                "aaaaa  ", "aaaaa   ", "aaaaa aaaaa",
                "aaaaa  aaaaa", "aaaaa   aaaaa", "aaaaa aaaaa",
                "aaaaa  aaaaa", "aaaaa   aaaaa", "aaaaa aaaaa aaaaa",
                "aaaaa aaaaa  aaaaa", "aaaaa aaaaa   aaaaa", "aaaaa  aaaaa aaaaa",
                "aaaaa   aaaaa aaaaa", "aaaaa", "aaaaa ",
                "aaaaa  ", "aaaaa aaaaa", "aaaaa aaaaa ",
                "aaaaa aaaaa  ", "aaaaa aaaaa", "aaaaa aaaaa ",
                "aaaaa aaaaa  ", "aaaaa aaaaa aaaaa", "aaaaa aaaaa aaaaa ",
                "aaaaa aaaaa aaaaa  ", "aaaaa aaaaa\naaaaa ", " aaaaa",
                "  aaaaa", " ", "   ",
            };
            var widths = new[]
            {
                2.805f, 2.805f, 2.805f, 2.805f, 3.117f, 3.117f,
                3.117f, 3.117f, 4.178f, 4.178f, 4.178f, 2.805f,
                2.805f, 2.805f, 5.902f, 5.902f, 5.902f, 5.902f,
                5.902f, 8.355f, 8.355f, 8.355f, 8.355f, 8.355f,
                8.355f, 5.902f, 5.902f, 5.902f, 5.902f, 5.902f,
                5.902f, 5.902f, 2.805f, 2.805f, 2.805f, 2.805f,
            };
            var lines = new[]
            {
                1, 2, 2, 2, 1, 1, 1, 1, 2, 2, 2, 3,
                3, 3, 3, 3, 3, 3, 3, 1, 1, 1, 1, 1,
                1, 2, 2, 2, 3, 3, 3, 3, 2, 2, 1, 1,
            };
            for (var i = 0; i < texts.Length; i++)
            {
                var laid = TextMetrics.Layout(texts[i], "", LabelHeight, widths[i] * GameHeight);
                Expect.Equal(lines[i], laid.Count, "#" + (i + 1) + " '" + texts[i] + "' in " + widths[i]);
            }

            var two = TextMetrics.Layout("aaaaa aaaaa", "", LabelHeight, 5.902f * GameHeight);
            Expect.Equal("aaaaa", two[0].Raw, "the first word: 5.983 does not fit 5.902");
            Expect.Equal("aaaaa", two[1].Raw, "the second");
        }

        /// <summary>A line that starts with spaces breaks at them when the word does not fit after them (12-13, probe p43-text-widths): "_aaaaa" in 2.2 line heights is the space, aaa and aa, 3 lines, not 2; a word that fits on a line of its own does not wait for the spaces.</summary>
        public static void WrapLeadingSpaces(FakeWorld world)
        {
            FrameCases.Installed();
            Measured();
            var texts = new[]
            {
                "aaaaa", " aaaaa", "  aaaaa", "   aaaaa",
                "aaaaa", " aaaaa", "  aaaaa", "   aaaaa",
                "aaaaa", " aaaaa", "  aaaaa", "   aaaaa",
                "   aaa", "  aaaa", " aaaaa",
            };
            var widths = new[]
            {
                2.2f, 2.2f, 2.2f, 2.2f,
                2.5f, 2.5f, 2.5f, 2.5f,
                2.8f, 2.8f, 2.8f, 2.8f,
                1.9f, 2.5f, 3.0f,
            };
            var lines = new[]
            {
                2, 3, 3, 3,
                2, 3, 3, 3,
                1, 2, 2, 2,
                2, 2, 2,
            };
            for (var i = 0; i < texts.Length; i++)
            {
                var laid = TextMetrics.Layout(texts[i], "", LabelHeight, widths[i] * GameHeight);
                Expect.Equal(lines[i], laid.Count, "'" + texts[i] + "' in " + widths[i]);
            }

            var spaced = TextMetrics.Layout(" aaaaa", "", LabelHeight, 2.2f * GameHeight);
            Expect.Equal(" ", spaced[0].Raw, "the space alone on the first line");
            Expect.Equal("aaa", spaced[1].Raw, "the word breaks in itself where it does not fit a line: aaa");
            Expect.Equal("aa", spaced[2].Raw, "and aa");
        }

        /// <summary>The line counts the game gave at spaces (12-12, probe p42-wrap-trailing-space), in a font whose letters and space are one text height, the widths half a letter off a fit.</summary>
        public static void WrapAtSpaces(FakeWorld world)
        {
            FrameCases.Installed();
            TextMetrics.Register("test-mono.ttf", "abcd ", new[] { 1.0f, 1.0f, 1.0f, 1.0f, 1.0f }, 1.0f);
            var texts = new[]
            {
                "aaaaa", "aaaaa ", "aaaaa  ", "aaaaa   ",
                "aaaaa", "aaaaa ", "aaaaa  ", "aaaaa   ",
                "aaaaa aaaaa", "aaaaa  aaaaa", "aaaaa   aaaaa",
                "aaaaa aaaaa", "aaaaa  aaaaa", "aaaaa   aaaaa",
                "aaaaa", "aaaaa  ", "aaaaa aaaaa ", "aaaaa aaaaa  ",
                " aaaaa", "  aaaaa", " ", "   ",
                "aaaaa aaaaa\naaaaa ",
                "aaaa bbbb cccc dddd",
            };
            var widths = new[]
            {
                5.5f, 5.5f, 5.5f, 5.5f,
                6.5f, 6.5f, 6.5f, 6.5f,
                8.5f, 8.5f, 8.5f,
                5.5f, 5.5f, 5.5f,
                16.0f, 16.0f, 16.0f, 16.0f,
                5.5f, 5.5f, 5.5f, 5.5f,
                8.5f,
                9.5f,
            };
            var lines = new[]
            {
                1, 2, 2, 2,
                1, 1, 1, 1,
                2, 2, 2,
                3, 3, 3,
                1, 1, 1, 1,
                2, 2, 1, 1,
                3,
                3,
            };
            for (var i = 0; i < texts.Length; i++)
            {
                var laid = TextMetrics.Layout(texts[i], "test-mono.ttf", 1.0f, widths[i]);
                Expect.Equal(lines[i], laid.Count, "'" + texts[i] + "' in " + widths[i] + " letters");
            }

            var third = TextMetrics.Layout("aaaaa aaaaa", "test-mono.ttf", 1.0f, 5.5f);
            Expect.Equal(3, third.Count, "a line that starts with a space breaks at it (12-13)");
            Expect.Equal("aaaaa", third[0].Raw, "the space that passes the width starts the second line");
            Expect.Equal(" ", third[1].Raw, "the space alone");
            Expect.Equal("aaaaa", third[2].Raw, "and the word");
            var swallowing = TextMetrics.Layout("aaaaa bbbbb", "test-mono.ttf", 1.0f, 8.5f);
            Expect.Equal("aaaaa", swallowing[0].Raw, "a break at a space leaves it off the line");
            Expect.Equal("bbbbb", swallowing[1].Raw, "and the spaces after it off the next");
        }
    }
}
