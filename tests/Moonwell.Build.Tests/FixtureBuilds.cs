using System.Collections.Concurrent;
using Moonwell.Tool;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Copies of fixtures built through the command once for the collections that hold them, as development builds, for the tests
    /// that read the build of a fixture they do not change. Such a test only reads the copy: another test reads it after.
    /// </summary>
    public sealed class FixtureBuilds : IDisposable
    {
        private readonly Made made = Shared<Made>.Take(() => new Made());

        /// <summary>The build of a fixture, made the first time it is asked for; the test fails with the build's output when it failed.</summary>
        public BuiltFixture Of(string fixture)
        {
            var one = made.Of(fixture);
            Assert.True(one.ExitCode == 0, one.Error + one.Built.Output);
            return one.Built;
        }

        /// <summary>Lets go of the copies; the last collection to hold them deletes them.</summary>
        public void Dispose()
        {
            Shared<Made>.Release(made);
        }

        private sealed class Made : IDisposable
        {
            private readonly TestFolders folders = new TestFolders();

            // Each fixture is built once, by the first to ask; a test asking for another fixture meanwhile does not wait for it.
            private readonly ConcurrentDictionary<string, Lazy<(int ExitCode, BuiltFixture Built, string Error)>> built = new ConcurrentDictionary<string, Lazy<(int, BuiltFixture, string)>>();

            public (int ExitCode, BuiltFixture Built, string Error) Of(string fixture)
            {
                return built.GetOrAdd(fixture, name => new Lazy<(int, BuiltFixture, string)>(() => Build(name))).Value;
            }

            public void Dispose()
            {
                folders.Dispose();
            }

            private (int ExitCode, BuiltFixture Built, string Error) Build(string fixture)
            {
                string folder;
                lock (folders)
                {
                    folder = folders.TemporaryCopyOf(fixture);
                }

                var output = new StringWriter();
                var error = new StringWriter();
                var exitCode = Cli.Run(new[] { "build", folder }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
                return (exitCode, new BuiltFixture(folder, output.ToString()), error.ToString());
            }
        }
    }

    /// <summary>A fixture's copy, built in place, and what the command printed on its output.</summary>
    /// <param name="Folder">The copy of the fixture: its project folder, with the build's <c>build</c> folder in it.</param>
    /// <param name="Output">What the command printed on its output.</param>
    public sealed record BuiltFixture(string Folder, string Output);
}
