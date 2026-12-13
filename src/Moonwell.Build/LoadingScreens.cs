using System.Buffers.Binary;
using System.Text;
using StbImageSharp;
using War3Net.Build.Info;

namespace Moonwell.Build
{
    /// <summary>
    /// The map class's loading screen (decision 412): the picture cut into four textures, a model of Moonwell's own that shows
    /// them as the game's own loading screens do, and the map info's fields that name the model and hold the texts.
    /// </summary>
    /// <remarks>
    /// Seen in the game (3.0.1, classic and Reforged; game facts): the game lays the model's textures out by their pixel sizes,
    /// four of them as a 2x2 grid in the order bottom left, bottom right, top right, top left, and fits the grid inside the
    /// window keeping its shape. Every texture up to 1024 a side drew, a power of two or not; one that fails, such as a
    /// larger one, blanks the whole picture.
    /// </remarks>
    public static class LoadingScreens
    {
        /// <summary>The value of <c>Moonwell.LoadingTexture.Blp</c>, the default: one BLP.</summary>
        public const int Blp = 0;

        /// <summary>The value of <c>Moonwell.LoadingTexture.Pieces</c>: four BLPs.</summary>
        public const int Pieces = 1;

        /// <summary>The value of <c>Moonwell.LoadingTexture.Dds</c>: one DXT1 DDS.</summary>
        public const int Dds = 2;

        /// <summary>The model's path in the map, at its root.</summary>
        public const string ModelPath = "LoadingScreen.mdx";

        /// <summary>The longest side a picture goes in at as four pieces: two of 1024, the largest texture seen to draw without FullResolution.</summary>
        public const int LargestSide = 2048;

        // shortcut: 4096x2304 drew as one BLP and as one DDS in both graphics modes; 4096 high, and larger, were not tried.
        // Raise it, or lower it for a tall picture, once that is seen.

        /// <summary>The longest side a picture goes in at as one texture, which the model shows at full resolution.</summary>
        public const int LargestWholeSide = 4096;

        /// <summary>The one texture's path in the map as a BLP.</summary>
        public const string WholeBlp = "LoadingScreen.blp";

        /// <summary>The one texture's path in the map as a DDS.</summary>
        public const string WholeDds = "LoadingScreen.dds";

        // A material's flag that keeps its texture at its full size, which a texture over 1024 needs to draw (game facts).
        private const uint FullResolution = 0x20;

        /// <summary>The shortest side a picture may have: its pieces are at least 128, the smallest seen to draw on a side.</summary>
        public const int SmallestSide = 256;

        // The parts of the game's own loading screens, each a quarter of the 4:3 frame: x from, x to, y from, y to.
        private static readonly (float X0, float X1, float Y0, float Y1)[] Parts =
        {
            (0f, 0.4f, 0f, 0.2f), (0.4f, 0.8f, 0f, 0.2f), (0.4f, 0.8f, 0.2f, 0.6f), (0f, 0.4f, 0.2f, 0.6f),
        };

        // The one part of a picture in one texture: the whole frame.
        private static readonly (float X0, float X1, float Y0, float Y1)[] Whole = { (0f, 0.8f, 0f, 0.6f) };

        /// <summary>The pieces' paths in the map, in the model's order: bottom left, bottom right, top right, top left.</summary>
        public static IReadOnlyList<string> PieceNames { get; } = new[]
        {
            "LoadingScreen-BotLeft.blp", "LoadingScreen-BotRight.blp", "LoadingScreen-TopRight.blp", "LoadingScreen-TopLeft.blp",
        };

