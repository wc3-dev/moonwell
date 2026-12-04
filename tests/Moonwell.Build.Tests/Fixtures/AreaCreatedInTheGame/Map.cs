using Moonwell;

namespace AreaCreatedInTheGame
{
    /// <summary>A map with an area and a game component that hears OnUnitCreated, where units the game makes with a raw native appear inside the area, for the launch test (GameRunTests).</summary>
    public sealed class GameMap : Map
    {
        public GameMap()
        {
            Name = "Area created in the game";
            Author = "Moonwell";
            Description = "Played by the launch tests.";
            RecommendedPlayers = "1";
            Components.Add(new Floor());
            Components.Add(new Report());
        }
    }
}
