using System;

namespace Moonwell
{
    /// <summary>The game events: a player leaving, the game saving and loading, and a chat line, Esc or a sharing message.</summary>
    internal static partial class Inbound
    {
        /// <summary>A player leaves the game: the game's components react, then the leaving player's.</summary>
        private static void HandleLeft(player p)
        {
            var leaving = Player.Of(p);
            if (leaving == null)
            {
                return;
            }

            MapLeft(Game.Instance, leaving);
            MapLeft(leaving, leaving);
            Sharing.Left(leaving);
        }

        /// <summary>The game is about to write a saved game: the terrain package takes its craters out of the game, as a save that holds them loads wrong (game facts, 11-11). No map code runs.</summary>
        internal static void GameSaving()
        {
            try
            {
                Events.TerrainSaveListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Terrain", error);
            }
        }

        /// <summary>A game saved with the game's own Save Game was loaded: Lua is as at the save, so the shared date is old, and the map's lightning and frames are gone (game facts, 11-06), and so are its painted tiles (11-11). Moonwell makes its lasting lightning again, the terrain package its craters and tiles, the frames package its frames, then the game components' OnGameLoaded runs.</summary>
        private static void HandleGameLoaded()
        {
            RealClock.Loaded();
            LastingLightning.Loaded();
            try
            {
                Events.TerrainLoadListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Terrain", error);
            }

            try
            {
                Events.LoadListener?.Invoke();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Frames", error);
            }

            var game = Game.Instance;
            var count = game.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = game.ComponentAt(i) as GameComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnGameLoaded) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnGameLoaded();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnGameLoaded", error);
                }
            }

            game.EndDispatch();
        }

        /// <summary>A person typed a chat line with a dash in it, anywhere.</summary>
        private static void HandleChatArrived(player p, string text)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                ChatCommand.Heard(from, text);
            }
        }

        /// <summary>A person pressed Esc.</summary>
        private static void HandleEscArrived(player p)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                Cinematic.Esc(from);
            }
        }

        /// <summary>A sharing message arrived from a player.</summary>
        private static void HandleSyncArrived(player p, string data)
        {
            var from = Player.Of(p);
            if (from != null)
            {
                Sharing.Arrived(from, data);
            }
        }

        /// <summary>Runs OnLeave on the map components of an actor, in add order.</summary>
        private static void MapLeft(Actor actor, Player leaving)
        {
            var count = actor.BeginDispatch();
            for (var i = 0; i < count; i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnLeave) == 0)
                {
                    continue;
                }

                try
                {
                    component.OnLeave(leaving);
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnLeave", error);
                }
            }

            actor.EndDispatch();
        }
    }
}
