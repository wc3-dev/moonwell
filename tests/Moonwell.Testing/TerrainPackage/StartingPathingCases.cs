using System;
using System.Text;

namespace Moonwell.Testing
{
    /// <summary>Cases for Terrain.StartingPathing, the map's pathing file kept by the build, on a grid of 3 by 3 corners (8 by 8 cells of 32).</summary>
    public static class StartingPathingCases
    {
        private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/";

        /// <summary>The four bits of a cell: a number that varies from cell to cell.</summary>
        private static int Bits(int cell)
        {
            return (cell * 7 + 3) % 16;
        }

        /// <summary>The text the build writes for the cells: three to two characters, the low six bits first.</summary>
        private static string Text(int count)
        {
            var text = new StringBuilder();
            for (var first = 0; first < count; first += 3)
            {
                var value = 0;
                for (var at = 0; at < 3 && first + at < count; at++)
                {
                    value |= Bits(first + at) << (at * 4);
                }

                text.Append(Alphabet[value & 63]);
                text.Append(Alphabet[value >> 6]);
            }

            return text.ToString();
        }

        /// <summary>Installs a grid of 3 by 3 corners from (-128, -128), and the starting pathing over it.</summary>
        private static void Installed(FakeTerrainWorld fake)
        {
            var corners = new StringBuilder();
            for (var k = 0; k < 9; k++)
            {
                corners.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(fake, 3, 3, -128f, -128f, corners.ToString());
            Terrain.InstallStartingPathing(8, 8, Text(64));
        }

        /// <summary>Every cell reads its four bits, from the middle and from near its edges, and what the game says does not change them.</summary>
        public static void EveryCell(FakeWorld world)
        {
            var fake = new FakeTerrainWorld();
            fake.Block(-112f, -112f, FakeTerrainWorld.NoWalk);
            Installed(fake);
            var start = fake.PathCalls;
            for (var row = 0; row < 8; row++)
            {
                for (var column = 0; column < 8; column++)
                {
                    var bits = Bits(row * 8 + column);
                    foreach (var inside in new[] { 1f, 16f, 31f })
                    {
                        var x = -128f + column * 32f + inside;
                        var y = -128f + row * 32f + inside;
                        Expect.True(Terrain.StartingPathing.IsWalkable(x, y) == ((bits & 1) != 0), "walkable at cell " + column + ", " + row);
                        Expect.True(Terrain.StartingPathing.IsFlyable(x, y) == ((bits & 2) != 0), "flyable at cell " + column + ", " + row);
                        Expect.True(Terrain.StartingPathing.IsBuildable(new Vector2(x, y)) == ((bits & 4) != 0), "buildable at cell " + column + ", " + row);
                        Expect.True(Terrain.StartingPathing.IsWater(new Vector2(x, y)) == ((bits & 8) != 0), "water at cell " + column + ", " + row);
                    }
                }
            }

            Expect.Equal(start, fake.PathCalls, "the kept pathing asks the game for nothing");
            Expect.True(!Terrain.IsWalkable(-112f, -112f), "the game's own read is the game's, whatever the file kept");
        }

        /// <summary>A point outside the grid reads the edge's cell, and a number that is no number reads the first.</summary>
        public static void Outside(FakeWorld world)
        {
            Installed(new FakeTerrainWorld());
            var last = Bits(63);
            Expect.True(Terrain.StartingPathing.IsFlyable(5000f, 5000f) == ((last & 2) != 0), "past the top right");
            Expect.True(Terrain.StartingPathing.IsBuildable(-9000f, -9000f) == ((Bits(0) & 4) != 0), "past the bottom left");
            Expect.True(Terrain.StartingPathing.IsWater(float.NaN, float.NaN) == ((Bits(0) & 8) != 0), "not a number");
        }

        /// <summary>A map that keeps no pathing fails every read, and a text of the wrong length is refused and keeps what was there; installing the terrain again forgets it.</summary>
        public static void NotKept(FakeWorld world)
        {
            var corners = new StringBuilder();
            for (var k = 0; k < 9; k++)
            {
                corners.Append(GridText.Corner(0f, 2));
            }

            Terrain.Install(new FakeTerrainWorld(), 3, 3, -128f, -128f, corners.ToString());
            Expect.Throws<InvalidOperationException>(() => Terrain.StartingPathing.IsWalkable(0f, 0f), "no pathing kept");
            Expect.Throws<ArgumentException>(() => Terrain.InstallStartingPathing(8, 8, "AAAA"), "a text too short");
            Terrain.InstallStartingPathing(8, 8, Text(64));
            Expect.True(Terrain.StartingPathing.IsWalkable(-120f, -120f) == ((Bits(0) & 1) != 0), "kept");
            Terrain.Install(new FakeTerrainWorld(), 3, 3, -128f, -128f, corners.ToString());
            Expect.Throws<InvalidOperationException>(() => Terrain.StartingPathing.IsFlyable(0f, 0f), "forgotten by an install");
        }
    }
}
