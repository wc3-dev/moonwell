using System.Text;
using Moonwell.GameData;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The copies of models frames draw (decision 399): what the copy changes of a small model made here, and the game's own.</summary>
    public sealed class UprightModelTests
    {
        private const int Textures = 3;

        [Fact]
        public void the_copy_is_unshaded_with_the_team_colour_set_and_the_glow_blank()
        {
            var copy = MdxFile.Read(UprightModel.Make(Model(), 0, 1));

            var textures = copy.Get("TEXS")!;
            Assert.Equal(new[] { @"Textures\Body.blp", @"ReplaceableTextures\TeamColor\TeamColor01.blp", @"UI\Widgets\EscMenu\Human\blank-background.blp" }, Enumerable.Range(0, Textures).Select(i => Text(textures, (i * 268) + 4, 260)));
            Assert.All(Enumerable.Range(0, Textures), i => Assert.Equal(0u, MdxFile.U32(textures, i * 268)));
            var materials = copy.Materials();
            var layers = copy.Get("MTLS")!;
            Assert.All(materials.SelectMany(material => material), layer => Assert.Equal(1u, MdxFile.U32(layers, layer + 8) & 1));
            Assert.Equal(1u, MdxFile.U32(layers, materials[0][0] + 4));
            Assert.Equal(2u, MdxFile.U32(layers, materials[2][0] + 4));
        }

        [Fact]
        public void the_emitters_become_helpers_and_every_id_moves_up_one_under_the_new_root()
        {
            var copy = MdxFile.Read(UprightModel.Make(Model(), 0, 0));

            Assert.DoesNotContain("PRE2", copy.Tags);
            var nodes = MdxFile.NodeTags.SelectMany(tag => copy.Nodes(tag).Select(node => Node(copy.Get(tag)!, node.Start))).ToList();
            Assert.Equal(
                new[] { ("MoonwellRoot", 0, -1, 256u), ("Body", 1, 0, 256u), ("Arm", 2, 1, 8u), ("Smoke", 3, 2, 8u) },
                nodes);
            Assert.Equal(4 * 12, copy.Get("PIVT")!.Length);
            var geosets = copy.Get("GEOS")!;
            Assert.All(copy.Geosets(), geoset => Assert.Equal(1u, MdxFile.U32(geosets, geoset.BonesAt)));
        }

        [Fact]
        public void the_root_scales_the_parts_shown_standing_to_a_height_of_1_and_turns_them()
        {
            // The body is from -10 to 90 as it stands; the glow (to 500) and the hidden part (to 900) are left out.
            var copy = MdxFile.Read(UprightModel.Make(Model(), 90, 0));

            var bone = copy.Get("BONE")!;
            var track = MdxFile.IdAt + 12;
            Assert.Equal("KGTR", MdxFile.Tag(bone, track));
            var lift = Values(bone, track + 20, 3);
            Assert.Equal(0.0f, lift[0]);
            Assert.Equal(0.1f, lift[1], 5);
            Assert.Equal(0.0f, lift[2]);
            Assert.Equal("KGRT", MdxFile.Tag(bone, track + 32));
            var turn = Values(bone, track + 52, 4);
            Assert.Equal(-0.7071f, turn[0], 4);
            Assert.Equal(0.0f, turn[1], 4);
            Assert.Equal(0.0f, turn[2], 4);
            Assert.Equal(0.7071f, turn[3], 4);
            Assert.Equal("KGSC", MdxFile.Tag(bone, track + 68));
            Assert.Equal(new[] { 0.01f, 0.01f, 0.01f }, Values(bone, track + 88, 3));

            // On a global sequence of its own, after the model's one.
            Assert.Equal(8, copy.Get("GLBS")!.Length);
            Assert.Equal(1u, MdxFile.U32(bone, track + 12));
        }

        [Fact]
        public void a_plain_Stand_comes_first_with_its_boxes_as_a_frame_plays_the_first_sequence()
        {
            var copy = MdxFile.Read(UprightModel.Make(Model(), 0, 0));

            var sequences = copy.Get("SEQS")!;
            Assert.Equal(new[] { "Stand - 1", "Stand Ready", "Walk" }, Enumerable.Range(0, 3).Select(i => Text(sequences, i * 132, 80)));
            Assert.Equal(new[] { 100u, 400u, 300u }, Enumerable.Range(0, 3).Select(i => MdxFile.U32(sequences, (i * 132) + 80)));
            Assert.Equal(new[] { (-10.0f, 90.0f), (0.0f, 70.0f), (0.0f, 50.0f) }, copy.Geosets()[0].Boxes);
        }

        [Fact]
        public void a_model_that_cannot_be_copied_says_why()
        {
            Assert.Contains("not an MDX model", Refusal(Encoding.ASCII.GetBytes("no model at all")));
            Assert.Contains("version 900", Refusal(Model(version: 900)));
            Assert.Contains("an HD model", Refusal(Model(hd: true)));
            Assert.Contains("no Stand animation", Refusal(Model(stands: false)));
            Assert.Contains("numbered in a row", Refusal(Model(pivots: 4)));
            Assert.Contains("cut short", Refusal(Model()[..^4]));
        }

        [Fact]
        public void a_version_800_model_is_read_copied_and_written_as_it_is()
        {
            var source = Model(version: 800);
            Assert.Equal(source, MdxFile.Read(source).Write());

            var copy = MdxFile.Read(UprightModel.Make(source, 0, 1));

            Assert.Equal(800u, copy.FileVersion);
            var layers = copy.Get("MTLS")!;
            var materials = copy.Materials();
            Assert.Equal(Textures, materials.Count);
            Assert.All(materials.SelectMany(material => material), layer => Assert.Equal(1u, MdxFile.U32(layers, layer + 8) & 1));
            Assert.Equal(new[] { 0, 1, 2 }, materials.Select(material => copy.LayerTexture(layers, material[0])));
            Assert.Equal(2u, MdxFile.U32(layers, materials[2][0] + 4));
            Assert.Equal(3, copy.Geosets().Count);
            Assert.Equal(new[] { 0, 2, 1 }, copy.Geosets().Select(geoset => geoset.Material));
        }

        [InstallFact]
        public void the_games_own_models_are_copied_and_read_again()
        {
            using var game = GameFiles.Open(GameInstall.Require(null));
            foreach (var path in new[] { @"Units\Human\Footman\Footman.mdx", @"Units\Human\HeroPaladin\HeroPaladin.mdx", @"Units\Human\Knight\Knight.mdx", @"Units\Undead\FrostWyrm\FrostWyrm.mdx" })
            {
                var copy = MdxFile.Read(UprightModel.Make(game.Read(path)!, 30, 0));

                Assert.DoesNotContain("PRE2", copy.Tags);
                Assert.DoesNotContain("RIBB", copy.Tags);
                var ids = MdxFile.NodeTags.SelectMany(tag => copy.Nodes(tag).Select(node => Node(copy.Get(tag)!, node.Start).Id)).Order();
                Assert.Equal(Enumerable.Range(0, copy.Get("PIVT")!.Length / 12), ids);
            }

            Assert.Contains("an HD model", Refusal(game.Read(@"Units\Human\Footman\Footman.mdx", "hd")!));
        }

        private static string Refusal(byte[] model)
        {
            return Assert.Throws<InvalidDataException>(() => UprightModel.Make(model, 0, 0)).Message;
        }

        private static (string Name, int Id, int Parent, uint Flags) Node(byte[] data, int start)
        {
            var id = start + MdxFile.IdAt;
            return (Text(data, start + 4, MdxFile.NameLength), (int)MdxFile.U32(data, id), (int)MdxFile.U32(data, id + 4), MdxFile.U32(data, id + 8));
        }

        private static string Text(byte[] data, int at, int length)
        {
            return Encoding.ASCII.GetString(data, at, length).TrimEnd('\0');
        }

        private static float[] Values(byte[] data, int at, int count)
        {
            return Enumerable.Range(0, count).Select(i => MdxFile.F32(data, at + (4 * i))).ToArray();
        }

        // A body, a glow and a part hidden as it stands, moved by the bone Body (0); a helper Arm (1) that faces the camera
        // hangs on it, and a particle emitter Smoke (2) on that. It has a global sequence of its own, and its Walk and Stand
        // Ready come before its Stand - 1.
        private static byte[] Model(uint version = 1800, bool hd = false, bool stands = true, int pivots = 3)
        {
            return Bytes(file =>
            {
                file.Write(Encoding.ASCII.GetBytes("MDLX"));
                Chunk(file, "VERS", data => data.Write(version));
                Chunk(file, "SEQS", data =>
                {
                    foreach (var (name, start) in new[] { ("Walk", 300), (stands ? "Stand Ready" : "Walk - 2", 400), (stands ? "Stand - 1" : "Walk - 3", 100) })
                    {
                        Write(data, name, 80);
                        data.Write(start);
                        data.Write(start + 100);
                        data.Write(new byte[132 - 88]);
                    }
                });
                Chunk(file, "GLBS", data => data.Write(500));
                Chunk(file, "MTLS", data =>
                {
                    for (var texture = 0; texture < Textures; texture++)
                    {
                        // The material, then its one layer: its filter (1 cut out, 3 added for the glow), shading and, in 1800, last, how many
                        // textures and which (68 bytes); in 800 the layer is 28 bytes and holds its one texture after the shading.
                        var older = version == 800;
                        var layer = older ? 28 : 68;
                        data.Write(12 + 8 + layer);
                        data.Write(new byte[8]);
                        data.Write(Encoding.ASCII.GetBytes("LAYS"));
                        data.Write(1);
                        data.Write(layer);
                        data.Write(texture == 2 ? 3 : 1);
                        if (older)
                        {
                            data.Write(0);
                            data.Write(texture);
                            data.Write(new byte[12]);
                            continue;
                        }

                        data.Write(new byte[44]);
                        data.Write(0);
                        data.Write(1);
                        data.Write(texture);
                        data.Write(0);
                    }
                });
                Chunk(file, "TEXS", data =>
                {
                    for (var texture = 0; texture < Textures; texture++)
                    {
                        data.Write(texture);
                        Write(data, texture == 0 ? @"Textures\Body.blp" : string.Empty, 260);
                        data.Write(0);
                    }
                });
                Chunk(file, "GEOS", data =>
                {
                    Geoset(data, 0, -10.0f, 90.0f, version);
                    Geoset(data, 2, 0.0f, 500.0f, version);
                    Geoset(data, 1, 0.0f, 900.0f, version);
                });

                // The third part's alpha: 1 in an earlier sequence, 0 as this one starts, 1 later in it.
                Chunk(file, "GEOA", data =>
                {
                    data.Write(28 + 16 + (3 * 8));
                    data.Write(1.0f);
                    data.Write(new byte[16]);
                    data.Write(2);
                    data.Write(Encoding.ASCII.GetBytes("KGAO"));
                    data.Write(3);
                    data.Write(0);
                    data.Write(-1);
                    foreach (var (time, alpha) in new[] { (50, 1.0f), (100, 0.0f), (150, 1.0f) })
                    {
                        data.Write(time);
                        data.Write(alpha);
                    }
                });
                Chunk(file, "BONE", data =>
                {
                    Node(data, "Body", 0, -1, 256);
                    data.Write(0);
                    data.Write(-1);
                });
                Chunk(file, "HELP", data => Node(data, "Arm", 1, 0, 8));
                Chunk(file, "PIVT", data => data.Write(new byte[12 * pivots]));
                Chunk(file, "PRE2", data =>
                {
                    data.Write(4 + 96 + 8);
                    Node(data, "Smoke", 2, 1, 4096 + 8);
                    data.Write(new byte[8]);
                });
                if (hd)
                {
                    Chunk(file, "BPOS", data => data.Write(0));
                }
            });
        }

        private static void Geoset(BinaryWriter file, int material, float bottom, float top, uint version)
        {
            var body = Bytes(data =>
            {
                foreach (var (tag, count, size) in new[] { ("VRTX", 3, 12), ("NRMS", 3, 12), ("PTYP", 1, 4), ("PCNT", 1, 4), ("PVTX", 3, 2), ("GNDX", 3, 1), ("MTGC", 1, 4), ("MATS", 1, 4) })
                {
                    data.Write(Encoding.ASCII.GetBytes(tag));
                    data.Write(count);
                    data.Write(new byte[count * size]);
                }

                data.Write(material);
                data.Write(new byte[(version == 800 ? 8 : 12 + 80) + 28]);
                var boxes = new[] { (0.0f, 50.0f), (0.0f, 70.0f), (bottom, top) };
                data.Write(boxes.Length);
                foreach (var (low, high) in boxes)
                {
                    foreach (var number in new[] { 0.0f, 0.0f, 0.0f, low, 0.0f, 0.0f, high })
                    {
                        data.Write(number);
                    }
                }
            });
            file.Write(body.Length + 4);
            file.Write(body);
        }

        private static void Node(BinaryWriter file, string name, int id, int parent, int flags)
        {
            file.Write(96);
            Write(file, name, MdxFile.NameLength);
            file.Write(id);
            file.Write(parent);
            file.Write(flags);
        }

        private static void Write(BinaryWriter file, string text, int length)
        {
            file.Write(Encoding.ASCII.GetBytes(text.PadRight(length, '\0')));
        }

        private static void Chunk(BinaryWriter file, string tag, Action<BinaryWriter> write)
        {
            var data = Bytes(write);
            file.Write(Encoding.ASCII.GetBytes(tag));
            file.Write(data.Length);
            file.Write(data);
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
    }
}
