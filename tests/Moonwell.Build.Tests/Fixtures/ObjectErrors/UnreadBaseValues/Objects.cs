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
            Default.Attack1WeaponType = WeaponType.Normal;
            Default.ShadowImageUnit = ShadowImage.Shadow;
            Default.OcclusionTypeHD = OcclusionType.Auto;
        }
    }

    // The Footman's run speed reads differently in Classic; its life and weapon type are the same everywhere.
    [ObjectId("h002")]
    public class Runner : Moonwell.Objects.Human.Units.Footman
    {
        public Runner()
        {
            Default.AnimationRunSpeed = Default.AnimationRunSpeed + 0f;
            Default.MaxLife = Default.MaxLife + 0;
            Default.Attack1WeaponType = Default.Attack1WeaponType;
        }
    }

    // The Ice Troll's attack 1 missile art is the plain axe in Classic and its own in the other modes under the base tables; the
    // balance sets' files give the plain axe alone, which is unseen in the game, so the build still writes it under a set.
    [ObjectId("h003")]
    public class Thrower : Moonwell.Objects.Creeps.Units.IceTroll
    {
        public Thrower()
        {
            Default.Attack1ProjectileArt = "Abilities\\Weapons\\Axe\\AxeMissile.mdl";
        }
    }
}
