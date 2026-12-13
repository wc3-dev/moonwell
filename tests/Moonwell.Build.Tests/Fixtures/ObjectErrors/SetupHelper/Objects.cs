using Moonwell;
using Moonwell.Objects;

namespace SetupHelper
{
    public sealed class SetupHelperMap : Map
    {
    }

    // Setup that classes with different bases share: methods that set declared fields, which only constructors call.
    public static class Clan
    {
        public static void Look(StandardUnit.Fields fields, string name, int gold)
        {
            fields.Name = "Clan " + name;
            Cost(fields, gold);
            fields.Abilities.Add<Moonwell.Objects.Human.Abilities.Defend>();
        }

        // One helper calls another.
        private static void Cost(StandardUnit.Fields fields, int gold)
        {
            fields.GoldCost = gold;
        }
    }

    public class Guard : Moonwell.Objects.Human.Units.Footman
    {
        public Guard()
        {
            Clan.Look(Default, "Guard", 111);
        }
    }

    public class Gunner : Moonwell.Objects.Human.Units.Rifleman
    {
        public Gunner()
        {
            // A local function inside a constructor counts as the constructor, for a call as for a set.
            void Look() => Clan.Look(Default, "Gunner", 222);
            Look();
        }
    }
}
