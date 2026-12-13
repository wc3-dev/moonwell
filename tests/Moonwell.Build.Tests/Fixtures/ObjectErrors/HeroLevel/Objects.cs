using Moonwell;

namespace HeroLevel
{
    public sealed class HeroLevelMap : Map
    {
    }

    public class Veteran : Moonwell.Objects.Human.Units.Paladin
    {
        public Veteran()
        {
            Default.Set("ulev", 3);
        }
    }
}
