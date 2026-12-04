using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// The names of a JASS script that Lua cannot take, renamed before it is turned into Lua (backlog J277): a Lua keyword JASS
    /// does not have (<c>in</c>, <c>do</c>, <c>end</c>) is not valid Lua as a name, and a global of the game's Lua or of Moonwell's
    /// compiled script (<c>os</c>, <c>string</c>, <c>System</c>) is replaced, or hidden from the code that calls it, when a script's
    /// global, function, local or parameter has its name. The new name is the old one with <c>old_</c> before it (<c>old2_</c> and so on if that is taken), one no
    /// other name of the script, <c>common.j</c> or <c>Blizzard.j</c> has.
    /// </summary>
    internal static class JassNames
    {
        // What JASS reads as its own words; a name here is never a name of the script, so it is never renamed.
        private static readonly HashSet<string> JassWords = new(StringComparer.Ordinal)
        {
            "and", "array", "call", "constant", "debug", "else", "elseif", "endfunction", "endglobals", "endif", "endloop", "extends",
            "exitwhen", "false", "function", "globals", "if", "local", "loop", "native", "not", "nothing", "null", "or", "returns",
            "return", "set", "takes", "then", "true", "type",
        };

        // Lua 5.3's keywords, and the globals of the game's Lua (Lua 5.3's standard library, as the game has it) a script must not take.
        private static readonly HashSet<string> LuaNames = new(StringComparer.Ordinal)
        {
            "and", "break", "do", "else", "elseif", "end", "false", "for", "function", "goto", "if", "in", "local", "nil", "not", "or",
            "repeat", "return", "then", "true", "until", "while",
            "_G", "_ENV", "_VERSION", "assert", "collectgarbage", "coroutine", "debug", "dofile", "error", "getmetatable", "io",
            "ipairs", "load", "loadfile", "math", "next", "os", "package", "pairs", "pcall", "print", "rawequal", "rawget", "rawlen",
            "rawset", "require", "select", "setmetatable", "string", "table", "tonumber", "tostring", "type", "utf8", "xpcall",
            "bit", "loadstring", "module", "unpack",
        };

        // The globals Moonwell's compiled script makes: CSharp.lua's System and typeof. Moonwell's own Lua functions all begin with
        // Moonwell. CS is not one of them: it is the global xLua, a Unity Lua bridge, uses, so a JASS name CS is kept.
        private static readonly HashSet<string> RuntimeNames = new(StringComparer.Ordinal) { "System", "typeof" };

        private const string Starts = "Moonwell";

        private const string Prefix = "old_";

        /// <summary>What <see cref="Rename"/> made of a script.</summary>
        /// <param name="Jass">The script with the names changed.</param>
        /// <param name="Renamed">Each name changed, to the one it became.</param>
        /// <param name="InStrings">Renamed names that a string of the script is exactly (other than in ExecuteFunc, which is followed), which may name one at run time and are not changed.</param>
        internal sealed record Result(string Jass, IReadOnlyDictionary<string, string> Renamed, IReadOnlyList<string> InStrings);

        /// <summary>True for a name Lua or Moonwell's compiled script owns, which a JASS name must not be.</summary>
        internal static bool IsReserved(string name) =>
            !JassWords.Contains(name) && (LuaNames.Contains(name) || RuntimeNames.Contains(name) || name.StartsWith(Starts, StringComparison.Ordinal));

        /// <summary>Renames each name of the script that is reserved, wherever it stands outside strings and comments.</summary>
        /// <param name="jass">The script.</param>
        /// <param name="otherJass">The scripts whose names the new ones must not take (common.j and Blizzard.j).</param>
        internal static Result Rename(string jass, IEnumerable<string> otherJass)
        {
            var tokens = Tokens(jass).ToList();
            var typeAt = new HashSet<int>(tokens.Where((token, index) => token.Text == "string" && IsType(tokens, index)).Select(token => token.Start));
            var renamed = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var name in tokens.Where(token => token.Kind == Kind.Name && IsReserved(token.Text) && !typeAt.Contains(token.Start)).Select(token => token.Text).Distinct())
            {
                renamed[name] = name;
            }

            if (renamed.Count == 0)
            {
                return new Result(jass, renamed, Array.Empty<string>());
            }

            var taken = new HashSet<string>(tokens.Where(token => token.Kind == Kind.Name).Select(token => token.Text), StringComparer.Ordinal);
            foreach (var other in otherJass)
            {
                taken.UnionWith(Tokens(other).Where(token => token.Kind == Kind.Name).Select(token => token.Text));
            }

            foreach (var name in renamed.Keys.ToList())
            {
                // A prefix, as JASS names may not end in an underscore; it takes the name out of the reserved ones (none begins with old),
                // so the loop ends.
                var candidate = Prefix + name;
                for (var count = 2; taken.Contains(candidate); count++)
                {
                    candidate = "old" + count + "_" + name;
                }

                taken.Add(candidate);
                renamed[name] = candidate;
            }

            var text = new StringBuilder(jass.Length + 16);
            var inStrings = new List<string>();
            var position = 0;
            for (var index = 0; index < tokens.Count; index++)
            {
                var token = tokens[index];
                string? replacement = null;
                if (token.Kind == Kind.Name && !typeAt.Contains(token.Start) && renamed.TryGetValue(token.Text, out var one))
                {
                    replacement = one;
                }
                else if (token.Kind == Kind.Text && token.Text.Length >= 2 && renamed.TryGetValue(token.Text.Substring(1, token.Text.Length - 2), out var inside))
                {
                    // shortcut: only ExecuteFunc("name") is followed into a string; any other string that is a renamed name (a
                    // variable event's "udg_x", a name another call takes) is reported, as it may name the script's name at run time.
                    // Revisit when a map is seen to need another call followed.
                    if (index >= 2 && tokens[index - 1].Text == "(" && tokens[index - 2].Text == "ExecuteFunc")
                    {
                        replacement = "\"" + inside + "\"";
                    }
                    else if (!inStrings.Contains(token.Text.Substring(1, token.Text.Length - 2)))
                    {
                        inStrings.Add(token.Text.Substring(1, token.Text.Length - 2));
                    }
                }

                if (replacement != null)
                {
                    text.Append(jass, position, token.Start - position).Append(replacement);
                    position = token.Start + token.Text.Length;
                }
            }

            text.Append(jass, position, jass.Length - position);
            return new Result(text.ToString(), renamed, inStrings);
        }

        // string is JASS's type as well as Lua's library: it is the type where a type goes (after takes, returns, local, constant, or
        // before a name or array), and a name anywhere else.
        private static bool IsType(List<Token> tokens, int index)
        {
            var previous = index > 0 ? tokens[index - 1].Text : string.Empty;
            var next = index + 1 < tokens.Count ? tokens[index + 1] : default;
            return previous is "takes" or "returns" or "local" or "constant" or "extends"
                || (next.Kind == Kind.Name && (next.Text == "array" || !JassWords.Contains(next.Text)));
        }

        private enum Kind
        {
            Name,
            Text,
            Other,
        }

        private readonly record struct Token(Kind Kind, int Start, string Text);

        // The names, strings and single characters of JASS, leaving comments, raw codes ('Hpal') and numbers out as names.
        private static IEnumerable<Token> Tokens(string text)
        {
            var at = 0;
            while (at < text.Length)
            {
                var c = text[at];
                if (c == '/' && at + 1 < text.Length && text[at + 1] == '/')
                {
                    while (at < text.Length && text[at] != '\n')
                    {
                        at++;
                    }
                }
                else if (c == '"' || c == '\'')
                {
                    var start = at++;
                    while (at < text.Length && text[at] != c)
                    {
                        at += text[at] == '\\' && at + 1 < text.Length ? 2 : 1;
                    }

                    at = Math.Min(text.Length, at + 1);
                    yield return new Token(c == '"' ? Kind.Text : Kind.Other, start, text.Substring(start, at - start));
                }
                else if (char.IsLetter(c) || c == '_')
                {
                    var start = at;
                    while (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '_'))
                    {
                        at++;
                    }

                    yield return new Token(Kind.Name, start, text.Substring(start, at - start));
                }
                else if (char.IsDigit(c) || c == '$')
                {
                    // A number, 0x1F and $FF among them, is no name.
                    while (at < text.Length && (char.IsLetterOrDigit(text[at]) || text[at] == '_' || text[at] == '$' || text[at] == '.'))
                    {
                        at++;
                    }
                }
                else
                {
                    if (!char.IsWhiteSpace(c))
                    {
                        yield return new Token(Kind.Other, at, c.ToString());
                    }

                    at++;
                }
            }
        }
    }
}
