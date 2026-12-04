using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>
    /// Cases for the library members the fork's Lua core lacked or answered wrongly until CoreSystem 2.0.3-moonwell.9
    /// (backlog F2), which MW0030 rejected, and for the forms the compiler writes right since 2.0.4-moonwell.16 (F12, F14)
    /// and 2.0.4-moonwell.18 (F16, F17); and for the string members CoreSystem 2.0.3-moonwell.14 answers as .NET does (C66
    /// to C68): the three that never ended each have a case of their own, so one that hangs cannot hide another; and for the
    /// members CoreSystem 2.0.3-moonwell.15 answers as .NET does (C74 to C80), and those 2.0.3-moonwell.16 does (C94, C95,
    /// C102 to C104).
    /// </summary>
    public static class LibraryCases
    {
        /// <summary>Members of Dictionary, List, Queue, Stack, HashSet and Array (F2).</summary>
        public static void Collections(FakeWorld world)
        {
            var gold = new Dictionary<string, int> { ["a"] = 1 };
            Expect.Equal(1, gold.GetValueOrDefault("a"), "GetValueOrDefault");
            Expect.Equal(7, gold.GetValueOrDefault("b", 7), "GetValueOrDefault with a default");
            Expect.True(gold.Remove("a", out var removed) && removed == 1 && gold.Count == 0, "Remove with its value");
            var pairs = new Dictionary<int, string> { [1] = "x" }.ToList();
            Expect.Equal(1, pairs[0].Key, "a Dictionary's pairs keep their Key");
            Expect.Equal("2,4", string.Join(",", new List<int> { 1, 2 }.ConvertAll(i => i * 2)), "ConvertAll");
            Expect.True(!new Queue<int>().TryPeek(out var none) && none == 0, "TryPeek of an empty Queue");
            var stack = new Stack<int>();
            stack.Push(3);
            Expect.True(stack.TryPop(out var top) && top == 3 && stack.Count == 0, "TryPop");
            Expect.True(new HashSet<int> { 1, 2 }.SetEquals(new[] { 2, 1 }), "SetEquals");
            var keys = new[] { 2, 1 };
            var items = new[] { "b", "a" };
            Array.Sort(keys, items);
            Expect.Equal("a,b", string.Join(",", items), "Sort of keys and items");
        }

        /// <summary>LINQ members the core lacked, and a Take that runs twice (F2).</summary>
        public static void Linq(FakeWorld world)
        {
            var numbers = new List<int> { 1, 2, 3, 4 };
            Expect.Equal("0,1,2,3,4,5", string.Join(",", numbers.Prepend(0).Append(5)), "Prepend and Append");
            Expect.Equal("3,4 1,2", string.Join(",", numbers.TakeLast(2)) + " " + string.Join(",", numbers.SkipLast(2)), "TakeLast and SkipLast");
            Expect.Equal(2, numbers.Chunk(3).Count(), "Chunk");
            Expect.Equal("1a 2b", string.Join(" ", numbers.Zip(new[] { "a", "b" }).Select(p => p.First + p.Second)), "Zip into tuples");
            Expect.Equal("1,2", string.Join(",", numbers.DistinctBy(i => i % 2)), "DistinctBy");
            Expect.Equal("1=2 0=2", string.Join(" ", numbers.CountBy(i => i % 2).Select(p => p.Key + "=" + p.Value)), "CountBy");
            Expect.Equal(2, numbers.ToLookup(i => i % 2)[0].Count(), "ToLookup");
            Expect.Equal("9", string.Join(",", new List<int>().DefaultIfEmpty(9)), "DefaultIfEmpty with a value");
            var first = numbers.Take(2);
            Expect.Equal(4, first.Count() + first.Count(), "Take enumerated twice");
        }

        /// <summary>StringBuilder, char and string members the core lacked, and a % given to Replace (F2).</summary>
        public static void Text(FakeWorld world)
        {
            var sb = new StringBuilder("banana");
            sb.Replace("an", "AN").Insert(0, '>').Remove(1, 1);
            Expect.Equal(">ANANa", sb.ToString(), "Replace, Insert of a char and Remove");
            Expect.Equal("AN", sb.ToString(1, 2), "ToString of a range");
            Expect.Equal("a, b", new StringBuilder().AppendJoin(", ", "a", "b").ToString(), "AppendJoin");
            Expect.True(char.IsAsciiDigit('7') && !char.IsAscii((char)233) && char.IsBetween('m', 'a', 'z'), "char's ASCII helpers");
            Expect.Equal("a%b", "a-b".Replace("-", "%"), "Replace with a %");
            Expect.Equal("a|b", "a\r\nb".ReplaceLineEndings("|"), "ReplaceLineEndings");
            Expect.Equal(2, "hé".EnumerateRunes().Count(), "EnumerateRunes");
        }

        /// <summary>Number formats as .NET writes them (decision 120), and the number members the core lacked (F2).</summary>
        public static void Numbers(FakeWorld world)
        {
            Expect.Equal("1,234,567", 1234567.ToString("N0"), "N0");
            Expect.Equal("-005", (-5).ToString("D3"), "D3 of a negative");
            Expect.Equal("1.5000000000", 1.5f.ToString("F10"), "F10");
            Expect.Equal("1,235", 1234.5f.ToString("#,##0"), "a custom format");
            Expect.Equal("07", 7.ToString("00"), "a custom format of an int");
            Expect.Equal("2.50E+001", 25.ToString("E2"), "E2");
            Expect.Equal("3 -2", Math.DivRem(17, 5, out var rest) + " " + Math.DivRem(-17, 5).Remainder, "DivRem toward zero");
            Expect.Equal(int.MinValue, int.RotateLeft(1, 31), "RotateLeft");
            Expect.Equal(8, int.PopCount(255), "PopCount");
            Expect.Equal("000AFF", Convert.ToHexString(new byte[] { 0, 10, 255 }), "ToHexString");
            Expect.True(HashCode.Combine(1, 2) == HashCode.Combine(1, 2), "HashCode.Combine");
        }

        /// <summary>StringComparer, BitArray and Span members the core lacked (F2).</summary>
        public static void Types(FakeWorld world)
        {
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase) { ["Footman"] = 1 };
            Expect.Equal(1, counts["FOOTMAN"], "a Dictionary with OrdinalIgnoreCase");
            var bits = new BitArray(4);
            bits[2] = true;
            Expect.True(bits.Get(2) && !bits[1] && bits.HasAnySet(), "BitArray");
            var items = new[] { 1, 2, 3 };
            items.AsSpan(1).Fill(9);
            Expect.Equal("1,9,9", string.Join(",", items), "Span.Fill");
        }

        /// <summary>
        /// A local of one switch section used in another, an out struct from a Dictionary, an out call in a conditional's
        /// branch, an int's >> (F12, F14, F16), a struct set field by field in an if or another switch section (F17), and
        /// an initializer's values converted, foreach over a span with them (F19).
        /// </summary>
        public static void Forms(FakeWorld world)
        {
            Expect.Equal(14, SectionLocal(1), "a local of another switch section");
            var spots = new Dictionary<int, Spot> { [1] = new Spot() };
            spots.TryGetValue(1, out var spot);
            spot.X = 9;
            Expect.Equal(0, spots[1].X, "an out struct is a copy");
            string? key = null;
            var found = new Dictionary<string, int> { ["a"] = 1 };
            Expect.Equal(5, key == null ? 5 : found.TryGetValue(key, out var value) ? value : 7, "an out call runs only in its branch");
            Expect.Equal(-4, ShiftRight(-8, 1), "an int's >> keeps its sign");
            Expect.Equal(-3, ShiftRight(-5, 33), "an int's >> takes its count mod 32");
            Expect.Equal(3, FieldsInAnIf(true), "a struct set field by field in an if");
            Expect.Equal(5, FieldsInAnotherSection(1), "a struct set field by field in another switch section");
            Expect.Equal("int 3", new Holder { Value = 3 }.Value!.Text, "a member's user-defined conversion in an initializer");
            Expect.Equal("int 4", new List<Named> { 4 }[0].Text, "Add's user-defined conversion in an initializer");
            Expect.True(new List<float> { 16777217 }[0] == 16777216.0f, "an int given to a float in an initializer");
            var sum = 0;
            foreach (var item in new[] { 1, 2, 3 }.AsSpan(1))
            {
                sum += item;
            }

            Expect.Equal(5, sum, "foreach over a span");
        }

        /// <summary>Split at an empty text, which never ended (C66, CoreSystem 2.0.3-moonwell.14): .NET gives the text whole.</summary>
        public static void SplitEmptyText(FakeWorld world)
        {
            Expect.Equal("1:abc", Parts("abc".Split("")), "Split(\"\")");
            Expect.Equal("1:", Parts("".Split("")), "Split(\"\") of an empty text");
            Expect.Equal("1:abc", Parts("abc".Split("", StringSplitOptions.RemoveEmptyEntries)), "with RemoveEmptyEntries");
            Expect.Equal("1:a", Parts(" a ".Split("", StringSplitOptions.TrimEntries)), "with TrimEntries");
        }

        /// <summary>Split with an empty text among its separators, which never ended (C66, CoreSystem 2.0.3-moonwell.14).</summary>
        public static void SplitEmptyAmongSeparators(FakeWorld world)
        {
            Expect.Equal("1:abc", Parts("abc".Split(new[] { "" }, StringSplitOptions.None)), "the only separator");
            Expect.Equal("2:a|b", Parts("a,b".Split(new[] { "", "," }, StringSplitOptions.None)), "before a comma");
            Expect.Equal("2:a|b", Parts("a,b".Split(new[] { ",", "" }, StringSplitOptions.None)), "after a comma");
        }

        /// <summary>LastIndexOf of an empty text, which never ended (C66, CoreSystem 2.0.3-moonwell.14).</summary>
        public static void LastIndexOfEmpty(FakeWorld world)
        {
            Expect.Equal(3, "abc".LastIndexOf(""), "LastIndexOf(\"\")");
            Expect.Equal(0, "".LastIndexOf(""), "of an empty text");
            Expect.Equal(2, "abc".LastIndexOf("", 1), "from an index");
            Expect.Equal(3, "abc".LastIndexOf("", 2, 2), "in a range");
            Expect.Equal(3, "abc".LastIndexOf("", StringComparison.OrdinalIgnoreCase), "ignoring case");
        }

        /// <summary>Split at two or more chars written out, which split at the first only (C67).</summary>
        public static void SplitChars(FakeWorld world)
        {
            Expect.Equal("3:a|b|c", Parts("a,b;c".Split(',', ';')), "two chars");
            Expect.Equal("4:a|b|c|d", Parts("a,b;c:d".Split(',', ';', ':')), "three chars");
            Expect.Equal("3:a|b|c", Parts("a]b[c".Split(']', '[')), "two of Lua's pattern signs");
            Expect.Equal("3:a|b|c", Parts("a,b;c".Split(new[] { ',', ';' })), "an array of chars");
        }

        /// <summary>LastIndexOf finds an overlapping match and gives -1 on an empty text (C67).</summary>
        public static void LastIndexOfOverlap(FakeWorld world)
        {
            Expect.Equal(1, "aaa".LastIndexOf("aa"), "an overlapping match");
            Expect.Equal(2, "ababab".LastIndexOf("abab"), "a longer one");
            Expect.Equal(1, "aaaa".LastIndexOf("aa", 2), "from an index");
            Expect.Equal(2, "aAaA".LastIndexOf("aa", StringComparison.OrdinalIgnoreCase), "ignoring case");
            Expect.Equal(-1, "".LastIndexOf("a"), "a text in an empty text");
            Expect.Equal(-1, "".LastIndexOf('c'), "a char in an empty text");
        }

        /// <summary>Split with TrimEntries trims each part (C67).</summary>
        public static void SplitTrimEntries(FakeWorld world)
        {
            Expect.Equal("2:a|b", Parts(" a , b ".Split(',', StringSplitOptions.TrimEntries)), "at a char");
            Expect.Equal("2:a|b", Parts("a, ,b".Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)), "with RemoveEmptyEntries");
            Expect.Equal("2:a|b", Parts(" a ; b ".Split(";", StringSplitOptions.TrimEntries)), "at a text");
            Expect.Equal("2:a|b , c", Parts(" a , b , c ".Split(',', 2, StringSplitOptions.TrimEntries)), "with a count");
        }

        /// <summary>Split with no separator, or a null or empty set of chars, splits at white space (C67).</summary>
        public static void SplitWhiteSpace(FakeWorld world)
        {
            Expect.Equal("3:a|b|c", Parts("a b\tc".Split()), "Split()");
            Expect.Equal("3:a|b|c", Parts("a b\tc".Split((char[]?)null)), "a null set");
            Expect.Equal("3:a|b|c", Parts("a b\tc".Split(new char[0])), "an empty set");
            Expect.Equal("2:a|b", Parts("a  b".Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)), "with RemoveEmptyEntries");
            Expect.Equal("3:a|b|c", Parts("a\nb\rc".Split()), "at line ends");
        }

        /// <summary>Split at three or more texts finds the earliest in the text, the first listed where two start at one place (C67).</summary>
        public static void SplitEarliestText(FakeWorld world)
        {
            Expect.Equal("4:a|b|c|d", Parts("a,b;c|d".Split(new[] { ";", "|", "," }, StringSplitOptions.None)), "three texts");
            Expect.Equal("3:a|b|c", Parts("aXYbXc".Split(new[] { "XY", "X" }, StringSplitOptions.None)), "the longer listed first");
            Expect.Equal("2:a|Yb", Parts("aXYb".Split(new[] { "X", "XY" }, StringSplitOptions.None)), "the shorter listed first");
            Expect.Equal("4:one||two|three", Parts("one--two-three".Split(new[] { "-", "--" }, StringSplitOptions.None)), "a text inside another");
        }

        /// <summary>Split with a count of 0 gives no parts, and with a negative count throws (C67).</summary>
        public static void SplitCount(FakeWorld world)
        {
            Expect.Equal("0:", Parts("a,b,c".Split(',', 0)), "a count of 0 at a char");
            Expect.Equal("0:", Parts("a,b,c".Split(",", 0)), "a count of 0 at a text");
            Expect.Equal("1:a,b,c", Parts("a,b,c".Split(',', 1)), "a count of 1");
            Expect.Throws<ArgumentOutOfRangeException>(() => "a,b,c".Split(',', -1), "a negative count");
        }

        /// <summary>Replace honours its comparison and throws for an empty old text (C67).</summary>
        public static void ReplaceComparison(FakeWorld world)
        {
            Expect.Equal("axc", "aBc".Replace("b", "x", StringComparison.OrdinalIgnoreCase), "OrdinalIgnoreCase");
            Expect.Equal("aBc", "aBc".Replace("b", "x", StringComparison.Ordinal), "Ordinal");
            Expect.Equal("axc", "aBc".Replace("b", "x", true, CultureInfo.InvariantCulture), "ignoreCase true");
            Expect.Equal("%%", "AbAB".Replace("ab", "%", StringComparison.OrdinalIgnoreCase), "every match, ignoring case");
            Expect.Throws<ArgumentException>(() => "abc".Replace("", "x"), "an empty old text");
        }

        /// <summary>The trims and IndexOfAny given an empty set of chars (C67): a trim takes white space, IndexOfAny finds nothing.</summary>
        public static void EmptyCharSets(FakeWorld world)
        {
            Expect.Equal("a", "  a ".Trim(new char[0]), "Trim");
            Expect.Equal("a ", "  a ".TrimStart(new char[0]), "TrimStart");
            Expect.Equal("  a", "  a ".TrimEnd((char[]?)null), "TrimEnd of a null set");
            Expect.Equal(-1, "abc".IndexOfAny(new char[0]), "IndexOfAny");
            Expect.Equal(-1, "abc".LastIndexOfAny(new char[0]), "LastIndexOfAny");
        }

        /// <summary>A span of chars as the set of Split, and a collection expression as the set of Split and the trims (C67).</summary>
        public static void SpanCharSets(FakeWorld world)
        {
            Expect.Equal("3:a|b|c", Parts("a,b;c".Split(",;".AsSpan())), "Split at a span");
            Expect.Equal("3:a|b|c", Parts("a,b;c".Split([',', ';'])), "Split at a collection expression");
            Expect.Equal("a", "xxaxx".Trim(['x']), "Trim of a collection expression");
            Expect.Equal("axx", "xxaxx".TrimStart(['x']), "TrimStart of a collection expression");
            Expect.Equal("2:a|b", Parts("a b".Split("".AsSpan())), "Split at an empty span splits at white space");
        }

        /// <summary>
        /// A char made into text (C68): one from 256 up is its UTF-8, in ToString, new string and a StringBuilder, and a text's
        /// own chars, bytes in the Lua, make the same text again. Each compares texts, which are bytes in the Lua and chars in .NET.
        /// </summary>
        public static void CharText(FakeWorld world)
        {
            var smile = (char)0x263A;
            Expect.True(smile.ToString() == "☺", "ToString of a char from 256 up");
            Expect.True(new StringBuilder().Append(smile).ToString() == "☺", "a StringBuilder's Append");
            Expect.True(new string(smile, 2) == "☺☺", "new string of a count");
            Expect.True(new string(new[] { smile }) == "☺", "new string of an array");
            var text = "aéb";
            Expect.True(new string(text.ToCharArray()) == text, "new string of a text's chars");
            Expect.True(new string(text.ToCharArray(), 1, text.Length - 1) == text.Substring(1), "new string of a range of them");
            var built = new StringBuilder();
            foreach (var c in text)
            {
                built.Append(c);
            }

            Expect.True(built.ToString() == text, "a text's chars appended one by one");
        }

        /// <summary>string.Join keeps a place for a null item, as empty text between its separators (C74, CoreSystem 2.0.3-moonwell.15): the item was left out.</summary>
        public static void JoinNullItem(FakeWorld world)
        {
            Expect.Equal("a,,b", string.Join(",", new[] { "a", null, "b" }), "a null in an array");
            Expect.Equal(",x", string.Join(",", new List<string?> { null, "x" }), "a null first in a list");
            Expect.Equal("a||c", string.Join("|", "a", null, "c"), "a null among the texts given");
            Expect.Equal("x,", string.Join(",", new[] { "x", null }), "a null last");
        }

        /// <summary>TakeLast of more than there are gives them all, from the first (C75, CoreSystem 2.0.3-moonwell.15): it gave the count asked for.</summary>
        public static void TakeLastPastCount(FakeWorld world)
        {
            var numbers = new[] { 1, 2, 3, 4 };
            Expect.Equal(4, numbers.TakeLast(9).Count(), "the count");
            Expect.Equal(1, numbers.TakeLast(9).First(), "the first");
            Expect.Equal("1,2,3,4", string.Join(",", numbers.TakeLast(9)), "the items");
            Expect.Equal("3,4", string.Join(",", numbers.TakeLast(2)), "fewer than there are");
        }

        /// <summary>string.Format and AppendFormat given a provider first, and CultureInfo.CurrentCulture, which is null in the Lua (C76, CoreSystem 2.0.3-moonwell.15): the provider was taken for the format, which threw.</summary>
        public static void FormatProvider(FakeWorld world)
        {
            Expect.Equal("1.50", string.Format(CultureInfo.InvariantCulture, "{0:F2}", 1.5f), "string.Format with a provider");
            Expect.Equal("3-a", string.Format(CultureInfo.InvariantCulture, "{0}-{1}", 3, "a"), "two values");
            Expect.Equal("1-a", new StringBuilder().AppendFormat(CultureInfo.InvariantCulture, "{0}-{1}", 1, "a").ToString(), "AppendFormat with a provider");
            Expect.Equal("7", string.Format(CultureInfo.CurrentCulture, "{0}", 7), "string.Format with the current culture");
        }

        /// <summary>The Name of a nested type is its own, and of a generic one its name and count (C77, CoreSystem 2.0.3-moonwell.15): Outer+Inner, and the type arguments.</summary>
        public static void TypeNames(FakeWorld world)
        {
            Expect.Equal("Nested", typeof(Nested).Name, "a nested type's Name");
            Expect.Equal("Nested", new Nested().GetType().Name, "through GetType");
            Expect.Equal("Deeper", typeof(Nested.Deeper).Name, "nested twice");
            Expect.Equal("Couple`1", typeof(Couple<int>).Name, "a generic type of the map's");
            Expect.Equal("List`1", typeof(List<int>).Name, "a generic type of the library");
        }

        /// <summary>
        /// Strings compared and sorted by the culture's rule, a letter before its capital (C78, CoreSystem 2.0.3-moonwell.15),
        /// and CompareOrdinal by the difference: they were compared by their bytes, capitals first, and CompareOrdinal gave a sign.
        /// </summary>
        public static void StringOrder(FakeWorld world)
        {
            Expect.True(string.Compare("a", "B") < 0, "string.Compare");
            Expect.True("a".CompareTo("B") < 0, "CompareTo");
            Expect.True(string.Compare("b", "A") > 0, "string.Compare the other way");
            Expect.Equal("a,A,b,B", string.Join(",", new[] { "B", "b", "A", "a" }.OrderBy(text => text)), "OrderBy");
            var sorted = new List<string> { "b", "B", "a", "A" };
            sorted.Sort(string.CompareOrdinal);
            Expect.Equal("A,B,a,b", string.Join(",", sorted), "sorted by CompareOrdinal, capitals first");
            Expect.Equal(31, string.CompareOrdinal("a", "B"), "CompareOrdinal's difference");
            Expect.Equal(-32, string.CompareOrdinal("A", "a"), "a negative difference");
        }

        /// <summary>A record's ToString shows a property with a body, and a null last member as .NET writes it (C79, CoreSystem 2.0.3-moonwell.15).</summary>
        public static void RecordText(FakeWorld world)
        {
            Expect.Equal("Doubled { A = 4, Twice = 8 }", new Doubled(4).ToString(), "a property with a body");
            Expect.Equal("NullLast { A = 1, B =  }", new NullLast(1, null).ToString(), "a null last member");
        }

        /// <summary>Equal anonymous objects have equal hash codes (C80, CoreSystem 2.0.3-moonwell.15).</summary>
        public static void AnonymousHash(FakeWorld world)
        {
            var a = new { X = 1, Y = "s" };
            var b = new { X = 1, Y = "s" };
            Expect.True(a.Equals(b), "Equals");
            Expect.True(a.GetHashCode() == b.GetHashCode(), "GetHashCode");
            Expect.Equal(1, new[] { a, b }.Distinct().Count(), "Distinct");
        }

        /// <summary>
        /// float.Parse, double.Parse, TryParse and Convert keep the sign of a negative zero (C94, CoreSystem 2.0.3-moonwell.16):
        /// they added 0.0 to make a float, which made it 0.
        /// </summary>
        public static void NegativeZeroParse(FakeWorld world)
        {
            var invariant = CultureInfo.InvariantCulture;
            Expect.Equal("-0", float.Parse("-0.0", invariant).ToString(invariant), "float.Parse");
            Expect.Equal("-0", ((float)double.Parse("-0", invariant)).ToString(invariant), "double.Parse");
            float.TryParse("-0.0", NumberStyles.Float, invariant, out var tried);
            Expect.Equal("-0", tried.ToString(invariant), "float.TryParse");
            Expect.Equal("-0 -0", Convert.ToSingle("-0.0", invariant).ToString(invariant) + " " + ((float)Convert.ToDouble("-0", invariant)).ToString(invariant), "Convert");
            Expect.Equal("0 -1.5", float.Parse("0", invariant).ToString(invariant) + " " + float.Parse("-1.5", invariant).ToString(invariant), "a zero and a negative number");
        }

        /// <summary>
        /// A char from 256 up made at run time and joined to text is its UTF-8 (C95, CoreSystem 2.0.3-moonwell.16): joined with
        /// +, in a hole, or given to string.Join or Concat it stopped the script ("bad argument #1 to 'char'").
        /// </summary>
        public static void WideCharJoined(FakeWorld world)
        {
            var code = 0x2192;
            var arrow = (char)code;
            Expect.True("a" + arrow + "b" == "a→b", "joined with +");
            Expect.True($"[{arrow}]" == "[→]", "in a hole");
            Expect.True(string.Join(",", new[] { arrow, 'x' }) == "→,x" && string.Join(arrow, new[] { "a", "b" }) == "a→b", "string.Join");
            Expect.True(string.Concat("a", arrow) == "a→", "string.Concat");
            char? held = arrow;
            Expect.True("a" + held == "a→", "a char?");
            Expect.True((arrow, 1).ToString() == "(→, 1)", "a tuple");
            Expect.True("ab→".Contains(arrow) && "ab→c".IndexOf(arrow) == 2, "Contains and IndexOf");
            Expect.True("ab".PadLeft(4, arrow) == "→→ab", "PadLeft");
        }

        /// <summary>A StringComparison that is none of the six throws ArgumentException (CoreSystem 2.0.3-moonwell.16): it was taken for one.</summary>
        public static void BadStringComparison(FakeWorld world)
        {
            var thrown = 0;
            foreach (var bad in new[] { (StringComparison)99, (StringComparison)(-1) })
            {
                try
                {
                    "a".Equals("A", bad);
                }
                catch (ArgumentException)
                {
                    thrown++;
                }
            }

            Expect.Equal(2, thrown, "Equals with a value out of range");
            Expect.True("a".Equals("A", StringComparison.OrdinalIgnoreCase), "a value in range");
        }

        /// <summary>Trim, Split and IsNullOrWhiteSpace take U+0085 and U+00A0 for white space (CoreSystem 2.0.3-moonwell.16): only the six ASCII ones were.</summary>
        public static void LatinWhiteSpace(FakeWorld world)
        {
            Expect.Equal("ab", "\u00A0ab\u0085".Trim(), "Trim");
            Expect.True(string.IsNullOrWhiteSpace("\u00A0\u0085 "), "IsNullOrWhiteSpace");
            Expect.Equal("3:a|b|c", Parts("a\u00A0b\u0085c".Split()), "Split at white space");
        }

        /// <summary>
        /// Spans as .NET has them (CoreSystem 2.0.3-moonwell.16): a span made of a range keeps its start and length, a default
        /// or Empty span is empty, and a span given to a method and trimmed there is right.
        /// </summary>
        public static void SpanForms(FakeWorld world)
        {
            var numbers = new[] { 1, 2, 3, 4, 5 };
            var range = new Span<int>(numbers, 1, 3);
            Expect.Equal("3 2 4", range.Length + " " + range[0] + " " + range[2], "a span of a range");
            var read = new ReadOnlySpan<int>(numbers, 2, 2);
            Expect.Equal("2 3", read.Length + " " + read[0], "a read-only span of a range");
            Span<int> none = default;
            Expect.True(none.IsEmpty && none.Length == 0 && ReadOnlySpan<char>.Empty.IsEmpty && Span<byte>.Empty.Length == 0, "default and Empty");
            Expect.Equal("[ab c]", "[" + Trimmed("  ab c  ".AsSpan()) + "]", "trimmed in a method");
        }

        // A split's parts as their count and the parts between bars, so an empty part shows.
        private static string Parts(string[] parts) => parts.Length + ":" + string.Join("|", parts);

        private static int ShiftRight(int value, int count) => value >> count;

        private static string Trimmed(ReadOnlySpan<char> text) => text.Trim().ToString();

        private static int FieldsInAnIf(bool set)
        {
            if (set)
            {
                Spot spot;
                spot.X = 3;
                return spot.X;
            }
            return 0;
        }

        private static int FieldsInAnotherSection(int k)
        {
            switch (k)
            {
                case 0:
                    Spot spot;
                    return 0;
                default:
                    spot.X = 5;
                    return spot.X;
            }
        }

        private static int SectionLocal(int k)
        {
            switch (k)
            {
                case 0:
                    int y = 5;
                    return y;
                default:
                    y = 7;
                    return y * 2;
            }
        }

        private struct Spot
        {
            public int X;
        }

        private sealed class Named
        {
            public Named(string text)
            {
                Text = text;
            }

            public string Text { get; }

            public static implicit operator Named(int value) => new Named("int " + value);
        }

        private sealed class Holder
        {
            public Named? Value { get; set; }
        }

        private sealed class Nested
        {
            public sealed class Deeper
            {
            }
        }

        private sealed class Couple<T>
        {
        }

        private sealed record Doubled(int A)
        {
            public int Twice => A * 2;
        }

        private sealed record NullLast(int A, string? B);
    }
}
