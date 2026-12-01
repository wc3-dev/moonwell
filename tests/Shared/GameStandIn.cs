#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Moonwell.Generator;

namespace Moonwell.TestLua;

/// <summary>
/// A Lua host with the game's globals stood in for, made from the game's own common.j and Blizzard.j, for running a built
/// script outside the game. It is the one place a test sets the globals' metatable (GameStandInTests checks that).
/// <para>
/// Every native of common.j and every function of Blizzard.j is a function in _G, as in the game, that records its call
/// (Calls) and gives what a body given with Give gives, or else the zero of its type (0, 0.0, false, the empty string) and
/// nil for a handle; FourCC, which the game's Lua adds, works. Every global of the two files has its value: a number,
/// boolean or string as the file writes it, computed in order as the game computes it. Where the file computes a global
/// with a native that makes a handle, as every event and type constant (EVENT_PLAYER_UNIT_DEATH =
/// ConvertPlayerUnitEvent(20)), the native's stand-in gives the call written out, "ConvertPlayerUnitEvent(20)": the same
/// call gives the same value, two different calls two values, and an error message shows which. The files' player
/// counts come from natives too, which answer as the game does: bj_MAX_PLAYERS (GetBJMaxPlayers()) is 24 and
/// bj_MAX_PLAYER_SLOTS (GetBJMaxPlayerSlots()) is 28.
/// </para>
/// <para>
/// Reading any other global the script has not set (to nil too) is an error naming it (strict), and is kept so that Run
/// fails even when the script's own error handling caught it. A global the game leaves out (debug, io, require and so on)
/// reads nil, as in the game, and so do the two a built script probes (named in the prelude); a test that probes a name
/// on purpose passes it to the constructor. Lua's own libraries stay, but those the game's Lua lacks are taken out:
/// collectgarbage, dofile, loadfile, debug, io, package, require, and of os all but clock, date, difftime and time (game
/// facts, Lua runtime). print does nothing, as nothing shows it in the game.
/// </para>
/// </summary>
public sealed class GameStandIn : IDisposable
{
    // The answers of the natives the files' global numbers are computed with: the game's player slots (Player.PlayableSlots
    // and Player.MaxSlots in Moonwell) and the four neutral players after them, as FakeWorld has them.
    private static readonly (string Native, int Value)[] Counts =
    {
        ("GetBJMaxPlayers", Player.PlayableSlots),
        ("GetBJMaxPlayerSlots", Player.MaxSlots),
        ("GetPlayerNeutralAggressive", Player.PlayableSlots),
        ("GetBJPlayerNeutralVictim", Player.PlayableSlots + 1),
        ("GetBJPlayerNeutralExtra", Player.PlayableSlots + 2),
        ("GetPlayerNeutralPassive", Player.MaxSlots - 1),
    };

    private static readonly Lazy<string> Prelude = new Lazy<string>(() => Make(GameScriptFiles.Read()));

    private readonly NLua.LuaTable control;

    /// <summary>A new Lua host with the game's globals; <paramref name="probed"/> names globals the test reads on purpose, which read nil.</summary>
    public GameStandIn(params string[] probed)
        : this(new NLua.Lua(), probed)
    {
    }

    /// <summary>
    /// The game's globals in a Lua host the test made: what it set before stays (a hook it set with debug, which the game
    /// lacks, keeps running). <paramref name="probed"/> names globals the test reads on purpose, which read nil.
    /// </summary>
    public GameStandIn(NLua.Lua lua, params string[] probed)
    {
        Lua = lua;
        // The game's Lua strings are UTF-8 bytes; NLua's own default, ASCII, turns every other letter into '?'.
        lua.State.Encoding = Encoding.UTF8;
        control = (NLua.LuaTable)lua.DoString(Prelude.Value, "game stand-in")[0];
        foreach (var name in probed)
        {
            Call("allow", name);
        }
    }

