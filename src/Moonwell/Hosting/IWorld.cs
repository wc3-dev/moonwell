using System.Collections.Generic;

namespace Moonwell.Hosting
{
    /// <summary>The game as the runtime sees it; the game implements it later, and the tests fake it.</summary>
    internal interface IWorld
    {
        /// <summary>Game seconds since the runtime started.</summary>
        float Now();

        /// <summary>Calls Runtime.Wake() once after the seconds; replaces any earlier request.</summary>
        void WakeIn(float seconds);

        /// <summary>Starts delivering this event to Inbound; called once per event.</summary>
        void Listen(GameEvent gameEvent);

        /// <summary>Delivers this destructable's death to Inbound.</summary>
        void WatchDeath(destructable destructable);

        /// <summary>Stops delivering a destructable's death, as it has left the game.</summary>
        void UnwatchDeath(destructable destructable);

        /// <summary>Shows a line on every player's screen.</summary>
        void Print(string text);

        /// <summary>Shows a line to one player, for the seconds, or for the game's own time when the seconds are below 0.</summary>
        void PrintTo(player player, string text, float seconds);

        /// <summary>Shows a chat line to a viewer as sent by another player, in a channel (BlzDisplayChatMessage), on the viewer's machine only.</summary>
        void ShowChatTo(player viewer, player from, int channel, string line);

        /// <summary>Shows a line to every player, for the seconds, or for the game's own time when the seconds are below 0.</summary>
        void PrintToAll(string text, float seconds);

        /// <summary>Shows a line to one player in the error's colour, just above where the game shows its errors, for two seconds.</summary>
        void ErrorTo(player player, string text);

        /// <summary>Appends a line to CustomMapData\Moonwell\log.txt.</summary>
        void Log(string text);

        /// <summary>Whether the log file is written at every line, rather than at most once a second.</summary>
        bool LogAtOnce { get; set; }

        /// <summary>Sends a sharing message from this machine to every machine; at most 255 bytes arrive.</summary>
        void SendSync(string text);

        /// <summary>Starts delivering a player's sharing messages to Inbound; called once per player.</summary>
        void ListenSync(player player);

        /// <summary>Starts delivering a person's chat lines, every one, to Inbound; called once per person.</summary>
        void ListenChat(player player);

        /// <summary>Writes a player file's pieces with Preload, replacing the file at the path in CustomMapData.</summary>
        void WritePreload(string path, IReadOnlyList<string> pieces);

        /// <summary>The pieces of the file at the path in CustomMapData, read with Preloader; null when there is none.</summary>
        List<string>? ReadPreload(string path);

        /// <summary>Writes a file's Preload texts as they are, one call each, replacing the file at the path in CustomMapData.</summary>
        void WritePreloadTexts(string path, IReadOnlyList<string> texts);

        /// <summary>The pieces of the file at the path in CustomMapData, read with Preloader from the tooltips of an ability of the map's own, given by its id; null when there is none.</summary>
        List<string>? ReadPreload(string path, string ability);

        /// <summary>This machine's clock: its seconds since 1970, in UTC.</summary>
        int ClockSeconds();

        /// <summary>How many seconds this machine's time zone is ahead of UTC now, summer time included.</summary>
        int ZoneOffset();

        /// <summary>The game's time of day, in hours.</summary>
        float HourOfDay();

        /// <summary>Sets the game's time of day, in hours from 0 up to the day's hours.</summary>
        void SetHourOfDay(float hours);

        /// <summary>How fast the time of day goes: 1 is the game's own, 0 stops it, below 0 runs it backward.</summary>
        float DayScale();

        /// <summary>Sets how fast the time of day goes.</summary>
        void SetDayScale(float scale);

        /// <summary>Whether the time of day stands still, apart from its speed; the game has no reading for it, so the world remembers what was set.</summary>
        bool IsDayStopped();

        /// <summary>Stops the time of day or lets it go on, keeping its speed.</summary>
        void StopDay(bool stopped);

        /// <summary>The player in a slot.</summary>
        player PlayerAt(int slot);

        /// <summary>The slot of a player.</summary>
        int SlotOf(player player);

        /// <summary>The slot of the neutral hostile player.</summary>
        int NeutralAggressiveSlot();

        /// <summary>The slot of the neutral victim player.</summary>
        int NeutralVictimSlot();

        /// <summary>The slot of the neutral extra player.</summary>
        int NeutralExtraSlot();

        /// <summary>The slot of the neutral passive player.</summary>
        int NeutralPassiveSlot();

        /// <summary>The x of a player's start location.</summary>
        float StartXOf(player player);

        /// <summary>The y of a player's start location.</summary>
        float StartYOf(player player);

        /// <summary>Whether a player is the one at this machine.</summary>
        bool IsLocal(player player);

        /// <summary>Every unit in the world.</summary>
        List<unit> UnitsInWorld();

        /// <summary>Every unit a player owns, as GroupEnumUnitsOfPlayer gives them: hidden ones and dead ones not yet gone too.</summary>
        List<unit> UnitsOf(player player);

        /// <summary>Every item in the world.</summary>
        List<item> ItemsInWorld();

        /// <summary>Clears the list and fills it with the items the game lists in a rect (EnumItemsInRect), in its order; a caller pads the rect by a cell and keeps the items whose place is inside.</summary>
        void ItemsInRect(float minX, float minY, float maxX, float maxY, List<item> found);

        /// <summary>Every destructable in the world.</summary>
        List<destructable> DestructablesInWorld();

        /// <summary>Clears the list and fills it with the destructables the game lists in a rect (EnumDestructablesInRect), in its order: one is listed by the 32 cell that holds its place, so a caller pads the rect by a cell.</summary>
        void DestructablesInRect(float minX, float minY, float maxX, float maxY, List<destructable> found);

        /// <summary>Whether a destructable type is a tree, by the table of tree types the build writes into the map's object Lua; false for a map built without it.</summary>
        bool IsTreeType(int typeId);

        /// <summary>Creates a unit of a type for an owner at a place and facing.</summary>
        unit SpawnUnit(player owner, int typeId, float x, float y, float facing);

        /// <summary>Creates an item of a type at a place.</summary>
        item SpawnItem(int typeId, float x, float y);

        /// <summary>The type id of a unit; 0 once the game has removed it.</summary>
        int UnitTypeId(unit unit);

        /// <summary>The type id of an item; 0 once the game has removed it.</summary>
        int ItemTypeId(item item);

        /// <summary>The name of an item in the reading player's language (GetItemName); empty once the game has removed it.</summary>
        string ItemNameOf(item item);

        /// <summary>Sets the name of one item (BlzSetItemName).</summary>
        void RenameItem(item item, string name);

        /// <summary>The type id of a destructable; 0 once the game has removed it.</summary>
        int DestructableTypeId(destructable destructable);

        /// <summary>The x of a destructable.</summary>
        float DestructableX(destructable destructable);

        /// <summary>The y of a destructable.</summary>
        float DestructableY(destructable destructable);

        /// <summary>Creates a destructable of a type at a place, with a facing, a scale and a variation; null for a type the game makes none of.</summary>
        destructable SpawnDestructable(int typeId, float x, float y, float facing, float scale, int variation);

        /// <summary>Creates a destructable as SpawnDestructable does, standing at a height (CreateDestructableZ).</summary>
        destructable SpawnDestructableAt(int typeId, float x, float y, float z, float facing, float scale, int variation);

        /// <summary>Kills a destructable through the game (KillDestructable); the game delivers its death before the call returns, and nothing for one already dead.</summary>
        void SlayDestructable(destructable destructable);

        /// <summary>The life of a destructable; 0 when it is dead or the game has removed it.</summary>
        float DestructableLifeOf(destructable destructable);

        /// <summary>Sets the life of a destructable (SetDestructableLife), clamped to its most life; 0.4 or less kills it, the death delivered before the call returns.</summary>
        void PutDestructableLife(destructable destructable, float life);

        /// <summary>The most life of a destructable; 0 once the game has removed it.</summary>
        float DestructableMaxLifeOf(destructable destructable);

