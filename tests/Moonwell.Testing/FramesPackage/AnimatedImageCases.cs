namespace Moonwell.Testing
{
    /// <summary>Cases that check AnimatedImage: frames swapped on a timer, looping or stopping, and the textures drawn once beforehand.</summary>
    public static class AnimatedImageCases
    {
        private static readonly string[] Three = { "a.blp", "b.blp", "c.blp" };

        /// <summary>It shows the first frame, swaps every interval, wraps round with Loop and stops with Stop.</summary>
        public static void Plays(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var image = Screen.Add(new AnimatedImage { Frames = Three, Interval = 0.1f, Preload = false }, Game.Instance);
            Expect.Equal("a.blp", frames.FrameOf(image.Handle!).Texture, "the first frame");
            Expect.Equal(false, image.IsPlaying, "not playing until played");
            world.Advance(0.25f);
            Expect.Equal("a.blp", frames.FrameOf(image.Handle!).Texture, "still the first");
            image.Play();
            Expect.Equal(true, image.IsPlaying, "playing");
            world.Advance(0.11f);
            Expect.Equal("b.blp", frames.FrameOf(image.Handle!).Texture, "the second after an interval");
            Expect.Equal(1, image.Index, "reads the index");
            world.Advance(0.1f);
            Expect.Equal("c.blp", frames.FrameOf(image.Handle!).Texture, "the third");
            world.Advance(0.1f);
            Expect.Equal("a.blp", frames.FrameOf(image.Handle!).Texture, "round to the first");
            image.Stop();
            world.Advance(1.0f);
            Expect.Equal("a.blp", frames.FrameOf(image.Handle!).Texture, "stopped on its frame");
            Expect.Equal(false, image.IsPlaying, "stopped");
        }

        /// <summary>With Loop false it stops on the last frame; setting Index shows a frame; an ended image plays no more.</summary>
        public static void StopsOnTheLast(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var image = Screen.Add(new AnimatedImage { Frames = Three, Interval = 0.1f, Loop = false, Preload = false }, Game.Instance);
            image.Play();
            world.Advance(1.0f);
            Expect.Equal("c.blp", frames.FrameOf(image.Handle!).Texture, "the last frame stays");
            Expect.Equal(false, image.IsPlaying, "stopped by itself");
            image.Index = 1;
            Expect.Equal("b.blp", frames.FrameOf(image.Handle!).Texture, "a frame set");
            image.Index = 9;
            Expect.Equal(2, image.Index, "kept within the frames");
            image.Play();
            image.End();
            Expect.Equal(false, image.IsPlaying, "no timer once ended");
            image.Play();
            Expect.Equal(false, image.IsPlaying, "an ended image does not play");
        }

        /// <summary>Every texture is drawn once at alpha 1 as soon as the image is made, for a quarter of a second, and the swaps wait for it; Preload false draws none.</summary>
        public static void PreloadsFirst(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var before = frames.Frames.Count;
            var image = Screen.Add(new AnimatedImage { Frames = Three, Interval = 0.1f }, Game.Instance);
            image.Play();
            var drawn = 0;
            for (var i = before; i < frames.Frames.Count; i++)
            {
                var fake = frames.Frames[i];
                if (fake.Alpha == 1 && (fake.Texture == Three[0] || fake.Texture == Three[1] || fake.Texture == Three[2]))
                {
                    drawn++;
                }
            }

            Expect.Equal(3, drawn, "one at alpha 1 for each texture");
            world.Advance(0.2f);
            Expect.Equal("a.blp", frames.FrameOf(image.Handle!).Texture, "no swap while the textures load");
            world.Advance(0.2f);
            Expect.Equal(true, image.Index > 0, "swapping after");
            var made = frames.Frames.Count;
            var none = Screen.Add(new AnimatedImage { Frames = Three, Preload = false }, Game.Instance);
            Expect.Equal(true, none.Handle != null, "made");
            Expect.Equal(made + 1, frames.Frames.Count, "its own frame only, no frame drawn for a texture");
        }

        /// <summary>Setting Frames to none while it plays clears the texture and raises no error from the timer; the timer is not stopped, so IsPlaying stays true, and the new frames play on once set again.</summary>
        public static void ClearedFramesStop(FakeWorld world)
        {
            var frames = FrameCases.Installed();
            var image = Screen.Add(new AnimatedImage { Frames = new[] { "a.blp", "b.blp" }, Interval = 0.1f, Preload = false }, Game.Instance);
            image.Play();
            Expect.Equal(true, image.IsPlaying, "playing");
            image.Frames = new string[0];
            world.Advance(0.35f);
            Expect.Equal(0, world.Logged.Count, "nothing logged: the timer raised no error");
            Expect.Equal(true, image.IsPlaying, "the timer is left running");
            Expect.Equal("", frames.FrameOf(image.Handle!).Texture, "nothing drawn");
            Expect.Equal("", image.Texture, "the texture is empty");
            image.Frames = new[] { "c.blp", "d.blp" };
            world.Advance(0.1f);
            Expect.Equal("d.blp", frames.FrameOf(image.Handle!).Texture, "plays on with new frames");
        }
    }
}
