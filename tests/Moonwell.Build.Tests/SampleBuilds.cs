using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Builds collections: every class that runs a dotnet build belongs to one, so the run's own build of Moonwell's projects
    /// (<see cref="BuiltMoonwell"/>) is made before any of its tests. A fixture's build writes only in its own copy, so the
    /// collections run side by side; the classes are spread over them by how long they take.
    /// Each gives the Sample's builds and other fixtures' builds, made once for the run and shared by the collections.
    /// </summary>
    [CollectionDefinition("Builds 1")]
    public sealed class BuildsCollection1 : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <inheritdoc cref="BuildsCollection1"/>
    [CollectionDefinition("Builds 2")]
    public sealed class BuildsCollection2 : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <inheritdoc cref="BuildsCollection1"/>
    [CollectionDefinition("Builds 3")]
    public sealed class BuildsCollection3 : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <inheritdoc cref="BuildsCollection1"/>
    [CollectionDefinition("Builds 4")]
    public sealed class BuildsCollection4 : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <inheritdoc cref="BuildsCollection1"/>
    [CollectionDefinition("Builds 5")]
    public sealed class BuildsCollection5 : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <summary>
    /// The builds that must have the machine to themselves, run one at a time after every other collection is done: the
    /// packing of Moonwell, which builds src's projects again with a version of its own (and, when done, with Moonwell's
    /// own again), the watch and run of the command, which start a watcher and a stand-in for the game and wait on them for
    /// a set time, the runner's hidden desktop and job, and a test that sets the process's default cultures.
    /// </summary>
    [CollectionDefinition("Builds alone", DisableParallelization = true)]
    public sealed class BuildsAloneCollection : ICollectionFixture<BuiltMoonwell>, ICollectionFixture<SampleBuilds>, ICollectionFixture<FixtureBuilds>
    {
    }

    /// <summary>
    /// A temporary copy of the Sample built through the command, as a development and as a release build, each build folder copied
    /// out after its build. The copy, not the fixture, is built, so no run starts from another run's build, bin and obj.
    /// The builds are made when a test first asks for one, once for all the collections that hold them at the time.
    /// </summary>
    public sealed class SampleBuilds : IDisposable
    {
        private readonly Made made = Shared<Made>.Take(() => new Made());

        /// <summary>The copy of the Sample that was built: its bin holds the development build's assembly and libraries, its build folder what the release build left.</summary>
        public string Folder => made.Builds.Folder;

        /// <summary>The development build.</summary>
        public BuiltSample Development => made.Builds.Development;

        /// <summary>The release build.</summary>
        public BuiltSample Release => made.Builds.Release;

        /// <summary>Lets go of the builds; the last collection to hold them deletes them.</summary>
        public void Dispose()
        {
            Shared<Made>.Release(made);
        }

        private sealed class Made : IDisposable
        {
            private readonly string root = Path.Combine(Path.GetTempPath(), "moonwell-samplebuilds-" + Guid.NewGuid().ToString("N"));

            private readonly TestFolders folders = new TestFolders();

            private readonly Lazy<(string Folder, BuiltSample Development, BuiltSample Release)> builds;

            public Made()
            {
                builds = new Lazy<(string, BuiltSample, BuiltSample)>(() =>
                {
                    var folder = folders.TemporaryCopyOfSample();
                    return (folder, Build(folder, "Development", false), Build(folder, "Release", true));
                });
            }

            public (string Folder, BuiltSample Development, BuiltSample Release) Builds => builds.Value;

            public void Dispose()
            {
                if (Directory.Exists(root))
                {
                    Directory.Delete(root, true);
                }

                folders.Dispose();
            }

            private BuiltSample Build(string sample, string name, bool release)
            {
                var output = new StringWriter();
                var error = new StringWriter();
                var arguments = release ? new[] { "build", sample, "--release" } : new[] { "build", sample };
                var exitCode = Cli.Run(arguments, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
                var folder = Path.Combine(root, name);
                CopyFolder(Path.Combine(sample, "build"), folder);
                return new BuiltSample(exitCode, output.ToString(), error.ToString(), folder);
            }

            private static void CopyFolder(string from, string to)
            {
                Directory.CreateDirectory(to);
                if (!Directory.Exists(from))
                {
                    return;
                }

                foreach (var file in Directory.GetFiles(from))
                {
                    File.Copy(file, Path.Combine(to, Path.GetFileName(file)));
                }

                foreach (var directory in Directory.GetDirectories(from))
                {
                    CopyFolder(directory, Path.Combine(to, Path.GetFileName(directory)));
                }
            }
        }
    }

    /// <summary>One build of the Sample: what the command returned and printed, and a copy of what it left in <c>build</c>.</summary>
    /// <param name="ExitCode">The command's exit code.</param>
    /// <param name="Output">What the command printed on its output.</param>
    /// <param name="Error">What the command printed on its error.</param>
    /// <param name="BuildFolder">The copy of the Sample's <c>build</c> folder.</param>
    public sealed record BuiltSample(int ExitCode, string Output, string Error, string BuildFolder)
    {
        /// <summary>The map archive.</summary>
        public string Archive => Path.Combine(BuildFolder, "Sample.w3x");

        /// <summary>The staged <c>war3map.lua</c>.</summary>
        public string Script => File.ReadAllText(Path.Combine(BuildFolder, "Sample", "war3map.lua"));
    }

    /// <summary>
    /// One instance of a collection fixture's contents for every collection that holds it at the time: the first to take it makes
    /// it, the last to let go disposes of it. A collection that starts after that makes a new one.
    /// </summary>
    internal static class Shared<T>
        where T : class, IDisposable
    {
        private static readonly object Gate = new object();

        private static T? current;

        private static int holders;

        /// <summary>The instance, made with <paramref name="make"/> when none is held; making it should be quick, the work done when first asked.</summary>
        public static T Take(Func<T> make)
        {
            lock (Gate)
            {
                current ??= make();
                holders++;
                return current;
            }
        }

        /// <summary>Lets go of the instance; the last holder disposes of it.</summary>
        public static void Release(T taken)
        {
            lock (Gate)
            {
                if (--holders == 0)
                {
                    taken.Dispose();
                    current = null;
                }
            }
        }
    }
}
