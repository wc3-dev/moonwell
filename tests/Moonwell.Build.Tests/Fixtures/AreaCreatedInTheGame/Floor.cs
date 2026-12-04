using Moonwell;

namespace AreaCreatedInTheGame
{
    /// <summary>A square around the map's centre that takes in each unit that comes inside it, by its own enter trigger.</summary>
    public sealed class Floor : Area
    {
        public Floor()
        {
            Shape = AreaShape.Rect(Bounds.FromCorners(new Vector2(-512f, -512f), new Vector2(512f, 512f)));
        }

        public override void OnUnitEntered(Unit enteringUnit)
        {
            Report.Entered(enteringUnit);
        }
    }
}
