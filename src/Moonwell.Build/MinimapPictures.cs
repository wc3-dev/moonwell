using StbImageSharp;

namespace Moonwell.Build
{
    /// <summary>The map class's minimap picture: a PNG or JPG written over the minimap World Editor saved, <c>war3mapMap.blp</c>.</summary>
    /// <remarks>
    /// Seen in the game (3.0.1, classic; game facts): the game draws the whole picture over the square minimap, and the
    /// playable area in the middle of it, its longer side across the whole square. So the picture, one of the playable area,
    /// goes into that part, and the rest is black.
    /// </remarks>
    public static class MinimapPictures
    {
        /// <summary>The minimap's picture in the map, which the game reads by its name.</summary>
        public const string MapPath = "war3mapMap.blp";

        /// <summary>The pixels on each side of the minimap's picture, as World Editor saves it.</summary>
        public const int Side = 256;

        // How far the picture's shape may be from the playable area's before the build notes that it is stretched.
        private const double Slack = 0.02;

        /// <summary>The path in the assets of the map class's minimap picture, as the asset list names it; null when it sets none.</summary>
        internal static string? PictureName(string? setting)
        {
            return string.IsNullOrWhiteSpace(setting) ? null : setting.Trim().Replace('/', '\\').TrimStart('\\');
        }

        /// <summary>The part of the minimap's picture the game draws the playable area in, for an area of this many tiles.</summary>
        internal static (int X, int Y, int Width, int Height) AreaPart(int tilesAcross, int tilesUp)
        {
            var longer = Math.Max(tilesAcross, tilesUp);
            var width = Math.Max(1, (int)Math.Round((double)Side * tilesAcross / longer));
            var height = Math.Max(1, (int)Math.Round((double)Side * tilesUp / longer));
            return ((Side - width) / 2, (Side - height) / 2, width, height);
        }

        /// <summary>
        /// Writes the picture, scaled to the playable area's part of the minimap, as the staged map's <c>war3mapMap.blp</c>. Each mistake is kept, so
        /// the build names them with the rest: a file in the assets at the same path, and a picture that is not there or not read.
        /// Nothing goes in the import list: the file is one of the map's own.
        /// </summary>
        /// <param name="project">The map project, its staged folder made.</param>
        /// <param name="setting">The map class's minimap picture.</param>
        /// <param name="playable">The playable area's size in tiles, as the map info holds it.</param>
        /// <param name="assets">The assets' files, as the asset list names them.</param>
        /// <param name="mistakes">Where mistakes are kept.</param>
        /// <param name="log">The build log; a picture stretched to the area's shape is noted.</param>
        internal static void Write(MapProject project, string setting, (int Across, int Up) playable, IReadOnlyList<string> assets, DataMistakes mistakes, TextWriter log)
        {
            var found = mistakes.Count;
            foreach (var file in assets)
            {
                if (string.Equals(Images.PackedName(file), MapPath, StringComparison.OrdinalIgnoreCase))
                {
                    mistakes.Of($@"assets\{file}").Add(0, $@"assets\{file} is where the build puts the map class's MinimapPicture; rename or remove it, or leave MinimapPicture out");
                }
            }

            var name = PictureName(setting)!;
            var shown = $@"assets\{name}";
            var path = Path.Combine(project.AssetsFolder, name);
            if (!File.Exists(path))
            {
                mistakes.Of(shown).Add(0, $"the map class's MinimapPicture names {shown}, which is not there; put the picture there or fix its path");
                return;
            }

            if (Path.GetExtension(path).ToLowerInvariant() is not (".png" or ".jpg" or ".jpeg"))
            {
                mistakes.Of(shown).Add(0, $"{shown} is no PNG or JPG; the minimap's picture is one of the two");
                return;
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
                return;
            }

            if (mistakes.Count > found)
            {
                return;
            }

            var (across, up) = playable;
            if (Math.Abs(((double)image.Width * up / ((double)image.Height * across)) - 1) > Slack)
            {
                log.WriteLine($"note: {shown} is {image.Width}x{image.Height} and the playable area {across} by {up} tiles; the minimap's picture is stretched over the area, so give it the area's shape");
            }

            var part = AreaPart(across, up);
            var scaled = LoadingScreens.Scale(image.Data, image.Width, image.Height, part.Width, part.Height);
            var pixels = LoadingScreens.Cut(scaled, part.Width, 0, 0, part.Width, part.Height);

            // Black and opaque around the area's part.
            var whole = new byte[Side * Side * 4];
            for (var i = 3; i < whole.Length; i += 4)
            {
                whole[i] = 255;
            }

            for (var row = 0; row < part.Height; row++)
            {
                pixels.AsSpan(row * part.Width * 4, part.Width * 4).CopyTo(whole.AsSpan((((part.Y + row) * Side) + part.X) * 4));
            }

            Images.Write(Path.Combine(project.StagedFolder, MapPath), Side, Side, whole);
        }
    }
}
