using System.Globalization;
using Moonwell.MapFiles;
using War3Net.Build.Environment;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using War3Net.Build.Widget;

namespace Moonwell.Build
{
    /// <summary>
    /// <c>moonwell import --terrain</c> (J137): another map's ground in an existing project's map. The ground's files replace the
    /// project's, and the size, camera bounds and tileset are set in its <c>war3map.w3i</c>; the doodads come too when asked for.
    /// The units, items, regions and cameras World Editor placed stay in their files, unmoved, and those the new size leaves
    /// outside are named. What would change is told first, and a file changes only when asked to write.
    /// </summary>
    public static class TerrainImport
    {
        private const string Pathing = "war3map.wpm";

        private const string Shadows = "war3map.shd";

        // The most names one line of the log lists before it counts the rest.
        private const int Listed = 20;

        // The game starts no map without a minimap image, so the project's stays when the other map has none.
        private static readonly string[] Minimaps = { "war3mapMap.blp", "war3mapMap.tga" };

        /// <summary>Tells what another map's ground replaces in a project's map, and replaces it when asked to.</summary>
        /// <param name="source">The other map: a <c>.w3x</c> or <c>.w3m</c> archive, or a map saved as a folder.</param>
        /// <param name="projectFolder">The project's folder, or its <c>.csproj</c> file.</param>
        /// <param name="doodads">Whether its doodads and destructables replace the project's too.</param>
        /// <param name="write">Whether to change the project's map, not only tell what would change.</param>
        /// <param name="log">Where what is replaced, kept and missing is told.</param>
        /// <returns>The names of the files in the map folder that change; none when it already has this ground.</returns>
        /// <exception cref="BuildException">A map cannot be read, or the project's cannot take the ground; nothing is changed.</exception>
        public static IReadOnlyList<string> Run(string source, string projectFolder, bool doodads, bool write, TextWriter log)
        {
            return Run(source, projectFolder, doodads, false, write, log);
        }

        /// <summary>Tells what another map's ground replaces in a project's map, and replaces it when asked to.</summary>
        /// <param name="source">The other map: a <c>.w3x</c> or <c>.w3m</c> archive, or a map saved as a folder.</param>
        /// <param name="projectFolder">The project's folder, or its <c>.csproj</c> file.</param>
        /// <param name="doodads">Whether its doodads and destructables replace the project's too.</param>
        /// <param name="stock">Whether the doodads, destructables and dropped items that are custom objects of the other map are written with their stock base objects instead; needs <paramref name="doodads"/>.</param>
        /// <param name="write">Whether to change the project's map, not only tell what would change.</param>
        /// <param name="log">Where what is replaced, kept and missing is told.</param>
        /// <returns>The names of the files in the map folder that change; none when it already has this ground.</returns>
        /// <exception cref="BuildException">A map cannot be read, or the project's cannot take the ground; nothing is changed.</exception>
        public static IReadOnlyList<string> Run(string source, string projectFolder, bool doodads, bool stock, bool write, TextWriter log)
        {
            var project = MapProject.Find(projectFolder);
            using var from = OtherMap.Open(source);
            var ground = from.Parse(MapEnvironment.FileName, reader => reader.ReadMapEnvironment())
                ?? throw new BuildException($"{source} has no {MapEnvironment.FileName}, so it has no ground to take");
            var other = from.Parse(MapInfo.FileName, reader => reader.ReadMapInfo())
                ?? throw new BuildException($"{source} has no {MapInfo.FileName}, which holds its size and camera bounds");
            var margins = other.CameraBoundsComplements
                ?? throw new BuildException($"{source} is too old to say what of its ground is playable ({MapInfo.FileName} format {(int)other.FormatVersion}); save it in World Editor first");

            var info = ReadInfo(project);
            var placed = PlacedWriter.Read(project);
            var old = ReadGround(project);
            (Area Ground, Area Playable)? before = old == null ? null : Areas(old, info);
            log.WriteLine($@"note: {from.Name} has {Size(ground)} tiles of ground, {other.Tileset}; {project.MapName}\ has {(old == null ? "none" : $"{Size(old)}, {info.Tileset}")}");
            if (other.PlayableMapAreaWidth + margins.Left + margins.Right != ground.Width || other.PlayableMapAreaHeight + margins.Bottom + margins.Top != ground.Height)
            {
                log.WriteLine($"warning: {from.Name}'s {MapInfo.FileName} is for another size than its ground's {Size(ground)} ({other.PlayableMapAreaWidth}x{other.PlayableMapAreaHeight} and its margins); check the camera bounds in World Editor");
            }

            // Every file is made before one is written, so a map that cannot be taken changes nothing. Null removes the file.
            var files = new SortedDictionary<string, byte[]?>(StringComparer.Ordinal)
            {
                [MapEnvironment.FileName] = from.Read(MapEnvironment.FileName),
                [Pathing] = from.Read(Pathing),
                [Shadows] = ReadShadows(from, ground, log),
            };
            var images = Minimaps.Select(image => (Name: image, Bytes: from.Read(image))).ToList();
            if (images.Any(image => image.Bytes != null))
            {
                images.ForEach(image => files[image.Name] = image.Bytes);
            }
            else
            {
                log.WriteLine($@"warning: {from.Name} has no minimap image, so {project.MapName}\ keeps its own, which shows the old ground until World Editor saves the map");
            }

            MapDoodads? taken = null;
            if (doodads)
            {
                taken = from.Parse(MapDoodads.FileName, reader => reader.ReadMapDoodads())
                    ?? throw new BuildException($"{source} has no {MapDoodads.FileName}, so it has no doodads to take");
                var stocked = stock && StockBases.Read(from, log).Apply(taken, log);
                var fitted = FitDoodads(taken, info, from.Name, project.MapName, log);
                files[MapDoodads.FileName] = fitted || stocked ? Bytes(writer => writer.Write(taken)) : from.Read(MapDoodads.FileName);
            }

            // War3Net writes this file back as it was (ReadInfo checks it), so only these fields can change.
            info.CameraBounds = other.CameraBounds;
            info.CameraBoundsComplements = margins;
            info.PlayableMapAreaWidth = other.PlayableMapAreaWidth;
            info.PlayableMapAreaHeight = other.PlayableMapAreaHeight;
            info.Tileset = other.Tileset;
            files[MapInfo.FileName] = Bytes(writer => writer.Write(info));

            var changes = files.Where(file => Differs(Path.Combine(project.MapFolder, file.Key), file.Value)).ToList();
            if (changes.Count == 0)
            {
                return Array.Empty<string>();
            }

            LogFiles(project, changes, from.Name, log);
            LogPlaced(project, placed, info, taken, before, Areas(ground, info), log);
            TerrainNeeds.Log(from, project, taken, stock, log);
            if (taken == null && from.Has(MapDoodads.FileName))
            {
                log.WriteLine($"note: {from.Name}'s doodads are not taken (--doodads takes them), but its {Pathing} and {Shadows} were made with them there; World Editor makes the pathing anew when it saves the map, and the shadows when it calculates them");
            }

            if (write)
            {
                Write(project, changes);
            }

            return changes.Select(change => change.Key).ToList();
        }

