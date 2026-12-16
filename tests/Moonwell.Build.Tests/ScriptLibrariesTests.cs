using System.Text.RegularExpressions;
using CSharpLua.CoreSystem;
using KeraLua;
using Moonwell.Tool;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The core files the trim leaves out one by one (spans, the rarer collections, Random, Console, File), checked on the
    /// package's own files: kept when the code names them, out of a map that does not, and named by no core file that stays.
    /// </summary>
    [Collection("Builds 2")]
    public sealed class ScriptLibrariesTests : IDisposable
    {
        // A use of each group as CSharp.lua writes it (a probe of the compiler, 2026-12-01), and a check that it runs.
        public static readonly TheoryData<string, string> Uses = new TheoryData<string, string>
        {
            { "Span", "local SpanInt32 = System.Span(System.Int32)\nlocal s = SpanInt32(3)\ns:set(0, 5)\nassert(s:get(0) == 5)\nassert(type(s:ToString()) == \"string\")" },
            { "MemoryExtensions", "local d = System.MemoryExtensions.AsSpan(System.Array(System.Int32)(3))\nassert(d:getLength() == 3)" },
            { "ReadOnlySpan", "local ReadOnlySpanInt32 = System.ReadOnlySpan(System.Int32)\nlocal f = ReadOnlySpanInt32.ctorArray(System.Array(System.Int32)(2))\nassert(f:getLength() == 2)" },
            { "Queue", "local QueueInt32 = System.Queue(System.Int32)\nlocal q = QueueInt32()\nq:Enqueue(4)\nassert(q:Dequeue() == 4)" },
            { "Stack", "local StackInt32 = System.Stack(System.Int32)\nlocal s = StackInt32()\ns:Push(4)\nassert(s:Pop() == 4)" },
            { "LinkedList", "local LinkedListInt32 = System.LinkedList(System.Int32)\nlocal l = LinkedListInt32()\nl:AddLast(3)\nassert(l:getCount() == 1)" },
            { "SortedList", "local SortedListInt32Int32 = System.SortedList(System.Int32, System.Int32)\nlocal d = SortedListInt32Int32()\nd:AddKeyValue(2, 3)\nassert(d:get(2) == 3)" },
            { "SortedDictionary", "local SortedDictionaryInt32Int32 = System.SortedDictionary(System.Int32, System.Int32)\nlocal d = SortedDictionaryInt32Int32()\nd:AddKeyValue(2, 3)\nassert(d:get(2) == 3)" },
            { "PriorityQueue", "local PriorityQueueInt32Int32 = System.PriorityQueue(System.Int32, System.Int32)\nlocal q = PriorityQueueInt32Int32()\nq:Enqueue(7, 1)\nassert(q:Dequeue() == 7)" },
            { "Random", "assert(System.Random(3):Next(10) < 10)" },
            { "Console", "System.Console.WriteLine(\"x\")" },
            { "File", "local SystemIO = System.IO\nassert(SystemIO.File ~= nil)" },
        };

        private static readonly string[] OneByOne = Uses.Select(row => (string)row[0]).ToArray();

        private readonly SampleBuilds builds;

        private readonly TestFolders folders;

        public ScriptLibrariesTests(SampleBuilds builds, ITestOutputHelper output)
        {
            this.builds = builds;
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void every_group_has_its_files_among_the_core_files()
        {
            var groups = CoreSystemProvider.GetCoreSystemFiles().Select(ScriptLibraries.GroupOf).ToHashSet();

            Assert.All(ScriptLibraries.TrimmedGroups, group => Assert.Contains(group.Name, groups));
        }

        [Fact]
        public void no_core_file_the_trim_keeps_names_a_group_it_trims()
        {
            // So an update of the core package that has a kept file use a trimmed one cannot leave it out silently.
            var files = CoreSystemProvider.GetCoreSystemFiles().Select(file => (Group: ScriptLibraries.GroupOf(file), Text: WithoutComments(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file))))).ToList();
            foreach (var group in ScriptLibraries.TrimmedGroups)
            {
                var names = files.Where(file => file.Group == group.Name).SelectMany(file => ScriptLibraries.DefinedNames(file.Text)).Concat(group.Names).Distinct().ToList();
                Assert.NotEmpty(names);
                foreach (var kept in files.Where(file => file.Group == null))
                {
                    var named = names.Where(name => ScriptLibraries.Names(kept.Text, name)).ToList();
                    Assert.True(named.Count == 0, $"a core file the trim keeps names {string.Join(", ", named)} of {group.Name}");
                }
            }
        }

        [Theory]
        [InlineData("Span", "System.Span")]
        [InlineData("MemoryExtensions", "System.MemoryExtensions")]
        [InlineData("ReadOnlySpan", "System.ReadOnlySpan")]
        [InlineData("Queue", "System.Queue System.queue System.queueFromTable System.Collections.Generic.Queue")]
        [InlineData("Stack", "System.Stack System.stack System.stackFromTable System.Collections.Generic.Stack")]
        [InlineData("LinkedList", "System.LinkedList System.LinkedListNode System.linkedListFromTable System.Collections.Generic.LinkedList")]
        [InlineData("SortedList", "System.SortedList System.Collections.Generic.SortedList")]
        [InlineData("SortedDictionary", "System.SortedDictionary System.Collections.Generic.SortedDictionary")]
        [InlineData("PriorityQueue", "System.PriorityQueue System.Collections.Generic.PriorityQueue")]
        [InlineData("Random", "System.Random")]
        [InlineData("Console", "System.Console")]
        [InlineData("File", "System.IO System.IO.File System.IO.IOException")]
        public void a_group_is_kept_by_each_name_its_uses_are_written_with(string group, string names)
        {
            var trimmed = ScriptLibraries.TrimmedGroups.Single(one => one.Name == group);
            var defined = CoreSystemProvider.GetCoreSystemFiles().Where(file => ScriptLibraries.GroupOf(file) == group)
                .SelectMany(file => ScriptLibraries.DefinedNames(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)))).Concat(trimmed.Names).ToHashSet();

            Assert.All(names.Split(' '), name => Assert.Contains(name, defined));
        }

        [Fact]
        public void a_script_that_names_none_of_them_has_none_and_loads()
        {
            var script = ScriptLibraries.Trim(Linked() + "function main() end\n");

            foreach (var group in OneByOne)
            {
                Assert.DoesNotContain(FirstLine(group), script);
            }

            Assert.DoesNotContain("moonwell trim", script);
            Run(script);
        }

        [Theory]
        [MemberData(nameof(Uses))]
        public void a_script_that_names_one_keeps_it_and_it_runs(string group, string use)
        {
            var script = ScriptLibraries.Trim(Linked() + use + "\n");

            Assert.Contains(FirstLine(group), script);
            Assert.DoesNotContain("moonwell trim", script);
            foreach (var other in OneByOne.Where(other => other != group && !Needs(group).Contains(other)))
            {
                Assert.DoesNotContain(FirstLine(other), script);
            }

            Run(script);
        }

        // The groups a kept group names when it loads or runs: the extension methods read a Span, and a Span's ToString calls
        // System.spanToString, which the ReadOnlySpan file defines (the core package 2.0.3-moonwell.24 on).
        private static string[] Needs(string group) => group switch
        {
            "MemoryExtensions" => new[] { "Span", "ReadOnlySpan" },
            "Span" => new[] { "ReadOnlySpan" },
            _ => Array.Empty<string>(),
        };

        [Fact]
        public void the_samples_scripts_have_none_of_them()
        {
            foreach (var script in new[] { builds.Development.Script, builds.Release.Script })
            {
                foreach (var group in OneByOne)
                {
                    Assert.DoesNotContain(FirstLine(group), script);
                }
            }
        }

        [Fact]
        public void a_lua_library_of_the_maps_that_names_one_keeps_it()
        {
            var project = folders.TemporaryCopyOf("Sample");
            Directory.CreateDirectory(Path.Combine(project, "lua"));
            File.WriteAllText(Path.Combine(project, "lua", "pile.lua"), "function NewPile()\n  return System.Stack(System.Int32)()\nend\n");

            var output = new StringWriter();
            var error = new StringWriter();
            var exitCode = Cli.Run(new[] { "build", project, "--release" }, output, error, (_, _) => throw new InvalidOperationException("build starts nothing"));

            Assert.True(exitCode == 0, error.ToString() + output);
            var script = File.ReadAllText(Path.Combine(project, "build", "Sample", "war3map.lua"));
            Assert.Contains(FirstLine("Stack"), script);
            Assert.DoesNotContain(FirstLine("Queue"), script);
        }

        // The core files as CSharp.lua links them, each in its own do ... end block, the grouped ones between their marker lines.
        private static string Linked()
        {
            var script = string.Empty;
            foreach (var file in CoreSystemProvider.GetCoreSystemFiles())
            {
                var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file));
                var group = ScriptLibraries.GroupOf(file);
                script += "do\n" + (group == null ? text.Replace("\r\n", "\n").TrimEnd('\n') + "\n" : ScriptLibraries.Marked(group, text)) + "end\n\n";
            }

            return script;
        }

        // A line only the group's file has: the line that defines its class, or for MemoryExtensions its table.
        private static string FirstLine(string group)
        {
            var file = CoreSystemProvider.GetCoreSystemFiles().Single(one => ScriptLibraries.GroupOf(one) == group);
            var text = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, file)).Replace("\r\n", "\n");
            return text.Split('\n').First(line => Regex.IsMatch(line, @"define\(""|defStc\(""|^System\.MemoryExtensions = "));
        }

        private static void Run(string script)
        {
            using var lua = new KeraLua.Lua();
            Assert.True(lua.LoadString(script, "war3map.lua") == LuaStatus.OK, lua.ToString(-1));
            Assert.True(lua.PCall(0, 0, 0) == LuaStatus.OK, lua.ToString(-1));
        }

        private static string WithoutComments(string lua)
        {
            var text = Regex.Replace(lua, @"--\[(=*)\[.*?\]\1\]", string.Empty, RegexOptions.Singleline);
            return Regex.Replace(text, @"--[^\n]*", string.Empty);
        }
    }
}
