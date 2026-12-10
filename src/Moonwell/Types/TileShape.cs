namespace Moonwell
{
    /// <summary>The shape the game paints tiles in around a point, for <c>GroundTiles.Paint</c>: the value is the game's own shape argument of SetTerrainType.</summary>
    public enum TileShape
    {
        /// <summary>A circle: area 2 paints 5 corners and area 3 paints 13 (seen).</summary>
        Circle = 0,

        /// <summary>A square: area 2 paints 9 corners and area 3 paints 25 (seen).</summary>
        Square = 1,
    }
}
