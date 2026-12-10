using System.Text;
using static Moonwell.Build.MdxFile;

namespace Moonwell.Build
{
    /// <summary>
    /// The copy of a Classic model that a frame can draw (decision 399). A frame draws a model from straight above, its
    /// particles over the whole screen, its team glow as a white square, and in Reforged graphics as a black shape (seen
    /// 11-29). The copy stands upright, turned, its Stand first, as a frame plays a model's first sequence (seen 11-29), with
    /// no light on it and nothing that emits, and fits a height of 1, its
    /// lowest point at 0, so the frame's scale is its height (seen in Classic and Reforged graphics 11-29).
    /// </summary>
    public static class UprightModel
    {
        // Draws nothing (seen 10-14).
        private const string Blank = @"UI\Widgets\EscMenu\Human\blank-background.blp";

        private const int TextureSize = 268;

        private const int TexturePathLength = 260;

        private const uint TeamColour = 1;

        private const uint TeamGlow = 2;

        private const uint Unshaded = 1;

        private const uint Blended = 2;

        private const int SequenceSize = 132;

        // A part this see-through as the model stands is not shown then.
        private const float Hidden = 0.1f;

        // These become helpers, which draw and play nothing but keep their ids and what hangs on them.
        private static readonly string[] Emitters = { "LITE", "PREM", "PRE2", "RIBB", "CORN", "EVTS" };

        /// <summary>Makes the copy.</summary>
        /// <param name="source">The model's file.</param>
        /// <param name="facing">How far it turns from facing the player, in degrees, to the right of the screen.</param>
        /// <param name="colour">The player colour of its team-coloured parts, 0 for red.</param>
        /// <returns>The copy's file.</returns>
        /// <exception cref="InvalidDataException">The model cannot be copied; the message says why.</exception>
        public static byte[] Make(byte[] source, float facing, int colour)
        {
            try
            {
                return Copy(MdxFile.Read(source), facing, colour);
            }
            catch (Exception failure) when (failure is ArgumentException or IndexOutOfRangeException or OverflowException)
            {
                throw new InvalidDataException("a part of it cannot be read");
            }
        }

        private static byte[] Copy(MdxFile model, float facing, int colour)
        {
            foreach (var needed in new[] { "SEQS", "MTLS", "TEXS", "GEOS", "BONE", "PIVT" })
            {
                if (model.Get(needed) == null)
                {
                    throw new InvalidDataException($"it has no {needed} part");
                }
            }

            if (model.Get("BPOS") != null)
            {
                throw new InvalidDataException("it is an HD model, and the copies are of Classic ones");
            }

            var glows = Textures(model, colour);
            var materials = model.Materials();
            var stand = Stand(model);
            var (bottom, top) = Standing(model, stand, materials, glows);
            PlayFirst(model, stand);
            Unshade(model, materials, glows);
            StopEmitters(model);
            MakeRoom(model);
            AddRoot(model, facing, 1.0f / (top - bottom), bottom);
            return model.Write();
        }

        // Gives the team colour's textures one of the game's own and the glow's a blank one, as a frame has no owner; the glow's are returned.
        private static HashSet<uint> Textures(MdxFile model, int colour)
        {
            var textures = model.Get("TEXS")!;
            var glows = new HashSet<uint>();
            for (var i = 0; i < textures.Length / TextureSize; i++)
            {
                var at = i * TextureSize;
                var kind = U32(textures, at);
                if (kind != TeamColour && kind != TeamGlow)
                {
                    continue;
                }

                if (kind == TeamGlow)
                {
                    glows.Add((uint)i);
                }

                var path = kind == TeamGlow ? Blank : $@"ReplaceableTextures\TeamColor\TeamColor{colour:00}.blp";
                Put(textures, at, 0);
                Array.Clear(textures, at + 4, TexturePathLength);
                Encoding.ASCII.GetBytes(path, 0, path.Length, textures, at + 4);
            }

            return glows;
        }

        // A layer: its size, filter, shading, texture, texture animation, coordinates, alpha, glow, three fresnel colours, two
        // fresnel numbers, shader and how many textures, then each texture's number and kind.
        private static bool IsGlow(MdxFile model, byte[] materials, int layer, HashSet<uint> glows)
        {
            var texture = model.LayerTexture(materials, layer);
            return texture >= 0 && glows.Contains((uint)texture);
        }

