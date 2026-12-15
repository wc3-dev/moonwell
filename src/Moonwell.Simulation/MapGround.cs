using System;
#if !MOONWELL_LUA
using System.Reflection;
#endif

namespace Moonwell
{
    /// <summary>The map's own ground as its last build wrote it into the map's assembly (<c>Moonwell.Generated.TerrainData</c>, from <c>war3map.w3e</c>), for a simulation to take its size, heights, cliff levels, water and tiles from.</summary>
    internal sealed class MapGround
    {
        /// <summary>The corners across.</summary>
        internal int Columns;

        /// <summary>The corners up.</summary>
        internal int Rows;

        /// <summary>The x of the first corner.</summary>
        internal float Left;

        /// <summary>The y of the first corner.</summary>
        internal float Bottom;

        /// <summary>The corners as the terrain package reads them, four characters each.</summary>
        internal string Corners = string.Empty;

        /// <summary>The map's list of ground tiles, four characters each, as the build writes it.</summary>
        internal string Tiles = string.Empty;

        /// <summary>The index in <see cref="Tiles"/> of the tile painted on each corner, one character each (the terrain grid's alphabet); empty for a map built before 0.57.0.</summary>
        internal string CornerTiles = string.Empty;

        /// <summary>Whether the map's info gave a playable area (its margins, from war3map.w3i).</summary>
        internal bool HasPlayable;

        /// <summary>The playable area: the ground less the margins of war3map.w3i.</summary>
        internal float PlayableLeft, PlayableBottom, PlayableRight, PlayableTop;

#if !MOONWELL_LUA
        /// <summary>The ground of a map's assembly; null when it has none (it does not reference the terrain package, or was never built).</summary>
        internal static MapGround? Read(Assembly assembly)
        {
            var data = assembly.GetType("Moonwell.Generated.TerrainData");
            if (data == null)
            {
                return null;
            }

            var made = new MapGround
            {
                Columns = Convert.ToInt32(data.GetField("Columns")!.GetRawConstantValue()),
                Rows = Convert.ToInt32(data.GetField("Rows")!.GetRawConstantValue()),
                Left = Convert.ToSingle(data.GetField("Left")!.GetRawConstantValue()),
                Bottom = Convert.ToSingle(data.GetField("Bottom")!.GetRawConstantValue()),
                Corners = (string)data.GetMethod("Corners")!.Invoke(null, null)!,
                Tiles = (string)data.GetMethod("Tiles")!.Invoke(null, null)!,
            };
            var tiles = data.GetMethod("CornerTiles");
            if (tiles != null)
            {
                made.CornerTiles = (string)tiles.Invoke(null, null)!;
            }

            var playable = data.GetField("PlayableLeft");
            if (playable != null)
            {
                made.HasPlayable = true;
                made.PlayableLeft = Convert.ToSingle(playable.GetRawConstantValue());
                made.PlayableBottom = Convert.ToSingle(data.GetField("PlayableBottom")!.GetRawConstantValue());
                made.PlayableRight = Convert.ToSingle(data.GetField("PlayableRight")!.GetRawConstantValue());
                made.PlayableTop = Convert.ToSingle(data.GetField("PlayableTop")!.GetRawConstantValue());
            }

            return made;
        }
#endif
    }
}
