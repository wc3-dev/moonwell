using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Starts a computer script for a player, from the game.</summary>
        public void StartMeleeAi(player player, string script)
        {
            Natives.StartMeleeAI(player, script);
        }

        /// <summary>Lets a unit go from its guard post, in the game.</summary>
        public void ReleaseGuard(unit unit)
        {
            Natives.RecycleGuardPosition(unit);
        }

        /// <summary>Makes a haunted gold mine, in the game.</summary>
        public unit? SpawnHauntedMine(player player, float x, float y, float facing)
        {
            return Natives.CreateBlightedGoldmine(player, x, y, facing);
        }

        /// <summary>Blights the ground around a place, in the game.</summary>
        public void Blight(player player, float x, float y, float radius)
        {
            Natives.SetBlight(player, x, y, radius, true);
        }

        /// <summary>Shows a player to some players, or stops, in the game.</summary>
        public void ExposePlayer(player player, List<player> to, bool exposed)
        {
            var force = Natives.CreateForce();
            for (var i = 0; i < to.Count; i++)
            {
                Natives.ForceAddPlayer(force, to[i]);
            }

            Natives.CripplePlayer(player, force, exposed);
            Natives.DestroyForce(force);
        }

        /// <summary>The game's text for a key.</summary>
        public string LocalizedText(string key)
        {
            return Natives.GetLocalizedString(key);
        }
    }
}