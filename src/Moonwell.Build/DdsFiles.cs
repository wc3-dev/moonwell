using System.Buffers.Binary;
using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// DDS textures: a picture compressed as DXT1 or DXT5, with every mipmap, as a loading screen's one texture (decision 412)
    /// and a terrain sheet Reforged reads (J430: the game's own are DXT5 with the whole chain), and the check of a DDS a project brings. The game drew a 1920x1080 DXT1 with mipmaps as a loading screen and not an
    /// uncompressed one (game facts).
    /// </summary>
    internal static class DdsFiles
    {
        private const int HeaderSize = 128;

        // DDSD_CAPS, HEIGHT, WIDTH, PIXELFORMAT, MIPMAPCOUNT and LINEARSIZE; DDSCAPS_COMPLEX, TEXTURE and MIPMAP.
        private const uint HeaderFlags = 0xA1007;
        private const uint Caps = 0x401008;
        private const uint FourCcFlag = 0x4;

        /// <summary>Writes a picture as a DXT1 DDS with its mipmaps down to 1x1, each the mean of the one above.</summary>
        /// <param name="path">The file to write.</param>
        /// <param name="width">The picture's width.</param>
        /// <param name="height">The picture's height.</param>
        /// <param name="rgba">The picture's pixels as red, green, blue and alpha; alpha is dropped, as DXT1 here is opaque.</param>
        internal static void WriteDxt1(string path, int width, int height, byte[] rgba)
        {
            Write(path, width, height, rgba, false);
        }

        /// <summary>Writes a picture as a DXT5 DDS, which keeps its alpha, with its mipmaps down to 1x1, each the mean of the one above.</summary>
        /// <param name="path">The file to write.</param>
        /// <param name="width">The picture's width.</param>
        /// <param name="height">The picture's height.</param>
        /// <param name="rgba">The picture's pixels as red, green, blue and alpha.</param>
        internal static void WriteDxt5(string path, int width, int height, byte[] rgba)
        {
            Write(path, width, height, rgba, true);
        }

        private static void Write(string path, int width, int height, byte[] rgba, bool alpha)
        {
            var levels = new List<byte[]>();
            var (levelWidth, levelHeight, level) = (width, height, rgba);
            while (true)
            {
                levels.Add(Compress(levelWidth, levelHeight, level, alpha));
                if (levelWidth == 1 && levelHeight == 1)
                {
                    break;
                }

                (levelWidth, levelHeight, level) = Half(levelWidth, levelHeight, level);
            }

            var header = new byte[HeaderSize];
            Encoding.ASCII.GetBytes("DDS ").CopyTo(header, 0);
            Put(header, 4, 124);
            Put(header, 8, HeaderFlags);
            Put(header, 12, (uint)height);
            Put(header, 16, (uint)width);
            Put(header, 20, (uint)levels[0].Length);
            Put(header, 28, (uint)levels.Count);
            Put(header, 76, 32);
            Put(header, 80, FourCcFlag);
            Encoding.ASCII.GetBytes(alpha ? "DXT5" : "DXT1").CopyTo(header, 84);
            Put(header, 108, Caps);

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            using var file = File.Create(path);
            file.Write(header);
            foreach (var bytes in levels)
            {
                file.Write(bytes);
            }
        }

        /// <summary>A DDS's size and compression, or why it is not one the game shows as a loading screen: it must be DXT1 or DXT5, as drew, with mipmaps.</summary>
        /// <param name="bytes">The file.</param>
        /// <returns>The width and height, or the reason it is refused, worded to follow the file's name.</returns>
        internal static (int Width, int Height, string? Refused) Check(byte[] bytes)
        {
            if (bytes.Length < HeaderSize || Encoding.ASCII.GetString(bytes, 0, 4) != "DDS ")
            {
                return (0, 0, "is not a DDS the build can read");
            }

            var (height, width) = ((int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(12)), (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16)));
            if ((BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(80)) & FourCcFlag) == 0)
            {
                return (width, height, "is an uncompressed DDS; the game shows a DXT1 or DXT5 one as a loading screen (an uncompressed one stayed black), so save it as DXT1 or DXT5");
            }

            var fourCc = Encoding.ASCII.GetString(bytes, 84, 4).TrimEnd('\0');
            if (fourCc is not ("DXT1" or "DXT5"))
            {
                return (width, height, $"is a {fourCc} DDS; the game was seen to show a DXT1 or DXT5 one as a loading screen, so save it as one of those");
            }

            if (BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(28)) < 2)
            {
                return (width, height, "has no mipmaps; save it with them, as the game's own DDS files and the ones seen to show as a loading screen have");
            }

            return (width, height, null);
        }

        // The picture at half its size, each pixel the mean of the up to four it covers; a side of 1 stays 1.
        private static (int Width, int Height, byte[] Pixels) Half(int width, int height, byte[] pixels)
        {
            var (halfWidth, halfHeight) = (Math.Max(1, width / 2), Math.Max(1, height / 2));
            var half = new byte[halfWidth * halfHeight * 4];
            for (var y = 0; y < halfHeight; y++)
            {
                var (y0, y1) = (Math.Min(height - 1, y * 2), Math.Min(height - 1, (y * 2) + 1));
                for (var x = 0; x < halfWidth; x++)
                {
                    var (x0, x1) = (Math.Min(width - 1, x * 2), Math.Min(width - 1, (x * 2) + 1));
                    for (var channel = 0; channel < 4; channel++)
                    {
                        var sum = pixels[(((y0 * width) + x0) * 4) + channel] + pixels[(((y0 * width) + x1) * 4) + channel]
                            + pixels[(((y1 * width) + x0) * 4) + channel] + pixels[(((y1 * width) + x1) * 4) + channel];
                        half[(((y * halfWidth) + x) * 4) + channel] = (byte)((sum + 2) / 4);
                    }
                }
            }

            return (halfWidth, halfHeight, half);
        }

        // DXT1 of four colours: for each block of 4x4 pixels (the edges repeated past a side), the two end colours are the
        // block's extremes along the line its colours spread most on, and each pixel takes the nearest of the four. DXT5 puts
        // the block's alpha in front of that, in 8 bytes: two end values and a 3-bit choice of eight between them for each pixel.
        private static byte[] Compress(int width, int height, byte[] rgba, bool alpha)
        {
            var (blocksWide, blocksHigh) = ((width + 3) / 4, (height + 3) / 4);
            var size = alpha ? 16 : 8;
            var output = new byte[blocksWide * blocksHigh * size];
            var block = new float[16 * 3];
            var alphas = new byte[16];
            for (var blockY = 0; blockY < blocksHigh; blockY++)
            {
                for (var blockX = 0; blockX < blocksWide; blockX++)
                {
                    for (var i = 0; i < 16; i++)
                    {
                        var x = Math.Min(width - 1, (blockX * 4) + (i % 4));
                        var y = Math.Min(height - 1, (blockY * 4) + (i / 4));
                        for (var channel = 0; channel < 3; channel++)
                        {
                            block[(i * 3) + channel] = rgba[(((y * width) + x) * 4) + channel];
                        }

                        alphas[i] = rgba[(((y * width) + x) * 4) + 3];
                    }

                    var at = ((blockY * blocksWide) + blockX) * size;
                    if (alpha)
                    {
                        AlphaBlock(alphas).CopyTo(output.AsSpan(at));
                    }

                    Block(block).CopyTo(output.AsSpan(at + size - 8));
                }
            }

            return output;
        }

        // The alpha of a DXT5 block: the highest and the lowest value, then each pixel's nearest of the eight from the highest to
        // the lowest, in 3 bits each from the lowest bit of 6 bytes.
        private static byte[] AlphaBlock(byte[] alphas)
        {
            byte high = 0;
            byte low = 255;
            foreach (var value in alphas)
            {
                high = Math.Max(high, value);
                low = Math.Min(low, value);
            }

            var result = new byte[8];
            result[0] = high;
            result[1] = low;
            if (high == low)
            {
                return result;
            }

            var steps = new float[8];
            for (var step = 0; step < 8; step++)
            {
                steps[step] = step == 0 ? high : step == 1 ? low : (((8 - step) * high) + ((step - 1) * low)) / 7f;
            }

            ulong bits = 0;
            for (var i = 0; i < 16; i++)
            {
                var (best, nearest) = (0, float.MaxValue);
                for (var step = 0; step < 8; step++)
                {
                    var distance = Math.Abs(alphas[i] - steps[step]);
                    if (distance < nearest)
                    {
                        (best, nearest) = (step, distance);
                    }
                }

                bits |= (ulong)best << (3 * i);
            }

            for (var i = 0; i < 6; i++)
            {
                result[2 + i] = (byte)(bits >> (8 * i));
            }

            return result;
        }

        private static byte[] Block(float[] block)
        {
            // The mean, and the axis the colours spread most along (the covariance's main axis, by a few power steps).
            var mean = new float[3];
            for (var i = 0; i < 16; i++)
            {
                for (var channel = 0; channel < 3; channel++)
                {
                    mean[channel] += block[(i * 3) + channel] / 16f;
                }
            }

            var covariance = new float[9];
            for (var i = 0; i < 16; i++)
            {
                for (var a = 0; a < 3; a++)
                {
                    for (var b = 0; b < 3; b++)
                    {
                        covariance[(a * 3) + b] += (block[(i * 3) + a] - mean[a]) * (block[(i * 3) + b] - mean[b]);
                    }
                }
            }

            var axis = new[] { 1f, 1f, 1f };
            for (var step = 0; step < 8; step++)
            {
                var next = new float[3];
                for (var a = 0; a < 3; a++)
                {
                    next[a] = (covariance[a * 3] * axis[0]) + (covariance[(a * 3) + 1] * axis[1]) + (covariance[(a * 3) + 2] * axis[2]);
                }

                var length = MathF.Sqrt((next[0] * next[0]) + (next[1] * next[1]) + (next[2] * next[2]));
                if (length < 1e-6f)
                {
                    break;
                }

                axis = new[] { next[0] / length, next[1] / length, next[2] / length };
            }

            var (low, high) = (float.MaxValue, float.MinValue);
            for (var i = 0; i < 16; i++)
            {
                var along = ((block[i * 3] - mean[0]) * axis[0]) + ((block[(i * 3) + 1] - mean[1]) * axis[1]) + ((block[(i * 3) + 2] - mean[2]) * axis[2]);
                (low, high) = (Math.Min(low, along), Math.Max(high, along));
            }

            var first = To565(mean[0] + (axis[0] * high), mean[1] + (axis[1] * high), mean[2] + (axis[2] * high));
            var second = To565(mean[0] + (axis[0] * low), mean[1] + (axis[1] * low), mean[2] + (axis[2] * low));

            // The first colour greater than the second picks four colours, not three and transparent.
            if (first < second)
            {
                (first, second) = (second, first);
            }

            var result = new byte[8];
            BinaryPrimitives.WriteUInt16LittleEndian(result, first);
            BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(2), second);
            if (first == second)
            {
                return result;
            }

            var palette = new float[4, 3];
            var (one, two) = (From565(first), From565(second));
            for (var channel = 0; channel < 3; channel++)
            {
                palette[0, channel] = one[channel];
                palette[1, channel] = two[channel];
                palette[2, channel] = ((2 * one[channel]) + two[channel]) / 3f;
                palette[3, channel] = (one[channel] + (2 * two[channel])) / 3f;
            }

            uint indices = 0;
            for (var i = 0; i < 16; i++)
            {
                var (best, nearest) = (0, float.MaxValue);
                for (var entry = 0; entry < 4; entry++)
                {
                    var distance = 0f;
                    for (var channel = 0; channel < 3; channel++)
                    {
                        var difference = block[(i * 3) + channel] - palette[entry, channel];
                        distance += difference * difference;
                    }

                    if (distance < nearest)
                    {
                        (best, nearest) = (entry, distance);
                    }
                }

                indices |= (uint)best << (2 * i);
            }

            BinaryPrimitives.WriteUInt32LittleEndian(result.AsSpan(4), indices);
            return result;
        }

        private static ushort To565(float red, float green, float blue)
        {
            static int Channel(float value, int most) => (int)Math.Round(Math.Clamp(value, 0f, 255f) * most / 255f);
            return (ushort)((Channel(red, 31) << 11) | (Channel(green, 63) << 5) | Channel(blue, 31));
        }

        private static float[] From565(ushort colour)
        {
            return new[] { ((colour >> 11) & 31) * 255f / 31f, ((colour >> 5) & 63) * 255f / 63f, (colour & 31) * 255f / 31f };
        }

        private static void Put(byte[] header, int at, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(at), value);
        }
    }
}
