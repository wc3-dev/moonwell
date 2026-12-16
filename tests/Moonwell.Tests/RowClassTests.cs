using Moonwell.Objects;

namespace Moonwell.Tests
{
    /// <summary>An item made from the type id of a data row (the class the build writes for each row of a CSV with a column of ids that names a class) is the row's class on .NET, as a map's code makes it.</summary>
    public class RowClassTests
    {
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>What the map's base class takes of a row; the build writes the row's own class, as <c>Data.Relics.Row</c> is.</summary>
        private sealed class Row
        {
            public Row(string name, int charges, int typeId)
            {
                Name = name;
                Charges = charges;
                TypeId = typeId;
            }

            public string Name { get; }

            public int Charges { get; }

            public int TypeId { get; }
        }

        private static readonly Row Tonic = new Row("Tonic", 4, ObjectTypes.FourCC("I0d1"));

        private abstract class ItemFromRow : Items.PotionOfHealing
        {
            protected ItemFromRow(Row row)
            {
                Default.Name = row.Name;
                Default.Charges = row.Charges;
            }
        }

        /// <summary>What the build writes for the row: the row's id on a class that passes the row to the base.</summary>
        [ObjectId("I0d1")]
        private sealed class TonicClass : ItemFromRow
        {
            public TonicClass()
                : base(Tonic)
            {
            }
        }

        /// <summary>The number a row holds is the id the game takes, and an item made with it has the charges the row gave its class.</summary>
        [Fact]
        public void AnItemMadeFromARowsTypeIdHasTheRowsValues()
        {
            Simulation.Start(new EmptyMap());

            var item = Item.Create(Tonic.TypeId, 0.0f, 0.0f, Game.Instance);

            Assert.Equal(4, item.Charges);
            Assert.Equal(ObjectTypes.IdOf<TonicClass>(), Tonic.TypeId);
        }
    }
}
