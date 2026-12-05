using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Moonwell.Tool;

namespace Moonwell.Build.Tests
{
    /// <summary>The map's own Lua libraries: linked before the map's code, and called through bindings their comments type (decisions 255, 256).</summary>
    [Collection("Builds 5")]
    public sealed class LuaLibrariesTests : IDisposable
    {
        private const string Library = """
            ---Pushes a unit away.
            ---@param target unit The unit pushed
            ---@param distance number
            ---@param angle? number Degrees; away from the centre when nil
            ---@return boolean
            function Knockback.push(target, distance, angle)
                return true
            end

            ---@localsafe
            ---@param distance number
            ---@return number
            function Knockback.strength(distance)
                return distance / 2
            end

            ---@param onLand fun(u: unit, x: number): boolean
            function Knockback.onLand(onLand)
            end

            function SpawnShadow(x, y)
            end

            ---@private
            function Secret() end

            ---@type integer
            udg_Gold = 0

            udg_Untyped = 0

            local function hidden() end

            function Knockback:method() end
            """;

        private readonly TestFolders folders;

        public LuaLibrariesTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_typed_function_turns_moonwells_objects_into_handles_and_back()
        {
            var text = Text();

            Assert.Contains(
                "/// <summary>Pushes a unit away.</summary>\n        [global::Moonwell.LuaLibrary]\n        public static bool push(global::Moonwell.Unit target, float distance, float? angle = null)\n"
                + "        {\n            if (target is null)\n            {\n                throw new global::System.ArgumentNullException(\"target\", \"Knockback.push was given null\");\n            }\n\n"
                + "            return push__lua(target.Handle, distance, angle);\n        }",
                text);
            Assert.Contains("/// @CSharpLua.Template = \"_G.Knockback.push({0}, {1}, {2})\"\n        private static bool push__lua(global::Moonwell.unit? target, float distance, float? angle)", text);
        }

        [Fact]
        public void a_function_marked_localsafe_is_written_without_the_mark()
        {
            var text = Text();

            Assert.Contains("/// <summary>Knockback.strength of lua/knockback.lua.</summary>\n        public static float strength(float distance)", text);
        }

        [Fact]
        public void a_callback_is_a_lambda_given_moonwells_objects()
        {
            var text = Text();

            Assert.Contains("public static void onLand(global::System.Func<global::Moonwell.Unit, float, bool> onLand)\n", text);
            Assert.Contains("            onLand__lua((global::System.Func<global::Moonwell.unit?, float, bool>)((global::Moonwell.unit? a0, float a1) => onLand(global::Moonwell.Unit.Of(a0)!, a1)));", text);
        }

        [Fact]
        public void a_typed_global_is_a_property_whose_set_is_refused_in_local_for_and_a_private_function_is_left_out()
        {
            var text = Text();

            Assert.Contains("public static int udg_Gold { get => udg_Gold__get(); set => udg_Gold__set(value); }", text);
            Assert.Contains("/// @CSharpLua.Template = \"_G.udg_Gold = {0}\"\n        [global::Moonwell.LuaLibrary]\n        private static void udg_Gold__set(int value)", text);
            Assert.DoesNotContain("udg_Untyped", text);
            Assert.DoesNotContain("Secret", text);
        }

        [Fact]
        public void a_global_function_goes_under_its_files_class_untyped_and_methods_and_locals_are_left_out()
        {
            var text = Text();

            Assert.Contains("public static partial class KnockBack", text);
            Assert.Contains("public static void SpawnShadow(object x, object y) => SpawnShadow__lua(x, y);", text);
            // Through _G, or CSharp.lua's local SpawnShadow, the binding itself, would be called (I65).
            Assert.Contains("/// @CSharpLua.Template = \"_G.SpawnShadow({0}, {1})\"", text);
            Assert.DoesNotContain("hidden", text);
            Assert.DoesNotContain("method", text);
            Assert.Empty(CSharpSyntaxTree.ParseText(Wrapped(Classes())).GetDiagnostics());
        }

