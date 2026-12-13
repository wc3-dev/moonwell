using Moonwell;

namespace SetByIdOutsideCtor
{
    public sealed class SetByIdOutsideCtorMap : Map
    {
    }

    public class Grow : Moonwell.Objects.Human.Units.Footman
    {
        public void Retune()
        {
            Default.Set("uhpm", 5);
        }
    }
}
