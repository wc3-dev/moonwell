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

        /// <summary>The map's pathing cells of 32 by 32 from (<see cref="Left"/>, <see cref="Bottom"/>), row by row from the bottom left, each a byte of the kinds it cannot do (<c>GroundKinds</c>); null for a map built before 0.58.0 or one with no pathing file.</summary>
        internal byte[]? Pathing;

        /// <summary>The cells across and up of <see cref="Pathing"/>.</summary>
        internal int PathingColumns, PathingRows;

        /// <summary>Whether the map's info gave a playable area (its margins, from war3map.w3i).</summary>
        internal bool HasPlayable;

        /// <summary>The playable area: the ground less the margins of war3map.w3i.</summary>
        internal float PlayableLeft, PlayableBottom, PlayableRight, PlayableTop;

#if !MOONWELL_LUA
        // The ground of each assembly read so far: its constants and texts never change, and its pathing, a million cells for a large map, is unpacked once for a test run, not for each start.
        private static readonly System.Collections.Generic.Dictionary<Assembly, MapGround?> Known = new System.Collections.Generic.Dictionary<Assembly, MapGround?>();

        /// <summary>The ground of a map's assembly, read the first time it is asked for and kept; null when it has none (it does not reference the terrain package, or was never built).</summary>
        internal static MapGround? Read(Assembly assembly)
        {
            lock (Known)
            {
                if (!Known.TryGetValue(assembly, out var known))
                {
                    known = Make(assembly);
                    Known[assembly] = known;
                }

                return known;
            }
        }

        private static MapGround? Make(Assembly assembly)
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

            var pathing = data.GetMethod("SimulatedPathing");
            if (pathing != null)
            {
                var columns = Convert.ToInt32(data.GetField("SimulatedPathingColumns")!.GetRawConstantValue());
                var rows = Convert.ToInt32(data.GetField("SimulatedPathingRows")!.GetRawConstantValue());
                made.Pathing = Moonwell.Build.SimulatedPathingCodec.Decode((string)pathing.Invoke(null, null)!, columns * rows);
                made.PathingColumns = columns;
                made.PathingRows = rows;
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
