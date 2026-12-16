using System.Text;
using Moonwell.MapFiles;
using War3Net.Build.Extensions;
using War3Net.Build.Object;
using Xunit;

namespace Moonwell.Build.Tests
{
    /// <summary>The object classes a CSV file makes from its rows (a column of ids with a class after its colon), built through CSharp.lua.</summary>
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

            var skinNodes = Open(staged, "war3mapSkin.w3b", reader => reader.ReadDestructableObjectData().NewDestructables);
            foreach (var (id, name, model) in new[] { ("B0A1", "Iron Vein", "Doodads\\Vein.mdl"), ("B0A2", "Oak", "Doodads\\Oak.mdl") })
            {
                var node = Assert.Single(skinNodes, one => one.NewId == Rawcodes.IdOf(id));
                Assert.Equal(name, Assert.Single(node.Modifications, one => one.Id == Rawcodes.IdOf("bnam")).Value);
                Assert.Equal(model, Assert.Single(node.Modifications, one => one.Id == Rawcodes.IdOf("bfil")).Value);
            }

            var data = File.ReadAllText(Path.Combine(copy, "build", "generated", "Data.g.cs"));
            Assert.Contains("public readonly int TypeId;", data);
        }

        private static T Open<T>(string staged, string file, Func<BinaryReader, T> read)
        {
            using var reader = new BinaryReader(File.OpenRead(Path.Combine(staged, file)), Encoding.UTF8);
            return read(reader);
        }
    }
}