        /// <summary>Sets the most life of a destructable (SetDestructableMaxLife), which the game keeps as a whole number.</summary>
        void PutDestructableMaxLife(destructable destructable, float most);

        /// <summary>Brings a dead destructable back to life (DestructableRestoreLife), with or without its birth animation; nothing for a living one.</summary>
        void RestoreDestructable(destructable destructable, float life, bool birth);

        /// <summary>Removes a unit from the world.</summary>
        void DeleteUnit(unit unit);

        /// <summary>Removes an item from the world.</summary>
        void DeleteItem(item item);

        /// <summary>Removes a destructable from the world.</summary>
        void DeleteDestructable(destructable destructable);

        /// <summary>Shows or hides a destructable (ShowDestructable).</summary>
        void DisplayDestructable(destructable destructable, bool shown);

        /// <summary>Plays an animation of a destructable by name (SetDestructableAnimation), or queues it (QueueDestructableAnimation).</summary>
        void AnimateDestructable(destructable destructable, string name, bool queued);

        /// <summary>Sets the speed of a destructable's animations (SetDestructableAnimationSpeed).</summary>
        void PaceDestructableAnimations(destructable destructable, float speed);

        /// <summary>Tints a destructable (SetDestructableVertexColor).</summary>
        void TintDestructable(destructable destructable, int red, int green, int blue, int alpha);

        /// <summary>Whether a destructable is invulnerable.</summary>
        bool DestructableInvulnerableOf(destructable destructable);

        /// <summary>Makes a destructable invulnerable or not.</summary>
        void PutDestructableInvulnerable(destructable destructable, bool invulnerable);

        /// <summary>The name of a destructable's type, in this machine's language.</summary>
        string DestructableNameOf(destructable destructable);

        /// <summary>The height up to which a destructable hides what is behind it from sight.</summary>
        float DestructableOccluderHeightOf(destructable destructable);

        /// <summary>Sets the height up to which a destructable hides what is behind it from sight.</summary>
        void PutDestructableOccluderHeight(destructable destructable, float height);

        /// <summary>Plays an animation on the doodads of a type within a radius of a place, or on the nearest one only (SetDoodadAnimation).</summary>
        void AnimateDoodads(int typeId, float x, float y, float radius, bool nearestOnly, string name);

        /// <summary>Plays an animation on the doodads of a type inside a rect (SetDoodadAnimationRect).</summary>
        void AnimateDoodadsIn(int typeId, float left, float bottom, float right, float top, string name);

        /// <summary>Whether a unit is a hero.</summary>
        bool IsHero(unit unit);

        /// <summary>Whether a unit is an illusion, as Mirror Image and a Wand of Illusion make.</summary>
        bool IsIllusion(unit unit);

        /// <summary>Whether a unit is a structure.</summary>
        bool IsStructure(unit unit);

        /// <summary>Whether a unit is of a kind, as IsUnitType reads it now.</summary>
        bool IsKind(unit unit, UnitKind kind);

        /// <summary>Adds a unit classification to a unit: UnitAddType.</summary>
        void AddKind(unit unit, UnitKind kind);

        /// <summary>Whether a unit is invulnerable now (BlzIsUnitInvulnerable).</summary>
        bool IsInvulnerable(unit unit);

        /// <summary>Makes a unit invulnerable or not: SetUnitInvulnerable.</summary>
        void SetInvulnerable(unit unit, bool invulnerable);

        /// <summary>Whether a unit is a ground unit now (UNIT_TYPE_GROUND).</summary>
        bool IsGround(unit unit);

        /// <summary>A unit's defense type as the game numbers it (UNIT_IF_DEFENSE_TYPE).</summary>
        int DefenseTypeOf(unit unit);

        /// <summary>Sets a unit's defense type by the game's number (UNIT_IF_DEFENSE_TYPE).</summary>
        void SetDefenseTypeOf(unit unit, int code);

        /// <summary>One number of a unit's bounty: part 0 is the base, 1 the dice and 2 the sides of each die, of its gold, or of its lumber when asked (UNIT_IF_GOLD_BOUNTY_AWARDED_*, UNIT_IF_LUMBER_BOUNTY_AWARDED_*).</summary>
        int BountyOf(unit unit, bool lumber, int part);

        /// <summary>Lets a unit walk through others and through the map's obstacles, or stops it: SetUnitPathing.</summary>
        void SetPathing(unit unit, bool on);

        /// <summary>Whether a unit is immune to spells now (UNIT_TYPE_MAGIC_IMMUNE).</summary>
        bool IsMagicImmune(unit unit);

        /// <summary>Whether a unit is ethereal now, as Banish makes one (UNIT_TYPE_ETHEREAL).</summary>
        bool IsEthereal(unit unit);

        /// <summary>The kinds a unit is targeted as (its Targeted As), in the game's target flags.</summary>
        int TargetedAsOf(unit unit);

        /// <summary>Whether a unit's weapon, 0 for its first and 1 for its second, is enabled.</summary>
        bool AttackEnabledOf(unit unit, int weapon);

        /// <summary>What a unit's weapon may attack (its Targets Allowed), in the game's target flags.</summary>
        int AttackTargetsOf(unit unit, int weapon);

        /// <summary>The attack type of a unit's weapon, as JASS's ATTACK_TYPE_* number it (magic is 4).</summary>
        int AttackTypeOf(unit unit, int weapon);

        /// <summary>Turns a unit's weapon, 0 for its first and 1 for its second, on or off (UNIT_WEAPON_BF_ATTACKS_ENABLED).</summary>
        void SetAttackEnabled(unit unit, int weapon, bool enabled);

        /// <summary>The size of a unit's collision circle as the game reads it now (BlzGetUnitCollisionSize).</summary>
        float CollisionSizeOf(unit unit);

        /// <summary>The unit a building's rally point is set on (GetUnitRallyUnit); null when it is set on none.</summary>
        unit? RallyUnitOf(unit unit);

        /// <summary>Whether a player can select a unit (BlzIsUnitSelectable).</summary>
        bool IsSelectable(unit unit);

        /// <summary>Takes a classification off a unit (UnitRemoveType with the kind's UNIT_TYPE).</summary>
        void RemoveKind(unit unit, UnitKind kind);

        /// <summary>Sets who controls a player, as Controller counts it (SetPlayerController).</summary>
        void SetControllerOf(player player, int controller);

        /// <summary>Moves an ability's button on the command card, for every unit that has the ability (BlzSetAbilityPosX and BlzSetAbilityPosY): column from the left and row from the top.</summary>
        void SetButtonPosition(int abilityId, int column, int row);

        /// <summary>An ability's button column, or its row (BlzGetAbilityPosX, BlzGetAbilityPosY).</summary>
        int ButtonPositionOf(int abilityId, bool row);

        /// <summary>Whether the map carries an ability's Targets Allowed, which AbilityTargetsOf reads.</summary>
        bool CarriesAbilityTargets(int abilityId);

        /// <summary>What an ability may target at a level index (its Targets Allowed), in the game's target flags, the last level's past its levels; 0 when the map does not carry the list.</summary>
        int AbilityTargetsOf(int abilityId, int levelIndex);

        /// <summary>The player that owns a unit; null a while after the game has removed it.</summary>
        player OwnerOf(unit unit);

        /// <summary>Sets the player that owns a unit, changing the unit's colour when <paramref name="changeColor"/> is true.</summary>
        void SetOwner(unit unit, player player, bool changeColor = true);

        /// <summary>The slot state of a player, as SlotState counts it (0 empty, 1 playing, 2 left).</summary>
        int SlotStateOf(player player);

        /// <summary>Who controls a player, as Controller counts it (0 user, 1 computer, 2 rescuable, 3 neutral, 4 creep, 5 none).</summary>
        int ControllerOf(player player);

        /// <summary>A state of a player: its gold, lumber, food or upkeep.</summary>
        int StateOf(player player, PlayerState state);

        /// <summary>Sets a state of a player.</summary>
        void SetState(player player, PlayerState state, int value);

        /// <summary>The level a player has of an upgrade; 0 when the player has none.</summary>
        int UpgradeLevel(player p, int upgradeId);

