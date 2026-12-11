namespace Moonwell
{
    /// <summary>
    /// A change to the ground's cliffs, listed in the map class's <c>Cliffs</c>: the build applies it to the corners of
    /// <c>war3map.w3e</c> and writes the map's ground and pathing files, so the map needs no World Editor session for it.
    /// The changes apply in list order. A corner is one of the ground's points 128 apart, the first at the ground's left and
    /// bottom edge; a change takes the corners on or inside its rectangle.
    /// </summary>
    public sealed class Cliff
    {
        private Cliff(float left, float bottom, float right, float top, int level, int tile, bool? ramp)
        {
            Left = left;
            Bottom = bottom;
            Right = right;
            Top = top;
            Level = level;
            Tile = tile;
            Ramp = ramp;
        }

        /// <summary>The rectangle's left edge, in world coordinates.</summary>
        public float Left { get; }

        /// <summary>The rectangle's bottom edge.</summary>
        public float Bottom { get; }

        /// <summary>The rectangle's right edge.</summary>
        public float Right { get; }

        /// <summary>The rectangle's top edge.</summary>
        public float Top { get; }

        /// <summary>The cliff level the corners are given, 0 to 15; -1 leaves their levels.</summary>
        public int Level { get; }

        /// <summary>The cliff tile (a <c>Tile</c> constant such as <c>Tile.LordaeronSummerGrassCliff</c>) whose cliff type the corners get; 0 leaves theirs.</summary>
        public int Tile { get; }

        /// <summary>Whether the corners are ramp corners; null leaves them.</summary>
        public bool? Ramp { get; }

        /// <summary>
        /// Gives the corners in a rectangle a cliff level (<c>Terrain.CliffLevel</c> reads it: level 2 is the ground at height 0
        /// and each level is 128 above the one below), and a cliff type when a <paramref name="tile"/> is given. A tile whose
        /// corners are on more than one level, with no ramp corner, is a cliff: the build blocks walking and building on its
        /// cells in <c>war3map.wpm</c>, and unblocks the cells of a tile the change made level (not checked in the game). The
        /// build refuses a level outside 0 to 15 and a tile that is no cliff tile.
        /// </summary>
        /// <param name="left">The rectangle's left edge.</param>
        /// <param name="bottom">The rectangle's bottom edge.</param>
        /// <param name="right">The rectangle's right edge.</param>
        /// <param name="top">The rectangle's top edge.</param>
        /// <param name="level">The cliff level.</param>
        /// <param name="tile">A cliff <c>Tile</c> constant, or 0 to keep each corner's cliff type.</param>
        public static Cliff AtLevel(float left, float bottom, float right, float top, int level, int tile = 0)
        {
            return new Cliff(left, bottom, right, top, level, tile, null);
        }

        /// <summary>
        /// Makes the corners in a rectangle ramp corners (or takes the mark off them, with <paramref name="ramp"/> false). A
        /// ramp corner lets units walk the slope between two cliff levels: a tile with a ramp corner is no cliff, and the build
        /// leaves its cells open in <c>war3map.wpm</c>.
        /// </summary>
        /// <param name="left">The rectangle's left edge.</param>
        /// <param name="bottom">The rectangle's bottom edge.</param>
        /// <param name="right">The rectangle's right edge.</param>
        /// <param name="top">The rectangle's top edge.</param>
        /// <param name="ramp">True to mark the corners as ramp, false to clear the mark.</param>
        public static Cliff OnRamp(float left, float bottom, float right, float top, bool ramp = true)
        {
            return new Cliff(left, bottom, right, top, -1, 0, ramp);
        }
    }
}
