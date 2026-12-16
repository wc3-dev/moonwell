namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>The size of a unit's model, as a factor.</summary>
        float ScaleOf(unit unit);

        /// <summary>Sets the size of a unit's model on all three axes.</summary>
        void ScaleUnit(unit unit, float scale);

        /// <summary>Sets the size of a unit's model to the scale the game gives its type on this machine (UNIT_RF_SCALING_VALUE, which does not follow a set and differs by graphics mode), read and set in the one call so that the number, which differs by machine, never reaches Moonwell's code.</summary>
        void ResetScale(unit unit);

        /// <summary>Tints a unit's model; each value is 0-255.</summary>
        void TintUnit(unit unit, int red, int green, int blue, int alpha);

        /// <summary>Draws a unit's team-coloured parts in a player colour, the game's number for it.</summary>
        void SetUnitTeamColor(unit unit, int color);

        /// <summary>Plays an animation of a unit's model by name, or queues it after the one playing.</summary>
        void AnimateUnit(unit unit, string name, bool queued);

        /// <summary>Plays an animation of a unit's model by its index in the model.</summary>
        void AnimateUnitByIndex(unit unit, int index);

        /// <summary>Sets the speed of a unit's animations as a factor of the model's own.</summary>
        void SetUnitAnimationSpeed(unit unit, float speed);

        /// <summary>Adds an animation tag to a unit ("alternate"), or removes it.</summary>
        void TagUnitAnimation(unit unit, string tag, bool add);
    }
}
