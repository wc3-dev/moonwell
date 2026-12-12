namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>CreateSound, as the physics package makes its sounds.</summary>
        public sound MakeSound(string path, bool looping, bool is3D) => Natives.CreateSound(path, looping, is3D, false, 10, 10, "DefaultEAXON");

        /// <summary>CreateSound, SetSoundParamsFromLabel and SetSoundDuration, as World Editor's InitSounds writes a sound of the Sound Editor: not freed when done, so StartSound plays it again.</summary>
        public sound MakeLabelledSound(string path, string label, int milliseconds, bool is3D)
        {
            var made = Natives.CreateSound(path, false, is3D, false, 10, 10, "DefaultEAXON");
            Natives.SetSoundParamsFromLabel(made, label);
            Natives.SetSoundDuration(made, milliseconds);
            return made;
        }

        /// <summary>SetSoundPosition.</summary>
        public void PlaceSound(sound sound, float x, float y, float z) => Natives.SetSoundPosition(sound, x, y, z);

        /// <summary>AttachSoundToUnit.</summary>
        public void PutSoundOn(sound sound, unit unit) => Natives.AttachSoundToUnit(sound, unit);

        /// <summary>SetSoundVolume.</summary>
        public void SetLoudness(sound sound, int volume) => Natives.SetSoundVolume(sound, volume);

        /// <summary>StartSound.</summary>
        public void StartPlaying(sound sound) => Natives.StartSound(sound);

        /// <summary>KillSoundWhenDone.</summary>
        public void FreeWhenDone(sound sound) => Natives.KillSoundWhenDone(sound);

        /// <summary>StopSound, freed when done, with no fade of the game's.</summary>
        public void StopPlaying(sound sound) => Natives.StopSound(sound, true, false);

        /// <summary>SetMapMusic and PlayMusic: PlayMusic alone plays from a place the game carries over and then goes back to the map's music (game facts, 11-06).</summary>
        public void StartMusic(string path)
        {
            Natives.SetMapMusic(path, false, 0);
            Natives.PlayMusic(path);
        }

        /// <summary>SetMapMusic with the game's shuffle on, then PlayMusic: the game's own music again (game facts, 11-06).</summary>
        public void StartMusicLabel(string label)
        {
            Natives.SetMapMusic(label, true, 0);
            Natives.PlayMusic(label);
        }

        /// <summary>StopMusic and ClearMapMusic.</summary>
        public void StopAllMusic(bool fadeOut)
        {
            Natives.StopMusic(fadeOut);
            Natives.ClearMapMusic();
        }

        /// <summary>GetSoundFileDuration.</summary>
        public int MusicLength(string path) => Natives.GetSoundFileDuration(path);

        /// <summary>SetMusicVolume.</summary>
        public void SetMusicLoudness(int volume) => Natives.SetMusicVolume(volume);
    }
}
