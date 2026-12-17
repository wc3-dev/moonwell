namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>The scaling value of a unit, from the game.</summary>
        public float ScaleOf(unit unit)
        {
            return Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_SCALING_VALUE);
        }

        /// <summary>Gives a unit the scale the game reads for its type on this machine (BlzGetUnitRealField of UNIT_RF_SCALING_VALUE, which SetUnitScale does not move) with SetUnitScale; the number goes from the one native to the other.</summary>
        [InStep("gives the unit the size this machine's graphics mode reads for its type, which only changes how big the model is drawn: Unit.Scale reads the data's number outside Local.For, and nothing the game runs reads the scale back")]
        public void ResetScale(unit unit)
        {
            var own = Natives.BlzGetUnitRealField(unit, Natives.UNIT_RF_SCALING_VALUE);
            Natives.SetUnitScale(unit, own, own, own);
        }

        /// <summary>Sets the scale of a unit on all three axes: SetUnitScale.</summary>
        public void ScaleUnit(unit unit, float scale)
        {
            Natives.SetUnitScale(unit, scale, scale, scale);
        }

        /// <summary>Tints a unit: SetUnitVertexColor.</summary>
        public void TintUnit(unit unit, int red, int green, int blue, int alpha)
        {
            Natives.SetUnitVertexColor(unit, red, green, blue, alpha);
        }

        /// <summary>Draws a unit's team-coloured parts in a player colour: SetUnitColor.</summary>
        public void SetUnitTeamColor(unit unit, int color)
        {
            Natives.SetUnitColor(unit, Natives.ConvertPlayerColor(color));
        }

        /// <summary>Plays an animation of a unit by name (SetUnitAnimation), or queues it (QueueUnitAnimation).</summary>
        public void AnimateUnit(unit unit, string name, bool queued)
        {
            if (queued)
            {
                Natives.QueueUnitAnimation(unit, name);
            }
            else
            {
                Natives.SetUnitAnimation(unit, name);
            }
        }

        /// <summary>Plays an animation of a unit by index: SetUnitAnimationByIndex.</summary>
        public void AnimateUnitByIndex(unit unit, int index)
        {
            Natives.SetUnitAnimationByIndex(unit, index);
        }

        /// <summary>Sets the speed of a unit's animations: SetUnitTimeScale.</summary>
        public void SetUnitAnimationSpeed(unit unit, float speed)
        {
            Natives.SetUnitTimeScale(unit, speed);
        }

        /// <summary>Adds or removes an animation tag: AddUnitAnimationProperties.</summary>
        public void TagUnitAnimation(unit unit, string tag, bool add)
        {
            Natives.AddUnitAnimationProperties(unit, tag, add);
        }
    }
}
