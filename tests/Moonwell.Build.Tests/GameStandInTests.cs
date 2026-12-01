using System.Globalization;
using System.Text.RegularExpressions;

namespace Moonwell.Build.Tests
{
    /// <summary>The game stand-in that built scripts run in: the game's constants with their values, its natives as functions, and no other globals.</summary>
    public sealed class GameStandInTests
    {
        [Fact]
        public void player_counts_are_the_games_numbers()
        {
            using var game = new GameStandIn();

            Assert.Equal("number 24", game.Run("return type(bj_MAX_PLAYERS) .. ' ' .. bj_MAX_PLAYERS")[0]);
            Assert.Equal("number 28", game.Run("return type(bj_MAX_PLAYER_SLOTS) .. ' ' .. bj_MAX_PLAYER_SLOTS")[0]);
            Assert.Equal("25 26 27 24", game.Run("return bj_PLAYER_NEUTRAL_VICTIM .. ' ' .. bj_PLAYER_NEUTRAL_EXTRA .. ' ' .. PLAYER_NEUTRAL_PASSIVE .. ' ' .. PLAYER_NEUTRAL_AGGRESSIVE")[0]);
        }

        [Fact]
        public void constants_written_as_numbers_have_the_files_values()
        {
            using var game = new GameStandIn();
            var numbers = GameScriptFiles.Read().Globals
                .Where(global => global.IsConstant && global.Value != null && Regex.IsMatch(global.Value, @"^-?\d+(\.\d*)?$"))
                .ToList();

            Assert.True(numbers.Count > 100, "the files have that many constants written as numbers: " + numbers.Count);
            foreach (var global in numbers)
            {
                var value = Convert.ToDouble(game.Run($"return {global.Name}")[0], CultureInfo.InvariantCulture);
                Assert.True(double.Parse(global.Value!, CultureInfo.InvariantCulture) == value, global.Name + " = " + value);
            }

            Assert.Equal(3.14159, (double)game.Run("return bj_PI")[0], 5);
            Assert.Equal(180.0 / 3.14159, (double)game.Run("return bj_RADTODEG")[0], 5);
            Assert.Equal(6L, game.Run("return bj_MAX_INVENTORY")[0]);
            Assert.True((bool)game.Run("return math.type(bj_CAMPAIGN_OFFSET_N) == 'integer' and bj_MISSION_INDEX_N00 == bj_CAMPAIGN_OFFSET_N * 1000")[0]);
        }

        [Fact]
        public void constants_the_game_makes_with_a_native_are_distinct_values()
        {
            using var game = new GameStandIn();

            Assert.Equal("ConvertPlayerUnitEvent(20)", game.Run("return EVENT_PLAYER_UNIT_DEATH")[0]);
            Assert.True((bool)game.Run("return EVENT_PLAYER_UNIT_DEATH ~= EVENT_PLAYER_UNIT_ATTACKED")[0]);
            Assert.True((bool)game.Run("return PLAYER_STATE_RESOURCE_GOLD ~= PLAYER_STATE_RESOURCE_LUMBER")[0]);
            // Two names for one key are one value, as in the game.
            Assert.True((bool)game.Run("return OSKEY_KANA == OSKEY_HANGUL")[0]);
            Assert.Equal("ConvertMapFlag(16384)", game.Run("return MAP_LOCK_SPEED")[0]);
            Assert.Equal($"ConvertAbilityIntegerField({ObjectLua.FourCC("abpx")})", game.Run("return ABILITY_IF_BUTTON_POSITION_NORMAL_X")[0]);
            Assert.Equal("ConvertGameSpeed(2)", game.Run("return bj_CINEMODE_GAMESPEED")[0]);
        }

        [Fact]
        public void natives_and_blizzard_functions_are_functions_that_record_their_calls()
        {
            using var game = new GameStandIn();

            Assert.Equal("function function", game.Run("return type(CreateUnit) .. ' ' .. type(TriggerRegisterAnyUnitEventBJ)")[0]);
            // In _G itself, as in the game, where CoreSystem's rawget finds them.
            Assert.True((bool)game.Run("return rawget(_G, 'CreateUnit') == CreateUnit")[0]);
            Assert.Empty(game.Calls);

            // With no body, a native answers its type's zero, and nil for a handle.
            Assert.Equal("0.0 0 false  nil", game.Run("return string.format('%s %s %s %s %s', GetUnitX(nil), GetPlayerId(nil), IsUnitType(nil, nil), GetPlayerName(nil), CreateUnit(nil, 0, 0, 0, 0))")[0]);
            game.ClearCalls();

            game.Give("GetUnitX", "function(unit) return 7 end");
            Assert.Equal(7L, game.Run("CreateUnit(nil, 0, 0, 0, 0); return GetUnitX(nil)")[0]);
            Assert.Equal(new[] { "CreateUnit", "GetUnitX" }, game.Calls);

            game.ClearCalls();
            Assert.Empty(game.Calls);
        }

        [Fact]
        public void a_global_the_game_lacks_is_an_error_naming_it()
        {
            using var game = new GameStandIn();

            var error = Assert.ThrowsAny<Exception>(() => game.Run("return bj_MAX_PLAYER"));
            Assert.Contains("the game has no global 'bj_MAX_PLAYER'", error.Message);

            // Caught by the script, it still fails the next run.
            game.Lua.DoString("pcall(function() return GetUnitXX end)");
            error = Assert.Throws<InvalidOperationException>(() => game.Run("return 1"));
            Assert.Contains("GetUnitXX", error.Message);

            Assert.ThrowsAny<Exception>(() => game.Give("GetUnitXX", "function() end"));
        }

        [Fact]
        public void what_the_games_lua_lacks_reads_nil_and_a_probed_name_too()
        {
            using var game = new GameStandIn("jit");

            Assert.True((bool)game.Run("return debug == nil and io == nil and require == nil and collectgarbage == nil and dofile == nil and loadfile == nil and package == nil")[0]);
            Assert.True((bool)game.Run("return os.execute == nil and os.time ~= nil")[0]);
            Assert.True((bool)game.Run("return jit == nil and bj_lastCreatedUnit == nil")[0]);
            Assert.Equal(0L, game.Run("return bj_forLoopAIndex")[0]);
            Assert.False((bool)game.Run("return bj_meleeDefeated[3]")[0]);
        }

        [Fact]
        public void no_test_sets_the_globals_metatable_but_the_stand_in()
        {
            var tests = Path.GetFullPath(Path.Combine(TestFolders.Fixture("."), "..", ".."));
            var standIn = Path.Combine(tests, "Shared", "GameStandIn.cs");
            Assert.True(File.Exists(standIn), standIn);

            // Written in two parts, so that this file does not hold it.
            var setting = "setmetatable" + "(_G";
            var others = Directory.EnumerateFiles(tests, "*.*", SearchOption.AllDirectories)
                .Where(file => Path.GetExtension(file) is ".cs" or ".lua")
                .Where(file => !file.Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj" or "build"))
                .Where(file => !string.Equals(file, standIn, StringComparison.OrdinalIgnoreCase))
                .Where(file => File.ReadAllText(file).Contains(setting, StringComparison.Ordinal))
                .Select(file => Path.GetRelativePath(tests, file))
                .ToList();

            Assert.True(others.Count == 0, "set the game's globals with GameStandIn, not by hand: " + string.Join(", ", others));
        }
    }
}