        // The project's info file, refused when anything but the ground's fields would come out of War3Net changed.
        internal static MapInfo ReadInfo(MapProject project)
        {
            var bytes = File.ReadAllBytes(Path.Combine(project.MapFolder, MapInfo.FileName));
            MapInfo info;
            byte[] back;
            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes));
                info = reader.ReadMapInfo();
                back = Bytes(writer => writer.Write(info));
            }
            catch (Exception failure)
            {
                throw new BuildException($@"cannot read {project.MapName}\{MapInfo.FileName}: {failure.Message}");
            }

            return back.AsSpan().SequenceEqual(bytes)
                ? info
                : throw new BuildException($@"{project.MapName}\{MapInfo.FileName} cannot be written with only its size changed; save the map in World Editor and try again");
        }

        private static MapEnvironment? ReadGround(MapProject project)
        {
            var path = Path.Combine(project.MapFolder, MapEnvironment.FileName);
            if (!File.Exists(path))
            {
                return null;
            }

            try
            {
                using var reader = new BinaryReader(File.OpenRead(path));
                return reader.ReadMapEnvironment();
            }
            catch (Exception failure)
            {
                throw new BuildException($@"cannot read {project.MapName}\{MapEnvironment.FileName}: {failure.Message}");
            }
        }

        // The game stops at a shadow map that is not the ground's size ("Invalid shadow map file", seen 11-08) and runs with none.
        private static byte[]? ReadShadows(OtherMap from, MapEnvironment ground, TextWriter log)
        {
            var shadows = from.Read(Shadows);
            if (shadows == null || shadows.LongLength == 16L * ground.Width * ground.Height)
            {
                return shadows;
            }

            log.WriteLine($"warning: {from.Name}'s {Shadows} is not its ground's size, which the game refuses, so it is not taken");
            return null;
        }

        // Puts the doodads in the layout the project's war3map.w3i makes the game read (J139), and clears the numbers of the other
        // map's item tables, which are other tables in the project. True when either changed them.
        private static bool FitDoodads(MapDoodads taken, MapInfo info, string name, string mapName, TextWriter log)
        {
            var changed = false;
            if (taken.Doodads.Count > 0 && taken.UseNewFormat != SourceMap.ReadsSkins(info))
            {
                if (taken.UseNewFormat)
                {
                    throw new BuildException($@"{name}'s doodads have skin ids (the layout of 1.32 on), which the game does not read beside the older {mapName}\{MapInfo.FileName}; save the project's map in World Editor first");
                }

                // War3Net reads a doodad without a skin id as having its own type's.
                taken.UseNewFormat = true;
                taken.FormatVersion = (MapWidgetsFormatVersion)Math.Max((int)taken.FormatVersion, (int)MapWidgetsFormatVersion.v8);
                taken.SubVersion = MapWidgetsSubVersion.v11;
                changed = true;
                log.WriteLine($@"note: {name}'s doodads have no skin ids (the layout before 1.32); they are written with them, as {mapName}\{MapInfo.FileName} wants");
            }

            var dropping = taken.Doodads.Where(doodad => doodad.MapItemTableId >= 0).ToList();
            if (dropping.Count > 0)
            {
                dropping.ForEach(doodad => doodad.MapItemTableId = -1);
                changed = true;
                log.WriteLine($"warning: these drop items from {name}'s item tables, which are not taken, so they drop none from a table here: {List(dropping.Select(NameOf))}");
            }

            return changed;
        }

        private static bool Differs(string path, byte[]? bytes)
        {
            return File.Exists(path) ? bytes == null || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes) : bytes != null;
        }

        private static void Write(MapProject project, IEnumerable<KeyValuePair<string, byte[]?>> changes)
        {
            foreach (var (name, bytes) in changes)
            {
                var path = Path.Combine(project.MapFolder, name);
                try
                {
                    if (bytes == null)
                    {
                        File.Delete(path);
                    }
                    else
                    {
                        File.WriteAllBytes(path, bytes);
                    }
                }
                catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
                {
                    throw new BuildException($@"cannot write {project.MapName}\{name} (is World Editor using the map?): {failure.Message}; some of the ground may be replaced already, so run the command again");
                }
            }
        }

        private static void LogFiles(MapProject project, IReadOnlyList<KeyValuePair<string, byte[]?>> changes, string name, TextWriter log)
        {
            var whole = changes.Where(change => change.Key != MapInfo.FileName).ToList();
            var here = whole.Where(change => File.Exists(Path.Combine(project.MapFolder, change.Key))).ToList();
            Line($@"replaces in {project.MapName}\", here.Where(change => change.Value != null));
            Line($@"adds to {project.MapName}\", whole.Except(here));
            Line($@"removes from {project.MapName}\, as {name} has none for its ground", here.Where(change => change.Value == null));
            if (whole.Count < changes.Count)
            {
                log.WriteLine($@"note: changes in {project.MapName}\{MapInfo.FileName}: the size, camera bounds and tileset, and nothing else");
            }

            void Line(string what, IEnumerable<KeyValuePair<string, byte[]?>> files)
            {
                var names = string.Join(", ", files.Select(file => file.Key));
                if (names.Length > 0)
                {
                    log.WriteLine($"note: {what}: {names}");
                }
            }
        }

        // What World Editor placed: the doodads that are replaced, what is kept, and what of that is now outside.
        private static void LogPlaced(MapProject project, War3Net.Build.Map map, MapInfo info, MapDoodads? taken, (Area Ground, Area Playable)? before, (Area Ground, Area Playable) after, TextWriter log)
        {
            var doodads = map.Doodads?.Doodads ?? new List<DoodadData>();
            var cliffs = map.Doodads?.SpecialDoodads.Count ?? 0;
            if (taken != null)
            {
                log.WriteLine($"note: takes {taken.Doodads.Count + taken.SpecialDoodads.Count} doodads and destructables");
                if (doodads.Count + cliffs > 0)
                {
                    log.WriteLine($@"warning: the {doodads.Count + cliffs} doodads and destructables placed in {project.MapName}\ are replaced, and with them the names code finds them by (Placed.Destructables, Destructable.Named)");
                }

                doodads = new List<DoodadData>();
                cliffs = 0;
            }

            var units = map.Units?.Units ?? new List<UnitData>();
            var starts = units.Where(unit => unit.IsPlayerStartLocation()).Select(start => (Id: start.OwnerId, start.Position.X, start.Position.Y)).ToList();
            starts.AddRange(info.Players.Where(player => starts.All(start => start.Id != player.Id)).Select(player => (player.Id, player.StartPosition.X, player.StartPosition.Y)).ToList());
            var kinds = new (string What, List<(string Name, Area Place)> Things)[]
            {
                ("start locations", starts.Select(start => ($"Player {start.Id + 1}", Area.At(start.X, start.Y))).ToList()),
                ("units", units.Where(unit => unit.IsUnit() && !unit.IsPlayerStartLocation()).Select(Placed).ToList()),
                ("items", units.Where(unit => unit.IsItem() && !unit.IsPlayerStartLocation()).Select(Placed).ToList()),
                ("doodads and destructables", doodads.Select(Placed).ToList()),
                ("regions", (map.Regions?.Regions ?? new List<Region>()).Select(region => (region.Name, new Area(region.Left, region.Bottom, region.Right, region.Top))).ToList()),
                ("cameras", (map.Cameras?.Cameras ?? new List<Camera>()).Select(camera => (camera.Name, Area.At(camera.TargetPosition.X, camera.TargetPosition.Y))).ToList()),
            };
            var kept = kinds.Where(kind => kind.Things.Count > 0).Select(kind => $"{kind.What} ({kind.Things.Count})").ToList();
            if (kept.Count > 0)
            {
                log.WriteLine($@"note: keeps in {project.MapName}\, at the places they have: {string.Join(", ", kept)}; check them on the new ground in World Editor");
            }

            foreach (var (what, things) in kinds)
            {
                var outside = things.Where(thing => Leaves(thing.Place)).Select(thing => $"{thing.Name} ({thing.Place})").ToList();
                if (outside.Count > 0)
                {
                    log.WriteLine($"warning: {what} the new playable area leaves outside, in whole or part, which are kept; move them in World Editor: {List(outside)}");
                }
            }

            // A cliff doodad (War3Net's special doodad) is placed by the number of its ground cell, not by its x and y.
            if (cliffs > 0 && before?.Ground != after.Ground)
            {
                log.WriteLine($@"warning: cliff doodads ({cliffs}) in {project.MapName}\{MapDoodads.FileName} are placed by the ground's cells, so they move with its size; place them again in World Editor");
            }

            // What was inside and no longer is, of the playable area or of the whole ground (a doodad in the border); what
            // already was outside is as it was.
            bool Leaves(Area place) =>
                ((before is not { } was || was.Playable.Holds(place)) && !after.Playable.Holds(place))
                || (before is { } had && had.Ground.Holds(place) && !after.Ground.Holds(place));

            static (string Name, Area Place) Placed(WidgetData placed) => (NameOf(placed), Area.At(placed.Position.X, placed.Position.Y));
        }

        // The whole ground, and the part inside war3map.w3i's margins, which are in tiles.
        private static (Area Ground, Area Playable) Areas(MapEnvironment ground, MapInfo info)
        {
            var whole = new Area(ground.Left, ground.Bottom, ground.Right, ground.Top);
            return info.CameraBoundsComplements is not { } margins
                ? (whole, whole)
                : (whole, new Area(
                    whole.Left + (margins.Left * TerrainTile.TileWidth),
                    whole.Bottom + (margins.Bottom * TerrainTile.TileHeight),
                    whole.Right - (margins.Right * TerrainTile.TileWidth),
                    whole.Top - (margins.Top * TerrainTile.TileHeight)));
        }

        private static byte[] Bytes(Action<BinaryWriter> write)
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream))
            {
                write(writer);
            }

            return stream.ToArray();
        }

        // A placed thing's name, as Placed has it.
        private static string NameOf(WidgetData placed) => $"{Rawcodes.TextOf(placed.TypeId)}_{placed.CreationNumber:D4}";

        private static string Size(MapEnvironment ground) => $"{ground.Width}x{ground.Height}";

        /// <summary>The names in a row, the first of a long list and how many more there are.</summary>
        internal static string List(IEnumerable<string> names)
        {
            var all = names.ToList();
            return string.Join(", ", all.Take(Listed)) + (all.Count > Listed ? $" and {all.Count - Listed} more" : string.Empty);
        }

        // A rectangle of the world, or a point of it.
        private sealed record Area(float Left, float Bottom, float Right, float Top)
        {
            public static Area At(float x, float y) => new Area(x, y, x, y);

            public bool Holds(Area other) => other.Left >= Left && other.Right <= Right && other.Bottom >= Bottom && other.Top <= Top;

            public override string ToString()
            {
                return Left == Right && Bottom == Top ? $"{Number(Left)}, {Number(Bottom)}" : $"{Number(Left)}, {Number(Bottom)} to {Number(Right)}, {Number(Top)}";

                static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
            }
        }
    }
}
