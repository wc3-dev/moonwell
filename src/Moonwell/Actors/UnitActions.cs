namespace Moonwell
{
    public partial class Unit
    {
        /// <summary>Orders the unit, a worker, to build a building of a class at a place, and returns the game's answer, which it gives at once: false where the building can't stand (<c>Paths.CanBuild</c> asks without ordering), for a type the unit can't build and for a paused unit, the unit staying on the order it had, and, with no call to the game, once the unit is gone. With too little gold the game answers true, but the worker doesn't go: its <c>CurrentOrder</c> reads "" just after (seen 11-29). The building stands on its grid, as <c>Paths.BuildPlace</c> gives. The order the game gives a human's worker to raise the building it laid down counts as from code too.</summary>
        public bool Build<T>(float x, float y)
            where T : Unit
        {
            return Build(ObjectTypes.IdOf<T>(), x, y);
        }

        /// <summary>Orders the unit, a worker, to build a building of a type, by its id, at a place; as <c>Build&lt;T&gt;</c>.</summary>
        public bool Build(int typeId, float x, float y)
        {
            if (IsGone)
            {
                return false;
            }

            // Marked first, as the order's event comes inside the call; a refused one leaves the unit on the order it had.
            var type = buildType;
            var wasX = buildX;
            var wasY = buildY;
            buildType = typeId;
            buildX = x;
            buildY = y;
            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderBuild(Handle, typeId, x, y);
            Inbound.CodeOrders--;
            if (!taken)
            {
                buildType = type;
                buildX = wasX;
                buildY = wasY;
            }

            return taken;
        }

        /// <summary>Has the unit, a building, train a unit of a class, and returns the game's answer. Each order the game takes is one more unit in its queue, seven at most (seen 11-29). False with too little gold, a full queue or a type the building doesn't train, and, with no call to the game, once the building is gone. The building's <c>CurrentOrder</c> stays "" while it trains.</summary>
        public bool Train<T>()
            where T : Unit
        {
            return Train(ObjectTypes.IdOf<T>());
        }

        /// <summary>Has the unit, a building, research an upgrade of a class, and returns the game's answer: the order by the upgrade's id, as <c>Train&lt;T&gt;</c> orders a unit by its type id (the <c>Order(id)</c> a map used before). False, with no call to the game, once the building is gone; what the game answers for too little gold or an upgrade the building doesn't research is as it answers <c>Train</c> and has not been checked for research.</summary>
        public bool Research<T>()
            where T : Upgrade
        {
            return Train(ObjectTypes.IdOf<T>());
        }

        /// <summary>Has the unit, a building, cancel what it is doing, as the game's cancel button does (the order 851976, since 0.50.0), and returns the game's answer; the string "cancel" is no order of the game's, so <c>Order("cancel")</c> answers false. The game took it, with the building's <c>CurrentOrder</c> unchanged, for an upgrade of the building's own (75 % of the cost back), a research in progress (all of its cost back), the unit in training (all of it back) and a construction under way (75 % back, the building gone); with several units queued each cancel takes the last entry of the queue (a Footman, a Rifleman and a Knight queued in that order: 245 back, then 205) and the first-queued unit is the one trained; a building doing nothing answers true and nothing happens; a unit that is no building (a walking Footman) answers false and keeps walking (all seen 12-14). What it cancels when a building does several kinds of these at once was not seen. False, with no call to the game, once the unit is gone. The simulation takes the order and answers as it answers any order, and cancels nothing: the fake does not know what a building is doing, so cancel it as the game's events do with <c>CancelTraining</c>, <c>CancelUpgrade</c>, <c>CancelResearch</c> or <c>CancelConstruction</c>.</summary>
        public bool Cancel()
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderById(Handle, CancelOrderId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>The game's order id that cancels what a building is doing.</summary>
        private const int CancelOrderId = 851976;

        /// <summary>Has the unit, a building, train a unit of a type, by its id; as <c>Train&lt;T&gt;</c>.</summary>
        public bool Train(int typeId)
        {
            if (IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.OrderById(Handle, typeId);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Has the unit use an item it carries, with no place and no target, as a click on the item does, and returns the game's answer. False, and no call to the game, once the unit or the item is gone.</summary>
        public bool UseItem(Item item)
        {
            if (IsGone || item.IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItem(Handle, item.Handle);
            Inbound.CodeOrders--;

            // The game removes a perishable item whose last charge the use took after the use event's handlers, still inside this call: its
            // type id reads 0 now (seen 12-14), so it is ended here and not 0.25 s later by the sweep.
            item.EndIfUsedUp();
            return taken;
        }

        /// <summary>Has the unit use an item it carries at a place, and returns the game's answer. False, and no call to the game, once the unit or the item is gone.</summary>
        public bool UseItemAt(Item item, float x, float y)
        {
            if (IsGone || item.IsGone)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItemAt(Handle, item.Handle, x, y);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>Has the unit use an item it carries on a unit, an item or a destructable, and returns the game's answer. False, and no call to the game, once the unit, the item or the target is gone.</summary>
        public bool UseItemOn(Item item, Widget target)
        {
            if (IsGone || item.IsGone || target.IsGone)
            {
                return false;
            }

            var handle = WidgetHandle(target);
            if (handle == null)
            {
                return false;
            }

            Inbound.CodeOrders++;
            var taken = Runtime.World.UseItemOn(Handle, item.Handle, handle);
            Inbound.CodeOrders--;
            return taken;
        }

        /// <summary>The game's handle of a unit, an item or a destructable; null for any other widget.</summary>
        internal static widget? WidgetHandle(Widget target)
        {
            var unit = target as Unit;
            if (unit != null)
            {
                return unit.Handle;
            }

            var item = target as Item;
            if (item != null)
            {
                return item.Handle;
            }

            var destructable = target as Destructable;
            return destructable != null ? destructable.Handle : null;
        }

        /// <summary>
        /// Casts a spell of a registered class at a unit, item or destructable for this unit, through a hidden dummy that stands at
        /// this unit (decision 169): none of this unit's mana, cooldown or animation is used, and it needn't have the spell. The
        /// spell's buff, hits and kills are this unit's (decision 168), and the cast runs no cast reactions (decision 171). A
        /// spell with no target is cast with the dummy standing at the target. A target in the player's fog is seen for the
        /// instant; an invisible one is refused (decision 186). Ending the scope stops what the dummy still does, a channel.
        /// It is the hidden dummy that casts, so caster art set on the spell (<c>Default.Caster</c>) may not show on this
        /// unit (seen once, with the cause not isolated): art that belongs on this unit is played on it by the map at the cast,
        /// as <see cref="PlayEffectOnce"/> does.
        /// Returns the game's answer: false for a target the spell can't take, a spell the player hasn't researched (decision
        /// 185, reported in a development build), or a unit that is gone.
        /// </summary>
        public bool CastOn<T>(Widget target, Scope scope, int level = 1)
            where T : Ability => CastOn(ObjectTypes.IdOf<T>(), target, scope, level);

        /// <summary>Casts a spell by its ability id at a unit, item or destructable for this unit, as CastOn&lt;T&gt; does.</summary>
        public bool CastOn(int abilityId, Widget target, Scope scope, int level = 1)
        {
            return !IsGone && Dummies.Cast(this, Owner, abilityId, target, 0.0f, 0.0f, scope, level);
        }

        /// <summary>
        /// Casts a spell of a registered class at a place for this unit, through a hidden dummy that stands at this unit, as
        /// CastOn&lt;T&gt; does; a spell with no target is cast with the dummy standing at the place. As for CastOn&lt;T&gt;, caster
        /// art set on the spell may not show on this unit: play it on the unit with <see cref="PlayEffectOnce"/>.
        /// </summary>
        public bool CastAt<T>(float x, float y, Scope scope, int level = 1)
            where T : Ability => CastAt(ObjectTypes.IdOf<T>(), x, y, scope, level);

        /// <summary>Casts a spell by its ability id at a place for this unit, as CastAt&lt;T&gt; does.</summary>
        public bool CastAt(int abilityId, float x, float y, Scope scope, int level = 1)
        {
            return !IsGone && Dummies.Cast(this, Owner, abilityId, null, x, y, scope, level);
        }

        /// <summary>The building's type of the Build the unit was given, until it is given another order or the game has it raise the building; 0 for none. The order to raise it counts as code's (J54).</summary>
        internal int buildType;

        /// <summary>The place Build asked for; read only while buildType is set.</summary>
        internal float buildX, buildY;
    }
}
