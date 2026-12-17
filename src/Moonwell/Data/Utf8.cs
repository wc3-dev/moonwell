using System.Collections.Generic;
using System.Text;

namespace Moonwell
{
    /// <summary>A text's UTF-8 bytes and back: in the game a string is its UTF-8 bytes already, while .NET's is UTF-16.</summary>
    internal static class Utf8
    {
        // "å" is one character on .NET and its two bytes in the game's Lua.
        private static readonly bool BytesAlready = "å".Length == 2;

        /// <summary>Whether a character continues the letter before it: a byte 10xxxxxx in the game, a low surrogate on .NET.</summary>
        internal static bool IsInsideLetter(char c)
        {
            return BytesAlready ? (c & 0xC0) == 0x80 : c >= 0xDC00 && c <= 0xDFFF;
        }

        /// <summary>
        /// How many chars the letter that starts at a place of the text takes (at least 1): its UTF-8 bytes in the game (1 for a byte that starts no letter, or a letter cut short), a surrogate pair or one
        /// char on .NET. The same letters, whichever way the runtime holds them.
        /// </summary>
        internal static int LetterLength(string text, int at)
        {
            int c = text[at];
            if (!BytesAlready)
            {
                return c >= 0xD800 && c <= 0xDBFF && at + 1 < text.Length && text[at + 1] >= 0xDC00 && text[at + 1] <= 0xDFFF ? 2 : 1;
            }

            if (c < 0xC2 || c > 0xF4)
            {
                return 1;
            }

            var length = c < 0xE0 ? 2 : c < 0xF0 ? 3 : 4;
            if (at + length > text.Length)
            {
                return 1;
            }

            for (var k = 1; k < length; k++)
            {
                if ((text[at + k] & 0xC0) != 0x80)
                {
                    return 1;
                }
            }

            return length;
        }

        /// <summary>The code point of the letter of <paramref name="length"/> chars (from LetterLength) that starts at a place of the text; U+FFFD for a byte that is no letter in the game, a lone surrogate's own value on .NET.</summary>
        internal static int LetterCode(string text, int at, int length)
        {
            int c = text[at];
            if (length == 1)
            {
                return BytesAlready && c >= 0x80 ? 0xFFFD : c;
            }

            if (!BytesAlready)
            {
                return 0x10000 + ((c - 0xD800) << 10) + (text[at + 1] - 0xDC00);
            }

            var code = length == 2 ? c & 0x1F : length == 3 ? c & 0x0F : c & 0x07;
            for (var k = 1; k < length; k++)
            {
                code = (code << 6) | (text[at + k] & 0x3F);
            }

            return code;
        }

        /// <summary>How many letters the text has: a surrogate pair is one, and in the game so is a letter's UTF-8 bytes (a byte that is no letter counts as one).</summary>
        internal static int Letters(string text)
        {
            var count = 0;
            for (var at = 0; at < text.Length; at += LetterLength(text, at))
            {
                count++;
            }

            return count;
        }

        /// <summary>How many chars the first <paramref name="letters"/> letters of the text take (all of it when it has fewer).</summary>
        internal static int CharsOf(string text, int letters)
        {
            var at = 0;
            for (var count = 0; count < letters && at < text.Length; count++)
            {
                at += LetterLength(text, at);
            }

            return at;
        }

        /// <summary>The first <paramref name="letters"/> letters of the text, never half of one.</summary>
        internal static string Cut(string text, int letters)
        {
            return text.Substring(0, CharsOf(text, letters));
        }

        /// <summary>How many bytes the text is in UTF-8, as the game counts its length.</summary>
        internal static int ByteCount(string text)
        {
            return BytesAlready ? text.Length : Encode(text).Count;
        }

        /// <summary>The text in pieces of at most <paramref name="length"/>, none ending inside a letter unless no letter starts in a whole piece; the empty text is one empty piece.</summary>
        internal static List<string> Pieces(string text, int length)
        {
            var pieces = new List<string>();
            var start = 0;
            while (text.Length - start > length)
            {
                var end = start + length;
                while (end > start && IsInsideLetter(text[end]))
                {
                    end--;
                }

                // No letter starts in the whole piece, which only text that is no UTF-8 gives.
                if (end == start)
                {
                    end = start + length;
                }

                pieces.Add(text.Substring(start, end - start));
                start = end;
            }

            pieces.Add(text.Substring(start));
            return pieces;
        }

