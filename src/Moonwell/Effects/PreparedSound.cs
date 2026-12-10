using System;

namespace Moonwell
{
    /// <summary>
    /// A sound made ahead and played again and again, as World Editor's script makes the sounds of its Sound Editor
    /// (<c>InitSounds</c>), but with no Sound Editor entry: a file, a label of the game's sound table that gives its settings
    /// (volume, pitch, distances, channel) and a length in milliseconds. Made by <c>Sound.FromLabel</c> in a scope, which
    /// ends it, as End does. The game has one of it: playing it while it plays starts it again, as <c>PlacedSound</c>'s do.
    /// Given heardBy, only that player hears it: every machine plays it, the others at volume 0, so the game's handles stay
    /// in step. Every read gives what was set, the same on every machine.
    /// </summary>
    public sealed class PreparedSound : Scoped
    {
        private sound? handle;

        private readonly bool is3D;

        private readonly Player? heardBy;

        private float volume = 100.0f;

        internal PreparedSound(string path, string label, int milliseconds, bool is3D, Player? heardBy)
        {
            Path = path;
            Label = label;
            Milliseconds = milliseconds;
            this.is3D = is3D;
            this.heardBy = heardBy;
        }

        /// <summary>The sound file.</summary>
        [LocalSafe]
        public string Path { get; }

        /// <summary>The label of the game's sound table it takes its settings from.</summary>
        [LocalSafe]
        public string Label { get; }

        /// <summary>The length it was given, in milliseconds: the game counts it as playing for that long.</summary>
        [LocalSafe]
        public int Milliseconds { get; }

        /// <summary>Whether it is a 3D sound, which <c>PlayAt</c> and <c>PlayOn</c> place.</summary>
        [LocalSafe]
        public bool Is3D => is3D;

        /// <summary>How loud it plays, 0 to 100; 100 unless set. Takes hold at the next play, and at once for one playing.</summary>
        [LocalSafe]
        public float Volume
        {
            get
            {
                return volume;
            }

            set
            {
                Dev.Check(value >= 0.0f && value <= 100.0f, "PreparedSound.Volume: 0 to 100");
                if (!HasEnded && handle != null)
                {
                    volume = value;
                    Runtime.World.SetLoudness(handle, Sound.Level(volume, heardBy));
                }
            }
        }

        /// <summary>Whether a player hears the sound: the one it was given to, or everyone. The same on every machine.</summary>
        [LocalSafe]
        public bool IsHeardBy(Player player)
        {
            return heardBy == null || heardBy == player;
        }

        /// <summary>Plays it once, from where it was last placed if it is 3D. Does nothing once it has ended.</summary>
        public void Play()
        {
            if (!HasEnded && handle != null)
            {
                Runtime.World.SetLoudness(handle, Sound.Level(volume, heardBy));
                Runtime.World.StartPlaying(handle);
            }
        }

        /// <summary>Plays it once at a place, on the ground there. A 2D sound plays as with <c>Play</c>.</summary>
        public void PlayAt(float x, float y)
        {
            if (!HasEnded && handle != null)
            {
                if (is3D)
                {
                    Runtime.World.PlaceSound(handle, x, y, Runtime.World.GroundZ(x, y));
                }

                Play();
            }
        }

        /// <summary>Plays it once on a unit, which it follows. A 2D sound plays as with <c>Play</c>; nothing on a unit that is gone.</summary>
        public void PlayOn(Unit unit)
        {
            if (unit is null)
            {
                throw new ArgumentNullException(nameof(unit));
            }

            if (!HasEnded && handle != null && !unit.IsGone)
            {
                if (is3D)
                {
                    Runtime.World.PutSoundOn(handle, unit.Handle);
                }

                Play();
            }
        }

        /// <summary>Stops it, with the fade its label gives it, and does not free it: it plays again with the next <c>Play</c>.</summary>
        public void Stop()
        {
            if (!HasEnded && handle != null)
            {
                Runtime.World.StopPlacedSound(handle);
            }
        }

        /// <summary>Stops it and lets the game free it.</summary>
        internal override void Finish()
        {
            if (handle != null)
            {
                Runtime.World.StopPlaying(handle);
                handle = null;
            }
        }

        /// <summary>Gives it the game's sound, made ahead.</summary>
        internal void Start(sound made)
        {
            handle = made;
        }
    }
}
