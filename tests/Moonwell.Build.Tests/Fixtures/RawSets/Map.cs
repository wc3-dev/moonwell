using Moonwell;

namespace Objects
{
    public sealed class ObjectsMap : Map
    {
        public ObjectsMap()
        {
            Name = "Raw sets map";
            Components.Add(new Report());
        }
    }
}
