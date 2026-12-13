using System.Globalization;

namespace Moonwell.Build
{
    /// <summary>Builds a map project into a map archive.</summary>
    public static class MapBuild
    {
        /// <summary>The damage package's assembly: a map that references it gets it installed by its Main.</summary>
        private const string DamageAssemblyName = "Moonwell.Damage";

        /// <summary>The interactions package's assembly: a map that references it gets the table of its tree types in its object Lua.</summary>
        private const string InteractionsAssemblyName = "Moonwell.Interactions";

        /// <summary>The terrain package's assembly: a map that references it gets its grid written from <c>war3map.w3e</c> and installed by its Main.</summary>
        private const string TerrainAssemblyName = "Moonwell.Terrain";

        /// <summary>The areas package's assembly: a map that references it gets its World Editor regions written from <c>war3map.w3r</c>, their names in its code checked, and the package installed by its Main.</summary>
        private const string AreasAssemblyName = "Moonwell.Areas";

        /// <summary>The input package's assembly: a map that references it gets World Editor's cameras written from <c>war3map.w3c</c>, their names in its code checked, and the package installed by its Main, listening for the mouse only when the code names <c>Mouse</c> or <c>IMouseWatch</c>, and for its moves only when the code needs them.</summary>
        private const string InputAssemblyName = "Moonwell.Input";

        /// <summary>The frames package's assembly: a map that references it gets the package installed, which makes no frame until the map adds one.</summary>
        private const string FramesAssemblyName = "Moonwell.Frames";

        private const string KitAssemblyName = "Moonwell.Kit";

        /// <summary>The physics package's assembly: a map that references it gets its placed bridges written from <c>war3map.doo</c> and installed by its Main.</summary>
        private const string PhysicsAssemblyName = "Moonwell.Physics";
        private const string PathingAssemblyName = "Moonwell.Pathing";

        /// <summary>The AI package's assembly: a map that references it gets the package installed by its Main, which in a development build adds its tools to the debug mode before the first brain.</summary>
        private const string AIAssemblyName = "Moonwell.AI";

        /// <summary>Runs every step of the build, in order.</summary>
        /// <param name="path">A project folder, or the path of its <c>.csproj</c> file.</param>
        /// <param name="options">What kind of build to make.</param>
        /// <param name="log">Where the build's progress, notes and <c>dotnet build</c> output go.</param>
        /// <returns>The full path of the map archive.</returns>
        /// <exception cref="BuildException">A step failed in a way the modder can act on.</exception>
        public static string Run(string path, BuildOptions options, TextWriter log)
        {
            // The map's own C# that runs here (a tooltip's formula) and CSharp.lua (a negative constant) write numbers in the
            // current culture, and the game reads them as the invariant culture writes them: 37.5 and -1, not a Swedish 37,5
            // and its minus sign U+2212. The current culture flows with the build's execution context into the tasks and
            // threads it starts, and no further: the process's defaults are left alone, so builds running side by side in one
            // process do not undo each other's. The caller gets its cultures back.
            var culture = CultureInfo.CurrentCulture;
            var uiCulture = CultureInfo.CurrentUICulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            try
            {
                return Build(path, options, log);
            }
            finally
            {
                CultureInfo.CurrentCulture = culture;
                CultureInfo.CurrentUICulture = uiCulture;
            }
        }

