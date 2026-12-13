using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using War3Net.Build.Common;
using Moonwell.MapFiles;
using War3Net.Build.Info;

namespace Moonwell.Build
{
    /// <summary>
    /// Writes the map class's playable area, lighting, sound environment and ambient sounds as World Editor writes them: the first
    /// three into <c>war3map.w3i</c>, which the script's <c>main</c> reads, as World Editor's own main does, and the ambient sounds
    /// into the main, where World Editor writes the tileset's.
    /// </summary>
    public static class MapScenery
    {
        // The margins the game keeps the camera inside the playable area by once the game has started (seen): war3map.w3i's camera
        // bounds are the playable area less these, as World Editor writes them.
        private const float SideMargin = 512f;
        private const float EdgeMargin = 256f;

        // A ground tile's width and height.
        private const float Tile = 128f;

        // The ambient sounds the map class set, by the opened map, for the script builder: war3map.w3i has no field for them.
        private static readonly ConditionalWeakTable<War3Net.Build.Map, string[]> Ambient = new ConditionalWeakTable<War3Net.Build.Map, string[]>();

        // The custom light the map's war3map.w3l holds, by the opened map, for the script builder: the paths its main gives
        // SetDayNightModels in place of the tileset's. A model left null keeps the tileset's.
        private static readonly ConditionalWeakTable<War3Net.Build.Map, CustomLight> CustomLights = new ConditionalWeakTable<War3Net.Build.Map, CustomLight>();

        /// <summary>Writes the settings' scenery into the opened map; keeps what World Editor set for each setting left out.</summary>
        /// <param name="map">The opened map, with its info and its ground.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="log">The build log; a value that replaces a different one is noted in it.</param>
        /// <param name="mapName">The map folder's name, for the errors.</param>
        /// <exception cref="BuildException">The playable area cannot be used, or a lighting is no tileset the game has.</exception>
        public static void Apply(War3Net.Build.Map map, MapSettings settings, TextWriter log, string mapName = "map")
        {
            var info = map.Info!;
            if (settings.CameraBounds is { } bounds)
            {
                ApplyBounds(map, info, bounds, settings.TypeName, log, mapName);
            }

            if (settings.LightEnvironment is { } light)
            {
                var tileset = (Tileset)light;
                if (!Enum.IsDefined(tileset))
                {
                    throw new BuildException($"{settings.TypeName}.LightEnvironment is {light}, which is no lighting this version of Moonwell knows");
                }

                if (info.LightEnvironment != Tileset.Unspecified && info.LightEnvironment != tileset)
                {
                    log.WriteLine($"note: the map's lighting {info.LightEnvironment} in World Editor is replaced by the map class's {tileset}");
                }

                info.LightEnvironment = tileset;
            }

            if (settings.SupportedGraphics is { } graphics)
            {
                if (graphics < 1 || graphics > 7)
                {
                    throw new BuildException($"{settings.TypeName}.SupportedGraphics is {graphics}, which is no combination of Classic, Reforged and DefinitiveEdition; name at least one");
                }

                var modes = (graphics & 1) != 0 ? SupportedModes.SD : 0;
                modes |= (graphics & 2) != 0 ? SupportedModes.HD : 0;
                modes |= (graphics & 4) != 0 ? SupportedModes.DE : 0;
                if (info.SupportedModes != modes)
                {
                    log.WriteLine($"note: the map's supported graphics {info.SupportedModes} in World Editor are replaced by the map class's {modes}");
                }

                info.SupportedModes = modes;
            }

            if (settings.MaskedPartlyVisible is { } partly)
            {
                var held = info.MapFlags.HasFlag(MapFlags.MaskedAreasArePartiallyVisible);
                if (held != partly)
                {
                    log.WriteLine($"note: the map's masked areas are partially visible: {held} in World Editor, replaced by the map class's {partly}");
                }

                info.MapFlags = partly ? info.MapFlags | MapFlags.MaskedAreasArePartiallyVisible : info.MapFlags & ~MapFlags.MaskedAreasArePartiallyVisible;
            }

            if (settings.SoundEnvironment.Length > 0)
            {
                var held = info.SoundEnvironment;
                if (!string.IsNullOrEmpty(held) && !string.Equals(held, "Default", StringComparison.Ordinal) && held != settings.SoundEnvironment)
                {
                    log.WriteLine($"note: the map's sound environment {held} in World Editor is replaced by the map class's {settings.SoundEnvironment}");
                }

                info.SoundEnvironment = settings.SoundEnvironment;
            }

            if (settings.AmbientDaySound.Length > 0 || settings.AmbientNightSound.Length > 0)
            {
                Ambient.AddOrUpdate(map, new[] { settings.AmbientDaySound, settings.AmbientNightSound });
            }
        }

