namespace Moonwell.Testing
{
    /// <summary>
    /// A 200-letter text of mixed letters, digits and kerned pairs, measured the plain way (Label.Measure's, on the one window ScreenHeight) and the widest way
    /// (Label.MeasureWidest's, on the seven common window heights and ScreenHeight), for timing them in .NET and in Lua. Not a case: TextSpeedTests in Moonwell.Lua.Tests times it.
    /// </summary>
    public static class TextMeasure
    {
        private static string text = "";

        /// <summary>Makes the 200-letter text and sets the window to 1080.</summary>
        public static void Setup()
        {
            var piece = "The quick brown fox jumps over 13 lazy dogs: 7 AVAs, To Wa. 1l1! WAVE Yo-yo, PA 7.7 ";
            text = "";
            while (text.Length < 200)
            {
                text += piece;
            }

            text = text.Substring(0, 200);
            TextMetrics.ScreenHeight = 1080;
        }

        /// <summary>The widths of the text added up over <c>count</c> plain measures at the label's text height 0.0095.</summary>
        public static float Plain(int count)
        {
            var sum = 0.0f;
            for (var i = 0; i < count; i++)
            {
                sum += TextMetrics.Measure(text, "", 0.0095f, 0.0f).X;
            }

            return sum;
        }

        /// <summary>The widths of the text added up over <c>count</c> widest measures.</summary>
        public static float Widest(int count)
        {
            var sum = 0.0f;
            for (var i = 0; i < count; i++)
            {
                sum += TextMetrics.MeasureWidest(text, "", 0.0095f, 0.0f).X;
            }

            return sum;
        }
    }
}
