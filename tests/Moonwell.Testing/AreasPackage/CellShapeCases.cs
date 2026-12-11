using System;
using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for AreaShape.Cells: a set of whole 32 by 32 cells, given to the game as one region of rects.</summary>
    public static class CellShapeCases
    {
        /// <summary>Points in four places: two rows of the same three cells, one cell alone, and one below and left of 0.</summary>
        private static List<Vector2> Points()
        {
            return new List<Vector2>
            {
                new Vector2(70f, 40f), new Vector2(10f, 10f), new Vector2(40f, 10f), new Vector2(70f, 10f),
                new Vector2(10f, 40f), new Vector2(40f, 40f), new Vector2(210f, 215f), new Vector2(-10f, -10f),
                new Vector2(12f, 12f),
            };
        }

        /// <summary>The cells are the ones holding the points, the bounds are those cells' edges, and Contains is whole cells with the upper right edge outside.</summary>
        public static void Contents(FakeWorld world)
        {
            var shape = AreaShape.Cells(Points());
            Expect.True(shape.Bounds == Bounds.FromCorners(new Vector2(-32f, -32f), new Vector2(224f, 224f)), "the bounds are the cells' edges");
            Expect.True(shape.Contains(31.9f, 63.9f) && shape.Contains(0f, 0f) && shape.Contains(-0.5f, -0.5f) && shape.Contains(new Vector2(200f, 192f)), "points inside cells");
            Expect.True(!shape.Contains(96f, 10f) && !shape.Contains(10f, 64f) && !shape.Contains(100f, 100f) && !shape.Contains(32f, -1f), "points in other cells, an upper right edge among them");
            Expect.True(!shape.Contains(-40f, -40f), "a cell next to a held one");
        }

        /// <summary>The game is given the row runs and the equal runs on rows next to each other as one rect, from the middle of the first cell to the middle of the last, rows from the bottom.</summary>
        public static void GivenAsRects(FakeWorld world)
        {
            var shape = AreaShape.Cells(Points());
            var rects = shape.Rects;
            var expected = new[] { -16f, -16f, -16f, -16f, 16f, 16f, 80f, 48f, 208f, 208f, 208f, 208f };
            Expect.Equal(expected.Length, rects.Length, "three rects");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Near(expected[i], rects[i], "rect number " + i);
            }

            var fake = new FakeAreaWorld();
            AreaSystem.Install(fake, new string[0], new float[0]);
            Game.Instance.Add(new LogArea(shape));
            world.Advance(0f);
            Expect.Equal(1, fake.Regions.Count, "one region");
            Expect.Equal(expected.Length, fake.Regions[0].Rects.Count, "the region holds the three rects");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Near(expected[i], fake.Regions[0].Rects[i], "region rect number " + i);
            }

            Expect.Equal(0, fake.Regions[0].Cells.Count, "and no single cells");
        }

        /// <summary>A gap in a run, or a gap between rows, makes a new rect, and the same run on the next row joins its rect; a shape of one point is one cell.</summary>
        public static void Runs(FakeWorld world)
        {
            var gap = AreaShape.Cells(new[] { new Vector2(10f, 10f), new Vector2(74f, 10f), new Vector2(10f, 42f), new Vector2(74f, 106f) });
            Expect.Equal(12, gap.Rects.Length, "three rects: the first column on two rows is one, and a gap in a row or a row skipped starts another");
            var one = AreaShape.Cells(new[] { new Vector2(33f, 65f) });
            Expect.Near(48f, one.Rects[0], "x");
            Expect.Near(80f, one.Rects[1], "y");
            Expect.Equal(4, one.Rects.Length, "one rect");
            Expect.True(one.Bounds == Bounds.FromCorners(new Vector2(32f, 64f), new Vector2(64f, 96f)), "the cell's edges");
        }

        /// <summary>No point, a null set and a point outside the world throw ArgumentException.</summary>
        public static void Refused(FakeWorld world)
        {
            Expect.Throws<ArgumentException>(() => AreaShape.Cells(new List<Vector2>()), "no point");
            Expect.Throws<ArgumentException>(() => AreaShape.Cells(null!), "null");
            Expect.Throws<ArgumentException>(() => AreaShape.Cells(new[] { new Vector2(200000f, 0f) }), "a point far outside the world");
        }
    }
}
