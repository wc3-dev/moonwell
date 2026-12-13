using System.Reflection;
using Moonwell.Objects;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// MW0009 repeats the rules of <c>RuleChecks</c> in Moonwell.Objects, which the build runs. Each case here is compiled, then
/// run through the analyzer and constructed on .NET, and the analyzer's text must be the build's message, character for
/// character; a case the build allows must give nothing in either. A change to the wording or the rules in one place and
/// not the other fails here.
/// </summary>
public class FieldRulesParityTests
{
    /// <summary>A kind base written in the pattern of the generated ones (a nested <c>Fields</c> holding the field properties), with fields that no generated class has: a range with no upper limit, a negative-only rule, a field without a label.</summary>
    private const string ProbeSource = """
        public abstract class Probe : Moonwell.Unit
        {
            private Declared? declared;

            private Fields? defaults;

            internal Declared Store => declared ??= new Declared(this);

            public new Fields Default => defaults ??= new Fields(this);

            public class Fields
            {
                private readonly Probe owner;

                internal Fields(Probe owner)
                {
                    this.owner = owner;
                }

                [Field("zzz1", Label = "At Least")]
                [Limits(1, double.PositiveInfinity)]
                public int AtLeast
                {
                    get { return owner.Store.Get<int>(owner, "zzz1"); }
                    set { owner.Store.Put("zzz1", value); }
                }

                [Field("zzz2", Label = "Not Negative")]
                [NonNegative]
                public float NotNegative
                {
                    get { return owner.Store.Get<float>(owner, "zzz2"); }
                    set { owner.Store.Put("zzz2", value); }
                }

                [Field("zzz3")]
                [Limits(2, 4)]
                public int Unlabelled
                {
                    get { return owner.Store.Get<int>(owner, "zzz3"); }
                    set { owner.Store.Put("zzz3", value); }
                }
            }
        }
        """;

    private const string Footman = "Moonwell.Objects.Human.Units.Footman";
    private const string StormBolt = "Moonwell.Objects.Human.Abilities.StormBolt";
    private const string Archmage = "Moonwell.Objects.Human.Units.Archmage";
    private const string Tree = "Moonwell.Objects.Doodads.AlchemySet";

    private const bool Stops = true;
    private const bool Allows = false;

