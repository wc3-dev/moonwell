using Xunit;
using static Moonwell.Build.ModelFiles;

namespace Moonwell.Build.Tests
{
    /// <summary>The tables of models for frames (decision 399): their typed names, and what a wrong line says.</summary>
    public sealed class ModelFilesTests
    {
        [Fact]
        public void a_table_gives_a_class_of_paths()
        {
            var table = Parse(@"Windows\Unit Portraits.models.csv", "Name,Model,Facing,Color\nFootman,Units/Human/Footman/Footman.mdx,30,blue\nGrunt,Units\\Orc\\Grunt\\Grunt.mdx,,\n");

            var written = Names(new[] { table });

            Assert.Contains("    public static class Models\n", written);
            Assert.Contains("        public static class UnitPortraits\n", written);
            Assert.Contains("            public const string Footman = \"Windows\\\\Unit Portraits.Footman.mdx\";\n", written);
            Assert.Equal(new ModelFiles.Row("Footman", "Footman", 2, @"Units\Human\Footman\Footman.mdx", 30.0f, 1), table.Rows[0]);
            Assert.Equal(new ModelFiles.Row("Grunt", "Grunt", 3, @"Units\Orc\Grunt\Grunt.mdx", 0.0f, 0), table.Rows[1]);
        }

        [Theory]
        [InlineData("Name,Model,Scale\n", @"assets\P.models.csv:1: no column Scale; a models table has Name, Model, Facing, Color")]
        [InlineData("Name,Facing\n", @"assets\P.models.csv:1: no column Model")]
        [InlineData("Name,Model\nA,a.mdx\na,b.mdx\n", @"assets\P.models.csv:3: two rows make the name A")]
        [InlineData("Name,Model\nA,Footman\n", @"assets\P.models.csv:2: Model is the path of one of the game's models, as Units\Human\Footman\Footman.mdx, not Footman")]
        [InlineData("Name,Model,Facing\nA,a.mdx,left\n", @"assets\P.models.csv:2: Facing is how far the model turns from facing the player, in degrees from -360 to 360, not left")]
        [InlineData("Name,Model,Color\nA,a.mdx,mauve\n", @"assets\P.models.csv:2: Color is a player colour, not mauve: Red, Blue,")]
        public void a_wrong_line_is_named(string text, string message)
        {
            var failure = Assert.Throws<BuildException>(() => Parse("P.models.csv", text));

            Assert.StartsWith(message, failure.Message);
        }
    }
}
