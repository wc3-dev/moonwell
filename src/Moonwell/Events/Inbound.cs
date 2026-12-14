using System;
using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The events the world delivers to the runtime, and what the runtime does with each.</summary>
    internal static partial class Inbound
    {
        /// <summary>The damage Unit.Damage is dealing, whose event keeps the damage it makes; null outside the call.</summary>
        private static Dealing? dealing;
        /// <summary>
        /// Runs OnGameStart on the game's components, then on each existing player's, in slot order; then, while that added
        /// components to any of them, goes round again with the new ones only, in the same order, so a component added during the
        /// start is started once wherever it was added from.
        /// </summary>
        internal static void GameStarted()
        {
            var started = new HashSet<MapComponent>();
            var again = true;
            while (again)
            {
                again = StartComponents(Game.Instance, started);
                for (var slot = 0; slot < Player.MaxSlots; slot++)
                {
                    var existing = Player.Existing(slot);
                    if (existing != null && StartComponents(existing, started))
                    {
                        again = true;
                    }
                }
            }
        }

        /// <summary>A unit enters the map: it is taken in when its type is registered, when a component wants to hear of entries, or once the interactions package tracks units (KnownUnits.EveryUnit). A hero is also taken in while a component wants OnHeroLevelUp, so its level is known before its first level-up. A unit another reaction to its own entry took in first (an area's enter trigger, which the game may run before this one) runs the map's OnUnitCreated now, once, after that reaction; the game fires the entry once for a unit, so one taken in long after never does.</summary>
        private static void HandleEntered(unit handle)
        {
            var known = KnownUnits.Find(handle);
            if (known != null)
            {
                if (known.awaitsEntry)
                {
                    known.awaitsEntry = false;
                    KnownUnits.RunCreated(known);
                }

                return;
            }

            if (KnownUnits.EveryUnit || ObjectTypes.UnitMaker(Runtime.World.UnitTypeId(handle)) != null || Events.Wants(Hook.OnUnitCreated)
                || (Events.Wants(Hook.OnHeroLevelUp) && Runtime.World.IsHero(handle)))
            {
                KnownUnits.TakeIn(handle, null, true);
            }
        }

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

        /// <summary>
        /// Runs OnGameStart on the map components of an actor, in add order, those added during the dispatch too, as they come:
        /// every other dispatch leaves them to the next, as they did not exist when the event happened, but a component added
        /// at the start is part of it. Those already started (the set) are passed over, so each is started once however many
        /// rounds GameStarted makes. True when it started any.
        /// </summary>
        private static bool StartComponents(Actor actor, HashSet<MapComponent> started)
        {
            var any = false;
            actor.BeginDispatch();
            for (var i = 0; i < actor.SlotCount(); i++)
            {
                var component = actor.ComponentAt(i) as MapComponent;
                if (component == null || component.HasEnded || (component.Mask & Hook.OnGameStart) == 0)
                {
                    continue;
                }

                if (!started.Add(component))
                {
                    continue;
                }

                any = true;
                try
                {
                    component.OnGameStart();
                }
                catch (Exception error)
                {
                    Errors.Report(component, ".OnGameStart", error);
                }
            }

            actor.EndDispatch();
            return any;
        }
    }
}
