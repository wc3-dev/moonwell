namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>GetTerrainType.</summary>
        public int TileAt(float x, float y) => Natives.GetTerrainType(x, y);

        /// <summary>GetTerrainVariance.</summary>
        public int TileVariationAt(float x, float y) => Natives.GetTerrainVariance(x, y);

        /// <summary>SetTerrainType, with the shape asked for.</summary>
        public void PaintTiles(float x, float y, int tile, int variation, int area, int shape) => Natives.SetTerrainType(x, y, tile, variation, area, shape);
    }
}
