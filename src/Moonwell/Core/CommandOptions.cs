namespace Moonwell
{
    /// <summary>How a chat command matches the word after the dash: <c>Command("rr", heard, new CommandOptions { Prefix = true })</c>.</summary>
    public sealed class CommandOptions
    {
        /// <summary>
        /// Whether the command hears every word that starts with its name, not only the name: <c>Command("rr", ...)</c> with a
        /// prefix hears "-rr", "-rr1" and "-rr 5", and its rest is what follows the name, trimmed ("", "1", "5"), in the case
        /// typed. The name matches in any case, also with <see cref="Exact"/>. Off by default: the command then hears the whole word.
        /// </summary>
        public bool Prefix { get; set; }

        /// <summary>
        /// Whether the command keeps what was typed, for a map that cuts the line as an older script did: the name still matches in any case, so
        /// <c>Command("zoom", ..., new CommandOptions { Exact = true })</c> hears "-zoom" and "-ZOOM", and <c>rest</c> is
        /// everything after the name, untrimmed: "-zoom  2000" gives "  2000", "-zoom 2000" gives " 2000", "-zoom" gives "".
        /// With <see cref="Prefix"/> it hears every word that starts with the name, in any case, and "-rr1" gives "1".
        /// Off by default: the rest is then trimmed. The name matches in any case either way, as the game's own chat event minds no case,
        /// also with an exact match (seen 12-04).
        /// </summary>
        public bool Exact { get; set; }
    }
}
