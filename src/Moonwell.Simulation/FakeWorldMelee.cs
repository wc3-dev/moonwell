using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's melee calls, as IWorldMelee declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>
        /// What the melee start and victory asked of the game, one line each, in order (since 0.63.0): "ai 1 human.ai" (slot and
        /// script), "release" and the unit type of a unit let go from its guard post, "blight 1 128 -64 768" (slot, place and
        /// radius, whole numbers), "expose 1 to 2,3 on" or "off" (a crippled slot shown to the slots, or not).
        /// </summary>
        public List<string> MeleeLog { get; } = new List<string>();

        void IWorld.StartMeleeAi(player player, string script)
        {
            MeleeLog.Add("ai " + SlotOf(player) + " " + script);
        }

        void IWorld.ReleaseGuard(unit unit)
        {
            MeleeLog.Add("release " + Names.IdText(UnitTypeId(unit)));
        }

        unit? IWorld.SpawnHauntedMine(player player, float x, float y, float facing)
        {
            return ((IWorld)this).SpawnUnit(player, ObjectTypes.FourCC("ugol"), x, y, facing);
        }

        void IWorld.Blight(player player, float x, float y, float radius)
        {
            MeleeLog.Add("blight " + SlotOf(player) + " " + (int)System.Math.Round(x) + " " + (int)System.Math.Round(y) + " " + (int)System.Math.Round(radius));
        }

        void IWorld.ExposePlayer(player player, List<player> to, bool exposed)
        {
            var slots = "";
            for (var i = 0; i < to.Count; i++)
            {
                slots += (i > 0 ? "," : "") + SlotOf(to[i]);
            }

            MeleeLog.Add("expose " + SlotOf(player) + " to " + slots + (exposed ? " on" : " off"));
        }

        string IWorld.LocalizedText(string key)
        {
            return key;
        }
    }
}