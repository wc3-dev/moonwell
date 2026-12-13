using Moonwell;
using Moonwell.Objects;

namespace SetupHelperHeld
{
    public sealed class SetupHelperHeldMap : Map
    {
    }

    public static class Clan
    {
        public static void Cost(StandardUnit.Fields fields, int gold)
        {
            fields.GoldCost = gold;
        }
    }

    public class Guard : Moonwell.Objects.Human.Units.Footman
    {
        public static System.Action<StandardUnit.Fields, int>? Later;

        public Guard()
        {
            Clan.Cost(Default, 111);

            // Held as a delegate, the helper can be called at any time in the game.
            Later = Clan.Cost;
        }
    }
}
