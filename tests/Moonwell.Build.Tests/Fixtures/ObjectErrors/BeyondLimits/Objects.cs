using Moonwell;
using Moonwell.Objects;

namespace BeyondLimits
{
    public sealed class BeyondLimitsMap : Map
    {
    }

    [BeyondLimits(nameof(Fields.MaxLife))]
    public class Giant : Moonwell.Objects.Human.Units.Footman
    {
        public Giant()
        {
            Default.MaxLife = 600000;
        }
    }
}