        /// <summary>
        /// Takes the custom light World Editor 3.0's Light Editor saved in <c>war3map.w3l</c> for the script's main: the terrain
        /// light's model and the unit light's, each when its custom light is on and it names one. The file is left as it is in the
        /// map folder.
        /// </summary>
        /// <param name="map">The opened map.</param>
        /// <param name="settings">The map class's settings; its <c>LightEnvironment</c>, when set, replaces the custom light.</param>
        /// <param name="mapFolder">The map folder.</param>
        /// <param name="log">The build log; a custom light the map class replaces and a file this version cannot read are noted in it.</param>
        /// <param name="mapName">The map folder's name, for the errors.</param>
        /// <exception cref="BuildException">A light is on and its model is not in the map folder.</exception>
        internal static void ApplyCustomLight(War3Net.Build.Map map, MapSettings settings, string mapFolder, TextWriter log, string mapName = "map")
        {
            var path = Path.Combine(mapFolder, LightFile.FileName);
            if (!File.Exists(path))
            {
                return;
            }

            LightFile file;
            try
            {
                file = LightFile.Read(File.ReadAllBytes(path), $@"{mapName}\{LightFile.FileName}");
            }
            catch (LightFileException failure)
            {
                log.WriteLine($"note: {failure.Message}, which this version of Moonwell cannot read, so the map's custom light from World Editor's Light Editor is not applied; the file is copied as it is");
                return;
            }

            // Each light's model, when its switch is on and it names one; the unit light's is the second argument of SetDayNightModels.
            var terrain = file.TerrainCustomLightOn && file.TerrainModelPath.Length > 0 ? file.TerrainModelPath : null;
            var unit = file.UnitCustomLightOn && file.UnitModelPath.Length > 0 ? file.UnitModelPath : null;
            if (terrain is null && unit is null)
            {
                return;
            }

            if (settings.LightEnvironment is { } light)
            {
                var replaced = string.Join(" and ", new[] { terrain is null ? null : "terrain " + terrain, unit is null ? null : "unit " + unit }.OfType<string>());
                log.WriteLine($"note: the map's custom light from World Editor's Light Editor ({replaced}) is replaced by the map class's lighting {(Tileset)light}");
                return;
            }

            foreach (var (kind, model) in new[] { ("terrain", terrain), ("unit", unit) })
            {
                if (model is not null && !File.Exists(Path.Combine(mapFolder, model.Replace('/', '\\'))))
                {
                    throw new BuildException($@"{mapName}\{LightFile.FileName} turns on a custom {kind} light, but its model {model} is not in {mapName}\; save the map in World Editor to write the model again");
                }
            }

            CustomLights.AddOrUpdate(map, new CustomLight(Terrain: terrain, Unit: unit));
        }

        /// <summary>The models the map's custom light gives <c>SetDayNightModels</c> in place of the tileset's; a null one keeps the tileset's.</summary>
        /// <param name="map">The opened map.</param>
        internal static CustomLight CustomLightOf(War3Net.Build.Map map)
        {
            return CustomLights.TryGetValue(map, out var light) ? light : new CustomLight(null, null);
        }

        /// <summary>The terrain and unit models a custom light sets for the script; null keeps the tileset's.</summary>
        internal sealed record CustomLight(string? Terrain, string? Unit);

        /// <summary>Writes the settings' HUD race into the info file, before the loading screen reads it; keeps World Editor's when none is set.</summary>
        /// <param name="info">The map's info file.</param>
        /// <param name="settings">The map class's settings.</param>
        /// <param name="log">The build log; a HUD race that replaces a different one is noted in it.</param>
        /// <exception cref="BuildException">The number is no HUD race.</exception>
        internal static void ApplyHud(MapInfo info, MapSettings settings, TextWriter log)
        {
            if (settings.HudRace is not { } number)
            {
                return;
            }

            var race = (PlayerRaceHud)number;
            if (number != 0 && !Enum.IsDefined(race))
            {
                throw new BuildException($"{settings.TypeName}.HudRace is {number}, which is no HUD race this version of Moonwell knows");
            }

            if (info.RaceHud != race)
            {
                log.WriteLine($"note: the map's HUD race {Describe(info.RaceHud)} in World Editor is replaced by the map class's {Describe(race)}");
            }

            info.RaceHud = race;
        }

        private static string Describe(PlayerRaceHud race) => race == 0 ? "none" : race.ToString();

        /// <summary>The ambient sounds the map class set for the opened map: day, then night; an empty one keeps the tileset's.</summary>
        /// <param name="map">The opened map.</param>
        internal static (string Day, string Night) AmbientSounds(War3Net.Build.Map map)
        {
            return Ambient.TryGetValue(map, out var sounds) ? (sounds[0], sounds[1]) : (string.Empty, string.Empty);
        }

