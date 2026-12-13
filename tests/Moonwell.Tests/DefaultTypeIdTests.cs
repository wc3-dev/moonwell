using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The type id of a default object is its type's, for a plain type and a declared class, on the simulation as the map's Lua gives it (ObjectLuaTests).</summary>
    public class DefaultTypeIdTests
    {
        private sealed class EmptyMap : Map
        {
        }

        [ObjectId("h0t1")]
        private sealed class TypeIdFoot : Human.Units.Footman
        {
            public TypeIdFoot() { Default.Level = 4; }
        }

        [ObjectId("H0t1")]
        private sealed class TypeIdHero : Human.Units.Paladin
        {
            public TypeIdHero() { Default.Set("ulev", 3); }
        }

        [ObjectId("I0t1")]
        private sealed class TypeIdPotion : Items.PotionOfHealing
        {
            public TypeIdPotion() { Default.Charges = 2; }
        }

        [Fact]
        public void a_default_has_the_id_of_its_type_for_a_plain_type_and_a_declared_class()
        {
            Simulation.Start(new EmptyMap());

            Expect.Equal(ObjectTypes.FourCC("hfoo"), Unit.DefaultOf<Human.Units.Footman>().TypeId, "a plain footman");
            Expect.Equal(ObjectTypes.FourCC("hfoo"), StandardUnit.DefaultOf<Human.Units.Footman>().TypeId, "a plain footman, every field");
            Expect.Equal(ObjectTypes.FourCC("Hpal"), Hero.DefaultOf<Human.Units.Paladin>().TypeId, "a plain hero");
            Expect.Equal(ObjectTypes.FourCC("Hpal"), StandardHero.DefaultOf<Human.Units.Paladin>().TypeId, "a plain hero, every field");
            Expect.Equal(ObjectTypes.FourCC("phea"), Item.DefaultOf<Items.PotionOfHealing>().TypeId, "a plain potion");
            Expect.Equal(ObjectTypes.FourCC("phea"), StandardItem.DefaultOf<Items.PotionOfHealing>().TypeId, "a plain potion, every field");
            Expect.Equal(ObjectTypes.FourCC("h0t1"), Unit.DefaultOf<TypeIdFoot>().TypeId, "a declared unit");
            Expect.Equal(ObjectTypes.FourCC("h0t1"), new TypeIdFoot().Default.TypeId, "a declared unit's own default");
            Expect.Equal(ObjectTypes.FourCC("H0t1"), Hero.DefaultOf<TypeIdHero>().TypeId, "a declared hero");
            Expect.Equal(ObjectTypes.FourCC("H0t1"), StandardHero.DefaultOf<TypeIdHero>().TypeId, "a declared hero, every field");
            Expect.Equal(ObjectTypes.FourCC("I0t1"), Item.DefaultOf<TypeIdPotion>().TypeId, "a declared item");
            Expect.Equal(ObjectTypes.FourCC("I0t1"), StandardItem.DefaultOf<TypeIdPotion>().TypeId, "a declared item, every field");
        }

        [Fact]
        public void a_heros_default_level_is_one_and_a_units_is_declared()
        {
            Simulation.Start(new EmptyMap());

            Expect.Equal(1, Hero.DefaultOf<TypeIdHero>().Level, "a declared hero with ulev set");
            Expect.Equal(1, new TypeIdHero().Default.Level, "its own default");
            Expect.Equal(1, Hero.DefaultOf<Human.Units.Paladin>().Level, "a plain hero");
            Expect.Equal(4, Unit.DefaultOf<TypeIdFoot>().Level, "a declared unit");
            Expect.Equal(2, Unit.DefaultOf<Human.Units.Footman>().Level, "a plain unit");
        }
    }
}
