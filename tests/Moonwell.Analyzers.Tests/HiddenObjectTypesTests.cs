namespace Moonwell.Analyzers.Tests;

/// <summary>The types of Moonwell.Objects that only the build and the generator use are internal (since 0.67.0): a map that names one does not compile; the ones the guide teaches stay.</summary>
public class HiddenObjectTypesTests
{
    [Theory]
    [InlineData("[Moonwell.Objects.Field(\"abcd\")] public int A;")]
    [InlineData("[Moonwell.Objects.GameValue(\"abcd\")] public int A;")]
    [InlineData("[Moonwell.Objects.Limits(1, 2)] public int A;")]
    [InlineData("[Moonwell.Objects.ListedValues(\"a\")] public int A;")]
    [InlineData("[Moonwell.Objects.MaxEntries(2)] public int A;")]
    [InlineData("[Moonwell.Objects.MaxLength(2)] public int A;")]
    [InlineData("[Moonwell.Objects.NonNegative] public int A;")]
    [InlineData("[Moonwell.Objects.NumberList] public int A;")]
    [InlineData("[Moonwell.Objects.Required] public int A;")]
    [InlineData("[Moonwell.Objects.Standard(\"hfoo\")] public int A;")]
    [InlineData("public object A = new Moonwell.Objects.Declared();")]
    [InlineData("public System.Exception? A = (System.Exception?)null as Moonwell.Objects.FieldRuleException;")]
    [InlineData("public object A = Moonwell.Objects.StandardValues.Read!;")]
    public void naming_a_type_the_build_uses_is_the_compilers_error_cs0122(string member)
    {
        var errors = MapCode.Diagnose("namespace M\n{\n    public sealed class Mine\n    {\n        " + member + "\n    }\n}\n").Errors;

        Assert.Contains(errors, error => error.Contains("CS0122", StringComparison.Ordinal));
    }

    [Fact]
    public void the_attributes_the_guide_teaches_still_compile()
    {
        var errors = MapCode.Diagnose("""
            namespace M
            {
                [Moonwell.Objects.ObjectId("h001")]
                [Moonwell.Objects.AllowUnused]
                public sealed class Mine : Moonwell.Objects.Human.Units.Footman
                {
                }

                [Moonwell.Objects.BeyondLimits("Life")]
                public sealed class Other : Moonwell.Objects.Human.Units.Footman
                {
                }
            }
            """).Errors;

        Assert.Empty(errors);
    }
}
