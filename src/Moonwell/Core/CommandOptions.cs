namespace Moonwell
{
    /// <summary>How a chat command matches the word after the dash: <c>Command("rr", heard, new CommandOptions { Prefix = true })</c>.</summary>
    public sealed class CommandOptions
    {
        /// <summary>
        /// Whether the command hears every word that starts with its name, not only the name: <c>Command("rr", ...)</c> with a
        /// prefix hears "-rr", "-rr1" and "-rr 5", and its rest is what follows the name, trimmed ("", "1", "5"), in the case
        /// typed. The name still matches in any case. Off by default: the command then hears the whole word.
        /// </summary>
        public bool Prefix { get; set; }
    }
}
