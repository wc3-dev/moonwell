using War3Net.Build.Script;
using Xunit;

namespace Moonwell.Build.Tests
{
    public sealed class EditorTriggersTests : IDisposable
    {
        private readonly List<string> temporaryFolders = new List<string>();

        [Fact]
        public void the_templates_map_and_the_lua_tests_map_say_nothing()
        {
            var root = Path.Combine(TestFolders.Fixture("."), "..", "..", "..");
            Assert.Null(EditorTriggers.Message(MapProject.Find(Path.Combine(root, "template", "MoonwellMap"))));
            Assert.Null(EditorTriggers.Message(MapProject.Find(Path.Combine(root, "tests", "Moonwell.Lua.Tests"))));
        }

        [Fact]
        public void a_fixtures_map_says_nothing_or_names_its_one_trigger_that_selects_a_unit()
        {
            var projects = 0;
            var named = 0;
            foreach (var map in Directory.GetFiles(TestFolders.Fixture("."), "war3map.w3i", SearchOption.AllDirectories))
            {
                var folder = Path.GetDirectoryName(Path.GetDirectoryName(map))!;
                var parts = folder.Split(Path.DirectorySeparatorChar);
                if (parts.Contains("bin") || parts.Contains("obj") || Directory.GetFiles(folder, "*.csproj").Length != 1)
                {
                    continue;
                }

                projects++;
                var message = EditorTriggers.Message(MapProject.Find(folder));
                if (message != null)
                {
                    named++;
                    Assert.StartsWith("warning: the World Editor map in map has 1 trigger (Initialization) that will not run:", message);
                }
            }

            Assert.True(projects > 60, $"only {projects} projects were found");
            Assert.True(named > 10, $"only {named} maps name a trigger");
        }

        [Fact]
        public void a_new_map_with_its_untouched_melee_initialization_says_nothing()
        {
            var project = NewProject();
            WriteTriggers(project, Trigger("Melee Initialization", "MeleeStartingVisibility", "MeleeStartingHeroLimit", "MeleeGrantHeroItems", "MeleeStartingResources", "MeleeClearExcessUnits", "MeleeStartingUnits", "MeleeStartingAI", "MeleeInitVictoryDefeat"));
            File.WriteAllText(Path.Combine(project.MapFolder, "war3map.lua"), EditorScript);

            Assert.Null(EditorTriggers.Message(project));
        }

        [Fact]
        public void a_trigger_that_runs_is_named_with_what_to_do()
        {
            var project = NewProject();
            WriteTriggers(project, Trigger("Melee Initialization", "MeleeStartingVisibility"), Trigger("Spawn Waves", "PauseGameOn"), Trigger("Win", "PauseGameOff"), Trigger("Lose", "PauseGameOn"), Trigger("Draw", "PauseGameOn"));

            var message = EditorTriggers.Message(project);

            Assert.Equal(
                @"warning: the World Editor map in map.w3x has 4 triggers (Spawn Waves, Win, Lose and 1 more) that will not run: the game runs the script the build makes from the C#, which replaces the one World Editor saved; "
                + "write them in C#, or make the project from the old map with moonwell import, which keeps its script as a library the map starts (the guide's page on old maps)",
                message);
        }

        [Fact]
        public void one_trigger_is_said_in_the_singular()
        {
            var project = NewProject();
            WriteTriggers(project, Trigger("Spawn Waves", "PauseGameOn"));

            Assert.StartsWith("warning: the World Editor map in map.w3x has 1 trigger (Spawn Waves) that will not run:", EditorTriggers.Message(project));
        }

        [Fact]
        public void a_disabled_trigger_a_comment_an_empty_trigger_and_an_empty_folder_say_nothing()
        {
            var project = NewProject();
            var disabled = Trigger("Disabled", "PauseGameOn");
            disabled.IsEnabled = false;
            var comment = Trigger("Note", "PauseGameOn");
            comment.IsComment = true;
            WriteTriggers(project, disabled, comment, Trigger("Nothing"), Make("Only an event", events: new[] { "MapInitializationEvent" }));

            Assert.Null(EditorTriggers.Message(project));
        }

        [Fact]
        public void a_trigger_written_as_text_runs_when_it_has_code()
        {
            var project = NewProject();
            var text = Make("Text trigger", events: Array.Empty<string>());
            text.IsCustomTextTrigger = true;
            var empty = Make("Empty text", events: Array.Empty<string>());
            empty.IsCustomTextTrigger = true;
            WriteTriggers(project, text, empty);
            WriteTexts(project, string.Empty, "function Trig_Text_trigger_Actions()\nend\nfunction Helper()\nend\n", string.Empty);

            var message = EditorTriggers.Message(project);

            Assert.StartsWith("warning: the World Editor map in map.w3x has 1 trigger (Text trigger) that will not run:", message);
        }

        [Fact]
        public void the_maps_custom_script_is_named()
        {
            var project = NewProject();
            WriteTriggers(project);
            WriteTexts(project, "function Shared()\nend\n");

            Assert.StartsWith("warning: the World Editor map in map.w3x has the map's custom script that will not run:", EditorTriggers.Message(project));
        }

        [Fact]
        public void a_function_added_to_the_saved_script_is_named_and_the_editors_own_are_not()
        {
            var project = NewProject();
            File.WriteAllText(Path.Combine(project.MapFolder, "war3map.lua"), EditorScript + "\nfunction Trig_Wave_Actions()\nend\nfunction MyTrigger()\nend\nfunction LH.color(x)\nend\n");

            Assert.StartsWith("warning: the World Editor map in map.w3x has 2 functions of the saved script (MyTrigger, LH.color) that will not run:", EditorTriggers.Message(project));
        }

