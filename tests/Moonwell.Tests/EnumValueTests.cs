using System;
using System.Linq;

namespace Moonwell.Tests;

/// <summary>
/// The enums that are cast from the game's numbers, or held in a save, keep each member's value: a member inserted in the
/// middle would shift every later one and every save. A change here is a break (docs/breaking.md), never an edit of this list.
/// </summary>
public class EnumValueTests
{
    public static TheoryData<Type, string> Enums() => new()
    {
        { typeof(Controller), "User=0 Computer=1 Rescuable=2 Neutral=3 Creep=4 None=5" },
        { typeof(PlayerColor), "Red=0 Blue=1 Cyan=2 Purple=3 Yellow=4 Orange=5 Green=6 Pink=7 LightGray=8 LightBlue=9 Aqua=10 Brown=11 Maroon=12 Navy=13 Turquoise=14 Violet=15 Wheat=16 Peach=17 Mint=18 Lavender=19 Coal=20 Snow=21 Emerald=22 Peanut=23" },
        { typeof(Race), "Human=0 Orc=1 Undead=2 NightElf=3 Demon=4 Other=5" },
        { typeof(SlotState), "Empty=0 Playing=1 Left=2" },
        { typeof(UnitKind), "Structure=0 Worker=1 TownHall=2 Summoned=3 Mechanical=4 Undead=5 Ancient=6 Giant=7 Tauren=8 Suicidal=9 Ranged=10 Melee=11 AttacksGround=12 AttacksAir=13" },
        { typeof(Stacking), "Refresh=0 Separate=1 PerSource=2 Strongest=3" },
        { typeof(Keeping), "Percent=0 Amount=1 Gain=2" },
        { typeof(DataSet), "Default=0 Custom=1 Melee=2" },
        { typeof(ItemPlace), "Ground=0 Inventory=1 Bag=2 Equipped=3" },
        { typeof(ReplaceState), "Relative=0 Absolute=1 Defaults=2 Maximum=3" },
        { typeof(AIDifficulty), "Easy=0 Normal=1 Insane=2" },
        { typeof(SoundEnvironment), "Default=0 Dungeon=1 Lake=2 Psychotic=3" },
        { typeof(PingStyle), "Simple=0 Flashy=1 Attack=2" },
        { typeof(OrderKind), "None=0 Place=1 Target=2" },
    };

    [Theory]
    [MemberData(nameof(Enums))]
    public void Every_member_keeps_its_value(Type type, string expected)
    {
        var actual = string.Join(" ", Enum.GetNames(type).Select(name => name + "=" + Convert.ToInt32(Enum.Parse(type, name), System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(expected, actual);
    }
}
