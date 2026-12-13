using Moonwell;
using Moonwell.Objects;

namespace BeyondLimitsNegative
{
    public sealed class BeyondLimitsNegativeMap : Map
    {
    }

    [BeyondLimits(nameof(Fields.CollisionSize))]
    public class Hollow : Moonwell.Objects.Human.Units.Footman
    {
        public Hollow()
        {
            Default.CollisionSize = -5f;
        }
    }
}
