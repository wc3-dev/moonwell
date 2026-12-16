namespace Moonwell
{
    /// <summary>The buff <c>Unit.Root</c> puts on: it keeps the unit from walking, by a prop window of 0. One buff for all the unit's roots, which last until the last ends.</summary>
    internal sealed class Rooted : Buff
    {
        /// <summary>The prop window the unit had, which it gets back.</summary>
        private float window;

        /// <summary>A root of a time; 0 lasts until its scope ends.</summary>
        internal Rooted(float seconds)
        {
            Duration = seconds;
            Strength = 1.0f;
            Stacking = Stacking.Strongest;
            IsCrowdControl = true;
            HudIcon = "ReplaceableTextures\\CommandButtons\\BTNEnsnare.blp";
        }

        /// <summary>Takes the unit's prop window and sets 0 the first time, and shows the net.</summary>
        public override void OnApply()
        {
            if ((Unit.holdBits & Unit.RootBit) != 0)
            {
                return;
            }

            Unit.holdBits |= Unit.RootBit;
            window = Runtime.World.PropWindowOf(Unit.Handle);
            Runtime.World.SetPropWindow(Unit.Handle, 0.0f);
            Unit.AddEffect("Abilities\\Spells\\Orc\\Ensnare\\ensnareTarget.mdl", AttachPoint.Origin, this);
        }

        /// <summary>Lets the unit go: it walks on with the order it has.</summary>
        protected override void OnRemoved()
        {
            Unit.holdBits &= ~Unit.RootBit;
            if (!Unit.IsGone)
            {
                Runtime.World.SetPropWindow(Unit.Handle, window);
            }
        }
    }
}
