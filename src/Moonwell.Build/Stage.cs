using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using MapEnvironment = War3Net.Build.Environment.MapEnvironment;

namespace Moonwell.Build
{
    /// <summary>Writes the staged map folder: the files the archive holds.</summary>
    public static class Stage
    {
        // The object files are written by ObjectFiles, or copied as they are when the map does not use Moonwell.Objects.
        private static readonly string[] ObjectFileNames = Kinds.All
            .Select(Kinds.MainName)
            .Concat(Kinds.All.Select(Kinds.SkinName))
            .ToArray();

        // The script and info files are regenerated. The trigger files stay: World Editor needs them to open the map, so they are copied unparsed.
        private static readonly string[] IgnoredMapFiles = new[] { "war3map.lua", "war3map.j", "war3map.w3i" }.Concat(ObjectFileNames).ToArray();

        /// <summary>Stages a map project that does not use <c>Moonwell.Objects</c>: the source map's object files are copied as they are, with no note about them.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened source map, with the script set.</param>
        /// <param name="log">Where notes for the modder go.</param>
        /// <param name="rounds">The icons' round copies, for <see cref="LookFiles.Make"/>; null for none.</param>
        /// <param name="loadingScreen">The map class's loading screen, for <see cref="LoadingScreens"/>; null for none.</param>
        /// <param name="commands">The map class's command buttons, for <see cref="CommandStrings"/>, <see cref="CommandFunc"/> and <see cref="CommandSkin"/>; null or none leaves the map's own files as they are.</param>
        /// <param name="minimapPicture">The map class's minimap picture, for <see cref="MinimapPictures"/>; null or empty keeps the map's own.</param>
        /// <param name="terrainDds">True to write each terrain BLP of the assets also as a DXT5 DDS at the same path (<see cref="Images.WriteDds"/>).</param>
        /// <param name="cooldownScale">The map class's <c>CooldownScale</c>, for <see cref="CooldownSweep"/>; 1 writes no sweep model.</param>
        /// <exception cref="BuildException">The map has no script.</exception>
        public static void WriteWithoutObjects(MapProject project, War3Net.Build.Map map, TextWriter log, IReadOnlyList<LookFiles.RoundCopy>? rounds = null, LoadingScreenSetting? loadingScreen = null, IReadOnlyList<CommandButtonSetting>? commands = null, string? minimapPicture = null, bool terrainDds = false, float cooldownScale = 1.0f)
        {
            Write(
                project,
                map,
                staged =>
                {
                    foreach (var file in ObjectFileNames)
                    {
                        if (File.Exists(Path.Combine(project.MapFolder, file)))
                        {
                            Copy(project.MapFolder, file, staged);
                        }
                    }
                },
                new List<string>(),
                log,
                rounds,
                loadingScreen,
                commands,
                minimapPicture,
                terrainDds,
                cooldownScale);
        }

        /// <summary>Deletes the staged folder and writes it anew from the map's files, the info file, the script, the object files and the assets.</summary>
        /// <param name="project">The map project.</param>
        /// <param name="map">The opened source map, with the script set.</param>
        /// <param name="objects">The declared objects, for <see cref="ObjectFiles.Write"/>.</param>
        /// <param name="ids">The object id of each declared class and carrier.</param>
        /// <param name="standardClassIds">The standard id of each standard class a declared list or reference names.</param>
        /// <param name="standard">The standard data.</param>
        /// <param name="log">Where notes and warnings for the modder go.</param>
        /// <param name="rounds">The icons' round copies, for <see cref="LookFiles.Make"/>; null for none.</param>
        /// <param name="loadingScreen">The map class's loading screen, for <see cref="LoadingScreens"/>; null for none.</param>
        /// <param name="commands">The map class's command buttons, for <see cref="CommandStrings"/>, <see cref="CommandFunc"/> and <see cref="CommandSkin"/>; null or none leaves the map's own files as they are.</param>
        /// <param name="minimapPicture">The map class's minimap picture, for <see cref="MinimapPictures"/>; null or empty keeps the map's own.</param>
        /// <param name="terrainDds">True to write each terrain BLP of the assets also as a DXT5 DDS at the same path (<see cref="Images.WriteDds"/>).</param>
        /// <param name="cooldownScale">The map class's <c>CooldownScale</c>, for <see cref="CooldownSweep"/>; 1 writes no sweep model.</param>
        /// <param name="stockAssets">The map class's <c>StockAssets</c> setting, for <see cref="ObjectFiles.Write"/>; null for none.</param>
        /// <exception cref="BuildException">The map has no script, or a declared list names a class that has no object.</exception>
        public static void Write(
            MapProject project,
            War3Net.Build.Map map,
            IReadOnlyList<DeclaredObject> objects,
            IReadOnlyDictionary<string, string> ids,
            IReadOnlyDictionary<string, string> standardClassIds,
            StandardData standard,
            TextWriter log,
            IReadOnlyList<LookFiles.RoundCopy>? rounds = null,
            LoadingScreenSetting? loadingScreen = null,
            IReadOnlyList<CommandButtonSetting>? commands = null,
            string? minimapPicture = null, bool terrainDds = false, float cooldownScale = 1.0f, StockAssets? stockAssets = null)
        {
            var trees = new List<string>();
            Write(project, map, staged => ObjectFiles.Write(project, objects, ids, standardClassIds, standard, staged, log, map.TriggerStrings, stockAssets, trees), trees, log, rounds, loadingScreen, commands, minimapPicture, terrainDds, cooldownScale);
        }

