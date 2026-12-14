namespace Moonwell
{
    /// <summary>The fake world's sounds, as IWorldSounds declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Makes a sound.</summary>
        public sound MakeSound(string path, bool looping, bool is3D)
        {
            var made = new sound();
            var fake = new FakeSound { Path = path, Looping = looping, Is3D = is3D };
            sounds[made] = fake;
            Sounds.Add(fake);
            return made;
        }

        /// <summary>Puts a sound at a place.</summary>
        public void PlaceSound(sound sound, float x, float y, float z)
        {
            var fake = LiveSound(sound);
            fake.X = x;
            fake.Y = y;
            fake.Z = z;
        }

        /// <summary>Puts a sound on a unit.</summary>
        public void PutSoundOn(sound sound, unit unit)
        {
            LiveSound(sound).Unit = unit;
        }

        /// <summary>Sets a sound's volume and lists it.</summary>
        public void SetLoudness(sound sound, int volume)
        {
            var fake = LiveSound(sound);
            fake.Volume = volume;
            fake.Volumes.Add(volume);
        }

        /// <summary>Starts a sound.</summary>
        public void StartPlaying(sound sound)
        {
            var fake = LiveSound(sound);
            fake.Started = true;
            fake.Starts++;
        }

        /// <summary>Leaves a sound to the game to free.</summary>
        public void FreeWhenDone(sound sound)
        {
            LiveSound(sound).FreedWhenDone = true;
        }

        /// <summary>Stops a sound; a second stop fails the case.</summary>
        public void StopPlaying(sound sound)
        {
            LiveSound(sound).Stopped = true;
        }

        /// <summary>Records a file played.</summary>
        public void StartMusic(string path)
        {
            MusicCalls.Add("play " + path);
        }

        /// <summary>Records a label played.</summary>
        public void StartMusicLabel(string label)
        {
            MusicCalls.Add("label " + label);
        }

        /// <summary>A file's length from MusicLengths.</summary>
        public int MusicLength(string path)
        {
            return MusicLengths.TryGetValue(path, out var length) ? length : 0;
        }

        /// <summary>Records a stop.</summary>
        public void StopAllMusic(bool fadeOut)
        {
            MusicCalls.Add(fadeOut ? "stop fading" : "stop at once");
        }

        /// <summary>Records a volume.</summary>
        public void SetMusicLoudness(int volume)
        {
            MusicCalls.Add("volume " + volume);
        }
    }
}