        private static string Build(string path, BuildOptions options, TextWriter log)
        {
            var project = MapProject.Find(path);
            project.CheckNoMapInside();
            log.WriteLine($"moonwell: {project.Name} ({(options.Release ? "release" : "development")} build)");
            using var held = BuildLock.Take(project, log);

            // Placed and the Lua libraries' bindings are written before the compile, as the map's code names their members; the literal
            // names are checked first.
            var placed = PlacedWriter.Read(project);
            PlacedWriter.Write(project, placed, options.Release);
            PlaceNames.Check(project, "Unit.Named", PlacedWriter.UnitNames(placed), "placed unit");
            PlaceNames.Check(project, "Item.Named", PlacedWriter.ItemNames(placed), "placed item");
            PlaceNames.Check(project, "Destructable.Named", PlacedWriter.DestructableNames(project, placed), "placed destructable");
            PlaceNames.Check(project, "PlacedSound.Named", PlacedWriter.SoundNames(placed), "sound");

            // The map's own build code runs before its game code compiles: what it gives is written into Data with the files in data\.
            BuildTimeCode.Run(project, options, log);

            // Data and the looks' and models' names are written before the compile too, from the CSV and JSON files in data\ and the .looks.csv and .models.csv files in assets\.
            // Every mistake of every one of those files is found before the build stops, so one build reports them all.
            var mistakes = new DataMistakes();
            DataWriter.Write(project, mistakes);
            LookFiles.WriteNames(project, mistakes);
            ModelFiles.WriteNames(project, mistakes);
            mistakes.ThrowIfAny();
            LuaLibraries.WriteBindings(project);

            options.Step?.Invoke("Compile C#");
            var targetPath = DotnetBuild.Run(project, options.Release, log);
            PackageSources.Check(project, options.PackageVersion ?? PackageSources.ToolVersion);
            var settings = MapSettingsReader.Read(targetPath, project);
            var map = SourceMap.Open(project, settings, log);

            // A ready-made stat whose effect is the stats package's does nothing without it.
            StatsPackage.Check(targetPath);

            // The reference decides, not a Moonwell.Objects.dll an earlier build left beside the assembly. The pathing package's
            // helper units are object data, so a map that uses it takes this path too.
            IReadOnlyList<DeclaredObject> objects = Array.Empty<DeclaredObject>();
            var standardForChecks = StandardData.Empty;
            string? setForChecks = null;
            if (Declarations.UsesObjects(targetPath) || FileStore.ReferencesObjects(targetPath) || Declarations.Needs(targetPath, PathingAssemblyName))
            {
                var objectsDll = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(targetPath))!, Declarations.ObjectsAssemblyName + ".dll");
                (objects, standardForChecks, setForChecks) = BuildWithObjects(project, settings, map, targetPath, objectsDll, options, log);
            }
            else
            {
                BuildWithoutObjects(project, settings, map, targetPath, options, log);
            }

            if (Declarations.Needs(targetPath, FramesAssemblyName))
            {
                StageWith(project, () => FramesToc.Write(project.StagedFolder, project.AssetsFolder, Declarations.Needs(targetPath, KitAssemblyName)));
            }

            AssetChecks.Run(project, targetPath, objects, log, standardForChecks, setForChecks);

            var archivePath = string.IsNullOrWhiteSpace(options.Output) ? project.ArchivePath : Path.GetFullPath(options.Output);
            try
            {
                Archive.Pack(project.StagedFolder, archivePath);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                throw CannotWrite(project, archivePath, error);
            }

