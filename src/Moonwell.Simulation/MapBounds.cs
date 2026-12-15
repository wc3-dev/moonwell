#if !MOONWELL_LUA
using System.Globalization;
using System.Reflection;

namespace Moonwell
{
    /// <summary>Reads the camera bounds the build wrote into a map's assembly, which the map's script sets in the game.</summary>
    internal static class MapBounds
    {
        /// <summary>The bounds the build wrote, as the left, bottom, right and top edge.</summary>
        /// <param name="assembly">The map's assembly.</param>
        /// <returns>The four edges; null for an assembly the build has not written them into (a map built before they were written, or none).</returns>
        internal static float[]? Read(Assembly assembly)
        {
            var field = assembly.GetType(Moonwell.Build.SimulatedStartNames.Main)?.GetField(Moonwell.Build.SimulatedStartNames.CameraBounds);
            if (field == null || field.GetRawConstantValue() is not string text)
            {
                return null;
            }

            var parts = text.Split(',');
            if (parts.Length != 4)
            {
                return null;
            }

            var edges = new float[4];
            for (var i = 0; i < 4; i++)
            {
                edges[i] = float.Parse(parts[i], CultureInfo.InvariantCulture);
            }

            return edges;
        }
    }
}
#endif
