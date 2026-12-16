namespace Moonwell.Build.Tests
{
    /// <summary>
    /// How long each test class takes, in seconds, for <see cref="Shard"/> to deal the classes into slices of about the same length. The
    /// numbers are the summed durations of a class's tests from a <c>--logger trx</c> run of the slices on one machine
    /// (<c>MOONWELL_SHARD=k/6 dotnet test tests/Moonwell.Build.Tests -- RunConfiguration.MaxCpuCount=1 xUnit.MaxParallelThreads=2</c>,
    /// no game install, so the tests that need one count as skipped, as on GitHub); they need to be about right, not exact. A class
    /// left out counts <see cref="DefaultWeight"/> until it has an entry, and <c>BuildShardsTests</c> passes and names it in its output.
    /// </summary>
    internal static class ShardWeights
    {
        /// <summary>What a class with no entry counts as, in seconds.</summary>
        public const int DefaultWeight = 20;

        /// <summary>The collection whose classes run one at a time after the others; every other collection runs two at a time, so its classes count for half.</summary>
        public const string AloneCollection = "Builds alone";

        /// <summary>The weight of a class, by its full name.</summary>
        public static readonly IReadOnlyDictionary<string, int> Table = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            // Measured.
            ["Moonwell.Build.Tests.ObjectBuildTests"] = 696,
            ["Moonwell.Build.Tests.DeclarationsTests"] = 294,
            ["Moonwell.Build.Tests.LuaCompilerTests"] = 279,
            ["Moonwell.Build.Tests.PackageTests"] = 249,
            ["Moonwell.Build.Tests.AreasInputBuildTests"] = 224,
            ["Moonwell.Build.Tests.CliTests"] = 171,
            ["Moonwell.Build.Tests.PhysicsBuildTests"] = 169,
            ["Moonwell.Build.Tests.LibraryBuildTests"] = 138,
            ["Moonwell.Build.Tests.ObjectChecksBuildTests"] = 107,
            ["Moonwell.Build.Tests.CommandStringsTests"] = 104,
            ["Moonwell.Build.Tests.MapSetupTests"] = 90,
            ["Moonwell.Build.Tests.PlacedBuildTests"] = 85,
            ["Moonwell.Build.Tests.DebugBuildTests"] = 59,
            ["Moonwell.Build.Tests.LuaLoadTests"] = 55,
            ["Moonwell.Build.Tests.TerrainBuildTests"] = 53,
            ["Moonwell.Build.Tests.TerrainImportTests"] = 53,
            ["Moonwell.Build.Tests.ObjectFilesTests"] = 49,
            ["Moonwell.Build.Tests.CultureTests"] = 48,
            ["Moonwell.Build.Tests.LuaLibrariesTests"] = 48,
            ["Moonwell.Build.Tests.SilencedTests"] = 48,
            ["Moonwell.Build.Tests.PathingBuildTests"] = 47,
            ["Moonwell.Build.Tests.MathsBuildTests"] = 37,
            ["Moonwell.Build.Tests.StatsBuildTests"] = 36,
            ["Moonwell.Build.Tests.FileStoreBuildTests"] = 34,
            ["Moonwell.Build.Tests.OldMapImportTests"] = 33,
            ["Moonwell.Build.Tests.MapSettingsTests"] = 32,
            ["Moonwell.Build.Tests.TileListBuildTests"] = 31,
            ["Moonwell.Build.Tests.BonusAbilitiesBuildTests"] = 29,
            ["Moonwell.Build.Tests.OrdersBuildTests"] = 29,
            ["Moonwell.Build.Tests.OrdersByTests"] = 1,
            ["Moonwell.Build.Tests.SelectionBuildTests"] = 28,
            ["Moonwell.Build.Tests.CommandButtonPlacesTests"] = 25,
            ["Moonwell.Build.Tests.SummonsBuildTests"] = 24,
            ["Moonwell.Build.Tests.DamageBuildTests"] = 23,
            ["Moonwell.Build.Tests.TooltipBuildTests"] = 23,
            ["Moonwell.Build.Tests.LoadingScreenTests"] = 22,
            ["Moonwell.Build.Tests.DefaultCultureTests"] = 21,
            ["Moonwell.Build.Tests.SpendingBuildTests"] = 20,
            ["Moonwell.Build.Tests.DataWriterTests"] = 19,
            ["Moonwell.Build.Tests.PoolBuildTests"] = 19,
            ["Moonwell.Build.Tests.BuildTimeCodeTests"] = 18,
            ["Moonwell.Build.Tests.SpellsBuildTests"] = 16,
            ["Moonwell.Build.Tests.TransportBuildTests"] = 16,
            ["Moonwell.Build.Tests.ConstructionBuildTests"] = 16,
            ["Moonwell.Build.Tests.ObjectLuaTests"] = 15,
            ["Moonwell.Build.Tests.StageTests"] = 13,
            ["Moonwell.Build.Tests.MinimapPictureTests"] = 12,
            ["Moonwell.Build.Tests.ScriptLibrariesTests"] = 10,
            ["Moonwell.Build.Tests.ProcgenBuildTests"] = 9,
            ["Moonwell.Build.Tests.DestructablesBuildTests"] = 8,
            ["Moonwell.Build.Tests.ErrorShapesTests"] = 8,
            ["Moonwell.Build.Tests.MapResizeTests"] = 7,
            ["Moonwell.Build.Tests.MapSceneryTests"] = 7,
            ["Moonwell.Build.Tests.MouseMovesTests"] = 7,
            ["Moonwell.Build.Tests.ObjectImportRulesTests"] = 7,
            ["Moonwell.Build.Tests.GameStandInTests"] = 6,
            ["Moonwell.Build.Tests.EncryptedFilesTests"] = 5,
            ["Moonwell.Build.Tests.CustomLightTests"] = 4,
            ["Moonwell.Build.Tests.DeclarationsReferencesTests"] = 3,
            ["Moonwell.Build.Tests.GameRunConsoleTests"] = 3,
            ["Moonwell.Build.Tests.MultiplayerTests"] = 3,
            ["Moonwell.Build.Tests.ObjectIdsTests"] = 2,
            ["Moonwell.Build.Tests.AbilityTargetsTests"] = 1,
            ["Moonwell.Build.Tests.AbilityTargetsUseTests"] = 1,
            ["Moonwell.Build.Tests.ArchiveTests"] = 1,
            ["Moonwell.Build.Tests.AssetChecksBuildTests"] = 1,
            ["Moonwell.Build.Tests.BuffWatchTests"] = 1,
            ["Moonwell.Build.Tests.BuildCollectionsTests"] = 1,
            ["Moonwell.Build.Tests.BuildStepsTests"] = 1,
            ["Moonwell.Build.Tests.CellsTests"] = 1,
            ["Moonwell.Build.Tests.CompiledFilesTests"] = 1,
            ["Moonwell.Build.Tests.CooldownSweepTests"] = 1,
            ["Moonwell.Build.Tests.DoodadLightTests"] = 1,
            ["Moonwell.Build.Tests.DotnetBuildTests"] = 1,
            ["Moonwell.Build.Tests.DummyTypeTests"] = 1,
            ["Moonwell.Build.Tests.ErrorLinesTests"] = 1,
            ["Moonwell.Build.Tests.GameDayTests"] = 1,
            ["Moonwell.Build.Tests.GameRunCaptureTests"] = 1,
            ["Moonwell.Build.Tests.GameRunScreenshotTests"] = 1,
            ["Moonwell.Build.Tests.GameRunTests"] = 1,
            ["Moonwell.Build.Tests.HeroExperienceTests"] = 1,
            ["Moonwell.Build.Tests.KillExperienceTests"] = 1,
            ["Moonwell.Build.Tests.LeftOutClassesTests"] = 1,
            ["Moonwell.Build.Tests.LineMarksTests"] = 1,
            ["Moonwell.Build.Tests.LineTableTests"] = 1,
            ["Moonwell.Build.Tests.LocalGuardTests"] = 1,
            ["Moonwell.Build.Tests.LookFilesTests"] = 1,
            ["Moonwell.Build.Tests.LoopGuardTests"] = 1,
            ["Moonwell.Build.Tests.MapCliffsTests"] = 1,
            ["Moonwell.Build.Tests.MapHeightTests"] = 1,
            ["Moonwell.Build.Tests.MapProjectTests"] = 1,
            ["Moonwell.Build.Tests.ModelFilesTests"] = 1,
            ["Moonwell.Build.Tests.PathingTypesUseTests"] = 1,
            ["Moonwell.Build.Tests.PinnedVersionTests"] = 1,
            ["Moonwell.Build.Tests.PlaceNamesTests"] = 1,
            ["Moonwell.Build.Tests.PlaceWriterTests"] = 1,
            ["Moonwell.Build.Tests.PlacedWriterTests"] = 1,
            ["Moonwell.Build.Tests.PreferencesTests"] = 1,
            ["Moonwell.Build.Tests.GameRunWindowTests"] = 1,
            ["Moonwell.Build.Tests.RegistryWriterTests"] = 1,
            ["Moonwell.Build.Tests.SaveRecordTests"] = 1,
            ["Moonwell.Build.Tests.SayTests"] = 1,
            ["Moonwell.Build.Tests.ScriptTrimTests"] = 1,
            ["Moonwell.Build.Tests.StockAssetsTests"] = 1,
            ["Moonwell.Build.Tests.StockLooksBuildTests"] = 30,
            ["Moonwell.Build.Tests.TerrainWriterTests"] = 1,
            ["Moonwell.Build.Tests.ToolViewTests"] = 1,
            ["Moonwell.Build.Tests.UnitTrainsTests"] = 1,
            ["Moonwell.Build.Tests.UprightModelTests"] = 1,
            ["Moonwell.Build.Tests.WidgetLayoutTests"] = 1,

            // Estimated: these classes were not measured; their sum is the 7 minutes the sixth slice took on GitHub, less its set-up and scaled to this machine's times.
            ["Moonwell.Build.Tests.RawSetLuaTests"] = 15, // added after the measuring; one compiled fixture, as ObjectLuaTests has
            ["Moonwell.Build.Tests.MapResizeBorderTests"] = 7, // added after the measuring; the same kind of tests as MapResizeTests
            ["Moonwell.Build.Tests.ObjectBytesTests"] = 60, // added after the measuring; a build of the template and the shared builds of five fixtures
            ["Moonwell.Build.Tests.ObjectMigrationBuildTests"] = 25, // measured: 23 seconds for a migration run and a build of the template
            ["Moonwell.Build.Tests.GameAtBuildTests"] = 150,
            ["Moonwell.Build.Tests.LineMarksLuaTests"] = 100,
            ["Moonwell.Build.Tests.ObjectImportTests"] = 80,
            ["Moonwell.Build.Tests.AuditObjectBuildTests"] = 60,
            ["Moonwell.Build.Tests.NameClashTests"] = 50,
            ["Moonwell.Build.Tests.InteractionsBuildTests"] = 40,
            ["Moonwell.Build.Tests.SaveBuildTests"] = 25,
            ["Moonwell.Build.Tests.LookFilesBuildTests"] = 20,
            ["Moonwell.Build.Tests.FramesTocTests"] = 15,
            ["Moonwell.Build.Tests.MapMiscTests"] = 15,
            ["Moonwell.Build.Tests.ObjectLuaInitTests"] = 10,
            ["Moonwell.Build.Tests.BuildTimeBuildTests"] = 5,
            ["Moonwell.Build.Tests.DummyBuildTests"] = 5,
            ["Moonwell.Build.Tests.GameScriptsTests"] = 5,
            ["Moonwell.Build.Tests.RealTimeBuildTests"] = 5,
            ["Moonwell.Build.Tests.TerrainDdsTests"] = 5,
            ["Moonwell.Build.Tests.BuildShardsTests"] = 1,
            ["Moonwell.Build.Tests.PreferencesLockTests"] = 1,
        };

        /// <summary>The cost of a class in a slice: the weight, halved when its collection runs beside another.</summary>
        public static double Cost(string className, bool alone)
        {
            var weight = Table.TryGetValue(className, out var known) ? known : DefaultWeight;
            return alone ? weight : weight / 2.0;
        }
    }
}
