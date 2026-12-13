using Moonwell;

namespace SetEveryLevelOutsideCtor
{
    public sealed class SetEveryLevelOutsideCtorMap : Map
    {
    }

    public class Summon : Moonwell.Objects.Human.Abilities.SummonWaterElemental
    {
        public void Learn()
        {
            Default.SummonedUnitType.Set<Moonwell.Objects.Human.Units.Footman>();
        }
    }
}
