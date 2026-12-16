using Moonwell.MapFiles;

namespace Moonwell.Build
{
    /// <summary>The map's declared objects as the build reads them, for <c>moonwell objects</c> (decision 253).</summary>
    public static class MapObjects
    {
        /// <summary>Builds the map's code and reads its declared objects: each class's name, kind, id and the standard object it is based on, by class name.</summary>
        /// <param name="path">A project folder, or the path of its <c>.csproj</c> file.</param>
        /// <param name="log">Where <c>dotnet build</c>'s output goes.</param>
        /// <returns>The objects; none for a map without Moonwell.Objects.</returns>
        /// <exception cref="BuildException">The project, its code or a declaration fails as it would in a build.</exception>
        public static IReadOnlyList<(string ClassName, string Kind, string Id, string Base)> List(string path, TextWriter log)
        {
            var project = MapProject.Find(path);
            // The build's output is kept from the log, but a failure names its error lines: after moonwell clean the build stops at
            // the generated Data.g.cs that is not there, and "dotnet build failed" alone did not say so.
            var output = new StringWriter();
            string targetPath;
            try
            {
                targetPath = DotnetBuild.Run(project, false, output);
            }
            catch (BuildException failure)
            {
                log.Write(output.ToString());
                var errors = DotnetBuild.ErrorLines(output.ToString().Split('\n'));
                throw errors.Count == 0 ? failure : new BuildException(failure.Message + ":" + Environment.NewLine + string.Join(Environment.NewLine, errors));
            }

            log.Write(output.ToString());
            if (!Declarations.UsesObjects(targetPath))
            {
                return Array.Empty<(string, string, string, string)>();
            }

            var settings = MapSettingsReader.Read(targetPath, project);
            var data = GameData.Of(settings.DataSet, settings.DataVersion, settings.Melee);
            var standard = StandardData.Read(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(targetPath))!, Declarations.ObjectsAssemblyName + ".dll"));
            var declarations = Declarations.Read(targetPath, project, standard, data.ValueSet);
            var ids = ObjectIds.Assign(project, declarations.Objects, standard.AllIds(), MapObjectIds.Defined(project), (kind, id) => standard.IsMissingOfKind(kind, id, data.ExistenceSet), standard.SlotClashOf);
            return declarations.Objects
                .Select(declared => (declared.ClassName, declared.Kind, ids[declared.ClassName], declared.StandardRoot))
                .OrderBy(entry => entry.ClassName, StringComparer.Ordinal)
                .ToList();
        }

        /// <summary>
        /// Builds the map, then writes the built object files into the source map, so that World Editor lists the declared
        /// objects (decision 275), and the files from the assets with the list that names them, so that it shows them (decision 278). No build calls this: decision 4 keeps the build out of the source map. The build has
        /// just merged the source map's own objects in, so they are kept as they are now. Moonwell's own helper objects
        /// are left out, as the build refuses a source map that defines their ids.
        /// </summary>
        /// <param name="path">A project folder, or the path of its <c>.csproj</c> file.</param>
        /// <param name="log">Where the build's output goes.</param>
        /// <param name="step">Told each step of the build as it starts, by name.</param>
        /// <returns>The names of the files written; none when the source map already held every one.</returns>
        /// <exception cref="BuildException">The build fails, or a file cannot be written.</exception>
        public static IReadOnlyList<string> WriteToMap(string path, TextWriter log, Action<string>? step = null)
        {
            MapBuild.Run(path, new BuildOptions { Step = step }, log);
            var project = MapProject.Find(path);

            // The build passed, so a helper's id the source map defines is an object of the map's own, and stays.
            var helpers = PathingTypes.Ids
                .Concat(BonusAbilities.Objects.Select(bonus => bonus.PinnedId!))
                .Append(DummyType.Id)
                .Append(FileStore.Id)
                .Except(MapObjectIds.Defined(project))
                .ToHashSet(StringComparer.Ordinal);

            var written = new List<string>();
            foreach (var kind in Kinds.All)
            {
                foreach (var name in new[] { Kinds.MainName(kind), Kinds.SkinName(kind) })
                {
                    var staged = Path.Combine(project.StagedFolder, name);
                    var target = Path.Combine(project.MapFolder, name);
                    if (!File.Exists(staged))
                    {
                        continue;
                    }

                    // A file with no helper is copied as it is; only one that holds a helper is written anew without it.
                    var bytes = File.ReadAllBytes(staged);
                    var table = SourceObjectFile.Read(staged, kind);
                    var mine = table.Entries.Where(entry => helpers.Contains(SourceObjectFile.IdOf(entry))).ToList();
                    if (mine.Count > 0)
                    {
                        mine.ForEach(entry => table.File.Remove(entry));
                        bytes = table.File.ToBytes();
                    }

                    var exists = File.Exists(target);
                    if (exists ? File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes) : table.IsEmpty)
                    {
                        continue;
                    }

                    Put(project, name, bytes);
                    written.Add(name);
                }
            }

            WriteAssets(project, written);
            return written;
        }

        // The files from assets/ as the build packed them, and the list that names them, so that World Editor shows a placed
        // unit's model and icon (decision 278). The grey copies the build makes are left out: one in the map folder would stop the build
        // making it anew from a changed icon.
        private static void WriteAssets(MapProject project, List<string> written)
        {
            var stagedList = Path.Combine(project.StagedFolder, ImportList.FileName);
            if (!Directory.Exists(project.AssetsFolder) || !File.Exists(stagedList))
            {
                return;
            }

            // An asset the built list does not name replaces a file of the map that is no import (war3map.wts), and stays out.
            var listed = ImportList.Paths(stagedList).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var assets = Directory.GetFiles(project.AssetsFolder, "*", SearchOption.AllDirectories)
                .Select(file => Images.PackedName(Path.GetRelativePath(project.AssetsFolder, file)))
                .Where(listed.Contains)
                .OrderBy(file => file, StringComparer.Ordinal)
                .ToList();
            foreach (var name in assets)
            {
                var bytes = File.ReadAllBytes(Path.Combine(project.StagedFolder, name));
                var target = Path.Combine(project.MapFolder, name);
                if (!File.Exists(target) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
                {
                    Put(project, name, bytes);
                    written.Add(name);
                }
            }

            var list = Path.Combine(project.MapFolder, ImportList.FileName);
            var before = File.Exists(list) ? File.ReadAllBytes(list) : null;
            try
            {
                ImportList.Write(project.MapFolder, assets);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                throw new BuildException($@"cannot write {project.MapName}\{ImportList.FileName}: {failure.Message} (is World Editor using it?)");
            }

            if (File.Exists(list) && (before == null || !before.AsSpan().SequenceEqual(File.ReadAllBytes(list))))
            {
                written.Add(ImportList.FileName);
            }
        }

        private static void Put(MapProject project, string name, byte[] bytes)
        {
            try
            {
                var target = Path.Combine(project.MapFolder, name);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.WriteAllBytes(target, bytes);
            }
            catch (Exception failure) when (failure is IOException or UnauthorizedAccessException)
            {
                throw new BuildException($@"cannot write {project.MapName}\{name}: {failure.Message} (is World Editor using it?)");
            }
        }
    }
}