        /// <summary>Writes the map class's loading screen into the map info, in place of World Editor's, which the log notes; does nothing when the map class sets none.</summary>
        /// <param name="info">The map's info file.</param>
        /// <param name="setting">The map class's loading screen, or null.</param>
        /// <param name="texts">The map's trigger strings, to name World Editor's texts in the note.</param>
        /// <param name="log">The build log.</param>
        public static void Apply(MapInfo info, LoadingScreenSetting? setting, IReadOnlyDictionary<uint, string> texts, TextWriter log)
        {
            if (setting == null)
            {
                return;
            }

            var held = new List<string>();
            if (info.LoadingScreenBackgroundNumber >= 0)
            {
                held.Add($"the game's screen {info.LoadingScreenBackgroundNumber}");
            }
            else if (!string.IsNullOrWhiteSpace(info.LoadingScreenPath))
            {
                held.Add(info.LoadingScreenPath);
            }

            var title = MapTypes.TextOf(info.LoadingScreenTitle ?? string.Empty, texts);
            if (!string.IsNullOrWhiteSpace(title))
            {
                held.Add($"\"{title.ReplaceLineEndings(" ")}\"");
            }

            if (held.Count > 0)
            {
                log.WriteLine($"note: the map's loading screen in World Editor ({string.Join(", ", held)}) is replaced by the map class's");
            }

            // The loading screen leaves the HUD race as the map class or World Editor set it (decision 413): it draws the emblem, and was not seen to change the game's HUD, which follows the player's race: a selectable slot gets a race at each start (seen 12-13, 3.0.1.24371). One race draws its
            // emblem (Human and Forsaken seen); Selectable and none draw none.
            if (info.RaceHud != 0 && !info.RaceHud.HasFlag(PlayerRaceHud.Selectable))
            {
                log.WriteLine($"note: the map's HUD race {info.RaceHud} draws its emblem over the loading screen; set the map class's HudRace to Selectable or None (or the HUD race in World Editor) for the picture alone");
            }

            info.LoadingScreenBackgroundNumber = -1;
            info.LoadingScreenPath = ModelPath;

            // One space hides a line: an empty one would show the game's own (seen).
            info.LoadingScreenTitle = Shown(setting.Title);
            info.LoadingScreenSubtitle = Shown(setting.Subtitle);
            info.LoadingScreenText = Shown(setting.Text);
        }

        /// <summary>The picture's path in the assets, as the asset list names files (backslashes, no leading one); null with no loading screen.</summary>
        internal static string? PictureName(LoadingScreenSetting? setting)
        {
            return setting?.Picture.Trim().Replace('/', '\\').TrimStart('\\');
        }

        /// <summary>
        /// Makes the loading screen in the staged map: the model and the picture, in four pieces, as one BLP or as one DDS, or a
        /// DDS of the project's own as it is. Each mistake is kept, so the build names them with the rest: a file in the assets
        /// where the build puts one, and a picture that is not there, not read, too small or a DDS the game does not show. Gives
        /// the files it wrote, for the import list.
        /// </summary>
        /// <param name="project">The map project, its staged folder made.</param>
        /// <param name="setting">The map class's loading screen.</param>
        /// <param name="assets">The assets' files, as the asset list names them.</param>
        /// <param name="mistakes">Where mistakes are kept.</param>
        /// <param name="log">The build log; a picture scaled down is noted.</param>
        internal static IReadOnlyList<string> Write(MapProject project, LoadingScreenSetting setting, IReadOnlyList<string> assets, DataMistakes mistakes, TextWriter log)
        {
            foreach (var file in assets)
            {
                if (string.Equals(file, ModelPath, StringComparison.OrdinalIgnoreCase))
                {
                    mistakes.Of($@"assets\{file}").Add(0, $@"assets\{file} is where the build puts the loading screen's model; rename or remove it");
                }
                else if (PieceNames.Append(WholeBlp).Append(WholeDds).Contains(file, StringComparer.OrdinalIgnoreCase))
                {
                    mistakes.Of($@"assets\{file}").Add(0, $@"assets\{file} is where the build puts the loading screen's picture; rename or remove it");
                }
            }

            var name = PictureName(setting)!;
            var shown = $@"assets\{name}";
            var path = Path.Combine(project.AssetsFolder, name);
            var found = mistakes.Count;
            if (File.Exists(path) && string.Equals(Path.GetExtension(path), ".dds", StringComparison.OrdinalIgnoreCase))
            {
                return CopyDds(project, setting, path, shown, mistakes, found);
            }

            var picture = Read(path, shown, mistakes);
            if (picture is not { } read || mistakes.Count > found)
            {
                return Array.Empty<string>();
            }

            var (width, height, pixels) = read;
            var largest = setting.Texture == Pieces ? LargestSide : LargestWholeSide;
            if (width > largest || height > largest)
            {
                var scale = (double)largest / Math.Max(width, height);
                var (toWidth, toHeight) = (Math.Max(1, (int)Math.Round(width * scale)), Math.Max(1, (int)Math.Round(height * scale)));
                var kind = setting.Texture == Pieces ? "of four pieces" : "of one texture";
                log.WriteLine($"note: {shown} is {width}x{height}; a loading screen {kind} holds at most {largest} pixels on a side, so it goes in at {toWidth}x{toHeight}");
                pixels = Scale(pixels, width, height, toWidth, toHeight);
                (width, height) = (toWidth, toHeight);
            }

            if (setting.Texture != Pieces)
            {
                var texture = setting.Texture == Dds ? WholeDds : WholeBlp;
                var target = Path.Combine(project.StagedFolder, texture);
                if (setting.Texture == Dds)
                {
                    DdsFiles.WriteDxt1(target, width, height, pixels);
                }
                else
                {
                    Images.Write(target, width, height, Cut(pixels, width, 0, 0, width, height));
                }

                File.WriteAllBytes(Path.Combine(project.StagedFolder, ModelPath), Model(new[] { texture }));
                return new[] { texture, ModelPath };
            }

            // The left and top pieces take the odd pixel; the four meet without a gap, as the game lays them side by side.
            var (left, top) = ((width + 1) / 2, (height + 1) / 2);
            var pieces = new[]
            {
                (X: 0, Y: top, Width: left, Height: height - top),
                (X: left, Y: top, Width: width - left, Height: height - top),
                (X: left, Y: 0, Width: width - left, Height: top),
                (X: 0, Y: 0, Width: left, Height: top),
            };
            var written = new List<string>();
            for (var i = 0; i < pieces.Length; i++)
            {
                var piece = pieces[i];
                Images.Write(Path.Combine(project.StagedFolder, PieceNames[i]), piece.Width, piece.Height, Cut(pixels, width, piece.X, piece.Y, piece.Width, piece.Height));
                written.Add(PieceNames[i]);
            }

            File.WriteAllBytes(Path.Combine(project.StagedFolder, ModelPath), Model(PieceNames));
            written.Add(ModelPath);
            return written;
        }