        [Fact]
        public void a_function_added_to_a_saved_jass_script_is_named()
        {
            var project = NewProject();
            File.WriteAllText(
                Path.Combine(project.MapFolder, "war3map.j"),
                "function InitGlobals takes nothing returns nothing\nendfunction\nfunction Trig_A_Actions takes nothing returns nothing\nendfunction\nfunction main takes nothing returns nothing\nendfunction\nfunction MyTrigger takes nothing returns nothing\nendfunction\n");

            Assert.StartsWith("warning: the World Editor map in map.w3x has a function of the saved script (MyTrigger) that will not run:", EditorTriggers.Message(project));
        }

        [Fact]
        public void a_map_made_by_import_runs_its_old_script_and_says_nothing()
        {
            var project = NewProject();
            WriteTriggers(project, Trigger("Spawn Waves", "PauseGameOn"));
            File.WriteAllText(Path.Combine(project.MapFolder, "war3map.lua"), EditorScript + "\nfunction MyTrigger()\nend\n");
            Directory.CreateDirectory(Path.Combine(project.Folder, "lua"));
            File.WriteAllText(Path.Combine(project.Folder, "lua", OldMapImport.LibraryName), "function InitGlobals()\nend\n");

            Assert.Null(EditorTriggers.Message(project));
        }

        [Fact]
        public void files_that_cannot_be_read_say_nothing_and_do_not_stop()
        {
            var project = NewProject();
            File.WriteAllBytes(Path.Combine(project.MapFolder, "war3map.wtg"), new byte[] { 1, 2, 3 });
            File.WriteAllBytes(Path.Combine(project.MapFolder, "war3map.wct"), new byte[] { 9 });

            Assert.Null(EditorTriggers.Message(project));
            File.WriteAllText(Path.Combine(project.MapFolder, "war3map.lua"), EditorScript + "\nfunction MyTrigger()\nend\n");
            Assert.StartsWith("warning: the World Editor map in map.w3x has a function of the saved script (MyTrigger)", EditorTriggers.Message(project));
        }

        public void Dispose()
        {
            foreach (var folder in temporaryFolders)
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, true);
                }
            }
        }

        private const string EditorScript = "function InitGlobals()\nend\n\nfunction InitCustomPlayerSlots()\nend\n\nfunction InitCustomTeams()\nend\n\nfunction main()\nend\n\nfunction config()\nend\n";

        private MapProject NewProject()
        {
            var folder = Path.Combine(Path.GetTempPath(), "moonwell-build-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(folder, "map.w3x"));
            temporaryFolders.Add(folder);
            File.WriteAllText(Path.Combine(folder, "A.csproj"), string.Empty);
            File.WriteAllText(Path.Combine(folder, "map.w3x", "war3map.w3i"), string.Empty);
            return MapProject.Find(folder);
        }

        // A trigger with the given actions (or conditions-free events) as World Editor writes one: a category's child.
        private static TriggerDefinition Trigger(string name, params string[] actions)
        {
            return Make(name, actions, null);
        }

        private static TriggerDefinition Make(string name, string[]? actions = null, string[]? events = null)
        {
            var trigger = new TriggerDefinition(TriggerItemType.Gui) { Name = name, Description = string.Empty, IsEnabled = true, IsInitiallyOn = true, ParentId = 1 };
            foreach (var one in events ?? new[] { "MapInitializationEvent" })
            {
                trigger.Functions.Add(new TriggerFunction { Type = TriggerFunctionType.Event, Name = one, IsEnabled = true });
            }

            foreach (var one in actions ?? Array.Empty<string>())
            {
                trigger.Functions.Add(new TriggerFunction { Type = TriggerFunctionType.Action, Name = one, IsEnabled = true });
            }

            return trigger;
        }

        private static void WriteTriggers(MapProject project, params TriggerDefinition[] triggers)
        {
            var file = new MapTriggers(MapTriggersFormatVersion.v7, MapTriggersSubVersion.v4) { GameVersion = 1 };
            file.TriggerItems.Add(new TriggerCategoryDefinition(TriggerItemType.RootCategory) { Id = 0, Name = "Untitled", ParentId = -1 });
            file.TriggerItems.Add(new TriggerCategoryDefinition(TriggerItemType.Category) { Id = 1, Name = "Initialization", ParentId = 0, IsExpanded = true });
            var id = 2;
            foreach (var trigger in triggers)
            {
                trigger.Id = id++;
                file.TriggerItems.Add(trigger);
            }

            using var stream = File.Create(Path.Combine(project.MapFolder, "war3map.wtg"));
            using var writer = new BinaryWriter(stream);
            War3Net.Build.Extensions.BinaryWriterExtensions.Write(writer, file);
        }

        // The .wct file: the map's custom script, then the text of each trigger written as text.
        private static void WriteTexts(MapProject project, string global, params string[] triggers)
        {
            var file = new MapCustomTextTriggers(MapCustomTextTriggersFormatVersion.v1, null) { GlobalCustomScriptComment = "comment", GlobalCustomScriptCode = new CustomTextTrigger { Code = global } };
            foreach (var code in triggers)
            {
                file.CustomTextTriggers.Add(new CustomTextTrigger { Code = code });
            }

            using var stream = File.Create(Path.Combine(project.MapFolder, "war3map.wct"));
            using var writer = new BinaryWriter(stream);
            War3Net.Build.Extensions.BinaryWriterExtensions.Write(writer, file);
        }
    }
}
