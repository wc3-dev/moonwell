using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check a value set before its bound: it is kept as asked, read and drawn within the bounds, and a bound that widens gives it back.</summary>
    public static class OrderFreeCases
    {
        private static readonly string[] Three = { "a.blp", "b.blp", "c.blp" };

        /// <summary>A bar's Value set before, after or between Min and Max reads the same, and widening Max gives the asked value back.</summary>
        public static void ProgressBarValueBeforeBounds(FakeWorld world)
        {
            FrameCases.Installed();
            var first = Screen.Add(new ProgressBar { Value = 50.0f, Min = 0.0f, Max = 100.0f }, Game.Instance);
            Expect.Near(50.0f, first.Value, "the value first");
            var last = Screen.Add(new ProgressBar { Min = 0.0f, Max = 100.0f, Value = 50.0f }, Game.Instance);
            Expect.Near(50.0f, last.Value, "the value last");
            var narrow = Screen.Add(new ProgressBar { Value = 50.0f, Max = 10.0f }, Game.Instance);
            Expect.Near(10.0f, narrow.Value, "read within the bounds");
            narrow.Max = 100.0f;
            Expect.Near(50.0f, narrow.Value, "a bound widened gives the asked value back");
            narrow.Min = 60.0f;
            Expect.Near(60.0f, narrow.Value, "and a raised Min holds it");
        }

        /// <summary>The fill is drawn within the bounds whatever the order, and follows a bound that widens.</summary>
        public static void ProgressBarDrawsWithinBounds(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var bar = Screen.Add(new ProgressBar { Width = 0.2f, Height = 0.02f, Value = 50.0f, Min = 0.0f, Max = 100.0f }, Game.Instance);
            var fill = frames.FrameOf(bar.fill!);
            Expect.Near(0.1f, fill.Width, "half full");
            bar.Max = 10.0f;
            Expect.Near(0.2f, fill.Width, "drawn full while held to the bound");
            bar.Max = 200.0f;
            Expect.Near(0.05f, fill.Width, "the asked value drawn again");
        }

        /// <summary>A slider's Value set first or last reads the same, a widened bound gives the asked value back, and the game is given the kept value.</summary>
        public static void SliderValueBeforeBounds(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var first = Screen.Add(new Slider { Value = 50.0f, Min = 0.0f, Max = 100.0f }, Game.Instance, shownTo: Player.One);
            Expect.Near(50.0f, first.Value, "the value first");
            Expect.Near(50.0f, frames.FrameOf(first.Handle!).Value, "the game's value");
            var last = Screen.Add(new Slider { Min = 0.0f, Max = 100.0f, Value = 50.0f }, Game.Instance, shownTo: Player.One);
            Expect.Near(50.0f, last.Value, "the value last");
            var narrow = Screen.Add(new Slider { Value = 50.0f, Max = 10.0f }, Game.Instance, shownTo: Player.One);
            Expect.Near(10.0f, narrow.Value, "within the bounds");
            Expect.Near(10.0f, frames.FrameOf(narrow.Handle!).Value, "the game's value is the kept one");
            narrow.Max = 100.0f;
            Expect.Near(50.0f, narrow.Value, "a bound widened gives the asked value back");
            Expect.Near(50.0f, frames.FrameOf(narrow.Handle!).Value, "and the game too");
            var seen = new List<float>();
            narrow.ValueChanged += (who, value) => seen.Add(value);
            frames.Fire(frames.FrameOf(narrow.Handle!), 13, 0, 70.0f);
            Expect.Equal(1, seen.Count, "a drag still runs ValueChanged");
            narrow.Max = 60.0f;
            Expect.Near(60.0f, narrow.Value, "a drag's value is held by a narrower bound");
            narrow.Max = 100.0f;
            Expect.Near(70.0f, narrow.Value, "and given back");
        }

        /// <summary>An index set before Frames shows when the frames come; one past them reads the last.</summary>
        public static void AnimatedImageIndexBeforeFrames(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var image = Screen.Add(new AnimatedImage { Index = 2, Frames = Three, Preload = false }, Game.Instance);
            Expect.Equal(2, image.Index, "the index first");
            Expect.Equal("c.blp", frames.FrameOf(image.Handle!).Texture, "shows it");
            var last = Screen.Add(new AnimatedImage { Frames = Three, Index = 2, Preload = false }, Game.Instance);
            Expect.Equal("c.blp", frames.FrameOf(last.Handle!).Texture, "the index last");
            var wide = Screen.Add(new AnimatedImage { Index = 5, Frames = Three, Preload = false }, Game.Instance);
            Expect.Equal(2, wide.Index, "read within the frames");
            wide.Frames = new[] { "a.blp", "b.blp", "c.blp", "d.blp", "e.blp", "f.blp" };
            Expect.Equal(5, wide.Index, "more frames give the asked index back");
            Expect.Equal("f.blp", frames.FrameOf(wide.Handle!).Texture, "and show it");
        }
    }
}
