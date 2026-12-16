using System.Collections.Generic;

namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Starts the game's computer script of a melee race for a player: StartMeleeAI.</summary>
        void StartMeleeAi(player player, string script);

        /// <summary>Lets a unit go from the guard post the game gives a new unit, so the computer script may use it: RecycleGuardPosition.</summary>
        void ReleaseGuard(unit unit);

        /// <summary>Makes a player's haunted gold mine at a place: CreateBlightedGoldmine, which stands on a gold mine the game keeps under it.</summary>
        unit? SpawnHauntedMine(player player, float x, float y, float facing);

        /// <summary>Blights the ground around a place for a player: SetBlight, adding it.</summary>
        void Blight(player player, float x, float y, float radius);

        /// <summary>Shows a crippled player to the players, or stops: CripplePlayer, with a force made of them.</summary>
        void ExposePlayer(player player, List<player> to, bool exposed);

        /// <summary>The game's text for a key, in the game's own language: GetLocalizedString.</summary>
        string LocalizedText(string key);
    }
}