        /// <summary>
        /// The loading screen's model: four flat, unshaded parts, each showing one texture, laid out as the game's own loading
        /// screens are; or, for one texture, one part across the frame whose material keeps the texture at full resolution.
        /// </summary>
        /// <param name="textures">The textures' paths in the map: four, in the order bottom left, bottom right, top right, top left, or one.</param>
        /// <returns>The model file, version 1800 as the game's own.</returns>
        public static byte[] Model(IReadOnlyList<string> textures)
        {
            var parts = textures.Count switch
            {
                1 => Whole,
                4 => Parts,
                _ => throw new ArgumentException("a loading screen's model has one texture or four", nameof(textures)),
            };
            var flags = textures.Count == 1 ? FullResolution : 0u;

            using var file = new MemoryStream();
            using var writer = new BinaryWriter(file);
            writer.Write(Encoding.ASCII.GetBytes("MDLX"));
            Chunk(writer, "VERS", chunk => chunk.Write(MdxFile.Version));
            Chunk(writer, "MODL", chunk =>
            {
                Text(chunk, "LoadingScreen", MdxFile.NameLength);
                Text(chunk, string.Empty, 260);
                Box(chunk, 0f, 0f, 0.8f, 0.6f);
                chunk.Write(150u);
            });

            // One sequence, as the game's own have; a frame plays a model's first.
            Chunk(writer, "SEQS", chunk =>
            {
                Text(chunk, "Birth", MdxFile.NameLength);
                chunk.Write(3333u);
                chunk.Write(26800u);
                chunk.Write(0f);
                chunk.Write(1u);
                chunk.Write(0f);
                chunk.Write(0u);
                chunk.Write(new byte[MdxFile.BoxSize]);
            });
            Chunk(writer, "MTLS", chunk =>
            {
                for (var i = 0; i < textures.Count; i++)
                {
                    Material(chunk, (uint)i, flags);
                }
            });
            Chunk(writer, "TEXS", chunk =>
            {
                foreach (var texture in textures)
                {
                    chunk.Write(0u);
                    Text(chunk, texture, 260);
                    chunk.Write(0u);
                }
            });
            Chunk(writer, "GEOS", chunk =>
            {
                for (var i = 0; i < parts.Length; i++)
                {
                    Geoset(chunk, parts[i], (uint)i);
                }
            });
            Chunk(writer, "BONE", chunk =>
            {
                chunk.Write(96u);
                Text(chunk, "LoadingScreen", MdxFile.NameLength);
                chunk.Write(0u);
                chunk.Write(uint.MaxValue);
                chunk.Write(0x100u);
                chunk.Write(uint.MaxValue);
                chunk.Write(uint.MaxValue);
            });
            Chunk(writer, "PIVT", chunk =>
            {
                chunk.Write(0.4f);
                chunk.Write(0.3f);
                chunk.Write(0f);
            });
            writer.Flush();
            return file.ToArray();
        }

        private static string Shown(string text)
        {
            return text.Length == 0 ? " " : text;
        }

