namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>
        /// Puts a unit of another type in this unit's place, as Blizzard.j's ReplaceUnitBJ does, but for when a hero's life and
        /// mana are set: a new unit of the type is made for the same owner, at the same place and facing, in the scope, after this unit
        /// is hidden so the game does not push the new one aside (it stood at 368,528 instead of 300,600 when this one was still shown,
        /// seen 12-11); a mine's gold goes across; when both are heroes the experience goes across (no effect) and the items are dropped by this
        /// hero and picked up by the new one in slot order; then its life and mana are set by <paramref name="state"/>, after the level-up and the
        /// items have changed the new hero's most (ReplaceUnitBJ sets them first, so a hero's share drifts, 0.55 for 0.50 at level 2, and an
        /// absolute life is held to the level 1 most, seen 12-13); and this unit is removed. Returns the new unit, which is also the one
        /// <c>OnUnitCreated</c> runs for; null when this unit is already gone. When the new unit cannot be made, the exception of
        /// <c>Create</c> reaches the caller and this unit is left as it was, shown or hidden. Nothing else is kept: the game's own answer for a
        /// non-hero replaced by a hero was its life percentage only, with abilities, items, damage, armor and move speed those of
        /// the new type (seen 12-06). The blighted gold mine's special case of ReplaceUnitBJ ('ugol') is not made, and a hidden
        /// unit is removed as any other (the BJ kills it first): neither is checked in the game.
        /// </summary>
        public Unit? Replace(int typeId, Scope scope, ReplaceState state = ReplaceState.Relative)
        {
            if (IsGone)
            {
                return null;
            }

            var life = Life;
            var mostLife = MaxLife;
            var mana = Mana;
            var mostMana = MaxMana;
            var x = X;
            var y = Y;
            var facing = Facing;
            var owner = Owner;
            var wasHidden = IsHidden;
            if (InGame())
            {
                // As ReplaceUnitBJ: hidden first, so the new unit is not pushed aside by this one (seen 12-11).
                Runtime.World.SetUnitShown(Handle, false);
            }

            Unit made;
            try
            {
                made = Create(typeId, owner, x, y, scope, facing);
            }
            catch
            {
                // The game made no unit, which is nil from CreateUnit for a type it cannot make: this one stays, shown or hidden as it was.
                if (InGame())
                {
                    Runtime.World.SetUnitShown(Handle, !wasHidden);
                }

                throw;
            }

            var gold = Resources;
            if (gold > 0)
            {
                made.Resources = gold;
            }

            if (this is Hero oldHero && made is Hero newHero)
            {
                newHero.AddExperience(oldHero.Experience, false);
                var slots = InventorySize;
                for (var slot = 0; slot < slots; slot++)
                {
                    var carried = ItemIn(slot);
                    if (carried != null)
                    {
                        Drop(carried);
                        made.Give(carried);
                    }
                }
            }

            if (state == ReplaceState.Relative)
            {
                if (mostLife > 0.0f)
                {
                    made.Life = life / mostLife * made.MaxLife;
                }

                if (mostMana > 0.0f && made.MaxMana > 0.0f)
                {
                    made.Mana = mana / mostMana * made.MaxMana;
                }
            }
            else if (state == ReplaceState.Absolute)
            {
                made.Life = life;
                if (made.MaxMana > 0.0f)
                {
                    made.Mana = mana;
                }
            }
            else if (state == ReplaceState.Maximum)
            {
                made.Life = made.MaxLife;
                made.Mana = made.MaxMana;
            }

            Remove();
            return made;
        }

        /// <summary>Puts a unit of a registered class in this unit's place, as <c>Replace(typeId, scope, state)</c> does.</summary>
        public T? Replace<T>(Scope scope, ReplaceState state = ReplaceState.Relative)
            where T : Unit
        {
            return (T?)Replace(ObjectTypes.IdOf<T>(), scope, state);
        }
    }
}
