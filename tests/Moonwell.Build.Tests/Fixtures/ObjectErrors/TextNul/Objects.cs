using Moonwell;

namespace TextNul
{
    public sealed class TextNulMap : Map
    {
    }

    public sealed class Torch : Moonwell.Objects.Human.Units.Footman
    {
        public Torch()
        {
            Default.Description = "A torch\0bearer";
        }
    }
}
