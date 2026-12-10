using System.Buffers.Binary;
using System.Text;

namespace Moonwell.Build
{
    /// <summary>
    /// A model file (MDX) as its chunks, in their order: what a build step needs to change a model and write it again with
    /// everything it does not change as it was. It knows where the nodes, layers, geosets and tracks of a version 1800
    /// model are, which the game's own models are, Classic and HD alike (read in the install, 11-12), and of a version 800
    /// one, which most community models are. The two differ in a layer (800 ends it after the alpha, 1800 goes on with the glow,
    /// the fresnel colour and the list of textures) and in a geoset (800 has no level of detail or name before its box).
    /// </summary>
    public sealed class MdxFile
    {
        /// <summary>The version of the game's own models, which a build writes.</summary>
        public const uint Version = 1800;

        /// <summary>The version of most community models, which is read as well.</summary>
        public const uint OlderVersion = 800;

        /// <summary>The bytes of a node's name, after its size.</summary>
        public const int NameLength = 80;

        /// <summary>Where a node's id is, from its start; its parent's id is 4 after, its flags 8 after.</summary>
        public const int IdAt = 4 + NameLength;

        /// <summary>The size of a box: a radius, the least x, y and z and the greatest.</summary>
        public const int BoxSize = 28;

        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("MDLX");

        private readonly List<(string Tag, byte[] Data)> chunks = new List<(string Tag, byte[] Data)>();

        /// <summary>The model's version as the file says, <see cref="OlderVersion"/> or <see cref="Version"/>; <see cref="Write"/> keeps it.</summary>
        public uint FileVersion { get; private set; } = Version;

        /// <summary>The chunks that hold nodes, whose ids run on from one to the next.</summary>
        public static IReadOnlyList<string> NodeTags { get; } = new[] { "BONE", "HELP", "LITE", "ATCH", "PREM", "PRE2", "RIBB", "CORN", "EVTS", "CLID" };

        /// <summary>The chunks' tags, in the file's order.</summary>
        public IEnumerable<string> Tags => chunks.Select(chunk => chunk.Tag);

        /// <summary>Reads a model's chunks.</summary>
        /// <param name="bytes">The file.</param>
        /// <returns>The model.</returns>
        /// <exception cref="InvalidDataException">The file is no version 800 or 1800 model, or is cut short.</exception>
        public static MdxFile Read(byte[] bytes)
        {
            if (bytes.Length < 4 || !bytes.AsSpan(0, 4).SequenceEqual(Magic))
            {
                throw new InvalidDataException("it is not an MDX model");
            }

            var model = new MdxFile();
            var at = 4;
            while (at < bytes.Length)
            {
                if (at + 8 > bytes.Length || U32(bytes, at + 4) > bytes.Length - at - 8)
                {
                    throw new InvalidDataException("its last part is cut short");
                }

                var size = (int)U32(bytes, at + 4);
                model.chunks.Add((Tag(bytes, at), bytes.AsSpan(at + 8, size).ToArray()));
                at += 8 + size;
            }

            var version = model.Get("VERS");
            var found = version is { Length: >= 4 } ? U32(version, 0) : 0;
            if (found != Version && found != OlderVersion)
            {
                throw new InvalidDataException($"it is version {found}, and the build reads version {OlderVersion}, as most community models are, and {Version}, as the game's own are");
            }

            model.FileVersion = found;

            return model;
        }

        /// <summary>The model's file.</summary>
        public byte[] Write()
        {
            using var stream = new MemoryStream();
            stream.Write(Magic);
            var size = new byte[4];
            foreach (var (tag, data) in chunks)
            {
                stream.Write(Encoding.ASCII.GetBytes(tag));
                BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)data.Length);
                stream.Write(size);
                stream.Write(data);
            }

