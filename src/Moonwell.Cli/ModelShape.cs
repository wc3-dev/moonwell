using System.Globalization;
using System.Text;
using Moonwell.Build;

namespace Moonwell.Tool
{
    /// <summary>
    /// What <c>moonwell mdx</c> says of a model besides the files it names: the box its points fit in, and its animations by name
    /// and length; and, for a model of the game's, whether its Classic and Reforged shapes differ much.
    /// </summary>
    /// <param name="Min">The least x, y and z of the model's points; null for a model with no point.</param>
    /// <param name="Max">The greatest x, y and z.</param>
    /// <param name="Sequences">Each animation's name and its start and end in milliseconds, in the file's order.</param>
    /// <param name="Centre">The mean of the model's points, which says where its mass lies in the box; null when not known.</param>
    internal sealed record ModelShape(float[]? Min, float[]? Max, IReadOnlyList<(string Name, int Start, int End)> Sequences, float[]? Centre = null)
    {
        // A sequence is 132 bytes: its name (80), its start and end, then the rest.
        private const int SequenceSize = 132;

        private static readonly string[] Axes = { "x", "y", "z" };

        /// <summary>Reads the chunks of a model's file that hold its points (GEOS) and its animations (SEQS).</summary>
        /// <param name="model">The model's bytes.</param>
        /// <returns>The shape; null for a file that is no .mdx or whose parts are cut short.</returns>
        public static ModelShape? Read(byte[] model)
        {
            if (model.Length < 4 || Encoding.ASCII.GetString(model, 0, 4) != "MDLX")
            {
                return null;
            }

            float[]? min = null;
            float[]? max = null;
            var sum = new double[3];
            var count = 0L;
            var sequences = new List<(string, int, int)>();
            for (var at = 4; at + 8 <= model.Length;)
            {
                var tag = Encoding.ASCII.GetString(model, at, 4);
                var size = BitConverter.ToInt32(model, at + 4);
                var end = at + 8 + (long)size;
                if (size < 0 || end > model.Length)
                {
                    return null;
                }

                if (tag == "SEQS")
                {
                    for (var sequence = at + 8; sequence + SequenceSize <= end; sequence += SequenceSize)
                    {
                        var name = Encoding.ASCII.GetString(model, sequence, MdxFile.NameLength).Split('\0')[0].Trim();
                        sequences.Add((name, BitConverter.ToInt32(model, sequence + MdxFile.NameLength), BitConverter.ToInt32(model, sequence + MdxFile.NameLength + 4)));
                    }
                }
                else if (tag == "GEOS")
                {
                    // Each part starts with its size, then VRTX, the count of its points and the points, three floats each.
                    for (var part = at + 8; part + 12 <= end;)
                    {
                        var points = BitConverter.ToInt32(model, part + 8);
                        if (points < 0 || part + 12 + (12L * points) > end || Encoding.ASCII.GetString(model, part + 4, 4) != "VRTX")
                        {
                            break;
                        }

                        for (var point = 0; point < points; point++)
                        {
                            min ??= new[] { float.MaxValue, float.MaxValue, float.MaxValue };
                            max ??= new[] { float.MinValue, float.MinValue, float.MinValue };
                            count++;
                            for (var axis = 0; axis < 3; axis++)
                            {
                                var value = BitConverter.ToSingle(model, part + 12 + (12 * point) + (4 * axis));
                                sum[axis] += value;
                                min[axis] = MathF.Min(min[axis], value);
                                max[axis] = MathF.Max(max[axis], value);
                            }
                        }

                        var step = BitConverter.ToInt32(model, part);
                        if (step <= 0)
                        {
                            break;
                        }

                        part += step;
                    }
                }

                at = (int)end;
            }

            return new ModelShape(min, max, sequences, count == 0 ? null : sum.Select(total => (float)(total / count)).ToArray());
        }

        /// <summary>The box the points fit in as <c>x -42 to 42, y -37 to 37, z 0 to 112</c>; empty for a model with no point.</summary>
        public string Extents()
        {
            return Min == null || Max == null
                ? string.Empty
                : string.Join(", ", Axes.Select((axis, at) => $"{axis} {Number(Min[at])} to {Number(Max[at])}"));
        }

        /// <summary>The animations as <c>Stand 2.0 s, Walk 1.0 s</c>.</summary>
        public string Animations()
        {
            return string.Join(", ", Sequences.Select(sequence => $"{sequence.Name} {((sequence.End - sequence.Start) / 1000f).ToString("0.0", CultureInfo.InvariantCulture)} s"));
        }

        /// <summary>
        /// What to say when a model's Classic and Reforged shapes differ much: an edge of the Reforged box more than a fifth of the
        /// largest side away from the Classic one's, or the mean of its points an eighth. Says it too when an axis is turned the other
        /// way round: the Reforged box, or the mean of its points, is the Classic one's mirror image about 0 there.
        /// </summary>
        /// <param name="classic">The model's shape in Classic graphics.</param>
        /// <param name="reforged">Its shape in Reforged graphics.</param>
        /// <returns>The words, or null when the two shapes are alike, or one has no point to measure.</returns>
        public static string? Difference(ModelShape classic, ModelShape reforged)
        {
            if (classic.Min == null || classic.Max == null || reforged.Min == null || reforged.Max == null)
            {
                return null;
            }

            var largest = Enumerable.Range(0, 3).Max(axis => MathF.Max(classic.Max[axis] - classic.Min[axis], reforged.Max[axis] - reforged.Min[axis]));
            if (largest <= 0f)
            {
                return null;
            }

            // The box's edges, and where the points lie in it: a model turned round is the same box with its mass on the other side.
            var apart = Enumerable.Range(0, 3).Any(axis => MathF.Abs(classic.Min[axis] - reforged.Min[axis]) > largest / 5f || MathF.Abs(classic.Max[axis] - reforged.Max[axis]) > largest / 5f
                || (classic.Centre != null && reforged.Centre != null && MathF.Abs(classic.Centre[axis] - reforged.Centre[axis]) > largest / 8f));
            if (!apart)
            {
                return null;
            }

            var turned = Enumerable.Range(0, 3)
                .Where(axis => (MathF.Abs(classic.Min[axis] + reforged.Max[axis]) <= largest / 10f && MathF.Abs(classic.Max[axis] + reforged.Min[axis]) <= largest / 10f
                        && MathF.Abs(classic.Min[axis] + classic.Max[axis]) > largest / 5f)
                    || (classic.Centre != null && reforged.Centre != null && MathF.Abs(classic.Centre[axis] + reforged.Centre[axis]) <= largest / 20f && MathF.Abs(classic.Centre[axis]) > largest / 10f))
                .Select(axis => Axes[axis])
                .ToList();
            return $"its Classic and Reforged shapes differ much: Classic {classic.Extents()}; Reforged {reforged.Extents()}"
                + (turned.Count == 0 ? string.Empty : $"; along {string.Join(" and ", turned)} the Reforged one is the Classic one turned the other way round");
        }

        private static string Number(float value) => MathF.Round(value, 1).ToString("0.#", CultureInfo.InvariantCulture);
    }
}
