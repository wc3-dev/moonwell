using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Hub<T>
        {
            private static int store;
            private static readonly List<Action<T>> Handlers = new List<Action<T>>();

            public static int Total
            {
                get => store;
                set => store = value;
            }

            public static event Action<T> Went
            {
                add => Handlers.Add(value);
                remove => Handlers.Remove(value);
            }

            public static void Fire(T value)
            {
                foreach (var handler in Handlers.ToArray())
                {
                    handler(value);
                }
            }

            public sealed class Inner
            {
                public string Listen(T value)
                {
                    var heard = "";
                    Action<T> handler = x => heard += "heard " + x;
                    Went += handler;
                    Fire(value);
                    Went -= handler;
                    Fire(value);
                    return heard;
                }

                public int Count()
                {
                    Total = 5;
                    Total += 2;
                    Total++;
                    return Total;
                }
            }
        }

        /// <summary>An event with its own add and remove, and a property, of a generic type, named by the bare name from a type nested in it.</summary>
        public static void GenericNestedAccessors(FakeWorld world)
        {
            Expect.Equal("heard s", new Hub<string>.Inner().Listen("s"), "the event added and removed");
            Expect.Equal(8, new Hub<int>.Inner().Count(), "the property set, added to and incremented");
        }
    }
}
