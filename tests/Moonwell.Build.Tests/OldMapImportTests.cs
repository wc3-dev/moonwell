using Moonwell.Tool;
using War3Net.IO.Mpq;

namespace Moonwell.Build.Tests
{
    /// <summary><c>moonwell import</c>: an existing map as a Moonwell project, its old script kept running as a Lua library (decision 257).</summary>
    [Collection("Builds 4")]
    public sealed class OldMapImportTests : IDisposable
    {
        // An old map's script as World Editor writes it: its setup, which Moonwell's script makes again, a trigger and a variable.
        private const string Jass = """
            globals
                // User-defined
                integer                 udg_Gold                   = 0
                unit array              udg_Heroes
                // Generated
                unit                    gg_unit_Hpal_0002          = null
                trigger                 gg_trg_Hello               = null
            endglobals

            function InitGlobals takes nothing returns nothing
                set udg_Gold = 100
            endfunction

            function CreateAllUnits takes nothing returns nothing
                set gg_unit_Hpal_0002 = CreateUnit(Player(0), 'Hpal', 0.0, 0.0, 270.0)
            endfunction

            function Half takes integer value returns integer
                return value / 2
            endfunction

            function Trig_Hello_Actions takes nothing returns nothing
                call DisplayTextToPlayer(GetLocalPlayer(), 0, 0, I2S(Half(udg_Gold)))
                call KillUnit(gg_unit_Hpal_0002)
            endfunction

            function InitTrig_Hello takes nothing returns nothing
                set gg_trg_Hello = CreateTrigger()
                call TriggerRegisterTimerEventSingle(gg_trg_Hello, 0.00)
                call TriggerAddAction(gg_trg_Hello, function Trig_Hello_Actions)
            endfunction

            function InitCustomTriggers takes nothing returns nothing
                call InitTrig_Hello()
            endfunction

            function main takes nothing returns nothing
                call CreateAllUnits()
                call InitBlizzard()
                call InitGlobals()
                call InitCustomTriggers()
            endfunction

            function config takes nothing returns nothing
            endfunction
            """;

        private readonly TestFolders folders;

        public OldMapImportTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_jass_script_becomes_lua_without_what_moonwell_makes_and_typed_for_the_bindings()
        {
            var lua = Converted();

            Assert.DoesNotContain("function main(", lua);
            Assert.DoesNotContain("function config(", lua);
            Assert.DoesNotContain("function CreateAllUnits(", lua);
            Assert.DoesNotContain("gg_unit_Hpal_0002 = nil", lua);
            Assert.Contains("---@type integer\nudg_Gold = 0", lua);
            Assert.Contains("---@param value integer\n---@return integer\nfunction Half(value)", lua);
            Assert.Contains("---@private\nfunction Trig_Hello_Actions()", lua);
            Assert.Contains("---@private\nfunction InitTrig_Hello()", lua);
            Assert.Contains("\nfunction InitGlobals()", lua);
            Assert.DoesNotContain("---@private\nfunction InitCustomTriggers()", lua);
        }

        [Fact]
        public void a_jass_script_is_marked_explicit_and_binds_only_the_start_functions_and_destructables_the_import_names()
        {
            var lua = OldMapImport.FromJass(
                Jass.Replace("trigger                 gg_trg_Hello", "destructable            gg_dest_LTlt_0012          = null\n    trigger                 gg_trg_Hello"),
                new HashSet<string> { "main", "config", "CreateAllUnits" },
                new HashSet<string> { "gg_unit_Hpal_0002" }).Replace("\r\n", "\n");

            Assert.StartsWith("---@bindings explicit\n", lua);
            Assert.Contains("---@binding\nfunction InitGlobals()", lua);
            Assert.Contains("---@binding\nfunction InitCustomTriggers()", lua);
            Assert.Contains("---@binding\n---@type destructable\ngg_dest_LTlt_0012 = nil", lua);
            // The rest keeps its LuaLS types for the editor, and is not marked.
            Assert.Contains("---@param value integer\n---@return integer\nfunction Half(value)", lua);
            Assert.Contains("---@type integer\nudg_Gold = 0", lua);
            Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(lua, @"^---@binding\b", System.Text.RegularExpressions.RegexOptions.Multiline).Count);
        }

