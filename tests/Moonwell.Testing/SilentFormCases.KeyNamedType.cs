namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class __newindex
        {
        }

        private record __gc(int X);

        private sealed class @base
        {
            public sealed class __tostring
            {
            }
        }

        /// <summary>A type named like a key of the Lua (__newindex, base) shows its own name in Name, also when nested.</summary>
        public static void TypeNamedLikeKey(FakeWorld world)
        {
            Expect.Equal("__newindex", typeof(__newindex).Name, "a class");
            Expect.Equal("__gc { X = 3 }", new __gc(3).ToString(), "a record's text");
            Expect.Equal("base", typeof(@base).Name, "base");
            Expect.Equal("__tostring", typeof(@base.__tostring).Name, "nested in one");
            Expect.True(typeof(@base.__tostring) == new @base.__tostring().GetType(), "the same type from an object");
        }
    }
}
