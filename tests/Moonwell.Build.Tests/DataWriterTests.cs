using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The C# the build writes from the files in data\ (decision 259), and a map built with it.</summary>
    [Collection("Builds 2")]
    public sealed class DataWriterTests : IDisposable
    {
        private readonly TestFolders folders;

        public DataWriterTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void a_csv_is_a_table_of_typed_columns_with_its_rows_named_by_the_first()
        {
            var written = Write(("abilities.csv", "Id,Damage,Cooldown:float,Note\nSmite,75;150;225,9,\"Hits, hard\"\nBig Bash,10,5.5,\n"));

            Assert.Contains("    public static class Data\n", written);
            Assert.Contains("        public static class Abilities\n", written);
            Assert.Contains("                public readonly string Id;\n", written);
            Assert.Contains("                public readonly int[] Damage;\n", written);
            Assert.Contains("                public readonly float Cooldown;\n", written);
            Assert.Contains("                public readonly string Note;\n", written);
            Assert.Contains("            public static readonly Row Smite = new Row(\"Smite\", new int[] { 75, 150, 225 }, 9f, \"Hits, hard\");\n", written);
            Assert.Contains("            public static readonly Row BigBash = new Row(\"Big Bash\", new int[] { 10 }, 5.5f, \"\");\n", written);
            Assert.Contains("            public static readonly Row[] All = new Row[] { Smite, BigBash };\n", written);
        }

        [Fact]
        public void a_csv_whose_first_column_is_marked_unnamed_is_a_list_of_rows_that_may_repeat_it()
        {
            var written = Write(("barks.csv", "Event:unnamed,Line\nHit,Ow\nHit,Argh\nDeath,Aah\n"));

            Assert.Contains("public readonly string Event;\n", written);
            Assert.Contains("public static readonly Row[] All = new Row[] { new Row(\"Hit\", \"Ow\"), new Row(\"Hit\", \"Argh\"), new Row(\"Death\", \"Aah\") };", written);
            Assert.DoesNotContain("public static readonly Row Hit", written);
        }

        [Fact]
        public void a_column_empty_in_every_row_is_an_int_unless_the_header_says_text()
        {
            var written = Write(("notes.csv", "Id,Note,Said:text\nA,,\nB,,\n"));

            Assert.Contains("public readonly int Note;\n", written);
            Assert.Contains("public readonly string Said;\n", written);
        }

        [Fact]
        public void a_csv_whose_first_column_is_numbers_has_its_rows_in_all_only()
        {
            var written = Write(("waves.csv", "Wave,Unit,Count\r\n1,Footman,10\r\n2,Knight,4\r\n"));

            Assert.Contains("public static readonly Row[] All = new Row[] { new Row(1, \"Footman\", 10), new Row(2, \"Knight\", 4) };", written);
            Assert.DoesNotContain("public static readonly Row Footman", written);
        }

        [Fact]
        public void a_json_file_is_typed_from_its_shape()
        {
            var written = Write(("quests.json", """
                {
                  "Intro": {
                    "Title": "The Keep",
                    "Gold": 100,
                    "Steps": [ { "Text": "Go", "Count": 1 }, { "Text": "Fight", "Count": 2.5, "Boss": true } ]
                  },
                  "Rates": [1, 2.5]
                }
                """));

            Assert.Contains("        public static class Quests\n", written);
            Assert.Contains("            public static class Intro\n", written);
            Assert.Contains("                public static readonly string Title = \"The Keep\";\n", written);
            Assert.Contains("                public static readonly int Gold = 100;\n", written);
            Assert.Contains("                public sealed class StepsItem\n", written);
            Assert.Contains("                    public readonly float Count;\n", written);
            Assert.Contains("                    public readonly bool Boss;\n", written);
            Assert.Contains("                public static readonly StepsItem[] Steps = new StepsItem[] { new StepsItem(\"Go\", 1f, false), new StepsItem(\"Fight\", 2.5f, true) };\n", written);
            Assert.Contains("            public static readonly float[] Rates = new float[] { 1f, 2.5f };\n", written);
        }

        [Fact]
        public void a_json_list_of_objects_holding_lists_of_objects_names_the_inner_classes_by_the_classes_they_are_nested_in()
        {
            var written = Write(("delta.json", """
                {
                  "Routes": [
                    { "Name": "North", "Points": [ { "X": 1, "Y": 2, "Marks": [ { "Id": 7 } ] }, { "X": 3, "Y": 4, "Marks": [] } ] },
                    { "Name": "South", "Points": [] }
                  ],
                  "Lanes": [ { "Name": "Mid", "Points": [ { "X": 5, "Y": 6, "Marks": [ { "Id": 8 } ] } ] } ]
                }
                """));

            Assert.Contains("            public sealed class RoutesItem\n", written);
            Assert.Contains("                public sealed class PointsItem\n", written);
            Assert.Contains("                    public sealed class MarksItem\n", written);
            Assert.Contains("new RoutesItem(\"North\", new RoutesItem.PointsItem[] { new RoutesItem.PointsItem(1, 2, new RoutesItem.PointsItem.MarksItem[] { new RoutesItem.PointsItem.MarksItem(7) }), new RoutesItem.PointsItem(3, 4, new RoutesItem.PointsItem.MarksItem[0]) })", written);
            Assert.Contains("new RoutesItem(\"South\", new RoutesItem.PointsItem[0])", written);
            Assert.Contains("new LanesItem(\"Mid\", new LanesItem.PointsItem[] { new LanesItem.PointsItem(5, 6, new LanesItem.PointsItem.MarksItem[] { new LanesItem.PointsItem.MarksItem(8) }) })", written);
            Assert.Empty(CompileErrors(written));
        }

        // The errors of compiling the text of Data.g.cs by itself.
        internal static IReadOnlyList<string> CompileErrors(string text)
        {
            var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!)
                .Split(Path.PathSeparator)
                .Where(path => !Path.GetFileName(path).StartsWith("Moonwell", StringComparison.Ordinal))
                .Select(path => MetadataReference.CreateFromFile(path))
                .ToList();
            var compilation = CSharpCompilation.Create(
                "DataProbe",
                new[] { CSharpSyntaxTree.ParseText(text) },
                references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            return compilation.GetDiagnostics()
                .Where(one => one.Severity == DiagnosticSeverity.Error)
                .Select(one => one.ToString())
                .ToList();
        }

        [Theory]
        [InlineData("bad.csv", "Id,A\nx,1,2\n", @"data\bad.csv:2:5: 3 values, and the header names 2 columns")]
        [InlineData("bad.csv", "Id,A:int\nx,1.5\n", @"data\bad.csv:2:3: the column A is int, and '1.5' is not a whole number")]
        [InlineData("bad.csv", "Id,A:float\nx,much\n", @"data\bad.csv:2:3: the column A is float, and 'much' is not a number")]
        [InlineData("bad.csv", "Id,A\n\"x,1\n", @"data\bad.csv:2: a quoted value has no closing quote")]
        [InlineData("bad.csv", "", @"data\bad.csv has no header line")]
        [InlineData("bad.csv", "Id,A\nx,1\nx,2\n", @"data\bad.csv:3:1: the row's name X is taken by an earlier row")]
        [InlineData("bad.csv", "Id,Row\nx,1\n", @"data\bad.csv:1:4: the column Row makes the name Row, which the rows' class has; name the column otherwise, such as Tier or Number")]
        [InlineData("bad.csv", "Id,A:unnamed\nx,1\n", @"data\bad.csv:1:4: the column A:unnamed is unnamed, which only the first column can be: its values are what name the rows")]
        [InlineData("bad.csv", "Id,A:number\nx,1\n", @"data\bad.csv:1:4: the column A:number asks for the type number; use int, float or text")]
        [InlineData("bad.csv", "Id,A\nÅsa,1\n", @"data\bad.csv:2:1: the row's name ('Åsa') has the letter Å, and the map's Lua takes names of the letters a to z, digits and _ only")]
        [InlineData("bad.json", "[1, \"a\"]", @"data\bad.json:1:5: All holds a number in one place and text in another; a list's items share one shape")]
        [InlineData("2nd.json", "{}", @"data\2nd.json: its file name makes no C# name ('2nd'); start it with a letter")]
        public void a_file_the_build_cannot_make_into_csharp_fails_it(string file, string text, string expected)
        {
            var error = Assert.Throws<BuildException>(() => Write((file, text)));

            Assert.Equal(expected, error.Message);
        }

        [Fact]
        public void every_mistake_of_every_file_is_reported_at_its_line_in_the_files_order()
        {
            var error = Assert.Throws<BuildException>(() => Write(
                ("waves.json", """{ "Rates": [1, "a"], "Camps": [ { "2x": 1 }, { "2x": 2 } ] }"""),
                ("units.csv", "Id,Life:int,Speed:number,2nd\nFootman,420,270,a\nKnight,x,350,b,extra\nFootman,1.5,300,c\nÅsa,500,300,d\n")));

            Assert.Equal(
                new[]
                {
                    @"data\units.csv:1:13: the column Speed:number asks for the type number; use int, float or text",
                    @"data\units.csv:1:26: the column 2nd makes no C# name ('2nd'); start it with a letter",
                    @"data\units.csv:3:16: 5 values, and the header names 4 columns",
                    @"data\units.csv:3:8: the column Life is int, and 'x' is not a whole number",
                    @"data\units.csv:4:9: the column Life is int, and '1.5' is not a whole number",
                    @"data\units.csv:4:1: the row's name Footman is taken by an earlier row",
                    @"data\units.csv:5:1: the row's name ('Åsa') has the letter Å, and the map's Lua takes names of the letters a to z, digits and _ only",
                    @"data\waves.json:1:16: Rates holds a number in one place and text in another; a list's items share one shape",
                    @"data\waves.json:1:35: the key 2x makes no C# name ('2x'); start it with a letter",
                    @"data\waves.json:1:48: the key 2x makes no C# name ('2x'); start it with a letter",
                },
                Lines(error));
        }

        [Fact]
        public void a_file_that_cannot_be_read_ends_there_and_the_others_are_still_checked()
        {
            var error = Assert.Throws<BuildException>(() => Write(
                ("a.csv", "Id,A\n\"x,1\nanything,2\n"),
                ("b.json", "{ \"Rates\": [1, "),
                ("c.csv", "Id,A:int\nx,y\nz,w\n")));

            var lines = Lines(error);
            Assert.Equal(4, lines.Length);
            Assert.Equal(@"data\a.csv:2: a quoted value has no closing quote", lines[0]);
            Assert.StartsWith(@"data\b.json:1:", lines[1]);
            Assert.Contains(": the file is not JSON: ", lines[1]);
            Assert.Equal(@"data\c.csv:2:3: the column A is int, and 'y' is not a whole number", lines[2]);
            Assert.Equal(@"data\c.csv:3:3: the column A is int, and 'w' is not a whole number", lines[3]);
        }

        [Fact]
        public void a_json_files_mistakes_are_each_named_at_the_line_the_reader_found_it_on()
        {
            // Line 4 repeats a key; 5 and 6 are a list whose item on 6 differs; 8 is a key whose objects need a class line 7
            // took; 10 is an item of that list of objects with a key that makes no name and a value that differs from line 9's.
            var error = Assert.Throws<BuildException>(() => Write(("quests.json", """
                {
                  "Title": "The Keep",
                  "2nd": 1,
                  "Title": "again",
                  "Rates": [1,
                    "a"],
                  "StepsItem": 1,
                  "Steps": [
                    { "Text": "Go", "Count": 1 },
                    { "Text": 2, "2x": 3 }
                  ]
                }
                """)));

            Assert.Equal(
                new[]
                {
                    @"data\quests.json:3:3: the key 2nd makes no C# name ('2nd'); start it with a letter",
                    @"data\quests.json:4:3: the key Title makes the name Title, which another key makes",
                    @"data\quests.json:6:5: Rates holds a number in one place and text in another; a list's items share one shape",
                    @"data\quests.json:8:3: the key Steps needs the class StepsItem, which another key makes",
                    @"data\quests.json:10:18: the key 2x makes no C# name ('2x'); start it with a letter",
                    @"data\quests.json:10:7: Steps.Text holds text in one place and a number in another; a list's items share one shape",
                },
                Lines(error));
        }

        [Fact]
        public void a_file_that_is_not_json_is_named_at_the_line_the_reader_stopped_on()
        {
            var error = Assert.Throws<BuildException>(() => Write(("b.json", "{\n  \"Rates\": [1,\n    2 }\n")));

            Assert.StartsWith(@"data\b.json:3:7: the file is not JSON: ", error.Message);
            Assert.DoesNotContain("LineNumber", error.Message);
        }

        [Fact]
        public void a_json_syntax_error_is_named_at_its_column_in_characters_not_bytes()
        {
            var error = Assert.Throws<BuildException>(() => Write(("b.json", "{\n  \"Å\": [1,, 2]\n}\n")));

            Assert.StartsWith(@"data\b.json:2:11: the file is not JSON: ", error.Message);
        }

        [Fact]
        public void a_json_key_and_item_mistake_is_named_at_the_key_or_item_column()
        {
            var error = Assert.Throws<BuildException>(() => Write(("k.json", "{\n  \"ok\": 1,\n    \"2x\": [1, \"a\"]\n}\n")));

            Assert.Equal(
                new[]
                {
                    @"data\k.json:3:5: the key 2x makes no C# name ('2x'); start it with a letter",
                    @"data\k.json:3:15: 2x holds a number in one place and text in another; a list's items share one shape",
                },
                Lines(error));
        }

        [Fact]
        public void every_wrong_header_cell_and_value_of_a_csv_file_is_named_at_its_column()
        {
            var error = Assert.Throws<BuildException>(() => Write(("c.csv", "Id, A:int ,B:number,2nd\nx,  1.5,2,3\n y,2,3,4,5\n")));

            Assert.Equal(
                new[]
                {
                    @"data\c.csv:1:12: the column B:number asks for the type number; use int, float or text",
                    @"data\c.csv:1:21: the column 2nd makes no C# name ('2nd'); start it with a letter",
                    @"data\c.csv:2:5: the column A is int, and '  1.5' is not a whole number",
                    @"data\c.csv:3:10: 5 values, and the header names 4 columns",
                },
                Lines(error));
        }

        [Fact]
        public void two_files_of_one_name_are_reported_and_each_is_still_checked()
        {
            var error = Assert.Throws<BuildException>(() => Write(("Waves.csv", "Id,A:int\nx,1\n"), ("waves.json", "[1, \"a\"]")));

            Assert.Equal(
                new[]
                {
                    @"data\Waves.csv and data\waves.json both make Data.Waves; rename one",
                    @"data\waves.json:1:5: All holds a number in one place and text in another; a list's items share one shape",
                },
                Lines(error));
        }

        [Fact]
        public void a_file_with_many_mistakes_reports_fifty_and_counts_the_rest()
        {
            var text = new StringBuilder("Id,A:int\n");
            for (var row = 1; row <= 60; row++)
            {
                text.Append('r').Append(row).Append(",x\n");
            }

            var error = Assert.Throws<BuildException>(() => Write(("many.csv", text.ToString())));

            var lines = Lines(error);
            Assert.Equal(51, lines.Length);
            Assert.Equal(@"data\many.csv:2:4: the column A is int, and 'x' is not a whole number", lines[0]);
            Assert.Equal(@"data\many.csv:51:5: the column A is int, and 'x' is not a whole number", lines[49]);
            Assert.Equal(@"and 10 more in data\many.csv", lines[50]);
        }

        [Fact]
        public void a_build_reports_the_mistakes_of_data_files_and_of_looks_and_models_tables_together()
        {
            var copy = folders.TemporaryCopyOfSample();
            Directory.CreateDirectory(Path.Combine(copy, "data"));
            File.WriteAllText(Path.Combine(copy, "data", "units.csv"), "Id,Life:int\nFootman,x\nKnight,y\n");
            var assets = Path.Combine(copy, "assets", "war3mapImported");
            Directory.CreateDirectory(assets);
            File.WriteAllText(Path.Combine(assets, "A.looks.csv"), "Name,Color\n\"Backing,000000\n");
            File.WriteAllText(Path.Combine(assets, "B.looks.csv"), "Name,Color\nBacking,black\nbacking,000000\n");
            File.WriteAllText(Path.Combine(assets, "A.models.csv"), "Name,Model\nFootman,Footman\n");
            File.WriteAllText(Path.Combine(assets, "B.models.csv"), "Name,Model,Facing\nFootman,a.mdx,left\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(copy, new BuildOptions(), TextWriter.Null));

            Assert.Equal(
                new[]
                {
                    @"data\units.csv:2:9: the column Life is int, and 'x' is not a whole number",
                    @"data\units.csv:3:8: the column Life is int, and 'y' is not a whole number",
                    @"assets\war3mapImported\A.looks.csv:2: a quoted value has no closing quote",
                    @"assets\war3mapImported\B.looks.csv:2:9: the colour black is not six hex digits, red, green and blue, as 00ff00",
                    @"assets\war3mapImported\B.looks.csv:3:1: two rows make the name Backing",
                    @"assets\war3mapImported\A.models.csv:2:9: Model is the path of one of the game's models, as Units\Human\Footman\Footman.mdx, not Footman",
                    @"assets\war3mapImported\B.models.csv:2:15: Facing is how far the model turns from facing the player, in degrees from -360 to 360, not left",
                },
                Lines(error));
            Assert.False(File.Exists(Path.Combine(MapProject.Find(copy).GeneratedFolder, DataWriter.FileName)));
        }

        [Fact]
        public void a_build_reports_every_mistake_of_its_csv_json_looks_and_models_files_once_in_one_list_and_writes_no_map()
        {
            var copy = folders.TemporaryCopyOfSample();
            var project = MapProject.Find(copy);
            Directory.CreateDirectory(project.DataFolder);
            File.WriteAllText(Path.Combine(project.DataFolder, "units.csv"), "Id,Life:int\nFootman,x\n");
            File.WriteAllText(Path.Combine(project.DataFolder, "waves.json"), "[\n  { \"Count\": 1 },\n  { \"Count\": \"many\" },\n  { \"Count\": \"few\" }\n]\n");
            File.WriteAllText(Path.Combine(project.DataFolder, "zones.json"), "{\n  \"North\": 1,\n  \"North\": 2,\n");
            var assets = Path.Combine(copy, "assets", "war3mapImported");
            Directory.CreateDirectory(assets);
            File.WriteAllText(Path.Combine(assets, "Icons.looks.csv"), "Name,Of,Round\nWolves,Wolfs,yes\nBears,Bares,yes\nBoars,Boars,maybe\n");
            File.WriteAllText(Path.Combine(assets, "Heroes.models.csv"), "Name,Model\nFootman,Footman\n");

            var error = Assert.Throws<BuildException>(() => MapBuild.Run(copy, new BuildOptions(), TextWriter.Null));

            // By file in the order the build reads them (data\ by name, then looks, then models tables), each file's by line.
            var lines = Lines(error);
            Assert.Equal(
                new[]
                {
                    @"data\units.csv:2:9: the column Life is int, and 'x' is not a whole number",
                    @"data\waves.json:3:5: All.Count holds a number in one place and text in another; a list's items share one shape",
                    @"data\waves.json:4:5: All.Count holds a number in one place and text in another; a list's items share one shape",
                    @"assets\war3mapImported\Icons.looks.csv:2:8: Of is objects or a folder in assets, and there is no assets\Wolfs",
                    @"assets\war3mapImported\Icons.looks.csv:3:7: Of is objects or a folder in assets, and there is no assets\Bares",
                    @"assets\war3mapImported\Icons.looks.csv:4:13: Round is yes, no or empty, not maybe",
                    @"assets\war3mapImported\Icons.looks.csv:4:7: Of is objects or a folder in assets, and there is no assets\Boars",
                    @"assets\war3mapImported\Heroes.models.csv:2:9: Model is the path of one of the game's models, as Units\Human\Footman\Footman.mdx, not Footman",
                },
                lines.Where(line => !line.StartsWith(@"data\zones.json", StringComparison.Ordinal)).ToArray());

            // zones.json stops being JSON at its end, past the repeated key, which is then not reached.
            Assert.StartsWith(@"data\zones.json:4:", lines[3]);
            Assert.Contains(": the file is not JSON: ", lines[3]);
            Assert.Equal(9, lines.Length);
            Assert.False(File.Exists(project.ArchivePath));
        }

        [Fact]
        public void without_data_files_an_earlier_builds_file_is_deleted()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(project.GeneratedFolder);
            var left = Path.Combine(project.GeneratedFolder, DataWriter.FileName);
            File.WriteAllText(left, "namespace Left { }");

            DataWriter.Write(project);

            Assert.False(File.Exists(left));
        }

        [Fact]
        public void a_map_reads_its_data_in_an_object_and_in_game_code()
        {
            var copy = folders.TemporaryCopyOfSample();
            var data = Path.Combine(copy, "data");
            Directory.CreateDirectory(data);
            File.WriteAllText(Path.Combine(data, "abilities.csv"), "Id,Damage:float\nSmite,75;150;225\n");

            // Three hundred rows: each is a constructor call, so the Lua's limit of 200 locals in a function is not reached.
            var waves = new StringBuilder("Wave,Unit,Count\n");
            for (var wave = 1; wave <= 300; wave++)
            {
                waves.Append(wave).Append(",Footman,").Append(wave % 7).Append('\n');
            }

            File.WriteAllText(Path.Combine(data, "waves.csv"), waves.ToString());
            File.WriteAllText(Path.Combine(copy, "Objects.cs"), """
                namespace Sample
                {
                    [Moonwell.Objects.ObjectId("A001")]
                    public sealed class Smite : Moonwell.Objects.Human.Abilities.StormBolt
                    {
                        public Smite()
                        {
                            Default.Damage = Levels(Moonwell.Data.Abilities.Smite.Damage);
                        }
                    }

                    public static class Spawns
                    {
                        public static int Count()
                        {
                            var total = 0;
                            foreach (var wave in Moonwell.Data.Waves.All)
                            {
                                total += wave.Count;
                            }

                            return total;
                        }
                    }
                }
                """);

            MapBuild.Run(copy, new BuildOptions(), TextWriter.Null);

            var staged = Path.Combine(copy, "build", "Sample");
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(staged, "war3map.w3a")), Encoding.UTF8);
            var smite = Assert.Single(reader.ReadAbilityObjectData().NewAbilities, one => one.NewId == Rawcodes.IdOf("A001"));
            Assert.Equal(
                new[] { 75f, 150f, 225f },
                smite.Modifications.Where(one => one.Id == Rawcodes.IdOf("Htb1")).OrderBy(one => one.Level).Select(one => Convert.ToSingle(one.Value)).ToArray());
            Assert.Contains("Waves", File.ReadAllText(Path.Combine(staged, "war3map.lua")));
        }

        private static string[] Lines(BuildException error)
        {
            return error.Message.Split(Environment.NewLine);
        }

        [Fact]
        public void a_file_with_the_same_text_is_not_written_again_but_is_touched_when_a_data_file_is_newer()
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(project.DataFolder);
            var data = Path.Combine(project.DataFolder, "tuning.csv");
            var generated = Path.Combine(project.GeneratedFolder, DataWriter.FileName);
            File.WriteAllText(data, "Name,Value\nSpeed,5\n");
            DataWriter.Write(project);
            var earlier = DateTime.UtcNow.AddHours(-2);
            File.SetLastWriteTimeUtc(data, earlier.AddHours(-1));
            File.SetLastWriteTimeUtc(generated, earlier);

            DataWriter.Write(project);
            Assert.Equal(earlier, File.GetLastWriteTimeUtc(generated));

            // A data file that is touched and makes the same classes must not leave the compile stopped by MoonwellCheckData.
            File.SetLastWriteTimeUtc(data, DateTime.UtcNow.AddHours(-1));
            DataWriter.Write(project);
            Assert.True(File.GetLastWriteTimeUtc(generated) >= File.GetLastWriteTimeUtc(data));

            File.WriteAllText(data, "Name,Value\nSpeed,6\n");
            File.SetLastWriteTimeUtc(generated, earlier);
            DataWriter.Write(project);
            Assert.Contains("6", File.ReadAllText(generated));
            Assert.True(File.GetLastWriteTimeUtc(generated) > earlier);
        }

        private const string RowBase = """
            namespace Sample
            {
                public abstract class ItemFromRow : Moonwell.Objects.Items.ClawsOfAttack15
                {
                    protected ItemFromRow(Moonwell.Data.Items.Row row)
                    {
                        Default.Name = row.Name;
                    }
                }
            }
            """;

        [Fact]
        public void a_column_of_ids_that_names_a_class_makes_a_class_of_each_row_with_its_id_and_a_type_id()
        {
            var written = WriteWith(RowBase, ("items.csv", "Name,Id:Sample.ItemFromRow,Gold\nAshbreaker,I001,450\nSun Shield,I0A2,300\n"));

            Assert.Contains("                public readonly int TypeId;\n", written);
            Assert.Contains("public static readonly Row Ashbreaker = new Row(\"Ashbreaker\", \"I001\", 450, " + ObjectLua.FourCC("I001") + ");", written);
            Assert.Contains("public static Row ByTypeId(int typeId)", written);
            Assert.Contains("namespace Moonwell.DataTypes.Items\n", written);
            Assert.Contains("    [global::Moonwell.Objects.ObjectId(\"I0A2\")]\n    public sealed class SunShield : global::Sample.ItemFromRow\n", written);
            Assert.Contains("public SunShield() : base(global::Moonwell.Data.Items.SunShield)", written);
        }

        [Fact]
        public void a_rows_type_id_is_the_number_the_games_creating_calls_take()
        {
            Assert.Equal(ObjectTypes.FourCC("I0A1"), DataClasses.TypeIdOf("I0A1"));
            Assert.Equal(ObjectTypes.FourCC("hfoo"), DataClasses.TypeIdOf("hfoo"));
        }

        [Fact]
        public void a_data_file_without_such_a_header_has_no_type_ids_and_no_classes()
        {
            var written = Write(("items.csv", "Name,Id,Gold\nAshbreaker,I001,450\n"));

            Assert.DoesNotContain("TypeId", written);
            Assert.DoesNotContain("DataTypes", written);
        }

        [Theory]
        [InlineData("Name,Id:Sample.ItemFromRow\nA,I001\nB,I00\n", @"data\items.csv:3:3: the id 'I00' of the row B is not four characters of letters and digits; an object id is four, such as I001")]
        [InlineData("Name,Id:Sample.ItemFromRow\nA,I001\nB,I001\n", @"data\items.csv:3:3: the id I001 of the row B is also the id of the row A on line 2; each row needs an id of its own")]
        [InlineData("Name,Id:Sample.ItemFromRow\nA,H001\n", @"data\items.csv:2:3: the id H001 of the row A is the id of the class Sample.Arthas in the map's code ([ObjectId(""H001"")]); give the row or the class another id")]
        [InlineData("Name,Id:Sample.Missing\nA,I001\n", @"data\items.csv:1:6: the class Sample.Missing is not in the map's code; write it, a class of the map's own on a standard object, with a constructor that takes the row: public abstract class Missing : Moonwell.Objects.Items.ClawsOfAttack15 { protected Missing(Data.Items.Row row) { ... } }")]
        [InlineData("Name,Id:Sample.Sealed\nA,I001\n", @"data\items.csv:1:6: the class Sample.Sealed is sealed, and a class for each row cannot inherit it; make it abstract")]
        [InlineData("Name,Id:Sample.NoRow\nA,I001\n", @"data\items.csv:1:6: the class Sample.NoRow has no constructor that takes the row; add protected NoRow(Data.Items.Row row) { ... } to it, which sets what the row gives")]
        [InlineData("Name:unnamed,Id:Sample.ItemFromRow\nA,I001\n", @"data\items.csv:1:14: a class is made for each row, named by the row, and the rows have no names; put a column of names first, with no :unnamed")]
        public void a_class_made_from_rows_that_cannot_be_made_is_said_where_the_file_has_it(string text, string expected)
        {
            var more = """
                namespace Sample
                {
                    public sealed class Sealed : Moonwell.Objects.Items.ClawsOfAttack15 { public Sealed(Moonwell.Data.Items.Row row) { } }
                    public abstract class NoRow : Moonwell.Objects.Items.ClawsOfAttack15 { protected NoRow() { } }
                }
                """;
            var error = Assert.Throws<BuildException>(() => WriteWith(RowBase + "\n" + more, ("items.csv", text)));

            Assert.Equal(expected, error.Message);
        }

        private const string JsonItems = """
            {
              "$class": "Sample.ItemFromRow",
              "Ashbreaker": { "Id": "I001", "Gold": 450, "Damage": [75, 150, 225] },
              "Sun Shield": { "Id": "I0A2", "Gold": 300, "Aura": { "Range": 900.5 } }
            }
            """;

        [Fact]
        public void a_json_file_with_a_class_key_makes_the_same_row_classes_a_csv_does()
        {
            var written = WriteWith(RowBase, ("items.json", JsonItems));

            Assert.Contains("                public readonly string Name;\n", written);
            Assert.Contains("                public readonly int[] Damage;\n", written);
            Assert.Contains("                public readonly AuraItem Aura;\n", written);
            Assert.Contains("                public readonly int TypeId;\n", written);
            Assert.Contains("public static readonly Row Ashbreaker = new Row(\"Ashbreaker\", \"I001\", 450, new int[] { 75, 150, 225 }, null, " + ObjectLua.FourCC("I001") + ");", written);
            Assert.Contains("public static readonly Row SunShield = new Row(\"Sun Shield\", \"I0A2\", 300, new int[0], new Row.AuraItem(900.5f), " + ObjectLua.FourCC("I0A2") + ");", written);
            Assert.Contains("public static readonly Row[] All = new Row[] { Ashbreaker, SunShield };", written);
            Assert.Contains("public static Row ByTypeId(int typeId)", written);
            Assert.Contains("    [global::Moonwell.Objects.ObjectId(\"I0A2\")]\n    public sealed class SunShield : global::Sample.ItemFromRow\n", written);
            Assert.Contains("public SunShield() : base(global::Moonwell.Data.Items.SunShield)", written);
        }

        [Fact]
        public void a_json_file_and_a_csv_with_the_same_rows_write_the_same_row_class_members_and_object_classes()
        {
            var json = WriteWith(RowBase, ("items.json", """{ "$class": "Sample.ItemFromRow", "Ashbreaker": { "Id": "I001", "Gold": 450 }, "Sun Shield": { "Id": "I0A2", "Gold": 300 } }"""));
            var csv = WriteWith(RowBase, ("items.csv", "Name,Id:Sample.ItemFromRow,Gold\nAshbreaker,I001,450\nSun Shield,I0A2,300\n"));

            string Strip(string text) => string.Join("\n", text.Split('\n').Where(line => !line.TrimStart().StartsWith("///", StringComparison.Ordinal) && !line.StartsWith("//", StringComparison.Ordinal)));

            Assert.Equal(Strip(csv), Strip(json));
        }

        [Fact]
        public void a_json_file_without_the_class_key_is_data_as_before()
        {
            var written = Write(("items.json", """{ "Ashbreaker": { "Id": "I001", "Gold": 450 } }"""));

            Assert.Contains("public static class Ashbreaker", written);
            Assert.DoesNotContain("TypeId", written);
            Assert.DoesNotContain("DataTypes", written);
        }

        [Theory]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001" }, "B": { "Id": "I00" } }""", @"data\items.json:1:65: the id 'I00' of the row B is not four characters of letters and digits; an object id is four, such as I001")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001" }, "B": { "Id": "I001" } }""", @"data\items.json:1:65: the id I001 of the row B is also the id of the row A on line 1; each row needs an id of its own")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "H001" } }""", @"data\items.json:1:42: the id H001 of the row A is the id of the class Sample.Arthas in the map's code ([ObjectId(""H001"")]); give the row or the class another id")]
        [InlineData("""{ "$class": "Sample.Missing", "A": { "Id": "I001" } }""", @"data\items.json:1:3: the class Sample.Missing is not in the map's code; write it, a class of the map's own on a standard object, with a constructor that takes the row: public abstract class Missing : Moonwell.Objects.Items.ClawsOfAttack15 { protected Missing(Data.Items.Row row) { ... } }")]
        [InlineData("""{ "$class": "Sample.Sealed", "A": { "Id": "I001" } }""", @"data\items.json:1:3: the class Sample.Sealed is sealed, and a class for each row cannot inherit it; make it abstract")]
        [InlineData("""{ "$class": "Sample.NoRow", "A": { "Id": "I001" } }""", @"data\items.json:1:3: the class Sample.NoRow has no constructor that takes the row; add protected NoRow(Data.Items.Row row) { ... } to it, which sets what the row gives")]
        [InlineData("""{ "$class": 5, "A": { "Id": "I001" } }""", @"data\items.json:1:3: the key $class holds the class of the map's code each entry is made from, as ""$class"": ""ItemFromRow""; since 0.64.0 it makes the file a table of object classes, so a file that holds $class as plain data must name the key otherwise")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "": { "Id": "I001" } }""", @"data\items.json:1:35: an entry has no name; the key of each entry is its name")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Gold": 1 } }""", @"data\items.json:1:35: the entry A has no Id; an object id is four characters of letters and digits, such as ""Id"": ""I001""")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": 7 } }""", @"data\items.json:1:42: the Id of the entry A is not text; an object id is four characters of letters and digits, written in quotes, such as ""I001""")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": 7 }""", @"data\items.json:1:35: the entry A is not an object; write it as { ""Id"": ""I001"", ... }")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001" }, "A": { "Id": "I002" } }""", @"data\items.json:1:58: the entry A is written twice; each entry needs a name of its own")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "Big Bash": { "Id": "I001" }, "BigBash": { "Id": "I002" } }""", @"data\items.json:1:65: the entry's name BigBash is taken by an earlier entry")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001", "Gold": 1 }, "B": { "Id": "I002", "Gold": "x" } }""", @"data\items.json:1:90: Items.Gold holds a number in one place and text in another; the entries share one shape")]
        [InlineData("""{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001", "TypeId": 1 } }""", @"data\items.json:1:3: the rows have a TypeId of their own, which the key TypeId makes the name of; name the key otherwise")]
        public void a_json_class_that_cannot_be_made_is_said_where_the_file_has_it(string text, string expected)
        {
            var more = """
                namespace Sample
                {
                    public sealed class Sealed : Moonwell.Objects.Items.ClawsOfAttack15 { public Sealed(Moonwell.Data.Items.Row row) { } }
                    public abstract class NoRow : Moonwell.Objects.Items.ClawsOfAttack15 { protected NoRow() { } }
                }
                """;
            var error = Assert.Throws<BuildException>(() => WriteWith(RowBase + "\n" + more, ("items.json", text)));

            Assert.Equal(expected, error.Message);
        }

        [Fact]
        public void a_json_number_with_a_point_is_a_float_and_one_in_a_list_makes_the_whole_list_float()
        {
            var written = Write(("stats.json", """{ "Damage": [75.0, 150, 225], "Whole": [1, 2], "Big": 3e2, "Plain": 7 }"""));

            Assert.Contains("public static readonly float[] Damage = new float[] { 75f, 150f, 225f };", written);
            Assert.Contains("public static readonly int[] Whole = new int[] { 1, 2 };", written);
            Assert.Contains("public static readonly float Big = 300f;", written);
            Assert.Contains("public static readonly int Plain = 7;", written);
        }

        [Fact]
        public void one_entry_with_a_decimal_point_makes_the_field_float_for_every_entry()
        {
            var written = WriteWith(RowBase, ("items.json", """{ "$class": "Sample.ItemFromRow", "A": { "Id": "I001", "Rate": 1.5 }, "B": { "Id": "I002", "Rate": 2 } }"""));

            Assert.Contains("public readonly float Rate;", written);
            Assert.Contains("new Row(\"B\", \"I002\", 2f, ", written);
        }

        [Fact]
        public void a_map_files_numbers_are_typed_by_their_point_as_a_gives_are()
        {
            var text = """{ "A": 2.0, "B": 2, "C": [1, 2.5] }""";
            var written = Write(("stats.json", text));

            Assert.Contains("public static readonly float A = 2f;", written);
            Assert.Contains("public static readonly int B = 2;", written);
            Assert.Contains("public static readonly float[] C = new float[] { 1f, 2.5f };", written);
        }

        [Fact]
        public void an_entry_whose_id_differs_only_in_case_is_told_which_key_to_write()
        {
            var error = Assert.Throws<BuildException>(() => WriteWith(RowBase, ("items.json", """{ "$class": "Sample.ItemFromRow", "A": { "id": "I001" } }""")));

            Assert.Equal(@"data\items.json:1:42: the entry A has the key id, and the key of its id is Id, with a capital I", error.Message);
        }

        private string WriteWith(string code, params (string Name, string Text)[] files)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            File.WriteAllText(Path.Combine(project.Folder, "RowBase.cs"), code);
            Directory.CreateDirectory(project.DataFolder);
            foreach (var (name, text) in files)
            {
                File.WriteAllText(Path.Combine(project.DataFolder, name), text);
            }

            DataWriter.Write(project);
            return File.ReadAllText(Path.Combine(project.GeneratedFolder, DataWriter.FileName));
        }

        private string Write(params (string Name, string Text)[] files)
        {
            var project = MapProject.Find(folders.TemporaryCopyOfSample());
            Directory.CreateDirectory(project.DataFolder);
            foreach (var (name, text) in files)
            {
                File.WriteAllText(Path.Combine(project.DataFolder, name), text);
            }

            DataWriter.Write(project);
            return File.ReadAllText(Path.Combine(project.GeneratedFolder, DataWriter.FileName));
        }
    }
}
