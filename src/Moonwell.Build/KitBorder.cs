using System;
using System.IO;

namespace Moonwell.Build
{
    /// <summary>
    /// The UI kit's square minimap border (J68): MoonwellKit\MinimapBorder.blp, an image the build writes into a map that
    /// uses the kit, a gold edge with a dark line on each side and clear inside it. Moonwell.Kit's Theme names it
    /// (Theme.MinimapBorder).
    /// </summary>
    internal static class KitBorder
    {
        internal const string FileName = @"MoonwellKit\MinimapBorder.blp";

        internal const int Side = 256;

        /// <summary>The whole edge's width in pixels, and the dark lines' at its outside and inside.</summary>
        internal const int Edge = 14;

        private const int Line = 3;

        /// <summary>Writes the image into the staged map.</summary>
        internal static void Write(string stagedFolder)
        {
            Directory.CreateDirectory(Path.Combine(stagedFolder, "MoonwellKit"));
            Images.Write(Path.Combine(stagedFolder, FileName), Side, Side, Pixels());
        }

        /// <summary>The image's pixels, blue, green, red and alpha.</summary>
        internal static byte[] Pixels()
        {
            var pixels = new byte[Side * Side * 4];
            for (var y = 0; y < Side; y++)
            {
                for (var x = 0; x < Side; x++)
                {
                    var depth = Math.Min(Math.Min(x, y), Math.Min(Side - 1 - x, Side - 1 - y));
                    if (depth >= Edge)
                    {
                        continue;
                    }

                    var dark = depth < Line || depth >= Edge - Line;
                    var at = ((y * Side) + x) * 4;
                    pixels[at] = dark ? (byte)10 : (byte)60;
                    pixels[at + 1] = dark ? (byte)20 : (byte)150;
                    pixels[at + 2] = dark ? (byte)30 : (byte)200;
                    pixels[at + 3] = 255;
                }
            }

            return pixels;
        }
    }
}
