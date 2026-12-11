namespace Moonwell
{
    /// <summary>What a Label does with text that does not fit its box.</summary>
    public enum TextOverflow
    {
        /// <summary>The game's own: the text is all drawn, past the box.</summary>
        Show,

        /// <summary>The text is wrapped at the label's Width and the lines that fit its Height are drawn.</summary>
        Clip,

        /// <summary>As Clip, from the label's ScrollLine, which the mouse wheel over the label moves.</summary>
        Scroll,
    }
}