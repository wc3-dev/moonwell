using System.Globalization;
using System.Text.RegularExpressions;
using War3Net.Build.Widget;
using War3Net.Common.Extensions;

namespace Moonwell.BuildTime
{
    // The cells the game's trees take: a placed tree takes the cells of the pathing texture its row names (4x4Default is 4 by 4 cells,
    // each 32), centred on the place the game makes it at, and the cells it takes cannot be walked or built on. The table is the game's own rows,
    // embedded (tree-footprints.txt).
    internal static class TreeFootprints
    {
        private const byte NoWalk = 0x02;

        private const byte NoBuild = 0x08;

        private static Dictionary<int, (int Width, int Height)>? sizes;

        // The pathing flags of a grid with the cells of the placed trees closed to walking and building.
        public static byte[] Closed(PathingGrid grid, IEnumerable<DoodadData> doodads)
        {
            var table = sizes ??= Read();
            var flags = (byte[])grid.Flags.Clone();
            foreach (var doodad in doodads)
            {
                if (!table.TryGetValue(doodad.TypeId, out var size))
                {
                    continue;
                }

                // The texture's width lies along x, and its height along y, but at a facing of exactly 0 or 180 degrees they swap.
                var facing = doodad.Rotation * 180f / MathF.PI;
                var (columns, rows) = facing == 0f || facing == 180f ? (size.Height, size.Width) : (size.Width, size.Height);
                var first = (int)MathF.Round((Placed(doodad.Position.X, columns) - (columns * PathingGrid.CellSize / 2f) - grid.Left) / PathingGrid.CellSize);
                var bottom = (int)MathF.Round((Placed(doodad.Position.Y, rows) - (rows * PathingGrid.CellSize / 2f) - grid.Bottom) / PathingGrid.CellSize);
                for (var row = Math.Max(0, bottom); row < Math.Min(grid.Rows, bottom + rows); row++)
                {
                    for (var column = Math.Max(0, first); column < Math.Min(grid.Columns, first + columns); column++)
                    {
                        flags[(row * grid.Columns) + column] |= NoWalk | NoBuild;
                    }
                }
            }

            return flags;
        }

        // Where CreateDestructable puts a destructable asked for at a place, along one axis: on the grid of 64 toward 0, and 32 further
        // from 0 when half the texture's cells that way is odd (a 4 by 4 tree at 100.6 stands at 64, a 2 by 2 one at 96, and one at
        // -10 at -32), as the game does for the placed ones its map script makes.
        private static float Placed(float place, int cells)
        {
            var onGrid = 64f * MathF.Truncate(place / 64f);
            return (cells / 2) % 2 == 1 ? onGrid + (place < 0f ? -32f : 32f) : onGrid;
        }

        private static Dictionary<int, (int Width, int Height)> Read()
        {
            var assembly = typeof(TreeFootprints).Assembly;
            using var stream = assembly.GetManifestResourceStream("Moonwell.BuildTime.tree-footprints.txt")
                ?? throw new InvalidOperationException("tree-footprints.txt is not embedded in " + assembly.GetName().Name);
            using var reader = new StreamReader(stream);
            var table = new Dictionary<int, (int, int)>();
            while (reader.ReadLine() is { } line)
            {
                var parts = line.Split('\t');
                var size = Regex.Match(parts.Length == 2 ? parts[1] : string.Empty, @"^(\d+)x(\d+)");
                if (line.Length > 0 && line[0] != '#' && parts[0].Length == 4 && size.Success)
                {
                    table[parts[0].FromRawcode()] = (int.Parse(size.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(size.Groups[2].Value, CultureInfo.InvariantCulture));
                }
            }

            return table;
        }
    }
}
