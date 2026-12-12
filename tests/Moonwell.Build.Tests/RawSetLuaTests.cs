using System.Globalization;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>A raw Set of a hero's field on a unit, of an empty choice text and of an empty name, in the compiled script.</summary>
    [Collection("Builds 5")]
    public sealed class RawSetLuaTests : IClassFixture<RawSetLuaTests.CompiledRawSets>
    {
        private readonly CompiledRawSets compiled;

        public RawSetLuaTests(CompiledRawSets compiled)
        {
            this.compiled = compiled;
        }

        [Fact]
        public void a_set_by_id_does_nothing_in_lua_in_a_class_left_out_and_in_one_that_runs()
        {
            var leftOut = LeftOutClasses.Find(compiled.AssemblyPath, compiled.Declarations.Objects, compiled.Declarations.Used);
            Assert.Equal(new[] { "Objects.Declares" }, leftOut.Keys.OrderBy(name => name, StringComparer.Ordinal));

            using var game = compiled.Start();

            // Runs is made once while the build constructs the declared classes in Lua, and once here; neither stops the script.
            Assert.Equal("made 2", Convert.ToString(game.Run("return Objects.Report.Made()")[0], CultureInfo.InvariantCulture));
        }

        public sealed class CompiledRawSets : ObjectLuaTests.CompiledObjects
        {
            public CompiledRawSets()
                : base("RawSets")
            {
            }
        }
    }
}
