using Moonwell.GameData;

namespace Moonwell.Generator.Tests;

/// <summary>
/// Reads the Warcraft III install on this computer (MOONWELL_WAR3, else the usual folder); without one the tests that
/// need it are skipped.
/// </summary>
public sealed class InstallTests : IClassFixture<InstallTests.Install>
{
    private readonly Install _install;

    public InstallTests(Install install)
    {
        _install = install;
    }

    [Theory]
    [InlineData("units/unitdata.slk", "War3.w3mod:units/unitdata.slk")]
    [InlineData("_balance/custom_v1.w3mod/units/unitdata.slk", "War3.w3mod:_balance/custom_v1.w3mod:units/unitdata.slk")]
    [InlineData("_locales/enus.w3mod/ui/worldeditstrings.txt", "War3.w3mod:_locales/enus.w3mod:ui/worldeditstrings.txt")]
    [InlineData("_balance/melee_v0.w3mod", "War3.w3mod:_balance/melee_v0.w3mod")]
    public void an_export_path_is_the_storage_path_with_each_module_ended_by_a_colon(string export, string storage)
    {
        Assert.Equal(storage, StorageFiles.StoragePath(export));
    }

    [Fact]
    public void paths_are_written_the_ways_object_data_writes_them()
    {
        Assert.Equal("units/human/Peasant/Peasant", GameFiles.Normalized(@" \units\human\Peasant\Peasant "));
        Assert.Equal("Textures/x.dds", GameFiles.Normalized("War3.w3mod:Textures/x.dds"));
    }

    [Fact]
    public void an_export_has_no_build_and_is_in_english()
    {
        using var tables = GameTables.OpenExport(Path.GetFullPath(
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "Fixtures", "MiniExport", "war3.w3mod")));

