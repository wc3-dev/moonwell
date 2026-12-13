using Moonwell;
using Moonwell.Objects;

namespace SetupHelperThrough
{
    public sealed class SetupHelperThroughMap : Map
    {
    }

    public static class Clan
    {
        public static void Look(StandardUnit.Fields fields, int gold)
        {
            Cost(fields, gold);
        }

        private static void Cost(StandardUnit.Fields fields, int gold)
        {
            fields.GoldCost = gold;
        }
    }

    public class Guard : Moonwell.Objects.Human.Units.Footman
    {
        public Guard()
        {
            Clan.Look(Default, 111);
        }

        // A reaction reaches the set through the helper that calls the one that sets.
        public override void OnDeath(Moonwell.Unit? killerUnit)
        {
            Clan.Look(Default, 50);
        }
    }
}
