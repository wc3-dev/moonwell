using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The kit's theme can be set where the map's class is declared, while the build reads it and there is no game.</summary>
    public class KitThemeDeclaredTests
    {
        /// <summary>The setter takes no game; the theme then holds for every game after, as one set at the start of a map does.</summary>
        [Fact]
        public void KitThemeIsSetWithNoGame()
        {
            FakeWorld.Install();
            var game = Game.Instance;
            try
            {
                Game.Instance = null!;
                Assert.Throws<NoGameException>(() => Game.Instance);
                Kit.Theme = Theme.Orc;
            }
            finally
            {
                Game.Instance = game;
            }

            Assert.Same(Theme.Orc, Kit.Theme);
            FakeWorld.Install();
            Assert.Same(Theme.Orc, Kit.Theme);
            Kit.Theme = Theme.PlayersRace;
        }
    }
}