        // A DDS of the project's own, which goes in as it is, as the one texture; a refused one is kept as a mistake.
        private static IReadOnlyList<string> CopyDds(MapProject project, LoadingScreenSetting setting, string path, string shown, DataMistakes mistakes, int found)
        {
            if (setting.Texture == Pieces)
            {
                mistakes.Of(shown).Add(0, $"{shown} is a DDS, which goes in as it is, and the map class's LoadingScreen asks for four pieces; leave Texture out, or give a PNG or JPG");
            }

            var bytes = File.ReadAllBytes(path);
            var (width, height, refused) = DdsFiles.Check(bytes);
            if (refused != null)
            {
                mistakes.Of(shown).Add(0, $"{shown} {refused}");
            }
            else if (width > LargestWholeSide || height > LargestWholeSide)
            {
                mistakes.Of(shown).Add(0, $"{shown} is {width}x{height}; a loading screen of one texture holds at most {LargestWholeSide} pixels on a side, so resize it");
            }
            else if (width < SmallestSide || height < SmallestSide)
            {
                mistakes.Of(shown).Add(0, $"{shown} is {width}x{height}; a loading screen's picture is at least {SmallestSide} pixels on each side, so use a larger one");
            }

            if (mistakes.Count > found)
            {
                return Array.Empty<string>();
            }

            File.WriteAllBytes(Path.Combine(project.StagedFolder, WholeDds), bytes);
            File.WriteAllBytes(Path.Combine(project.StagedFolder, ModelPath), Model(new[] { WholeDds }));
            return new[] { WholeDds, ModelPath };
        }

        // The picture's pixels as red, green, blue and alpha, or null with its mistake kept.
        private static (int Width, int Height, byte[] Pixels)? Read(string path, string shown, DataMistakes mistakes)
        {
            if (!File.Exists(path))
            {
                mistakes.Of(shown).Add(0, $"the map class's LoadingScreen names {shown}, which is not there; put the picture there or fix its path");
                return null;
            }

            var extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension is not (".png" or ".jpg" or ".jpeg"))
            {
                mistakes.Of(shown).Add(0, $"{shown} is no PNG, JPG or DDS; a loading screen's picture is one of the three");
                return null;
            }

            ImageResult image;
            try
            {
                using var stream = File.OpenRead(path);
                image = ImageResult.FromStream(stream, ColorComponents.RedGreenBlueAlpha);
            }
            catch (Exception failure) when (failure is not IOException and not UnauthorizedAccessException)
            {
                mistakes.Of(shown).Add(0, $"{shown} is not a picture the build can read ({failure.Message})");
                return null;
            }

            if (image.Width < SmallestSide || image.Height < SmallestSide)
            {
                mistakes.Of(shown).Add(0, $"{shown} is {image.Width}x{image.Height}; a loading screen's picture is at least {SmallestSide} pixels on each side, so use a larger one");
                return null;
            }

            return (image.Width, image.Height, image.Data);
        }

        // Each pixel of the smaller picture is the mean of the pixels it covers in the larger one.
        internal static byte[] Scale(byte[] pixels, int width, int height, int toWidth, int toHeight)
        {
            var scaled = new byte[toWidth * toHeight * 4];
            for (var y = 0; y < toHeight; y++)
            {
                var y0 = y * height / toHeight;
                var y1 = Math.Max(y0 + 1, (y + 1) * height / toHeight);
                for (var x = 0; x < toWidth; x++)
                {
                    var x0 = x * width / toWidth;
                    var x1 = Math.Max(x0 + 1, (x + 1) * width / toWidth);
                    for (var channel = 0; channel < 4; channel++)
                    {
                        var sum = 0;
                        for (var row = y0; row < y1; row++)
                        {
                            for (var column = x0; column < x1; column++)
                            {
                                sum += pixels[(((row * width) + column) * 4) + channel];
                            }
                        }

                        var count = (y1 - y0) * (x1 - x0);
                        scaled[(((y * toWidth) + x) * 4) + channel] = (byte)((sum + (count / 2)) / count);
                    }
                }
            }

            return scaled;
        }

        // A piece of the picture as blue, green, red and alpha, the order BLPs are written from.
        internal static byte[] Cut(byte[] pixels, int width, int x, int y, int pieceWidth, int pieceHeight)
        {
            var piece = new byte[pieceWidth * pieceHeight * 4];
            for (var row = 0; row < pieceHeight; row++)
            {
                for (var column = 0; column < pieceWidth; column++)
                {
                    var from = ((((y + row) * width) + x + column) * 4);
                    var to = ((row * pieceWidth) + column) * 4;
                    piece[to] = pixels[from + 2];
                    piece[to + 1] = pixels[from + 1];
                    piece[to + 2] = pixels[from];
                    piece[to + 3] = pixels[from + 3];
                }
            }

            return piece;
        }