        private static void ApplyBounds(War3Net.Build.Map map, MapInfo info, CameraBoundsSetting bounds, string type, TextWriter log, string mapName)
        {
            var ground = map.Environment ?? throw new BuildException($@"{type}.CameraBounds: the map has no {mapName}\war3map.w3e to take its size from");
            var name = $"{type}.CameraBounds ";
            if (bounds.Right <= bounds.Left || bounds.Top <= bounds.Bottom)
            {
                throw new BuildException(name + $"({Text(bounds)}) has no width or height; give the left and bottom edges below the right and top");
            }

            if (bounds.Left < ground.Left || bounds.Bottom < ground.Bottom || bounds.Right > ground.Right || bounds.Top > ground.Top)
            {
                throw new BuildException(name + $"({Text(bounds)}) is past the ground, which goes from {Number(ground.Left)}, {Number(ground.Bottom)} to {Number(ground.Right)}, {Number(ground.Top)}");
            }

            var left = Tiles(bounds.Left - ground.Left);
            var right = Tiles(ground.Right - bounds.Right);
            var bottom = Tiles(bounds.Bottom - ground.Bottom);
            var top = Tiles(ground.Top - bounds.Top);
            if (left == null || right == null || bottom == null || top == null)
            {
                throw new BuildException(name + $"({Text(bounds)}) has an edge that is not a whole number of tiles from the ground's edge; the ground goes from {Number(ground.Left)}, {Number(ground.Bottom)} to {Number(ground.Right)}, {Number(ground.Top)}, so an edge is that plus a multiple of {Number(Tile)}");
            }

            // The camera bounds the game starts with are inside the area by the margins, so the area must be larger than both.
            if (bounds.Right - bounds.Left <= 2 * SideMargin || bounds.Top - bounds.Bottom <= 2 * EdgeMargin)
            {
                throw new BuildException(name + $"({Text(bounds)}) is too small: the camera keeps {Number(SideMargin)} inside the left and right edges and {Number(EdgeMargin)} inside the top and bottom, so the area must be wider than {Number(2 * SideMargin)} and higher than {Number(2 * EdgeMargin)}");
            }

            var before = Playable(ground, info);
            var after = (Left: bounds.Left, Bottom: bounds.Bottom, Right: bounds.Right, Top: bounds.Top);
            if (before != null && before.Value != after)
            {
                var held = before.Value;
                log.WriteLine($"note: the map's playable area {Number(held.Left)}, {Number(held.Bottom)} to {Number(held.Right)}, {Number(held.Top)} in World Editor is replaced by the map class's {Number(after.Left)}, {Number(after.Bottom)} to {Number(after.Right)}, {Number(after.Top)}");
            }

            SetPlayableArea(info, ground.Left, ground.Bottom, (int)((ground.Right - ground.Left) / Tile), (int)((ground.Top - ground.Bottom) / Tile), new RectangleMargins(left.Value, right.Value, bottom.Value, top.Value));
        }

        /// <summary>
        /// Writes a playable area into the info as World Editor does: the margins between it and the ground's edges, its size in tiles,
        /// and the camera bounds the game starts with, inside it by the camera's margins.
        /// </summary>
        /// <param name="info">The map's info.</param>
        /// <param name="left">The ground's left edge.</param>
        /// <param name="bottom">The ground's bottom edge.</param>
        /// <param name="width">The ground's width in tiles.</param>
        /// <param name="height">The ground's height in tiles.</param>
        /// <param name="margins">The tiles of ground outside the playable area, on each side.</param>
        internal static void SetPlayableArea(MapInfo info, float left, float bottom, int width, int height, RectangleMargins margins)
        {
            var right = left + (width * Tile);
            var top = bottom + (height * Tile);
            info.CameraBoundsComplements = margins;
            info.PlayableMapAreaWidth = width - margins.Left - margins.Right;
            info.PlayableMapAreaHeight = height - margins.Bottom - margins.Top;
            info.CameraBounds = new Quadrilateral(
                new Vector2(left + (margins.Left * Tile) + SideMargin, bottom + (margins.Bottom * Tile) + EdgeMargin),
                new Vector2(right - (margins.Right * Tile) - SideMargin, top - (margins.Top * Tile) - EdgeMargin),
                new Vector2(left + (margins.Left * Tile) + SideMargin, top - (margins.Top * Tile) - EdgeMargin),
                new Vector2(right - (margins.Right * Tile) - SideMargin, bottom + (margins.Bottom * Tile) + EdgeMargin));
        }

        /// <summary>Whether a playable area of this many tiles is larger than the camera's margins, which the game keeps the camera inside it by.</summary>
        internal static bool HoldsCamera(int tilesAcross, int tilesUp) => tilesAcross * Tile > 2 * SideMargin && tilesUp * Tile > 2 * EdgeMargin;

        // The playable area the info holds, as the script's main takes it; null for an info too old to say.
        private static (float Left, float Bottom, float Right, float Top)? Playable(War3Net.Build.Environment.MapEnvironment ground, MapInfo info)
        {
            return info.CameraBoundsComplements is { } margins
                ? (ground.Left + (margins.Left * Tile), ground.Bottom + (margins.Bottom * Tile), ground.Right - (margins.Right * Tile), ground.Top - (margins.Top * Tile))
                : null;
        }

        private static int? Tiles(float distance)
        {
            var tiles = distance / Tile;
            return tiles == MathF.Floor(tiles) ? (int)tiles : null;
        }

        private static string Text(CameraBoundsSetting bounds)
        {
            return $"{Number(bounds.Left)}, {Number(bounds.Bottom)} to {Number(bounds.Right)}, {Number(bounds.Top)}";
        }

        private static string Number(float value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
