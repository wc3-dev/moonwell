using Moonwell;

namespace PowerupInTheGame
{
    /// <summary>A map that gives a hero a Tome of Agility the way that crashed the game, for the launch test (GameRunTests).</summary>
    public sealed class GameMap : Map
    {
        public GameMap()
        {
            Name = "Powerup in the game";
            Author = "Moonwell";
            Description = "Played by the launch tests.";
            RecommendedPlayers = "1";
            Components.Add(new Report());
        }
    }
}
