using System.Globalization;
using System.Text.RegularExpressions;
using KeraLua;

namespace Moonwell.Build
{
    /// <summary>
    /// Loads the compiled script in Lua without running it, as the game does first, so a script the game could not load fails the
    /// build. KeraLua's Lua is 5.4 and the game's 5.3; both allow 200 locals in a function (the workspace's game facts, 11-04).
    /// </summary>
    public static class LuaLoad
    {
        private static readonly Regex Marker = new Regex(@"^--@mw (?:(\d+):(\d+)|-)$", RegexOptions.CultureInvariant);

        private static readonly Regex Error = new Regex(@"^\[string ""[^""]*""\]:(\d+): (.*)$", RegexOptions.CultureInvariant | RegexOptions.Singleline);

        private static readonly Regex Break = new Regex(@"^break outside loop at line (\d+)", RegexOptions.CultureInvariant);

        /// <summary>Loads the script, which still has its <see cref="LineMarks"/> markers, and names the C# line of the marker above the failing line.</summary>
        /// <param name="script">The compiled script with its markers, before <see cref="LineTable.Apply"/>.</param>
        /// <param name="files">The marked files, relative to the project folder: the first is file 1.</param>
        /// <exception cref="BuildException">Lua does not load the script.</exception>
        public static void Check(string script, IReadOnlyList<string> files)
        {
            string message;
            using (var lua = new Lua())
            {
                if (lua.LoadString(script, "war3map.lua") == LuaStatus.OK)
                {
                    return;
                }

                message = lua.ToString(-1);
            }

            var error = Error.Match(message);
            if (!error.Success)
            {
                throw new BuildException("the game's Lua could not load the script CSharp.lua wrote (" + message + ")");
            }

            // Lua reports a break outside a loop at the end of its function, and names the break's own line in the message.
            var cause = error.Groups[2].Value;
            var stray = Break.Match(cause);
            var line = stray.Success ? stray.Groups[1].Value : error.Groups[1].Value;
            var where = Where(script, int.Parse(line, CultureInfo.InvariantCulture), files);
            throw new BuildException(cause.StartsWith("too many local variables", StringComparison.Ordinal)
                ? where + ": Lua allows 200 locals in a function, and the method around this line has more: each parameter, local variable and object or collection initializer is one, and so are some values the compiler keeps. Split the method"
                : where + ": the game's Lua could not load the script CSharp.lua wrote for this line (" + cause + ")");
        }

        // What Moonwell's compiled script calls where the game starts it: InitCSharp ends with it, and it makes the world every native goes through.
        private const string StartCall = "Moonwell.Generated.MapMain.Main()";

        // Runs in the state before the script: the game's functions and constants as stand-ins that take any call and any use, so the script's
        // top level and its start (the classes, not the map) run with no game; then MW_CONSTRUCT makes each declared class, and the first
        // that raises an error or calls a stand-in is kept in MW_FAILED as "line, class, what".
        private const string Preamble = """
            local names, classes = ...
            local armed, called
            local ghost = {}
            local function make(name)
              return setmetatable({ [ghost] = name }, ghost)
            end
            ghost.__index = function(self, key) return make(rawget(self, ghost) .. "." .. tostring(key)) end
            ghost.__call = function(self)
              if armed and not called then
                called = { rawget(self, ghost), debug.getinfo(2, "l").currentline }
              end
              return make(rawget(self, ghost) .. "()")
            end
            for _, op in ipairs({ "__add", "__sub", "__mul", "__div", "__mod", "__pow", "__unm", "__idiv", "__len" }) do
              ghost[op] = function() return 0 end
            end
            ghost.__concat = function() return "" end
            ghost.__lt = function() return false end
            ghost.__le = function() return false end
            for name in pairs(names) do
              if rawget(_G, name) == nil then rawset(_G, name, make(name)) end
            end
            function MW_CONSTRUCT()
              for _, name in ipairs(classes) do
                local class = _G
                for part in string.gmatch(name, "[^.]+") do
                  class = type(class) == "table" and rawget(class, part) or nil
                end
                if class ~= nil and type(class) ~= "userdata" then
                  armed, called = true, nil
                  local ok, err = pcall(class)
                  armed = false
                  if called then
                    MW_FAILED = called[2] .. "\t" .. name .. "\tcalls the game while it is declared: " .. called[1] .. " needs the game, which is not there while the build reads the class; game work starts from a reaction or the game's start"
                    return
                  elseif not ok then
                    local text = select(2, pcall(tostring, err))
                    MW_FAILED = (string.match(text, "war3map%.lua\"%]:(%d+):") or "") .. "\t" .. name .. "\tfails in the game's Lua: " .. string.gsub(text, "^%[string \"war3map%.lua\"%]:%d+: ", "")
                    return
                  end
                end
              end
            end
            """;

