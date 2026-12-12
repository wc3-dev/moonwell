namespace Moonwell.Testing
{
    /// <summary>Cases that check measuring text, fitting tooltips to it, and a label's overflow.</summary>
    public static class TextFitCases
    {
        private const string Font = "test-fit.ttf";

        private const int Wheel = 6;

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
            var game = new Label { Size = 0.0095f };
            var g = game.FontHeight();
            var seen = game.Measure("aaaa bbbb cccc dddd", 0.05f * g / 0.0095f);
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
                Expect.Near(widths[i], TextMetrics.Measure(texts[i], "", 1.0f, 0.0f).X, "'" + texts[i] + "' is " + widths[i] + " high wide");
            }

            Expect.Near(0.5507f * 0.0095f, TextMetrics.Measure("a", "", 0.0095f, 0.0f).X, "in a height of 0.0095");
            Expect.Near(2.0f * 0.5507f, TextMetrics.Measure("a", "", 2.0f, 0.0f).X, "twice the height is twice the width");
        }

        /// <summary>A sample of the 95 printable letters, each alone and ten in a row, as the game drew them (12-13, probe p43-text-widths), in line heights: letters whose advance and trail differ most from each other.</summary>
        public static void GameLetters(FakeWorld world)
        {
            FrameCases.Installed();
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
                Expect.Near(alone[i], TextMetrics.Measure(c, "", 1.0f, 0.0f).X, "'" + c + "' alone");
                Expect.Near(ten[i], TextMetrics.Measure(c + c + c + c + c + c + c + c + c + c, "", 1.0f, 0.0f).X, "'" + c + "' ten times");
            }
        }

        /// <summary>The line counts the game gave at the widths of the first round (12-12, probe p42-wrap-trailing-space, the width in line heights, 36 texts), 7 of which differed from a table that made each letter narrower: the game's font at one line height.</summary>
        public static void GameWrapCounts(FakeWorld world)
        {
            FrameCases.Installed();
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
                var laid = TextMetrics.Layout(texts[i], "", 1.0f, widths[i]);
                Expect.Equal(lines[i], laid.Count, "#" + (i + 1) + " '" + texts[i] + "' in " + widths[i]);
            }

            var two = TextMetrics.Layout("aaaaa aaaaa", "", 1.0f, 5.902f);
            Expect.Equal("aaaaa", two[0].Raw, "the first word: 5.983 does not fit 5.902");
            Expect.Equal("aaaaa", two[1].Raw, "the second");
        }

        /// <summary>A line that starts with spaces breaks at them when the word does not fit after them (12-13, probe p43-text-widths): "_aaaaa" in 2.2 line heights is the space, aaa and aa, 3 lines, not 2; a word that fits on a line of its own does not wait for the spaces.</summary>
        public static void WrapLeadingSpaces(FakeWorld world)
        {
            FrameCases.Installed();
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
                var laid = TextMetrics.Layout(texts[i], "", 1.0f, widths[i]);
                Expect.Equal(lines[i], laid.Count, "'" + texts[i] + "' in " + widths[i]);
            }

            var spaced = TextMetrics.Layout(" aaaaa", "", 1.0f, 2.2f);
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
