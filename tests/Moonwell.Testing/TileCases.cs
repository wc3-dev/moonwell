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

        /// <summary>A whole-map retile paints only the corners of the old tile, in steps of the corners asked, never all at once, and tells the map when it is done.</summary>
        public static void RetileInSteps(FakeWorld world)
        {
            world.SetStartTile(0f, 0f, Rock);
            world.SetStartTile(128f, 256f, Rock);
            world.SetStartTile(-4096f, -4096f, Rock);
            var finished = 0;
            var retile = GroundTiles.Replace(Rock, Snow, Game.Instance, cornersPerStep: 1000, done: () => finished++);
            Expect.Equal(65 * 65, retile.Corners, "a corner every 128 over the world's bounds, both edges");
            Expect.Equal(0, world.TileReads, "nothing is read in the call itself");
            world.Advance(0.04f);
            Expect.Equal(1000, retile.Examined, "one step looks at the corners asked");
            Expect.Equal(1000, world.TileReads, "one read for each");
            Expect.Equal(1, retile.Painted, "the corner of the first row, which is the old tile");
            Expect.Equal(Snow, GroundTiles.At(-4096f, -4096f), "painted");
            Expect.Equal(Rock, GroundTiles.At(0f, 0f), "the rest not yet");
            Expect.Equal(0, finished, "not done");
            for (var i = 0; i < 6; i++)
            {
                world.Advance(0.0313f);
            }

            Expect.True(retile.IsDone, "done after the last step");
            Expect.Equal(3, retile.Painted, "three corners of the old tile");
            Expect.Equal(3, world.TilePaints.Count, "one paint for each corner of the old tile");
            Expect.Equal(Snow, GroundTiles.At(0f, 0f), "the middle corner painted");
            Expect.Equal(Snow, GroundTiles.At(128f, 256f), "the other");
            Expect.Equal(world.GroundTile, GroundTiles.At(256f, 0f), "a corner of another tile left");
            Expect.Equal(1, finished, "done called once");
            var reads = world.TileReads;
            world.Advance(1f);
            Expect.Equal(reads, world.TileReads, "no more reads once done");
            Expect.Equal(1, finished, "still once");
        }

        /// <summary>A retile of a rect looks only at the corners inside it, and ending its scope stops it where it is.</summary>
        public static void RetileRectAndEnd(FakeWorld world)
        {
            world.GroundTile = Rock;
            var small = GroundTiles.Replace(Rock, Grass, 0f, 0f, 256f, 128f, Game.Instance, variation: 2);
            Expect.Equal(6, small.Corners, "3 by 2 corners");
            world.Advance(0.04f);
            Expect.True(small.IsDone, "one step is enough");
            Expect.Equal(6, small.Painted, "all six held the old tile");
            Expect.Equal(Grass, GroundTiles.At(256f, 128f), "the far corner");
            Expect.Equal(Rock, GroundTiles.At(384f, 128f), "outside the rect");
            Expect.Equal(2, world.TilePaints[0].Variation, "the variation given");

            var scope = new TestScope("scope", new System.Collections.Generic.List<string>());
            var whole = GroundTiles.Replace(Rock, Snow, scope, cornersPerStep: 500);
            world.Advance(0.04f);
            Expect.Equal(500, whole.Examined, "a step");
            scope.End();
            world.Advance(1f);
            Expect.Equal(500, whole.Examined, "stopped with its scope");
            Expect.True(!whole.IsDone, "not done");

            var nothing = GroundTiles.Replace(Rock, Rock, Game.Instance);
            Expect.True(nothing.IsDone, "the same tile asks nothing of the game");
            var reads = world.TileReads;
            world.Advance(1f);
            Expect.Equal(reads, world.TileReads, "no reads");
        }
    }
}