        /// <summary>
        /// Runs each declared class's constructor in Lua, as the game's Lua would make it, beside the run on .NET the build already made, so a
        /// constructor that works there and fails in Lua, or calls the game, fails the build. The script's top level and its start run with the game's
        /// functions and constants as stand-ins; the map's own start does not. A script that cannot be run so (a native its start needs) is left
        /// unchecked, as is a class that is not there in the Lua.
        /// </summary>
        /// <param name="script">The compiled script with its markers, before <see cref="LineTable.Apply"/>.</param>
        /// <param name="gameNames">The names common.j and Blizzard.j declare: the functions and constants.</param>
        /// <param name="classes">The full names of the declared classes.</param>
        /// <param name="files">The marked files, relative to the project folder: the first is file 1.</param>
        /// <exception cref="BuildException">A declared class's constructor fails in Lua or calls the game.</exception>
        public static void Construct(string script, IReadOnlyCollection<string> gameNames, IReadOnlyList<string> classes, IReadOnlyList<string> files)
        {
            var at = script.IndexOf(StartCall, StringComparison.Ordinal);
            if (classes.Count == 0 || at < 0)
            {
                return;
            }

            // The call is replaced where it stands, so the lines and their markers stay.
            var run = script.Remove(at, StartCall.Length).Insert(at, "MW_CONSTRUCT()");
            string? failed;
            using (var lua = new Lua())
            {
                lua.SetTop(0);
                if (lua.LoadString(Preamble, "construct") != LuaStatus.OK)
                {
                    return;
                }

                lua.NewTable();
                foreach (var name in gameNames)
                {
                    lua.PushBoolean(true);
                    lua.SetField(-2, name);
                }

                lua.NewTable();
                for (var index = 0; index < classes.Count; index++)
                {
                    lua.PushString(classes[index]);
                    lua.RawSetInteger(-2, index + 1);
                }

                if (lua.PCall(2, 0, 0) != LuaStatus.OK || lua.LoadString(run, "war3map.lua") != LuaStatus.OK || lua.PCall(0, 0, 0) != LuaStatus.OK)
                {
                    return;
                }

                lua.GetGlobal("main");
                if (lua.Type(-1) == LuaType.Function)
                {
                    lua.PCall(0, 0, 0);
                }

                lua.SetTop(0);
                lua.GetGlobal("MW_FAILED");
                failed = lua.Type(-1) == LuaType.String ? lua.ToString(-1) : null;
            }

            if (string.IsNullOrEmpty(failed))
            {
                return;
            }

            var parts = failed.Split('\t', 3);
            var line = int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var number) ? Where(script, number, files) : null;
            throw new BuildException((line == null ? string.Empty : line + ": ") + parts[1] + " " + parts[2]);
        }

        // The file and C# line of the nearest marker at or above the line, or else the line in the script without its markers.
        private static string Where(string script, int failing, IReadOnlyList<string> files)
        {
            var lines = script.Split('\n');
            var markers = 0;
            (int File, int Line)? found = null;
            for (var index = 0; index < failing && index < lines.Length; index++)
            {
                var marker = Marker.Match(lines[index].Trim());
                if (marker.Success)
                {
                    markers++;
                    found = marker.Groups[1].Success
                        ? (int.Parse(marker.Groups[1].Value, CultureInfo.InvariantCulture), int.Parse(marker.Groups[2].Value, CultureInfo.InvariantCulture))
                        : null;
                }
            }

            return found is { } at && at.File >= 1 && at.File <= files.Count
                ? files[at.File - 1] + ":" + at.Line.ToString(CultureInfo.InvariantCulture)
                : "war3map.lua:" + (failing - markers).ToString(CultureInfo.InvariantCulture);
        }
    }
}
