#if !MOONWELL_LUA
using System;
using System.IO;
using System.IO.Compression;

namespace Moonwell.Build
{
    /// <summary>
    /// The text the build writes the map's pathing in for a simulation (<c>TerrainData.SimulatedPathing</c>) and the simulation reads
    /// back, written once: a byte a 32 by 32 cell, row by row from the bottom left, deflated and written in base 64 (the grid's own
    /// alphabet). A map's rows are alike and its cells come in long runs, so a map of 256 by 256 tiles (a million cells) is a few
    /// thousand characters where the starting pathing the map class's <c>KeepPathing</c> keeps takes two characters for three cells.
    /// </summary>
    internal static class SimulatedPathingCodec
    {
        /// <summary>The text of the cells.</summary>
        /// <param name="cells">The cells, a byte each.</param>
        /// <returns>The text.</returns>
        internal static string Encode(byte[] cells)
        {
            using var packed = new MemoryStream();
            using (var deflate = new DeflateStream(packed, CompressionLevel.SmallestSize, true))
            {
                deflate.Write(cells, 0, cells.Length);
            }

            return Convert.ToBase64String(packed.ToArray());
        }

        /// <summary>The cells of a text.</summary>
        /// <param name="text">The text <see cref="Encode"/> wrote.</param>
        /// <param name="count">How many cells it holds.</param>
        /// <returns>The cells; null when the text holds some other number.</returns>
        internal static byte[]? Decode(string text, int count)
        {
            var cells = new byte[count];
            using var deflate = new DeflateStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress);
            var read = 0;
            while (read < count)
            {
                var got = deflate.Read(cells, read, count - read);
                if (got <= 0)
                {
                    return null;
                }

                read += got;
            }

            return deflate.ReadByte() < 0 ? cells : null;
        }
    }
}
#endif
