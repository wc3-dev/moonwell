namespace Moonwell.Build.Tests
{
    /// <summary>The values of a used class's fields as the Lua reads them: a reference or a list cleared to none is no object.</summary>
    [Collection("Builds 2")]
    public sealed class FieldValuesTests : IClassFixture<DeclarationsTests.BuiltObjects>
    {
        private readonly DeclarationsTests.BuiltObjects built;

        public FieldValuesTests(DeclarationsTests.BuiltObjects built)
        {
            this.built = built;
        }

        private string Literal(string kind, string root, Dictionary<string, object?> changed, UsedField field)
        {
            return new FieldValues("Map.Cleared", kind, root, changed, new Dictionary<string, string>(), built.Standard, null).Literal(field);
        }

        [Fact]
        public void a_cleared_item_cooldown_group_reads_as_no_ability()
        {
            Assert.Equal("0", Literal("item", "afac", new Dictionary<string, object?> { ["icid"] = string.Empty }, new UsedField("CooldownGroup", "icid", "ref")));
        }

        [Fact]
        public void a_cleared_default_active_ability_reads_as_no_ability()
        {
            Assert.Equal("0", Literal("unit", "edot", new Dictionary<string, object?> { ["udaa"] = string.Empty }, new UsedField("DefaultActiveAbility", "udaa", "ref")));
        }

        [Fact]
        public void a_cleared_level_of_a_reference_reads_as_no_unit_and_the_others_keep_the_standard_objects()
        {
            var literal = Literal("ability", "AHwe", new Dictionary<string, object?> { ["Hwe1:2"] = string.Empty }, new UsedField("SummonedUnitType", "Hwe1", "reflevels"));

            Assert.Equal($"{{{ObjectLua.FourCC("hwat")}, 0, {ObjectLua.FourCC("hwt3")}}}", literal);
        }

        [Fact]
        public void a_cleared_list_reads_as_empty()
        {
            Assert.Equal("{}", Literal("unit", "hfoo", new Dictionary<string, object?> { ["uabi"] = new List<string>() }, new UsedField("Abilities", "uabi", "list")));
        }
    }
}