        /// <summary>Sets the level a player has of an upgrade.</summary>
        void Research(player player, int upgradeId, int level);

        /// <summary>How many of a unit type a player may have, or the top level of an upgrade it may research; int.MaxValue for a unit type without a limit.</summary>
        int TechMaxOf(player player, int typeId);

        /// <summary>Sets how many of a unit type a player may have, or the top level of an upgrade; 0 forbids it.</summary>
        void SetTechMax(player player, int typeId, int max);

        /// <summary>Makes an ability available to a player's units or not.</summary>
        void MakeAvailable(player player, int abilityId, bool available);

        /// <summary>The name of a player.</summary>
        string NameOf(player player);

        /// <summary>Sets the name of a player.</summary>
        void Rename(player player, string name);

        /// <summary>The colour of a player, as PlayerColor counts it.</summary>
        int ColorOf(player player);

        /// <summary>Sets the colour of a player and of the units it has.</summary>
        void Recolor(player player, int color);

        /// <summary>The team of a player.</summary>
        int TeamOf(player player);

        /// <summary>Sets the team of a player.</summary>
        void MoveToTeam(player player, int team);

        /// <summary>The race of a player, as Race counts it.</summary>
        int RaceOf(player player);

        /// <summary>What one player gives another, as Alliance's flags.</summary>
        int AllianceOf(player source, player other);

        /// <summary>Sets what one player gives another, as Alliance's flags; it goes one way.</summary>
        void SetAllianceOf(player source, player other, int alliance);

        /// <summary>Whether the game counts the other player as the player's ally.</summary>
        bool IsAllyOf(player source, player other);

        /// <summary>Whether the game counts the other player as the player's enemy.</summary>
        bool IsEnemyOf(player source, player other);

        /// <summary>Takes a player out of the game as a winner, with the game's victory box for a person.</summary>
        void Win(player player, bool dialog, bool scores, bool pause);

        /// <summary>Takes a player out of the game as a loser, with the game's defeat box for a person; an empty message is the game's own words.</summary>
        void Lose(player player, string message, bool pause);

        /// <summary>Takes a player out of the game as neither winner nor loser, as RemovePlayerPreserveUnitsBJ with PLAYER_GAME_RESULT_NEUTRAL does: the player's units stay, and the person sees a "Game over." box while the game runs on (seen 12-04).</summary>
        void Draw(player player);

        /// <summary>The level of an ability on a unit; 0 when the unit has none.</summary>
        int AbilityLevel(unit unit, int abilityId);

        /// <summary>Puts an item type on sale in a shop with a stock count and a most (AddItemToStock).</summary>
        void AddStock(unit shop, int itemId, int count, int max);

        /// <summary>Takes an item type off sale in a shop (RemoveItemFromStock).</summary>
        void RemoveStock(unit shop, int itemId);

        /// <summary>Buys a good of a shop for a player, as a click on the shop's button does (IssueNeutralImmediateOrderById); the game's answer.</summary>
        bool BuyFrom(player buyer, unit shop, int typeId);

        /// <summary>Gives a unit an ability at level 1; false, and nothing changes, when the unit has it already or there is no such ability.</summary>
        bool AddAbility(unit unit, int abilityId);

        /// <summary>Sets the level of an ability on a unit, kept within the ability's levels, and answers the level it set; 0, and nothing changes, when the unit lacks the ability.</summary>
        int ChangeAbilityLevel(unit unit, int abilityId, int level);

