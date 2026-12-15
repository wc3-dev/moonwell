using System.Buffers.Binary;
using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// What <see cref="StockAssets"/> needs to know of a Classic model file (an MDX: <c>MDLX</c>, then chunks of a 4-byte tag and a 4-byte
    /// little-endian size): whether it holds a light, which Reforged graphics lights the ground with (seen 12-15 around the Classic torch,
    /// lantern post and brazier), and whether its texture list holds a replaceable id the game does not fill by itself (1 and 2 are team
    /// colour and team glow; 0 is a file), which a doodad has no field to fill (seen 12-15: the cave and cliff doodads draw white).
    /// </summary>
    internal static class MdxChecks
    {
        // A texture record: the replaceable id, the file's name (260 bytes) and the flags.
        private const int TextureRecord = 268;

        /// <summary>What a model file holds.</summary>
        /// <param name="Readable">Whether the file read as an MDX to its end.</param>
        /// <param name="Light">Whether it has a <c>LITE</c> chunk with a size above 0.</param>
        /// <param name="Replaceable">Whether a texture of it has a replaceable id other than 0, 1 and 2.</param>
        internal readonly record struct Content(bool Readable, bool Light, bool Replaceable);

        /// <summary>Reads the chunks of a model file.</summary>
        /// <param name="bytes">The file.</param>
        /// <returns>What it holds; not readable for a file that is no MDX or that a chunk runs past the end of.</returns>
        internal static Content Read(byte[] bytes)
        {
            if (bytes.Length < 4 || Encoding.ASCII.GetString(bytes, 0, 4) != "MDLX")
            {
                return new Content(false, false, false);
            }

            bool light = false, replaceable = false;
            var position = 4;
            while (position < bytes.Length)
            {
                if (bytes.Length - position < 8)
                {
                    return new Content(false, false, false);
                }

                var tag = Encoding.ASCII.GetString(bytes, position, 4);
                var size = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(position + 4, 4));
                position += 8;
                if (size > (uint)(bytes.Length - position))
                {
                    return new Content(false, false, false);
                }

                if (tag == "LITE" && size > 0)
                {
                    light = true;
                }
                else if (tag == "TEXS")
                {
                    if (size % TextureRecord != 0)
                    {
                        return new Content(false, false, false);
                    }

                    for (var record = 0; record < size / TextureRecord; record++)
                    {
                        var id = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(position + (record * TextureRecord), 4));
                        replaceable |= id > 2;
                    }
                }

                position += (int)size;
            }

            return new Content(true, light, replaceable);
        }
    }
}