            return stream.ToArray();
        }

        /// <summary>A chunk's data, to read or change in place; null when the model has none.</summary>
        public byte[]? Get(string tag)
        {
            var index = chunks.FindIndex(chunk => chunk.Tag == tag);
            return index < 0 ? null : chunks[index].Data;
        }

        /// <summary>Replaces a chunk's data, or adds the chunk after another one.</summary>
        public void Set(string tag, byte[] data, string after)
        {
            var index = chunks.FindIndex(chunk => chunk.Tag == tag);
            if (index >= 0)
            {
                chunks[index] = (tag, data);
                return;
            }

            chunks.Insert(chunks.FindIndex(chunk => chunk.Tag == after) + 1, (tag, data));
        }

        /// <summary>Takes a chunk out of the model.</summary>
        public void Remove(string tag)
        {
            chunks.RemoveAll(chunk => chunk.Tag == tag);
        }

        /// <summary>Where each node of a chunk starts and ends.</summary>
        /// <param name="tag">The chunk, one of <see cref="NodeTags"/>.</param>
        public IEnumerable<(int Start, int End)> Nodes(string tag)
        {
            var data = Get(tag) ?? Array.Empty<byte>();
            var at = 0;
            while (at < data.Length)
            {
                // Most records start with their size, then the node; a bone, helper, event or collision shape starts with its node.
                var start = tag is "BONE" or "HELP" or "EVTS" or "CLID" ? at : at + 4;
                var end = start + Step(data, start);
                var next = tag switch
                {
                    "BONE" => end + 8,
                    "HELP" => end,
                    "EVTS" => end + 12 + (4 * (int)U32(data, end + 4)),
                    "CLID" => end + 4 + ShapeSize(U32(data, end)),
                    _ => at + Step(data, at),
                };
                if (end > data.Length || next > data.Length)
                {
                    throw new InvalidDataException($"its {tag} part is cut short");
                }

                yield return (start, end);
                at = next;
            }
        }

        /// <summary>Where each layer of each material starts in MTLS, by material.</summary>
        public IReadOnlyList<IReadOnlyList<int>> Materials()
        {
            var data = Get("MTLS") ?? Array.Empty<byte>();
            var materials = new List<IReadOnlyList<int>>();
            for (var at = 0; at < data.Length; at += Step(data, at))
            {
                if (Tag(data, at + 12) != "LAYS")
                {
                    throw new InvalidDataException("a material has no layers");
                }

                var layers = new List<int>();
                var layer = at + 20;
                for (var left = U32(data, at + 16); left > 0; left--)
                {
                    layers.Add(layer);
                    layer += Step(data, layer);
                }

                materials.Add(layers);
            }

            return materials;
        }

        /// <summary>The number of a layer's texture in TEXS, or -1 for a layer that shows none.</summary>
        /// <param name="materials">The MTLS chunk's data.</param>
        /// <param name="layer">Where the layer starts, from <see cref="Materials"/>.</param>
        public int LayerTexture(byte[] materials, int layer)
        {
            if (FileVersion == OlderVersion)
            {
                return (int)U32(materials, layer + 12);
            }

            // In 1800 the textures are a list after the glow, the fresnel numbers and the shader; the first is the diffuse one.
            return U32(materials, layer + 56) > 0 ? (int)U32(materials, layer + 60) : -1;
        }

        /// <summary>The geosets: the model's parts, each drawn with one material.</summary>
        public IReadOnlyList<Geoset> Geosets()
        {
            var data = Get("GEOS") ?? Array.Empty<byte>();
            var geosets = new List<Geoset>();
            for (var at = 0; at < data.Length; at += Step(data, at))
            {
                var field = at + 4;
                var bones = 0;
                var boneCount = 0;
                foreach (var (tag, size) in new[] { ("VRTX", 12), ("NRMS", 12), ("PTYP", 4), ("PCNT", 4), ("PVTX", 2), ("GNDX", 1), ("MTGC", 4), ("MATS", 4) })
                {
                    if (Tag(data, field) != tag)
                    {
                        throw new InvalidDataException($"a part has {Tag(data, field)} where {tag} is expected");
                    }

                    boneCount = (int)U32(data, field + 4);
                    bones = field + 8;
                    field = bones + (boneCount * size);
                }

                // The material, two numbers, in 1800 the level of detail and its name of 80 bytes, then the box of the whole part
                // (28 bytes) and a count of boxes, one for each sequence: a radius, the least x, y and z and the greatest.
                var material = (int)U32(data, field);
                var head = FileVersion == OlderVersion ? 12 : 96;
                var count = (int)U32(data, field + head + BoxSize);
                var first = field + head + BoxSize + 4;
                var boxes = new List<(float Bottom, float Top)>();
                for (var i = 0; i < count; i++)
                {
                    var box = first + (BoxSize * i);
                    boxes.Add((F32(data, box + 12), F32(data, box + 24)));
                }

                geosets.Add(new Geoset(material, bones, boneCount, first, boxes));
            }

            return geosets;
        }

        /// <summary>A tag at a place in a chunk.</summary>
        public static string Tag(byte[] data, int at)
        {
            return Encoding.ASCII.GetString(data, at, 4);
        }

        /// <summary>A whole number at a place in a chunk.</summary>
        public static uint U32(byte[] data, int at)
        {
            return BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at));
        }

        /// <summary>A number at a place in a chunk.</summary>
        public static float F32(byte[] data, int at)
        {
            return BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(at));
        }

        /// <summary>Writes a whole number at a place in a chunk.</summary>
        public static void Put(byte[] data, int at, uint value)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at), value);
        }

        /// <summary>The size a record starts with, at least its own 4 bytes, so a walk over damaged data ends.</summary>
        public static int Step(byte[] data, int at)
        {
            var size = U32(data, at);
            if (size < 4 || size > data.Length - at)
            {
                throw new InvalidDataException("a record's size is wrong");
            }

            return (int)size;
        }

        private static int ShapeSize(uint kind)
        {
            return kind switch
            {
                0 or 1 => 24,
                2 => 16,
                3 => 28,
                _ => throw new InvalidDataException($"it has a collision shape of kind {kind}"),
            };
        }

        /// <summary>A part of a model: its material, where the ids of the bones that move it are in GEOS and how many, where its boxes are there, one of <see cref="BoxSize"/> bytes for each sequence, and its lowest and highest point in each.</summary>
        public sealed record Geoset(int Material, int BonesAt, int BoneCount, int BoxesAt, IReadOnlyList<(float Bottom, float Top)> Boxes);
    }
}
