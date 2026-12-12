namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>The tile at the corner nearest a point, its four-letter id as a number (GetTerrainType).</summary>
        int TileAt(float x, float y);

        /// <summary>The variation of the tile at the corner nearest a point (GetTerrainVariance).</summary>
        int TileVariationAt(float x, float y);

        /// <summary>Paints tile corners around the corner nearest a point (SetTerrainType): area 1 the one corner, area n those within n - 1 corners of it; shape 0 a circle, 1 a square. A variation of -1 is any.</summary>
        void PaintTiles(float x, float y, int tile, int variation, int area, int shape);
    }
}
