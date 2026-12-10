using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>One paint call the runtime made on the fake world's tiles.</summary>
    public sealed class FakeTilePaint
    {
        /// <summary>The point, the tile, the variation, the area and the shape, as asked.</summary>
        public float X, Y;
        public int Tile, Variation, Area, Shape;
    }

    /// <summary>The fake world's ground tiles: a corner every 128 from the world's lower-left, each with a tile and a variation, as the game keeps them.</summary>
    public sealed partial class FakeWorld
    {
        private const float TileCorner = 128f;

        private readonly Dictionary<long, int> tiles = new Dictionary<long, int>();

        private readonly Dictionary<long, int> tileVariations = new Dictionary<long, int>();

        /// <summary>The tile every corner holds until painted: Lordaeron Summer's dirt.</summary>
        public int GroundTile = 1281651316;

        /// <summary>Every paint call, in order; a case counts them to see what a change asked of the game.</summary>
        public List<FakeTilePaint> TilePaints = new List<FakeTilePaint>();

        /// <summary>How many tile reads the runtime asked for.</summary>
        public int TileReads;

        /// <summary>Sets one corner's tile as the map was made with it, which is not a paint call.</summary>
        public void SetStartTile(float x, float y, int tile)
        {
            tiles[CornerKey(x, y)] = tile;
        }

        /// <summary>The tile at the corner nearest a point.</summary>
        public int TileAt(float x, float y)
        {
            TileReads++;
            return tiles.TryGetValue(CornerKey(x, y), out var tile) ? tile : GroundTile;
        }

        /// <summary>The variation at the corner nearest a point; 0 until painted.</summary>
        public int TileVariationAt(float x, float y)
        {
            return tileVariations.TryGetValue(CornerKey(x, y), out var variation) ? variation : 0;
        }

        /// <summary>Paints as the game does: area 1 the one corner, area n those within n - 1 corners (a circle for shape 0, a square otherwise); area 0 paints nothing.</summary>
        public void PaintTiles(float x, float y, int tile, int variation, int area, int shape)
        {
            TilePaints.Add(new FakeTilePaint { X = x, Y = y, Tile = tile, Variation = variation, Area = area, Shape = shape });
            var column = CornerColumn(x);
            var row = CornerColumn(y);
            var reach = area - 1;
            for (var i = -reach; i <= reach; i++)
            {
                for (var j = -reach; j <= reach; j++)
                {
                    if (shape == 0 && i * i + j * j > reach * reach)
                    {
                        continue;
                    }

                    var key = Key(column + i, row + j);
                    tiles[key] = tile;
                    tileVariations[key] = variation < 0 ? 0 : variation;
                }
            }
        }

        private static int CornerColumn(float value)
        {
            return (int)MathF.Floor((value + 4096f) / TileCorner + 0.5f);
        }

        private static long CornerKey(float x, float y)
        {
            return Key(CornerColumn(x), CornerColumn(y));
        }

        private static long Key(int column, int row)
        {
            return ((long)column << 32) ^ (uint)row;
        }
    }
}