            Silenced.Report(project, targetPath, log);
            var shown = string.IsNullOrWhiteSpace(options.Output) ? $@"build\{project.Name}.w3x" : options.Output;
            log.WriteLine($"moonwell: built {shown}");
            return archivePath;
        }

        // The map uses Moonwell.Objects: its declarations, ids, Lua, registry and object files are part of the build; gives the declared objects.
        private static (IReadOnlyList<DeclaredObject> Objects, StandardData Standard, string? Set) BuildWithObjects(
            MapProject project,
            MapSettings settings,
            War3Net.Build.Map map,
            string targetPath,
            string objectsDll,
            BuildOptions options,
            TextWriter log)
        {
            options.Step?.Invoke("Read objects");
            var data = GameData.Of(settings.DataSet, settings.DataVersion);
            var standard = StandardData.Read(objectsDll);
            var declarations = Declarations.Read(targetPath, project, standard, data.ValueSet);
            HeroBonusWriter.Write(project, declarations.Bonus);
            BalanceCheck.Run(declarations, standard, data);

            var sourceMapIds = MapObjectIds.Defined(project);
            var ids = ObjectIds.Assign(declarations.Objects, standard.AllIds(), sourceMapIds, (kind, id) => standard.IsMissingOfKind(kind, id, data.ExistenceSet), standard.SlotClashOf);
            var declaredIds = ids.Values.ToHashSet(StringComparer.Ordinal);
            var namedIds = MapObjectIds.NamedByKept(project, declaredIds).Union(MapObjectIds.NamedByOldScript(project, declaredIds)).ToHashSet(StringComparer.Ordinal);
            ObjectChecks.Run(
                declarations,
                ids,
                standard,
                data.ValueSet,
                sourceMapIds,
                PlacedIds(map),
                ObjectChecks.Read(targetPath),
                log,
                namedIds,
                !options.CheckUnused && OldMapImport.OldScriptIsHidden(project));
            var experience = MapMisc.ReadExperience(MapMisc.FolderOf(project), ReferenceEquals(standard, StandardData.Empty) ? HeroExperience.Standard : standard.Experience(data.ValueSet));
            var day = MapMisc.ReadDay(MapMisc.FolderOf(project), GameDay.Standard);
            var installs = Installs(project, map, targetPath, BridgeWriter.Declared(declarations.Objects, ids), standard.AllIds(), experience, day, settings, log);
            installs.AddRange(FileStore.Installs(targetPath, settings, project));
            installs.AddRange(SaveCodecWriter.Write(targetPath, project, settings));
            var pathing = Declarations.Needs(targetPath, PathingAssemblyName);
            if (pathing)
            {
                installs.Add(PathingTypes.Install);

                // A map that asks a unit type's size or movement by its id gets the table of them (decision 396).
                if (PathingTypes.TypesUsedBy(targetPath))
                {
                    installs.Add(PathingTypes.TypesInstall(PathingTypes.Table(standard, data, project.MapFolder, declarations.Objects, ids)));
                }

                // A map that asks where a building fits gets the buildings' cells and placement rules (J60).
                if (BuildingTypes.UsedBy(targetPath))
                {
                    installs.Add(BuildingTypes.Install(BuildingTypes.Table(standard, data, project, declarations.Objects, ids, declarations.StandardClassIds)));
                }
            }

            var named = PlacedIds(map).Concat(declarations.StandardClassIds.Values).Concat(declarations.Used.Select(used => used.StandardId).OfType<string>());
            var rounds = Rounds(project, declarations.Objects, named, log);
            installs.AddRange(LookFiles.Installs(rounds));
            EntryWriter.Write(project, settings, true, installs, Loading(targetPath));

            // A map whose code casts with a dummy gets the dummy's type in its object files, kept free of its own ids; one whose
            // code uses player files gets the store ability that reads them back.
            var casts = DummyType.UsedBy(targetPath);
            var written = declarations.Objects;
            var writtenIds = ids;
            var casterDummy = settings.CasterDummy.Length == 0 ? null : settings.CasterDummy;
            if (casterDummy != null)
            {
                DummyType.CheckCaster(casterDummy, ids, sourceMapIds, standard.Ids("unit"));
            }

            if (casts && casterDummy == null)
            {
                DummyType.Check(ids, sourceMapIds);
                written = written.Append(DummyType.Object).ToList();
                writtenIds = new Dictionary<string, string>(writtenIds) { [DummyType.ClassName] = DummyType.Id };
            }

            if (FileStore.UsedBy(targetPath))
            {
                FileStore.Check(ids, sourceMapIds);
                written = written.Append(FileStore.Object).ToList();
                writtenIds = new Dictionary<string, string>(writtenIds) { [FileStore.ClassName] = FileStore.Id };
            }

            // A map that uses the pathing package gets its hidden helper units, one type for each square and movement.
            if (pathing)
            {
                PathingTypes.Check(ids, sourceMapIds);
                written = written.Concat(PathingTypes.Objects).ToList();
                var withHelpers = new Dictionary<string, string>(writtenIds);
                foreach (var helper in PathingTypes.Objects)
                {
                    withHelpers[helper.ClassName] = helper.PinnedId!;
                }

                writtenIds = withHelpers;
            }

            if (BonusAbilities.UsedBy(targetPath))
            {
                BonusAbilities.Check(ids, sourceMapIds);
                written = written.Concat(BonusAbilities.Objects).ToList();
                var withBonuses = new Dictionary<string, string>(writtenIds);
                foreach (var bonus in BonusAbilities.Objects)
                {
                    withBonuses[bonus.ClassName] = bonus.PinnedId!;
                }

                writtenIds = withBonuses;
            }

            // A map whose code asks an ability's targets gets each list, which the natives cannot read; the source map's
            // abilities are read for every map, as its copies of Channel are registered whether or not it casts.
            var targeting = AbilityTargets.UsedBy(targetPath);
            var mapAbilities = DummyType.MapAbilities(project.MapFolder);
            var watch = BuffWatch.Lines(declarations.Objects, ids, declarations.StandardClassIds, BuffWatch.StandardLists(standard, data.ValueSet, declarations.Objects))
                .Concat(BuffWatch.IconLines(declarations.Objects, standard, data.ValueSet))
                .Concat(DummyType.Lines(casts, declarations.Used, declarations.Objects, ids, declarations.StandardClassIds, standard, data.ValueSet, mapAbilities, casterDummy))
                .Concat(AbilityTargets.Lines(targeting, declarations.Used, declarations.Objects, ids, standard, data.ValueSet, mapAbilities))
                .Concat(DummyType.ChannelLines(declarations.Objects, ids, mapAbilities))
                .Concat(DummyType.OrderLines(DummyType.OrdersBy(targetPath), declarations.Used, declarations.Objects, ids, standard, data.ValueSet, mapAbilities))
                .Concat(UnitTrains.Lines(UnitTrains.UsedBy(targetPath), standard, data, project, declarations.Objects, ids, declarations.StandardClassIds))
                .ToList();
            foreach (var warning in declarations.Warnings ?? Array.Empty<string>())
            {
                log.WriteLine(warning);
            }

            RegistryWriter.Write(project, declarations.Used, declarations.Objects, ids, watch);
            options.Step?.Invoke("Compile to Lua");
            LuaCompiler.Compile(project, map, targetPath, options.Release, declarations, ids, standard, data.ValueSet, ReadsTrees(targetPath), log, settings.OrderedDictionaries);
            options.Step?.Invoke("Pack the map");
            // A map that declares nothing and needs nothing written (it only names standard classes) leaves the source map's object files as they are.
            var stock = StockAssets.Of(settings.StockAssets, data.ValueSet, settings.TypeName);
            using var classicFiles = stock == null ? null : OpenClassicFiles(log);
            if (stock != null && classicFiles != null)
            {
                stock = stock with { Holds = StockAssets.ClassicHolds(classicFiles) };
            }

            if (written.Count == 0 && stock == null)
            {
                StageWith(project, () => Stage.WriteWithoutObjects(project, map, log, rounds, settings.LoadingScreen, settings.Commands, settings.MinimapPicture, settings.TerrainDds, settings.CooldownScale));
            }
            else
            {
                StageWith(project, () => Stage.Write(project, map, written, writtenIds, declarations.StandardClassIds, standard, log, rounds, settings.LoadingScreen, settings.Commands, settings.MinimapPicture, settings.TerrainDds, settings.CooldownScale, stock));
            }

            return (declarations.Objects, standard, data.ValueSet);
        }

        // The icons' round copies the looks tables ask for; the game's tables are read only for a row of every object's icons.
        private static List<LookFiles.RoundCopy> Rounds(MapProject project, IReadOnlyList<DeclaredObject> declared, IEnumerable<string> named, TextWriter log)
        {
            return LookFiles.Rounds(
                project,
                game =>
                {
                    using var tables = Moonwell.GameData.GameTables.OpenInstall(game);
                    return ObjectIcons.Of(tables, project.MapFolder, declared, named);
                },
                log);
        }

        // Whether the map reads the table of tree types: its code calls Destructable.IsTree, or it references the interactions
        // package, whose Find.ClosestTree calls it.
        private static bool ReadsTrees(string targetPath)
        {
            return Declarations.References(targetPath, InteractionsAssemblyName) || PlacedWriter.Calls(targetPath, "Destructable", "IsTree");
        }

        // The ids of the units, items, destructables and doodads placed on the map in World Editor.
        private static IReadOnlySet<string> PlacedIds(War3Net.Build.Map map)
        {
            var units = map.Units?.Units.Select(placed => placed.TypeId) ?? Enumerable.Empty<int>();
            var doodads = map.Doodads?.Doodads.Select(placed => placed.TypeId) ?? Enumerable.Empty<int>();
            return units.Concat(doodads).Select(Moonwell.MapFiles.Rawcodes.TextOf).ToHashSet(StringComparer.Ordinal);
        }

        // The map does not reference Moonwell.Objects: its own object files are used as they are.
        private static void BuildWithoutObjects(MapProject project, MapSettings settings, War3Net.Build.Map map, string targetPath, BuildOptions options, TextWriter log)
        {
            // A registry or stubs left by an earlier build would not compile any more.
            var registry = Path.Combine(project.GeneratedFolder, "ObjectRegistry.g.cs");
            if (File.Exists(registry))
            {
                File.Delete(registry);
            }

            ObjectStubs.Delete(project);
            SaveCodecWriter.Delete(project);
            HeroBonusWriter.Delete(project);

            // The table of tree types is made from the standard destructable data, which only Moonwell.Objects carries.
            if (ReadsTrees(targetPath))
            {
                log.WriteLine("warning: the map calls IsTree or uses Moonwell.Interactions without Moonwell.Objects: IsTree needs Moonwell.Objects (its standard data makes the table of tree types), so it is false for every destructable and Find.ClosestTree finds none");
            }

            // An unset unit scale outside Local.For reads the type's value in the standard data, which only Moonwell.Objects carries.
            if (Declarations.ReferencesMember(targetPath, "Moonwell", "Unit", "get_Scale"))
            {
                log.WriteLine("warning: the map reads Unit.Scale without Moonwell.Objects: a unit's scale that the map has not set reads 1 on every machine, as the standard data that holds each type's scale only Moonwell.Objects carries");
            }

            // The Classic paths come from the standard data, which only Moonwell.Objects carries.
            if (settings.StockAssets != 0)
            {
                throw new BuildException($"{settings.TypeName}.StockAssets needs Moonwell.Objects: its standard data holds the models' paths");
            }

            // Player files are read back through the store ability, which only the object files Moonwell.Objects writes can hold.
            FileStore.CheckWithoutObjects(targetPath);

            // Damage, armor and attack speed go through bonus abilities, which likewise only those object files can hold.
            BonusAbilities.CheckWithoutObjects(targetPath);

            // Without the standard data the map's own constants still count, over the standard ones the runtime has.
            var experience = MapMisc.ReadExperience(MapMisc.FolderOf(project), HeroExperience.Standard);
            var day = MapMisc.ReadDay(MapMisc.FolderOf(project), GameDay.Standard);
            var installs = Installs(project, map, targetPath, new List<BridgeWriter.OwnType>(), null, experience, day, settings, log);
            var rounds = Rounds(project, Array.Empty<DeclaredObject>(), PlacedIds(map), log);
            installs.AddRange(LookFiles.Installs(rounds));
            EntryWriter.Write(project, settings, false, installs, Loading(targetPath));
            options.Step?.Invoke("Compile to Lua");
            LuaCompiler.Compile(project, map, targetPath, options.Release, log, settings.OrderedDictionaries);
            options.Step?.Invoke("Pack the map");
            StageWith(project, () => Stage.WriteWithoutObjects(project, map, log, rounds, settings.LoadingScreen, settings.Commands, settings.MinimapPicture, settings.TerrainDds, settings.CooldownScale));
        }

        // What the map's Main runs before the runtime starts, while the map loads: the keyboard's registrations, about 6,000 for
        // each person playing (0.1 s each), so the loading screen hides them. InstallKeyboard takes them over in the register step.
        private static List<string> Loading(string targetPath)
        {
            var loading = new List<string>();
            if (Declarations.Needs(targetPath, InputAssemblyName) && NamesKeyboard(targetPath))
            {
                loading.Add("global::Moonwell.InputSystem.RegisterKeys();");
            }

            // The first person's date goes out while the map loads, and the game's start waits for it (decision 174).
            if (Declarations.ReferencesType(targetPath, "Moonwell", "RealTime"))
            {
                loading.Add("global::Moonwell.Runtime.ShareStartDate();");
            }

            // The runtime's start watches every player's gold and lumber, 56 triggers that run on every point order and unit death
            // too, only when told to before it, so the totals count from the first moment.
            if (ReadsSpending(targetPath))
            {
                loading.Add("global::Moonwell.Runtime.WatchSpending();");
            }

            return loading;
        }

        // Whether the map's code names the keyboard, which only then listens to the keys.
        private static bool NamesKeyboard(string targetPath)
        {
            return Declarations.ReferencesType(targetPath, "Moonwell", "Keyboard") || Declarations.ReferencesType(targetPath, "Moonwell", "IKeyWatch");
        }

        // What the map's Main installs before anything registers: the hero experience table and the day's hours when the map's gameplay constants change them, then each package the map or a library of its own references, in this order. The terrain's grid, the
        // areas' regions, the input's cameras and the physics' bridges are written here too, from the map's ground, regions, cameras and
        // placed destructables (with the destructable types the map declares and the standard ids, when it uses Moonwell.Objects),
        // and a file an earlier build wrote is removed when the map no longer uses the package.
        private static List<string> Installs(MapProject project, War3Net.Build.Map map, string targetPath, IReadOnlyList<BridgeWriter.OwnType> declared, IReadOnlySet<string>? standardIds, HeroExperience experience, GameDay day, MapSettings settings, TextWriter log)
        {
            var installs = new List<string>();
            var table = experience.Table();
            if (!table.SequenceEqual(HeroExperience.Standard.Table()))
            {
                installs.Add("global::Moonwell.Runtime.InstallHeroExperience(new int[] { " + string.Join(", ", table.Select(total => total.ToString(CultureInfo.InvariantCulture))) + " });");
            }

            if (ReadsLastOrders(targetPath))
            {
                installs.Add("global::Moonwell.Runtime.ListenForOrders();");
            }

            if (ReadsSelection(targetPath))
            {
                installs.Add("global::Moonwell.Runtime.ListenForSelection();");
            }

            if (ReadsTransports(targetPath))
            {
                installs.Add("global::Moonwell.Runtime.ListenForTransports();");
            }

            if (ReadsConstruction(targetPath))
            {
                installs.Add("global::Moonwell.Runtime.ListenForConstruction();");
            }

            if (ReadsSummons(targetPath))
            {
                installs.Add("global::Moonwell.Runtime.ListenForSummons();");
            }

            if (day != GameDay.Standard)
            {
                installs.Add(day.Install());
            }

            if (day.Warning != null)
            {
                log.WriteLine(day.Warning);
            }

            // The stats package acts on core's stats, which a map's code reaches without naming the package, so its reference counts; it runs on the damage package, installed first.
            var stats = Declarations.Depends(targetPath, StatsPackage.AssemblyName);
            if (stats || Declarations.Needs(targetPath, DamageAssemblyName))
            {
                installs.Add("global::Moonwell.DamageSystem.Install();");
            }

            if (stats)
            {
                installs.Add("global::Moonwell.StatsSystem.Install();");
            }

            var physics = Declarations.Needs(targetPath, PhysicsAssemblyName);
            if (Declarations.Needs(targetPath, TerrainAssemblyName))
            {
                // The fork's W2 fix refuses a map without a war3map.w3e, so there is always one here.
                // The map class's KeepPathing keeps the cells of war3map.wpm as they are after the map class's Cliffs.
                var kept = settings.KeepPathing ? TerrainWriter.ReadPathing(project, map) : null;
                TerrainWriter.Write(project, map.Environment!, kept);
                const string Data = "global::Moonwell.Generated.TerrainData";
                installs.Add($"global::Moonwell.Terrain.Install({Data}.Columns, {Data}.Rows, {Data}.Left, {Data}.Bottom, {Data}.Corners());");
                installs.Add($"global::Moonwell.Terrain.InstallTiles({Data}.Tiles());");
                if (kept != null)
                {
                    installs.Add($"global::Moonwell.Terrain.InstallStartingPathing({Data}.PathingColumns, {Data}.PathingRows, {Data}.StartingPathing());");
                }
            }
            else
            {
                if (settings.KeepPathing)
                {
                    log.WriteLine("note: the map class sets KeepPathing, but the map does not reference Moonwell.Terrain, which reads the kept pathing: none is written");
                }

                TerrainWriter.Delete(project);
            }

            if (Declarations.Needs(targetPath, AreasAssemblyName))
            {
                // A map with no war3map.w3r has no regions: Regions is null, and the arrays are empty.
                PlaceWriter.WriteAreas(project, map.Regions);
                PlaceNames.Check(project, "AreaShape.Region", map.Regions?.Regions.Select(region => region.Name).ToList() ?? new List<string>(), "region");
                installs.Add("global::Moonwell.AreaSystem.Install(global::Moonwell.Generated.AreaData.Names(), global::Moonwell.Generated.AreaData.Rects());");
            }
            else
            {
                PlaceWriter.DeleteAreas(project);
            }

            if (Declarations.Needs(targetPath, InputAssemblyName))
            {
                // A map that references the package but never names Mouse or IMouseWatch registers no mouse event: the package listens
                // only when asked. One that names them listens to presses and releases, and to the moves, synced events 120 to 240 a
                // second for each player moving the mouse, only when its code needs them (NeedsMouseMoves). A map with no war3map.w3c
                // has no cameras: Cameras is null, and the arrays are empty.
                var mouse = Declarations.ReferencesType(targetPath, "Moonwell", "Mouse") || Declarations.ReferencesType(targetPath, "Moonwell", "IMouseWatch");
                var moves = mouse && NeedsMouseMoves(targetPath);
                PlaceWriter.WriteInput(project, map.Cameras, mouse);
                PlaceNames.Check(project, "CameraSetup.Named", map.Cameras?.Cameras.Select(camera => camera.Name).ToList() ?? new List<string>(), "camera");
                installs.Add("global::Moonwell.InputSystem.Install(global::Moonwell.Generated.InputData.Mouse, " + (moves ? "true" : "false") + ", global::Moonwell.Generated.InputData.CameraNames(), global::Moonwell.Generated.InputData.Cameras());");
                // The keyboard listens for every key with every modifier, about 6,000 registrations for each person, so only a map that
                // names it pays for them.
                if (NamesKeyboard(targetPath))
                {
                    installs.Add("global::Moonwell.InputSystem.InstallKeyboard();");
                }
            }
            else
            {
                PlaceWriter.DeleteInput(project);
            }

            if (Declarations.Needs(targetPath, FramesAssemblyName))
            {
                installs.Add("global::Moonwell.FramesSystem.Install();");
            }

            if (Declarations.Needs(targetPath, AIAssemblyName))
            {
                installs.Add("global::Moonwell.AISystem.Install();");
            }

            if (physics)
            {
                // A deck stands on the ground beneath any water at its bridge's place, which the terrain's grid does not keep: the
                // bridges' text carries it.
                BridgeWriter.Write(project, map.Doodads, map.Environment, declared, standardIds, log, settings.SupportedGraphics == 1);
                installs.Add("global::Moonwell.Physics.Install(global::Moonwell.Generated.PhysicsData.Bridges(), global::Moonwell.Generated.PhysicsData.Decks());");
            }
            else
            {
                BridgeWriter.Delete(project);
            }

            return installs;
        }

        /// <summary>
        /// Whether a map's code needs the mouse's move events, read from its built assembly's metadata without loading it: it reads a
        /// mouse's synced position (a member reference to <c>Mouse.X</c>, <c>Y</c>, <c>Position</c> or <c>HasPosition</c>), which only
        /// the moves keep up to date between presses, or it has a method named <c>OnMouseMoved</c>. A press, a release, <c>IsDown</c>,
        /// the cursor and the machine-local reads need none. A read inside a press reaction counts too, as the build cannot tell where
        /// it is read. A library of the map's own counts as its code.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool NeedsMouseMoves(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(ReadsMouseMoves);
        }

        private static bool ReadsMouseMoves(string assemblyPath)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Name) != "Mouse" || metadata.GetString(type.Namespace) != "Moonwell")
                {
                    continue;
                }

                var name = metadata.GetString(member.Name);
                if (name == "get_X" || name == "get_Y" || name == "get_Position" || name == "get_HasPosition")
                {
                    return true;
                }
            }

            foreach (var handle in metadata.MethodDefinitions)
            {
                var name = metadata.GetString(metadata.GetMethodDefinition(handle).Name);
                if (name == "OnMouseMoved" || name.EndsWith(".OnMouseMoved", StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether a map's code reads a unit's last orders (a member reference to <c>Unit.LastOrder</c> or <c>Unit.Reissue</c>), which
        /// only listening for every unit's orders from the start fills: order events come for every order of every unit, so a map
        /// that reads none and writes no order reaction listens to none. A library of the map's own counts as its code.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsLastOrders(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Unit", "get_LastOrder", "Reissue"));
        }

        /// <summary>Whether a map's code reads a unit's summoner or summons (Unit.Summoner or Unit.Summons), which only listening for the game's summons from the start fills. A library of the map's own counts as its code.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsSummons(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Unit", "get_Summoner", "get_Summons"));
        }

        /// <summary>
        /// Whether a map's code reads a player's selection (a member reference to <c>Player.Selection</c>), which only listening
        /// for every player's selections from the start fills (decision 203). A library of the map's own counts as its code.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsSelection(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Player", "get_Selection", "get_Selection"));
        }

        /// <summary>Whether a map's code reads a unit's transport or cargo (Unit.Transport or Unit.Cargo), which only listening for loads and unloads from the start fills (decision 219). A library of the map's own counts as its code.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsTransports(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Unit", "get_Transport", "get_Cargo"));
        }

        /// <summary>Whether a map's code reads whether a unit is under construction (Unit.IsUnderConstruction), which only listening for constructions from the start has right for the map's first building. A library of the map's own counts as its code; no package of Moonwell's reads it.</summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsConstruction(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Unit", "get_IsUnderConstruction", "get_IsUnderConstruction"));
        }

        /// <summary>
        /// Whether a map's code reads what a player spent (Player.GoldSpent or Player.LumberSpent), which only watching every
        /// player's gold and lumber from the start counts. A library of the map's own counts as its code; no package of
        /// Moonwell's reads them.
        /// </summary>
        /// <param name="assemblyPath">The map's built assembly.</param>
        internal static bool ReadsSpending(string assemblyPath)
        {
            return CompiledFiles.MapAssemblies(assemblyPath).Any(path => References(path, "Player", "get_GoldSpent", "get_LumberSpent"));
        }

        /// <summary>Whether an assembly refers to either of two members of a Moonwell class.</summary>
        private static bool References(string assemblyPath, string typeName, string first, string second)
        {
            using var stream = File.OpenRead(assemblyPath);
            using var pe = new System.Reflection.PortableExecutable.PEReader(stream);
            var metadata = System.Reflection.Metadata.PEReaderExtensions.GetMetadataReader(pe);
            foreach (var handle in metadata.MemberReferences)
            {
                var member = metadata.GetMemberReference(handle);
                if (member.Parent.Kind != System.Reflection.Metadata.HandleKind.TypeReference)
                {
                    continue;
                }

                var type = metadata.GetTypeReference((System.Reflection.Metadata.TypeReferenceHandle)member.Parent);
                if (metadata.GetString(type.Name) != typeName || metadata.GetString(type.Namespace) != "Moonwell")
                {
                    continue;
                }

                var name = metadata.GetString(member.Name);
                if (name == first || name == second)
                {
                    return true;
                }
            }

            return false;
        }

        // The game's files, for the paths StockAssets.Classic must not write when the Classic storage lacks them; null with no install (every path is written then, as before).
        private static Moonwell.GameData.GameFiles? OpenClassicFiles(TextWriter log)
        {
            var folder = Moonwell.GameData.GameInstall.Find();
            if (folder == null)
            {
                log.WriteLine("note: no game install was found, so StockAssets.Classic writes every Classic path, whether the game's Classic storage holds it or not");
                return null;
            }

            try
            {
                return Moonwell.GameData.GameFiles.Open(folder);
            }
            catch (Exception failure) when (failure is IOException or InvalidDataException)
            {
                log.WriteLine($"note: the game's files cannot be read ({failure.Message}), so StockAssets.Classic writes every Classic path, whether the game's Classic storage holds it or not");
                return null;
            }
        }

        private static void StageWith(MapProject project, Action stage)
        {
            try
            {
                stage();
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                throw CannotWrite(project, project.StagedFolder, error);
            }
        }

        private static BuildException CannotWrite(MapProject project, string path, Exception error)
        {
            var relative = Path.GetRelativePath(project.Folder, path);
            return new BuildException($"cannot write {relative}: {error.Message} (is the game or World Editor using it?)");
        }
    }
}
