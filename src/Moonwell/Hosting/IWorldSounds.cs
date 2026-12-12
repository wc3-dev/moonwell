namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Makes a sound of a file, looping or not, 3D or not; it does not play yet.</summary>
        sound MakeSound(string path, bool looping, bool is3D);

        /// <summary>Puts a 3D sound at a place and a height.</summary>
        void PlaceSound(sound sound, float x, float y, float z);

        /// <summary>Puts a 3D sound on a unit, which it follows.</summary>
        void PutSoundOn(sound sound, unit unit);

        /// <summary>Sets a sound's volume, 0 to 127.</summary>
        void SetLoudness(sound sound, int volume);

        /// <summary>Starts a sound.</summary>
        void StartPlaying(sound sound);

        /// <summary>Lets the game free a sound when it has played.</summary>
        void FreeWhenDone(sound sound);

        /// <summary>Stops a sound at once and lets the game free it.</summary>
        void StopPlaying(sound sound);

        /// <summary>Plays one file of music on this machine now, and makes it the map's music, which the game goes back to.</summary>
        void StartMusic(string path);

        /// <summary>Plays one of the game's own music labels, such as "Music", on this machine now, and makes it the map's music: the game plays and shuffles its own playlist for the label.</summary>
        void StartMusicLabel(string label);

        /// <summary>Stops the music on this machine, fading or at once, and leaves the map with no music to go back to.</summary>
        void StopAllMusic(bool fadeOut);

        /// <summary>A file's length in milliseconds as this machine reads it; 0 when the game has no such file.</summary>
        int MusicLength(string path);

        /// <summary>Sets the music's volume on this machine, 0 to 127.</summary>
        void SetMusicLoudness(int volume);

        /// <summary>Makes a sound ahead from a file, a sound-table label and a length in milliseconds, as World Editor's InitSounds does (CreateSound, SetSoundParamsFromLabel, SetSoundDuration); it does not play yet and is not freed when done, so it plays again.</summary>
        sound MakeLabelledSound(string path, string label, int milliseconds, bool is3D);
    }
}
