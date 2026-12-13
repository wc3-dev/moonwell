using Moonwell;

namespace SetOutsideCtor
{
    public sealed class SetOutsideCtorMap : Map
    {
    }

    public class Reset : Moonwell.Objects.Human.Units.Footman
    {
        public Reset()
        {
            // A local function inside a constructor counts as the constructor.
            void Rename() => Default.Name = "Reset";
            Rename();
        }

        public void Heal()
        {
            Default.GoldCost = 1000;
        }
    }
}
