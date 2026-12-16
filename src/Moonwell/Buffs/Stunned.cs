namespace Moonwell
{
    /// <summary>The buff <c>Unit.Stun</c> puts on: it holds the unit still while it lasts, with the game's own hold, so the map's pause is left alone. One buff for all the unit's stuns, which last until the last ends.</summary>
    internal sealed class Stunned : Buff
    {
        /// <summary>A stun of a time; 0 lasts until its scope ends.</summary>
        internal Stunned(float seconds)
        {
            Duration = seconds;
            Strength = 1.0f;
            Stacking = Stacking.Strongest;
            IsCrowdControl = true;
            HudIcon = "ReplaceableTextures\\CommandButtons\\BTNStun.blp";
        }

        /// <summary>Holds the unit and shows the stars the first time.</summary>
        public override void OnApply()
        {
            if ((Unit.holdBits & Unit.StunBit) != 0)
            {
                return;
            }

            Unit.holdBits |= Unit.StunBit;
            Runtime.World.HoldUnit(Unit.Handle, true);
            Unit.AddEffect("Abilities\\Spells\\Human\\Thunderclap\\ThunderclapTarget.mdl", AttachPoint.Overhead, this);
        }

        /// <summary>Lets the unit go.</summary>
        protected override void OnRemoved()
        {
            Unit.holdBits &= ~Unit.StunBit;
            if (!Unit.IsGone)
            {
                Runtime.World.HoldUnit(Unit.Handle, false);
            }
        }
    }
}