        [Fact]
        public void the_bindings_of_an_imported_script_are_only_the_marked_ones()
        {
            var lines = Converted().Split('\n');

            var text = string.Concat(LuaLibraries.Bindings(lines, "OldMap", "lua/old_map.lua").Select(binding => binding.Method));

            Assert.Contains("InitGlobals", text);
            Assert.Contains("InitCustomTriggers", text);
            Assert.DoesNotContain("Half", text);
            Assert.DoesNotContain("udg_Gold", text);
            Assert.DoesNotContain("udg_Heroes", text);
        }

        [Fact]
        public void a_lua_script_with_typed_comments_gets_the_marker_and_one_without_them_does_not()
        {
            var typed = OldMapImport.FromLua("gg_dest_LTlt_0012 = nil\nfunction InitGlobals()\nend\n", new HashSet<string>(), new HashSet<string>());
            var untyped = OldMapImport.FromLua("function Helper()\nend\n", new HashSet<string>(), new HashSet<string>());

            Assert.Equal("---@bindings explicit\n---@binding\n---@type destructable\ngg_dest_LTlt_0012 = nil\n---@binding\nfunction InitGlobals()\nend\n\n", typed);
            Assert.DoesNotContain("---@bindings", untyped);
        }

        [Fact]
        public void an_imported_jass_map_builds_and_runs_its_old_script_with_only_the_marked_bindings()
        {
            var map = Path.Combine(folders.TemporaryFolderOutsideRepository(), "oldmap");
            CopyFolder(Path.Combine(TestFolders.Fixture("Sample"), "map"), map);
            File.Delete(Path.Combine(map, "war3map.lua"));
            File.WriteAllText(Path.Combine(map, "war3map.j"), Jass);
            var project = folders.TemporaryCopyOf("Sample");
            File.Delete(Path.Combine(project, "Hello.cs"));

            OldMapImport.Run(map, project, new StringWriter());

            var library = File.ReadAllText(Path.Combine(project, "lua", "old_map.lua"));
            Assert.StartsWith("---@bindings explicit", library);
            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));
            Assert.True(exitCode == 0, error.ToString() + output);
            Assert.Contains("Lua.OldMap.InitCustomTriggers();", File.ReadAllText(Path.Combine(project, "OldScript.cs")));
            var bindings = File.ReadAllText(Directory.GetFiles(Path.Combine(project, "build", "generated"), "*.cs", SearchOption.AllDirectories).Single(path => File.ReadAllText(path).Contains("InitGlobals")));
            Assert.DoesNotContain("Half", bindings);
            Assert.DoesNotContain("udg_Gold", bindings);
            var script = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));
            Assert.Contains("function Trig_Hello_Actions()", script);
        }

        private static void CopyFolder(string from, string to)
        {
            foreach (var file in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(to, Path.GetRelativePath(from, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
        }

        [Fact]
        public void a_lua_script_loses_what_moonwell_makes_and_hides_all_but_its_start()
        {
            var lua = OldMapImport.FromLua(
                "gg_rct_Spawn = nil\ngg_trg_Hello = nil\ngg_dest_LTlt_0012 = nil\nfunction CreateRegions()\n    gg_rct_Spawn = Rect(0, 0, 32, 32)\nend\n\nfunction Lib.helper(x) return x end\nfunction Trig_Hello_Actions()\nend\n\nfunction InitCustomTriggers()\nend\n",
                new HashSet<string> { "CreateRegions" },
                new HashSet<string> { "gg_rct_Spawn" });

            Assert.Equal("---@bindings explicit\ngg_trg_Hello = nil\n---@binding\n---@type destructable\ngg_dest_LTlt_0012 = nil\n\n---@private\nfunction Lib.helper(x) return x end\n---@private\nfunction Trig_Hello_Actions()\nend\n\n---@binding\nfunction InitCustomTriggers()\nend\n\n", lua);
        }

        [Fact]
        public void a_folder_map_becomes_a_project_whose_old_script_starts_with_the_game()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("OldOne", parent, "1.2.3");

            OldMapImport.Run(Path.Combine(TestFolders.Fixture("Sample"), "map"), project, new StringWriter());

            Assert.True(File.Exists(Path.Combine(project, "map.w3x", "war3map.w3i")));
            Assert.False(File.Exists(Path.Combine(project, "map.w3x", "war3map.lua")));
            Assert.False(Directory.Exists(Path.Combine(project, "Heroes")));
            Assert.False(File.Exists(Path.Combine(project, "Start.cs")));
            Assert.True(File.Exists(Path.Combine(project, "lua", "old_map.lua")));
            Assert.Contains("Components.Add(new OldScript());", File.ReadAllText(Path.Combine(project, "Map.cs")));
            Assert.Contains("Lua.OldMap.InitGlobals();", File.ReadAllText(Path.Combine(project, "OldScript.cs")));
        }

        [Fact]
        public void an_archive_with_no_file_list_gets_the_names_written_in_the_files_it_can_read_and_says_what_stays_hidden()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Hidden", parent, "1.2.3");
            var map = Path.Combine(TestFolders.Fixture("Sample"), "map");
            var archive = Path.Combine(parent, "hidden.w3x");
            var files = new[] { "war3map.w3i", "war3map.w3e", "war3map.wpm", "war3map.doo", "war3map.shd", "war3mapMap.blp", "war3map.lua" }.Select(name => MpqFile.New(File.OpenRead(Path.Combine(map, name)), name)).ToList();
            // A table the game's names find, which names a model by the .mdl a map's data uses; the model names its texture; one model nothing names.
            files.Add(MpqFile.New(new MemoryStream(System.Text.Encoding.ASCII.GetBytes("ID;P\nC;X1;Y1;K\"Units\\Foo\\Foo.mdl\"\n")), "Units\\UnitUI.slk"));
            files.Add(MpqFile.New(new MemoryStream(System.Text.Encoding.ASCII.GetBytes("MDLX\0\0Textures\\Foo.blp\0\0")), "Units\\Foo\\Foo.mdx"));
            files.Add(MpqFile.New(new MemoryStream(System.Text.Encoding.ASCII.GetBytes("BLP1\0\0\0\0")), "Textures\\Foo.blp"));
            files.Add(MpqFile.New(new MemoryStream(System.Text.Encoding.ASCII.GetBytes("MDLX\0\0\0\0")), "Secret\\Nobody Names Me.mdx"));
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { ListFileCreateMode = MpqFileCreateMode.None, AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            var log = new StringWriter();
            OldMapImport.Run(archive, project, log);

            Assert.True(File.Exists(Path.Combine(project, "map.w3x", "Units", "UnitUI.slk")));
            Assert.True(File.Exists(Path.Combine(project, "map.w3x", "Units", "Foo", "Foo.mdx")));
            Assert.True(File.Exists(Path.Combine(project, "map.w3x", "Textures", "Foo.blp")));
            Assert.False(Directory.Exists(Path.Combine(project, "map.w3x", "Secret")));
            Assert.Contains("import found names for 3 more", log.ToString());
            Assert.Contains("1 files of the map have no name in it or in any file import could read (1 model, 0 KB), so they are not in the project", log.ToString());
        }

        [Fact]
        public void an_archive_that_names_all_its_files_says_nothing_of_hidden_ones()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Open", parent, "1.2.3");
            var map = Path.Combine(TestFolders.Fixture("Sample"), "map");
            var archive = Path.Combine(parent, "open.w3x");
            var files = new[] { "war3map.w3i", "war3map.w3e", "war3map.wpm", "war3map.doo", "war3map.shd", "war3mapMap.blp", "war3map.lua" }.Select(name => MpqFile.New(File.OpenRead(Path.Combine(map, name)), name)).ToList();
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            var log = new StringWriter();
            OldMapImport.Run(archive, project, log);

            Assert.DoesNotContain("have no name", log.ToString());
            Assert.DoesNotContain("import found names", log.ToString());
        }

        [Fact]
        public void the_kind_of_a_file_is_told_by_its_first_bytes()
        {
            Assert.Equal("model", HiddenFiles.KindOf(System.Text.Encoding.ASCII.GetBytes("MDLX1234")));
            Assert.Equal("texture", HiddenFiles.KindOf(System.Text.Encoding.ASCII.GetBytes("BLP1abcd")));
            Assert.Equal("sound", HiddenFiles.KindOf(System.Text.Encoding.ASCII.GetBytes("RIFFabcd")));
            Assert.Equal("table", HiddenFiles.KindOf(System.Text.Encoding.ASCII.GetBytes("ID;P\nC;X")));
            Assert.Equal("text", HiddenFiles.KindOf(System.Text.Encoding.ASCII.GetBytes("[Foo]\r\nBar=1")));
            Assert.Equal("other", HiddenFiles.KindOf(new byte[] { 1, 2, 3 }));
            Assert.Equal("unreadable", HiddenFiles.KindOf(null));
        }

        [Fact]
        public void paths_written_in_a_files_bytes_are_found_with_the_names_the_game_may_hold_them_by()
        {
            var bytes = System.Text.Encoding.ASCII.GetBytes("\0\0ReplaceableTextures\\CommandButtons\\BTNFoo.tga\0xx\0Units/Human/Foo/Foo.mdl\0no path here\0");

            var paths = HiddenFiles.PathsIn(bytes).ToList();

            Assert.Equal(new[] { "ReplaceableTextures\\CommandButtons\\BTNFoo.tga", "Units/Human/Foo/Foo.mdl" }, paths);
            Assert.Contains("ReplaceableTextures\\CommandButtons\\BTNFoo.blp", HiddenFiles.Variants(paths[0]));
            Assert.Contains("Units\\Human\\Foo\\Foo.mdx", HiddenFiles.Variants(paths[1]));
            Assert.Contains("Units\\Human\\Foo\\Foo_Portrait.mdx", HiddenFiles.Variants(paths[1]));
        }

        [Fact]
        public void the_calls_of_the_old_main_are_read_from_jass_and_from_lua()
        {
            Assert.Equal(new[] { "CreateAllUnits", "InitBlizzard", "InitGlobals", "InitCustomTriggers" }, OldMapImport.MainCalls(Jass, false));
            var lua = "function main()\n    SetCameraBounds(1, 2)\n    if x then\n        StartWave(3)\n    end\n    InitGlobals()\nend\nfunction other()\n    NotMain()\nend\n";
            Assert.Equal(new[] { "SetCameraBounds", "StartWave", "InitGlobals" }, OldMapImport.MainCalls(lua, true));
            var indented = "do\n    function main()\n        Hidden()\n    end\n    function other()\n        Not()\n    end\nend\n";
            Assert.Equal(new[] { "Hidden" }, OldMapImport.MainCalls(indented, true));
        }

        [Fact]
        public void a_jass_main_that_calls_more_than_moonwells_does_is_warned_about_and_one_that_calls_no_start_says_so()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Extra", parent, "1.2.3");
            var map = Path.Combine(parent, "oldmap");
            CopyFolder(Path.Combine(TestFolders.Fixture("Sample"), "map"), map);
            File.Delete(Path.Combine(map, "war3map.lua"));
            File.WriteAllText(Path.Combine(map, "war3map.j"), Jass.Replace("    call InitGlobals()\n", "    call InitGlobals()\n    call StartWaves()\n").Replace("function InitGlobals takes", "function StartWaves takes nothing returns nothing\nendfunction\n\nfunction InitGlobals takes"));
            var log = new StringWriter();

            OldMapImport.Run(map, project, log);

            Assert.Contains("the old main also calls StartWaves, which Moonwell's main does not: they do not run", log.ToString());
            Assert.DoesNotContain("defines none of InitGlobals", log.ToString());
        }

        [Fact]
        public void a_lua_script_with_an_indented_main_and_no_start_function_warns_that_nothing_starts()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Quiet", parent, "1.2.3");
            var map = Path.Combine(parent, "oldmap");
            CopyFolder(Path.Combine(TestFolders.Fixture("Sample"), "map"), map);
            File.WriteAllText(Path.Combine(map, "war3map.lua"), "do\n    function main()\n        CreateAllUnits()\n    end\nend\n");
            var log = new StringWriter();

            OldMapImport.Run(map, project, log);

            Assert.Contains("defines none of InitGlobals, InitCustomTriggers or RunInitializationTriggers, so OldScript.OnGameStart starts nothing", log.ToString());
        }

        [Fact]
        public void a_map_with_the_converted_script_builds_and_reaches_its_variable_from_csharp()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "lua"));
            // The old script's C# wants Half and udg_Gold, so it marks them ---@binding by hand, as the docs say.
            File.WriteAllText(
                Path.Combine(project, "lua", "old_map.lua"),
                Converted().Replace("---@param value integer", "---@binding\n---@param value integer").Replace("---@type integer\nudg_Gold", "---@binding\n---@type integer\nudg_Gold"));
            File.WriteAllText(
                Path.Combine(project, "OldScript.cs"),
                "using Moonwell;\n\nnamespace Sample\n{\n    public sealed class OldScript : GameComponent\n    {\n        public override void OnGameStart()\n        {\n            Lua.OldMap.InitGlobals();\n            Lua.OldMap.udg_Gold = Lua.OldMap.Half(Lua.OldMap.udg_Gold);\n            Lua.OldMap.InitCustomTriggers();\n        }\n    }\n}\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.True(exitCode == 0, error.ToString() + output);
            var script = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));
            Assert.Contains("function Trig_Hello_Actions()", script);
            Assert.Contains("udg_Gold = ", script);
        }

        [Fact]
        public void an_archive_with_no_file_list_gives_its_standard_files_by_their_names()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Protected", parent, "1.2.3");
            var map = Path.Combine(TestFolders.Fixture("Sample"), "map");
            var archive = Path.Combine(parent, "protected.w3x");
            var names = new[] { "war3map.w3i", "war3map.w3e", "war3map.wpm", "war3map.doo", "war3map.shd", "war3mapMap.blp", "war3map.lua" };
            var files = names.Select(name => MpqFile.New(File.OpenRead(Path.Combine(map, name)), name)).ToList();
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { ListFileCreateMode = MpqFileCreateMode.None, AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            OldMapImport.Run(archive, project, new StringWriter());

            foreach (var name in names.Where(name => name != "war3map.lua"))
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(map, name)), File.ReadAllBytes(Path.Combine(project, "map.w3x", name)));
            }
        }

        [Fact]
        public void an_archive_with_no_file_list_gives_the_post_processing_file_and_the_doodads_with_their_lights_unchanged()
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Lit", parent, "1.2.3");
            var map = Path.Combine(TestFolders.Fixture("Sample"), "map");
            var lit = TestFolders.Fixture("DoodadLights");
            var archive = Path.Combine(parent, "lit.w3x");
            var files = new[] { "war3map.w3i", "war3map.w3e", "war3map.wpm", "war3map.shd", "war3mapMap.blp", "war3map.lua" }.Select(name => MpqFile.New(File.OpenRead(Path.Combine(map, name)), name)).ToList();
            files.Add(MpqFile.New(File.OpenRead(Path.Combine(lit, "war3map.doo")), "war3map.doo"));
            files.Add(MpqFile.New(File.OpenRead(Path.Combine(lit, "war3mapPostProcessing.txt")), "war3mapPostProcessing.txt"));
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { ListFileCreateMode = MpqFileCreateMode.None, AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            var log = new StringWriter();
            OldMapImport.Run(archive, project, log);

            foreach (var name in new[] { "war3map.doo", "war3mapPostProcessing.txt" })
            {
                Assert.Equal(File.ReadAllBytes(Path.Combine(lit, name)), File.ReadAllBytes(Path.Combine(project, "map.w3x", name)));
            }

            Assert.DoesNotContain("have no name", log.ToString());
        }

        [Theory]
        [InlineData(@"..\..\escaped.txt")]
        [InlineData(@"Textures\..\..\..\escaped.txt")]
        public void an_archive_listing_a_file_outside_the_project_is_refused_before_anything_is_written(string escaping)
        {
            var parent = folders.TemporaryFolderOutsideRepository();
            var project = NewMap.Write("Escaping", parent, "1.2.3");
            var map = Path.Combine(TestFolders.Fixture("Sample"), "map");
            var archive = Path.Combine(parent, "escaping.w3x");
            var files = new[] { "war3map.w3i", "war3map.lua" }.Select(name => MpqFile.New(File.OpenRead(Path.Combine(map, name)), name)).ToList();
            files.Add(MpqFile.New(new MemoryStream(new byte[] { 1, 2, 3 }), escaping));
            using (MpqArchive.Create(archive, files, new MpqArchiveCreateOptions { AttributesCreateMode = MpqFileCreateMode.None }))
            {
            }

            var refused = Assert.Throws<BuildException>(() => OldMapImport.Run(archive, project, new StringWriter()));

            Assert.Contains(escaping, refused.Message);
            Assert.False(File.Exists(Path.Combine(parent, "escaped.txt")));
            Assert.False(File.Exists(Path.Combine(project, "map.w3x", "war3map.w3i")));
        }

        [Theory]
        [InlineData(@"C:\escaped.txt")]
        [InlineData(@"\escaped.txt")]
        [InlineData(@"C:escaped.txt")]
        [InlineData(@"Textures\.\x.blp")]
        [InlineData(@"..")]
        public void a_rooted_name_a_drive_or_a_dot_part_is_refused(string name)
        {
            var refused = Assert.Throws<BuildException>(() => OldMapImport.Target("old.w3x", Path.Combine(Path.GetTempPath(), "map.w3x"), name));

            Assert.Contains(name, refused.Message);
        }

        [Fact]
        public void a_name_inside_the_map_folder_goes_there()
        {
            var mapFolder = Path.Combine(Path.GetTempPath(), "map.w3x");

            Assert.Equal(Path.Combine(mapFolder, "Textures", "x.blp"), OldMapImport.Target("old.w3x", mapFolder, @"Textures\x.blp"));
        }

        // A script whose names are Lua's: keywords as a function, global, local and parameter, a library's name as a global and a
        // function, and a name that is already taken where a renamed one would go.
        private const string LuaNames = """
            globals
                integer in = 1
                integer do = 2
                string os = "os"
                integer io = 3
                integer CS = 4
                integer old_in = 5
            endglobals

            function end takes integer string, integer table returns integer
                local integer for = string + table
                local integer MoonwellField = 1
                return for + in + do + io + CS + old_in + MoonwellField
            endfunction

            function print takes nothing returns nothing
                // in a comment, os stays
                set os = "os in do"
                set in = end(1, 2)
                call ExecuteFunc("print")
                call ExecuteFunc("end")
            endfunction
            """;

        [Fact]
        public void names_lua_cannot_take_are_renamed_as_globals_functions_locals_and_parameters_and_the_lua_loads()
        {
            var log = new StringWriter();
            var lua = OldMapImport.FromJass(LuaNames, new HashSet<string>(), new HashSet<string>(), log).Replace("\r\n", "\n");

            Assert.Matches(@"(?m)^old2_in = 1$", lua);
            Assert.Matches(@"(?m)^old_do = 2$", lua);
            Assert.Matches(@"(?m)^old_os = ""os""$", lua);
            Assert.Matches(@"(?m)^old_io = 3$", lua);
            Assert.Matches(@"(?m)^CS = 4$", lua);
            Assert.Matches(@"(?m)^old_in = 5$", lua);
            Assert.Contains("function old_end(old_string, old_table)", lua);
            Assert.Contains("function old_print()", lua);
            Assert.Contains("old_MoonwellField", lua);
            Assert.DoesNotContain("local for ", lua);
            Assert.Contains("old_os = \"os in do\"", lua);
            Assert.Contains("ExecuteFunc(\"old_print\")", lua);
            Assert.Contains("ExecuteFunc(\"old_end\")", lua);
            Assert.Contains("renamed", log.ToString());
            Assert.Contains("in to old2_in", log.ToString());

            LuaLoad.Check(lua, new List<string>());
        }

        // Moonwell's compiled script makes no global CS, so a map's CS is kept and not renamed.
        [Fact]
        public void a_jass_global_named_cs_is_kept_as_cs()
        {
            var log = new StringWriter();
            var lua = OldMapImport.FromJass("globals\n    integer CS = 1\nendglobals\nfunction f takes nothing returns integer\n    return CS\nendfunction\n", new HashSet<string>(), new HashSet<string>(), log).Replace("\r\n", "\n");

            Assert.Matches(@"(?m)^CS = 1$", lua);
            Assert.Contains("return CS", lua);
            Assert.DoesNotContain("old_CS", lua);
            Assert.DoesNotContain("renamed", log.ToString());

            LuaLoad.Check(lua, new List<string>());
        }

        [Fact]
        public void a_jass_function_named_cs_is_kept_as_cs()
        {
            var log = new StringWriter();
            var lua = OldMapImport.FromJass("function CS takes nothing returns nothing\nendfunction\nfunction f takes nothing returns nothing\n    call ExecuteFunc(\"CS\")\nendfunction\n", new HashSet<string>(), new HashSet<string>(), log).Replace("\r\n", "\n");

            Assert.Contains("function CS()", lua);
            Assert.Contains("ExecuteFunc(\"CS\")", lua);
            Assert.DoesNotContain("old_CS", lua);
            Assert.DoesNotContain("renamed", log.ToString());

            LuaLoad.Check(lua, new List<string>());
        }

        [Fact]
        public void a_string_that_is_a_renamed_name_but_not_an_executefunc_is_warned_about_and_left()
        {
            var log = new StringWriter();
            var lua = OldMapImport.FromJass("globals\n    integer os = 1\nendglobals\nfunction f takes nothing returns nothing\n    call BJDebugMsg(\"os\")\nendfunction\n", new HashSet<string>(), new HashSet<string>(), log);

            Assert.Contains("BJDebugMsg(\"os\")", lua);
            Assert.Contains("the string \"os\"", log.ToString());
        }

        [Fact]
        public void a_script_with_no_such_names_is_converted_as_before_and_says_nothing()
        {
            var log = new StringWriter();
            OldMapImport.FromJass(Jass, new HashSet<string> { "main", "config", "CreateAllUnits" }, new HashSet<string> { "gg_unit_Hpal_0002" }, log);

            Assert.Equal(string.Empty, log.ToString());
        }

        // The JASS above as import makes it, with the names Moonwell's script for the Sample makes taken out.
        private static string Converted() =>
            OldMapImport.FromJass(Jass, new HashSet<string> { "main", "config", "CreateAllUnits" }, new HashSet<string> { "gg_unit_Hpal_0002" }).Replace("\r\n", "\n");
    }
}
