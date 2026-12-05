using Moonwell;
using Moonwell.Objects;

namespace UnreadBaseValues
{
    public sealed class UnreadBaseValuesMap : Map
    {
    }

    // The Wisp leaves its attack 1 weapon type and its shadow empty, which the game reads as none; its occlusion type is Auto in
    // the base tables and has no column in custom_v1.
    [ObjectId("h001")]
    public class Gatherer : Moonwell.Objects.NightElf.Units.Wisp
    {
        public Gatherer()
        {
            Attack1WeaponType = WeaponType.Normal;
            ShadowImageUnit = ShadowImage.Shadow;
            OcclusionTypeHD = OcclusionType.Auto;
        }
    }

    // The Footman's run speed reads differently in Classic; its life and weapon type are the same everywhere.
    [ObjectId("h002")]
    public class Runner : Moonwell.Objects.Human.Units.Footman
    {
        public Runner()
        {
            AnimationRunSpeed = AnimationRunSpeed + 0f;
            MaxLife = MaxLife + 0;
            Attack1WeaponType = Attack1WeaponType;
        }
    }
}