        /// <summary>The text's UTF-8 bytes, each 0 to 255.</summary>
        internal static List<int> Encode(string text)
        {
            var bytes = new List<int>();
            if (BytesAlready)
            {
                for (var i = 0; i < text.Length; i++)
                {
                    bytes.Add(text[i] & 255);
                }

                return bytes;
            }

            for (var i = 0; i < text.Length; i++)
            {
                int c = text[i];
                if (c >= 0xD800 && c <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF)
                {
                    c = 0x10000 + ((c - 0xD800) << 10) + (text[i + 1] - 0xDC00);
                    i++;
                }

                AddBytes(bytes, c);
            }

            return bytes;
        }

        /// <summary>Appends a letter by its code point: as .NET's chars, or as its UTF-8 bytes in the game.</summary>
        internal static void Append(StringBuilder text, int letter)
        {
            if (!BytesAlready)
            {
                text.Append(char.ConvertFromUtf32(letter));
                return;
            }

            var bytes = new List<int>();
            AddBytes(bytes, letter);
            for (var i = 0; i < bytes.Count; i++)
            {
                text.Append((char)bytes[i]);
            }
        }

        private static void AddBytes(List<int> bytes, int c)
        {
            if (c < 0x80)
            {
                bytes.Add(c);
            }
            else if (c < 0x800)
            {
                bytes.Add(0xC0 | (c >> 6));
                bytes.Add(0x80 | (c & 63));
            }
            else if (c < 0x10000)
            {
                bytes.Add(0xE0 | (c >> 12));
                bytes.Add(0x80 | ((c >> 6) & 63));
                bytes.Add(0x80 | (c & 63));
            }
            else
            {
                bytes.Add(0xF0 | (c >> 18));
                bytes.Add(0x80 | ((c >> 12) & 63));
                bytes.Add(0x80 | ((c >> 6) & 63));
                bytes.Add(0x80 | (c & 63));
            }
        }

        /// <summary>The text of some UTF-8 bytes; a sequence that is no letter reads as U+FFFD on .NET.</summary>
        internal static string Decode(List<int> bytes, int start, int count)
        {
            var text = new StringBuilder();
            var end = start + count;
            if (BytesAlready)
            {
                for (var i = start; i < end; i++)
                {
                    text.Append((char)bytes[i]);
                }

                return text.ToString();
            }

            var at = start;
            while (at < end)
            {
                var first = bytes[at];
                int c;
                int extra;
                if (first < 0x80)
                {
                    c = first;
                    extra = 0;
                }
                else if (first >= 0xF0)
                {
                    c = first & 7;
                    extra = 3;
                }
                else if (first >= 0xE0)
                {
                    c = first & 15;
                    extra = 2;
                }
                else
                {
                    c = first & 31;
                    extra = 1;
                }

                // As .NET decodes: a byte that cannot start a letter, or a letter cut short or written too long, is one U+FFFD.
                var ok = first < 0x80 || (first >= 0xC2 && first <= 0xF4);
                var k = 1;
                for (; ok && k <= extra && at + k < end; k++)
                {
                    var next = bytes[at + k];
                    var low = k > 1 ? 0x80 : first == 0xE0 ? 0xA0 : first == 0xF0 ? 0x90 : 0x80;
                    var high = k > 1 ? 0xBF : first == 0xED ? 0x9F : first == 0xF4 ? 0x8F : 0xBF;
                    if (next < low || next > high)
                    {
                        break;
                    }

                    c = (c << 6) | (next & 63);
                }

                if (k <= extra)
                {
                    text.Append("\uFFFD");
                    at += k;
                    continue;
                }

                at += extra + 1;
                text.Append(char.ConvertFromUtf32(c));
            }

            return text.ToString();
        }
    }
}
