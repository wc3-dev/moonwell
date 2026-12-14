using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>
    /// The generated code of each kind of saved member is the one the simulation's reflection codec follows, and that Moonwell.Tests'
    /// SaveSimulationTests holds to the same bytes through the hand-written form of SaveCases: this holds that form to the text the build writes.
    /// </summary>
    public sealed class SaveCodecFormTests
    {
        private static SavedType Of(string stored, bool list = false, bool array = false, string? name = null)
        {
            return new SavedType(stored, list, array, name);
        }

        /// <summary>Each kind of member is written and read with the call SaveCases' hand-written registration makes.</summary>
        [Fact]
        public void EachKindHasItsCall()
        {
            var members = new List<SavedMember>
            {
                new SavedMember("Gold", 1, Of("int")),
                new SavedMember("Name", 2, Of("string")),
                new SavedMember("Items", 3, Of("int", true)),
                new SavedMember("Speed", 4, Of("float")),
                new SavedMember("Alive", 5, Of("bool")),
                new SavedMember("Claimed", 6, Of("time")),
                new SavedMember("Hero", 7, Of("part", name: "Moonwell.Testing.CasePart")),
                new SavedMember("Tags", 8, Of("string", true, true)),
                new SavedMember("Party", 9, Of("part", true, name: "Moonwell.Testing.CasePart")),
                new SavedMember("Kind", 10, Of("int", name: "Moonwell.Testing.CaseKind")),
                new SavedMember("Floats", 11, Of("float", true)),
                new SavedMember("Flags", 12, Of("bool", true)),
                new SavedMember("Times", 13, Of("time", true)),
                new SavedMember("Kinds", 19, Of("int", true, name: "Moonwell.Testing.CaseKind")),
            };
            var code = SaveCodecWriter.Code(new List<SaveClass>
            {
                new SaveClass("Moonwell.Testing.CaseSave", false, string.Empty, members),
                new SaveClass("Moonwell.Testing.CasePart", true, string.Empty, new List<SavedMember> { new SavedMember("Level", 1, Of("int")) }),
            });

            foreach (var line in new[]
            {
                "writer.Int(1, save.Gold);",
                "writer.String(2, save.Name);",
                "writer.IntList(3, save.Items);",
                "writer.Float(4, save.Speed);",
                "writer.Bool(5, save.Alive);",
                "writer.Time(6, save.Claimed);",
                "writer.Part(7, save.Hero, Write1);",
                "writer.StringList(8, save.Tags);",
                "writer.PartList(9, save.Party, Write1);",
                "writer.Int(10, (int)save.Kind);",
                "writer.FloatList(11, save.Floats);",
                "writer.BoolList(12, save.Flags);",
                "writer.TimeList(13, save.Times);",
                "foreach (var one in save.Kinds) { ints.Add((int)one); } writer.IntList(19, ints);",
                "save.Gold = reader.Int(save.Gold);",
                "save.Name = reader.String(save.Name);",
                "{ var read = reader.IntList(); if (read != null) { save.Items = read; } }",
                "save.Claimed = reader.Time(save.Claimed);",
                "save.Hero = reader.Part(save.Hero, () => new global::Moonwell.Testing.CasePart(), Read1);",
                "{ var read = reader.StringList(); if (read != null) { save.Tags = read.ToArray(); } }",
                "{ var read = reader.PartList(() => new global::Moonwell.Testing.CasePart(), Read1); if (read != null) { save.Party = read; } }",
                "save.Kind = (global::Moonwell.Testing.CaseKind)reader.Int((int)save.Kind);",
                "{ var read = reader.TimeList(); if (read != null) { save.Times = read; } }",
            })
            {
                Assert.Contains(line, code);
            }

            Assert.Contains("global::Moonwell.SaveGame.Register<global::Moonwell.Testing.CaseSave>(\"\", () => new global::Moonwell.Testing.CaseSave(), Write0, Read0);", code);
        }
    }
}
