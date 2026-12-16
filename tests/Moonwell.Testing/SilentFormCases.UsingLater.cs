using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    public static partial class SilentFormCases
    {
        private sealed class Res : IDisposable
        {
            private readonly List<string> log;
            private readonly string name;

            public Res(List<string> log, string name, bool fail = false)
            {
                if (fail)
                {
                    log.Add("fail " + name);
                    throw new InvalidOperationException(name);
                }

                this.log = log;
                this.name = name;
                log.Add("make " + name);
            }

            public void Dispose() => log.Add("dispose " + name);
        }

        private static string Run(Action<List<string>> body)
        {
            var log = new List<string>();
            try
            {
                body(log);
            }
            catch (InvalidOperationException)
            {
                log.Add("caught");
            }

            return string.Join(",", log);
        }

        /// <summary>A later value in one using that throws while it is made leaves the earlier ones disposed.</summary>
        public static void UsingLaterValueThrows(FakeWorld world)
        {
            Expect.Equal("make a,fail b,dispose a,caught", Run(log =>
            {
                using (Res a = new Res(log, "a"), b = new Res(log, "b", true))
                {
                    log.Add("body");
                }
            }), "two values in one using");
            Expect.Equal("make a,make b,fail c,dispose b,dispose a,caught", Run(log =>
            {
                using (Res a = new Res(log, "a"), b = new Res(log, "b"), c = new Res(log, "c", true))
                {
                    log.Add("body");
                }
            }), "three values in one using");
            Expect.Equal("make a,fail b,dispose a,caught", Run(log =>
            {
                using Res a = new Res(log, "a"), b = new Res(log, "b", true);
                log.Add("body");
            }), "two values in a using declaration");
            Expect.Equal("make a,make b,body,dispose b,dispose a", Run(log =>
            {
                using (Res a = new Res(log, "a"), b = new Res(log, "b"))
                {
                    log.Add("body");
                }
            }), "no throw: disposed in reverse");
            var kept = new List<string>();
            for (var i = 0; i < 3; i++)
            {
                using (Res a = new Res(kept, "a" + i), b = new Res(kept, "b" + i))
                {
                    if (i == 0)
                    {
                        continue;
                    }

                    if (i == 2)
                    {
                        break;
                    }
                }
            }

            Expect.Equal("make a0,make b0,dispose b0,dispose a0,make a1,make b1,dispose b1,dispose a1,make a2,make b2,dispose b2,dispose a2", string.Join(",", kept), "continue and break out of two values");
        }
    }
}