        /// <summary>The full cooldown of a unit's ability at a level counted from 0, in seconds.</summary>
        float AbilityCooldown(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the full cooldown of a unit's ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityCooldown(unit unit, int abilityId, int levelIndex, float seconds);

        /// <summary>The seconds left of a unit's ability's cooldown; 0 when it is ready.</summary>
        float AbilityCooldownLeft(unit unit, int abilityId);

        /// <summary>Starts a unit's ability's cooldown for so many seconds, more than 0, in place of what is left.</summary>
        void StartAbilityCooldown(unit unit, int abilityId, float seconds);

        /// <summary>Ends a unit's ability's cooldown, making it ready.</summary>
        void EndAbilityCooldown(unit unit, int abilityId);

        /// <summary>Ends the cooldown of every ability of a unit, and of its items' (UnitResetCooldown).</summary>
        void ResetCooldowns(unit unit);

        /// <summary>The number of levels an ability the unit has; 0 when it lacks it (ABILITY_IF_LEVELS).</summary>
        int AbilityLevelCount(unit unit, int abilityId);

        /// <summary>Disables an ability of a unit, or enables it again (BlzUnitDisableAbility); the button is hidden too when asked.</summary>
        void DisableAbility(unit unit, int abilityId, bool disable, bool hideButton);

        /// <summary>Has a hero spend a skill point on a skill, as SelectHeroSkill does; whether the skill's level went up.</summary>
        bool LearnSkill(unit hero, int abilityId);

        /// <summary>The mana cost of a unit's ability at a level counted from 0.</summary>
        int AbilityManaCost(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the mana cost of a unit's ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityManaCost(unit unit, int abilityId, int levelIndex, int mana);

        /// <summary>The cast range of a unit's ability at a level counted from 0.</summary>
        float AbilityRange(unit unit, int abilityId, int levelIndex);

        /// <summary>Sets the cast range of a unit's own copy of an ability at a level counted from 0, for its next casts.</summary>
        void SetAbilityRange(unit unit, int abilityId, int levelIndex, float range);

        /// <summary>Whether an item has its own instance of an ability now: BlzGetItemAbility answers one, while a unit holds the item and inside its pick-up and drop events; never for an item on the ground (seen 12-05).</summary>
        bool ItemHasAbility(item item, int abilityId);

        /// <summary>The number of levels of an item's instance of an ability (ABILITY_IF_LEVELS); 0 when the item has none now.</summary>
        int ItemAbilityLevels(item item, int abilityId);

        /// <summary>The full cooldown of an item's instance of an ability at a level counted from 0; the instance keeps what is set, with the item, to its next carrier (seen 12-05).</summary>
        float ItemAbilityCooldown(item item, int abilityId, int levelIndex);

        /// <summary>Sets the full cooldown of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityCooldown(item item, int abilityId, int levelIndex, float seconds);

        /// <summary>The mana cost of an item's instance of an ability at a level counted from 0.</summary>
        int ItemAbilityManaCost(item item, int abilityId, int levelIndex);

        /// <summary>Sets the mana cost of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityManaCost(item item, int abilityId, int levelIndex, int mana);

        /// <summary>The cast range of an item's instance of an ability at a level counted from 0.</summary>
        float ItemAbilityRange(item item, int abilityId, int levelIndex);

        /// <summary>Sets the cast range of an item's instance of an ability at a level counted from 0.</summary>
        void SetItemAbilityRange(item item, int abilityId, int levelIndex, float range);

        /// <summary>The casting time of a unit's ability at a level counted from 0: the seconds the caster goes on casting after the effect, before the spell finishes.</summary>
        float AbilityCastTime(unit unit, int abilityId, int levelIndex);

        /// <summary>The follow through time of a unit's ability at a level counted from 0: how long a Channel-based spell channels; 0 for a spell without the field.</summary>
        float AbilityFollowThrough(unit unit, int abilityId, int levelIndex);

        /// <summary>The ids of the abilities a unit has now, in the game's order, the helper abilities Moonwell gave it included; empty for a unit with none.</summary>
        List<int> AbilityIdsOf(unit unit);

        /// <summary>Gives a unit the summoned type.</summary>
        void MakeSummoned(unit unit);

        /// <summary>Gives a unit timed life for so many seconds, more than 0, with the given buff id (such as 'BTLF').</summary>
        void ApplyTimedLife(unit unit, float seconds, int buffId);

        /// <summary>Whether an ability the unit has is a hero skill; false when the unit lacks it.</summary>
        bool IsHeroAbility(unit unit, int abilityId);

        /// <summary>Hides an ability on a unit.</summary>
        void HideAbility(unit unit, int abilityId);

        /// <summary>Makes an ability code gave a unit stay through a morph (or not), which otherwise takes it away.</summary>
        void MakeAbilityPermanent(unit unit, int abilityId, bool permanent = true);

        /// <summary>Takes an ability from a unit; false when the unit lacks it.</summary>
        bool RemoveAbility(unit unit, int abilityId);

        /// <summary>The life of a unit.</summary>
        float LifeOf(unit unit);

        /// <summary>Sets the life of a unit; a unit left at 0.405 life or less dies.</summary>
        void SetLife(unit unit, float life);

        /// <summary>The most life a unit can have.</summary>
        float MaxLifeOf(unit unit);

        /// <summary>Sets the most life a unit can have, as a whole number; a life above it falls to it.</summary>
        void SetMaxLife(unit unit, float life);

        /// <summary>The mana of a unit.</summary>
        float ManaOf(unit unit);

        /// <summary>Sets the mana of a unit.</summary>
        void SetMana(unit unit, float mana);

        /// <summary>The most mana a unit can have.</summary>
        float MaxManaOf(unit unit);

        /// <summary>Sets the most mana a unit can have, as a whole number; a mana above it falls to it.</summary>
        void SetMaxMana(unit unit, float mana);

        /// <summary>The armor of a unit, with every bonus.</summary>
        float ArmorOf(unit unit);

        /// <summary>The middle of a unit's white damage: its base damage and the middle of its dice, without bonuses.</summary>
        float AverageDamageOf(unit unit);

        /// <summary>Sets a unit's own base armor (BlzSetUnitArmor), the number its armor is made from.</summary>
        void SetBaseArmor(unit unit, float armor);

        /// <summary>Sets the middle of a unit's white damage to a number, keeping its dice, by setting its base damage (BlzSetUnitBaseDamage) to that number less the middle of the dice, to a whole number.</summary>
        void SetAverageDamage(unit unit, float damage);

        /// <summary>The seconds between a unit's attacks with its first weapon, without bonuses.</summary>
        float AttackCooldownOf(unit unit);

        /// <summary>How far a unit looks for an enemy to attack when idle, its acquisition range now.</summary>
        float AcquireRangeOf(unit unit);

        /// <summary>Sets how far a unit looks for an enemy to attack when idle.</summary>
        void SetAcquireRange(unit unit, float range);

        /// <summary>The attack range of a unit's first weapon, read with weapon index 0.</summary>
        float AttackRangeOf(unit unit);

        /// <summary>Adds an amount, negative to take away, to the attack range of a unit's first weapon: the game takes a change only as an add, through weapon index 1 (probe-stats-1).</summary>
        void AddAttackRange(unit unit, float delta);

        /// <summary>The base damage of one of a unit's weapons, 0 for its first and 1 for its second, without its dice or bonuses (BlzGetUnitBaseDamage).</summary>
        int BaseDamageOf(unit unit, int weapon);

        /// <summary>Sets the base damage of a unit's weapon (BlzSetUnitBaseDamage), the dice kept.</summary>
        void SetBaseDamage(unit unit, int damage, int weapon);

        /// <summary>How many dice a unit's weapon rolls (BlzGetUnitDiceNumber).</summary>
        int DiceNumberOf(unit unit, int weapon);

        /// <summary>Sets how many dice a unit's weapon rolls (BlzSetUnitDiceNumber).</summary>
        void SetDiceNumber(unit unit, int dice, int weapon);

        /// <summary>The sides of each die a unit's weapon rolls (BlzGetUnitDiceSides).</summary>
        int DiceSidesOf(unit unit, int weapon);

        /// <summary>Sets the sides of each die a unit's weapon rolls (BlzSetUnitDiceSides).</summary>
        void SetDiceSides(unit unit, int sides, int weapon);

        /// <summary>The seconds between a unit's attacks with one of its weapons, without bonuses (BlzGetUnitAttackCooldown).</summary>
        float WeaponCooldownOf(unit unit, int weapon);

        /// <summary>Sets the seconds between a unit's attacks with one of its weapons (BlzSetUnitAttackCooldown).</summary>
        void SetWeaponCooldown(unit unit, float seconds, int weapon);

        /// <summary>The attack range of one of a unit's weapons, read with that weapon's index; 0 for a weapon the unit lacks.</summary>
        float WeaponRangeOf(unit unit, int weapon);

        /// <summary>The food a unit uses: GetUnitFoodUsed.</summary>
        int FoodUsedOf(unit unit);

        /// <summary>The gold a mine holds: GetResourceAmount.</summary>
        int ResourcesOf(unit unit);

        /// <summary>Sets the gold a mine holds: SetResourceAmount.</summary>
        void SetResources(unit unit, int amount);

        /// <summary>A unit's cast point, the seconds from the order's start of a cast to the spell's effect, as it has it now.</summary>
        float CastPointOf(unit unit);

        /// <summary>Sets a unit's cast point; the unit's alone, from its next cast (seen 11-19).</summary>
        void SetCastPoint(unit unit, float seconds);

        /// <summary>A unit's cast backswing, the seconds from the spell's effect to its finish, as it has it now.</summary>
        float CastBackswingOf(unit unit);

        /// <summary>Sets a unit's cast backswing; the unit's alone, from its next cast (seen 11-19).</summary>
        void SetCastBackswing(unit unit, float seconds);

        /// <summary>The move speed of a unit.</summary>
        float MoveSpeedOf(unit unit);

        /// <summary>Sets the move speed of a unit, which the game holds to the map's least and most speed.</summary>
        void SetMoveSpeed(unit unit, float speed);

        /// <summary>A unit's own life or mana regeneration a second, without what a hero's attributes add.</summary>
        float RegenOf(unit unit, bool mana);

        /// <summary>Sets a unit's own life or mana regeneration a second.</summary>
        void SetRegen(unit unit, bool mana, float perSecond);

        /// <summary>Sets the level-1 field of an ability a unit has, a whole number unless real; the game takes it at once for the stats' bonus abilities (seen 11-08).</summary>
        void PutBonus(unit unit, int abilityId, int fieldId, bool real, float value);

        /// <summary>The x of a unit.</summary>
        float UnitX(unit unit);

        /// <summary>The y of a unit.</summary>
        float UnitY(unit unit);

        /// <summary>Moves a unit to a place the way the game does for a unit that is told to stand there: it finds a free spot and the unit's order ends.</summary>
        void MoveUnit(unit unit, float x, float y);

        /// <summary>Puts a unit at a place with no pathing check; the unit's order goes on.</summary>
        void PlaceUnit(unit unit, float x, float y);

        /// <summary>The facing of a unit, in degrees.</summary>
        float FacingOf(unit unit);

        /// <summary>Orders a unit to turn to a facing, in degrees, at its turn rate.</summary>
        void TurnUnit(unit unit, float degrees);

        /// <summary>Sets the facing of a unit, in degrees, at once.</summary>
        void FaceUnitNow(unit unit, float degrees);

        /// <summary>The level of a unit; a hero's hero level.</summary>
        int LevelOf(unit unit);

        /// <summary>The name of a unit, in this machine's language; a hero's is its type's name, not its proper name.</summary>
        string UnitNameOf(unit unit);

        /// <summary>Sets the name of one unit.</summary>
        void RenameUnit(unit unit, string name);

        /// <summary>The icon of a unit type, as this machine's graphics mode reads it.</summary>
        string IconOf(int typeId);

        /// <summary>The name of an object type, as an ability's, in this machine's language.</summary>
        string ObjectNameOf(int objectId);

        /// <summary>A hero's proper name.</summary>
        string ProperNameOf(unit hero);

        /// <summary>Sets a hero's proper name.</summary>
        void SetProperName(unit hero, string name);

        /// <summary>The value a type declares for a field, as the build wrote it for the map; null when it wrote none.</summary>
        object? TypeValue(int typeId, string field);

        /// <summary>Deals damage from a unit to another, with the game's attack, damage and weapon numbers; the damage event runs inside the call. Whether the game dealt it.</summary>
        bool DealDamage(unit source, unit target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType);

        /// <summary>Deals damage from a unit to a destructable, with the game's attack, damage and weapon numbers (UnitDamageTarget).</summary>
        void DealDamageTo(unit source, destructable target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType);

        /// <summary>Whether a unit is alive.</summary>
        bool IsAlive(unit unit);

        /// <summary>Kills a unit through the game; the game then delivers the unit's death, with no killer, before the call returns.</summary>
        void SlayUnit(unit unit);

        /// <summary>A hero's experience.</summary>
        int ExperienceOf(unit hero);

        /// <summary>Sets a hero's experience; the game gives the levels that come with it, with the level-up effect when asked. It only raises: a lower value changes nothing.</summary>
        void SetExperience(unit hero, int experience, bool showEffect);

        /// <summary>Adds experience to a hero, or with a negative amount takes it away, which lowers the experience but not the level.</summary>
        void AddExperience(unit hero, int experience, bool showEffect);

        /// <summary>Gives a hero a level, with the level-up effect when asked, and the experience of that level. It only raises: a lower level changes nothing.</summary>
        void LevelHero(unit hero, int level, bool showEffect);

        /// <summary>Takes a number of levels from a hero.</summary>
        void StripLevels(unit hero, int levels);

        /// <summary>A hero's strength; with the bonus items and auras give when asked.</summary>
        int StrengthOf(unit hero, bool withBonus);

        /// <summary>A hero's agility; with the bonus items and auras give when asked.</summary>
        int AgilityOf(unit hero, bool withBonus);

        /// <summary>A hero's intelligence; with the bonus items and auras give when asked.</summary>
        int IntelligenceOf(unit hero, bool withBonus);

        /// <summary>Sets a hero's base strength for good.</summary>
        void SetStrength(unit hero, int strength);

        /// <summary>Sets a hero's base agility for good.</summary>
        void SetAgility(unit hero, int agility);

        /// <summary>Sets a hero's base intelligence for good.</summary>
        void SetIntelligence(unit hero, int intelligence);

        /// <summary>The skill points a hero has to spend.</summary>
        int SkillPointsOf(unit hero);

        /// <summary>Adds skill points to a hero, or takes them with a negative number; the game's answer.</summary>
        bool AddSkillPoints(unit hero, int delta);

        /// <summary>Revives a dead hero at a place, with the revive effect when asked; the game's answer.</summary>
        bool ReviveAt(unit hero, float x, float y, bool showEffect);

        /// <summary>Whether a unit is paused.</summary>
        bool IsPausedUnit(unit unit);

        /// <summary>Pauses or unpauses a unit.</summary>
        void SetPaused(unit unit, bool paused);

        /// <summary>The size of a unit's model, as a factor.</summary>
        float ScaleOf(unit unit);

        /// <summary>Sets the size of a unit's model on all three axes.</summary>
        void ScaleUnit(unit unit, float scale);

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

        /// <summary>Whether a unit is hidden (ShowUnit false).</summary>
        bool IsHidden(unit unit);

        /// <summary>Shows a unit or hides it: ShowUnit.</summary>
        void SetUnitShown(unit unit, bool shown);

        /// <summary>Puts a unit of a pooled class away: its order stopped, its buffs taken off, given to the keeper without changing its colour, and hidden.</summary>
        void PutAway(unit unit, player keeper);

        /// <summary>Takes off positive and/or negative game buffs of a unit: UnitRemoveBuffs.</summary>
        void RemoveBuffs(unit unit, bool positive, bool negative);

        /// <summary>Takes off the game buffs of a unit that the filters match: UnitRemoveBuffsEx.</summary>
        void RemoveGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel);

        /// <summary>How many game buffs of a unit the filters match: UnitCountBuffsEx.</summary>
        int CountGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel);

