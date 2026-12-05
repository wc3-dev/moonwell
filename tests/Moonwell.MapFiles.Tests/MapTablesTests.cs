using System.Globalization;
using Moonwell.GameData;
using War3Net.IO.Mpq;

namespace Moonwell.MapFiles.Tests;

public class MapTablesTests : IDisposable
{
    private const string MapTable =
        "ID;PWXL;N;E\r\nB;X2;Y3;D0\r\nC;X1;Y1;K\"unitBalanceID\"\r\nC;X2;K\"HP\"\r\n"
        + "C;X1;Y2;K\"hfoo\"\r\nC;X2;K321\r\nC;X1;Y3;K\"Hpal\"\r\nC;X2;K100\r\nE\r\n";

    private readonly string _root = Path.Combine(Path.GetTempPath(), "moonwell-maptables-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, true);
        }
    }

    private static string Export()
    {
        return Path.Combine(Fixtures.Root, "MiniExport", "war3.w3mod");
    }

    private static ObjectRows Find(IReadOnlyList<ObjectRows> rows, string id)
    {
        return rows.Single(row => row.Id == id);
    }

    private static byte[] Units()
    {
        var file = ObjectFile.Empty(Kind.Unit);
        file.AddOriginal("hfoo").Set("uhpm", 0, 0, new FieldValue.Int(777));
        var big = file.AddCustom("hfoo", "h001");
        big.Set("uhpm", 0, 0, new FieldValue.Int(500));
        big.Set("unam", 0, 0, new FieldValue.Text("Big Footman"));
        big.Set("ubpy", 0, 0, new FieldValue.Int(2));
        file.AddCustom("hfoo", "h002");
        return file.ToBytes();
    }

    /// <summary>A map folder: a unit file, and its own balance table.</summary>
    private string Folder()
    {
        var folder = Path.Combine(_root, "map.w3x");
        Directory.CreateDirectory(Path.Combine(folder, "Units"));
        File.WriteAllBytes(Path.Combine(folder, "war3map.w3u"), Units());
        File.WriteAllText(Path.Combine(folder, "Units", "UnitBalance.slk"), MapTable);
        File.WriteAllText(Path.Combine(folder, "war3map.j"), "// not read");
        return folder;
    }

    /// <summary>The same map as an archive.</summary>
    private string Archive()
    {
        var folder = Folder();
        var archive = Path.Combine(_root, "map.w3x.mpq");
        var streams = new List<FileStream>();
        try
        {
            var builder = new MpqArchiveBuilder();
            foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
            {
                var stream = File.OpenRead(file);
                streams.Add(stream);
                builder.AddFile(MpqFile.New(stream, Path.GetRelativePath(folder, file)));
            }

            builder.SaveTo(archive, new MpqArchiveCreateOptions
            {
                ListFileCreateMode = MpqFileCreateMode.Overwrite,
                AttributesCreateMode = MpqFileCreateMode.Prune,
                BlockSize = 3,
            });
        }
        finally
        {
            streams.ForEach(stream => stream.Dispose());
        }

        return archive;
    }

    [Fact]
    public void a_standard_units_mods_change_its_row_and_a_custom_unit_is_a_copy_of_its_base_with_its_mods()
    {
        using var map = MapTables.OpenExport(Folder(), Export());

        var units = map.Objects(Kind.Unit, null);

        Assert.Equal(new[] { "Hpal", "hfoo", "h001", "h002" }, units.Select(u => u.Id));
        Assert.Equal("777", Find(units, "hfoo").Values["HP"]);
        Assert.Equal("Footman", Find(units, "hfoo").Values["Name"]);
        Assert.Equal("500", Find(units, "h001").Values["HP"]);
        Assert.Equal("Big Footman", Find(units, "h001").Values["Name"]);
        Assert.Equal("human", Find(units, "h001").Values["race"]);
        Assert.Equal("Hpal", Find(units, "Hpal").Id);
    }

    [Fact]
    public void a_custom_unit_copies_the_base_as_the_tables_hold_it_not_with_the_maps_change_to_it()
    {
        using var map = MapTables.OpenExport(Folder(), Export());

        // The map's own balance table gives hfoo 321; the map's change of hfoo to 777 is not in the copy.
        Assert.Equal("321", Find(map.Objects(Kind.Unit, null), "h002").Values["HP"]);
        Assert.Equal("777", Find(map.Objects(Kind.Unit, null), "hfoo").Values["HP"]);
    }

    [Fact]
    public void a_maps_own_table_replaces_the_games_the_object_files_apply_over_it()
    {
        using var map = MapTables.OpenExport(Folder(), Export());

        var units = map.Objects(Kind.Unit, "melee_v0");

        Assert.Equal("777", Find(units, "hfoo").Values["HP"]);
        Assert.Equal("321", Find(units, "h002").Values["HP"]);
        Assert.Equal("100", Find(units, "Hpal").Values["HP"]);
    }

    [Fact]
    public void a_unit_row_comes_back_as_it_was_when_the_map_has_no_object_file()
    {
        var folder = Path.Combine(_root, "plain");
        Directory.CreateDirectory(folder);
        using var map = MapTables.OpenExport(folder, Export());
        var game = GameTables.OpenExport(Export());

        Assert.Equal(game.Objects(Kind.Unit, null).Select(u => u.Id), map.Objects(Kind.Unit, null).Select(u => u.Id));
        Assert.Equal("420", Find(map.Objects(Kind.Unit, null), "hfoo").Values["HP"]);
    }

    [Fact]
    public void an_archive_map_reads_the_same_as_a_folder()
    {
        using var folder = MapTables.OpenExport(Folder(), Export());
        using var archive = MapTables.OpenExport(Archive(), Export());

        var fromFolder = folder.Objects(Kind.Unit, null);
        var fromArchive = archive.Objects(Kind.Unit, null);

        Assert.Equal(fromFolder.Select(u => u.Id), fromArchive.Select(u => u.Id));
        foreach (var row in fromFolder)
        {
            Assert.Equal(row.Values.OrderBy(v => v.Key), Find(fromArchive, row.Id).Values.OrderBy(v => v.Key));
        }

        Assert.Equal("321", Find(fromArchive, "h002").Values["HP"]);
    }

    [Fact]
    public void an_ability_mod_goes_to_the_column_of_its_level_and_its_data_pointer()
    {
        var file = ObjectFile.Empty(Kind.Ability);
        var holy = file.AddOriginal("AHhb");
        holy.Set("Hhb1", 2, 1, new FieldValue.Real(123.5f));
        holy.Set("acdn", 1, 0, new FieldValue.Real(7f));
        holy.Set("atp1", 2, 0, new FieldValue.Text("Second"));
        holy.Set("abpy", 0, 0, new FieldValue.Int(3));
        holy.Set("aher", 0, 0, new FieldValue.Bool(true));
        var folder = Path.Combine(_root, "abilities");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "war3map.w3a"), file.ToBytes());
        using var map = MapTables.OpenExport(folder, Export());
        var game = GameTables.OpenExport(Export()).Objects(Kind.Ability, null).Single(a => a.Id == "AHhb").Values;

        var values = Find(map.Objects(Kind.Ability, null), "AHhb").Values;

        Assert.Equal("123.5", values["DataA2"]);
        Assert.Equal(game["DataA1"], values["DataA1"]);
        Assert.Equal("7", values["Cool1"]);
        Assert.Equal(
            "Holy Light - [|cffffcc00Level 1|r],Second,Holy Light - [|cffffcc00Level 3|r]",
            values["Tip"]);
        Assert.Equal("0,3", values["Buttonpos"]);
        Assert.Equal("1", values["hero"]);
        Assert.Empty(map.Unknown(Kind.Ability));
    }

    [Fact]
    public void a_value_is_written_as_the_tables_spell_it()
    {
        var file = ObjectFile.Empty(Kind.Unit);
        var entry = file.AddOriginal("hfoo");
        entry.Set("uhpm", 0, 0, new FieldValue.Int(-5));
        entry.Set("usca", 0, 0, new FieldValue.Real(0.1f));
        entry.Set("ucol", 0, 0, new FieldValue.Unreal(2f));
        entry.Set("uhpr", 0, 0, new FieldValue.Unreal(1.25f));
        var folder = Path.Combine(_root, "values");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "war3map.w3u"), file.ToBytes());
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("sv-SE");
        try
        {
            using var map = MapTables.OpenExport(folder, Export());

            var values = Find(map.Objects(Kind.Unit, null), "hfoo").Values;

            Assert.Equal("-5", values["HP"]);
            Assert.Equal("0.1", values["modelScale"]);
            Assert.Equal("2", values["collision"]);
            Assert.Equal("1.25", values["regenHP"]);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Fact]
    public void a_field_the_tables_do_not_know_is_kept_under_its_id_and_listed()
    {
        var file = ObjectFile.Empty(Kind.Unit);
        file.AddOriginal("hfoo").Set("zzzz", 0, 0, new FieldValue.Int(9));
        file.AddCustom("hfoo", "h003").Set("zzzy", 0, 0, new FieldValue.Text("x"));
        var folder = Path.Combine(_root, "unknown");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "war3map.w3u"), file.ToBytes());
        using var map = MapTables.OpenExport(folder, Export());

        var units = map.Objects(Kind.Unit, null);

        Assert.Equal("9", Find(units, "hfoo").Values["zzzz"]);
        Assert.Equal("x", Find(units, "h003").Values["zzzy"]);
        Assert.Equal(
            new[] { ("hfoo", "zzzz", "9"), ("h003", "zzzy", "x") },
            map.Unknown(Kind.Unit).Select(mod => (mod.ObjectId, mod.Field, mod.Value)));
    }

    [Fact]
    public void the_skin_file_adds_to_the_main_files_object()
    {
        var main = ObjectFile.Empty(Kind.Unit);
        main.AddCustom("hfoo", "h001").Set("uhpm", 0, 0, new FieldValue.Int(500));
        var skin = ObjectFile.Empty(Kind.Unit);
        skin.AddCustom("hfoo", "h001").Set("unam", 0, 0, new FieldValue.Text("Skinned"));
        var folder = Path.Combine(_root, "skin");
        Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder, "war3map.w3u"), main.ToBytes());
        File.WriteAllBytes(Path.Combine(folder, "war3mapSkin.w3u"), skin.ToBytes());
        using var map = MapTables.OpenExport(folder, Export());

        var row = Find(map.Objects(Kind.Unit, null), "h001").Values;

        Assert.Equal("500", row["HP"]);
        Assert.Equal("Skinned", row["Name"]);
        Assert.Equal(1, map.Objects(Kind.Unit, null).Count(u => u.Id == "h001"));
    }

    [Fact]
    public void a_map_that_is_not_there_is_reported()
    {
        var error = Assert.Throws<FileNotFoundException>(() => MapTables.OpenExport(Path.Combine(_root, "none.w3x"), Export()));

        Assert.Contains("none.w3x", error.Message);
    }
}
