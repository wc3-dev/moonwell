using Moonwell;

namespace RawUnknownId
{
    public sealed class RawUnknownIdMap : Map
    {
    }

    public class Nobody : Moonwell.Objects.Human.Units.Footman
    {
        public Nobody()
        {
            Default.Set("zzzz", 1);
        }
    }
}