        /// <summary>Selects a unit for a player, or deselects it: only the player's own machine changes its selection, and the game's events tell every machine.</summary>
        void SelectFor(player player, unit unit, bool selected);

        /// <summary>Clears a player's selection, on the player's own machine only.</summary>
        void ClearSelectionFor(player player);

        /// <summary>The height a unit flies at above the ground.</summary>
        float FlyHeightOf(unit unit);

        /// <summary>The default fly height of a unit's type: GetUnitDefaultFlyHeight.</summary>
        float DefaultFlyHeightOf(unit unit);

        /// <summary>Whether the unit's type flies.</summary>
        bool CanFly(unit unit);

        /// <summary>Sets the height a unit flies at, at the given rate (0 is at once).</summary>
        void SetFlyHeight(unit unit, float height, float rate = 0.0f);

        /// <summary>Gives a unit an order that needs no place and no target; the game's answer.</summary>
        bool OrderUnit(unit unit, string order);

        /// <summary>Gives a unit an order to a place; the game's answer.</summary>
        bool OrderUnitAt(unit unit, string order, float x, float y);

        /// <summary>Gives a unit an order on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool OrderUnitOn(unit unit, string order, widget target);

        /// <summary>Orders a worker to build a building of a type at a place; the game's answer.</summary>
        bool OrderBuild(unit unit, int typeId, float x, float y);

        /// <summary>Gives a unit an order by its id, with no place and no target: a type's id trains it at a building; the game's answer.</summary>
        bool OrderById(unit unit, int id);

        /// <summary>Gives a unit an order by its id, to a place; the game's answer.</summary>
        bool OrderByIdAt(unit unit, int id, float x, float y);

        /// <summary>Gives a unit an order by its id, on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool OrderByIdOn(unit unit, int id, widget target);

        /// <summary>Adds an order by its id, with no place and no target, in front of a unit's current order and queue (BlzQueueImmediateOrderById); the game's answer.</summary>
        bool QueueById(unit unit, int id);

        /// <summary>Adds an order by its id, to a place, in front of a unit's current order and queue (BlzQueuePointOrderById); the game's answer.</summary>
        bool QueueByIdAt(unit unit, int id, float x, float y);

        /// <summary>Adds an order by its id, on a widget (a unit, an item or a destructable), in front of a unit's current order and queue (BlzQueueTargetOrderById); the game's answer.</summary>
        bool QueueByIdOn(unit unit, int id, widget target);

        /// <summary>Clears a unit's orders (BlzUnitClearOrders): only the queued ones after the current order when queuedOnly, else the current one too.</summary>
        void ClearOrders(unit unit, bool queuedOnly);

        /// <summary>The game's id of an order string (OrderId); 0 for one it has no id for.</summary>
        int OrderIdOf(string order);

        /// <summary>Sets whether a unit bursts apart at its death (SetUnitExploded); the game has no call to read it.</summary>
        void SetExploded(unit unit, bool exploded);

        /// <summary>Has a unit use an item it carries, with no place and no target; the game's answer.</summary>
        bool UseItem(unit unit, item item);

        /// <summary>Has a unit use an item it carries at a place; the game's answer.</summary>
        bool UseItemAt(unit unit, item item, float x, float y);

        /// <summary>Has a unit use an item it carries on a widget (a unit, an item or a destructable); the game's answer.</summary>
        bool UseItemOn(unit unit, item item, widget target);

        /// <summary>The id of the order a unit carries out now; 0 when it is idle or holds its position.</summary>
        int CurrentOrderOf(unit unit);

        /// <summary>Delivers to Inbound each target the unit picks by itself, until UnwatchAcquire.</summary>
        void WatchAcquire(unit unit);

        /// <summary>Stops delivering the targets a unit picks by itself.</summary>
        void UnwatchAcquire(unit unit);

        /// <summary>Whether a unit can fall asleep at night.</summary>
        bool CanSleep(unit unit);

        /// <summary>Lets a unit fall asleep at night, or wakes it for good.</summary>
        void SetSleep(unit unit, bool sleep);

        /// <summary>The game's string of an order id; "" for the few with none.</summary>
        string OrderName(int id);

        /// <summary>The number of inventory slots of a unit.</summary>
        int InventorySizeOf(unit unit);

        /// <summary>The item in a slot of a unit's inventory (0-based); null when the slot is empty.</summary>
        item ItemInSlot(unit unit, int slot);

        /// <summary>Gives a unit an item to pick up into its inventory, which the game counts as a pick-up; the game's answer.</summary>
        bool GiveItem(unit unit, item item);

