using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A game component that holds the sequences a case runs.</summary>
    public sealed class SequenceHolder : GameComponent
    {
    }

    /// <summary>Cases that check Scope.Run: a method that yields waits, outside a cinematic.</summary>
    public static class SequenceCases
    {
        private static IEnumerable<Wait> Phases()
        {
            TestLog.Lines.Add("one");
            yield return Wait.Seconds(1f);
            TestLog.Lines.Add("two");
            yield return Wait.Seconds(2f);
            TestLog.Lines.Add("three");
        }

        private static IEnumerable<Wait> Guarded()
        {
            try
            {
                TestLog.Lines.Add("start");
                yield return Wait.Seconds(5f);
                TestLog.Lines.Add("never");
            }
            finally
            {
                TestLog.Lines.Add("finally");
            }
        }

        private static IEnumerable<Wait> Broken()
        {
            yield return Wait.Seconds(1f);
            throw new InvalidOperationException("sequence broken");
        }

        private static IEnumerable<Wait> Instant()
        {
            TestLog.Lines.Add("a");
            yield return null!;
            TestLog.Lines.Add("b");
        }

        /// <summary>The steps run in order, each after the wait before it, and the sequence ends with the method; it starts in the instant after the call.</summary>
        public static void RunsInOrder(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            var sequence = holder.Run(Phases());
            Expect.Equal(0, TestLog.Lines.Count, "nothing runs inside the call");
            Expect.Same(holder, sequence.Parent, "the scope runs it");
            world.Advance(0.01f);
            Expect.Equal("one", string.Join(",", TestLog.Lines), "the first step in the instant after");
            world.Advance(0.9f);
            Expect.Equal("one", string.Join(",", TestLog.Lines), "the wait is not over at 0.91 s");
            world.Advance(0.2f);
            Expect.Equal("one,two", string.Join(",", TestLog.Lines), "the second step at 1 s");
            Expect.True(!sequence.HasEnded, "still going");
            world.Advance(2.0f);
            Expect.Equal("one,two,three", string.Join(",", TestLog.Lines), "the third at 3 s");
            Expect.True(sequence.HasEnded, "ended with the method");
            Expect.Equal(0, holder.ChildCount, "and left its scope");
        }

        /// <summary>A null yielded waits the instant, as a cinematic's scene does.</summary>
        public static void NullWaitsAnInstant(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            holder.Run(Instant());
            world.Advance(0.01f);
            Expect.Equal("a,b", string.Join(",", TestLog.Lines), "both at once");
        }

        /// <summary>A sequence ends with its scope, and the method's finally block runs; nothing after the wait it was at.</summary>
        public static void EndsWithItsScope(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            var sequence = holder.Run(Guarded());
            world.Advance(1f);
            holder.End();
            Expect.True(sequence.HasEnded, "ended with its scope");
            Expect.Equal("start,finally", string.Join(",", TestLog.Lines), "the finally ran");
            world.Advance(10f);
            Expect.Equal("start,finally", string.Join(",", TestLog.Lines), "and nothing came after");
        }

        /// <summary>End stops a sequence at the wait it is at, and a sequence in a scope that has ended runs nothing.</summary>
        public static void StopsAndRefusesAnEndedScope(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            var sequence = holder.Run(Guarded());
            world.Advance(1f);
            sequence.End();
            Expect.Equal("start,finally", string.Join(",", TestLog.Lines), "stopped, the finally ran");
            world.Advance(10f);
            Expect.Equal(2, TestLog.Lines.Count, "nothing came after");
            Expect.True(!holder.HasEnded, "the scope goes on");
            holder.End();
            TestLog.Lines.Clear();
            var late = holder.Run(Phases());
            world.Advance(5f);
            Expect.True(late.HasEnded && TestLog.Lines.Count == 0, "a scope that has ended runs none");
        }

        /// <summary>An error in the method is reported as a timer's, with the scope's name, and ends the sequence.</summary>
        public static void ErrorIsReportedAsATimersAndEnds(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            world.Logged.Clear();
            var sequence = holder.Run(Broken());
            world.Advance(1.1f);
            Expect.True(sequence.HasEnded, "ended");
            Expect.True(world.Logged.Count > 0 && world.Logged[0].Contains("sequence broken"), "reported: " + string.Join(" | ", world.Logged));
            Expect.True(world.Logged[0].Contains(".Timer"), "as an error in a timer: " + world.Logged[0]);
        }

        /// <summary>The waits of the game's screen (a fade) are taken as in a cinematic.</summary>
        public static void TakesAFade(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            holder.Run(Faded());
            world.Advance(0.5f);
            Expect.Equal("faded", string.Join(",", TestLog.Lines), "waits for the fade, 2 s");
            world.Advance(0.5f);
            Expect.Equal("faded", string.Join(",", TestLog.Lines), "not over at 1 s");
            world.Advance(1.2f);
            Expect.Equal("faded,after", string.Join(",", TestLog.Lines), "over after it");
        }

        private static Sequence? self;

        private static Scope? owner;

        private static IEnumerable<Wait> EndsItself()
        {
            try
            {
                TestLog.Lines.Add("start");
                self!.End();
                TestLog.Lines.Add("after end");
                yield return Wait.Seconds(1f);
                TestLog.Lines.Add("never");
            }
            finally
            {
                TestLog.Lines.Add("finally");
            }
        }

        private static IEnumerable<Wait> EndsItsOwner()
        {
            try
            {
                TestLog.Lines.Add("start");
                owner!.End();
                yield return Wait.Seconds(1f);
                TestLog.Lines.Add("never");
            }
            finally
            {
                TestLog.Lines.Add("finally");
            }
        }

        private static IEnumerable<Wait> Skips(Cinematic cine)
        {
            try
            {
                TestLog.Lines.Add("start");
                cine.Skip();
                yield return Wait.Seconds(1f);
                TestLog.Lines.Add("never");
            }
            finally
            {
                TestLog.Lines.Add("finally");
            }
        }

        /// <summary>A step that ends its own sequence runs the method's finally block once, when the step has returned, and nothing after.</summary>
        public static void StepEndsItsSequence(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            TestLog.Lines.Clear();
            self = holder.Run(EndsItself());
            world.Advance(0.1f);
            Expect.Equal("start,after end,finally", string.Join(",", TestLog.Lines), "the finally ran once, after the step");
            Expect.True(self.HasEnded, "ended");
            world.Advance(5f);
            Expect.Equal(3, TestLog.Lines.Count, "and nothing came after");
        }

        /// <summary>A step that ends the scope that runs the sequence runs the finally block once.</summary>
        public static void StepEndsItsOwner(FakeWorld world)
        {
            var holder = Game.Instance.Add(new SequenceHolder());
            owner = holder;
            TestLog.Lines.Clear();
            var sequence = holder.Run(EndsItsOwner());
            world.Advance(0.1f);
            Expect.Equal("start,finally", string.Join(",", TestLog.Lines), "the finally ran once");
            Expect.True(sequence.HasEnded && holder.HasEnded, "both ended");
            world.Advance(5f);
            Expect.Equal(2, TestLog.Lines.Count, "and nothing came after");
        }

        /// <summary>A scene that skips its own cinematic runs the finally block once, when the step has returned.</summary>
        public static void SceneSkipsItself(FakeWorld world)
        {
            TestLog.Lines.Clear();
            var cine = Cinematic.Play(Skips, Game.Instance);
            world.Advance(0.1f);
            Expect.Equal("start,finally", string.Join(",", TestLog.Lines), "the finally ran once");
            Expect.True(cine.HasEnded, "ended");
            world.Advance(5f);
            Expect.Equal(2, TestLog.Lines.Count, "and nothing came after");
        }

        private static IEnumerable<Wait> Faded()
        {
            TestLog.Lines.Add("faded");
            yield return Game.FadeOut(2f);
            TestLog.Lines.Add("after");
        }
    }
}