        Assert.Null(tables.Build);
        Assert.Equal("enUS", tables.Locale);
    }

    [InstallFact]
    public void the_install_has_the_tables_an_export_has()
    {
        var files = _install.Files!;

        using var tables = GameTables.OpenInstall(files);

        Assert.Equal(new[] { "melee_v0", "custom_v0", "custom_v1" }, tables.Sets);
        Assert.Equal("Footman", tables.Objects(Kind.Unit, null).Single(unit => unit.Id == "hfoo").Values["Name"]);
        Assert.Equal("Holy Light", tables.Objects(Kind.Ability, "custom_v1").Single(ability => ability.Id == "AHhb").Values["Name"]);
        Assert.Contains("hfoo", tables.Present(Kind.Unit, "custom_v1"));
        Assert.NotEmpty(tables.Meta(Kind.Unit));
        Assert.Contains("StrHitPointBonus", tables.Misc(null).Keys);
        Assert.NotNull(tables.Choices("attackType"));
        Assert.NotEqual("WESTRING_UE_TARGETTYPE_AIR", tables.Label("WESTRING_UE_TARGETTYPE_AIR"));
        Assert.Equal(files.Build, tables.Build);
        Assert.Equal(files.Build.Locale, tables.Locale);
    }

    [InstallFact]
    public void a_locale_whose_files_are_not_installed_is_an_error_that_names_it()
    {
        var files = _install.Files!;
        var other = files.Build.Locale == "deDE" ? "frFR" : "deDE";

        var error = Assert.Throws<FileNotFoundException>(() => GameTables.OpenInstall(files, other));

        Assert.Contains(other, error.Message);
    }

    [InstallFact]
    public void the_install_names_its_build()
    {
        var files = _install.Files!;

        Assert.Equal(GameInstall.Build(_install.Folder!), files.Build);
        Assert.Matches(@"^\d+\.\d+\.\d+\.\d+$", files.Build.Version);
    }

    [InstallFact]
    public void a_unit_icon_and_model_are_found_as_the_game_stores_them()
    {
        var files = _install.Files!;

        Assert.EndsWith(".dds", files.Find(@"ReplaceableTextures\CommandButtons\BTNPeasant.blp"), StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(".mdx", files.Find(@"units\human\Peasant\Peasant"), StringComparison.OrdinalIgnoreCase);
        Assert.EndsWith(".mdx", files.Find(@"units\human\Peasant\Peasant.mdl"), StringComparison.OrdinalIgnoreCase);
        Assert.Null(files.Find(@"units\human\NoSuchUnit\NoSuchUnit"));

        // Each graphics mode reads its own tier first: the Definitive Edition's Peasant icon is its own.
        Assert.StartsWith(
            "War3.w3mod:_DE.w3mod:",
            files.Find(@"ReplaceableTextures\CommandButtons\BTNPeasant.blp", "de"),
            StringComparison.OrdinalIgnoreCase);
        Assert.StartsWith(
            "War3.w3mod:ReplaceableTextures",
            files.Find(@"ReplaceableTextures\CommandButtons\BTNPeasant.blp", "sd"),
            StringComparison.OrdinalIgnoreCase);

        // A tier's file under the fallback extension comes before a later tier's under the one written: Classic stores
        // this icon as .blp, the Definitive Edition as .dds.
        Assert.Equal(
            "War3.w3mod:_DE.w3mod:ReplaceableTextures/CommandButtons/BTNWitheringFire.dds",
            files.Find(@"ReplaceableTextures\CommandButtons\BTNWitheringFire.blp", "de"));
        Assert.Contains(
            files.List("ReplaceableTextures/CommandButtons/", "de", ".dds", ".blp"),
            icon => icon.Contains("BTNPriestV1", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(
            files.List("ReplaceableTextures/CommandButtons/", "sd", ".dds", ".blp"),
            icon => icon.Contains("BTNPriestV1", StringComparison.OrdinalIgnoreCase));

        // Only the Reforged tiers hold the icon the data gives the Priest.
        Assert.Contains(
            "_HD.w3mod:",
            files.Find(@"ReplaceableTextures\CommandButtons\BTNPriestV1.blp"),
            StringComparison.OrdinalIgnoreCase);
        Assert.Null(files.Find(@"ReplaceableTextures\CommandButtons\BTNPriestV1.blp", "sd", strict: true));

        var model = files.Read(@"units\human\Peasant\Peasant")!;
        Assert.Equal("MDLX"u8.ToArray(), model[..4]);
    }

    [InstallFact]
    public void a_texture_named_with_a_tilesets_letter_is_found_in_that_tilesets_module()
    {
        var files = _install.Files!;

        // Hive models name a tileset's own textures with its letter in front; the storage keeps them in the tileset's
        // module without it (J191).
        Assert.Equal(
            "War3.w3mod:_tilesets/n.w3mod:ReplaceableTextures/Splats/HumanTownHallUberSplat.dds",
            files.Find(@"ReplaceableTextures\Splats\N_HumanTownHallUberSplat.blp"),
            StringComparer.OrdinalIgnoreCase);
        Assert.Equal(
            "War3.w3mod:_tilesets/a.w3mod:ReplaceableTextures/Water/Water00.dds",
            files.Find(@"ReplaceableTextures\Water\A_Water00.blp"),
            StringComparer.OrdinalIgnoreCase);
        Assert.NotNull(files.Read(@"ReplaceableTextures\Water\A_Water00.blp"));

        // Every other step comes first: a file stored under its lettered name is that file.
        Assert.EndsWith(
            ".w3mod:Textures/N_ShorelineParticleXY.dds",
            files.Find(@"Textures\N_ShorelineParticleXY.blp"),
            StringComparison.OrdinalIgnoreCase);
        Assert.Null(files.Find(@"ReplaceableTextures\Splats\N_NoSuchSplat.blp"));
        Assert.Null(files.Find(@"ReplaceableTextures\Splats\NHumanTownHallUberSplat.blp"));
    }

    [InstallFact]
    public void the_icons_and_models_can_be_listed()
    {
        var files = _install.Files!;

        var icons = files.List("ReplaceableTextures/CommandButtons/", "sd", ".dds", ".blp");
        Assert.True(icons.Count > 1000, $"{icons.Count} icons");
        Assert.Contains(icons, icon => icon.EndsWith("BTNPeasant.dds", StringComparison.OrdinalIgnoreCase));
        var models = files.List("", "sd", ".mdx");
        Assert.True(models.Count > 1000);
        Assert.DoesNotContain(models, model => model.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase));
    }

    [InstallFact]
    public void a_unit_voice_line_is_found_under_any_sound_extension_and_listed()
    {
        var files = _install.Files!;
        var locale = $"_Locales/{files.Build.Locale}.w3mod:";

        // Classic stores a voice line as .ogg in the locale's folder; the .flac is in the locale folder inside the Definitive Edition's tier (J6).
        foreach (var extension in new[] { ".wav", ".flac", ".ogg" })
        {
            Assert.Equal(
                $"War3.w3mod:{locale}Units/Human/HeroPaladin/HeroPaladinWhat1.ogg",
                files.Find(@"Units\Human\HeroPaladin\HeroPaladinWhat1" + extension, "sd"));
        }

        Assert.Equal(
            $"War3.w3mod:_HD.w3mod:{locale}Units/Human/HeroPaladin/HeroPaladinWhat1.ogg",
            files.Find(@"Units\Human\HeroPaladin\HeroPaladinWhat1.flac", "hd"));
        Assert.Equal(
            $"War3.w3mod:_DE.w3mod:{locale}Units/Human/HeroPaladin/HeroPaladinWhat1.flac",
            files.Find(@"Units\Human\HeroPaladin\HeroPaladinWhat1.flac", "de"));
        Assert.NotNull(files.Read(@"Units\Human\HeroPaladin\HeroPaladinWhat1.flac"));

        var sounds = files.List("Units/Human/HeroPaladin/", "sd", ".ogg", ".flac", ".wav");
        Assert.Contains("Units/Human/HeroPaladin/HeroPaladinWhat1.ogg", sounds);
        Assert.Contains("Units/Human/HeroPaladin/HeroPaladinDeath.ogg", sounds);
        Assert.DoesNotContain(sounds, sound => sound.Contains(".w3mod:", StringComparison.OrdinalIgnoreCase));
        Assert.Contains("Units/Human/HeroPaladin/HeroPaladinWhat1.flac", files.List("Units/Human/HeroPaladin/", "de", ".flac"));
    }

    [InstallFact]
    public void the_install_names_the_standard_abilities_a_data_field_reads_by_id()
    {
        using var tables = GameTables.OpenInstall(_install.Files!);

        var named = Fields.NamingData(Fields.Of(tables, Kind.Ability));

        // Aap5 is read by Apl1 to Apl3 (slots A to C), AHnt only by Tau6 to TauA (F to J), Aaca by aga1 (B, an ability list).
        Assert.Equal(new[] { "Apl1", "Apl2", "Apl3" }, named["Aap5"].Select(field => field.Id));
        Assert.Equal(new[] { 1, 2, 3 }, named["Aap5"].Select(field => field.DataPointer));
        Assert.Equal(new[] { "Tau6", "Tau7", "Tau8", "Tau9", "TauA" }, named["AHnt"].Select(field => field.Id));
        Assert.Equal(new[] { 6, 7, 8, 9, 10 }, named["AHnt"].Select(field => field.DataPointer));
        Assert.Equal(new[] { "aga1" }, named["Aaca"].Select(field => field.Id));
        Assert.Equal(new[] { 2 }, named["Aaca"].Select(field => field.DataPointer));
        Assert.DoesNotContain("A001", named.Keys);
    }

    /// <summary>The install, opened once for the class.</summary>
    public sealed class Install : IDisposable
    {
        public Install()
        {
            Folder = GameInstall.Find();
            if (Folder != null)
            {
                Files = GameFiles.Open(Folder);
            }
        }

        public string? Folder { get; }

        public GameFiles? Files { get; }

        public void Dispose()
        {
            Files?.Dispose();
        }
    }
}
