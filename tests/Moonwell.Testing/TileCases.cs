namespace Moonwell.Testing
{
    /// <summary>Cases that check the core's ground tiles: reading, painting with a shape and an area, and the whole-map retile.</summary>
    public static class TileCases
    {
        private const int Grass = 1281847923;

        private const int Rock = 1282568043;

        private const int Snow = 1466132079;

        /// <summary>A corner reads the tile it was made with, then the tile painted; the nearest corner is the one painted, and half way rounds up.</summary>
        public static void ReadAndPaint(FakeWorld world)
        {
            Expect.Equal(world.GroundTile, GroundTiles.At(0f, 0f), "the map's own tile");
            GroundTiles.Paint(130f, 0f, Grass, 3);
            Expect.Equal(Grass, GroundTiles.At(128f, 0f), "painted at the corner nearest");
            Expect.Equal(Grass, GroundTiles.At(140f, 20f), "read at the corner nearest");
            Expect.Equal(3, GroundTiles.VariationAt(128f, 0f), "its variation");
            Expect.Equal(world.GroundTile, GroundTiles.At(0f, 0f), "the next corner is not painted");
            Expect.Equal(1, world.TilePaints.Count, "one call of the game");
            Expect.Equal(1, world.TilePaints[0].Area, "one corner unless asked");
        }

        /// <summary>The shape and the area reach the game as asked: a square of area 2 paints 9 corners, a circle 5, and area 3 a circle of 13.</summary>
        public static void ShapeAndArea(FakeWorld world)
        {
            GroundTiles.Paint(0f, 0f, Rock, area: 2, shape: TileShape.Square);
            Expect.Equal(1, world.TilePaints[0].Shape, "a square is the game's shape 1");
            Expect.Equal(Rock, GroundTiles.At(128f, 128f), "a square reaches the diagonal");
            Expect.Equal(-1, world.TilePaints[0].Variation, "any variation");

            GroundTiles.Paint(1280f, 0f, Rock, area: 2, shape: TileShape.Circle);
            Expect.Equal(0, world.TilePaints[1].Shape, "a circle is the game's shape 0");
            Expect.Equal(Rock, GroundTiles.At(1280f + 128f, 0f), "a circle reaches the next corner");
            Expect.Equal(world.GroundTile, GroundTiles.At(1280f + 128f, 128f), "but not the diagonal");

            var before = world.TilePaints.Count;
            GroundTiles.Paint(2560f, 0f, Rock, area: 3, shape: TileShape.Circle);
            var painted = 0;
            for (var i = -3; i <= 3; i++)
            {
                for (var j = -3; j <= 3; j++)
                {
                    if (GroundTiles.At(2560f + i * 128f, j * 128f) == Rock)
                    {
                        painted++;
                    }
                }
            }

            Expect.Equal(13, painted, "area 3 of a circle");
            Expect.Equal(before + 1, world.TilePaints.Count, "one call");
        }
    }
}
