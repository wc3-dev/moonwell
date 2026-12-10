namespace Moonwell
{
    /// <summary>The fake world's sounds made ahead, as World Editor's InitSounds makes them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Makes a sound from a file, a label and a length; it does not play, and the game does not free it when done.</summary>
        public sound MakeLabelledSound(string path, string label, int milliseconds, bool is3D)
        {
            var made = MakeSound(path, false, is3D);
            var fake = SoundOf(made);
            fake.Label = label;
            fake.Milliseconds = milliseconds;
            return made;
        }
    }
}
