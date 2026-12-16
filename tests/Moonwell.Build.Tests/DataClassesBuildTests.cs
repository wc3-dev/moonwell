using System.Text;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using War3Net.Build.Object;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The object classes a CSV file makes from its rows (a column of ids with a class after its colon) and a JSON file from its entries (the key $class), built through CSharp.lua.</summary>
    [Collection("Builds 2")]
    public sealed class DataClassesBuildTests : IDisposable
    {
        private readonly TestFolders folders;

        public DataClassesBuildTests(ITestOutputHelper output)
        {
            folders = new TestFolders(output);
        }

        public void Dispose()
        {
            folders.Dispose();
        }

        [Fact]
        public void an_item_and_a_destructable_are_made_from_their_rows_and_read_back_from_the_built_object_files()
        {
            var copy = folders.TemporaryCopyOfSample();
            Directory.CreateDirectory(Path.Combine(copy, "data"));
            File.WriteAllText(Path.Combine(copy, "data", "relics.csv"), "Name,Id:Sample.ItemFromRow,Gold\nAshbreaker,I0A1,450\nSun Shield,I0A2,300\n");
            File.WriteAllText(Path.Combine(copy, "data", "nodes.csv"), "Name,Id:NodeFromRow,Model\nIron Vein,B0A1,Doodads\\Vein.mdl\nOak,B0A2,Doodads\\Oak.mdl\n");
            File.WriteAllText(Path.Combine(copy, "data", "charms.json"), """
                {
                  "$class": "Sample.CharmFromEntry",
                  "Wolf Charm": { "Id": "I0B1", "Gold": 120, "Bonus": [5, 10, 15], "Glow": { "Range": 300.5 } },
                  "Owl Charm": { "Id": "I0B2", "Gold": 80, "Bonus": [2] }
                }
                """);
            File.WriteAllText(Path.Combine(copy, "Rows.cs"), """
                using Moonwell.Objects;

                namespace Sample
                {
                    public abstract class ItemFromRow : Moonwell.Objects.Items.ClawsOfAttack15
                    {
                        protected ItemFromRow(Moonwell.Data.Relics.Row row)
                        {
                            Default.Name = row.Name;
                            Default.GoldCost = row.Gold;
                        }
                    }

                    public abstract class CharmFromEntry : Moonwell.Objects.Items.ClawsOfAttack15
                    {
                        protected CharmFromEntry(Moonwell.Data.Charms.Row row)
                        {
                            Default.Name = row.Name;
                            Default.GoldCost = row.Gold + row.Bonus[0] + (row.Glow == null ? 0 : (int)row.Glow.Range);
                        }
                    }

                    public static class Shop
                    {
                        /// <summary>What the map writes instead of a switch over its rows.</summary>
                        public static int IdOfAshbreaker() => Moonwell.Data.Relics.Ashbreaker.TypeId;
                    }
                }

                public abstract class NodeFromRow : Moonwell.Objects.Destructables.LongStoneBridge
                {
                    protected NodeFromRow(Moonwell.Data.Nodes.Row row)
                    {
                        Default.Name = row.Name;
                        Default.Model = row.Model;
                    }
                }
                """);

            var log = new StringWriter();
            try
            {
                MapBuild.Run(copy, new BuildOptions(), log);
            }
            catch (BuildException failure)
            {
                throw new InvalidOperationException(failure.Message + log, failure);
            }

            Assert.DoesNotContain("nothing uses it", log.ToString());
            var staged = Path.Combine(copy, "build", "Sample");

            var items = Open(staged, "war3map.w3t", reader => reader.ReadItemObjectData().NewItems);
            var skinItems = Open(staged, "war3mapSkin.w3t", reader => reader.ReadItemObjectData().NewItems);
            foreach (var (id, name, gold) in new[] { ("I0A1", "Ashbreaker", 450), ("I0A2", "Sun Shield", 300) })
            {
                Assert.Equal(gold, Assert.Single(Assert.Single(items, one => one.NewId == Rawcodes.IdOf(id)).Modifications, one => one.Id == Rawcodes.IdOf("igol")).Value);
                Assert.Equal(name, Assert.Single(Assert.Single(skinItems, one => one.NewId == Rawcodes.IdOf(id)).Modifications, one => one.Id == Rawcodes.IdOf("unam")).Value);
            }

            // A JSON file makes the same classes: the entry's name, its list and its nested object are read by the constructor.
            foreach (var (id, name, gold) in new[] { ("I0B1", "Wolf Charm", 120 + 5 + 300), ("I0B2", "Owl Charm", 80 + 2) })
            {
                Assert.Equal(gold, Assert.Single(Assert.Single(items, one => one.NewId == Rawcodes.IdOf(id)).Modifications, one => one.Id == Rawcodes.IdOf("igol")).Value);
                Assert.Equal(name, Assert.Single(Assert.Single(skinItems, one => one.NewId == Rawcodes.IdOf(id)).Modifications, one => one.Id == Rawcodes.IdOf("unam")).Value);
            }

            var script = File.ReadAllText(Path.Combine(staged, "war3map.lua"));
            Assert.Contains("I0B1", script);
            Assert.Contains("Wolf Charm", script);

            var skinNodes = Open(staged, "war3mapSkin.w3b", reader => reader.ReadDestructableObjectData().NewDestructables);
            foreach (var (id, name, model) in new[] { ("B0A1", "Iron Vein", "Doodads\\Vein.mdl"), ("B0A2", "Oak", "Doodads\\Oak.mdl") })
            {
                var node = Assert.Single(skinNodes, one => one.NewId == Rawcodes.IdOf(id));
                Assert.Equal(name, Assert.Single(node.Modifications, one => one.Id == Rawcodes.IdOf("bnam")).Value);
                Assert.Equal(model, Assert.Single(node.Modifications, one => one.Id == Rawcodes.IdOf("bfil")).Value);
            }

            var data = File.ReadAllText(Path.Combine(copy, "build", "generated", "Data.g.cs"));
            Assert.Contains("public readonly int TypeId;", data);
            Assert.Contains("public static readonly Row OwlCharm = new Row(\"Owl Charm\", \"I0B2\", 80, new int[] { 2 }, null, ", data);
        }

        private static T Open<T>(string staged, string file, Func<BinaryReader, T> read)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(staged, file)), Encoding.UTF8);
            return read(reader);
        }
    }
}
