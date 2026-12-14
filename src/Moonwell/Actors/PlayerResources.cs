using Moonwell.Hosting;

namespace Moonwell
{
    public sealed partial class Player
    {
        /// <summary>The gold the player has.</summary>
        [LocalSafe]
        public int Gold
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.Gold); }
            set { Spending.Set(this, true, value); }
        }

        /// <summary>The lumber the player has.</summary>
        [LocalSafe]
        public int Lumber
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.Lumber); }
            set { Spending.Set(this, false, value); }
        }

        /// <summary>The food the player's units use.</summary>
        [LocalSafe]
        public int FoodUsed
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodUsed); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodUsed, value); }
        }

        /// <summary>The food the player's buildings give.</summary>
        [LocalSafe]
        public int FoodCap
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodCap); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodCap, value); }
        }

        /// <summary>The most food the player can have, whatever its buildings give.</summary>
        [LocalSafe]
        public int FoodCapCeiling
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.FoodCapCeiling); }
            set { Runtime.World.SetState(Handle, PlayerState.FoodCapCeiling, value); }
        }

        /// <summary>The gold the player has gathered in the game.</summary>
        [LocalSafe]
        public int GoldGathered
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GoldGathered); }
            set
            {
                Spending.SetGathered(Slot, true, value);
                Runtime.World.SetState(Handle, PlayerState.GoldGathered, value);
            }
        }

        /// <summary>The lumber the player has gathered in the game.</summary>
        [LocalSafe]
        public int LumberGathered
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.LumberGathered); }
            set
            {
                Spending.SetGathered(Slot, false, value);
                Runtime.World.SetState(Handle, PlayerState.LumberGathered, value);
            }
        }

        /// <summary>The gold the player spent in the game, refunds taken off: every fall of its gold but those Gold made. Within the instant of a refund it may not be taken off yet. Only a map whose code names it or LumberSpent watches for it.</summary>
        [LocalSafe]
        public int GoldSpent
        {
            get { return Spending.Of(Slot, true); }
        }

        /// <summary>The lumber the player spent in the game, refunds taken off: every fall of its lumber but those Lumber made. Within the instant of a refund it may not be taken off yet. Only a map whose code names it or GoldSpent watches for it.</summary>
        [LocalSafe]
        public int LumberSpent
        {
            get { return Spending.Of(Slot, false); }
        }

        /// <summary>The percent of gathered gold the player loses to upkeep.</summary>
        [LocalSafe]
        public int GoldUpkeepRate
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GoldUpkeepRate); }
            set { Runtime.World.SetState(Handle, PlayerState.GoldUpkeepRate, value); }
        }

        /// <summary>The percent of gathered lumber the player loses to upkeep.</summary>
        [LocalSafe]
        public int LumberUpkeepRate
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.LumberUpkeepRate); }
            set { Runtime.World.SetState(Handle, PlayerState.LumberUpkeepRate, value); }
        }

        /// <summary>The free heroes the player may still take (PLAYER_STATE_RESOURCE_HERO_TOKENS), as a melee start gives one for the first hero of an altar.</summary>
        [LocalSafe]
        public int HeroTokens
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.HeroTokens); }
            set { Runtime.World.SetState(Handle, PlayerState.HeroTokens, value); }
        }

        /// <summary>
        /// Whether a unit of this player gives its killer the gold and lumber of its bounty (PLAYER_STATE_GIVES_BOUNTY), read from the
        /// game and set. A player slot's units gave 0 gold when killed in the game (their bounty 60; the experience came), where Neutral
        /// Aggressive's gave it (seen on 0.45.0): setting it true makes a slot's units give theirs; the answer for any other player
        /// is what the game reads, and a set is not checked in the game.
        /// </summary>
        [LocalSafe]
        public bool GivesBounty
        {
            get { return Runtime.World.StateOf(Handle, PlayerState.GivesBounty) != 0; }
            set { Runtime.World.SetState(Handle, PlayerState.GivesBounty, value ? 1 : 0); }
        }

        /// <summary>The id of the tech that limits a player's heroes, 'HERO', which SetPlayerMaxHeroesAllowed sets.</summary>
        private const int HeroTech = 0x4845524F;

        /// <summary>How many heroes the player may have, as SetPlayerMaxHeroesAllowed sets it (the limit of the 'HERO' tech); NoLimit unless the map limits it. Setting it does not take away heroes the player has.</summary>
        [LocalSafe]
        public int MaxHeroes
        {
            get { return Runtime.World.TechMaxOf(Handle, HeroTech); }
            set { Runtime.World.SetTechMax(Handle, HeroTech, value); }
        }

        /// <summary>The level the player has of an upgrade class.</summary>
        [LocalSafe]
        public int LevelOf<T>() where T : Upgrade
        {
            return Runtime.World.UpgradeLevel(Handle, ObjectTypes.IdOf<T>());
        }

        /// <summary>Sets the level the player has of an upgrade class; each level gained runs the class's OnResearched, in order, inside this call (decision 213). Lowering runs nothing.</summary>
        public void SetLevel<T>(int level) where T : Upgrade
        {
            var id = ObjectTypes.IdOf<T>();
            var before = Runtime.World.UpgradeLevel(Handle, id);
            Runtime.World.Research(Handle, id, level);
            Researching.Gained(this, ObjectTypes.UpgradeOf(id), before, Runtime.World.UpgradeLevel(Handle, id));
        }

        /// <summary>Gives the player one more level of an upgrade class, running its OnResearched as SetLevel does; at the top level (MaxAllowed), or with the upgrade forbidden, it does nothing.</summary>
        public void AddLevel<T>() where T : Upgrade
        {
            var id = ObjectTypes.IdOf<T>();
            var level = Runtime.World.UpgradeLevel(Handle, id);
            if (level < Runtime.World.TechMaxOf(Handle, id))
            {
                SetLevel<T>(level + 1);
            }
        }

        /// <summary>How many units of a unit class the player may have, or the top level of an upgrade class it may research; NoLimit for a unit class without a limit.</summary>
        [LocalSafe]
        public int MaxAllowed<T>() where T : class
        {
            return Runtime.World.TechMaxOf(Handle, ObjectTypes.IdOf<T>());
        }

        /// <summary>Sets how many units of a unit class the player may have, or the top level of an upgrade class; 0 forbids it, and NoLimit lifts a unit limit.</summary>
        public void SetMaxAllowed<T>(int max) where T : class
        {
            Runtime.World.SetTechMax(Handle, ObjectTypes.IdOf<T>(), max);
        }

        /// <summary>How many units of a raw object id the player may have, or the top level of an upgrade id it may research, for an id known only from data; NoLimit for a unit id without a limit.</summary>
        [LocalSafe]
        public int MaxAllowed(int typeId)
        {
            return Runtime.World.TechMaxOf(Handle, typeId);
        }

        /// <summary>Sets how many units of a raw object id the player may have, or the top level of an upgrade id, for an id known only from data; 0 forbids it, and NoLimit lifts a unit limit. A negative number reads back as NoLimit, as the game does.</summary>
        public void SetMaxAllowed(int typeId, int max)
        {
            Runtime.World.SetTechMax(Handle, typeId, max);
        }

        /// <summary>Makes an ability class available to the player's units or not.</summary>
        public void SetAvailable<T>(bool available) where T : Ability
        {
            Runtime.World.MakeAvailable(Handle, ObjectTypes.IdOf<T>(), available);
        }
    }
}
