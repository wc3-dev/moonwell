using System.Globalization;
using System.Text;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// Builds side by side in a process whose default cultures write 37,5 and a minus sign U+2212: each writes what a build
    /// under the invariant culture writes, and none changes the process's defaults. A thread or task a build starts that did
    /// not take the build's culture would take these defaults. The test sets them, so it runs in the collection that runs alone.
    /// </summary>
    [Collection("Builds alone")]
    public sealed class DefaultCultureTests : IDisposable
    {
        // A negative constant and a default argument, which CSharp.lua writes, and a tooltip's formula, which the build runs.
        private const string Signs = """
            namespace Sample
            {
                public sealed class Signs : Moonwell.GameComponent
                {
                    private const int NoTarget = -1;

                    public override void OnGameStart()
                    {
                        int target = NoTarget;
                        Show(target);
                        Show();
                    }

                    private static void Show(int value = -2)
                    {
                        Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "signs " + value);
                    }
                }
            }
            """;

        private const string Bolt = """
            namespace Sample
            {
                [Moonwell.Objects.ObjectId("A001")]
                public sealed class Bolt : Moonwell.Objects.Human.Abilities.StormBolt
                {
                    public Bolt()
                    {
                        Default.Damage = Levels(37.5f, 75f, 112.5f);
                        Default.Tooltip = PerLevel(level => $"Deals {Default.Damage[level]} damage, {-Default.Damage[level]} to the caster");
                    }
                }
            }
            """;

        private readonly TestFolders folders = new TestFolders();

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public async Task builds_side_by_side_under_swedish_defaults_write_what_a_build_under_the_invariant_culture_writes()
        {
            // On a task, so the culture it sets stays there and the builds below start under the defaults.
            var invariant = await Task.Run(() =>
            {
                CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
                return Build();
            });
            Assert.Equal(new[] { "Deals 37.5 damage, -37.5 to the caster", "Deals 75 damage, -75 to the caster", "Deals 112.5 damage, -112.5 to the caster" }, invariant.Tooltips);

            var swedish = new CultureInfo("sv-SE");
            Assert.Equal("−37,5", (-37.5).ToString(swedish));
            var defaultCulture = CultureInfo.DefaultThreadCurrentCulture;
            var defaultUiCulture = CultureInfo.DefaultThreadCurrentUICulture;
            CultureInfo.DefaultThreadCurrentCulture = swedish;
            CultureInfo.DefaultThreadCurrentUICulture = swedish;
            try
            {
                // A thread of its own and two tasks build at once, each started with no culture of the test's.
                var runs = new Run[3];
                Thread thread;
                Task[] tasks;
                using (ExecutionContext.SuppressFlow())
                {
                    thread = new Thread(() => runs[0] = Run.Of(Build));
                    thread.Start();
                    tasks = new[] { Task.Run(() => runs[1] = Run.Of(Build)), Task.Run(() => runs[2] = Run.Of(Build)) };
                }

                thread.Join();
                await Task.WhenAll(tasks);

                Assert.Equal(swedish, CultureInfo.DefaultThreadCurrentCulture);
                Assert.Equal(swedish, CultureInfo.DefaultThreadCurrentUICulture);
                foreach (var run in runs)
                {
                    Assert.True(run.Error == null, run.Error?.ToString());
                    Assert.Equal((swedish, swedish), run.Before);
                    Assert.Equal((swedish, swedish), run.After);
                    Assert.Equal(invariant.Files.Keys.Order(StringComparer.Ordinal), run.Made!.Files.Keys.Order(StringComparer.Ordinal));
                    Assert.All(invariant.Files, file => Assert.True(file.Value.SequenceEqual(run.Made.Files[file.Key]), file.Key + " differs from the invariant build's"));
                }
            }
            finally
            {
                CultureInfo.DefaultThreadCurrentCulture = defaultCulture;
                CultureInfo.DefaultThreadCurrentUICulture = defaultUiCulture;
            }
        }

        // Builds a copy of the Sample with the classes above on this thread, under its cultures.
        private Made Build()
        {
            string copy;
            lock (folders)
            {
                copy = folders.TemporaryCopyOfSample();
            }

            File.WriteAllText(Path.Combine(copy, "Signs.cs"), Signs);
            File.WriteAllText(Path.Combine(copy, "Bolt.cs"), Bolt);
            MapBuild.Run(copy, new BuildOptions(), new StringWriter());

            // The staged map's files, the copy's own folder name, which a script may hold in a path, made one for all copies.
            var staged = Path.Combine(copy, "build", "Sample");
            var copyName = Encoding.UTF8.GetBytes(Path.GetFileName(copy));
            var files = Directory.GetFiles(staged, "*", SearchOption.AllDirectories)
                .ToDictionary(path => Path.GetRelativePath(staged, path), path => WithoutName(File.ReadAllBytes(path), copyName), StringComparer.Ordinal);

            using var reader = new BinaryReader(File.OpenRead(Path.Combine(staged, "war3mapSkin.w3a")), Encoding.UTF8);
            var bolt = Assert.Single(reader.ReadAbilityObjectData().NewAbilities);
            var tooltips = bolt.Modifications.Where(one => one.Id == Rawcodes.IdOf("atp1")).OrderBy(one => one.Level).Select(one => (string)one.Value).ToList();
            return new Made(files, tooltips);
        }

        private static byte[] WithoutName(byte[] bytes, byte[] name)
        {
            var kept = new List<byte>(bytes.Length);
            for (var at = 0; at < bytes.Length; at++)
            {
                if (bytes.AsSpan(at).StartsWith(name))
                {
                    kept.AddRange("COPY"u8.ToArray());
                    at += name.Length - 1;
                }
                else
                {
                    kept.Add(bytes[at]);
                }
            }

            return kept.ToArray();
        }

        private sealed record Made(Dictionary<string, byte[]> Files, List<string> Tooltips);

        // A build on a thread of the test's: the cultures the thread had before it and after it, and what it made or threw.
        private sealed record Run((CultureInfo, CultureInfo) Before, (CultureInfo, CultureInfo) After, Made? Made, Exception? Error)
        {
            public static Run Of(Func<Made> build)
            {
                var before = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
                try
                {
                    var made = build();
                    return new Run(before, (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture), made, null);
                }
                catch (Exception error)
                {
                    return new Run(before, (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture), null, error);
                }
            }
        }
    }
}
