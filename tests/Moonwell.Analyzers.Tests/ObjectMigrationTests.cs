using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Moonwell.Build;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// <c>moonwell migrate objects</c> on small sources: each pattern of the shape 0.42.0 declared object classes in, as the code of the
/// project that has taken the 0.43.0 packages already (where a bare <c>GoldCost</c> binds to nothing), before and after.
/// </summary>
public class ObjectMigrationTests
{
    private const string Footman = "Human.Units.Footman";
    private const string Paladin = "Human.Units.Paladin";
    private const string StormBolt = "Human.Abilities.StormBolt";
    private const string Potion = "Items.PotionOfHealing";

    // The assemblies a map project references: .NET and Moonwell, as the test run has them.
    internal static readonly IReadOnlyList<MetadataReference> References =
        ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
            .Split(Path.PathSeparator)
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path))
            .ToList();

    internal static readonly string[] Symbols = { "TRACE", "DEBUG" };

    /// <summary>A class of one base, with its constructor and members before and after the migration.</summary>
    public sealed record Case(string Name, string Base, string Before, string After, string MembersBefore = "", string MembersAfter = "", string Attributes = "", string Extra = "", string? ExtraAfter = null, bool Compiles = true)
    {
        public override string ToString() => Name;

        public string Source(bool after) => Wrap(Base, after ? After : Before, after ? MembersAfter : MembersBefore, Attributes, after ? ExtraAfter ?? Extra : Extra);
    }

    public static IEnumerable<object[]> Cases() => Table.Select(c => new object[] { c });

    private static readonly Case[] Table =
    {
        new("a bare set", Footman, "GoldCost = 100;", "Default.GoldCost = 100;"),
        new("a bare read in the set", Footman, "MaxLife = MaxLife + 200;", "Default.MaxLife = Default.MaxLife + 200;"),
        new("a live name read to set another", Footman, "Mana = MaxMana;", "Default.Mana = Default.MaxMana;"),
        new("compound assignments", Footman, "GoldCost += 5;\nGoldCost++;", "Default.GoldCost += 5;\nDefault.GoldCost++;"),
        new("a name in a condition and its body", Footman, "if (Name == \"x\") { Name = \"y\"; }", "if (Default.Name == \"x\") { Default.Name = \"y\"; }"),
        new("a list mutator", Footman, "Abilities.Add<Human.Abilities.StormBolt>();\nAbilities.Remove<Human.Abilities.Defend>();", "Default.Abilities.Add<Human.Abilities.StormBolt>();\nDefault.Abilities.Remove<Human.Abilities.Defend>();"),
        new("this in front of a name", Footman, "this.GoldCost = 1;", "this.Default.GoldCost = 1;"),
        new("Level on a unit", Footman, "Level = 3;", "Default.Level = 3;"),
        new("a name that is also an enum", Footman, "AttackType = AttackType.Magic;", "Default.AttackType = AttackType.Magic;"),
        new("Level on a hero", Paladin, "Level = 5;", "Default.Set(\"ulev\", 5);"),
        new("Level on a hero with a comment between", Paladin, "Level /* start */ = 5;", "Default.Set(\"ulev\" /* start */ , 5);"),
        new("a hero's total and attribute", Paladin, "MaxLife = MaxLife + 200;\nStrength = 30;", "Default.MaxLife = Default.MaxLife + 200;\nDefault.Strength = 30;"),
        new("Set by id and level", StormBolt, "Set(\"Htb1\", 2, 160f);\nSet(\"ahky\", \"T\");", "Default.Set(\"Htb1\", 2, 160f);\nDefault.Set(\"ahky\", \"T\");"),
        new("an ability's field and its levels", StormBolt, "Name = \"Smite\";\nDamage = Levels(75f, 150f, 225f);", "Default.Name = \"Smite\";\nDefault.Damage = Levels(75f, 150f, 225f);"),
        new(
            "Describe and the field in its tip",
            StormBolt,
            "Describe(\"Smite\", tip => $\"Deals {tip[Damage]} damage.\");\nTooltip = PerLevel(level => $\"Deals {Damage[level]}\");",
            "Default.Describe(\"Smite\", tip => $\"Deals {tip[Default.Damage]} damage.\");\nDefault.Tooltip = PerLevel(level => $\"Deals {Default.Damage[level]}\");"),
        new("an item", Potion, "Charges = 3;\nGoldCost = 120;", "Default.Charges = 3;\nDefault.GoldCost = 120;"),
        new(
            "an ability's field read in its reaction",
            StormBolt,
            "",
            "",
            "public override void OnCast(Cast cast) { var d = Damage[cast.Level]; var n = Name; }",
            "public override void OnCast(Cast cast) { var d = Default.Damage[cast.Level]; var n = Default.Name; }"),
        new(
            "other.X in a copy constructor",
            Footman,
            "",
            "",
            "public Mine(Mine other) { Name = other.Name; MaxMana = other.MaxMana; GoldCost = other.GoldCost; }",
            "public Mine(Mine other) { Default.Name = other.Default.Name; Default.MaxMana = other.Default.MaxMana; Default.GoldCost = other.Default.GoldCost; }"),
        new(
            "a helper that sets fields, called with this",
            Footman,
            "Look(this, 5);",
            "Look(Default, 5);",
            "private static void Look(StandardUnit unit, int gold) { unit.GoldCost = gold; unit.Abilities.Add<Human.Abilities.StormBolt>(); }",
            "private static void Look(StandardUnit.Fields unit, int gold) { unit.GoldCost = gold; unit.Abilities.Add<Human.Abilities.StormBolt>(); }"),
        new(
            "a helper in another class",
            Footman,
            "Costs.Put(this, 250);",
            "Costs.Put(Default, 250);",
            Extra: "public static class Costs { public static void Put(StandardUnit unit, int gold) { unit.GoldCost = gold; } }",
            ExtraAfter: "public static class Costs { public static void Put(StandardUnit.Fields unit, int gold) { unit.GoldCost = gold; } }"),
        new(
            "Unit.Default<T>() of a class",
            Footman,
            "GoldCost = Unit.Default<Other>().Level + 5;",
            "Default.GoldCost = Unit.DefaultOf<Other>().Level + 5;",
            Extra: "public sealed class Other : Human.Units.Footman { }"),
        new(
            "Unit.Default<T>() read for a field only the standard class has",
            Footman,
            "GoldCost = Moonwell.Unit.Default<Other>().GoldCost + 5;",
            "Default.GoldCost = Moonwell.Objects.StandardUnit.DefaultOf<Other>().GoldCost + 5;",
            Extra: "public sealed class Other : Human.Units.Footman { }"),
        new(
            "Item.Default<T>() read for a field only the standard class has",
            Footman,
            "GoldCost = Item.Default<Flask>().GoldCost + 5;",
            "Default.GoldCost = StandardItem.DefaultOf<Flask>().GoldCost + 5;",
            Extra: "public sealed class Flask : Items.PotionOfHealing { }"),
        new(
            "live members outside a constructor stay",
            Footman,
            "",
            "",
            "public override void OnDeath(Unit? killerUnit) { MaxLife += 50; Name = \"x\"; Mana = MaxMana; var g = Default.GoldCost; var h = this.Default.MaxLife; }",
            "public override void OnDeath(Unit? killerUnit) { MaxLife += 50; Name = \"x\"; Mana = MaxMana; var g = Default.GoldCost; var h = this.Default.MaxLife; }"),
        new(
            "a unit's own values, set and read, where they already were on Default",
            Footman,
            "Default.GoldCost = Default.GoldCost + 5;",
            "Default.GoldCost = Default.GoldCost + 5;"),
        new(
            "a local, a parameter and a member of the class itself stay",
            Footman,
            "int GoldCost = 3; var total = GoldCost; LumberCost = total + Cap;",
            "int GoldCost = 3; var total = GoldCost; Default.LumberCost = total + Cap;",
            "private const int Cap = 9;",
            "private const int Cap = 9;"),
        new(
            "another object's live value outside a constructor stays, its declared value is read through Default",
            Footman,
            "",
            "",
            "public int Peek(StandardUnit unit) { unit.MaxLife += 1; return unit.GoldCost; }",
            "public int Peek(StandardUnit unit) { unit.MaxLife += 1; return unit.Default.GoldCost; }"),
        new(
            "an object initializer's names are the created object's",
            Footman,
            "var pair = new Pair { Name = \"x\", GoldCost = 2 }; Name = pair.Name;",
            "var pair = new Pair { Name = \"x\", GoldCost = 2 }; Default.Name = pair.Name;",
            Extra: "public sealed class Pair { public string Name { get; set; } = \"\"; public int GoldCost { get; set; } }"),
        new(
            "a lambda in a constructor",
            Footman,
            "System.Action learn = () => Abilities.Add<Human.Abilities.StormBolt>();\nlearn();",
            "void learn() => Default.Abilities.Add<Human.Abilities.StormBolt>();\nlearn();"),
        new(
            "nameof of a method of the fields",
            Footman,
            "var method = nameof(Set);",
            "var method = nameof(Default.Set);"),
    };

    private static string Wrap(string baseClass, string constructor, string members, string attributes, string extra) =>
        "using Moonwell;\nusing Moonwell.Objects;\n\nnamespace Map\n{\n"
        + (attributes.Length > 0 ? "    " + attributes + "\n" : string.Empty)
        + "    [ObjectId(\"" + (baseClass.StartsWith("Items", StringComparison.Ordinal) ? "I001" : baseClass.Contains("Abilities", StringComparison.Ordinal) ? "A001" : baseClass.Contains("Paladin", StringComparison.Ordinal) ? "H001" : "h001") + "\")]\n"
        + "    public sealed class Mine : " + baseClass + "\n    {\n"
        + "        public Mine()\n        {\n"
        + string.Concat(constructor.Split('\n').Where(line => line.Length > 0).Select(line => "            " + line + "\n"))
        + "        }\n"
        + (members.Length > 0 ? "\n        " + members + "\n" : string.Empty)
        + "    }\n"
        + (extra.Length > 0 ? "\n    " + extra + "\n" : string.Empty)
        + "}\n";

    [Theory]
    [MemberData(nameof(Cases))]
    public void each_pattern_is_rewritten_to_the_shape_of_0_43_0_and_a_second_run_changes_nothing(Case c)
    {
        var before = c.Source(false);
        var outcome = Run(("Test.cs", before));
        var after = outcome.Texts.TryGetValue("Test.cs", out var text) ? text : before;

        Assert.Equal(c.Source(true), after);
        Assert.Empty(outcome.Unreadable);
        if (after != before)
        {
            Assert.NotEmpty(outcome.Changes);
        }

        var again = Run(("Test.cs", after));
        Assert.Empty(again.Changes);
        Assert.Empty(again.Texts);
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void what_the_rewrite_makes_compiles_against_the_new_assemblies(Case c)
    {
        if (c.Compiles)
        {
            Assert.Empty(Errors(c.Source(true)));
        }
    }

    [Fact]
    public void nameof_in_BeyondLimits_names_the_fields_class()
    {
        var before = "using Moonwell;\nusing Moonwell.Objects;\n\nnamespace Map\n{\n    [ObjectId(\"h001\")]\n    [BeyondLimits(nameof(MaxLife), nameof(GoldCost))]\n    public sealed class Mine : Human.Units.Footman\n    {\n    }\n}\n";
        var outcome = Run(("Test.cs", before));

        Assert.Equal(before.Replace("nameof(MaxLife)", "nameof(Fields.MaxLife)").Replace("nameof(GoldCost)", "nameof(Fields.GoldCost)"), outcome.Texts["Test.cs"]);
        Assert.Equal(new[] { "nameof", "nameof" }, outcome.Changes.Select(change => change.Kind));
        Assert.Empty(Errors(outcome.Texts["Test.cs"]));
        Assert.Empty(Run(("Test.cs", outcome.Texts["Test.cs"])).Changes);
    }

    [Fact]
    public void a_change_names_the_file_the_line_and_the_code_before_and_after()
    {
        var outcome = Run(("Test.cs", Table[1].Source(false)));

        var change = Assert.Single(outcome.Changes.Where(c => c.Old == "MaxLife").Take(1));
        Assert.Equal("Test.cs", change.File);
        Assert.Equal(11, change.Line);
        Assert.Equal("Default.MaxLife", change.New);
        Assert.Equal(2, outcome.Changes.Count);
    }

    [Fact]
    public void a_helper_that_cannot_take_the_fields_type_is_left_with_what_to_do()
    {
        var source = Wrap(Footman, "Look(this);", "private static void Look(StandardUnit unit) { unit.GoldCost = 5; }\n\n        public void Later(StandardUnit someUnit) { Look(someUnit); Look(Chosen); }\n\n        private StandardUnit Chosen => null!;", string.Empty, string.Empty);
        var outcome = Run(("Test.cs", source));

        Assert.Empty(outcome.Texts);
        var left = Assert.Single(outcome.LeftForHand);
        Assert.Equal(14, left.Line);
        Assert.Contains("Look(StandardUnit unit)", left.What);
        Assert.Contains("StandardUnit.Fields", left.What);
        Assert.Contains("Chosen, not this", left.What);
    }

    [Fact]
    public void a_helper_held_as_a_delegate_gives_the_fields_type_to_the_delegates_type_too()
    {
        var source = Wrap(Footman, "Later = Cost;", "public static System.Action<StandardUnit, int>? Later;\n\n        private static void Cost(StandardUnit unit, int gold) { unit.GoldCost = gold; }", string.Empty, string.Empty);
        var outcome = Run(("Test.cs", source));

        var text = outcome.Texts["Test.cs"];
        Assert.Contains("System.Action<StandardUnit.Fields, int>? Later;", text);
        Assert.Contains("Cost(StandardUnit.Fields unit, int gold) { unit.GoldCost = gold; }", text);
        Assert.Empty(outcome.LeftForHand);
        Assert.Empty(Errors(text));
    }

    [Fact]
    public void a_set_outside_a_constructor_is_left_for_the_hand()
    {
        var source = Wrap(Footman, string.Empty, "private void Setup() { GoldCost = 5; Abilities.Add<Human.Abilities.Defend>(); var read = GoldCost; }", string.Empty, string.Empty);
        var outcome = Run(("Test.cs", source));

        Assert.Equal(new[] { "GoldCost", "Abilities" }, outcome.LeftForHand.Select(left => left.What.Split(" changes")[0]));
        Assert.All(outcome.LeftForHand, left => Assert.Contains("outside the constructor", left.What));

        // The set is written on Default too, where MW0054 reports it, and the read in the same method is a value of the class.
        Assert.Contains("Default.GoldCost = 5; Default.Abilities.Add<Human.Abilities.Defend>(); var read = Default.GoldCost;", outcome.Texts["Test.cs"]);
    }

    [Fact]
    public void a_default_used_as_a_unit_is_left_for_the_hand()
    {
        var source = Wrap(Footman, string.Empty, "private static void Take(Unit unit) { }\n\n        public void Use() { Take(Default); var same = Default == Unit.Default<Mine>(); Default.Damage(null!, 1f); }", string.Empty, string.Empty);
        var outcome = Run(("Test.cs", source));

        Assert.Equal(2, outcome.LeftForHand.Count(left => left.Line >= 13));
        Assert.Contains(outcome.LeftForHand, left => left.What.Contains("Take(Default)", StringComparison.Ordinal));
        Assert.Contains(outcome.LeftForHand, left => left.What.Contains("it has no Damage", StringComparison.Ordinal));
        Assert.Contains("Default == Unit.DefaultOf<Mine>()", outcome.Texts["Test.cs"]);
    }

    [Fact]
    public void a_file_that_does_not_parse_is_not_touched_and_the_others_still_are()
    {
        var broken = Wrap(Footman, "GoldCost = 100;", "int Broken(", string.Empty, string.Empty);
        var fine = Table[0].Source(false).Replace("Mine", "Fine");
        var outcome = Run(("Broken.cs", broken), ("Fine.cs", fine));

        Assert.False(outcome.Texts.ContainsKey("Broken.cs"));
        Assert.Equal("Broken.cs", Assert.Single(outcome.Unreadable).File);
        Assert.Equal(Table[0].Source(true).Replace("Mine", "Fine"), outcome.Texts["Fine.cs"]);
    }

    [Fact]
    public void a_project_that_does_not_reference_moonwell_objects_is_refused()
    {
        var references = References.Where(reference => !reference.Display!.EndsWith("Moonwell.Objects.dll", StringComparison.OrdinalIgnoreCase)).ToList();

        var failure = Assert.Throws<BuildException>(() => ObjectMigration.Migrate(new[] { new ObjectMigration.Source("Test.cs", "class A { }") }, references, Symbols));
        Assert.Contains("Moonwell.Objects", failure.Message);
    }

    [Fact]
    public void a_file_that_may_not_be_rewritten_still_tells_what_its_classes_declare()
    {
        var generated = "using Moonwell.Objects;\nnamespace Map { public static class Costs { public static void Put(StandardUnit unit, int gold) { unit.GoldCost = gold; } } }\n";
        var caller = Wrap(Footman, "Costs.Put(this, 5);", string.Empty, string.Empty, string.Empty);
        var outcome = ObjectMigration.Migrate(new[] { new ObjectMigration.Source("Costs.cs", generated, Editable: false), new ObjectMigration.Source("Test.cs", caller) }, References, Symbols);

        // Costs.cs may not be rewritten, so the helper is not changed and nothing that calls it is.
        Assert.Empty(outcome.Texts);
        Assert.Contains("not one that is changed", Assert.Single(outcome.LeftForHand).What);
    }

    // A file with tabs, trailing spaces, comments and two kinds of line ending, as a map's files come from different editors.
    private const string Messy = "using Moonwell;\r\nusing Moonwell.Objects;\r\n\r\nnamespace Map\r\n{\r\n\t[ObjectId(\"h001\")]\r\n\tpublic sealed class Mine : Human.Units.Footman\r\n\t{\r\n\t\tpublic Mine()\r\n\t\t{   \n\t\t\tGoldCost = 100;  // the price\n\t\t\t/* two */ MaxLife = MaxLife + 200;\r\n\t\t}\r\n\t}\r\n}";

    [Fact]
    public void only_the_rewritten_tokens_change_and_line_endings_tabs_and_comments_stay()
    {
        var after = Run(("Test.cs", Messy)).Texts["Test.cs"];

        Assert.Equal(Messy, after.Replace("Default.", string.Empty));
        Assert.Equal(3, after.Split("Default.").Length - 1);
        Assert.Equal(Messy.Count(c => c == '\r'), after.Count(c => c == '\r'));
        Assert.Equal(Messy.Count(c => c == '\n'), after.Count(c => c == '\n'));
        Assert.False(after.EndsWith('\n'));
    }

    [Theory]
    [InlineData("utf8", true)]
    [InlineData("utf8", false)]
    [InlineData("utf16le", true)]
    [InlineData("utf16be", true)]
    public void a_written_file_keeps_its_encoding_and_byte_order_mark(string name, bool bom)
    {
        var encoding = name switch
        {
            "utf8" => new System.Text.UTF8Encoding(bom),
            "utf16le" => new System.Text.UnicodeEncoding(false, bom),
            _ => (System.Text.Encoding)new System.Text.UnicodeEncoding(true, bom),
        };
        var folder = Directory.CreateTempSubdirectory("migrate-").FullName;
        try
        {
            var path = Path.Combine(folder, "Mine.cs");
            var original = encoding.GetPreamble().Concat(encoding.GetBytes(Messy)).ToArray();
            File.WriteAllBytes(path, original);

            var dry = ObjectMigration.MigrateFiles(folder, new[] { (path, true) }, References, Symbols, write: false, TextWriter.Null);
            Assert.Equal(original, File.ReadAllBytes(path));
            Assert.Equal(3, dry.Changes.Count);
            Assert.Equal("Mine.cs", dry.Changes[0].File);

            ObjectMigration.MigrateFiles(folder, new[] { (path, true) }, References, Symbols, write: true, TextWriter.Null);
            var written = File.ReadAllBytes(path);
            var expected = encoding.GetPreamble().Concat(encoding.GetBytes(dry.Texts["Mine.cs"])).ToArray();
            Assert.Equal(expected, written);
            Assert.Equal(bom, written.AsSpan().StartsWith(encoding.GetPreamble()) && encoding.GetPreamble().Length > 0);

            var again = ObjectMigration.MigrateFiles(folder, new[] { (path, true) }, References, Symbols, write: true, TextWriter.Null);
            Assert.Empty(again.Changes);
            Assert.Equal(expected, File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    [Fact]
    public void a_file_that_is_not_text_is_named_and_left_as_it_is()
    {
        var folder = Directory.CreateTempSubdirectory("migrate-").FullName;
        try
        {
            var path = Path.Combine(folder, "Odd.cs");
            var bytes = new byte[] { 0x63, 0x6C, 0x61, 0x73, 0x73, 0x20, 0xE9, 0x20, 0x7B, 0x7D };
            File.WriteAllBytes(path, bytes);
            var outcome = ObjectMigration.MigrateFiles(folder, new[] { (path, true) }, References, Symbols, write: true, TextWriter.Null);

            Assert.Equal("Odd.cs", Assert.Single(outcome.Unreadable).File);
            Assert.Equal(bytes, File.ReadAllBytes(path));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    /// <summary>The migration of sources, as the project that has taken the 0.43.0 packages has them.</summary>
    internal static ObjectMigration.Outcome Run(params (string Path, string Text)[] files) =>
        ObjectMigration.Migrate(files.Select(file => new ObjectMigration.Source(file.Path, file.Text)).ToList(), References, Symbols);

    /// <summary>The errors of a source compiled against the new assemblies.</summary>
    internal static List<string> Errors(string source) => Errors(new[] { source });

    internal static List<string> Errors(IEnumerable<string> sources)
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: Symbols);
        var compilation = CSharpCompilation.Create(
            "Migrated",
            sources.Select((source, i) => CSharpSyntaxTree.ParseText(source, options, "File" + i + ".cs")),
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        return compilation.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()).ToList();
    }
}