    /// <summary>The Lua host.</summary>
    public NLua.Lua Lua { get; }

    /// <summary>The names of the natives and Blizzard.j functions called since the globals were set or since ClearCalls, in order.</summary>
    public IReadOnlyList<string> Calls
    {
        get
        {
            var joined = (string)Call("calls")[0];
            return joined.Length == 0 ? Array.Empty<string>() : joined.Split('\n');
        }
    }

    /// <summary>Forgets the calls made so far.</summary>
    public void ClearCalls()
    {
        Call("clear");
    }

    /// <summary>Gives a native or Blizzard.j function a body, a Lua function expression; its calls are still recorded.</summary>
    public void Give(string native, string function)
    {
        var body = (NLua.LuaFunction)Lua.DoString("return " + function, native)[0];
        Call("give", native, body);
    }

    /// <summary>
    /// Runs a chunk named as given, and fails when it or anything before it read a global the game lacks, even where the
    /// script's own error handling caught the error.
    /// </summary>
    public object[] Run(string chunk, string name = "chunk")
    {
        var results = Lua.DoString(chunk, name);
        var unknown = (string)Call("unknown")[0];
        if (unknown.Length > 0)
        {
            throw new InvalidOperationException("the script read globals the game does not have: " + string.Join(", ", unknown.Split('\n').Distinct()));
        }

        return results;
    }

    public void Dispose()
    {
        control.Dispose();
        Lua.Dispose();
    }

    private object[] Call(string function, params object[] arguments)
    {
        using var lua = (NLua.LuaFunction)control[function];
        return lua.Call(arguments);
    }

    // The prelude: the libraries the game lacks taken out, the metatable, and the files' globals in order.
    private static string Make(JassScripts scripts)
    {
        var lua = new StringBuilder();
        lua.AppendLine("""
            collectgarbage = nil
            dofile = nil
            loadfile = nil
            debug = nil
            io = nil
            package = nil
            require = nil
            os = { clock = os.clock, date = os.date, difftime = os.difftime, time = os.time }
            print = function(...) end
            -- The one global the game's Lua adds to common.j's and Blizzard.j's, which World Editor's part of the script calls.
            FourCC = function(id) return (string.unpack('>I4', id)) end
            """);
        // Each native's answer when it has no body: the zero of a number, false, the empty string, and nil for a handle (true
        // here, as a table holds no nil).
        lua.Append("local natives = {");
        foreach (var function in scripts.Functions.DistinctBy(function => function.Name, StringComparer.Ordinal))
        {
            lua.Append(function.Name).Append(" = ").Append(Zero(function.Returns) ?? "true").Append(", ");
        }

        lua.AppendLine("}");
        lua.Append("local declared = {");
        foreach (var global in scripts.Globals)
        {
            lua.Append(global.Name).Append(" = true, ");
        }

        lua.AppendLine("}");
        lua.AppendLine("""
            local absent = { collectgarbage = true, dofile = true, loadfile = true, debug = true, io = true, package = true, require = true }
            -- The globals a built script reads before it knows whether the build wrote them: core's IsTree reads MoonwellTrees
            -- and the native world's placed destructables MoonwellPlacedDestructables (NativeWorld's templates), each nil in a
            -- map that has none. A test adds the names it reads on purpose.
            local allowed = { MoonwellTrees = true, MoonwellPlacedDestructables = true }
            -- The globals the script set, nil included: World Editor's part sets gg_cam_Intro = CreateCameraSetup(), nil here.
            local assigned = {}
            local bodies = {}
            local calls = {}
            local unknown = {}
            local loading = true
            local function standIn(name)
              return function(...)
                calls[#calls + 1] = name
                local body = bodies[name]
                if body ~= nil then
                  return body(...)
                end
                local answer = natives[name]
                if answer ~= true then
                  return answer
                end
                if loading then
                  -- A handle made in a global's initializer: the call written out, so that distinct constants stay distinct.
                  local arguments = table.pack(...)
                  for i = 1, arguments.n do
                    arguments[i] = tostring(arguments[i])
                  end
                  return name .. '(' .. table.concat(arguments, ', ', 1, arguments.n) .. ')'
                end
                return nil
              end
            end
            setmetatable(_G, { __index = function(_, name)
              if natives[name] ~= nil or declared[name] or absent[name] or allowed[name] or assigned[name] then
                return nil
              end
              unknown[#unknown + 1] = tostring(name)
              error("the game has no global '" .. tostring(name) .. "'", 2)
            end, __newindex = function(globals, name, value)
              assigned[name] = true
              rawset(globals, name, value)
            end })
            -- The natives are in _G itself, as in the game: rawget finds them (CoreSystem's namespaces check with it), and a
            -- native the script replaces or wraps is replaced.
            for name in pairs(natives) do
              rawset(_G, name, standIn(name))
            end
            """);
        foreach (var (native, value) in Counts)
        {
            lua.Append("bodies.").Append(native).Append(" = function() return ").Append(value.ToString(CultureInfo.InvariantCulture)).AppendLine(" end");
        }

        foreach (var global in scripts.Globals)
        {
            lua.Append(global.Name).Append(" = ").AppendLine(ValueOf(global));
        }

        lua.AppendLine("""
            loading = false
            calls = {}
            return {
              allow = function(name) allowed[name] = true end,
              give = function(name, body)
                if natives[name] == nil then
                  error("the game has no native or Blizzard.j function '" .. tostring(name) .. "'", 2)
                end
                bodies[name] = body
              end,
              calls = function() return table.concat(calls, '\n') end,
              clear = function() calls = {} end,
              unknown = function() return table.concat(unknown, '\n') end,
            }
            """);
        return lua.ToString();
    }

