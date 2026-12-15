using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// An image that plays frames: it swaps its Texture for the next of Frames every Interval seconds, on every machine, as a
    /// timer in the image's scope, so it stops with the image. The game's image shows one texture, and Moonwell has no cut of
    /// a texture at run time, so each frame is a texture of its own: a sprite sheet is cut into them by the build, by a
    /// <c>Frames</c> column in a <c>.looks.csv</c> (Looks). Before the first swap, while Preload is true, a frame of the
    /// size of the image for each texture is drawn at alpha 1 for 0.25 s, as a map did by hand to have the textures ready
    /// (seen in the game 11-29); whether a texture set at once shows late or blank is not checked in the game, so this is the
    /// safe choice and not a measured one.
    /// </summary>
    public sealed class AnimatedImage : Image
    {
        /// <summary>How long the textures are drawn at alpha 1 before the first swap, as the map's own workaround did.</summary>
        internal const float PreloadSeconds = 0.25f;

        private string[] frames = new string[0];

        private float interval = 0.1f;

        private bool loop = true;

        private bool preload = true;

        private bool preloaded;

        private float readyAt;

        private int at;

        private int asked;

        private Timer? timer;

        /// <summary>Makes an image that plays nothing until it has Frames and is played.</summary>
        public AnimatedImage()
        {
        }

        /// <summary>The textures, in the order they play. Setting it shows the frame Index asked for (the first unless set), within the new frames, and goes on playing from it. Setting none clears the Texture, which draws nothing, and raises no error; the timer goes on, so IsPlaying stays what Play and Stop made it.</summary>
        [LocalSafe]
        public IReadOnlyList<string> Frames
        {
            get
            {
                return frames;
            }

            set
            {
                frames = new string[value.Count];
                for (var i = 0; i < frames.Length; i++)
                {
                    frames[i] = value[i];
                }

                if (frames.Length == 0)
                {
                    Texture = string.Empty;
                    return;
                }

                Show(asked);
            }
        }

        /// <summary>The seconds each frame is shown; 0.1 unless set. A value of 0 or less, or NaN, is read as 0.1 too.</summary>
        [LocalSafe]
        public float Interval
        {
            get
            {
                return interval;
            }

            set
            {
                interval = value > 0.0f ? value : 0.1f;
                if (timer != null && !timer.HasEnded)
                {
                    Play();
                }
            }
        }

        /// <summary>Whether it starts again from the first frame after the last; true unless set. With false it stops on the last.</summary>
        [LocalSafe]
        public bool Loop
        {
            get { return loop; }
            set { loop = value; }
        }

        /// <summary>Whether the textures are drawn once before it first plays, so they are ready; true unless set. It does nothing for one frame.</summary>
        [LocalSafe]
        public bool Preload
        {
            get { return preload; }
            set { preload = value; }
        }

        /// <summary>Which frame it shows, from 0; setting it shows that frame and goes on playing from it. An index set before Frames is kept and shown when Frames comes, within them, so the order of the two does not matter.</summary>
        [LocalSafe]
        public int Index
        {
            get
            {
                return frames.Length == 0 ? 0 : Math.Min(at, frames.Length - 1);
            }

            set
            {
                Show(value);
            }
        }

        /// <summary>Whether it is playing: false until Play, once it has stopped on the last frame, and once stopped.</summary>
        [LocalSafe]
        public bool IsPlaying
        {
            get { return timer != null && !timer.HasEnded; }
        }

        /// <summary>Plays from the frame it shows, one frame every Interval seconds. Does nothing for fewer than two frames, or once the image has ended.</summary>
        public void Play()
        {
            Stop();
            if (HasEnded || frames.Length < 2)
            {
                return;
            }

            timer = OwnEvery(interval, Advance);
        }

        /// <summary>Stops on the frame it shows.</summary>
        public void Stop()
        {
            timer?.End();
            timer = null;
        }

        /// <summary>Draws every texture once, at alpha 1, when the game's frame is made, as the map's workaround did.</summary>
        internal override void Place()
        {
            base.Place();
            if (preloaded || !preload || frames.Length < 2 || HasEnded)
            {
                return;
            }

            preloaded = true;
            readyAt = Game.Time + PreloadSeconds;
            var helpers = new List<Image>();
            for (var i = 0; i < frames.Length; i++)
            {
                var helper = Add(new Image { Texture = frames[i], Alpha = 1 });
                helper.Fill(this);
                helpers.Add(helper);
            }

            OwnAfter(PreloadSeconds, () =>
            {
                for (var i = 0; i < helpers.Count; i++)
                {
                    helpers[i].End();
                }
            });
        }

        private void Advance()
        {
            if (Game.Time < readyAt || frames.Length == 0)
            {
                return;
            }

            var next = at + 1;
            if (next >= frames.Length)
            {
                if (!loop)
                {
                    Stop();
                    return;
                }

                next = 0;
            }

            Texture = frames[next];
            at = next;
        }

        private void Show(int index)
        {
            asked = index < 0 ? 0 : index;
            if (frames.Length == 0)
            {
                at = asked;
                return;
            }

            at = asked >= frames.Length ? frames.Length - 1 : asked;
            Texture = frames[at];
        }
    }
}
