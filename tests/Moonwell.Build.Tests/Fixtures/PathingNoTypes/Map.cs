using Moonwell;

namespace PathingNoTypesFixture
{
    /// <summary>A map that uses the pathing package and the terrain, asking a path and a stand by size and no unit type's size or movement, which leaves the unit types' table out of the game's start and still gives the simulation its rows.</summary>
    public sealed class PathingNoTypesMap : Map
    {
        public PathingNoTypesMap()
        {
            Name = "PathingNoTypes";
            Components.Add(new Walker());
        }
    }

    public sealed class Walker : GameComponent
    {
        public override void OnGameStart()
        {
            var route = Paths.FindPath(31f, 0f, 0f, 256f, 0f);
            if (route.Reaches && Paths.CanStand(31f, 256f, 0f))
            {
                Player.One.Print("Reaches " + route.Length);
            }
        }
    }
}
