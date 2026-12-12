using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>What a typed line made of a save: a whole code, a part that waits for the rest, or a refusal.</summary>
    public enum TypedStatus
    {
        /// <summary>The line is a whole code, or the last part came: <see cref="TypedCode.Code"/> is the code to give <c>SaveGame.FromCode</c>.</summary>
        Code,

        /// <summary>The line is a good part and more are to be typed: <see cref="TypedCode.Message"/> says which.</summary>
        Waiting,

        /// <summary>The line is a part that does not fit: <see cref="TypedCode.Message"/> says why. Nothing typed before is lost, unless it was a part 1 of another code.</summary>
        Refused,
    }

    /// <summary>The result of <c>SaveGame.Typed</c> (since 0.39.0).</summary>
    public sealed class TypedCode
    {
        /// <summary>What the line made of the typing.</summary>
        public TypedStatus Status { get; internal set; }

        /// <summary>The code to read with <c>SaveGame.FromCode</c> when <see cref="Status"/> is <see cref="TypedStatus.Code"/>; empty otherwise.</summary>
        public string Code { get; internal set; } = "";

        /// <summary>A line for the player to read: which part comes next, or why a part was refused; empty for a whole code.</summary>
        public string Message { get; internal set; } = "";
    }

    /// <summary>
    /// A code too long for one chat line in numbered parts the player types one after another (since 0.39.0). A part line is
    /// <c>k/n LLLL...</c>: its number and the count, a space, then letters: 2 for the code's tag (10 bits of a hash of the whole
    /// code, the same in every part, so a part of another code is known), 2 for the part's own check (10 bits of a hash of its
    /// number, the count, the tag and its letters, so a mistyped letter or a swapped number is known at once) and up to 113
    /// of the code's letters, without dashes. The seal over the whole code, which is what a save is read by, checks the
    /// joined code at the end.
    /// </summary>
    internal static class SaveParts
    {
        /// <summary>A chat line holds 127 characters, and "-load " takes 6.</summary>
        internal const int Line = 121;

        /// <summary>The most parts: 8 of 113 letters are 904 letters, 565 bytes of save, which is as much as a player will type.</summary>
        internal const int MostParts = 8;

        // After "k/n " (4 characters, one digit each as there are at most 8 parts) come 2 letters of the tag and 2 of the check.
        private const int Header = 4;

        private const int Chunk = Line - 4 - Header;

        private static Dictionary<Player, Pending>? pending;

        /// <summary>The lines to type for a code's plain letters: none when it needs more than <see cref="MostParts"/>.</summary>
        internal static List<string> Split(string letters)
        {
            var lines = new List<string>();
            var count = (letters.Length + Chunk - 1) / Chunk;
            if (count < 2 || count > MostParts)
            {
                return lines;
            }

            var tag = TagOf(letters);
            for (var k = 1; k <= count; k++)
            {
                var start = (k - 1) * Chunk;
                var length = letters.Length - start < Chunk ? letters.Length - start : Chunk;
                var body = letters.Substring(start, length);
                var check = CheckOf(k, count, tag, body);
                lines.Add(k + "/" + count + " " + Pair(tag) + Pair(check) + body);
            }

            return lines;
        }

        internal static void Reset()
        {
            pending = null;
        }

        internal static void Forget(Player player)
        {
            pending?.Remove(player);
        }

        /// <summary>Takes a line a player typed after "-load ".</summary>
        internal static TypedCode Take(Player player, string text)
        {
            var result = new TypedCode();
            var line = text.Trim();
            var number = 0;
            var count = 0;
            var rest = "";
            if (!IsPart(line, ref number, ref count, ref rest))
            {
                result.Status = TypedStatus.Code;
                result.Code = line;
                return result;
            }

            if (count < 2 || count > MostParts || number < 1 || number > count)
            {
                return Refuse(result, "\"" + number + "/" + count + "\" is no part: a code has 2 to " + MostParts + " parts, from 1/n to n/n");
            }

            var letters = CodeLetters.Canonical(rest);
            if (letters == null || letters.Length <= 4 || letters.Length > 4 + Chunk)
            {
                return Refuse(result, "Part " + number + "/" + count + " is not typed right: type it again, as it was given");
            }

            var tag = CodeLetters.Value(letters[0]) * 32 + CodeLetters.Value(letters[1]);
            var check = CodeLetters.Value(letters[2]) * 32 + CodeLetters.Value(letters[3]);
            var body = letters.Substring(4);
            if (check != CheckOf(number, count, tag, body))
            {
                return Refuse(result, "Part " + number + "/" + count + " has a wrong letter or is cut off: type it again");
            }

            if (pending == null)
            {
                pending = new Dictionary<Player, Pending>();
            }

            pending.TryGetValue(player, out var held);
            if (held != null && number == 1 && (held.Tag != tag || held.Count != count || (held.Bodies.Count > 0 && held.Bodies[0] != body)))
            {
                // A part 1 of another code starts over, one with the same tag and count too if its letters differ: two codes can share a tag.
                held = null;
            }

            if (held == null)
            {
                if (number != 1)
                {
                    return Refuse(result, "Type part 1/" + count + " first, then the rest in order");
                }

                held = new Pending { Tag = tag, Count = count };
                pending[player] = held;
            }
            else if (held.Tag != tag || held.Count != count)
            {
                return Refuse(result, "Part " + number + "/" + count + " is from another code than the parts before it: type part " + (held.Bodies.Count + 1) + "/" + held.Count + " of the first code, or start another code with its part 1");
            }
            else if (number <= held.Bodies.Count && held.Bodies[number - 1] != body)
            {
                return Refuse(result, "Part " + number + "/" + count + " is from another code than the parts before it, though it looks the same: type part " + (held.Bodies.Count + 1) + "/" + count + " of the first code, or start another code with its part 1");
            }
            else if (number <= held.Bodies.Count)
            {
                return Refuse(result, "Part " + number + "/" + count + " was already typed: type part " + (held.Bodies.Count + 1) + "/" + count);
            }
            else if (number > held.Bodies.Count + 1)
            {
                return Refuse(result, "Part " + number + "/" + count + " comes too soon: type part " + (held.Bodies.Count + 1) + "/" + count + " first");
            }

            held.Bodies.Add(body);
            if (held.Bodies.Count < count)
            {
                result.Status = TypedStatus.Waiting;
                result.Message = "Part " + number + "/" + count + " taken: type part " + (number + 1) + "/" + count;
                return result;
            }

            pending.Remove(player);
            var joined = new StringBuilder();
            for (var i = 0; i < held.Bodies.Count; i++)
            {
                joined.Append(held.Bodies[i]);
            }

            // shortcut: the tag is 10 bits, so parts of two codes can share it and only the next part can differ; the tag of the joined letters is the last check, and the seal in FromCode still decides whether the code is a save. A mix whose tag happens to agree too (about 1 in 1000 of the mixes) is left to the seal.
            if (TagOf(joined.ToString()) != tag)
            {
                return Refuse(result, "The parts are not of one code: type them again, from part 1/" + count);
            }

            result.Status = TypedStatus.Code;
            result.Code = joined.ToString();
            return result;
        }

        private static TypedCode Refuse(TypedCode result, string message)
        {
            result.Status = TypedStatus.Refused;
            result.Message = message;
            return result;
        }

        // "k/n rest": digits, a slash, digits, then a space or the end; false for anything else, which is a whole code.
        private static bool IsPart(string line, ref int number, ref int count, ref string rest)
        {
            var i = 0;
            var first = Digits(line, ref i, ref number);
            if (!first || i >= line.Length || line[i] != '/')
            {
                return false;
            }

            i++;
            if (!Digits(line, ref i, ref count) || (i < line.Length && line[i] != ' '))
            {
                return false;
            }

            rest = line.Substring(i);
            return true;
        }

        private static bool Digits(string line, ref int at, ref int value)
        {
            var start = at;
            value = 0;
            while (at < line.Length && line[at] >= '0' && line[at] <= '9' && at - start < 4)
            {
                value = value * 10 + (line[at] - '0');
                at++;
            }

            return at > start;
        }

        private static int TagOf(string letters)
        {
            var hash = 7;
            for (var i = 0; i < letters.Length; i++)
            {
                hash = (hash * 37 + CodeLetters.Value(letters[i]) + 1) % 32749;
            }

            return hash & 1023;
        }

        private static int CheckOf(int number, int count, int tag, string body)
        {
            var hash = 11;
            hash = (hash * 41 + number) % 32749;
            hash = (hash * 41 + count) % 32749;
            hash = (hash * 41 + tag) % 32749;
            for (var i = 0; i < body.Length; i++)
            {
                hash = (hash * 41 + CodeLetters.Value(body[i]) + 1) % 32749;
            }

            return hash & 1023;
        }

        private static string Pair(int value)
        {
            var pair = new StringBuilder();
            pair.Append(CodeLetters.Letter(value >> 5));
            pair.Append(CodeLetters.Letter(value));
            return pair.ToString();
        }

        private sealed class Pending
        {
            internal int Tag { get; set; }

            internal int Count { get; set; }

            internal List<string> Bodies { get; } = new List<string>();
        }
    }
}
