using War3Net.Build.Environment;

namespace Moonwell.Build
{
    /// <summary>
    /// The game's cliff tiles as the map class names them (<c>Tile.LordaeronSummerGrassCliff</c>, <c>cLc1</c>: the id the game's scripts
    /// and tables give the cliff's ground tile) and the cliff types war3map.w3e lists them by (<c>CLgr</c>, the id World Editor's
    /// palette and the game's CliffTypes table use, which War3Net reads as a <see cref="CliffType"/>). The two ids share the tileset's
    /// letter and are otherwise unlike, so each pair is listed.
    /// </summary>
    public static class CliffTiles
    {
        // The game's id, then the cliff type's.
        private static readonly (string Tile, CliffType Type)[] Pairs =
        {
            ("cAc2", CliffType.A_Dirt), ("cAc1", CliffType.A_Grass),
            ("cBc2", CliffType.B_Desert), ("cBc1", CliffType.B_Grass),
            ("cKc1", CliffType.K_Dirt), ("cKc2", CliffType.K_DarkTiles),
            ("cYc2", CliffType.Y_Dirt), ("cYc1", CliffType.Y_SquareTiles),
            ("cXc2", CliffType.X_Dirt), ("cXc1", CliffType.X_SquareTiles),
            ("cJc2", CliffType.J_Dirt), ("cJc1", CliffType.J_SquareTiles),
            ("cDc2", CliffType.D_Dirt), ("cDc1", CliffType.D_SquareTiles),
            ("cCc2", CliffType.C_Dirt), ("cCc1", CliffType.C_Grass),
            ("cIc2", CliffType.I_RuneBricks), ("cIc1", CliffType.I_Snow),
            ("cFc2", CliffType.F_Dirt), ("cFc1", CliffType.F_Grass),
            ("cLc2", CliffType.L_Dirt), ("cLc1", CliffType.L_Grass),
            ("cWc2", CliffType.W_Grass), ("cWc1", CliffType.W_Snow),
            ("cNc2", CliffType.N_Dirt), ("cNc1", CliffType.N_Snow),
            ("cOc1", CliffType.O_Abyss), ("cOc2", CliffType.O_RoughDirt),
            ("cZc2", CliffType.Z_Dirt), ("cZc1", CliffType.Z_LargeBricks),
            ("cGc2", CliffType.G_Dirt), ("cGc1", CliffType.G_SquareTiles),
            ("cVc2", CliffType.V_Dirt), ("cVc1", CliffType.V_GrassDirt),
            ("cQc2", CliffType.Q_Dirt), ("cQc1", CliffType.Q_GrassThick),
        };

        /// <summary>The cliff type of a cliff tile as <c>Tile</c> gives it (its id as a number, the first letter highest).</summary>
        /// <param name="tile">The <c>Tile</c> constant.</param>
        /// <param name="type">The cliff type war3map.w3e lists, when the tile is a cliff tile.</param>
        /// <returns>Whether the tile is one of the game's cliff tiles.</returns>
        public static bool TryTypeOf(int tile, out CliffType type)
        {
            foreach (var (id, known) in Pairs)
            {
                if (IdOf(id) == tile)
                {
                    type = known;
                    return true;
                }
            }

            type = default;
            return false;
        }

        /// <summary>The ids the map class can name, as the game's four letters.</summary>
        public static IEnumerable<string> Ids => Pairs.Select(pair => pair.Tile);

        /// <summary>The cliff type of a game id, such as <c>cLc1</c>.</summary>
        /// <param name="id">The four letters.</param>
        /// <returns>The cliff type.</returns>
        public static CliffType TypeOf(string id)
        {
            return Pairs.First(pair => pair.Tile == id).Type;
        }

        /// <summary>A four-letter id as the number <c>Tile</c> constants use, its first letter highest.</summary>
        /// <param name="id">The four letters.</param>
        /// <returns>The number.</returns>
        public static int IdOf(string id)
        {
            return (id[0] << 24) | (id[1] << 16) | (id[2] << 8) | id[3];
        }
    }
}