        [Fact]
        public void a_map_calling_a_library_builds_with_the_library_before_its_code()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "lua"));
            File.WriteAllText(Path.Combine(project, "lua", "knock_back.lua"), "Knockback = {}\n" + Library);
            File.WriteAllText(
                Path.Combine(project, "Settings.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Settings : GameComponent\n    {\n        public override void OnGameStart()\n        {\n            var hero = Placed.Units.Hpal_0002!;\n            Lua.Knockback.push(hero, Lua.Knockback.strength(300f));\n            Lua.Knockback.onLand((u, x) => u.IsAlive);\n        }\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.True(exitCode == 0, error.ToString() + output);
            var script = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));
            var library = script.IndexOf("function Knockback.push(target, distance, angle)", StringComparison.Ordinal);
            Assert.True(library > 0, "the library is in the script");
            Assert.True(library < script.IndexOf("Knockback.push(", library + 10, StringComparison.Ordinal), "and before the call");
            Assert.Contains("Knockback.strength(300", script);
        }

        [Fact]
        public void a_null_for_a_required_parameter_throws_an_argument_null_exception_before_the_library_is_called()
        {
            var source = """
                ---@param first string
                ---@param second string
                ---@param third? string
                ---@param whatever any
                function Knockback.pair(first, second, third, whatever) end
                """;
            var text = NamespacedFor(source);
            Assert.Contains("ArgumentNullException(\"first\", \"Knockback.pair was given null\")", text);
            Assert.Contains("ArgumentNullException(\"second\", \"Knockback.pair was given null\")", text);
            Assert.DoesNotContain("third must not", text);
            Assert.DoesNotContain("whatever must not", text);
            var pair = Compile(text, false).GetType("Lua.Knockback")!.GetMethod("pair")!;

            var first = Assert.IsType<ArgumentNullException>(Assert.Throws<TargetInvocationException>(() => pair.Invoke(null, new object?[] { null, "b", null, null })).InnerException);
            Assert.Equal("first", first.ParamName);
            Assert.StartsWith("Knockback.pair was given null", first.Message, StringComparison.Ordinal);
            var second = Assert.IsType<ArgumentNullException>(Assert.Throws<TargetInvocationException>(() => pair.Invoke(null, new object?[] { "a", null, null, null })).InnerException);
            Assert.Equal("second", second.ParamName);
            // Given both, the call goes on to Lua, which .NET cannot run.
            Assert.IsType<InvalidOperationException>(Assert.Throws<TargetInvocationException>(() => pair.Invoke(null, new object?[] { "a", "b", null, null })).InnerException);
        }

        [Fact]
        public void the_check_is_written_for_the_moonwell_objects_the_game_types_and_callbacks_but_not_for_values_or_object()
        {
            var text = NamespacedFor("""
                ---@param owner player
                ---@param at location
                ---@param done fun(): boolean
                ---@param count integer
                ---@param anything table
                ---@param maybe? unit
                function Knockback.many(owner, at, done, count, anything, maybe) end
                """);

            foreach (var name in new[] { "owner", "at", "done" })
            {
                Assert.Contains($"if ({name} is null)", text);
            }

            foreach (var name in new[] { "count", "anything", "maybe" })
            {
                Assert.DoesNotContain($"if ({name} is null)", text);
            }

            Assert.Empty(Diagnostics(text, true));
        }

        [Fact]
        public void an_optional_parameter_before_a_required_one_has_no_default()
        {
            var text = NamespacedFor("""
                ---@param a? unit
                ---@param b unit
                ---@param c? number
                ---@param d? number
                function f(a, b, c, d) end

                ---@param a? number
                ---@param b? number
                ---@param c number
                ---@param d? number
                function g(a, b, c, d) end
                """);

            Assert.Contains("f(global::Moonwell.Unit? a, global::Moonwell.Unit b, float? c = null, float? d = null)", text);
            Assert.Contains("g(float? a, float? b, float c, float? d = null)", text);
            Assert.Empty(Diagnostics(text, true));
        }

        [Fact]
        public void a_callback_keeps_each_arguments_optionality_and_is_written_without_nullable_warnings()
        {
            var text = NamespacedFor("""
                ---@param onLine fun(line: string?)
                function readLine(onLine) end

                ---@param onText fun(text: string)
                function readText(onText) end

                ---@param onCount fun(count: integer?, flag: boolean, other: any, named?: number)
                function readMore(onCount) end

                ---@param onUnit fun(owner: player, who?: unit, what: item?): string?
                function readUnits(onUnit) end
                """);

            Assert.Contains("readLine(global::System.Action<string?> onLine)", text);
            Assert.Contains("readText(global::System.Action<string> onText)", text);
            Assert.Contains("readMore(global::System.Action<int?, bool, object?, float?> onCount)", text);
            Assert.Contains("readUnits(global::System.Func<global::Moonwell.Player, global::Moonwell.Unit?, global::Moonwell.Item?, string?> onUnit)", text);
            Assert.Contains("(string? a0) => onLine(a0)", text);
            Assert.Contains("(string? a0) => onText(a0!)", text);
            Assert.Contains("(int? a0, bool a1, object? a2, float? a3) => onCount(a0, a1, a2, a3)", text);
            Assert.Contains("(global::Moonwell.player? a0, global::Moonwell.unit? a1, global::Moonwell.item? a2) => onUnit(global::Moonwell.Player.Of(a0)!, global::Moonwell.Unit.Of(a1), global::Moonwell.Item.Of(a2))", text);
            Assert.Empty(Diagnostics(text, true));
        }

        [Fact]
        public void a_file_marked_bindings_explicit_binds_only_what_is_marked_binding()
        {
            var lines = """
                -- The library of an imported map.
                ---@bindings explicit

                ---@binding
                ---@param x number
                function Wanted(x) end

                function Unwanted(x) end

                ---@binding
                ---@type integer
                udg_Wanted = 0

                ---@type integer
                udg_Unwanted = 0

                ---@binding
                ---@private
                function PrivateStill() end

                ---@bindings explicit
                function NotAMarkerHere() end
                """.Split('\n');

            var text = Wrapped(LuaLibraries.Bindings(lines, "Old", "lua/old.lua").ToList());

            Assert.Contains("void Wanted(float x)", text);
            Assert.Contains("int udg_Wanted", text);
            Assert.DoesNotContain("Unwanted", text);
            Assert.DoesNotContain("PrivateStill", text);
            Assert.DoesNotContain("NotAMarkerHere", text);
        }

        [Fact]
        public void a_file_without_the_marker_binds_everything_and_the_marker_after_the_first_statement_is_not_one()
        {
            var late = """
                function First() end

                ---@bindings explicit
                function Second() end

                ---@binding
                function Third() end
                """.Split('\n');
            var text = Wrapped(LuaLibraries.Bindings(late, "Old", "lua/old.lua").ToList());

            Assert.Contains("void First()", text);
            Assert.Contains("void Second()", text);
            Assert.Contains("void Third()", text);
            // A marker that is no more than a longer word is none either.
            var other = Wrapped(LuaLibraries.Bindings(new[] { "---@bindings explicitly", "function Kept() end" }, "Old", "lua/old.lua").ToList());
            Assert.Contains("void Kept()", other);
        }

        [Fact]
        public void a_null_for_a_required_parameter_fails_at_the_call_in_the_built_script()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "lua"));
            File.WriteAllText(
                Path.Combine(project, "lua", "knock_back.lua"),
                "Knockback = {}\n\n---@type string\nudg_Report = \"\"\n\n---@param owner string\nfunction Knockback.push(owner)\n    error(\"the library was reached\")\nend\n");
            File.WriteAllText(
                Path.Combine(project, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n            Name = \"Sample map\";\n            Author = \"Moonwell\";\n            Description = \"Built by the tests.\";\n            RecommendedPlayers = \"Any\";\n            Components.Add(new Probe());\n        }\n    }\n}\n");
            File.WriteAllText(
                Path.Combine(project, "Probe.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Probe : GameComponent\n    {\n        public override void OnGameStart()\n        {\n"
                + "            try\n            {\n                Lua.Knockback.push(null!);\n            }\n            catch (System.ArgumentNullException caught)\n            {\n                Lua.KnockBack.udg_Report = caught.Message;\n            }\n        }\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.True(exitCode == 0, error.ToString() + output);
            var script = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));
            using var game = new GameStandIn();
            game.Run(script);
            // The game starts the map's components from a timer.
            game.Run("pending = {}");
            game.Give("TimerGetElapsed", "function() return 0 end");
            game.Give("TimerStart", "function(timer, timeout, periodic, callback) pending[#pending + 1] = callback end");
            game.Run("main()");
            game.Run("for round = 1, 3 do local due = pending; pending = {}; for i = 1, #due do due[i]() end end");
            var report =(string)game.Run("return udg_Report")[0];
            Assert.Equal("Knockback.push was given null (Parameter 'owner')", report);
        }

        private static readonly string[] ExplicitLibrary =
        {
            "---@bindings explicit",
            "",
            "---@binding",
            "---@type integer",
            "udg_Shown = 0",
            "",
            "---@param value integer",
            "function Trig_Foo_Actions(value)",
            "end",
            "",
            "---@type integer",
            "udg_Gold = 0",
            "",
            "udg_Plain = 0",
            "",
            "---@binding",
            "udg_Marked = 0",
            "",
            "---@private",
            "function InitTrig_Foo()",
            "end",
            "",
            "function Table.inner()",
            "end",
        };

        private static IReadOnlyList<string> HintsFor(string error, params string[] library) =>
            DotnetBuild.BindingHints(new[] { error }, new[] { ("lua\\old_map.lua", (IReadOnlyList<string>)library) });

        private static string NoMember(string member) => $@"C:\Map\Probe.cs(9,30): error CS0117: 'OldMap' does not contain a definition for '{member}' [C:\Map\Map.csproj]";

        [Fact]
        public void the_build_says_an_unbound_function_of_an_explicit_library_needs_a_binding_mark()
        {
            var hints = HintsFor(NoMember("Trig_Foo_Actions"), ExplicitLibrary);

            Assert.Equal(new[] { @"warning: lua\old_map.lua:8: Trig_Foo_Actions has no ---@binding above it, so C# can't use Lua.OldMap.Trig_Foo_Actions; put ---@binding in the comments right above it" }, hints);
        }

        [Fact]
        public void the_build_says_an_unbound_global_without_a_type_needs_both_comments_and_a_marked_one_a_type()
        {
            Assert.Equal(
                new[] { @"warning: lua\old_map.lua:12: udg_Gold has no ---@binding above it, so C# can't use Lua.OldMap.udg_Gold; put ---@binding in the comments right above it" },
                HintsFor(NoMember("udg_Gold"), ExplicitLibrary));
            Assert.Equal(
                new[] { @"warning: lua\old_map.lua:14: udg_Plain has no ---@binding above it, so C# can't use Lua.OldMap.udg_Plain; put ---@binding in the comments right above it, and a ---@type comment too" },
                HintsFor(NoMember("udg_Plain"), ExplicitLibrary));
            Assert.Equal(
                new[] { @"warning: lua\old_map.lua:17: udg_Marked has no ---@type comment, so C# can't use Lua.OldMap.udg_Marked; put ---@type in the comments right above it" },
                HintsFor(NoMember("udg_Marked"), ExplicitLibrary));
        }

        [Fact]
        public void the_build_says_a_private_function_is_private_to_the_old_script()
        {
            var hints = HintsFor(NoMember("InitTrig_Foo"), ExplicitLibrary);

            Assert.Equal(new[] { @"warning: lua\old_map.lua:20: InitTrig_Foo is ---@private, so it is private to the old script and C# can't use Lua.OldMap.InitTrig_Foo" }, hints);
        }

        [Fact]
        public void the_build_gives_no_binding_hint_for_a_name_the_file_lacks_a_bound_name_or_a_file_that_is_not_explicit()
        {
            Assert.Empty(HintsFor(NoMember("Missing"), ExplicitLibrary));
            Assert.Empty(HintsFor(NoMember("udg_Shown"), ExplicitLibrary));
            Assert.Empty(HintsFor(NoMember("Trig_Foo_Actions"), ExplicitLibrary.Skip(1).ToArray()));
            Assert.Empty(HintsFor(NoMember("Trig_Foo_Actions").Replace("'OldMap'", "'Other'"), ExplicitLibrary));
            Assert.Empty(HintsFor(@"C:\Map\Probe.cs(9,30): error CS0103: The name 'Trig_Foo_Actions' does not exist", ExplicitLibrary));
        }

        [Fact]
        public void the_build_reads_the_names_in_the_quotes_of_another_language()
        {
            var hints = HintsFor("C:\\Map\\Probe.cs(9,30): error CS0117: \u201DOldMap\u201D inneh\u00E5ller ingen definition f\u00F6r \u201DTrig_Foo_Actions\u201D [C:\\Map\\Map.csproj]", ExplicitLibrary);

            Assert.Single(hints);
        }

        [Fact]
        public void a_build_whose_code_calls_an_unbound_function_of_an_explicit_library_fails_with_the_hint()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "lua"));
            File.WriteAllText(Path.Combine(project, "lua", "old_map.lua"), "---@bindings explicit\n\n---@binding\nfunction Kept()\nend\n\nfunction Trig_Foo_Actions()\nend\n");
            File.WriteAllText(
                Path.Combine(project, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n            Name = \"Sample map\";\n            Author = \"Moonwell\";\n            Description = \"Built by the tests.\";\n            RecommendedPlayers = \"Any\";\n            Components.Add(new Probe());\n        }\n    }\n}\n");
            File.WriteAllText(
                Path.Combine(project, "Probe.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class Probe : GameComponent\n    {\n        public override void OnGameStart()\n        {\n            Lua.OldMap.Trig_Foo_Actions();\n        }\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.NotEqual(0, exitCode);
            var said = error.ToString() + output;
            Assert.True(
                said.Contains(@"warning: lua\old_map.lua:7: Trig_Foo_Actions has no ---@binding above it, so C# can't use Lua.OldMap.Trig_Foo_Actions", StringComparison.Ordinal),
                said);
        }

        private static List<(string Table, string Method)> Classes() => LuaLibraries.Bindings(Library.Split('\n'), "KnockBack", "lua/knockback.lua").ToList();

        private static string Text() => Wrapped(Classes());

        // A library's text as the written bindings file has it, with its namespace and nullable context, so it can be compiled.
        private static string NamespacedFor(string library)
        {
            var classes = LuaLibraries.Bindings(library.Split('\n'), "Old", "lua/old.lua").ToList();
            return "#nullable enable\nnamespace Lua\n{\n" + string.Join("\n", classes.GroupBy(one => one.Table).Select(group => "public static partial class " + group.Key + " {\n" + string.Concat(group.Select(one => one.Method)) + "}")) + "\n}\n";
        }

        // What the compiler says of the text against Moonwell and the game's types, warnings included.
        private static List<Diagnostic> Diagnostics(string text, bool warnings)
        {
            return Compilation(text).GetDiagnostics().Where(one => one.Severity == DiagnosticSeverity.Error || (warnings && one.Severity == DiagnosticSeverity.Warning)).ToList();
        }

        private static CSharpCompilation Compilation(string text)
        {
            var references = new List<MetadataReference>();
            foreach (var path in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator))
            {
                if (!Path.GetFileName(path).StartsWith("Moonwell", StringComparison.Ordinal))
                {
                    references.Add(MetadataReference.CreateFromFile(path));
                }
            }

            foreach (var name in new[] { "Moonwell.dll", "Moonwell.Natives.dll" })
            {
                references.Add(MetadataReference.CreateFromFile(Path.Combine(AppContext.BaseDirectory, name)));
            }

            return CSharpCompilation.Create(
                "LuaBindings",
                new[] { CSharpSyntaxTree.ParseText(text) },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
        }

        // The text compiled and loaded, to call the bindings from .NET, where the Lua they call cannot run.
        private static Assembly Compile(string text, bool warnings)
        {
            Assert.Empty(Diagnostics(text, warnings));
            using var stream = new MemoryStream();
            var result = Compilation(text).Emit(stream);
            Assert.True(result.Success, string.Join("\n", result.Diagnostics));
            return Assembly.Load(stream.ToArray());
        }

        // The methods in classes, as the written file has them, for the syntax check.
        private static string Wrapped(IEnumerable<(string Table, string Method)> classes)
        {
            return "public static partial class KnockBack {}\n" + string.Join("\n", classes.GroupBy(one => one.Table).Select(group => "public static partial class " + group.Key + " {\n" + string.Concat(group.Select(one => one.Method)) + "}"));
        }
    }
}
