using System.Text.RegularExpressions;
using War3Net.Build.Extensions;
using War3Net.Build.Info;
using Xunit;

namespace Moonwell.Build.Tests
{
    [Collection("Builds 4")]
    [Trait("Loads", "BuiltMap")]
    public sealed class LuaCompilerTests : IDisposable
    {
        private readonly SampleBuilds builds;
        private readonly TestFolders folders;
        private readonly List<string> temporaryFolders = new List<string>();

        public LuaCompilerTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        [Fact]
        public void script_has_main_config_and_entry()
        {
            var script = builds.Development.Script;

            Assert.Contains("function main(", script);
            Assert.Contains("function config(", script);
            Assert.Contains("Moonwell.Generated.MapMain.Main()", script);
            using var game = new GameStandIn();
            game.Run(script);
            Assert.True((bool)game.Run("return rawget(_G, 'main') ~= nil and rawget(_G, 'config') ~= nil")[0]);

            // main runs MapMain.Main, which constructs the map and starts the runtime (which asks the game for the world's bounds).
            game.Run("main()");
            Assert.Contains("InitBlizzard", game.Calls);
            Assert.Contains("GetWorldBounds", game.Calls);

            // The sample names neither GoldSpent nor LumberSpent, so its start watches no player's gold or lumber (NativeWorld.WatchSpending; SpendingBuildTests has a map that does).
            Assert.Equal(0, game.Calls.Count(name => name == "TriggerRegisterPlayerStateEvent"));
        }

        [Fact]
        public void development_script_keeps_debug()
        {
            var script = builds.Development.Script;

            Assert.Contains("sample: started (development)", script);
            Assert.DoesNotContain("sample: started (release)", script);
            Assert.Contains("function MoonwellHeldAdd(", script);
        }

        [Fact]
        public void release_script_drops_debug()
        {
            var script = builds.Release.Script;

            Assert.Contains("sample: started (release)", script);
            Assert.DoesNotContain("sample: started (development)", script);
            Assert.DoesNotContain("MoonwellHeld", script);
            Assert.DoesNotContain("MoonwellProfile", script);
        }

        [Fact]
        public void the_lua_has_the_symbols_dotnet_build_defines()
        {
            // dotnet build defines TRACE, and DEBUG or RELEASE; CSharp.lua defines __CSharpLua__ itself.
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(folder, "Symbols.cs"), """
                namespace Sample
                {
                    public static class Symbols
                    {
                        public static void Show()
                        {
                #if RELEASE
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: release");
                #else
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: not release");
                #endif
                #if TRACE
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: trace");
                #endif
                #if __CSharpLua__
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: csharplua");
                #endif
                            for (var i = 0; i < 3; i++)
                            {
                            }
                        }
                    }
                }
                """);

