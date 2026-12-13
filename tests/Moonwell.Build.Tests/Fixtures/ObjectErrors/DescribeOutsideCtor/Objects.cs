using Moonwell;

namespace DescribeOutsideCtor
{
    public sealed class DescribeOutsideCtorMap : Map
    {
    }

    public class Bolt : Moonwell.Objects.Human.Abilities.StormBolt
    {
        public void Retell()
        {
            Default.Describe("Bolt", tip => "Hits.");
        }
    }
}
