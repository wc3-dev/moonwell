namespace Moonwell
{
    /// <summary>
    /// The ground's tiles as the game keeps them, one for each 128 corner, read and painted straight, with no scope to hold
    /// them: a tile painted here stays until painted over, and is not made again after a saved game loads (the game keeps
    /// what it has, and a load shows the map's own). The tile is a four-letter id as a number, as <c>Tile</c> of the terrain
    /// package gives them. The game draws only the tiles in the map's own list, which the map class's <c>Tiles</c> adds
    /// to. For a change that ends, or one that is looked after at a load, use <c>Terrain.SetTile</c> of the terrain package.
    /// </summary>
    public static class GroundTiles
    {
        /// <summary>The tile at the corner nearest a point, as a number. Near blight it can be another than the one painted.</summary>
        [LocalSafe]
        public static int At(float x, float y)
        {
            return Runtime.World.TileAt(x, y);
        }

        /// <summary>The variation of the tile at the corner nearest a point.</summary>
        [LocalSafe]
        public static int VariationAt(float x, float y)
        {
            return Runtime.World.TileVariationAt(x, y);
        }

        /// <summary>
        /// Paints tiles around the corner nearest a point. Area 1, which is the default, paints that one corner, and area n
        /// the corners within n - 1 corners of it: a circle or a square as shape says (seen: area 0 paints nothing). A
        /// variation of -1 lets the game pick one. The same call on every machine, as the ground is shared.
        /// </summary>
        public static void Paint(float x, float y, int tile, int variation = -1, int area = 1, TileShape shape = TileShape.Square)
        {
            Dev.Check(area >= 1, "GroundTiles.Paint: an area of 1 or more");
            Runtime.World.PaintTiles(x, y, tile, variation, area, (int)shape);
        }
    }
}