        private static void Chunk(BinaryWriter writer, string tag, Action<BinaryWriter> write)
        {
            using var data = new MemoryStream();
            using (var chunk = new BinaryWriter(data, Encoding.ASCII, true))
            {
                write(chunk);
            }

            writer.Write(Encoding.ASCII.GetBytes(tag));
            writer.Write((uint)data.Length);
            writer.Write(data.ToArray());
        }

        // A name or path in a field of a fixed size, padded with zeros.
        private static void Text(BinaryWriter writer, string text, int size)
        {
            var bytes = new byte[size];
            Encoding.ASCII.GetBytes(text, 0, Math.Min(text.Length, size - 1), bytes, 0);
            writer.Write(bytes);
        }

        private static void Box(BinaryWriter writer, float x0, float y0, float x1, float y1)
        {
            writer.Write(MathF.Sqrt((((x1 - x0) / 2) * ((x1 - x0) / 2)) + (((y1 - y0) / 2) * ((y1 - y0) / 2))));
            writer.Write(x0);
            writer.Write(y0);
            writer.Write(0f);
            writer.Write(x1);
            writer.Write(y1);
            writer.Write(0f);
        }

        // A material of one layer: the texture of its number, unshaded, at full alpha, with the fields a version 1800 layer has.
        private static void Material(BinaryWriter writer, uint texture, uint flags)
        {
            writer.Write(88u);
            writer.Write(0u);
            writer.Write(flags);
            writer.Write(Encoding.ASCII.GetBytes("LAYS"));
            writer.Write(1u);
            writer.Write(68u);
            writer.Write(0u);
            writer.Write(1u);
            writer.Write(texture);
            writer.Write(uint.MaxValue);
            writer.Write(0u);
            writer.Write(1f);
            writer.Write(1f);
            writer.Write(1f);
            writer.Write(1f);
            writer.Write(1f);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(0u);
            writer.Write(1u);
            writer.Write(texture);
            writer.Write(0u);
        }

        // A part: a quad of four vertices facing the camera, two triangles, one bone, the whole texture across it.
        private static void Geoset(BinaryWriter writer, (float X0, float X1, float Y0, float Y1) part, uint material)
        {
            var (x0, x1, y0, y1) = part;
            writer.Write(372u);
            Tagged(writer, "VRTX", 4, () =>
            {
                foreach (var (x, y) in new[] { (x0, y1), (x0, y0), (x1, y1), (x1, y0) })
                {
                    writer.Write(x);
                    writer.Write(y);
                    writer.Write(0f);
                }
            });
            Tagged(writer, "NRMS", 4, () =>
            {
                for (var i = 0; i < 4; i++)
                {
                    writer.Write(0f);
                    writer.Write(0f);
                    writer.Write(1f);
                }
            });
            Tagged(writer, "PTYP", 1, () => writer.Write(4u));
            Tagged(writer, "PCNT", 1, () => writer.Write(6u));
            Tagged(writer, "PVTX", 6, () =>
            {
                foreach (var index in new ushort[] { 0, 1, 2, 3, 2, 1 })
                {
                    writer.Write(index);
                }
            });
            Tagged(writer, "GNDX", 4, () => writer.Write(new byte[4]));
            Tagged(writer, "MTGC", 1, () => writer.Write(1u));
            Tagged(writer, "MATS", 1, () => writer.Write(0u));
            writer.Write(material);
            writer.Write(0u);
            writer.Write(0u);
            writer.Write(0u);
            Text(writer, string.Empty, MdxFile.NameLength);
            Box(writer, x0, y0, x1, y1);
            writer.Write(0u);
            Tagged(writer, "UVAS", 1, () => { });
            Tagged(writer, "UVBS", 4, () =>
            {
                foreach (var (u, v) in new[] { (0f, 0f), (0f, 1f), (1f, 0f), (1f, 1f) })
                {
                    writer.Write(u);
                    writer.Write(v);
                }
            });
        }

        private static void Tagged(BinaryWriter writer, string tag, uint count, Action write)
        {
            writer.Write(Encoding.ASCII.GetBytes(tag));
            writer.Write(count);
            write();
        }
    }
}
