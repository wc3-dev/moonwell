using System.Text.RegularExpressions;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The check of Local.For in a map built both ways and run in Lua: a development build reports a change of the game made
    /// inside a block (a timer started, an event first listened for, a handle made, the game's state changed), once a block,
    /// at the line inside it, and the change still happens; what one machine may do is not reported. A release build has no
    /// check and reports nothing.
    /// </summary>
    [Collection("Builds 1")]
    [Trait("Loads", "BuiltMap")]
    public sealed class LocalGuardTests : IClassFixture<LocalGuardTests.GuardRuns>
    {
        private const string Red = "|cffff4040";

        private const string Tail = " inside Local.For, on one machine only; do it on every machine, outside the block, or the game desyncs";

        // The comment on a line names the class whose change is reported there. The analyzer would refuse each change, so the
        // methods that make one are marked [SyncUnchecked], as a wrong [LocalSafe] in a library would let one through.
        private const string Guarded = """
            using Moonwell;

            namespace Fails
            {
                public sealed class StartsTimer : GameComponent
                {
                    [SyncUnchecked]
                    public override void OnGameStart()
                    {
                        Local.For(Player.One, () =>
                        {
                            Game.Instance.After(0f, () => Game.Print("the timer ran", 5f)); // reported: StartsTimer
                        });
                        Game.Print("after the timer's block", 5f);
                    }
                }

                public sealed class ListensForEvent : GameComponent
                {
                    [SyncUnchecked]
                    public override void OnGameStart()
                    {
                        Local.For(Player.One, () =>
                        {
                            var read = Player.One.Gold;
                            Game.Instance.Add(new HearsLoads()); // reported: ListensForEvent
                        });
                    }
                }

                public sealed class HearsLoads : GameComponent
                {
                    public override void OnGameLoaded()
                    {
                    }
                }

                public sealed class MakesHandle : GameComponent
                {
                    [SyncUnchecked]
                    public override void OnGameStart()
                    {
                        Local.For(Player.One, () =>
                        {
                            var group = Natives.CreateGroup(); // reported: MakesHandle
                        });
                    }
                }

                public sealed class ChangesState : GameComponent
                {
                    [SyncUnchecked]
                    public override void OnGameStart()
                    {
                        Local.For(Player.One, () =>
                        {
                            Player.One.Gold = 5; // reported: ChangesState
                            Player.One.Gold = 6;
                        });
                    }
                }

                // What one machine may do: a frame shown or hidden, a camera move, a line and a floating text for one player,
                // a sound played for one player, reads.
                public sealed class Silent : GameComponent
                {
                    [SyncUnchecked]
                    public override void OnGameStart()
                    {
                        var frame = Natives.BlzGetOriginFrame(Natives.ORIGIN_FRAME_GAME_UI, 0);
                        var sound = Natives.CreateSound("Hint.wav", false, false, false, 10, 10, "");
                        Local.For(Player.One, () =>
                        {
                            Natives.BlzFrameSetVisible(frame, false);
                            Natives.SetCameraPosition(0f, 0f);
                            Player.One.Print("only you see this", 5f);
                            var text = Natives.CreateTextTag();
                            Natives.StartSound(sound);
                            var read = Player.One.Gold;
                        });
                    }
                }
            }
            """;

        private readonly GuardRuns runs;

        public LocalGuardTests(GuardRuns runs)
        {
            this.runs = runs;
        }

        [Fact]
        public void a_development_build_reports_each_change_at_its_line()
        {
            Assert.Equal(
                new[]
                {
                    Red + "Moonwell: Local.For failed:|r a timer was started" + Tail + " (Guarded.cs:" + LineOf("StartsTimer") + ")",
                    Red + "Moonwell: Local.For failed:|r the game's Loaded event was listened for" + Tail + " (Guarded.cs:" + LineOf("ListensForEvent") + ")",
                    Red + "Moonwell: Local.For failed:|r CreateGroup made a handle" + Tail + " (Guarded.cs:" + LineOf("MakesHandle") + ")",
                    Red + "Moonwell: Local.For failed:|r SetPlayerState changed the game" + Tail + " (Guarded.cs:" + LineOf("ChangesState") + ")",
                },
                runs.Development.Screen.Where(line => line.StartsWith(Red, StringComparison.Ordinal)));
            Assert.Contains("Moonwell: Local.For failed: a timer was started" + Tail + " (Guarded.cs:" + LineOf("StartsTimer") + ", from ", runs.Development.Log[0], StringComparison.Ordinal);
        }

        [Fact]
        public void the_change_still_happens_and_the_code_after_the_block_runs()
        {
            foreach (var run in new[] { runs.Development, runs.Release })
            {
                Assert.Contains("after the timer's block", run.Screen);
                Assert.Contains("the timer ran", run.Screen);
            }
        }

        [Fact]
        public void a_release_build_reports_nothing()
        {
            Assert.DoesNotContain(runs.Release.Screen, line => line.StartsWith(Red, StringComparison.Ordinal));
            Assert.Empty(runs.Release.Log);
            Assert.DoesNotContain("inside Local.For, on one machine only", runs.ReleaseScript, StringComparison.Ordinal);
        }

        private static int LineOf(string reported)
        {
            var lines = Guarded.ReplaceLineEndings("\n").Split('\n');
            return Array.FindIndex(lines, line => Regex.IsMatch(line, "// reported: " + reported + "$")) + 1;
        }

        /// <summary>The Fails fixture with the guarded classes for its own, built as a development and a release build, each run once.</summary>
        public sealed class GuardRuns : IDisposable
        {
            private readonly TestFolders folders = new TestFolders();

            public GuardRuns()
            {
                var development = Build(false);
                ReleaseScript = Build(true);
                Development = ErrorLinesTests.FailsBuilds.Start(development, string.Empty);
                Release = ErrorLinesTests.FailsBuilds.Start(ReleaseScript, string.Empty);
            }

            public ErrorLinesTests.Run Development { get; }

            public ErrorLinesTests.Run Release { get; }

            public string ReleaseScript { get; }

            public void Dispose()
            {
                folders.Dispose();
            }

            private string Build(bool release)
            {
                var folder = folders.TemporaryCopyOf("Fails");
                File.Delete(Path.Combine(folder, "Failing.cs"));
                File.WriteAllText(Path.Combine(folder, "Guarded.cs"), Guarded);
                File.WriteAllText(
                    Path.Combine(folder, "Map.cs"),
                    "namespace Fails\n{\n    public sealed class FailsMap : Moonwell.Map\n    {\n        public FailsMap()\n        {\n            Name = \"Fails\";\n"
                    + string.Concat(new[] { "StartsTimer", "ListensForEvent", "MakesHandle", "ChangesState", "Silent" }.Select(name => "            Components.Add(new " + name + "());\n"))
                    + "        }\n    }\n}\n");

                MapBuild.Run(folder, new BuildOptions { Release = release }, TextWriter.Null);
                return File.ReadAllText(Path.Combine(MapProject.Find(folder).StagedFolder, "war3map.lua"));
            }
        }
    }
}