        /// <summary>Makes a unit drop an item from its inventory, which the game counts as a drop.</summary>
        void DropItem(unit unit, item item);

        /// <summary>Whether a unit has an item in its inventory.</summary>
        bool CarriesItem(unit unit, item item);

        /// <summary>Whether an item is in a unit's inventory, its 3.0 bag or its equipment slots.</summary>
        bool IsItemHeld(item item);

        /// <summary>Whether an item is a powerup, one the game uses up as a unit picks it up (a tome, a rune): IsItemIdPowerup on its type id. Asking IsInBag or IsEquipped about one in its pick-up crashes the game (seen 12-03).</summary>
        bool IsPowerup(item item);

        /// <summary>Whether an item is in a unit's 3.0 bag, not its inventory or equipment slots.</summary>
        bool IsInBag(item item);

        /// <summary>Whether an item is in a unit's 3.0 equipment slots (IsItemEquipped).</summary>
        bool IsEquipped(item item);

        /// <summary>Puts an item into a unit's equipment slots (UnitEquipItem).</summary>
        void EquipItem(unit unit, item item);

        /// <summary>Takes an item out of a unit's equipment slots into its bag (UnitUnequipItem).</summary>
        void UnequipItem(unit unit, item item);

        /// <summary>The item in an equipment slot of a unit, from 0; null when it is empty.</summary>
        item? ItemInEquipmentSlot(unit unit, int slot);

        /// <summary>The item in a slot of a unit's 3.0 bag, from 0; null when it is empty.</summary>
        item? ItemInBagSlot(unit unit, int slot);

        /// <summary>The size of a unit's 3.0 bag (UnitExtendedInventorySize); 0 without one.</summary>
        int BagSizeOf(unit unit);

        /// <summary>The units within a radius of a place, as the game finds them, in a new list.</summary>
        List<unit> UnitsInRange(float x, float y, float radius);

        /// <summary>The units within a radius of a place, as the game finds them, into a list the caller keeps, cleared first.</summary>
        void UnitsInRange(float x, float y, float radius, List<unit> into);

        /// <summary>The area of an ability a unit has, at its level; 0 when it has none.</summary>
        float AbilityArea(unit unit, int abilityId);

        /// <summary>Takes the range, mana and cooldown off a unit's own copy of an ability at a level, so a dummy casts it anywhere at once (seen 11-03): range 99999, mana 0, cooldown 0.</summary>
        void FreeCasting(unit unit, int abilityId, int level);

        /// <summary>The longer of an ability's normal and hero duration at a level, on a unit's copy.</summary>
        float SpellLasts(unit unit, int abilityId, int level);

        /// <summary>An ability's duration at a level, on a unit's copy, for a target that is a hero (the hero duration) or not (the normal one).</summary>
        float SpellLastsOn(unit unit, int abilityId, int level, bool hero);

        /// <summary>The missile speed of a unit's copy of an ability; 0 for one with no missile.</summary>
        int ProjectileSpeedOf(unit unit, int abilityId);

        /// <summary>How many of a research's levels, or of a unit type, a player has: GetPlayerTechCount, counting all.</summary>
        int TechCount(player player, int techId);

        /// <summary>Whether a player sees a unit, so that a unit of the player's may target it.</summary>
        bool Sees(player player, unit unit);

        /// <summary>Starts a patch of vision for a player over a place, as small as lets a unit there be targeted (128 was seen, 11-03).</summary>
        fogmodifier SeeAround(player player, float x, float y);

        /// <summary>Stops and ends a patch of vision.</summary>
        void StopSeeing(fogmodifier patch);

        /// <summary>Moves an item a unit holds into a slot of its inventory, swapping it with the item there, with no event; the game's answer.</summary>
        bool MoveItemToSlot(unit unit, item item, int slot);

        /// <summary>The number of charges of an item.</summary>
        int ChargesOf(item item);

        /// <summary>Sets the number of charges of an item.</summary>
        void SetCharges(item item, int charges);

        /// <summary>The player that owns an item.</summary>
        player ItemOwnerOf(item item);

        /// <summary>Sets the player that owns an item, leaving the item's colour as it is.</summary>
        void SetItemOwner(item item, player player);

        /// <summary>The x of an item.</summary>
        float ItemX(item item);

        /// <summary>The y of an item.</summary>
        float ItemY(item item);

        /// <summary>Moves an item to a place.</summary>
        void MoveItem(item item, float x, float y);

        /// <summary>Makes an effect of a model at a place, on the ground there.</summary>
        effect MakeEffect(string model, float x, float y);

        /// <summary>Makes an effect of a model on a unit, at an attachment point of its model; it follows the unit.</summary>
        effect MakeEffectOn(string model, unit unit, string point);

        /// <summary>Moves an effect to a place and an absolute height.</summary>
        void PlaceEffect(effect fx, float x, float y, float z);

        /// <summary>Turns an effect: yaw, pitch and roll in radians.</summary>
        void TurnEffect(effect fx, float yaw, float pitch, float roll);

        /// <summary>Scales an effect on all three axes.</summary>
        void ScaleEffect(effect fx, float scale);

        /// <summary>Tints an effect: red, green and blue, and its alpha, each 0 to 255.</summary>
        void TintEffect(effect fx, int red, int green, int blue, int alpha);

        /// <summary>Draws an effect's team-coloured parts in a player's colour.</summary>
        void SetEffectTeamColor(effect fx, player player);

        /// <summary>Plays an animation of an effect by name, or queues it after the one playing.</summary>
        void AnimateEffect(effect fx, string name, bool queued);

        /// <summary>Plays an animation of an effect by its kind, the game's number for it (AnimationType).</summary>
        void AnimateEffectByType(effect fx, int type);

        /// <summary>Adds a sub-animation to an effect, or removes it, by the game's number for it (SubAnimation).</summary>
        void SetEffectSubAnimation(effect fx, int subAnimation, bool on);

        /// <summary>Removes every sub-animation of an effect.</summary>
        void ClearEffectSubAnimations(effect fx);

        /// <summary>Sets the speed of an effect's animations; 1 is the model's own.</summary>
        void SetEffectSpeed(effect fx, float speed);

        /// <summary>Ends an effect: with its death animation when asked, else at once.</summary>
        void EndEffect(effect fx, bool playDeath);

        /// <summary>The ground's height at a place, on this machine: it only places what is drawn.</summary>
        float GroundZ(float x, float y);

        /// <summary>The world's bounds, the map's edges included: left, bottom, right and top.</summary>
        float[] WorldBounds();

        /// <summary>Makes a weather effect of a four-letter id over a rect, off until shown.</summary>
        weathereffect MakeWeather(string kind, float left, float bottom, float right, float top);

        /// <summary>Turns a weather effect on or off, on this machine.</summary>
        void ShowWeather(weathereffect weather, bool shown);

        /// <summary>Removes a weather effect.</summary>
        void EndWeather(weathereffect weather);

        /// <summary>Draws a lightning of a code between two points, each at an absolute height.</summary>
        lightning MakeLightning(string kind, float x1, float y1, float z1, float x2, float y2, float z2);

        /// <summary>Moves a lightning's two ends.</summary>
        void MoveBolt(lightning bolt, float x1, float y1, float z1, float x2, float y2, float z2);

        /// <summary>Removes a lightning.</summary>
        void EndLightning(lightning bolt);

        /// <summary>Starts a fog modifier of a player over a circle: state 0 visible, 1 fogged, 2 masked; shared with the allies who share the player's vision.</summary>
        fogmodifier MakeVision(player player, int state, float x, float y, float radius, bool overUnits);

        /// <summary>Starts a fog modifier of a player over a rect, as MakeVision.</summary>
        fogmodifier MakeVisionRect(player player, int state, float left, float bottom, float right, float top, bool overUnits);

        /// <summary>Stops and ends a fog modifier.</summary>
        void EndVision(fogmodifier vision);

        /// <summary>Whether the fog of war is on.</summary>
        bool IsFogOn();

        /// <summary>Turns the fog of war on or off, for every player.</summary>
        void SetFogOn(bool on);

