using System.Buffers.Binary;
using Moonwell.GameData;
using static Moonwell.Build.MdxFile;

namespace Moonwell.Build
{
    /// <summary>
    /// The map class's <c>CooldownScale</c>: the game's cooldown sweep, the model <c>UI\Feedback\Cooldown\UI-Cooldown-Indicator.mdx</c>
    /// that a command or item button draws while its ability or item cools, written into the map scaled about its origin. The game
    /// draws the sweep at the button's stock size whatever size a map's <c>Fill</c> or <c>Scale</c> gives the button (seen 11-14, 12-07),
    /// so a map whose buttons sit in smaller slots ships a smaller sweep; this does what one map did by hand with a script, 0.72 for
    /// a slot of 0.028 against the stock 0.039.
    /// </summary>
    public static class CooldownSweep
    {
        /// <summary>The sweep's path in the game and in the map.</summary>
        public const string Path = @"UI\Feedback\Cooldown\UI-Cooldown-Indicator.mdx";

        /// <summary>The least factor the build takes.</summary>
        public const float Least = 0.1f;

        /// <summary>The greatest factor the build takes.</summary>
        public const float Greatest = 4.0f;

        // MODL: the name (80) and the animation file (260), then the bounds: a radius, the least x, y and z and the greatest.
        private const int ModelBounds = 80 + 260;

        // SEQS: 132 bytes each; the bounds start after the name (80) and 6 numbers (24).
        private const int SequenceSize = 132;
        private const int SequenceBounds = 80 + 24;

        /// <summary>Writes the scaled sweep into the staged map when the factor is not 1.</summary>
        /// <param name="project">The map project, its assets staged.</param>
        /// <param name="scale">The map class's <c>CooldownScale</c>.</param>
        /// <param name="log">Where notes go.</param>
        /// <returns>The model's path in the map, for the import list; none when the factor is 1.</returns>
        /// <exception cref="BuildException">The factor is outside <see cref="Least"/> to <see cref="Greatest"/>, the map has its own sweep, or the game's cannot be read.</exception>
        public static List<string> Make(MapProject project, float scale, TextWriter log)
        {
            var made = new List<string>();
            if (scale == 1.0f)
            {
                return made;
            }

            if (float.IsNaN(scale) || scale < Least || scale > Greatest)
            {
                throw new BuildException($"the map class's CooldownScale is {scale.ToString(System.Globalization.CultureInfo.InvariantCulture)}; it is a factor from {Least.ToString(System.Globalization.CultureInfo.InvariantCulture)} to {Greatest.ToString(System.Globalization.CultureInfo.InvariantCulture)}, 1 leaving the game's sweep alone");
            }

            var target = System.IO.Path.Combine(project.StagedFolder, Path);
            if (File.Exists(target) || File.Exists(System.IO.Path.Combine(project.AssetsFolder, Path)) || File.Exists(System.IO.Path.Combine(project.MapFolder, Path)))
            {
                throw new BuildException($@"the map class's CooldownScale scales the game's {Path}, and the map has its own: remove one of them");
            }

            byte[]? source;
            try
            {
                using var game = GameFiles.Open(GameInstall.Require(null));
                source = game.Read(Path, "sd");
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                throw new BuildException($"the map class's CooldownScale scales the game's {Path}, which cannot be read ({failure.Message})");
            }

            if (source == null)
            {
                throw new BuildException($"the game has no {Path} to scale for the map class's CooldownScale");
            }

            byte[] scaled;
            try
            {
                scaled = Scale(source, scale);
            }
            catch (Exception failure) when (failure is InvalidDataException or ArgumentException or IndexOutOfRangeException)
            {
                throw new BuildException($"cannot scale the game's {Path}: {failure.Message}");
            }

            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
            File.WriteAllBytes(target, scaled);
            made.Add(Path);
            log.WriteLine($"moonwell: wrote the game's cooldown sweep scaled by {scale.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)}");
            return made;
        }

        /// <summary>Scales a model about its origin: its points, the bounds of the model, its sequences and its parts, and the pivots its bones turn about. Their animations (turns and scales) are relative, and stay.</summary>
        /// <param name="source">The model's file.</param>
        /// <param name="scale">The factor.</param>
        /// <returns>The scaled file.</returns>
        /// <exception cref="InvalidDataException">The model is no model the build reads.</exception>
        public static byte[] Scale(byte[] source, float scale)
        {
            var model = MdxFile.Read(source);

            if (model.Get("MODL") is { } head)
            {
                Floats(head, ModelBounds, 7, scale);
            }

            if (model.Get("SEQS") is { } sequences)
            {
                for (var at = 0; at + SequenceSize <= sequences.Length; at += SequenceSize)
                {
                    Floats(sequences, at + SequenceBounds, 7, scale);
                }
            }

            if (model.Get("PIVT") is { } pivots)
            {
                Floats(pivots, 0, pivots.Length / 4, scale);
            }

            if (model.Get("GEOS") is { } geosets)
            {
                var start = 0;
                foreach (var geoset in model.Geosets())
                {
                    // The record starts with its size, then VRTX, its count and the points.
                    var points = (int)U32(geosets, start + 8);
                    Floats(geosets, start + 12, points * 3, scale);

                    // The whole part's box is 4 before the count of the sequences' boxes; the sequences' boxes follow it.
                    Floats(geosets, geoset.BoxesAt - 4 - BoxSize, 7, scale);
                    for (var i = 0; i < geoset.Boxes.Count; i++)
                    {
                        Floats(geosets, geoset.BoxesAt + (i * BoxSize), 7, scale);
                    }

                    start += Step(geosets, start);
                }
            }

            return model.Write();
        }

        private static void Floats(byte[] data, int at, int count, float scale)
        {
            for (var i = 0; i < count; i++)
            {
                var place = at + (4 * i);
                BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(place), F32(data, place) * scale);
            }
        }
    }
}
