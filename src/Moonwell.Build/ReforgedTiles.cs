using System.Buffers.Binary;
using Moonwell.MapFiles;
using War3Net.Build.Info;

namespace Moonwell.Build
{
    /// <summary>
    /// The ground tiles the game starts no map with in classic graphics: the 46 with version 2 in its Terrain.slk, all but the Misc
    /// Alpha Tile (Lordaeron Capital, Lordaeron Capital Ruins, Undercity, Cityscape Ruins and two of Misc; seen in the game, 12-15). A
    /// map whose tile list holds one opens in classic graphics, then runs none of its script, with no message from the game.
    /// </summary>
    public static class ReforgedTiles
    {
        private const string Resource = "Moonwell.Build.Data.ReforgedTiles.txt";

        private static readonly Lazy<IReadOnlyDictionary<string, string>> Names = new Lazy<IReadOnlyDictionary<string, string>>(Read);

        /// <summary>The <c>Tile</c> constant of a tile that needs Reforged graphics, by its id as war3map.w3e writes it (<c>eCt4</c>).</summary>
        /// <param name="id">The tile's four-letter id.</param>
        /// <param name="name">The constant, when the tile needs Reforged graphics.</param>
        /// <returns>Whether the tile needs Reforged graphics.</returns>
        public static bool TryNameOf(string id, out string name)
        {
            return Names.Value.TryGetValue(id, out name!);
        }

        /// <summary>
        /// Stops the build at a tile list that holds a tile needing Reforged graphics when the map supports classic graphics.
        /// A map that supports only Reforged (and Definitive Edition) graphics passes.
        /// </summary>
        /// <param name="map">The opened map, its tile list with the declared tiles added.</param>
        /// <param name="settings">The map class's settings; its <c>Tiles</c> are the ones named as written in code.</param>
        /// <param name="mapName">The map folder's name, for the message.</param>
        /// <exception cref="BuildException">A listed tile needs Reforged graphics and the map supports classic graphics.</exception>
        public static void Check(War3Net.Build.Map map, MapSettings settings, string mapName = "map")
        {
            if (map.Environment is not { } ground || map.Info is not { } info || !info.SupportedModes.HasFlag(SupportedModes.SD))
            {
                return;
            }

            // A Tile constant is the id as the game's scripts read it, its first letter highest; the w3e's lowest.
            var declared = (settings.Tiles ?? new List<int>()).Select(id => BinaryPrimitives.ReverseEndianness(id)).ToHashSet();
            var written = new List<string>();
            var listed = new List<string>();
            foreach (var type in ground.TerrainTypes)
            {
                var id = Rawcodes.TextOf((int)type);
                if (!TryNameOf(id, out var name))
                {
                    continue;
                }

                if (declared.Contains((int)type))
                {
                    written.Add("Tile." + name);
                }
                else
                {
                    listed.Add($"{id} (Tile.{name})");
                }
            }

            if (written.Count + listed.Count == 0)
            {
                return;
            }

            var where = new List<string>();
            if (written.Count > 0)
            {
                where.Add($"{string.Join(", ", written)} in {settings.TypeName}.Tiles");
            }

            if (listed.Count > 0)
            {
                where.Add($@"{string.Join(", ", listed)} in {mapName}\war3map.w3e");
            }

            throw new BuildException(
                $"{settings.TypeName}.Tiles: the map's tile list holds {(written.Count + listed.Count == 1 ? "a tile" : "tiles")} that "
                + $"need{(written.Count + listed.Count == 1 ? "s" : string.Empty)} Reforged graphics ({string.Join("; ", where)}), and the map supports classic graphics: "
                + "the game opens it in classic graphics and runs none of its script, with no message; use tiles of the other tilesets, "
                + "or set SupportedGraphics = GraphicsModes.Reforged in the map class (in World Editor, turn off SD in Supported Modes)");
        }

        private static IReadOnlyDictionary<string, string> Read()
        {
            using var stream = typeof(ReforgedTiles).Assembly.GetManifestResourceStream(Resource)
                ?? throw new InvalidOperationException("the build has no " + Resource);
            using var reader = new StreamReader(stream);
            var names = new Dictionary<string, string>(StringComparer.Ordinal);
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Length > 0 && line[0] != '#')
                {
                    var parts = line.Split(' ');
                    names[parts[0]] = parts[1];
                }
            }

            return names;
        }
    }
}