        /// <summary>Whether the black mask is on.</summary>
        bool IsBlackMaskOn();

        /// <summary>Turns the black mask on or off, for every player.</summary>
        void SetBlackMaskOn(bool on);

        /// <summary>Pings the minimap on this machine: a colour of 0-255 parts, flashy or not.</summary>
        void Ping(float x, float y, float seconds, int red, int green, int blue, bool flashy);

        /// <summary>Pans a player's camera to a place at the game's own glide (PanCameraTo), on that player's machine only.</summary>
        void PanCamera(player p, float x, float y);

        /// <summary>Pans a player's camera to a place over some seconds (PanCameraToTimed), on that player's machine only; 0 is at once.</summary>
        void PanCameraTimed(player p, float x, float y, float seconds);

        /// <summary>Makes a minimap icon of a model at a place, coloured, shown over the black mask.</summary>
        minimapicon MakeIcon(string path, float x, float y, int red, int green, int blue);

        /// <summary>Makes a minimap icon of a model on a unit, which it follows, as MakeIcon.</summary>
        minimapicon MakeIconOn(string path, unit unit, int red, int green, int blue);

        /// <summary>Shows or hides a minimap icon, on this machine.</summary>
        void ShowIcon(minimapicon icon, bool shown);

        /// <summary>Removes a minimap icon.</summary>
        void EndIcon(minimapicon icon);

        /// <summary>Makes a floating text that stays until it is ended: CreateTextTag, made permanent so the game never frees it (and gives its id to another).</summary>
        texttag MakeText();

        /// <summary>Sets a text's words and its height in the game's units (World Editor's size * 0.023 / 10).</summary>
        void WriteText(texttag text, string words, float height);

        /// <summary>Puts a text at a place, its height above the ground there.</summary>
        void PlaceText(texttag text, float x, float y, float height);

        /// <summary>Puts a text over a unit, its height above the unit's health bar; it does not follow the unit.</summary>
        void PlaceTextOver(texttag text, unit unit, float height);

        /// <summary>Colours a text: red, green and blue, and its alpha, each 0 to 255.</summary>
        void ColorText(texttag text, int red, int green, int blue, int alpha);

        /// <summary>Moves a text on by itself, in the game's units (Blizzard.j's speed * 0.071 / 128 a second).</summary>
        void DriftText(texttag text, float xVelocity, float yVelocity);

        /// <summary>Shows or hides a text on this machine.</summary>
        void ShowText(texttag text, bool shown);

        /// <summary>Ends a text: DestroyTextTag.</summary>
        void EndText(texttag text);

        /// <summary>Whether the player at this machine sees a unit.</summary>
        bool LocalSees(unit unit);

        /// <summary>Makes a sound of a file, looping or not, 3D or not; it does not play yet.</summary>
        sound MakeSound(string path, bool looping, bool is3D);

        /// <summary>Puts a 3D sound at a place and a height.</summary>
        void PlaceSound(sound sound, float x, float y, float z);

        /// <summary>Puts a 3D sound on a unit, which it follows.</summary>
        void PutSoundOn(sound sound, unit unit);

        /// <summary>Sets a sound's volume, 0 to 127.</summary>
        void SetLoudness(sound sound, int volume);

        /// <summary>Starts a sound.</summary>
        void StartPlaying(sound sound);

        /// <summary>Lets the game free a sound when it has played.</summary>
        void FreeWhenDone(sound sound);

        /// <summary>Stops a sound at once and lets the game free it.</summary>
        void StopPlaying(sound sound);

        /// <summary>Plays one file of music on this machine now, and makes it the map's music, which the game goes back to.</summary>
        void StartMusic(string path);

        /// <summary>Plays one of the game's own music labels, such as "Music", on this machine now, and makes it the map's music: the game plays and shuffles its own playlist for the label.</summary>
        void StartMusicLabel(string label);

        /// <summary>Stops the music on this machine, fading or at once, and leaves the map with no music to go back to.</summary>
        void StopAllMusic(bool fadeOut);

        /// <summary>A file's length in milliseconds as this machine reads it; 0 when the game has no such file.</summary>
        int MusicLength(string path);

        /// <summary>Sets the music's volume on this machine, 0 to 127.</summary>
        void SetMusicLoudness(int volume);

        /// <summary>Makes a quest in the log (F9), disabled until shown.</summary>
        quest MakeQuest();

        /// <summary>Sets a quest's title, description and icon.</summary>
        void WriteQuest(quest quest, string title, string description, string icon);

        /// <summary>Sets whether a quest is a main quest (required), discovered, completed and failed.</summary>
        void SetQuestState(quest quest, bool main, bool discovered, bool completed, bool failed);

        /// <summary>Shows or hides a quest in the log on this machine.</summary>
        void ShowQuest(quest quest, bool shown);

        /// <summary>Takes a quest out of the log: DestroyQuest.</summary>
        void EndQuest(quest quest);

        /// <summary>Adds a requirement to a quest.</summary>
        questitem MakeRequirement(quest quest);

        /// <summary>Sets a requirement's text and whether it is done.</summary>
        void SetRequirement(questitem requirement, string text, bool done);

        /// <summary>On this machine: shows a quest message's lines, plays its sound and flashes the quest button, as QuestMessageBJ does.</summary>
        void QuestNews(QuestNews kind, string text);

        /// <summary>Listens for a person's Esc: the game's skip-cinematic event, which comes on every press.</summary>
        void ListenEsc(player player);

        /// <summary>On this machine: hides the HUD behind the letterbox, or shows it again, over the seconds.</summary>
        void Letterbox(bool on, float seconds);

        /// <summary>On this machine: lets the player give orders and move the camera, or not, and shows the cursor or not.</summary>
        void UserControl(bool on);

        /// <summary>On this machine: lowers the game's sounds as cinematic mode does, or puts them back.</summary>
        void CinematicSounds(bool on);

        /// <summary>On this machine: clears the lines printed on the screen.</summary>
        void ClearMessages();

        /// <summary>On this machine: shows a speaker's talking portrait, name and line for the seconds, the portrait talking for talkSeconds.</summary>
        void ShowScene(int unitTypeId, int playerColor, string name, string text, float seconds, float talkSeconds);

        /// <summary>On this machine: ends the speaker's portrait and line at once.</summary>
        void EndScene();

        /// <summary>On this machine: marks a unit that talks with a red flash and pings the minimap at it.</summary>
        void MarkSpeaker(unit unit, float x, float y);

        /// <summary>On this machine: covers the screen with a colour, its alpha going from one value to another (0 to 255) over the seconds.</summary>
        void ScreenFilter(int red, int green, int blue, int fromAlpha, int toAlpha, float seconds);

        /// <summary>On this machine: takes the screen's colour cover away.</summary>
        void EndScreenFilter();

        /// <summary>On this machine: hides the game's HUD, or shows it (BlzHideOriginFrames).</summary>
        void HideOriginFrames(bool hidden);

        /// <summary>Makes a multiboard, not displayed.</summary>
        multiboard MakeBoard();

        /// <summary>Sets a multiboard's rows and columns.</summary>
        void SizeBoard(multiboard board, int rows, int columns);

        /// <summary>Sets a multiboard's title.</summary>
        void TitleBoard(multiboard board, string title);

        /// <summary>Writes a cell: its text, its icon (none when empty, with no eye icon), its text's colour and its width.</summary>
        void WriteCell(multiboard board, int row, int column, string text, string icon, Color color, float width);

        /// <summary>On this machine: displays a multiboard or hides it.</summary>
        void DisplayBoard(multiboard board, bool shown);

        /// <summary>Destroys a multiboard.</summary>
        void EndBoard(multiboard board);

        /// <summary>On this machine: whether the game's tooltip for a button shows.</summary>
        bool TooltipShown();

        /// <summary>Makes a leaderboard, not displayed.</summary>
        leaderboard MakeLeaderboard();

        /// <summary>Sets a leaderboard's title and rows, row n keyed to slot n (a slot never has two), sorted by value, highest first, and sized to them.</summary>
        void WriteLeaderboard(leaderboard board, string title, List<string> labels, List<int> values);

