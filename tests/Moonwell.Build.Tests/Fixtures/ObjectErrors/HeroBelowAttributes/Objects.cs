using Moonwell;

namespace HeroBelowAttributes
{
    public sealed class HeroBelowAttributesMap : Map
    {
    }

    public class Champion : Moonwell.Objects.Human.Units.Paladin
    {
        public Champion()
        {
            Default.MaxLife = 400;
            Default.Strength = 30;
        }
    }
}