        private static void Unshade(MdxFile model, IReadOnlyList<IReadOnlyList<int>> materials, HashSet<uint> glows)
        {
            var data = model.Get("MTLS")!;
            foreach (var layer in materials.SelectMany(layers => layers))
            {
                Put(data, layer + 8, U32(data, layer + 8) | Unshaded);
                if (IsGlow(model, data, layer, glows))
                {
                    Put(data, layer + 4, Blended);
                }
            }
        }

        // The model's Stand: the first named just that or numbered ("Stand", "Stand - 1"), else the first whose name starts with
        // it ("Stand Ready").
        private static int Stand(MdxFile model)
        {
            var sequences = model.Get("SEQS")!;
            var names = Enumerable.Range(0, sequences.Length / SequenceSize)
                .Select(i => Encoding.ASCII.GetString(sequences, i * SequenceSize, NameLength).Split('\0')[0].Trim())
                .ToList();
            var starts = names.FindIndex(name => name.StartsWith("Stand", StringComparison.OrdinalIgnoreCase));
            var plain = names.FindIndex(name => name.StartsWith("Stand", StringComparison.OrdinalIgnoreCase) && name[5..].All(letter => letter is ' ' or '-' || char.IsAsciiDigit(letter)));
            return plain >= 0 ? plain : starts >= 0 ? starts : throw new InvalidDataException("it has no Stand animation");
        }

        // Swaps a sequence with the model's first, with each part's box for it, as a frame plays the first: the Walk or the
        // Birth of the models that have one there (seen 11-29).
        private static void PlayFirst(MdxFile model, int sequence)
        {
            Swap(model.Get("SEQS")!, 0, sequence * SequenceSize, SequenceSize);
            var geosets = model.Get("GEOS")!;
            foreach (var geoset in model.Geosets())
            {
                if (sequence < geoset.Boxes.Count)
                {
                    Swap(geosets, geoset.BoxesAt, geoset.BoxesAt + (sequence * BoxSize), BoxSize);
                }
            }
        }

        private static void Swap(byte[] data, int first, int second, int size)
        {
            var kept = data[first..(first + size)];
            Array.Copy(data, second, data, first, size);
            kept.CopyTo(data, second);
        }

        // The lowest and highest point of the parts shown as the Stand sequence starts, its glow left out: a hero's glow
        // makes the model's own box about half as high again (read in the game's files).
        private static (float Bottom, float Top) Standing(MdxFile model, int stand, IReadOnlyList<IReadOnlyList<int>> materials, HashSet<uint> glows)
        {
            var sequences = model.Get("SEQS")!;
            var start = (int)U32(sequences, (stand * SequenceSize) + 80);
            var end = (int)U32(sequences, (stand * SequenceSize) + 84);
            var layers = model.Get("MTLS")!;
            var geosets = model.Geosets();
            var bottom = float.MaxValue;
            var top = float.MinValue;
            for (var i = 0; i < geosets.Count; i++)
            {
                var geoset = geosets[i];
                if (materials[geoset.Material].Any(layer => IsGlow(model, layers, layer, glows)) || stand >= geoset.Boxes.Count || Alpha(model, i, start, end) < Hidden)
                {
                    continue;
                }

                bottom = Math.Min(bottom, geoset.Boxes[stand].Bottom);
                top = Math.Max(top, geoset.Boxes[stand].Top);
            }

            return top - bottom >= 1.0f ? (bottom, top) : throw new InvalidDataException("nothing of it but a glow shows in its Stand animation");
        }

        // How opaque a part is as a sequence starts: the last key of its alpha track up to then, else the sequence's first. A
        // track on a global sequence gives its first key, and one with no key in the sequence leaves the part shown.
        private static float Alpha(MdxFile model, int geoset, int start, int end)
        {
            var data = model.Get("GEOA") ?? Array.Empty<byte>();
            for (var at = 0; at < data.Length; at += Step(data, at))
            {
                if (U32(data, at + 24) != geoset)
                {
                    continue;
                }

                var track = at + 28;
                if (track >= at + Step(data, at) || Tag(data, track) != "KGAO")
                {
                    return F32(data, at + 4);
                }

                // Hermite and Bezier keys hold two tangents after their value.
                var keys = (int)U32(data, track + 4);
                var keySize = U32(data, track + 8) >= 2 ? 16 : 8;
                var global = U32(data, track + 12) != uint.MaxValue;
                float? alpha = null;
                for (var i = 0; i < keys; i++)
                {
                    var key = track + 16 + (i * keySize);
                    var time = (int)U32(data, key);
                    if (global || (time >= start && time <= end && (alpha == null || time <= start)))
                    {
                        alpha = F32(data, key + 4);
                        if (global)
                        {
                            break;
                        }
                    }
                }

                return alpha ?? 1.0f;
            }

            return 1.0f;
        }