        private static void Write(MapProject project, War3Net.Build.Map map, Action<string> writeObjectFiles, List<string> treeFiles, TextWriter log, IReadOnlyList<LookFiles.RoundCopy>? rounds, LoadingScreenSetting? loadingScreen, IReadOnlyList<CommandButtonSetting>? commands, string? minimapPicture, bool terrainDds, float cooldownScale)
        {
            var script = map.Script ?? throw new BuildException("the map has no script to stage");

            // Each name, file of the same name and texture the copy refuses is kept and the next file copied, so one build names
            // them all: a refused file is left out, which no later check reads. A file that cannot be copied at all still stops it.
            var mistakes = new DataMistakes();
            CheckNames(project.MapName, RelativeFiles(project.MapFolder), mistakes);
            var assets = AssetFiles.Find(project.AssetsFolder);
            CheckNames("assets", assets, mistakes);

            if (Directory.Exists(project.StagedFolder))
            {
                Directory.Delete(project.StagedFolder, true);
            }

            Directory.CreateDirectory(project.StagedFolder);

            foreach (var file in RelativeFiles(project.MapFolder))
            {
                if (!IgnoredMapFiles.Contains(file, StringComparer.OrdinalIgnoreCase))
                {
                    Copy(project.MapFolder, file, project.StagedFolder);
                }
            }

            using (var info = map.GetInfoFile() ?? throw new BuildException($@"no World Editor map: {project.MapName}\war3map.w3i is missing"))
            using (var infoStream = info.MpqStream)
            using (var staged = File.Create(Path.Combine(project.StagedFolder, "war3map.w3i")))
            {
                infoStream.CopyTo(staged);
            }

            WriteGround(project, map);
            File.WriteAllText(Path.Combine(project.StagedFolder, "war3map.lua"), script);
            writeObjectFiles(project.StagedFolder);

            if (!Directory.Exists(project.AssetsFolder))
            {
                // A loading screen's picture is in the assets, so with none its mistake is named.
                var own = new List<string>();
                if (loadingScreen != null)
                {
                    own.AddRange(LoadingScreens.Write(project, loadingScreen, assets, mistakes, log));
                }

                WriteMinimap(project, map, minimapPicture, assets, mistakes, log);
                WriteCommands(project, commands, own, log);
                ImportList.Write(project.StagedFolder, own.Concat(treeFiles));
                mistakes.ThrowIfAny();
                return;
            }

            // The loading screen's picture is cut into its own textures, not packed as one (decision 412), and the minimap's
            // goes in as war3mapMap.blp.
            var pictures = new[] { LoadingScreens.PictureName(loadingScreen), MinimapPictures.PictureName(minimapPicture) };

            var packed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            // A sprite sheet a looks table cuts into frames is read by the build and not packed, as the game takes a texture of a power of two only.
            var sheets = LookFiles.Sheets(project);

            // A file that replaces one of the map's is listed already, or is no import (war3map.wts).
            var imported = new List<string>();
            foreach (var file in assets)
            {
                // A looks or models table is read by the build, not packed (decisions 321 and 399), nor are the loading screen's and the minimap's pictures.
                if (file.EndsWith(LookFiles.Extension, StringComparison.OrdinalIgnoreCase) || file.EndsWith(ModelFiles.Extension, StringComparison.OrdinalIgnoreCase)
                    || pictures.Contains(file, StringComparer.OrdinalIgnoreCase) || sheets.Contains(file))
                {
                    continue;
                }

                var shown = $@"assets\{file}";
                var name = Images.PackedName(file);
                if (packed.TryGetValue(name, out var other))
                {
                    mistakes.Of(shown).Add(0, $@"assets\{other} and {shown} are both {name} in the map; keep one");
                    continue;
                }

                packed[name] = file;
                var target = Path.Combine(project.StagedFolder, name);
                var replaced = File.Exists(target) ? File.ReadAllBytes(target) : null;
                if (Images.IsPng(file))
                {
                    try
                    {
                        Images.WriteBlp(Path.Combine(project.AssetsFolder, file), target, shown);
                    }
                    catch (BuildException refused)
                    {
                        mistakes.Of(shown).Add(0, refused.Message);
                        continue;
                    }
                }
                else
                {
                    Copy(project.AssetsFolder, file, project.StagedFolder);
                }

                if (replaced == null)
                {
                    imported.Add(name);
                }

                // A Classic terrain sheet is written again as the DXT5 DDS the game's own are (J430), unless the assets hold that DDS.
                if (terrainDds && Images.IsTerrainBlp(name))
                {
                    var dds = Path.ChangeExtension(name, ".dds");
                    if (!assets.Contains(Path.ChangeExtension(file, ".dds"), StringComparer.OrdinalIgnoreCase))
                    {
                        try
                        {
                            Images.WriteDds(File.ReadAllBytes(target), Path.Combine(project.StagedFolder, dds), shown);
                            if (!imported.Contains(dds, StringComparer.OrdinalIgnoreCase))
                            {
                                imported.Add(dds);
                            }
                        }
                        catch (BuildException refused)
                        {
                            mistakes.Of(shown).Add(0, refused.Message);
                        }
                    }
                }

                // The same file in both is a copy `moonwell objects --to-map` put in the map, and needs no note.
                if (replaced != null && !replaced.AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                {
                    log.WriteLine($@"note: {shown} replaces the map's file");
                }
            }

            if (loadingScreen != null)
            {
                imported.AddRange(LoadingScreens.Write(project, loadingScreen, assets, mistakes, log));
            }

            WriteMinimap(project, map, minimapPicture, assets, mistakes, log);

            // The command texts go over the map's own file, which the assets' replaced when they had one.
            WriteCommands(project, commands, imported, log);

            // The grey copies and the looks' and models' copies are made from what was copied, and only once all of it was.
            mistakes.ThrowIfAny();
            ImportList.Write(project.StagedFolder, imported.Concat(treeFiles).Concat(WriteGreyCopies(project, packed, log)).Concat(LookFiles.Make(project, rounds ?? Array.Empty<LookFiles.RoundCopy>(), log)).Concat(ModelFiles.Make(project, log)).Concat(CooldownSweep.Make(project, cooldownScale, log)));
        }

        private static void WriteMinimap(MapProject project, War3Net.Build.Map map, string? picture, IReadOnlyList<string> assets, DataMistakes mistakes, TextWriter log)
        {
            if (MinimapPictures.PictureName(picture) != null)
            {
                var info = map.Info!;
                MinimapPictures.Write(project, picture!, (info.PlayableMapAreaWidth, info.PlayableMapAreaHeight), assets, mistakes, log);
            }
        }

        // The map class's command buttons: their texts in the map's Units\CommandStrings.txt, their places in its Units\CommandFunc.txt
        // (both added to the imports) and their art in its war3mapSkin.txt (which the game reads by its name, so no import). A file no
        // button sets anything for is left as it was copied.
        private static void WriteCommands(MapProject project, IReadOnlyList<CommandButtonSetting>? commands, List<string> imported, TextWriter log)
        {
            if (commands is not { Count: > 0 })
            {
                return;
            }

            foreach (var written in new[] { CommandStrings.Write(project, commands, log), CommandFunc.Write(project, commands, log) })
            {
                if (written != null)
                {
                    imported.Add(written);
                }
            }

            CommandSkin.Write(project, commands, log);
        }

        // The w3e is copied as it is unless the map class changed it: added tiles to its list (decision 283), or changed corners or
        // the cliff list with its Cliffs; then War3Net writes it, which keeps every corner's bytes. The wpm is written only when Cliffs
        // changed a cell of it.
        private static void WriteGround(MapProject project, War3Net.Build.Map map)
        {
            var staged = Path.Combine(project.StagedFolder, "war3map.w3e");
            if (map.Environment is { } ground && File.Exists(staged))
            {
                MapEnvironment held;
                using (var reader = new BinaryReader(File.OpenRead(staged)))
                {
                    held = reader.ReadMapEnvironment();
                }

                if (!SameGround(held, ground))
                {
                    using var file = map.GetEnvironmentFile()!;
                    using var stream = file.MpqStream;
                    using var written = File.Create(staged);
                    stream.CopyTo(written);
                }
            }

            if (map.PathingMap is { } pathing)
            {
                using var file = map.GetPathingMapFile()!;
                using var stream = file.MpqStream;
                using var written = File.Create(Path.Combine(project.StagedFolder, "war3map.wpm"));
                stream.CopyTo(written);
            }
        }

        // Whether two readings of a ground list the same tiles and cliff types and give every corner the same cliff level, cliff type and flags.
        private static bool SameGround(MapEnvironment held, MapEnvironment ground)
        {
            if (held.TerrainTypes.Count != ground.TerrainTypes.Count || !held.CliffTypes.SequenceEqual(ground.CliffTypes) || held.TerrainTiles.Count != ground.TerrainTiles.Count)
            {
                return false;
            }

            for (var index = 0; index < held.TerrainTiles.Count; index++)
            {
                var a = held.TerrainTiles[index];
                var b = ground.TerrainTiles[index];
                if (a.CliffLevel != b.CliffLevel || a.CliffTexture != b.CliffTexture || a.Flags != b.Flags)
                {
                    return false;
                }
            }

            return true;
        }

        // An icon named BTN or PASBTN gets the grey copy a disabled button shows, unless the map or its assets have one (decision 250).
        // Gives the copies it made.
        private static IReadOnlyCollection<string> WriteGreyCopies(MapProject project, Dictionary<string, string> packed, TextWriter log)
        {
            var madeFrom = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (name, file) in packed)
            {
                var grey = Images.GreyCopyName(name);
                if (grey == null)
                {
                    continue;
                }

                if (madeFrom.TryGetValue(grey, out var first))
                {
                    log.WriteLine($@"warning: assets\{first} and assets\{file} share the grey copy {grey}, as the game finds it by the file name alone; it is made from assets\{first}");
                    continue;
                }

                if (File.Exists(Path.Combine(project.StagedFolder, grey)))
                {
                    continue;
                }

                try
                {
                    Images.WriteGreyCopy(Path.Combine(project.AssetsFolder, file), Path.Combine(project.StagedFolder, grey), $@"assets\{file}");
                    madeFrom[grey] = file;
                }
                catch (BuildException failure)
                {
                    log.WriteLine($"warning: {failure.Message}");
                }
            }

            return madeFrom.Keys;
        }

        // War3Net packs a file under a hash of its name's UTF-16 letters, and Storm, the game's archive reader, hashes the name's bytes:
        // the two agree on ASCII only. From U+0200 War3Net cannot pack the name at all. A name is named once, at its first such letter.
        private static void CheckNames(string folderName, IEnumerable<string> files, DataMistakes mistakes)
        {
            foreach (var file in files)
            {
                foreach (var letter in file.EnumerateRunes())
                {
                    if (letter.Value < ' ' || letter.Value > '~')
                    {
                        mistakes.Of($@"{folderName}\{file}").Add(0, $@"{folderName}\{file} has ""{letter}"" in its name; a file in the map must be named with ASCII characters only, so rename it");
                        break;
                    }
                }
            }
        }

        private static IEnumerable<string> RelativeFiles(string folder)
        {
            return Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
                .Select(file => Path.GetRelativePath(folder, file))
                .OrderBy(file => file, StringComparer.Ordinal);
        }

        private static void Copy(string fromFolder, string relative, string toFolder)
        {
            var target = Path.Combine(toFolder, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(Path.Combine(fromFolder, relative), target, true);
        }
    }
}
