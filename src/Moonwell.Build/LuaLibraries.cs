using System.Text;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Moonwell.Build
{
    /// <summary>
    /// The map's own Lua libraries: the <c>.lua</c> files in the project's <c>lua</c> folder, linked into the script before the
    /// map's code in the order of their paths, and the C# the map calls them through, written before the compile from the
    /// LuaLS comments above each function (decision 255). A global function or one of a global table (<c>function Push(...)</c>,
    /// <c>function Knockback.push(...)</c>) gets a static method of the class <c>Lua.Knockback</c>, named after the table, or after
    /// the file for a global function; a method (<c>T:f</c>), a local function and one marked <c>---@private</c> are left out. A global
    /// whose comments type it (<c>---@type integer</c> above <c>udg_Gold = 0</c>) gets a property. A function's call is refused inside
    /// <c>Local.For</c> unless its comments hold <c>---@localsafe</c> (decision 256).
    /// <para>
    /// A file whose comments before its first statement hold <c>---@bindings explicit</c> gets bindings only for the functions and typed
    /// globals whose own comments hold <c>---@binding</c>, so a library of thousands of functions (an imported JASS map) is not bound
    /// whole; any other file binds everything it does not mark <c>---@private</c>.
    /// </para>
    /// <para>
    /// A parameter that is not optional and whose type is a reference type that cannot be nil (a Moonwell object, a game handle, a
    /// string, a callback) is checked first: null throws an <see cref="ArgumentNullException"/> naming the Lua function and the parameter,
    /// not an error far inside the library. An optional parameter is <c>T? id = null</c> when every parameter after it is optional
    /// too, and <c>T? id</c> otherwise (C# allows a default only before other defaults). A callback keeps each argument's optionality:
    /// <c>fun(line: string?)</c> is <c>Action&lt;string?&gt;</c>, and a non-optional reference argument is passed on with <c>!</c>.
    /// </para>
    /// </summary>
    public static class LuaLibraries
    {
        /// <summary>The bindings' file name in the generated folder, which the map's project compiles.</summary>
        public const string FileName = "LuaLibraries.g.cs";

        // The game's handle types, as Moonwell.Natives declares them; a library's comment names them as common.j does.
        private static readonly HashSet<string> Handles = new HashSet<string>(
            ("agent player widget unit destructable item ability buff force group trigger triggercondition triggeraction timer location region rect "
            + "boolexpr sound conditionfunc filterfunc unitpool itempool race alliancetype racepreference gamestate igamestate fgamestate playerstate "
            + "playerscore playergameresult unitstate aidifficulty eventid gameevent playerevent playerunitevent unitevent limitop widgetevent dialogevent "
            + "unittype gamespeed gamedifficulty gametype mapflag mapvisibility mapsetting mapdensity mapcontrol minimapicon playerslotstate volumegroup "
            + "camerafield camerasetup playercolor placement startlocprio raritycontrol blendmode texmapflags effect effecttype weathereffect "
            + "terraindeformation fogstate fogmodifier dialog button quest questitem defeatcondition timerdialog leaderboard multiboard multiboarditem "
            + "trackable gamecache version itemtype texttag attacktype damagetype weapontype soundtype lightning pathingtype mousebuttontype animtype "
            + "subanimtype image ubersplat hashtable framehandle originframetype framepointtype textaligntype frameeventtype oskeytype metakeytype "
            + "movetype targetflag armortype heroattribute defensetype regentype unitcategory pathingflag commandbuttoneffect fogstyle loadoutslot").Split(' '),
            StringComparer.Ordinal);

        // A handle the runtime has an object for: the C# type and how each way is converted.
        private static readonly Dictionary<string, string> Objects = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["unit"] = "Unit",
            ["item"] = "Item",
            ["destructable"] = "Destructable",
            ["player"] = "Player",
        };

        private static readonly Regex Function = new Regex(@"^function\s+([A-Za-z_][A-Za-z0-9_]*)(?:\.([A-Za-z_][A-Za-z0-9_]*))?\s*\(([^)]*)\)", RegexOptions.Compiled);

        private static readonly Regex Param = new Regex(@"^---\s*@param\s+([A-Za-z_][A-Za-z0-9_]*|\.\.\.)(\??)\s+(.+)$", RegexOptions.Compiled);

        private static readonly Regex Return = new Regex(@"^---\s*@return\s+(.+)$", RegexOptions.Compiled);

        private static readonly Regex TypeComment = new Regex(@"^---\s*@type\s+(.+)$", RegexOptions.Compiled);

        private static readonly Regex Global = new Regex(@"^([A-Za-z_][A-Za-z0-9_]*)\s*=(?!=)", RegexOptions.Compiled);

        /// <summary>The project's Lua libraries, by path relative to its <c>lua</c> folder, in ordinal order of those paths.</summary>
        /// <param name="project">The map project.</param>
        public static IReadOnlyList<string> Files(MapProject project)
        {
            var folder = Path.Combine(project.Folder, "lua");
            return Directory.Exists(folder)
                ? Directory.GetFiles(folder, "*.lua", SearchOption.AllDirectories).OrderBy(path => Path.GetRelativePath(folder, path).Replace('\\', '/'), StringComparer.Ordinal).ToList()
                : new List<string>();
        }

        /// <summary>Writes the bindings into the project's generated folder, or removes an earlier build's when the map has no library.</summary>
        /// <param name="project">The map project.</param>
        /// <returns>The path of the written file; null when there is none.</returns>
        public static string? WriteBindings(MapProject project)
        {
            var path = Path.Combine(project.GeneratedFolder, FileName);
            var files = Files(project);
            if (files.Count == 0)
            {
                if (File.Exists(path))
                {
                    File.Delete(path);
                }

                return null;
            }

            var classes = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                var relative = Path.GetRelativePath(project.Folder, file).Replace('\\', '/');
                foreach (var (table, method) in Bindings(File.ReadAllLines(file), ClassOf(file), relative))
                {
                    if (!classes.TryGetValue(table, out var methods))
                    {
                        classes[table] = methods = new List<string>();
                    }

                    methods.Add(method);
                }
            }

            var text = new StringBuilder();
            text.Append("// Generated by Moonwell's build from the map's Lua libraries. Do not edit; every build writes it anew.\n");
            text.Append("#nullable enable\n");
            text.Append("namespace Lua\n{\n");
            foreach (var (table, methods) in classes)
            {
                text.Append($"    /// <summary>The Lua library's functions of {table}, as its comments type them.</summary>\n");
                text.Append($"    public static partial class {Identifier(table)}\n    {{\n");
                text.Append(string.Join("\n", methods));
                text.Append("    }\n\n");
            }

            text.Append("}\n");
            Directory.CreateDirectory(project.GeneratedFolder);
            GeneratedFile.Write(path, text.ToString());
            return path;
        }

        /// <summary>The C# of one file's functions: for each, the table it goes under and its two methods.</summary>
        /// <param name="lines">The file's lines.</param>
        /// <param name="fileClass">The class a global function goes under, made from the file's name.</param>
        /// <param name="relative">The file's path in the project, for the summaries.</param>
        internal static IEnumerable<(string Table, string Method)> Bindings(IReadOnlyList<string> lines, string fileClass, string relative)
        {
            var explicitOnly = IsExplicit(lines);
            var comments = new List<string>();
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith("---", StringComparison.Ordinal))
                {
                    comments.Add(line);
                    continue;
                }

                var atTop = raw.Length > 0 && !char.IsWhiteSpace(raw[0]);
                var hidden = IsPrivate(comments) || (explicitOnly && !HasBinding(comments));
                var found = Function.Match(line);
                if (found.Success && atTop && !hidden)
                {
                    var table = found.Groups[2].Success ? found.Groups[1].Value : fileClass;
                    var name = found.Groups[2].Success ? found.Groups[2].Value : found.Groups[1].Value;
                    var lua = found.Groups[2].Success ? found.Groups[1].Value + "." + name : name;
                    var parameters = found.Groups[3].Value.Split(',').Select(one => one.Trim()).Where(one => one.Length > 0).ToList();
                    yield return (table, Method(lua, name, parameters, comments, relative));
                }
                else if (atTop && !hidden && Global.Match(line) is { Success: true } global
                    && comments.Select(comment => TypeComment.Match(comment)).FirstOrDefault(match => match.Success) is { } typed)
                {
                    yield return (fileClass, Variable(global.Groups[1].Value, ReadType(typed.Groups[1].Value), relative));
                }

                comments.Clear();
            }
        }

        /// <summary>
        /// The top-level functions and globals of one file that <see cref="Bindings"/> leaves out, for a build error that names one: a
        /// function or global of an explicit file with no <c>---@binding</c> above it, one marked <c>---@private</c>, and a global with
        /// no <c>---@type</c> comment (which is never bound).
        /// </summary>
        /// <param name="lines">The file's lines.</param>
        /// <param name="fileClass">The class a global function goes under, made from the file's name.</param>
        internal static IReadOnlyList<HiddenName> Hidden(IReadOnlyList<string> lines, string fileClass)
        {
            var found = new List<HiddenName>();
            var explicitOnly = IsExplicit(lines);
            var comments = new List<string>();
            for (var i = 0; i < lines.Count; i++)
            {
                var raw = lines[i];
                var line = raw.Trim();
                if (line.StartsWith("---", StringComparison.Ordinal))
                {
                    comments.Add(line);
                    continue;
                }

                if (raw.Length > 0 && !char.IsWhiteSpace(raw[0]))
                {
                    var isPrivate = IsPrivate(comments);
                    var marked = HasBinding(comments);
                    var unmarked = explicitOnly && !marked;
                    var function = Function.Match(line);
                    if (function.Success)
                    {
                        if (isPrivate || unmarked)
                        {
                            found.Add(new HiddenName(function.Groups[2].Success ? function.Groups[1].Value : fileClass,
                                function.Groups[2].Success ? function.Groups[2].Value : function.Groups[1].Value, i + 1, isPrivate, false, marked, false));
                        }
                    }
                    else if (Global.Match(line) is { Success: true } global)
                    {
                        var untyped = !comments.Any(comment => TypeComment.IsMatch(comment));
                        if (isPrivate || unmarked || untyped)
                        {
                            found.Add(new HiddenName(fileClass, global.Groups[1].Value, i + 1, isPrivate, true, marked, untyped));
                        }
                    }
                }

                comments.Clear();
            }

            return found;
        }

        /// <summary>One name <see cref="Hidden"/> found.</summary>
        /// <param name="Table">The class C# would find it under.</param>
        /// <param name="Name">The name.</param>
        /// <param name="Line">Its line in the file, counted from 1.</param>
        /// <param name="Private">True when its comments hold <c>---@private</c>.</param>
        /// <param name="IsGlobal">True for a global variable, false for a function.</param>
        /// <param name="Marked">True when its comments hold <c>---@binding</c>.</param>
        /// <param name="Untyped">True for a global with no <c>---@type</c> comment.</param>
        internal sealed record HiddenName(string Table, string Name, int Line, bool Private, bool IsGlobal, bool Marked, bool Untyped);

        /// <summary>The class a library file's names go under (<c>OldMap</c> for <c>old_map.lua</c>).</summary>
        /// <param name="file">The file's path.</param>
        internal static string ClassName(string file) => ClassOf(file);

        /// <summary>Whether the comments before the file's first statement hold ---@bindings explicit.</summary>
        /// <param name="lines">The file's lines.</param>
        internal static bool ExplicitBindings(IReadOnlyList<string> lines) => IsExplicit(lines);

        private static bool IsPrivate(List<string> comments) => comments.Any(comment => Regex.IsMatch(comment, @"^---\s*@private\b"));

        private static bool HasBinding(List<string> comments) => comments.Any(comment => Regex.IsMatch(comment, @"^---\s*@binding\b"));

        // Whether the comments before the file's first statement hold ---@bindings explicit, which binds a function or global only
        // when its own comments hold ---@binding.
        // shortcut: a marker inside a --[[ block comment is not read; write it as ---@bindings explicit lines.
        private static bool IsExplicit(IReadOnlyList<string> lines)
        {
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.Length > 0 && !line.StartsWith("--", StringComparison.Ordinal))
                {
                    return false;
                }

                if (Regex.IsMatch(line, @"^---\s*@bindings\s+explicit\b"))
                {
                    return true;
                }
            }

            return false;
        }

        // The public method, which turns Moonwell's objects into handles and back, and the private one CSharp.lua writes as the call.
        private static string Method(string lua, string name, List<string> parameters, List<string> comments, string relative)
        {
            var types = new Dictionary<string, (string Type, bool Optional)>(StringComparer.Ordinal);
            string? returns = null;
            var summary = new List<string>();
            var localSafe = false;
            foreach (var comment in comments)
            {
                if (Param.Match(comment) is { Success: true } param)
                {
                    types[param.Groups[1].Value] = (ReadType(param.Groups[3].Value), param.Groups[2].Value == "?");
                }
                else if (Return.Match(comment) is { Success: true } ret)
                {
                    returns ??= ReadType(ret.Groups[1].Value);
                }
                else if (Regex.IsMatch(comment, @"^---\s*@localsafe\b"))
                {
                    localSafe = true;
                }
                else if (!Regex.IsMatch(comment, @"^---\s*@"))
                {
                    summary.Add(comment.Substring(3).Trim());
                }
            }

            var outer = new List<string>();
            var inner = new List<string>();
            var passed = new List<string>();
            var checks = new List<string>();
            var named = parameters.Where(one => one != "...").ToList();
            var optionals = named.Select(one => types.TryGetValue(one, out var typed) && (typed.Optional || IsOptional(typed.Type))).ToList();
            for (var n = 0; n < named.Count; n++)
            {
                var (luaType, _) = types.TryGetValue(named[n], out var typed) ? typed : ("any", false);
                var optional = optionals[n];
                var id = Identifier(named[n]);
                var type = Map(Bare(luaType));
                // C# allows a default only when every parameter after it has one (CS1737).
                var defaulted = optional && optionals.Skip(n + 1).All(later => later);
                outer.Add(type.CSharp + (optional ? "? " + id + (defaulted ? " = null" : string.Empty) : " " + id));
                inner.Add(type.Raw + (optional || !type.Value ? "? " : " ") + id);
                passed.Add(type.ToRaw(id, optional));
                if (!optional && type.NeverNil)
                {
                    checks.Add(named[n]);
                }
            }

            var call = Identifier(name) + "__lua(" + string.Join(", ", passed) + ")";
            // Through _G: CSharp.lua makes each method a local of its class, which a bare name would reach instead (I65).
            var template = "_G." + lua + "(" + string.Join(", ", Enumerable.Range(0, passed.Count).Select(n => "{" + n + "}")) + ")";
            string result, rawResult, body;
            if (returns == null)
            {
                result = rawResult = "void";
                body = call;
            }
            else
            {
                var type = Map(Bare(returns));
                var nullable = IsOptional(returns) || !type.Value;
                result = type.CSharp + (nullable ? "?" : string.Empty);
                rawResult = type.Raw + (nullable ? "?" : string.Empty);
                body = type.FromRaw(call, false);
            }

            var text = new StringBuilder();
            var described = summary.Count > 0 ? string.Join(" ", summary) : $"{lua} of {relative}.";
            text.Append($"        /// <summary>{Escape(described)}</summary>\n");
            if (!localSafe)
            {
                text.Append("        [global::Moonwell.LuaLibrary]\n");
            }

            if (checks.Count == 0)
            {
                text.Append($"        public static {result} {Identifier(name)}({string.Join(", ", outer)}) => {body};\n\n");
            }
            else
            {
                // A null the library cannot take is refused here, naming the function and the parameter, not far inside the library.
                text.Append($"        public static {result} {Identifier(name)}({string.Join(", ", outer)})\n        {{\n");
                foreach (var parameter in checks)
                {
                    text.Append($"            if ({Identifier(parameter)} is null)\n            {{\n                throw new global::System.ArgumentNullException(\"{parameter}\", \"{lua} was given null\");\n            }}\n\n");
                }

                text.Append($"            {(returns == null ? string.Empty : "return ")}{body};\n        }}\n\n");
            }

            text.Append($"        /// @CSharpLua.Template = \"{template}\"\n");
            text.Append($"        private static {rawResult} {Identifier(name)}__lua({string.Join(", ", inner)}) => throw new global::System.InvalidOperationException(\"{lua} is Lua, which runs only in the game\");\n");
            return text.ToString();
        }

        // A global the comments type (---@type integer above udg_Gold = 0) as a property; its set is refused inside Local.For.
        private static string Variable(string name, string luaType, string relative)
        {
            var type = Map(Bare(luaType));
            var nullable = IsOptional(luaType) || !type.Value;
            var csharp = type.CSharp + (nullable ? "?" : string.Empty);
            var raw = type.Raw + (nullable ? "?" : string.Empty);
            var id = Identifier(name);
            var text = new StringBuilder();
            text.Append($"        /// <summary>{Escape(name)} of {Escape(relative)}.</summary>\n");
            text.Append($"        public static {csharp} {id} {{ get => {type.FromRaw(id + "__get()", false)}; set => {id}__set({type.ToRaw("value", nullable)}); }}\n\n");
            text.Append($"        /// @CSharpLua.Template = \"_G.{name}\"\n");
            text.Append($"        private static {raw} {id}__get() => throw new global::System.InvalidOperationException(\"{name} is Lua, which runs only in the game\");\n\n");
            text.Append($"        /// @CSharpLua.Template = \"_G.{name} = {{0}}\"\n");
            text.Append("        [global::Moonwell.LuaLibrary]\n");
            text.Append($"        private static void {id}__set({raw} value) => throw new global::System.InvalidOperationException(\"{name} is Lua, which runs only in the game\");\n");
            return text.ToString();
        }

        // A LuaLS type as C#: the type the map sees, the type the call takes, whether it is a value type, and how a value goes
        // to the call (given whether it may be null) and back (given whether it must not be null, as a callback's argument).
        private static LuaType Map(string luaType)
        {
            switch (luaType)
            {
                case "number":
                    return new LuaType("float", "float", true, false, (id, _) => id, (value, _) => value);
                case "integer":
                    return new LuaType("int", "int", true, false, (id, _) => id, (value, _) => value);
                case "string":
                    return new LuaType("string", "string", false, true, (id, _) => id, (value, sure) => value + (sure ? "!" : string.Empty));
                case "boolean":
                    return new LuaType("bool", "bool", true, false, (id, _) => id, (value, _) => value);
            }

            if (Objects.TryGetValue(luaType, out var moonwell))
            {
                var type = "global::Moonwell." + moonwell;
                return new LuaType(type, "global::Moonwell." + luaType, false, true, (id, optional) => id + (optional ? "?" : string.Empty) + ".Handle", (value, sure) => type + ".Of(" + value + ")" + (sure ? "!" : string.Empty));
            }

            if (Handles.Contains(luaType))
            {
                var type = "global::Moonwell." + luaType;
                return new LuaType(type, type, false, true, (id, _) => id, (value, sure) => value + (sure ? "!" : string.Empty));
            }

            if (Regex.Match(luaType, @"^fun\((.*)\)(?::(.+))?$") is { Success: true } function && !function.Groups[1].Value.Contains("fun(", StringComparison.Ordinal))
            {
                return Callback(function.Groups[1].Value, function.Groups[2].Success ? function.Groups[2].Value.Trim() : null);
            }

            // shortcut: a table, a union or a list is passed as it is, typed object; type the common shapes when one is needed.
            return new LuaType("object", "object", false, false, (id, _) => id, (value, _) => value);
        }

        // fun(a: unit, b: number): boolean as a delegate the map writes a lambda for; the call is given a lambda that turns the
        // library's handles into Moonwell's objects for it, and its answer back. Each argument keeps its optionality (a: string? is
        // string?, a: integer? is int?, an untyped one is object?) and a reference argument that is not optional is passed on with !.
        private static LuaType Callback(string parameters, string? returns)
        {
            var arguments = parameters.Split(',').Select(one => one.Trim()).Where(one => one.Length > 0).Select(one =>
            {
                var colon = one.IndexOf(':');
                var luaType = colon >= 0 ? one.Substring(colon + 1).Trim() : "any";
                var optional = IsOptional(luaType) || (colon >= 0 && one.Substring(0, colon).Trim().EndsWith("?", StringComparison.Ordinal));
                return (Type: Map(Bare(luaType)), Optional: optional);
            }).ToList();
            (LuaType Type, bool Optional)? result = returns == null ? null : (Map(Bare(returns)), IsOptional(returns));
            var names = Enumerable.Range(0, arguments.Count).Select(n => "a" + n).ToList();
            string Delegate(IEnumerable<string> types, string? answer) =>
                answer == null
                    ? (arguments.Count == 0 ? "global::System.Action" : "global::System.Action<" + string.Join(", ", types) + ">")
                    : "global::System.Func<" + string.Join(", ", types.Append(answer)) + ">";

            // The type the map sees: nullable when optional, or when the value can be nil whatever the comment says (object).
            static string Seen(LuaType type, bool optional) => type.CSharp + (optional || (!type.Value && !type.NeverNil) ? "?" : string.Empty);
            static string Given(LuaType type, bool optional) => type.Raw + (optional || !type.Value ? "?" : string.Empty);
            var csharp = Delegate(arguments.Select(one => Seen(one.Type, one.Optional)), result is { } answer ? Seen(answer.Type, answer.Optional) : null);
            var raw = Delegate(arguments.Select(one => Given(one.Type, one.Optional)), result is { } rawAnswer ? Given(rawAnswer.Type, rawAnswer.Optional) : null);
            return new LuaType(csharp, raw, false, true, (id, optional) =>
            {
                var called = id + "(" + string.Join(", ", arguments.Select((one, n) => one.Type.FromRaw(names[n], !one.Optional))) + ")";
                var lambda = "(" + string.Join(", ", arguments.Select((one, n) => Given(one.Type, one.Optional) + " " + names[n])) + ") => "
                    + (result is { } value ? value.Type.ToRaw(called, value.Optional) : called);
                return optional ? id + " == null ? null : (" + raw + ")(" + lambda + ")" : "(" + raw + ")(" + lambda + ")";
            }, (value, _) => value);
        }

        // A type at the start of a comment's text, up to the description after it: a fun(...)'s parentheses and its ": answer"
        // are kept whole.
        private static string ReadType(string text)
        {
            var depth = 0;
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] == '(')
                {
                    depth++;
                }
                else if (text[i] == ')')
                {
                    depth--;
                }
                else if (depth == 0 && char.IsWhiteSpace(text[i]))
                {
                    var rest = text.Substring(i).TrimStart();
                    if (!rest.StartsWith(':') && !text.Substring(0, i).EndsWith(':'))
                    {
                        return text.Substring(0, i);
                    }
                }
            }

            return text.Trim();
        }

        // The ? or |nil that ends fun(): string? is its answer's, which the callback reads; only a function without an answer is optional itself.
        private static bool IsOptional(string luaType) => !HasAnswer(luaType) && (luaType.EndsWith("?", StringComparison.Ordinal) || luaType.EndsWith("|nil", StringComparison.Ordinal));

        private static string Bare(string luaType) => HasAnswer(luaType) ? luaType : luaType.TrimEnd('?').Replace("|nil", string.Empty, StringComparison.Ordinal);

        // Whether the type is a fun(...) followed by ": answer".
        private static bool HasAnswer(string luaType)
        {
            if (!luaType.StartsWith("fun(", StringComparison.Ordinal))
            {
                return false;
            }

            var depth = 0;
            for (var i = 3; i < luaType.Length; i++)
            {
                depth += luaType[i] == '(' ? 1 : luaType[i] == ')' ? -1 : 0;
                if (depth == 0)
                {
                    return luaType.Substring(i + 1).TrimStart().StartsWith(':');
                }
            }

            return false;
        }

        // The class a file's global functions go under: its name, made an identifier in PascalCase (knock_back.lua is KnockBack).
        private static string ClassOf(string file)
        {
            var parts = Regex.Split(Path.GetFileNameWithoutExtension(file), "[^A-Za-z0-9]+").Where(part => part.Length > 0);
            var name = string.Concat(parts.Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1)));
            return name.Length == 0 ? "Library" : name;
        }

        private static string Identifier(string name)
        {
            var id = char.IsDigit(name[0]) ? "_" + name : name;
            return SyntaxFacts.GetKeywordKind(id) != SyntaxKind.None ? "@" + id : id;
        }

        private sealed record LuaType(string CSharp, string Raw, bool Value, bool NeverNil, Func<string, bool, string> ToRaw, Func<string, bool, string> FromRaw);

        private static string Escape(string text) => text.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal).Replace(">", "&gt;", StringComparison.Ordinal);
    }
}
