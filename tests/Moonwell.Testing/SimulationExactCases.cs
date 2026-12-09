using System;

namespace Moonwell.Testing
{
    /// <summary>Cases for a Simulation's exact time, its selections, and its refusal to be played after a later start took the runtime.</summary>
    public static class SimulationExactCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("s0xe");

        /// <summary>The runs of a 0.25 s timer over some calls of a run.</summary>
        private static int RunsOver(int calls, float each, float all)
        {
            var sim = Simulation.Start();
            var ran = 0;
            Game.Instance.Every(0.25f, () => { ran++; });
            if (calls == 1)
            {
                sim.Run(all);
            }
            else
            {
                for (var i = 0; i < calls; i++)
                {
                    sim.Run(each);
                }
            }

            return ran;
        }

        /// <summary>Calls of Run add up: 27 calls of Run(0.25) are one Run(6.75), a 0.25 s timer firing 27 times in both, where each call rounded to whole steps made 28.</summary>
        public static void RunAddsUp(FakeWorld world)
        {
            Expect.Equal(27, RunsOver(27, 0.25f, 6.75f), "27 calls of a quarter second");
            Expect.Equal(27, RunsOver(1, 0.25f, 6.75f), "one call of 6.75 seconds");
            var sim = Simulation.Start();
            sim.Run(0.01f);
            sim.Run(0.01f);
            Expect.Near(0.02f, sim.Time, "two runs of a half step make a step");
            sim.Run(0.25f);
            sim.Run(0.25f);
            Expect.Near(0.52f, sim.Time, "0.52 s asked is 26 steps");
        }

        /// <summary>RunUntil asks for the seconds it plays only: it stops at the first step its check holds, and the time not played is not asked for.</summary>
        public static void RunUntilAsksForWhatItPlays(FakeWorld world)
        {
            var sim = Simulation.Start();
            Expect.True(sim.RunUntil(() => sim.Time >= 0.1f, 10.0f), "it holds");
            var at = sim.Time;
            sim.Run(1.0f);
            Expect.Near(at + 1.0f, sim.Time, "the next second starts where the check held");
        }

        /// <summary>Player.Select raises the selection reactions as the game does, a moment after the call and not inside it: a deselected for the unit held, then a selected for the new one; ClearSelection and Deselect raise deselected; a dead unit is not selected.</summary>
        public static void SelectRaisesReactions(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Footman, new UnitNumbers { Life = 100.0f });
            Game.Instance.Add(new SelectionGame());
            var a = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var b = Unit.Create(Footman, Player.One, 100.0f, 0.0f, Game.Instance);
            TestLog.Lines.Clear();
            Player.One.Select(a);
            Expect.Equal(0, TestLog.Lines.Count, "nothing inside the call");
            sim.Run(0.04f);
            Expect.Equal(0, TestLog.Lines.Count, "nor 0.04 s after it");
            sim.Run(0.2f);
            Expect.Equal("game selected 0", string.Join(", ", TestLog.Lines.ToArray()), "then the selected event");
            Expect.Equal(1, Player.One.Selection.Count, "the selection holds the unit");
            Expect.Same(a, Player.One.Selection[0], "which is a");

            TestLog.Lines.Clear();
            Player.One.Select(b);
            sim.Run(0.3f);
            Expect.Equal("game deselected 0, game selected 0", string.Join(", ", TestLog.Lines.ToArray()), "a click on another unit: a out, b in");
            Expect.Equal(1, Player.One.Selection.Count, "one selected");
            Expect.Same(b, Player.One.Selection[0], "b");

            TestLog.Lines.Clear();
            Player.One.AddToSelection(a);
            Player.One.Deselect(b);
            sim.Run(0.3f);
            Expect.Equal("game selected 0, game deselected 0", string.Join(", ", TestLog.Lines.ToArray()), "added a, took b out");

            TestLog.Lines.Clear();
            Player.One.ClearSelection();
            sim.Run(0.3f);
            Expect.Equal("game deselected 0", string.Join(", ", TestLog.Lines.ToArray()), "one deselected for the unit held");
            Expect.Equal(0, Player.One.Selection.Count, "nothing selected");

            TestLog.Lines.Clear();
            Player.One.ClearSelection();
            sim.Run(0.3f);
            Expect.Equal(0, TestLog.Lines.Count, "none with none selected");
            b.Kill();
            Player.One.Select(b);
            sim.Run(0.3f);
            Expect.Equal(0, TestLog.Lines.Count, "a dead unit is not selected");
        }

        /// <summary>A simulation that a later Simulation.Start replaced refuses to be played, as its calls would run on the later game: it throws an InvalidOperationException that says to end the first before starting a second.</summary>
        public static void ReplacedSimulationRefuses(FakeWorld world)
        {
            var first = Simulation.Start();
            first.Run(0.1f);
            var second = Simulation.Start();
            Expect.Throws<InvalidOperationException>(() => first.Run(0.1f), "Run");
            Expect.Throws<InvalidOperationException>(() => first.RunUntil(() => true, 1.0f), "RunUntil");
            Expect.Throws<InvalidOperationException>(() => first.Alive(Player.One), "Alive");
            second.Run(0.1f);
            Expect.Near(0.1f, second.Time, "the second plays on");
        }
    }
}
