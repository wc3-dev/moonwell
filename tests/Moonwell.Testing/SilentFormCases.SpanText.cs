using System;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        /// <summary>The ToString of a span of char is its text, an empty one is empty, and any other span gives its type and length.</summary>
        public static void SpanToString(FakeWorld world)
        {
            Expect.Equal("", ReadOnlySpan<char>.Empty.ToString(), "an empty span");
            Expect.Equal("", default(ReadOnlySpan<char>).ToString(), "a default span");
            Expect.Equal("ell", "hello".AsSpan(1, 3).ToString(), "a part of a text");
            Expect.Equal("ab", new[] { 'a', 'b' }.AsSpan().ToString(), "a span of an array of char");
            Expect.Equal("System.Span<Int32>[3]", new int[3].AsSpan().ToString(), "a span of int");
            Expect.Equal("System.ReadOnlySpan<Int32>[2]", ((ReadOnlySpan<int>)new int[2]).ToString(), "a read-only one");
        }
    }
}
