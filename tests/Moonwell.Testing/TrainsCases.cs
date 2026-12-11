using System;

namespace Moonwell.Testing
{
    /// <summary>Cases for ObjectTypes.TrainsOf and the registration the build writes for it.</summary>
    public static class TrainsCases
    {
        private static int F(string id) => ObjectTypes.FourCC(id);

        /// <summary>
        /// TrainsOf gives the types a type's registration lists, in order, and none for a type with no registration; a map the
        /// build wrote no table for (nothing registered) fails loudly, and a later registration of a type replaces its list.
        /// </summary>
        public static void TrainsOfTypes(FakeWorld world)
        {
            Expect.Throws<InvalidOperationException>(() => ObjectTypes.TrainsOf(F("hbar")), "no table, no answer");

            ObjectTypes.RegisterTrains(F("hbar"), "hfoo,hrif,hkni,hmpr");
            ObjectTypes.RegisterTrains(F("halt"), "Hamg,Hmkg");

            var barracks = ObjectTypes.TrainsOf(F("hbar"));
            Expect.Equal(4, barracks.Count, "the barracks' four units");
            Expect.Equal(F("hfoo"), barracks[0], "the first, in the list's order");
            Expect.Equal(F("hmpr"), barracks[3], "the last");
            Expect.Equal(F("Hamg"), ObjectTypes.TrainsOf(F("halt"))[0], "an altar's hero");
            Expect.Equal(0, ObjectTypes.TrainsOf(F("hfoo")).Count, "a type that trains nothing");

            ObjectTypes.RegisterTrains(F("hbar"), "hfoo");
            Expect.Equal(1, ObjectTypes.TrainsOf(F("hbar")).Count, "a registration replaces the list");
        }
    }
}