        /// <summary>Makes a leaderboard a player's: PlayerSetLeaderboard, on every machine.</summary>
        void GiveLeaderboard(player player, leaderboard board);

        /// <summary>On this machine: displays a leaderboard or hides it.</summary>
        void DisplayLeaderboard(leaderboard board, bool shown);

        /// <summary>Destroys a leaderboard.</summary>
        void EndLeaderboard(leaderboard board);

        /// <summary>Makes a dialog with its message.</summary>
        dialog MakeDialog(string message);

        /// <summary>Adds a button, whose click runs clicked with the clicking player, a synced event.</summary>
        void AddDialogButton(dialog dialog, string text, int hotkey, System.Action<player> clicked);

        /// <summary>Shows a dialog to a player or hides it from them: DialogDisplay, on every machine.</summary>
        void DisplayDialog(player player, dialog dialog, bool shown);

        /// <summary>Destroys a dialog and its buttons' triggers.</summary>
        void EndDialog(dialog dialog);

        /// <summary>Makes a timer window on a native timer of its own, not started and not displayed: CreateTimer and CreateTimerDialog.</summary>
        timerdialog MakeTimerWindow();

        /// <summary>Starts the window's timer, once, at the seconds: TimerStart, with no callback, which the window counts down from.</summary>
        void CountTimerWindow(timerdialog window, float seconds);

        /// <summary>The seconds the window's timer has left: TimerGetRemaining.</summary>
        float TimerWindowLeft(timerdialog window);

        /// <summary>Sets a timer window's title.</summary>
        void TitleTimerWindow(timerdialog window, string title);

        /// <summary>Sets the colour of a timer window's title, or of its time.</summary>
        void ColorTimerWindow(timerdialog window, bool title, Color color);

        /// <summary>On this machine: displays a timer window or hides it.</summary>
        void DisplayTimerWindow(timerdialog window, bool shown);

        /// <summary>Destroys a timer window and its native timer.</summary>
        void EndTimerWindow(timerdialog window);

        /// <summary>Whether a unit is in a transport: IsUnitLoaded.</summary>
        bool IsLoaded(unit unit);

        /// <summary>The Cargo Capacity of the unit's cargo hold, the first of its abilities that has one; 0 for a unit with none.</summary>
        int CargoCapacity(unit unit);

        /// <summary>Sets the Cargo Capacity of the unit's cargo hold, for this unit alone; nothing for a unit with none.</summary>
        void SetCargoCapacity(unit unit, int capacity);

        /// <summary>A whole number from low to high, both included, from the game's random numbers, which every machine shares.</summary>
        int RandomBetween(int low, int high);

        /// <summary>A real number from the game's random numbers, which every machine shares: GetRandomReal(low, high), one draw.</summary>
        float RandomRealBetween(float low, float high);

        /// <summary>A placed unit the script made, by World Editor's name for it without <c>gg_unit_</c>; null when there is none.</summary>
        unit? PlacedUnit(string name);

        /// <summary>A placed item the script made, by World Editor's name for it without <c>gg_item_</c>; null when there is none.</summary>
        item? PlacedItem(string name);

        /// <summary>Adds the placed destructables the build wrote for Destructable.Named, in its order: each one's World Editor name without <c>gg_dest_</c>, its type and its place in war3map.doo.</summary>
        void ReadPlacedDestructables(List<string> names, List<int> types, List<float> xs, List<float> ys);

        /// <summary>A sound of the map's Sound Editor, by its name without <c>gg_snd_</c>; null when there is none.</summary>
        sound? PlacedSound(string name);

        /// <summary>StopSound, not freed, faded as the sound's settings say.</summary>
        void StopPlacedSound(sound sound);

        /// <summary>The tile at the corner nearest a point, its four-letter id as a number (GetTerrainType).</summary>
        int TileAt(float x, float y);

        /// <summary>The variation of the tile at the corner nearest a point (GetTerrainVariance).</summary>
        int TileVariationAt(float x, float y);

        /// <summary>Paints tile corners around the corner nearest a point (SetTerrainType): area 1 the one corner, area n those within n - 1 corners of it; shape 0 a circle, 1 a square. A variation of -1 is any.</summary>
        void PaintTiles(float x, float y, int tile, int variation, int area, int shape);

        /// <summary>Makes a sound ahead from a file, a sound-table label and a length in milliseconds, as World Editor's InitSounds does (CreateSound, SetSoundParamsFromLabel, SetSoundDuration); it does not play yet and is not freed when done, so it plays again.</summary>
        sound MakeLabelledSound(string path, string label, int milliseconds, bool is3D);

        /// <summary>Sets a lightning's colour and alpha, each 0 to 1 (SetLightningColor), on this machine; whether the game took it.</summary>
        bool ColourBolt(lightning bolt, float red, float green, float blue, float alpha);

        /// <summary>Makes a ground image of a texture by its bottom-left corner and size, of an image type (CreateImage); the game makes it hidden; a size of 0 makes one (seen 12-11), and a texture it cannot read makes one with no handle id (-1) that draws nothing.</summary>
        image MakeImage(string file, float left, float bottom, float width, float height, int layer);

        /// <summary>Moves an image's bottom-left corner (SetImagePosition), at height 0.</summary>
        void PlaceImage(image image, float left, float bottom);

        /// <summary>Shows or hides an image, on this machine (ShowImage).</summary>
        void ImageShown(image image, bool shown);

        /// <summary>Colours an image, each part 0 to 255, alpha 255 solid (SetImageColor).</summary>
        void ColourImage(image image, int red, int green, int blue, int alpha);

        /// <summary>Sets an image's type (SetImageType).</summary>
        void SetImageLayer(image image, int layer);

        /// <summary>Sets whether an image is drawn out of the camera's sight too (SetImageRenderAlways).</summary>
        void ImageRenderAlways(image image, bool always);

        /// <summary>Sets whether an image is drawn above the water, with no water alpha (SetImageAboveWater).</summary>
        void ImageAboveWater(image image, bool above);

        /// <summary>Destroys an image (DestroyImage).</summary>
        void EndImage(image image);

        /// <summary>Opens a game cache by its file name (InitGameCache); every call makes a new handle, and a game holds at most 255.</summary>
        gamecache CacheOpen(string file);

        /// <summary>Stores a whole number under a mission and a key.</summary>
        void CacheStoreInteger(gamecache cache, string mission, string key, int value);

        /// <summary>Stores a real number under a mission and a key.</summary>
        void CacheStoreReal(gamecache cache, string mission, string key, float value);

        /// <summary>Stores a true or false under a mission and a key.</summary>
        void CacheStoreBoolean(gamecache cache, string mission, string key, bool value);

        /// <summary>Stores a text under a mission and a key.</summary>
        void CacheStoreString(gamecache cache, string mission, string key, string value);

        /// <summary>The whole number stored under a mission and a key; 0 when none.</summary>
        int CacheGetInteger(gamecache cache, string mission, string key);

        /// <summary>The real number stored under a mission and a key; 0 when none.</summary>
        float CacheGetReal(gamecache cache, string mission, string key);

        /// <summary>The true or false stored under a mission and a key; false when none.</summary>
        bool CacheGetBoolean(gamecache cache, string mission, string key);

        /// <summary>The text stored under a mission and a key; empty when none.</summary>
        string CacheGetString(gamecache cache, string mission, string key);

        /// <summary>Whether a value of a kind is stored under a mission and a key.</summary>
        bool CacheHas(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Sends the value of a kind this machine holds under a mission and a key to every machine (SyncStored*): the replay records it.</summary>
        void CacheSync(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Forgets the value of a kind under a mission and a key.</summary>
        void CacheFlush(gamecache cache, string mission, string key, CacheKind kind);

        /// <summary>Forgets every value of a mission.</summary>
        void CacheFlushMission(gamecache cache, string mission);

        /// <summary>Forgets every value of the cache.</summary>
        void CacheFlushAll(gamecache cache);

        /// <summary>Writes the cache to its file (SaveGameCache); false when the game could not.</summary>
        bool CacheSave(gamecache cache);
    }
}
