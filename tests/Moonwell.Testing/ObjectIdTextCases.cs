namespace Moonwell.Testing
{
    /// <summary>Cases for the text of an object id, FourCC's reverse (since 0.60.0).</summary>
    public static class ObjectIdTextCases
    {
        /// <summary>IdText gives the four characters back, the first from the highest byte, for ids as World Editor writes them.</summary>
        public static void IdText(FakeWorld world)
        {
            Expect.Equal("hfoo", ObjectTypes.IdText(ObjectTypes.FourCC("hfoo")), "a unit type");
            Expect.Equal("h00X", ObjectTypes.IdText(ObjectTypes.FourCC("h00X")), "a map's own");
            Expect.Equal("AHtb", ObjectTypes.IdText(ObjectTypes.FourCC("AHtb")), "an ability");
            Expect.Equal("hfoo", ObjectTypes.IdText(1751543663), "the number a log shows");
            Expect.Equal(1751543663, ObjectTypes.FourCC(ObjectTypes.IdText(1751543663)), "and back");
        }
    }
}
