using Moonwell.Tool;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>An error that stops the map class from being made is written to the log and shown on the screen, in the game's Lua.</summary>
    [Collection("Builds 5")]
    [Trait("Loads", "BuiltMap")]
    public sealed class MapStartErrorTests : IDisposable
    {
        private const string Throw = "#if MOONWELL_LUA\n            throw new System.InvalidOperationException(\"boom in the map\");\n#endif\n";

        private readonly TestFolders folders;

        public MapStartErrorTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Theory]
        [InlineData("constructor")]
        [InlineData("static constructor")]
        [InlineData("field initializer")]
        [InlineData("component")]
        public void an_error_while_the_map_is_made_reaches_the_log_and_the_screen(string where)
        {
            var project = folders.TemporaryCopyOf("Terrain");
            var map = File.ReadAllText(Path.Combine(project, "Map.cs"));
            switch (where)
            {
                case "constructor":
                    map = map.Replace("            Components.Add(new Probe());", "            Components.Add(new Probe());\n" + Throw);
                    break;
                case "static constructor":
                    map = map.Replace("        public TerrainMap()", "        static TerrainMap()\n        {\n" + Throw + "        }\n\n        public TerrainMap()");
                    break;
                case "field initializer":
                    map = map.Replace("        public TerrainMap()", "        private readonly int boom = Fail();\n\n        private static int Fail()\n        {\n" + Throw + "            return 1;\n        }\n\n        public TerrainMap()");
                    break;
                default:
                    var probe = File.ReadAllText(Path.Combine(project, "Probe.cs"));
                    File.WriteAllText(Path.Combine(project, "Probe.cs"), probe.Replace("        public override void OnGameStart()", "        public Probe()\n        {\n" + Throw + "        }\n\n        public override void OnGameStart()"));
                    break;
            }

            File.WriteAllText(Path.Combine(project, "Map.cs"), map);
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);

            var script = File.ReadAllText(Path.Combine(project, "build", "Terrain", "war3map.lua"));
            using var game = new GameStandIn();
            game.Give("Preload", "function(text) LOGGED = (rawget(_G, 'LOGGED') or '') .. text .. '\\n' end");
            game.Give("DisplayTimedTextToPlayer", "function(player, x, y, seconds, text) SHOWN = (rawget(_G, 'SHOWN') or '') .. text .. '\\n' end");
            game.Give("TimerStart", "function(timer, timeout, periodic, callback) LATER = rawget(_G, 'LATER') or {}; LATER[#LATER + 1] = callback end");
            game.Run(script);
            game.Run("main()");
            game.Run("local later = rawget(_G, 'LATER') or {}; for i = 1, #later do later[i]() end");

            var logged = (string)game.Run("return rawget(_G, 'LOGGED') or ''")[0];
            Assert.Contains("Moonwell: Moonwell.Map failed: boom in the map", logged);
            var shown = (string)game.Run("return rawget(_G, 'SHOWN') or ''")[0];
            Assert.Contains("Moonwell: Moonwell.Map failed", shown);
        }
    }
}