    // The zero of a number, boolean or string type in Lua; null for a handle type or nothing.
    private static string? Zero(string type) => type switch
    {
        "integer" => "0",
        "real" => "0.0",
        "boolean" => "false",
        "string" => "''",
        _ => null,
    };

    // A global's value in Lua: an array is a table whose unset entries read the type's default, as the game's arrays do; a
    // global with no initializer has the type's default (a string's is null, nil); an initializer is its Jass written as Lua.
    private static string ValueOf(JassGlobal global)
    {
        var initial = global.Type == "string" ? "nil" : Zero(global.Type) ?? "nil";
        if (global.IsArray)
        {
            return initial == "nil" ? "{}" : "setmetatable({}, { __index = function() return " + initial + " end })";
        }

        if (global.Value == null)
        {
            return initial;
        }

        // A string stays as it is (Jass's escapes are Lua's); outside strings a rawcode is its number, $ starts a hex number,
        // null is nil, != is ~=, and an integer's / divides whole.
        return JassToken.Replace(global.Value, token => token.Value switch
        {
            ['"', ..] => token.Value,
            ['\'', ..] => token.Groups["rawcode"].Value.Aggregate(0L, (sum, letter) => (sum * 256) + letter).ToString(CultureInfo.InvariantCulture),
            ['$', ..] => "0x" + token.Value[1..],
            "null" => "nil",
            "!=" => "~=",
            _ => global.Type == "integer" ? "//" : "/",
        });
    }

    private static readonly Regex JassToken = new Regex(@"""(?:[^""\\]|\\.)*""|'(?<rawcode>[^']{1,4})'|\$[0-9A-Fa-f]+|\bnull\b|!=|/");
}

/// <summary>The game's common.j and Blizzard.j, found as a build finds them and read as the generator reads them.</summary>
internal static class GameScriptFiles
{
    public static JassScripts Read()
    {
        var (common, blizzard) = Moonwell.Build.GameScripts.Find(null, Moonwell.Build.GameScripts.CacheRoot);
        return Jass.Read(File.ReadAllText(common), File.ReadAllText(blizzard));
    }
}