        private static void StopEmitters(MdxFile model)
        {
            var helpers = new List<byte>(model.Get("HELP") ?? Array.Empty<byte>());
            foreach (var tag in Emitters)
            {
                if (model.Get(tag) is not { } data)
                {
                    continue;
                }

                foreach (var (start, end) in model.Nodes(tag))
                {
                    // The low byte is how the node follows its parent and the camera, the rest what kind it was.
                    var node = data[start..end];
                    Put(node, IdAt + 8, U32(node, IdAt + 8) & 0xFF);
                    helpers.AddRange(node);
                }

                model.Remove(tag);
            }

            if (helpers.Count > 0)
            {
                model.Set("HELP", helpers.ToArray(), "BONE");
            }
        }

        // Moves every node's id up by one, with every use of it, and hangs those that have no parent on the new node 0. A node
        // added last as their parent turned nothing (seen 11-29).
        private static void MakeRoom(MdxFile model)
        {
            var ids = new List<int>();
            foreach (var tag in MdxFile.NodeTags)
            {
                foreach (var (start, _) in model.Nodes(tag))
                {
                    var data = model.Get(tag)!;
                    var id = U32(data, start + IdAt);
                    var parent = U32(data, start + IdAt + 4);
                    ids.Add((int)id);
                    Put(data, start + IdAt, id + 1);
                    Put(data, start + IdAt + 4, parent == uint.MaxValue ? 0 : parent + 1);
                }
            }

            ids.Sort();
            if (!ids.SequenceEqual(Enumerable.Range(0, model.Get("PIVT")!.Length / 12)))
            {
                throw new InvalidDataException("its bones and other nodes are not numbered in a row, each with its pivot");
            }

            var geosets = model.Get("GEOS")!;
            foreach (var geoset in model.Geosets())
            {
                for (var i = 0; i < geoset.BoneCount; i++)
                {
                    var at = geoset.BonesAt + (4 * i);
                    Put(geosets, at, U32(geosets, at) + 1);
                }
            }
        }

        // Adds node 0, a bone with no part of its own: it turns, sizes and lifts the model, on a global sequence of its own, as
        // a key outside the sequence that plays does nothing.
        private static void AddRoot(MdxFile model, float facing, float scale, float bottom)
        {
            var globals = model.Get("GLBS") ?? Array.Empty<byte>();
            var sequence = globals.Length / 4;
            model.Set("GLBS", Join(globals, Bytes(writer => writer.Write(1000))), "SEQS");

            // A model's front is its x and its top its z; a frame's right is x, its top y, and z points at the player. This
            // turns x to z, y to x and z to y, then turns the model about the frame's y.
            var half = facing * Math.PI / 360;
            var (sin, cos) = ((float)Math.Sin(half) * 0.5f, (float)Math.Cos(half) * 0.5f);
            var turn = new[] { -cos - sin, -cos + sin, -cos + sin, cos + sin };
            var node = Bytes(writer =>
            {
                writer.Write(Encoding.ASCII.GetBytes("MoonwellRoot".PadRight(NameLength, '\0')));
                writer.Write(0);
                writer.Write(-1);
                writer.Write(256);
                Key(writer, "KGTR", sequence, 0.0f, -bottom * scale, 0.0f);
                Key(writer, "KGRT", sequence, turn);
                Key(writer, "KGSC", sequence, scale, scale, scale);
            });
            var bone = Bytes(writer =>
            {
                writer.Write(node.Length + 4);
                writer.Write(node);
                writer.Write(-1);
                writer.Write(-1);
            });
            model.Set("BONE", Join(bone, model.Get("BONE")!), "BONE");
            model.Set("PIVT", Join(new byte[12], model.Get("PIVT")!), "PIVT");
        }

        // A track of one key that holds.
        private static void Key(BinaryWriter writer, string tag, int sequence, params float[] value)
        {
            writer.Write(Encoding.ASCII.GetBytes(tag));
            writer.Write(1);
            writer.Write(0);
            writer.Write(sequence);
            writer.Write(0);
            foreach (var number in value)
            {
                writer.Write(number);
            }
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                write(writer);
            }

            return stream.ToArray();
        }

        private static byte[] Join(byte[] first, byte[] second)
        {
            return first.Concat(second).ToArray();
        }
    }
}