    public static IEnumerable<object[]> Cases()
    {
        var suffix = new string('x', 51);
        var names = string.Join(",", Enumerable.Range(1, 33).Select(i => "N" + i));

        // base, attribute, statement, and whether the build stops it.
        yield return new object[] { "range", Footman, "", "Default.MaxLife = 600000;", Stops };
        yield return new object[] { "range, lower end", Footman, "", "Default.MaxLife = 0;", Stops };
        yield return new object[] { "range, lifted", Footman, "[BeyondLimits(nameof(Fields.MaxLife))]", "Default.MaxLife = 600000;", Allows };
        yield return new object[] { "range, at the end", Footman, "", "Default.MaxLife = 500000;", Allows };
        yield return new object[] { "range, another property lifted", Footman, "[BeyondLimits(nameof(Fields.Speed))]", "Default.MaxLife = 600000;", Stops };
        yield return new object[] { "range, a float truncated", Footman, "", "Default.MaxLife = 0.5f;", Stops };
        yield return new object[] { "range of a declared field", Footman, "", "Default.GoldCost = 200000;", Stops };
        yield return new object[] { "range, a shared float field", Footman, "", "Default.FlyHeight = 2000f;", Stops };
        yield return new object[] { "range, a hero's attribute", "Moonwell.Objects.Human.Units.Paladin", "", "Default.Strength = 0;", Stops };
        yield return new object[] { "range, an item's charges", "Moonwell.Objects.Items.ClawsOfAttack15", "", "Default.Charges = 1001;", Stops };
        yield return new object[] { "range of a field without a label", "Probe", "", "Default.Unlabelled = 5;", Stops };
        yield return new object[] { "range of a field without a label, in range", "Probe", "", "Default.Unlabelled = 3;", Allows };
        yield return new object[] { "or more", "Probe", "", "Default.AtLeast = 0;", Stops };
        yield return new object[] { "or more, lifted", "Probe", "[BeyondLimits(nameof(Fields.AtLeast))]", "Default.AtLeast = 0;", Allows };
        yield return new object[] { "at most", StormBolt, "", "Default.RequirementsLevels = \"1,200\";", Stops };
        yield return new object[] { "at most, lifted", StormBolt, "[BeyondLimits(nameof(Fields.RequirementsLevels))]", "Default.RequirementsLevels = \"1,200\";", Allows };
        yield return new object[] { "at most, in range", StormBolt, "", "Default.RequirementsLevels = \"-5,100\";", Allows };
        yield return new object[] { "number list, a part that is no number", StormBolt, "", "Default.RequirementsLevels = \"1,abc\";", Stops };
        yield return new object[] { "number list with no limits", Footman, "", "Default.RequirementsLevels = \"1,abc\";", Stops };
        yield return new object[] { "number list, a part that is no number, lifted", StormBolt, "[BeyondLimits(nameof(Fields.RequirementsLevels))]", "Default.RequirementsLevels = \"1,abc\";", Stops };
        yield return new object[] { "number list, an empty part", StormBolt, "", "Default.RequirementsLevels = \"1,,2\";", Stops };
        yield return new object[] { "number list, spaces", StormBolt, "", "Default.RequirementsLevels = \"1, 2\";", Allows };
        yield return new object[] { "number list, empty", StormBolt, "", "Default.RequirementsLevels = \"\";", Allows };
        yield return new object[] { "negative", Footman, "", "Default.MaxLife = -5;", Stops };
        yield return new object[] { "negative, lifted", Footman, "[BeyondLimits(nameof(Fields.MaxLife))]", "Default.MaxLife = -5;", Allows };
        yield return new object[] { "negative the game forbids, shared", Footman, "[BeyondLimits(nameof(Fields.Scale))]", "Default.Scale = -1f;", Allows };
        yield return new object[] { "negative the game forbids", Footman, "", "Default.CollisionSize = -5f;", Stops };
        yield return new object[] { "negative the game forbids, lifted", Footman, "[BeyondLimits(nameof(Fields.CollisionSize))]", "Default.CollisionSize = -5f;", Allows };
        yield return new object[] { "negative a standard object holds, lifted", Footman, "[BeyondLimits(nameof(Fields.ButtonPositionY))]", "Default.ButtonPositionY = -11;", Allows };
        yield return new object[] { "negative, no limits", "Probe", "", "Default.NotNegative = -1f;", Stops };
        yield return new object[] { "negative, no limits, lifted", "Probe", "[BeyondLimits(nameof(Fields.NotNegative))]", "Default.NotNegative = -1f;", Allows };
        yield return new object[] { "negative, no limits, zero", "Probe", "", "Default.NotNegative = 0f;", Allows };
        yield return new object[] { "level", StormBolt, "", "Default.Cooldown = Levels(1f, 2f, 3900f);", Stops };
        yield return new object[] { "level, lowest first", StormBolt, "", "Default.Cooldown = Levels(1f, -1f, 3900f);", Stops };
        yield return new object[] { "level, in range", StormBolt, "", "Default.Cooldown = Levels(0f, 3600f);", Allows };
        yield return new object[] { "set by id", Footman, "", "Default.Set(\"uhpm\", 600000);", Stops };
        yield return new object[] { "set by id and level", StormBolt, "", "Default.Set(\"acdn\", 2, 3900f);", Stops };
        yield return new object[] { "set by id and levels", StormBolt, "", "Default.Set(\"acdn\", Levels(1f, 3900f));", Stops };
        yield return new object[] { "empty name", Footman, "", "Default.Name = \"\";", Stops };
        yield return new object[] { "null name", Footman, "", "Default.Name = null;", Stops };
        yield return new object[] { "empty name, lifted", Footman, "[BeyondLimits(nameof(Fields.Name))]", "Default.Name = \"\";", Stops };
        yield return new object[] { "name", Footman, "", "Default.Name = \"Giant\";", Allows };
        yield return new object[] { "too long", Archmage, "", $"Default.NameEditorSuffix = \"{suffix}\";", Stops };
        yield return new object[] { "too long, lifted", Archmage, "[BeyondLimits(nameof(Fields.NameEditorSuffix))]", $"Default.NameEditorSuffix = \"{suffix}\";", Allows };
        yield return new object[] { "long enough", Archmage, "", $"Default.NameEditorSuffix = \"{new string('x', 50)}\";", Allows };
        yield return new object[] { "too many entries", Archmage, "", $"Default.ProperNames = \"{names}\";", Stops };
        yield return new object[] { "too many entries, lifted", Archmage, "[BeyondLimits(nameof(Fields.ProperNames))]", $"Default.ProperNames = \"{names}\";", Allows };
        yield return new object[] { "entries", Archmage, "", "Default.ProperNames = \"A,B\"; Default.ProperNames = \"\";", Allows };
        yield return new object[] { "choice", Footman, "", "Default.AttackType = (AttackType)42;", Stops };
        yield return new object[] { "choice, lifted", Footman, "[BeyondLimits(nameof(Fields.AttackType))]", "Default.AttackType = (AttackType)42;", Stops };
        yield return new object[] { "choice, a member", Footman, "", "Default.AttackType = AttackType.Normal;", Allows };
        yield return new object[] { "int-stored choice", Footman, "", "Default.DeathType = (DeathType)9;", Stops };
        yield return new object[] { "listed choice", Footman, "", "Default.Attack1WeaponSound = WeaponSound.MetalHeavySlice;", Allows };
        yield return new object[] { "choice World Editor does not list", Footman, "", "Default.Attack1WeaponSound = WeaponSound.ClawLightSlice;", Stops };
        yield return new object[] { "choice World Editor does not list, lifted", Footman, "[BeyondLimits(nameof(Fields.Attack1WeaponSound))]", "Default.Attack1WeaponSound = WeaponSound.ClawLightSlice;", Stops };
        yield return new object[] { "choice of none on attack 1", Footman, "", "Default.Attack1WeaponSound = WeaponSound.None;", Allows };
        yield return new object[] { "choice of none", Footman, "", "Default.Attack2WeaponSound = WeaponSound.None;", Allows };
        yield return new object[] { "listed choice by id", Footman, "", "Default.Set(\"ucs1\", WeaponSound.MetalHeavySlice);", Allows };
        yield return new object[] { "choice World Editor does not list, by id", Footman, "", "Default.Set(\"ucs1\", WeaponSound.ClawLightSlice);", Stops };
        yield return new object[] { "flags choice", Footman, "", "Default.PlacementRequires = (PathingRequire)(1 << 10);", Stops };
        yield return new object[] { "flags choice, a combination", Footman, "", "Default.PlacementRequires = PathingRequire.Buildable | PathingRequire.AirPathable;", Allows };
        yield return new object[] { "float at the lower limit", Tree, "", "Default.Scale = 0.01f;", Allows };
        yield return new object[] { "float below the lower limit", Tree, "", "Default.Scale = 0.0099999f;", Stops };
        yield return new object[] { "float at the upper limit", Tree, "", "Default.MaximumScale = 100f;", Allows };
        yield return new object[] { "float above the upper limit", Tree, "", "Default.MaximumScale = 100.00001f;", Stops };
        // NaN made by dividing: float.NaN is MW0042 too, as the game's Lua has no NaN, and this case is about MW0009 alone.
        yield return new object[] { "float that is not a number", Tree, "", "Default.Scale = 0f / 0f;", Stops };
        yield return new object[] { "float, an int constant", Tree, "", "Default.Scale = 200;", Stops };
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void the_analyzer_gives_the_text_the_build_gives(string name, string @base, string attribute, string statements, bool stops)
    {
        var classes = (@base == "Probe" ? ProbeSource + "\n" : string.Empty)
            + FieldRulesTests.Class("Subject", @base, statements, attribute);
        var source = FieldRulesTests.File(classes);

        var analyzer = MapCode.MessagesOfFile(source);
        var thrown = Record.Exception(() => Construct(MapCode.Load(source)));

        Assert.True(stops == (thrown != null), name + (stops ? ": the build allows it" : ": the build stops it, " + thrown?.Message));
        if (thrown == null)
        {
            Assert.True(analyzer.Count == 0, name + ": the build allows it, the analyzer says " + string.Join(" | ", analyzer));
        }
        else
        {
            var rule = Assert.IsType<FieldRuleException>(thrown);
            Assert.Equal(new[] { rule.Message }, analyzer);
        }
    }

    [Fact]
    public void the_cases_cover_both_outcomes_and_every_wording()
    {
        var all = Cases().ToList();
        Assert.Contains(all, c => !(bool)c[4]);
        foreach (var wording in new[] { "range", "or more", "at most", "negative", "level", "empty name", "too long", "too many entries", "choice", "flags choice", "float", "number list" })
        {
            Assert.True(all.Exists(c => ((string)c[0]).Contains(wording) && (bool)c[4]), "no case the build stops for " + wording);
        }
    }

    private static void Construct(Assembly assembly)
    {
        try
        {
            Activator.CreateInstance(assembly.GetType("Map.Subject")!);
        }
        catch (TargetInvocationException error) when (error.InnerException != null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
        }
    }
}
