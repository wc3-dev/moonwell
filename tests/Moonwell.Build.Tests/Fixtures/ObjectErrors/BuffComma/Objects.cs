using Moonwell;

namespace BuffComma
{
    public sealed class BuffCommaMap : Map
    {
    }

    public sealed class Chill : Moonwell.Objects.NightElf.Buffs.Immolation
    {
        public Chill()
        {
            Default.TooltipExtended = "Slowed, and cold.";
        }
    }
}