            foreach (var release in new[] { false, true })
            {
                MapBuild.Run(folder, new BuildOptions { Release = release }, TextWriter.Null);

                var script = File.ReadAllText(Path.Combine(folder, "build", "Sample", "war3map.lua"));
                Assert.Equal(release, script.Contains("\"symbols: release\"", StringComparison.Ordinal));
                Assert.Equal(!release, script.Contains("\"symbols: not release\"", StringComparison.Ordinal));
                Assert.Contains("\"symbols: trace\"", script);
                Assert.Contains("\"symbols: csharplua\"", script);

                // The line marks see the same code: each statement CSharp.lua compiles has its line.
                var marked = File.ReadAllText(Path.Combine(folder, "build", "marked", "Symbols.cs"));
                foreach (var text in new[] { release ? "symbols: release" : "symbols: not release", "symbols: trace", "symbols: csharplua" })
                {
                    Assert.Matches(@"/\*\[\[--@mw \d+:\d+\]\]\*/ Moonwell\.Natives\.DisplayTextToPlayer\([^\n]*""" + text + @"""", marked);
                }

                // Only a development build's loops call the loop guard, and only its script defines it.
                Assert.Equal(!release, marked.Contains("/*[[MoonwellLoop()]]*/", StringComparison.Ordinal));
                Assert.Equal(!release, Regex.IsMatch(script, @"^\s*MoonwellLoop\(\)\s*$", RegexOptions.Multiline));
                Assert.Equal(!release, script.Contains("function MoonwellLoop()", StringComparison.Ordinal));
            }
        }

        [Fact]
        public void the_lua_compiles_what_dotnet_build_compiled()
        {
            var folder = folders.TemporaryCopyOfSample();
            var csproj = Path.Combine(folder, "Sample.csproj");
            File.WriteAllText(csproj, File.ReadAllText(csproj)
                .Replace("</ImplicitUsings>", "</ImplicitUsings>\n    <DefineConstants>$(DefineConstants);CHEATS</DefineConstants>", StringComparison.Ordinal)
                .Replace("<Compile Remove=\"build/**\" />", "<Compile Remove=\"build/**\" />\n    <Compile Remove=\"Tools/**\" />", StringComparison.Ordinal));
            const string Cheats = """
                namespace Sample
                {
                    public static class Cheats
                    {
                        public static void Show()
                        {
                #if CHEATS
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: cheats");
                #endif
                #if NET10_0_OR_GREATER
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "symbols: net");
                #endif
                #if RELEASE
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, "air " + (int)Moonwell.Objects.Targets.Air);
                #endif
                #if __CSharpLua__
                            Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, nameof(Moonwell.Objects.Human.Units.Paladin.Fields.GoldCost));
                #endif
                        }
                    }
                }
                """;
            File.WriteAllText(Path.Combine(folder, "Cheats.cs"), Cheats);

            // Copies dotnet build leaves out: a hidden folder's and one the project removes.
            foreach (var copy in new[] { ".history/Cheats_20261105.cs", "Tools/Cheats.cs" })
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, copy))!);
                File.WriteAllText(Path.Combine(folder, copy), Cheats);
            }

            // Not UTF-8: the compiler reads it in the ANSI code page.
            File.WriteAllBytes(Path.Combine(folder, "Names.cs"), System.Text.CodePagesEncodingProvider.Instance.GetEncoding(1252)!.GetBytes(
                "namespace Sample { public static class Names { public static void Show() { Moonwell.Natives.DisplayTextToPlayer(Moonwell.Natives.Player(0), 0f, 0f, \"symbols: \u00C5sa\"); } } }"));

            foreach (var release in new[] { false, true })
            {
                var log = new StringWriter();
                try
                {
                    MapBuild.Run(folder, new BuildOptions { Release = release }, log);
                }
                catch (BuildException failure)
                {
                    throw new Xunit.Sdk.XunitException(failure.Message + "\n" + log);
                }

                var script = File.ReadAllText(Path.Combine(folder, "build", "Sample", "war3map.lua"));
                Assert.Contains("\"symbols: cheats\"", script);
                Assert.Contains("\"symbols: net\"", script);
                Assert.Contains("\"symbols: \u00C5sa\"", script);
                Assert.Equal(release, script.Contains("\"air \"", StringComparison.Ordinal));
                Assert.Matches(@"/\*\[\[--@mw \d+:\d+\]\]\*/ Moonwell\.Natives\.DisplayTextToPlayer\([^\n]*""symbols: cheats""", File.ReadAllText(Path.Combine(folder, "build", "marked", "Cheats.cs")));
            }
        }

        [Fact]
        public void development_script_has_line_table()
        {
            AssertLineTable(builds.Development.Script);
        }

        [Fact]
        public void release_script_has_line_table()
        {
            AssertLineTable(builds.Release.Script);
        }

        private static void AssertLineTable(string script)
        {
            Assert.Contains("MoonwellLines = { files = { \"Hello.cs\", \"Map.cs\", \"Objects.cs\" }, map = \"", script);
            Assert.DoesNotContain(script.Split('\n'), line => line.TrimStart().StartsWith("--@mw ", StringComparison.Ordinal));
        }

        [Fact]
        public void jass_source_map_becomes_lua()
        {
            var folder = folders.TemporaryCopyOfSample();
            // Compiled without the objects' stubs, so the copy declares no object.
            File.Delete(Path.Combine(folder, "Objects.cs"));
            var infoPath = Path.Combine(folder, "map", "war3map.w3i");
            MapInfo info;
            using (var reader = new BinaryReader(File.OpenRead(infoPath)))
            {
                info = reader.ReadMapInfo();
            }

            info.ScriptLanguage = ScriptLanguage.Jass;
            using (var writer = new BinaryWriter(File.Create(infoPath)))
            {
                writer.Write(info);
            }

            using (var reader = new BinaryReader(File.OpenRead(infoPath)))
            {
                Assert.Equal(ScriptLanguage.Jass, reader.ReadMapInfo().ScriptLanguage);
            }

            var project = MapProject.Find(folder);
            var assembly = DotnetBuild.Run(project, false, TextWriter.Null);
            var settings = MapSettingsReader.Read(assembly, project);
            Assert.True(settings.OrderedDictionaries);

            var map = SourceMap.Open(project, settings, TextWriter.Null);

            Assert.Equal(ScriptLanguage.Lua, map.Info!.ScriptLanguage);
            Assert.Equal("Sample map", map.Info.MapName);
            Assert.Equal("Moonwell", map.Info.MapAuthor);
            Assert.Equal("Built by the tests.", map.Info.MapDescription);
            Assert.Equal("Any", map.Info.RecommendedPlayers);
            EntryWriter.Write(project, settings);
            Assert.Contains("function main(", LuaCompiler.Compile(project, map, assembly, false));
        }

        [Fact]
        public void unused_map_file_is_not_parsed()
        {
            var folder = folders.TemporaryCopyOfSample();
            var garbage = new byte[] { 7, 0, 0, 0, 9, 9, 9, 9, 9, 9, 9 };
            File.WriteAllBytes(Path.Combine(folder, "map", "war3map.mmp"), garbage);

            var archive = MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            Assert.True(File.Exists(archive));
            Assert.Equal(garbage, File.ReadAllBytes(Path.Combine(folder, "build", "Sample", "war3map.mmp")));
        }

        [Fact]
        public void unreadable_map_file_is_reported()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllBytes(Path.Combine(folder, "map", "war3map.w3i"), new byte[] { 1, 2, 3 });

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            Assert.StartsWith(@"cannot read the World Editor map in map\: ", error.Message);
        }

        [Fact]
        public void a_map_file_another_program_holds_open_is_said_to_be_World_Editors()
        {
            var folder = folders.TemporaryCopyOfSample();
            using var held = new FileStream(Path.Combine(folder, "map", "war3map.w3i"), FileMode.Open, FileAccess.ReadWrite, FileShare.None);

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            Assert.StartsWith(@"cannot read the World Editor map in map\: ", error.Message);
            Assert.EndsWith("Another program holds that file open, most likely World Editor with the map open: save and close the map there, then build again", error.Message);
        }

        [Fact]
        public void csharplua_error_is_a_build_error()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Bad.cs"),
                "namespace Sample\n"
                + "{\n"
                + "    public static class Bad\n"
                + "    {\n"
                + "        public static void Call(dynamic target)\n"
                + "        {\n"
                + "            target.Foo(x: 1);\n"
                + "        }\n"
                + "    }\n"
                + "}\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            Assert.Contains("named argument is not support at dynamic", error.Message);
            Assert.DoesNotContain("unexpected error", error.Message);
            Assert.DoesNotContain("marked", error.Message);
        }

        [Fact]
        public void csharplua_stop_is_a_build_error_at_its_line()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Stop.cs"),
                "namespace Sample\n"
                + "{\n"
                + "    public static class Stop\n"
                + "    {\n"
                + "        public static string Text()\n"
                + "        {\n"
                + "            System.Span<int> items = new int[2];\n"
                + "            foreach (ref var item in items)\n"
                + "            {\n"
                + "                item = 1;\n"
                + "            }\n"
                + "            return \"\";\n"
                + "        }\n"
                + "    }\n"
                + "}\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            // The line and column of the statement CSharp.lua stopped in, in the project's file rather than the marked copy.
            Assert.StartsWith(Path.Combine(folder, "Stop.cs") + "(8,13): CSharp.lua cannot compile this code", error.Message);
            Assert.DoesNotContain("marked", error.Message);
        }

        [Fact]
        public void a_csharplua_stop_with_no_line_keeps_its_reason()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Door.cs"),
                "namespace Sample\n"
                + "{\n"
                + "    public sealed class Door : System.Collections.Generic.List<Door.Part>\n"
                + "    {\n"
                + "        public sealed class Part\n"
                + "        {\n"
                + "        }\n"
                + "    }\n"
                + "}\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            // A type whose base type is built on a type declared inside it, a circle of two types the compiler cannot order:
            // CSharp.lua names the two types, not a line. The types it names vary with the compiler (2.0.4-moonwell.34 names more
            // of the project's); the two at fault are among them.
            Assert.StartsWith("CSharp.lua cannot compile this code (check depend failed, ", error.Message);
            Assert.Contains("Sample.Door,Sample.Door.Part", error.Message);
            Assert.Contains("); write it another way", error.Message);
        }
        [Fact]
        public void an_error_only_the_lua_sees_has_the_files_own_column()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "OnlyLua.cs"),
                "namespace Sample\n"
                + "{\n"
                + "    public static class OnlyLua\n"
                + "    {\n"
                + "        public static int Value()\n"
                + "        {\n"
                + "#if __CSharpLua__\n"
                + "            return Missing;\n"
                + "#else\n"
                + "            return 1;\n"
                + "#endif\n"
                + "        }\n"
                + "    }\n"
                + "}\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            Assert.StartsWith(Path.Combine(folder, "OnlyLua.cs") + "(8,20): error CS0103", error.Message);
        }

        [Fact]
        public void a_csharplua_error_has_the_files_own_column()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Bad.cs"),
                "namespace Sample\n"
                + "{\n"
                + "    public static class Bad\n"
                + "    {\n"
                + "        public static void Call(dynamic target)\n"
                + "        {\n"
                + "            target.Foo(x: 1);\n"
                + "        }\n"
                + "    }\n"
                + "}\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            Assert.Contains(Path.Combine(folder, "Bad.cs") + "@7:24)", error.Message);
        }

        [Fact]
        public void map_without_terrain_is_an_error()
        {
            var folder = folders.TemporaryCopyOfSample();
            File.Delete(Path.Combine(folder, "map", "war3map.w3e"));

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(folder, new BuildOptions(), TextWriter.Null));

            // War3Net's script builder refuses a map with no environment file (the fork's package, W2); the build passes its message on.
            Assert.Equal("The map has no environment file (war3map.w3e), which the map script needs. Save the map in World Editor.", error.Message);
        }

        [Fact]
        public void whole_number_floats_reach_lua_as_floats()
        {
            // Hello.cs passes 0f, 0f; the player number stays an integer (C18).
            Assert.Contains("_G.DisplayTextToPlayer(_G.Player(0), 0.0, 0.0, \"sample: started (development)\")", builds.Development.Script);
            Assert.Contains("_G.DisplayTextToPlayer(_G.Player(0), 0.0, 0.0, \"sample: started (release)\")", builds.Release.Script);

            // Hello.Footman leaves out Player.Print's seconds and Unit.Create's facing, and reads Unit.DefaultFacing: all three
            // come from Moonwell's library, so the build resolved it.
            foreach (var script in new[] { builds.Development.Script, builds.Release.Script })
            {
                // The development script names the constant in a comment, the release script has no comments.
                Assert.Matches(@"player:Print\(""sample: a footman, facing "" \.\. System\.toString\(270\.0( --\[\[Unit\.DefaultFacing\]\])?\), -1\.0\)", script);
                Assert.Contains("Moonwell.Unit.Create(Moonwell.ObjectTypes.FourCC(\"hfoo\"), player, 0.0, 0.0, Moonwell.Game.Instance, 270.0)", script);
            }
        }

        [Fact]
        public void numerics_the_map_uses_stay_in_the_script()
        {
            // The Sample names no System.Numerics, so its script has none of CSharp.lua's numerics files.
            Assert.DoesNotContain("System.defStc(\"System.Numerics.Vector2\"", builds.Development.Script);

            // CSharp.lua names the namespace through an alias at the top of the file (local SystemNumerics = System.Numerics).
            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(Path.Combine(folder, "Numerics.cs"), """
                namespace Sample
                {
                    public static class Numerics
                    {
                        public static float Length()
                        {
                            var v = new System.Numerics.Vector2(3f, 4f);
                            return v.Length();
                        }
                    }
                }
                """);

            MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            var script = File.ReadAllText(Path.Combine(folder, "build", "Sample", "war3map.lua"));
            Assert.Contains("local SystemNumerics = System.Numerics", script);
            Assert.Contains("System.defStc(\"System.Numerics.Vector2\"", script);
        }

        [Fact]
        public void the_ordered_dictionary_is_in_the_script_unless_the_map_class_turns_it_off()
        {
            Assert.Contains("Moonwell.OrderedDictionaryEnumerator", builds.Development.Script);
            Assert.True(builds.Development.Script.IndexOf("Moonwell.OrderedDictionaryEnumerator", StringComparison.Ordinal) > builds.Development.Script.IndexOf("function MoonwellOverrides", StringComparison.Ordinal), "moonwell.ordered.lua is linked after moonwell.lua");

            var folder = folders.TemporaryCopyOfSample();
            File.WriteAllText(
                Path.Combine(folder, "Map.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class SampleMap : Map\n    {\n        public SampleMap()\n        {\n"
                + "            Components.Add(new Hello());\n"
                + "            OrderedDictionaries = false;\n"
                + "        }\n    }\n}\n");

            MapBuild.Run(folder, new BuildOptions(), TextWriter.Null);

            var script = File.ReadAllText(Path.Combine(folder, "build", "Sample", "war3map.lua"));
            Assert.Contains("System.Collections.Generic.Dictionary", script);
            Assert.DoesNotContain("Moonwell.OrderedDictionaryEnumerator", script);
        }

        [Fact]
        public void missing_libraries_are_an_error()
        {
            var empty = Path.Combine(Path.GetTempPath(), "moonwell-empty-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(empty);
            temporaryFolders.Add(empty);
            var assembly = Path.Combine(empty, "Map.dll");

            var error = Assert.Throws<BuildException>(() => ScriptLibraries.Extract(assembly, Path.Combine(empty, "lua")));

            Assert.Equal($"Moonwell.Natives.dll is not next to {assembly}", error.Message);
        }

        public void Dispose()
        {
            folders.Dispose();
            foreach (var folder in temporaryFolders)
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }
    }
}
