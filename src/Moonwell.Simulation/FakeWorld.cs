using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake game a case runs against: it records what the runtime asks of it and moves time by hand.</summary>
    public sealed partial class FakeWorld : IWorld
    {
        /// <summary>Game seconds since the world was made.</summary>
        public float Time;

        /// <summary>The absolute time of the pending wake request; null when there is none.</summary>
        public float? WakeAt;

        /// <summary>
        /// How many seconds after the time asked for Advance delivers each wake; 0, the default, delivers it on time. The game wakes a
        /// timer at a frame, not at the exact time asked for: timers were seen running 0.0001 s off, and the time of slow frames is
        /// made up later in bursts.
        /// </summary>
        public float WakeLate;

        /// <summary>The slot of the player at this machine.</summary>
        public int LocalSlot;

        /// <summary>Added to LocalSlot: the twin run sets it to 1 to run a case again as the next player's machine, whatever slot the case sets.</summary>
        public static int MachineShift;

        /// <summary>The slots the game gives the neutral players.</summary>
        public int NeutralAggressive = 24, NeutralVictim = 25, NeutralExtra = 26, NeutralPassive = 27;

        /// <summary>The lines printed on the screen.</summary>
        public List<string> Printed = new List<string>();

        /// <summary>The slot of each line printed to a player, -1 for a line printed to everyone.</summary>
        public List<int> PrintedSlots = new List<int>();

        /// <summary>The facing the last unit made by SpawnUnit was given.</summary>
        public float LastFacing;

        /// <summary>Each line printed to a player or to everyone.</summary>
        public List<string> PrintedTexts = new List<string>();

        /// <summary>The seconds of each line printed to a player or to everyone; below 0 for the game's own time.</summary>
        public List<float> PrintedSeconds = new List<float>();

        /// <summary>The lines appended to the log.</summary>
        public List<string> Logged = new List<string>();

        /// <summary>The damage the runtime asked the game to deal: the amount (whole), attack, ranged, and the game's attack, damage and weapon numbers.</summary>
        public List<string> Dealt = new List<string>();

        /// <summary>The damage the runtime dealt to destructables: the game's numbers, as in Dealt.</summary>
        public List<string> DealtToDestructables = new List<string>();

        /// <summary>The unit each damage to a destructable came from.</summary>
        public List<unit> DealtToDestructableSources = new List<unit>();

        /// <summary>The destructable each damage to a destructable went to.</summary>
        public List<destructable> DealtToDestructableTargets = new List<destructable>();

        /// <summary>The type ids SpawnUnit and SpawnItem make nothing of, as the game for an id it has no object for.</summary>
        public List<int> Unmakeable = new List<int>();

        /// <summary>Whether the game deals no damage the runtime asks for, as for a target that cannot take it.</summary>
        public bool RefuseDamage;

        /// <summary>When set, a unit the runtime removes keeps reading its type id, as the game's does for a unit removed and then killed in the same callback (game facts, 11-06): for a case where the game never shows a removal.</summary>
        public bool RemovedUnitsStay;

        /// <summary>The spell-immune units: a hit of a magic damage type, or of attack type magic, fires no damage event and takes no life, though the game answers true (seen 10-31).</summary>
        public HashSet<unit> SpellImmune = new HashSet<unit>();

        /// <summary>The events the runtime asked to hear, once each.</summary>
        internal List<GameEvent> Listening = new List<GameEvent>();

        /// <summary>How many level events the world fired.</summary>
        public int LevelEvents;

        /// <summary>The destructables whose deaths the runtime asked to hear, once each.</summary>
        public List<destructable> Watched = new List<destructable>();

        /// <summary>The units the runtime removed.</summary>
        public List<unit> RemovedUnits = new List<unit>();

        /// <summary>The items the runtime removed.</summary>
        public List<item> RemovedItems = new List<item>();

        /// <summary>The destructables the runtime removed.</summary>
        public List<destructable> RemovedDestructables = new List<destructable>();

        /// <summary>The ability calls, as "add 42", "hide 42" or "remove 42", with the ability id in decimal.</summary>
        public List<string> AbilityCalls = new List<string>();

        /// <summary>The units UnitsInWorld returns.</summary>
        public List<unit> PlacedUnits = new List<unit>();

        /// <summary>The items ItemsInWorld returns.</summary>
        public List<item> PlacedItems = new List<item>();

        /// <summary>The destructables DestructablesInWorld returns.</summary>
        public List<destructable> PlacedDestructables = new List<destructable>();

        /// <summary>The destructable types IsTreeType answers true for; none unless a test adds them.</summary>
        public List<int> TreeTypes = new List<int>();

        /// <summary>How many times DestructablesInRect was called.</summary>
        public int RectSearches;

        /// <summary>Each destructable the world made, in the order made, which DestructablesInRect lists from.</summary>
        private readonly List<destructable> madeDestructables = new List<destructable>();

        /// <summary>The type id of each unit the world made.</summary>
        private readonly Dictionary<unit, int> unitTypes = new Dictionary<unit, int>();

        /// <summary>Each unit the world made, in the order made.</summary>
        private readonly List<unit> madeUnits = new List<unit>();

        /// <summary>The slot of the player that owns each unit the world made.</summary>
        private readonly Dictionary<unit, int> unitSlots = new Dictionary<unit, int>();

        /// <summary>The units whose owner reads null, as a unit the game removed a while ago does.</summary>
        private readonly HashSet<unit> ownerless = new HashSet<unit>();

        /// <summary>Whether each unit the world made is a hero.</summary>
        private readonly Dictionary<unit, bool> heroes = new Dictionary<unit, bool>();

        /// <summary>The units made illusions.</summary>
        private readonly HashSet<unit> illusions = new HashSet<unit>();

        /// <summary>The abilities code gave each unit, which a morph takes away unless they are permanent.</summary>
        private readonly Dictionary<unit, List<int>> addedAbilities = new Dictionary<unit, List<int>>();

        /// <summary>The abilities made permanent on each unit.</summary>
        private readonly Dictionary<unit, HashSet<int>> permanentAbilities = new Dictionary<unit, HashSet<int>>();

        /// <summary>The ability levels of each unit, keyed by ability id.</summary>
        private readonly Dictionary<unit, Dictionary<int, int>> abilityLevels = new Dictionary<unit, Dictionary<int, int>>();

        /// <summary>The number of levels of each ability given one; an ability not given one has no last level.</summary>
        private readonly Dictionary<int, int> levelCounts = new Dictionary<int, int>();

        /// <summary>The abilities that are hero skills.</summary>
        private readonly HashSet<int> heroAbilities = new HashSet<int>();

        /// <summary>The type id of each item the world made.</summary>
        private readonly Dictionary<item, int> itemTypes = new Dictionary<item, int>();

        /// <summary>The type id of each destructable the world made.</summary>
        private readonly Dictionary<destructable, int> destructableTypes = new Dictionary<destructable, int>();

        /// <summary>Where PlaceDestructable put each destructable; one not placed stands at (100, -50).</summary>
        private readonly Dictionary<destructable, float[]> destructablePlaces = new Dictionary<destructable, float[]>();

        /// <summary>The life of each destructable whose life has changed; one not here has DestructableLifeAtStart.</summary>
        private readonly Dictionary<destructable, float> destructableLives = new Dictionary<destructable, float>();

        /// <summary>The most life of each destructable whose most has changed; one not here has DestructableLifeAtStart.</summary>
        private readonly Dictionary<destructable, float> destructableMaxLives = new Dictionary<destructable, float>();

        /// <summary>The life and most life every destructable starts with, a Lordaeron tree's (LTlt).</summary>
        public float DestructableLifeAtStart = 50f;

        /// <summary>The destructables the runtime asked the game to make, in turn, null types included.</summary>
        public List<DestructableSpawn> DestructableSpawns = new List<DestructableSpawn>();

        /// <summary>The life each restore asked for, in turn, a living destructable's included.</summary>
        public List<float> RestoredLives = new List<float>();

        /// <summary>Whether each restore asked for the birth animation, in turn.</summary>
        public List<bool> RestoredBirths = new List<bool>();

        /// <summary>The calls that changed a unit's place or facing, as "move", "place", "turn" or "face-now".</summary>
        public List<string> UnitCalls = new List<string>();

        /// <summary>How many times a unit's life, mana, place or facing was read or set after the game had removed it, which the runtime must never do.</summary>
        public int GoneCalls;

        /// <summary>The facing each unit was last ordered to turn to; its own facing does not change by it, since turning takes time.</summary>
        public Dictionary<unit, float> TurnTargets = new Dictionary<unit, float>();

        /// <summary>How many times the runtime asked the game to kill a unit.</summary>
        public int KillCalls;

        /// <summary>The units that are paused.</summary>
        public List<unit> PausedUnits = new List<unit>();

        /// <summary>How many times a unit's scale was set.</summary>
        public int ScaleCalls;

        /// <summary>The red, green, blue and alpha each unit was last tinted with.</summary>
        public Dictionary<unit, int[]> Tints = new Dictionary<unit, int[]>();
        public Dictionary<unit, int> TeamColors = new Dictionary<unit, int>();

        /// <summary>What was asked of each unit's animations, in order: "play attack", "queue stand", "index 3", "speed 0.5", "tag defend", "untag defend".</summary>
        public Dictionary<unit, List<string>> UnitAnimations = new Dictionary<unit, List<string>>();

        /// <summary>The units hidden; a test adds one to stand for ShowUnit(false).</summary>
        public List<unit> HiddenUnits = new List<unit>();

        /// <summary>What the local machine was asked to do to its selection, in order: "select", "deselect" or "clear", with the slot asked for ("0 select"); another player's ask changes nothing here, as in the game.</summary>
        public List<string> SelectionCalls = new List<string>();

        /// <summary>The drops of units the runtime removed (RemoveUnit): the game fires them after the call (seen 10-21), so they wait for the next Advance. The items are removed with the unit.</summary>
        private readonly List<KeyValuePair<unit, item>> pendingDrops = new List<KeyValuePair<unit, item>>();

        /// <summary>The units removed by the runtime in this frame, which still read as they were until the next Advance.</summary>
        private readonly List<unit> pendingRemovals = new List<unit>();

        /// <summary>The units the game has removed but whose handles still answer: every number reads 0, as the game gives in the quarter second before the sweep.</summary>
        private readonly HashSet<unit> vanishedUnits = new HashSet<unit>();

        /// <summary>The items the game has removed but whose handles still answer: every number reads 0.</summary>
        private readonly HashSet<item> vanishedItems = new HashSet<item>();

        /// <summary>The units whose type flies (UNIT_TYPE_FLYING).</summary>
        private readonly HashSet<unit> flyers = new HashSet<unit>();

        /// <summary>The units that have been given the Amrf ability.</summary>
        private readonly HashSet<unit> crowFormed = new HashSet<unit>();

        /// <summary>The units that can show a fly height: those whose type flies and those that had Amrf added and removed.</summary>
        private readonly HashSet<unit> floaters = new HashSet<unit>();

        /// <summary>The units that have been killed.</summary>
        private readonly HashSet<unit> dead = new HashSet<unit>();

        /// <summary>The level of each unit, 1 until set.</summary>
        private readonly Dictionary<unit, int> levels = new Dictionary<unit, int>();

        /// <summary>The scale of each unit, 1 until set.</summary>
        private readonly Dictionary<unit, float> scales = new Dictionary<unit, float>();
        private readonly Dictionary<int, float> machineScales = new Dictionary<int, float>();

        /// <summary>The fly height of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> flyHeights = new Dictionary<unit, float>();

        /// <summary>The default fly height of each unit, 0 until set by MakeFlying.</summary>
        private readonly Dictionary<unit, float> defaultFlyHeights = new Dictionary<unit, float>();

        /// <summary>The last rate passed to SetFlyHeight.</summary>
        public float LastFlyRate;

        /// <summary>The orders given to units, as "immediate", "point" or "target", a space, and the order string; and the item uses, as "useitem", "useitem point" or "useitem target".</summary>
        public List<string> Orders = new List<string>();

        /// <summary>The unit that received each order in <see cref="Orders"/>, at the matching index.</summary>
        public List<unit> OrderUnits = new List<unit>();

        /// <summary>The x and y of each point order, in turn.</summary>
        public List<float> OrderPoints = new List<float>();

        /// <summary>The widget each target order was given on, in turn.</summary>
        public List<widget> OrderTargets = new List<widget>();

        /// <summary>What the game answers to an order.</summary>
        public bool OrderAnswer = true;

        /// <summary>The inventory calls that changed something, as "give" or "drop".</summary>
        public List<string> InventoryCalls = new List<string>();

        /// <summary>How many times a destructable's type id was read.</summary>
        public int DestructableTypeReads;

        /// <summary>How many times a slot of an inventory was read.</summary>
        public int ItemSlotReads;

        /// <summary>The calls that changed an item, as "charges 5", "owner 3 False" (slot and colour change) or "move".</summary>
        public List<string> ItemCalls = new List<string>();

        /// <summary>The charges of each item, 1 until set.</summary>
        private readonly Dictionary<item, int> itemCharges = new Dictionary<item, int>();

        /// <summary>The player slot of each item, 0 until set.</summary>
        private readonly Dictionary<item, int> itemSlots = new Dictionary<item, int>();

        /// <summary>The x and y of each item, 0 until placed.</summary>
        private readonly Dictionary<item, float[]> itemPlaces = new Dictionary<item, float[]>();

        /// <summary>The items in each unit's slots; null for an empty slot.</summary>
        private readonly Dictionary<unit, item[]> inventories = new Dictionary<unit, item[]>();

        /// <summary>The number of inventory slots of each unit, 6 until set.</summary>
        private readonly Dictionary<unit, int> inventorySizes = new Dictionary<unit, int>();

        /// <summary>The life of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> lives = new Dictionary<unit, float>();

        /// <summary>The most life of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> maxLives = new Dictionary<unit, float>();

        /// <summary>The mana of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> manas = new Dictionary<unit, float>();

        /// <summary>The most mana of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> maxManas = new Dictionary<unit, float>();

        /// <summary>The x of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> unitXs = new Dictionary<unit, float>();

        /// <summary>The y of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> unitYs = new Dictionary<unit, float>();

        /// <summary>The facing of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> facings = new Dictionary<unit, float>();

        /// <summary>The player made for each slot, once it is asked for.</summary>
        private readonly Dictionary<int, player> players = new Dictionary<int, player>();

        /// <summary>The upgrade levels of each player slot, keyed by slot and then by upgrade id.</summary>
        private readonly Dictionary<int, Dictionary<int, int>> upgradeLevels = new Dictionary<int, Dictionary<int, int>>();

        /// <summary>The x of each player slot's start location, for the slots that have one set.</summary>
        private readonly Dictionary<int, float> startXs = new Dictionary<int, float>();

        /// <summary>The y of each player slot's start location, for the slots that have one set.</summary>
        private readonly Dictionary<int, float> startYs = new Dictionary<int, float>();

        /// <summary>The states set on players, by slot times 16 plus the state.</summary>
        private readonly Dictionary<int, int> states = new Dictionary<int, int>();

        /// <summary>The slot state of each slot SetSlot set.</summary>
        private readonly Dictionary<int, int> slotStates = new Dictionary<int, int>();

        /// <summary>Who controls each slot SetSlot set.</summary>
        private readonly Dictionary<int, int> controllers = new Dictionary<int, int>();

        /// <summary>The slot of each player made.</summary>
        private readonly Dictionary<player, int> slots = new Dictionary<player, int>();

        /// <summary>The names set for player slots.</summary>
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();

        /// <summary>The colours set for player slots.</summary>
        private readonly Dictionary<int, int> colors = new Dictionary<int, int>();

        private float hourOfDay;
        private float dayScale = 1.0f;
        private bool dayStopped;

        /// <summary>The teams set for player slots.</summary>
        private readonly Dictionary<int, int> teams = new Dictionary<int, int>();

        /// <summary>The races set for player slots.</summary>
        private readonly Dictionary<int, int> races = new Dictionary<int, int>();

        /// <summary>The alliances set, keyed by the source slot times 32 plus the other slot.</summary>
        private readonly Dictionary<int, int> alliances = new Dictionary<int, int>();

        /// <summary>The tech limits set, keyed by slot, then by type id.</summary>
        private readonly Dictionary<int, Dictionary<int, int>> techMaxes = new Dictionary<int, Dictionary<int, int>>();

        /// <summary>The declared values of each type, keyed by type id, then by field id, as the build's table gives them.</summary>
        private readonly Dictionary<int, Dictionary<string, object>> typeValues = new Dictionary<int, Dictionary<string, object>>();

        /// <summary>The name of each unit, "" until set.</summary>
        private readonly Dictionary<unit, string> unitNames = new Dictionary<unit, string>();

        private readonly Dictionary<int, string> unitIcons = new Dictionary<int, string>();

        private readonly Dictionary<int, string> objectNames = new Dictionary<int, string>();

        /// <summary>The proper name of each hero, "" until set.</summary>
        private readonly Dictionary<unit, string> properNames = new Dictionary<unit, string>();

        /// <summary>Whether a call on a unit or an item throws, for a case that checks the runtime makes none.</summary>
        public bool CallsThrow;

        /// <summary>What the runtime is given in place of a world, when set: the twin run sets it to an IWorld that writes down the runtime's calls and passes them on.</summary>
        public static Func<FakeWorld, object>? Around;

        /// <summary>Starts the runtime again on this world.</summary>
        public void Restart()
        {
            Runtime.Reset(Around != null ? (IWorld)Around(this) : this);
        }

        /// <summary>The world last installed, for a package's fake that follows it; null before the first.</summary>
        internal static FakeWorld? Latest;

        /// <summary>What a package's fake does as time moves, before the runtime's timers of that time; null for nothing.</summary>
        internal Action? Stepped;

        /// <summary>Makes a fresh world for one case and makes it the runtime's world; as the runtime does at its start, it listens for pick-ups and drops.</summary>
        public static FakeWorld Install()
        {
            var world = new FakeWorld();
            Latest = world;
            world.GameBuffs = new FakeGameBuffs(world);
            world.Dummies = new FakeDummies(world);
            world.Restart();
            RealClock.Wanted = false;
            // SetState tells every change of gold and lumber, which costs a fake world nothing, so GoldSpent and LumberSpent always count.
            Spending.Watched = true;
            Interactions.ResetSettings();
            // A world a Simulation made the interactions package's is let go, so no later case reads a world gone by.
            Interactions.native = null;
            Physics.ResetSettings();
            Physics.native = null;
            StatsSystem.ShowTexts = true;
#if !MOONWELL_LUA
            Stat.PutBackAsMade();
            // The base orders a simulation's register step gave the map's Channel classes belong to that game only.
            ObjectNumbers.ChannelOrders = new System.Collections.Generic.Dictionary<int, string>();
#endif
            Runtime.ListenForCarriers();
            return world;
        }

        /// <summary>Makes a unit with a type id, a slot and a hero flag, not placed in the world.</summary>
        public unit NewUnit(int typeId, int slot = 0, bool hero = false)
        {
            var created = new unit();
            madeUnits.Add(created);
            unitTypes[created] = typeId;
            unitSlots[created] = slot;
            heroes[created] = hero;
            return created;
        }

        /// <summary>Makes an item with a type id, not placed in the world.</summary>
        public item NewItem(int typeId)
        {
            var created = new item();
            itemTypes[created] = typeId;
            return created;
        }

        /// <summary>Makes a destructable with a type id, not placed in the world.</summary>
        public destructable NewDestructable(int typeId)
        {
            var created = new destructable();
            destructableTypes[created] = typeId;
            madeDestructables.Add(created);
            return created;
        }

        /// <summary>Puts a destructable at a place; one not placed stands at (100, -50).</summary>
        public void PlaceDestructable(destructable d, float x, float y)
        {
            destructablePlaces[d] = new float[] { x, y };
        }

        /// <summary>Makes a unit vanish the way the game does: its type id and its owner read 0 and null, and nothing is told.</summary>
        public void VanishUnit(unit u)
        {
            unitTypes[u] = 0;
            ownerless.Add(u);
            vanishedUnits.Add(u);
        }

        /// <summary>Changes a unit's type id on the same handle, as a morph does when its morph time is up and a building's upgrade when it finishes: the game tells of it by no event of its own (probe of 11-11), and the unit is read at once as an event that already shows the new type would read it, so a type reaction runs now when a map declares one. ChangeTypeQuietly leaves it to the sweep.</summary>
        public void MorphUnit(unit u, int typeId)
        {
            unitTypes[u] = typeId;
            TypeChanges.Note(KnownUnits.Find(u));
        }

        /// <summary>Changes a unit's type id on the same handle and tells nothing: Moonwell finds it at its next sweep, within a quarter of a second.</summary>
        public void ChangeTypeQuietly(unit u, int typeId)
        {
            unitTypes[u] = typeId;
        }

        /// <summary>A unit's morph through a spell, as the game gives it: the type is the new one when the spell's finish and end events fire, which are delivered when the runtime listens for spells.</summary>
        public void MorphBySpell(unit u, int typeId, int abilityId)
        {
            unitTypes[u] = typeId;
            if (Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellFinished(u, abilityId);
                Inbound.SpellEnded(u, abilityId);
            }
        }

        /// <summary>A building starts construction, as the game's construct start event: the construction reactions run when something listens for them.</summary>
        public void StartConstruction(unit building)
        {
            if (Listening.Contains(GameEvent.Construction))
            {
                Constructing.FromGame(building, Constructing.Started);
            }
        }

        /// <summary>A building's construction is cancelled, as the game's construct cancel event: the construction reactions run when something listens for them.</summary>
        public void CancelConstruction(unit building)
        {
            if (Listening.Contains(GameEvent.Construction))
            {
                Constructing.FromGame(building, Constructing.Cancelled);
            }
        }

        /// <summary>A unit starts an attack on another, as the game's attacked event, before any damage: the attack reactions run when something listens for them.</summary>
        public void StartAttack(unit attacker, unit target)
        {
            if (Listening.Contains(GameEvent.Attack))
            {
                Inbound.Attacked(attacker, target);
            }
        }

        /// <summary>A building starts training a unit type, as the game's train start event: the map's training reactions run when something listens for them.</summary>
        public void StartTraining(unit building, int typeId)
        {
            if (Listening.Contains(GameEvent.Train))
            {
                Constructing.TrainType(building, typeId, Constructing.Started);
            }
        }

        /// <summary>A building's training of a unit type is cancelled, as the game's train cancel event.</summary>
        public void CancelTraining(unit building, int typeId)
        {
            if (Listening.Contains(GameEvent.Train))
            {
                Constructing.TrainType(building, typeId, Constructing.Cancelled);
            }
        }

        /// <summary>A building finishes training a unit, as the game's train finish event: the unit has come into the game, and the training reactions run when something listens for them.</summary>
        public void FinishTraining(unit building, unit trained)
        {
            if (Listening.Contains(GameEvent.Train))
            {
                Constructing.Trained(building, trained);
            }
        }

        /// <summary>A building's construction finishes, as the game's construct finish event: the construction reactions run when something listens for them.</summary>
        public void FinishConstruction(unit building)
        {
            if (Listening.Contains(GameEvent.Construction))
            {
                Constructing.FromGame(building, Constructing.Finished);
            }
        }

        /// <summary>A building starts an upgrade of its own (a Town Hall to a Keep), as the game's upgrade start event: its type id is unchanged, and the upgrade reactions run when something listens for them.</summary>
        public void StartUpgrade(unit building)
        {
            if (Listening.Contains(GameEvent.Upgrade))
            {
                Upgrading.FromGame(building, Upgrading.Started);
            }
        }

        /// <summary>A building's upgrade is cancelled, as the game's upgrade cancel event: its type id is unchanged.</summary>
        public void CancelUpgrade(unit building)
        {
            if (Listening.Contains(GameEvent.Upgrade))
            {
                Upgrading.FromGame(building, Upgrading.Cancelled);
            }
        }

        /// <summary>A building's upgrade finishes, as the game's upgrade finish event: its type id is the new type first (MorphUnit), on the same handle.</summary>
        public void FinishUpgrade(unit building, int newTypeId)
        {
            unitTypes[building] = newTypeId;
            if (Listening.Contains(GameEvent.Upgrade))
            {
                Upgrading.FromGame(building, Upgrading.Finished);
            }
        }

        /// <summary>Makes an item vanish the way the game does: its type id reads 0 and nothing is told.</summary>
        public void VanishItem(item i)
        {
            itemTypes[i] = 0;
            vanishedItems.Add(i);
        }

        /// <summary>Makes a destructable vanish the way the game does: its type id reads 0 and nothing is told.</summary>
        public void VanishDestructable(destructable d)
        {
            destructableTypes[d] = 0;
        }

        /// <summary>Makes a unit one whose type flies: CanFly answers true and it shows a fly height at once.</summary>
        public void MakeFlying(unit u, float defaultHeight = 0.0f)
        {
            flyers.Add(u);
            floaters.Add(u);
            if (defaultHeight != 0.0f)
            {
                defaultFlyHeights[u] = defaultHeight;
                flyHeights[u] = defaultHeight;
            }
        }

        /// <summary>Whether the unit would be seen above the ground: its type flies, or Amrf was added and removed (seen 10-21: a ground unit's fly height reads back but shows only then), and a height is set.</summary>
        public bool Floats(unit u)
        {
            return (floaters.Contains(u) || AbilityLevel(u, CrowForm) > 0) && flyHeights.TryGetValue(u, out var height) && height != 0.0f;
        }

        /// <summary>Sets the level an ability has on a unit.</summary>
        public void SetAbilityLevel(unit u, int abilityId, int level)
        {
            if (!abilityLevels.TryGetValue(u, out var levels))
            {
                levels = new Dictionary<int, int>();
                abilityLevels[u] = levels;
            }

            levels[abilityId] = level;
            if (!givenOrders.TryGetValue(u, out var order))
            {
                order = new List<int>();
                givenOrders[u] = order;
            }

            if (!order.Contains(abilityId))
            {
                order.Add(abilityId);
            }
        }

        /// <summary>Gives an ability its number of levels, which ChangeAbilityLevel keeps a level within.</summary>
        public void SetLevelCount(int abilityId, int count)
        {
            levelCounts[abilityId] = count;
        }

        /// <summary>Makes an ability a hero skill.</summary>
        public void MarkHeroAbility(int abilityId)
        {
            heroAbilities.Add(abilityId);
        }

        /// <summary>Sets the level a player slot has of an upgrade.</summary>
        public void SetUpgradeLevel(int slot, int upgradeId, int level)
        {
            if (!upgradeLevels.TryGetValue(slot, out var levels))
            {
                levels = new Dictionary<int, int>();
                upgradeLevels[slot] = levels;
            }

            levels[upgradeId] = level;
        }

        /// <summary>Sets the race of a player slot.</summary>
        public void SetRace(int slot, Race race)
        {
            PlayerAt(slot);
            races[slot] = (int)race;
        }

        /// <summary>Sets the start location of a player slot.</summary>
        public void SetStart(int slot, float x, float y)
        {
            startXs[slot] = x;
            startYs[slot] = y;
        }

        /// <summary>Sets a declared value of a type, as the build's table holds it.</summary>
        public void SetTypeValue(int typeId, string field, object value)
        {
            if (!typeValues.TryGetValue(typeId, out var values))
            {
                values = new Dictionary<string, object>();
                typeValues[typeId] = values;
            }

            values[field] = value;
        }

        /// <summary>A declared value of a type; null when none was set.</summary>
        public object? TypeValue(int typeId, string field)
        {
            if (typeValues.TryGetValue(typeId, out var values) && values.TryGetValue(field, out var value))
            {
                return value;
            }

            return null;
        }

        /// <summary>Moves time forward by the seconds, calling Runtime.Wake at each wake request on the way, WakeLate after the time it asked for; time never goes back, so a wake that came late keeps its time. The frame of the last calls ends first, and again each time the time moves: the drops that waited for it fire, and the units removed in it read type id 0. The second wake in a row that would not move the time comes at the game's next tick instead (NextTick), as the game's own clock moves on.</summary>
        public void Advance(float seconds)
        {
            AdvanceTo(Time + seconds);
        }

        /// <summary>Moves time forward to a time of the world, as Advance does.</summary>
        internal void AdvanceTo(float target)
        {
            while (NextTimedEnd(target, out var expiring, out var end))
            {
                AdvanceCore(end > Time ? end : Time);
                timedEnds.Remove(expiring);
                TimedLives.Remove(expiring);
                if (!dead.Contains(expiring) && !RemovedUnits.Contains(expiring) && UnitTypeId(expiring) != 0)
                {
                    SlayUnit(expiring);
                }
            }

            AdvanceCore(target);
        }

        /// <summary>Moves time forward to a time of the world, running the wakes and the game buffs on the way; AdvanceTo ends the timed lives that run out first.</summary>
        private void AdvanceCore(float target)
        {
            RunDamageZero();
            DeliverPendingPlaces();
            DeliverPendingDrops();
            EndPendingRemovals();
            DeliverPendingSync();
            var standing = 0;
            while (true)
            {
                // A selection made by code reaches its events 0.1 s later, before a wake due at the same time.
                var wakeTime = WakeAt.HasValue ? WakeAt.Value + WakeLate : float.MaxValue;
                if (DeliverSelection(wakeTime < target ? wakeTime : target))
                {
                    continue;
                }

                if (!WakeAt.HasValue || WakeAt.Value + WakeLate > target + 0.001f)
                {
                    break;
                }

                var next = WakeAt.Value + WakeLate;
                standing = next <= Time ? standing + 1 : 0;
                if (standing >= 2)
                {
                    next = NextTick(Time);
                    standing = 0;
                    if (next > target + 0.001f)
                    {
                        break;
                    }
                }

                if (next > Time)
                {
                    DeliverPendingDrops();
                    EndPendingRemovals();
                }

                Time = next;
                WakeAt = null;
                GameBuffs.Step(Time);
                Stepped?.Invoke();
                Runtime.Wake();
                RunDamageZero();
            }

            if (target > Time)
            {
                DeliverPendingDrops();
                EndPendingRemovals();
                Time = target;
            }

            GameBuffs.Step(Time);
            Stepped?.Invoke();
        }

        /// <summary>
        /// The game's next tick after a time: 1/256 s later, or the smallest doubling of that which moves a time so late. In
        /// the game's Lua an addition drops what is below two float steps (game-facts, 10-27), so late in a game a short wake
        /// can ask for the time it is now again and again; the game's own clock still moves on, and a wake of 0 s comes at
        /// its next tick.
        /// </summary>
        private static float NextTick(float time)
        {
            var tick = 1.0f / 256.0f;
            while (time + tick <= time)
            {
                tick *= 2.0f;
            }

            return time + tick;
        }

        /// <summary>Makes the units removed in the frame that ends read as the game reads them from the next frame: a type id of 0, every number 0 and no owner (seen 10-17, 10-21).</summary>
        private void EndPendingRemovals()
        {
            if (RemovedUnitsStay)
            {
                pendingRemovals.Clear();
                return;
            }

            foreach (var removed in pendingRemovals)
            {
                VanishUnit(removed);
            }

            pendingRemovals.Clear();
        }

        /// <summary>Fires the drop events that waited for the end of the call that removed their unit, when they are listened for, and then removes the items with the unit.</summary>
        private void DeliverPendingDrops()
        {
            if (pendingDrops.Count == 0)
            {
                return;
            }

            var waiting = new List<KeyValuePair<unit, item>>(pendingDrops);
            pendingDrops.Clear();
            foreach (var drop in waiting)
            {
                if (Listening.Contains(GameEvent.Drop))
                {
                    Inbound.Dropped(drop.Key, drop.Value);
                }

                VanishItem(drop.Value);
            }
        }

        /// <summary>The game buffs, spell hits and auras of this world (<see cref="FakeGameBuffs"/>); Install makes it.</summary>
        public FakeGameBuffs GameBuffs = null!;

        /// <summary>The spells dummies cast in this world, and what the runtime sets and reads of them (<see cref="FakeDummies"/>); Install makes it.</summary>
        public FakeDummies Dummies = null!;

        /// <summary>The area of each ability, for every level, by its id; 0 when not set.</summary>
        public Dictionary<int, float> AbilityAreas = new Dictionary<int, float>();

        /// <summary>The area of an ability at a unit's level of it, as set in <see cref="AbilityAreas"/>.</summary>
        public float AbilityArea(unit u, int abilityId)
        {
            return AbilityAreas.TryGetValue(abilityId, out var area) ? area : 0.0f;
        }

        /// <summary>Records the free cast in <see cref="FakeDummies.Fields"/>.</summary>
        public void FreeCasting(unit unit, int abilityId, int level)
        {
            Dummies.Freed(unit, abilityId, level);
        }

        /// <summary>The longer of the durations a case set for the spell; 0 until set.</summary>
        public float SpellLasts(unit unit, int abilityId, int level)
        {
            return Dummies.Lasts(abilityId);
        }

        /// <summary>The duration a case set for the spell, for a hero target or another; 0 until set.</summary>
        public float SpellLastsOn(unit unit, int abilityId, int level, bool hero)
        {
            return Dummies.LastsOn(abilityId, hero);
        }

        /// <summary>The missile speed a case set for the spell; 0 until set.</summary>
        public int ProjectileSpeedOf(unit unit, int abilityId)
        {
            return Dummies.SpeedOf(abilityId);
        }

        /// <summary>The count a case set; 0 until set.</summary>
        public int TechCount(player player, int techId)
        {
            return Dummies.TechCount(player, techId);
        }

        /// <summary>Whether the player sees the unit, as the case hid it or not.</summary>
        public bool Sees(player player, unit unit)
        {
            return Dummies.Sees(player, unit);
        }

        /// <summary>A patch of vision, recorded "made".</summary>
        public fogmodifier SeeAround(player player, float x, float y)
        {
            return Dummies.Patch(player, x, y);
        }

        /// <summary>The patch ended, recorded "stopped".</summary>
        public void StopSeeing(fogmodifier patch)
        {
            Dummies.Unpatch(patch);
        }

        /// <summary>The units in the world within a radius of a place, centre to centre, alive or dead, in the order made; a hidden or loaded unit and one with Locust is not found, as the game's (seen 11-03 for Locust, 11-08 for a loaded unit); a removed unit is not seen, in the instant of its removal too (seen 10-02), and its place is not read.</summary>
        public List<unit> UnitsInRange(float x, float y, float radius)
        {
            var found = new List<unit>();
            UnitsInRange(x, y, radius, found);
            return found;
        }

        /// <summary>The Locust ability's id, 'Aloc'.</summary>
        private const int LocustAbility = 0x416C6F63;

        /// <summary>The units UnitsInRange gives, into a list, cleared first.</summary>
        public void UnitsInRange(float x, float y, float radius, List<unit> into)
        {
            into.Clear();
            foreach (var made in madeUnits)
            {
                if (unitTypes[made] == 0 || RemovedUnits.Contains(made) || HiddenUnits.Contains(made) || LoadedIn.ContainsKey(made) || AbilityLevel(made, LocustAbility) > 0)
                {
                    continue;
                }

                var dx = UnitX(made) - x;
                var dy = UnitY(made) - y;
                if (dx * dx + dy * dy <= radius * radius)
                {
                    into.Add(made);
                }
            }
        }
        /// <summary>The game seconds since the world was made; in a development build, Moonwell's time on its clock (Runtime.Clock), as NativeWorld's.</summary>
        public float Now()
        {
#if DEBUG
            return Runtime.Clock.Now(Time);
#else
            return Time;
#endif
        }

        /// <summary>Requests a wake the seconds from now, or now for seconds below 0, as NativeWorld starts the game's timer at 0 for them; replaces any earlier request. In a development build the seconds are Moonwell's, and a request while its clock is halted drops the wake until the clock re-arms it, as NativeWorld's.</summary>
        public void WakeIn(float seconds)
        {
#if DEBUG
            if (Runtime.Clock.Arm(seconds, out var gameSeconds))
            {
                WakeAt = Time + (gameSeconds < 0.0f ? 0.0f : gameSeconds);
            }
            else
            {
                WakeAt = null;
            }
#else
            WakeAt = Time + (seconds < 0.0f ? 0.0f : seconds);
#endif
        }

        /// <summary>Records that the runtime asked to hear an event, once.</summary>
        void IWorld.Listen(GameEvent gameEvent)
        {
            if (!Listening.Contains(gameEvent))
            {
                Listening.Add(gameEvent);
            }
        }

        /// <summary>Records the damage; unless refused, delivers it to Inbound as the game does, inside the call, when the runtime listens for damage. The game's event says no attack even for one dealt as an attack. Then the life drops by what the reactions left, before the call returns, and 0.405 or less kills with the source as the killer; a unit whose life was never set keeps its 0. A dead unit gets no event and takes nothing, though the game answers true (seen 10-31).</summary>
        public bool DealDamage(unit source, unit target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType)
        {
            Dealt.Add((int)amount + " attack:" + attack + " ranged:" + ranged + " " + attackType + " " + damageType + " " + weaponType);
            if (RefuseDamage)
            {
                return false;
            }

            // With the damage package the hit is played in full, and spell immunity stops it after its before-armor event.
            if (!damageInstalled && SpellImmune.Contains(target) && (attackType == 4 || IsMagicDamage(damageType)))
            {
                return true;
            }

            return Hurt(source, target, amount, false, attackType, damageType, weaponType);
        }

        /// <summary>The damage itself, for DealDamage and the play's swings. With the damage package installed it is played as the game plays it (PlayHit: the amount is before armor); otherwise it is delivered to Inbound inside the call, with isAttack as the event's, when the runtime listens for damage, and the amount is the one that lands. Then the life drops by what the reactions left, and 0.405 or less kills with the source as the killer; a unit whose life was never set keeps its 0. A dead unit gets no event and takes nothing, and the answer is true.</summary>
        internal bool Hurt(unit? source, unit target, float amount, bool isAttack, int attackType = 0, int damageType = 0, int weaponType = 0)
        {
            if (dead.Contains(target))
            {
                return true;
            }

            if (damageInstalled)
            {
                PlayHit(source, target, amount, isAttack, attackType, damageType, weaponType);
                return true;
            }

            var left = amount;
            if (Listening.Contains(GameEvent.Damage))
            {
                left = Inbound.Damaged(target, source, amount, isAttack);
            }

            LoseLife(source, target, left);
            return true;
        }

        /// <summary>Takes the life a hit leaves, and kills with the source as the killer at 0.405 or less; a unit whose life was never set keeps its 0.</summary>
        private void LoseLife(unit? source, unit target, float amount)
        {
            if (lives.TryGetValue(target, out var life))
            {
                if (life - amount <= 0.405f)
                {
                    Die(target, source);
                }
                else
                {
                    lives[target] = life - amount;
                }
            }
        }

        /// <summary>Whether spell immunity stops a damage type with any attack type: fire, cold, lightning, divine, magic, sonic, force, death, mind, plant, defensive, spirit link and shadow strike (seen 10-31).</summary>
        private static bool IsMagicDamage(int damageType)
        {
            switch (damageType)
            {
                case 8:
                case 9:
                case 10:
                case 13:
                case 14:
                case 15:
                case 17:
                case 18:
                case 19:
                case 20:
                case 21:
                case 24:
                case 25:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Records the damage to a destructable: the game's numbers, and the handles it was dealt between.</summary>
        public void DealDamageTo(unit source, destructable target, float amount, bool attack, bool ranged, int attackType, int damageType, int weaponType)
        {
            DealtToDestructables.Add((int)amount + " attack:" + attack + " ranged:" + ranged + " " + attackType + " " + damageType + " " + weaponType);
            DealtToDestructableSources.Add(source);
            DealtToDestructableTargets.Add(target);
        }

        /// <summary>Records that the runtime asked to hear a destructable's death, once.</summary>
        public void WatchDeath(destructable destructable)
        {
            if (!Watched.Contains(destructable))
            {
                Watched.Add(destructable);
            }
        }

        /// <summary>Stops delivering a destructable's death.</summary>
        public void UnwatchDeath(destructable destructable)
        {
            Watched.Remove(destructable);
        }

        /// <summary>Records a line printed on the screen.</summary>
        public void Print(string text)
        {
            Printed.Add(text);
        }

        /// <summary>The slot state of a player; Empty until SetSlot sets it.</summary>
        public int SlotStateOf(player player)
        {
            return slotStates.TryGetValue(SlotOf(player), out var state) ? state : 0;
        }

        /// <summary>Who controls a player; User until SetSlot sets it.</summary>
        public int ControllerOf(player player)
        {
            return controllers.TryGetValue(SlotOf(player), out var control) ? control : 0;
        }

        /// <summary>Sets a slot's state and who controls it.</summary>
        public void SetSlot(int slot, SlotState state, Controller controller)
        {
            PlayerAt(slot);
            slotStates[slot] = (int)state;
            controllers[slot] = (int)controller;
        }

        /// <summary>A state of a player; 0 until it is set.</summary>
        int IWorld.StateOf(player player, PlayerState state)
        {
            return states.TryGetValue(SlotOf(player) * 16 + (int)state, out var value) ? value : 0;
        }

        /// <summary>Sets a state of a player. A change of its gold or lumber is told, as by the game's state event.</summary>
        void IWorld.SetState(player player, PlayerState state, int value)
        {
            var slot = SlotOf(player);
            states.TryGetValue(slot * 16 + (int)state, out var before);
            states[slot * 16 + (int)state] = value;
            if (value != before && (state == PlayerState.Gold || state == PlayerState.Lumber))
            {
                var isGold = state == PlayerState.Gold;
                states.TryGetValue(slot * 16 + (int)(isGold ? PlayerState.GoldGathered : PlayerState.LumberGathered), out var gathered);
                Spending.Changed(slot, isGold, value, gathered);
            }
            else if (value != before && state == PlayerState.HeroTokens)
            {
                Spending.TokensChanged(slot, value);
            }
        }

        /// <summary>Records a line printed to one player.</summary>
        public void PrintTo(player player, string text, float seconds)
        {
            PrintedSlots.Add(SlotOf(player));
            PrintedTexts.Add(text);
            PrintedSeconds.Add(seconds);
        }

        /// <summary>The chat lines shown, as "viewer slot, sender slot, channel: line", in the order shown.</summary>
        public List<string> ShownChats = new List<string>();

        /// <summary>Records a chat line shown to a viewer as another player's.</summary>
        public void ShowChatTo(player viewer, player from, int channel, string line)
        {
            ShownChats.Add(SlotOf(viewer) + ", " + SlotOf(from) + ", " + channel + ": " + line);
        }

        /// <summary>Records an error line shown to one player, as "error: " and its text.</summary>
        public void ErrorTo(player player, string text)
        {
            PrintedSlots.Add(SlotOf(player));
            PrintedTexts.Add("error: " + text);
            PrintedSeconds.Add(2.0f);
        }

        /// <summary>Records a line printed to everyone.</summary>
        public void PrintToAll(string text, float seconds)
        {
            PrintedSlots.Add(-1);
            PrintedTexts.Add(text);
            PrintedSeconds.Add(seconds);
        }

        /// <summary>Whether the log file is written at every line; true until set, as in a development build.</summary>
        public bool LogAtOnce { get; set; } = true;

        /// <summary>Records a line appended to the log.</summary>
        public void Log(string text)
        {
            Logged.Add(text);
        }

        /// <summary>This machine's clock, in seconds since 1970; 0 until a case sets it.</summary>
        public int RealSeconds;

        /// <summary>This machine's zone's offset from UTC, in seconds.</summary>
        public int RealOffset;

        /// <summary>This machine's clock, as set.</summary>
        public int ClockSeconds()
        {
            return RealSeconds;
        }

        /// <summary>This machine's zone's offset, as set.</summary>
        public int ZoneOffset()
        {
            return RealOffset;
        }

        /// <summary>This machine's player files, by their path in CustomMapData: the pieces written.</summary>
        public Dictionary<string, List<string>> Files = new Dictionary<string, List<string>>();

        /// <summary>Keeps a player file's pieces, replacing the file: the game has one file at a path, whichever call wrote it last.</summary>
        public void WritePreload(string path, IReadOnlyList<string> pieces)
        {
            Forget(path);
            Files[path] = new List<string>(pieces);
        }

        /// <summary>A copy of a player file's pieces; null when there is none. The game reads them through Moonwell's own store ability, so a file written through another ability has none.</summary>
        public List<string>? ReadPreload(string path)
        {
            return ReadPreload(path, "AMWf");
        }

        /// <summary>
        /// The key a path is kept under in a store, found as Windows finds a file: in any case, with / and \ the same; null when
        /// the store has none.
        /// </summary>
        private static string? KeyOf(Dictionary<string, List<string>> store, string path)
        {
            var wanted = path.Replace('/', '\\').ToLower();
            foreach (var key in store.Keys)
            {
                if (key.Replace('/', '\\').ToLower() == wanted)
                {
                    return key;
                }
            }

            return null;
        }

        /// <summary>Drops the file at a path from both stores, as writing a file over it does.</summary>
        private void Forget(string path)
        {
            var kept = KeyOf(Files, path);
            if (kept != null)
            {
                Files.Remove(kept);
            }

            var raw = KeyOf(RawFiles, path);
            if (raw != null)
            {
                RawFiles.Remove(raw);
            }
        }

        /// <summary>This machine's files written with <see cref="WritePreloadTexts"/>, by their path in CustomMapData: the Preload texts as written.</summary>
        public Dictionary<string, List<string>> RawFiles = new Dictionary<string, List<string>>();

        /// <summary>Keeps a file's Preload texts as they are, replacing the file.</summary>
        public void WritePreloadTexts(string path, IReadOnlyList<string> texts)
        {
            Forget(path);
            RawFiles[path] = new List<string>(texts);
        }

        /// <summary>
        /// A file's pieces read through an ability's tooltips, as the game does: each kept text that sets a tooltip of the ability
        /// (<c>call BlzSetAbilityTooltip('A000', "piece", 3)</c>) puts its piece at its level, the extended tooltips after the
        /// first 100; the pieces are read from the first until one is missing. An ability that keeps one tooltip for every level (Ahea) reads null, reported in a development build, as the game's reader does. A file the runtime wrote sets only the store
        /// ability's tooltips, so it is its own pieces for that ability and nothing for another. Null when there is no file or no piece.
        /// </summary>
        public List<string>? ReadPreload(string path, string ability)
        {
            // shortcut: only Ahea is known to keep one tooltip for every level (seen 12-11); the object data of other abilities is not read, and the Lua build has none, so any other ability reads as one with a tooltip for each level.
            if (ability == "Ahea")
            {
                Dev.Report("PlayerFile.ReadPieces", ability + " keeps one tooltip for every level (as Ahea does), so the pieces of a file cannot be told apart: use an ability with a tooltip for each level, such as AHbz");
                return null;
            }

            var writtenKey = KeyOf(Files, path);
            if (writtenKey != null)
            {
                return ability == "AMWf" ? new List<string>(Files[writtenKey]) : null;
            }

            var rawKey = KeyOf(RawFiles, path);
            if (rawKey == null)
            {
                return null;
            }

            var texts = RawFiles[rawKey];

            var set = new Dictionary<int, string>();
            foreach (var text in texts)
            {
                foreach (var (call, offset) in new[] { ("BlzSetAbilityTooltip('", 0), ("BlzSetAbilityExtendedTooltip('", 100) })
                {
                    var head = call + ability + "', \"";
                    var at = text.IndexOf(head, StringComparison.Ordinal);
                    var end = text.LastIndexOf("\", ", StringComparison.Ordinal);
                    if (at < 0 || end < at + head.Length)
                    {
                        continue;
                    }

                    var level = text.Substring(end + 3).TrimEnd('\n', '/', ')');
                    if (int.TryParse(level, out var number))
                    {
                        set[offset + number] = text.Substring(at + head.Length, end - at - head.Length);
                    }
                }
            }

            var pieces = new List<string>();
            while (set.TryGetValue(pieces.Count, out var piece))
            {
                pieces.Add(piece);
            }

            return pieces.Count == 0 ? null : pieces;
        }

        /// <summary>Drops this machine's messages not yet delivered, as a replay does: there the recorded ones arrive instead.</summary>
        public void DropPendingSync()
        {
            pendingSync.Clear();
        }

        /// <summary>The sharing messages this machine sent, in order.</summary>
        public List<string> SentSync = new List<string>();

        /// <summary>The slots whose sharing messages are listened for.</summary>
        public List<int> ListenedSync = new List<int>();

        /// <summary>This machine's messages, delivered at the next Advance, as the game delivers them a moment later.</summary>
        private readonly List<string> pendingSync = new List<string>();

        /// <summary>Records a sharing message this machine sends; the next Advance delivers it as the local player's.</summary>
        public void SendSync(string text)
        {
            SentSync.Add(text);
            pendingSync.Add(text);
        }

        /// <summary>Records that a player's sharing messages are listened for.</summary>
        public void ListenSync(player player)
        {
            ListenedSync.Add(SlotOf(player));
        }

        /// <summary>The slots whose chat lines are listened for.</summary>
        public List<int> ListenedChat = new List<int>();

        /// <summary>Records that a person's chat lines are listened for.</summary>
        public void ListenChat(player player)
        {
            ListenedChat.Add(SlotOf(player));
        }

        /// <summary>A person types a chat line; it reaches Moonwell, plain text or a command, when their chat is listened for. Throws ExpectationFailed for a slot no person plays (not Playing, or not a User), as the game sends no chat from one: seat it first with SetSlot.</summary>
        public void Chat(Player from, string text)
        {
            if (SlotStateOf(from.Handle) != (int)SlotState.Playing || ControllerOf(from.Handle) != (int)Controller.User)
            {
                throw new ExpectationFailed("a chat line from slot " + from.Slot + ", which no person plays: the game sends no chat from it (seat it with SetSlot as Playing and User)");
            }

            if (ListenedChat.Contains(from.Slot))
            {
                Inbound.ChatArrived(from.Handle, text);
            }
        }

        /// <summary>Delivers a sharing message as if sent by another machine's player, at once, when that player is listened for.</summary>
        public void DeliverSync(Player from, string text)
        {
            if (ListenedSync.Contains(from.Slot))
            {
                Inbound.SyncArrived(from.Handle, text);
            }
        }

        private void DeliverPendingSync()
        {
            if (pendingSync.Count == 0)
            {
                return;
            }

            var waiting = new List<string>(pendingSync);
            pendingSync.Clear();
            var local = Player.Get(LocalSlot + MachineShift);
            foreach (var text in waiting)
            {
                DeliverSync(local, text);
            }
        }

        /// <summary>The time of day as last set; 0 until then, as the template map starts at midnight.</summary>
        public float HourOfDay()
        {
            return hourOfDay;
        }

        /// <summary>Sets the time of day.</summary>
        public void SetHourOfDay(float hours)
        {
            hourOfDay = hours;
        }

        /// <summary>The day's speed as last set; 1 until then.</summary>
        public float DayScale()
        {
            return dayScale;
        }

        /// <summary>Sets the day's speed.</summary>
        public void SetDayScale(float scale)
        {
            dayScale = scale;
        }

        /// <summary>Whether the day was last stopped.</summary>
        public bool IsDayStopped()
        {
            return dayStopped;
        }

        /// <summary>Stops the day or lets it go on.</summary>
        public void StopDay(bool stopped)
        {
            dayStopped = stopped;
        }

        /// <summary>The player in a slot; one is made the first time its slot is asked for.</summary>
        public player PlayerAt(int slot)
        {
            if (players.TryGetValue(slot, out var found))
            {
                return found;
            }

            found = new player();
            players[slot] = found;
            slots[found] = slot;
            return found;
        }

        /// <summary>The slot of a player the world made, or -1 for a player it did not make.</summary>
        public int SlotOf(player player)
        {
            if (slots.TryGetValue(player, out var slot))
            {
                return slot;
            }

            return -1;
        }

        /// <summary>The slot of the neutral hostile player, from NeutralAggressive.</summary>
        public int NeutralAggressiveSlot()
        {
            return NeutralAggressive;
        }

        /// <summary>The slot of the neutral victim player, from NeutralVictim.</summary>
        public int NeutralVictimSlot()
        {
            return NeutralVictim;
        }

        /// <summary>The slot of the neutral extra player, from NeutralExtra.</summary>
        public int NeutralExtraSlot()
        {
            return NeutralExtra;
        }

        /// <summary>The slot of the neutral passive player, from NeutralPassive.</summary>
        public int NeutralPassiveSlot()
        {
            return NeutralPassive;
        }

        /// <summary>The x of a player's start location; 0 when none is set.</summary>
        public float StartXOf(player player)
        {
            return startXs.TryGetValue(SlotOf(player), out var x) ? x : 0f;
        }

        /// <summary>The y of a player's start location; 0 when none is set.</summary>
        public float StartYOf(player player)
        {
            return startYs.TryGetValue(SlotOf(player), out var y) ? y : 0f;
        }

        /// <summary>Whether a player is the one at this machine: the player in LocalSlot, moved on by MachineShift.</summary>
        public bool IsLocal(player player)
        {
            return SlotOf(player) == LocalSlot + MachineShift;
        }

        /// <summary>A copy of the units placed in the world.</summary>
        public List<unit> UnitsInWorld()
        {
            return new List<unit>(PlacedUnits);
        }

        /// <summary>A copy of the items placed in the world.</summary>
        public List<item> ItemsInWorld()
        {
            return new List<item>(PlacedItems);
        }

        /// <summary>Clears the list and fills it with the items the fake made or moved, in the order made, that have not vanished and whose place lies in the rect, its edges in.</summary>
        public void ItemsInRect(float minX, float minY, float maxX, float maxY, List<item> found)
        {
            found.Clear();
            foreach (var entry in itemPlaces)
            {
                if (vanishedItems.Contains(entry.Key))
                {
                    continue;
                }

                var place = entry.Value;
                if (place[0] >= minX && place[0] <= maxX && place[1] >= minY && place[1] <= maxY)
                {
                    found.Add(entry.Key);
                }
            }
        }

        /// <summary>A copy of the destructables placed in the world.</summary>
        public List<destructable> DestructablesInWorld()
        {
            return new List<destructable>(PlacedDestructables);
        }

        /// <summary>Clears the list and fills it with the destructables the fake made, in the order made, that the game has not removed and whose place (100, -50 unless placed) lies in the rect, its edges in; counts the call in RectSearches.</summary>
        public void DestructablesInRect(float minX, float minY, float maxX, float maxY, List<destructable> found)
        {
            RectSearches++;
            found.Clear();
            for (var i = 0; i < madeDestructables.Count; i++)
            {
                var each = madeDestructables[i];
                if (destructableTypes[each] == 0)
                {
                    continue;
                }

                var x = 100f;
                var y = -50f;
                if (destructablePlaces.TryGetValue(each, out var place))
                {
                    x = place[0];
                    y = place[1];
                }

                if (x >= minX && x <= maxX && y >= minY && y <= maxY)
                {
                    found.Add(each);
                }
            }
        }

        /// <summary>Whether a destructable type is in TreeTypes: no type is a tree unless a test says so, as in a map built without the build's table of them.</summary>
        public bool IsTreeType(int typeId)
        {
            return TreeTypes.Contains(typeId);
        }

        /// <summary>Makes a unit owned by the owner's slot at the place and facing, a hero when its type's id starts with a capital letter (the id decides, seen 10-28), and keeps the facing in LastFacing; null for a type in Unmakeable, as the game's CreateUnit gives for a type it cannot make.</summary>
        public unit SpawnUnit(player owner, int typeId, float x, float y, float facing)
        {
            LastFacing = facing;
            if (Unmakeable.Contains(typeId))
            {
                return null!;
            }

            var first = (typeId >> 24) & 0xFF;
            var created = NewUnit(typeId, SlotOf(owner), first >= 'A' && first <= 'Z');
            unitXs[created] = x;
            unitYs[created] = y;
            facings[created] = facing;
            Seed(created, typeId);
            TellMade(created);
            return created;
        }

        /// <summary>Makes an item at the place; null for a type in Unmakeable, as the game's CreateItem gives for a type it cannot make.</summary>
        public item SpawnItem(int typeId, float x, float y)
        {
            if (Unmakeable.Contains(typeId))
            {
                return null!;
            }

            var created = NewItem(typeId);
            itemPlaces[created] = new float[] { x, y };
            return created;
        }

        /// <summary>The type id of a unit; 0 once it is removed or vanished.</summary>
        public int UnitTypeId(unit unit)
        {
            Refuse();
            if (unitTypes.TryGetValue(unit, out var typeId))
            {
                return typeId;
            }

            return 0;
        }

        private readonly Dictionary<item, string> itemNames = new Dictionary<item, string>();

        /// <summary>The name of an item: the one set with RenameItem, else its type's name (<see cref="ObjectNameOf"/>); empty once it is removed or vanished.</summary>
        public string ItemNameOf(item item)
        {
            if (vanishedItems.Contains(item))
            {
                return "";
            }

            return itemNames.TryGetValue(item, out var name) ? name : ObjectNameOf(ItemTypeId(item));
        }

        /// <summary>Sets the name of an item, and records an item call "rename".</summary>
        public void RenameItem(item item, string name)
        {
            NoteGoneItem(item);
            ItemCalls.Add("rename");
            itemNames[item] = name;
        }

        /// <summary>The type id of an item; 0 once it is removed or vanished.</summary>
        public int ItemTypeId(item item)
        {
            Refuse();
            if (itemTypes.TryGetValue(item, out var typeId))
            {
                return typeId;
            }

            return 0;
        }

        /// <summary>The type id of a destructable; 0 once it is removed or vanished. Counts the read.</summary>
        public int DestructableTypeId(destructable destructable)
        {
            DestructableTypeReads++;
            if (destructableTypes.TryGetValue(destructable, out var typeId))
            {
                return typeId;
            }

            return 0;
        }

        /// <summary>Records a unit removed by the runtime. It reads as it was in this frame, as the game's does after RemoveUnit, and its type id and every number read 0 and its owner null from the next Advance, after the drop events (seen 10-21: 0 by 0.05 s later; seen 10-26: the drops fire after the call while it still reads). The unit's items leave its slots inside the call, at its place; their drop events come after the call, at the next Advance, and the items are removed with the unit (seen 10-21 for a hero).</summary>
        public void DeleteUnit(unit unit)
        {
            RemovedUnits.Add(unit);
            if (inventories.TryGetValue(unit, out var slots))
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    var carried = slots[i];
                    if (carried != null)
                    {
                        slots[i] = null!;
                        LandAt(unit, carried);
                        pendingDrops.Add(new KeyValuePair<unit, item>(unit, carried));
                    }
                }
            }

            pendingRemovals.Add(unit);
        }

        /// <summary>Puts an item that leaves a unit's slots on the ground at the unit's place.</summary>
        private void LandAt(unit unit, item item)
        {
            unitXs.TryGetValue(unit, out var x);
            unitYs.TryGetValue(unit, out var y);
            itemPlaces[item] = new float[] { x, y };
        }

        /// <summary>Records an item removed by the runtime: a carried one leaves its slot with its drop event inside the call, as UnitRemoveItem does, and none later (seen 11-06); its type id and every number of it read 0 in the same frame (seen 10-21).</summary>
        public void DeleteItem(item item)
        {
            RemovedItems.Add(item);
            TakeFromHolder(item);
            TakeFromGear(item);
            VanishItem(item);
        }

        /// <summary>The x of a destructable; 100 unless placed, and 0 once it is removed or vanished.</summary>
        public float DestructableX(destructable destructable)
        {
            if (DestructableTypeId(destructable) == 0)
            {
                return 0.0f;
            }

            return destructablePlaces.TryGetValue(destructable, out var place) ? place[0] : 100f;
        }

        /// <summary>The y of a destructable; -50 unless placed, and 0 once it is removed or vanished.</summary>
        public float DestructableY(destructable destructable)
        {
            if (DestructableTypeId(destructable) == 0)
            {
                return 0.0f;
            }

            return destructablePlaces.TryGetValue(destructable, out var place) ? place[1] : -50f;
        }

        /// <summary>Makes a destructable where the game would put a tree, on the 64 grid (1000 is 960, seen 10-26), and records what was asked; null for a type in Unmakeable, as CreateDestructable gives for a unit's id (seen 11-02).</summary>
        public destructable SpawnDestructable(int typeId, float x, float y, float facing, float scale, int variation)
        {
            DestructableSpawns.Add(new DestructableSpawn { TypeId = typeId, X = x, Y = y, Facing = facing, Scale = scale, Variation = variation });
            if (Unmakeable.Contains(typeId))
            {
                return null!;
            }

            var created = NewDestructable(typeId);
            PlaceDestructable(created, 64f * (int)(x / 64f), 64f * (int)(y / 64f));
            return created;
        }

        /// <summary>Makes a destructable as SpawnDestructable does, recording the height asked.</summary>
        public destructable SpawnDestructableAt(int typeId, float x, float y, float z, float facing, float scale, int variation)
        {
            var made = SpawnDestructable(typeId, x, y, facing, scale, variation);
            DestructableSpawns[DestructableSpawns.Count - 1].Z = z;
            DestructableSpawns[DestructableSpawns.Count - 1].Made = made;
            return made;
        }

        /// <summary>Kills a destructable as KillDestructable does: life 0 and its death inside the call when watched; nothing for one already dead (seen 11-02).</summary>
        public void SlayDestructable(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) != 0 && DestructableLifeOf(destructable) > 0f)
            {
                Fell(destructable);
            }
        }

        /// <summary>The life of a destructable; 0 once it is removed or vanished.</summary>
        public float DestructableLifeOf(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return 0f;
            }

            return destructableLives.TryGetValue(destructable, out var life) ? life : DestructableLifeAtStart;
        }

        /// <summary>Sets a destructable's life as SetDestructableLife does: clamped to its most, and below 0.405 (0.4 and less, seen 11-02) it dies, its death inside the call when watched. On a dead one the life is set, as the game sets it.</summary>
        public void PutDestructableLife(destructable destructable, float life)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return;
            }

            if (life < 0.405f)
            {
                if (DestructableLifeOf(destructable) > 0f)
                {
                    Fell(destructable);
                }

                return;
            }

            var most = DestructableMaxLifeOf(destructable);
            destructableLives[destructable] = life < most ? life : most;
        }

        /// <summary>The most life of a destructable; 0 once it is removed or vanished.</summary>
        public float DestructableMaxLifeOf(destructable destructable)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return 0f;
            }

            return destructableMaxLives.TryGetValue(destructable, out var most) ? most : DestructableLifeAtStart;
        }

        /// <summary>Sets a destructable's most life as SetDestructableMaxLife does, kept as a whole number (80.7 is 81): a full one stays full and one above the new most falls to it (seen 11-02); one below it keeps its life, which the game was not seen to do.</summary>
        public void PutDestructableMaxLife(destructable destructable, float most)
        {
            Refuse();
            if (DestructableTypeId(destructable) == 0)
            {
                return;
            }

            var whole = (float)(int)(most + 0.5f);
            var life = DestructableLifeOf(destructable);
            var full = life >= DestructableMaxLifeOf(destructable);
            destructableMaxLives[destructable] = whole;
            if (full || life > whole)
            {
                destructableLives[destructable] = whole;
            }
        }

        /// <summary>Records the restore, and brings a dead destructable back as DestructableRestoreLife does: 0 or the most and above give the most, below 0.5 gives 0.5; nothing for a living one (seen 11-02).</summary>
        public void RestoreDestructable(destructable destructable, float life, bool birth)
        {
            Refuse();
            RestoredLives.Add(life);
            RestoredBirths.Add(birth);
            if (DestructableTypeId(destructable) == 0 || DestructableLifeOf(destructable) > 0f)
            {
                return;
            }

            var most = DestructableMaxLifeOf(destructable);
            destructableLives[destructable] = life == 0f || life >= most ? most : (life < 0.5f ? 0.5f : life);
        }

        /// <summary>The death itself: life 0, and the death event inside the call for a watched destructable.</summary>
        private void Fell(destructable destructable)
        {
            destructableLives[destructable] = 0f;
            if (Watched.Contains(destructable))
            {
                Inbound.DestructableDied(destructable);
            }
        }

        /// <summary>Records a destructable removed by the runtime, and reads its type id as 0. As the game does, it fires the death event of a watched destructable inside the call, for one that was alive and for one already dead (seen 10-23).</summary>
        public void DeleteDestructable(destructable destructable)
        {
            RemovedDestructables.Add(destructable);
            if (Watched.Contains(destructable))
            {
                Inbound.DestructableDied(destructable);
            }

            destructableTypes[destructable] = 0;
        }

        /// <summary>The calls that changed how a destructable looks or what it takes, in turn: "show True", "animate death", "queue stand", "speed 0.5", "tint 1 2 3 4", "invulnerable True", "occluder 5".</summary>
        public List<string> DestructableCalls = new List<string>();

        /// <summary>The doodad animations played, in turn: "near typeId x y radius nearestOnly name" or "in typeId left bottom right top name".</summary>
        public List<string> DoodadAnimations = new List<string>();

        /// <summary>The name every destructable's type reads.</summary>
        public string DestructableName = "Summer Tree Wall";

        private readonly HashSet<destructable> invulnerableDestructables = new HashSet<destructable>();

        private readonly Dictionary<destructable, float> occluderHeights = new Dictionary<destructable, float>();

        /// <summary>Records a show or a hide.</summary>
        public void DisplayDestructable(destructable destructable, bool shown) => DestructableCalls.Add("show " + shown);

        /// <summary>Records an animation played or queued.</summary>
        public void AnimateDestructable(destructable destructable, string name, bool queued) => DestructableCalls.Add((queued ? "queue " : "animate ") + name);

        /// <summary>Records an animation speed.</summary>
        public void PaceDestructableAnimations(destructable destructable, float speed) => DestructableCalls.Add("speed " + speed);

        /// <summary>Records a tint.</summary>
        public void TintDestructable(destructable destructable, int red, int green, int blue, int alpha) => DestructableCalls.Add("tint " + red + " " + green + " " + blue + " " + alpha);

        /// <summary>Whether a destructable was made invulnerable.</summary>
        public bool DestructableInvulnerableOf(destructable destructable) => invulnerableDestructables.Contains(destructable);

        /// <summary>Records and keeps whether a destructable is invulnerable.</summary>
        public void PutDestructableInvulnerable(destructable destructable, bool invulnerable)
        {
            DestructableCalls.Add("invulnerable " + invulnerable);
            if (invulnerable)
            {
                invulnerableDestructables.Add(destructable);
            }
            else
            {
                invulnerableDestructables.Remove(destructable);
            }
        }

        /// <summary>DestructableName.</summary>
        public string DestructableNameOf(destructable destructable) => DestructableName;

        /// <summary>The occluder height set, 0 until set.</summary>
        public float DestructableOccluderHeightOf(destructable destructable) => occluderHeights.TryGetValue(destructable, out var height) ? height : 0f;

        /// <summary>Records and keeps an occluder height.</summary>
        public void PutDestructableOccluderHeight(destructable destructable, float height)
        {
            DestructableCalls.Add("occluder " + height);
            occluderHeights[destructable] = height;
        }

        /// <summary>Records a doodad animation near a place.</summary>
        public void AnimateDoodads(int typeId, float x, float y, float radius, bool nearestOnly, string name) => DoodadAnimations.Add("near " + typeId + " " + x + " " + y + " " + radius + " " + nearestOnly + " " + name);

        /// <summary>Records a doodad animation inside a rect.</summary>
        public void AnimateDoodadsIn(int typeId, float left, float bottom, float right, float top, string name) => DoodadAnimations.Add("in " + typeId + " " + left + " " + bottom + " " + right + " " + top + " " + name);

        /// <summary>Whether a unit was made as a hero.</summary>
        public bool IsHero(unit unit)
        {
            Refuse();
            return heroes.TryGetValue(unit, out var hero) && hero;
        }

        /// <summary>Whether a unit was made an illusion with MakeIllusion.</summary>
        public bool IsIllusion(unit unit)
        {
            Refuse();
            return illusions.Contains(unit);
        }

        /// <summary>Makes a unit an illusion, as Mirror Image makes one of its hero, with the hero's type id (seen 10-26); updates any already-taken-in Unit.</summary>
        public void MakeIllusion(unit u)
        {
            illusions.Add(u);
            var existing = KnownUnits.Find(u);
            if (existing != null)
            {
                existing.IsIllusion = true;
            }
        }

        /// <summary>The player owning a unit; null for a vanished unit, slot 0 for a unit the world did not make.</summary>
        public player OwnerOf(unit unit)
        {
            Refuse();
            if (ownerless.Contains(unit))
            {
                return null!;
            }

            if (unitSlots.TryGetValue(unit, out var slot))
            {
                return PlayerAt(slot);
            }

            return PlayerAt(0);
        }

        /// <summary>Each shop's goods put on sale by AddStock: the count and the most, by item id.</summary>
        public Dictionary<unit, Dictionary<int, int[]>> Stock = new Dictionary<unit, Dictionary<int, int[]>>();

        /// <summary>Records a good put on sale.</summary>
        public void AddStock(unit shop, int itemId, int count, int max)
        {
            if (!Stock.TryGetValue(shop, out var goods))
            {
                goods = new Dictionary<int, int[]>();
                Stock[shop] = goods;
            }

            goods[itemId] = new int[] { count, max };
        }

        /// <summary>Forgets a good put on sale.</summary>
        public void RemoveStock(unit shop, int itemId)
        {
            if (Stock.TryGetValue(shop, out var goods))
            {
                goods.Remove(itemId);
            }
        }

        /// <summary>What is left of each shop's goods of its own data (Items Sold, Units Sold), by type id, as SetSold gave it. The fake has no object data of a shop, so a good a case did not set is not sold.</summary>
        public Dictionary<unit, Dictionary<int, int>> Sold = new Dictionary<unit, Dictionary<int, int>>();

        /// <summary>The type ids SetSold was told are units, which a shop sells as mercenaries.</summary>
        private readonly HashSet<int> soldUnitTypes = new HashSet<int>();

        /// <summary>The gold and lumber each good costs, by type id, as SetCost gave it; a good with none costs nothing.</summary>
        private readonly Dictionary<int, int[]> goodCosts = new Dictionary<int, int[]>();

        /// <summary>How far from a shop a unit must be for it to sell to its player: 300 was sold to and 350 refused (seen 11-30, a range of 350 in the data fits).</summary>
        private const float ShopReach = 300f;

        /// <summary>Puts a good of the shop's own data on sale with a stock, as its Items Sold or Units Sold gives (a unit type with isUnit); a stock of 0 is sold out.</summary>
        public void SetSold(unit shop, int typeId, int stock, bool isUnit = false)
        {
            if (!Sold.TryGetValue(shop, out var goods))
            {
                goods = new Dictionary<int, int>();
                Sold[shop] = goods;
            }

            goods[typeId] = stock;
            if (isUnit)
            {
                soldUnitTypes.Add(typeId);
            }
        }

        /// <summary>Gives the gold and lumber a good, an item or a unit type, costs when bought.</summary>
        public void SetCost(int typeId, int gold, int lumber = 0)
        {
            goodCosts[typeId] = new int[] { gold, lumber };
        }

        /// <summary>
        /// Buys a good of a shop for a player as the game's IssueNeutralImmediateOrderById does (seen 11-08, 11-30): refused, with
        /// nothing changed, when the shop is gone, the good is not sold or sold out, no unit of the player stands within 300 of the
        /// shop (for an item, one with an inventory), or the player lacks the gold or lumber. The buyer is the unit made first
        /// among them, near or far (shortcut: the game picks by where the units stand, by a rule not yet known, seen 12-05;
        /// revisit when a probe settles it), and an item's buyer with every slot full refuses the sale, though another beside the shop
        /// has room (seen 12-04). Taken, it takes the cost and one from the stock, makes the item or unit, tells the sale event
        /// inside the call when listened for, and gives an item to the buyer as a pick-up. A unit is made for the buyer's player
        /// at the shop's place.
        /// shortcut: the stock start delay and the first 2 s of a shop, a unit's food, and the passive shop's refusal of a second
        /// buy right after the first are not simulated; revisit when a map's sale depends on them.
        /// </summary>
        public bool BuyFrom(player buyer, unit shop, int typeId)
        {
            NoteGone(shop);
            Orders.Add("buy " + Names.IdText(typeId));
            OrderUnits.Add(shop);
            if (!OrderAnswer || vanishedUnits.Contains(shop))
            {
                return false;
            }

            var isItem = !soldUnitTypes.Contains(typeId);
            int[]? added = null;
            if (isItem && Stock.TryGetValue(shop, out var goods) && goods.TryGetValue(typeId, out var counts) && counts[0] > 0)
            {
                added = counts;
            }

            Dictionary<int, int>? own = null;
            if (added == null && Sold.TryGetValue(shop, out var owned) && owned.TryGetValue(typeId, out var left) && left > 0)
            {
                own = owned;
            }

            if (added == null && own == null)
            {
                return false;
            }

            unit? by = null;
            foreach (var candidate in madeUnits)
            {
                if (candidate == shop || unitSlots[candidate] != SlotOf(buyer) || !IsAlive(candidate))
                {
                    continue;
                }

                var dx = UnitX(candidate) - UnitX(shop);
                var dy = UnitY(candidate) - UnitY(shop);
                if (dx * dx + dy * dy > ShopReach * ShopReach || (isItem && InventorySizeOf(candidate) == 0))
                {
                    continue;
                }

                by = candidate;
                break;
            }

            // The first one made is the buyer even when it has no room: the game then refuses, not another unit (seen 12-04).
            if (by == null || (isItem && !HasFreeSlot(by)))
            {
                return false;
            }

            goodCosts.TryGetValue(typeId, out var cost);
            var gold = cost == null ? 0 : cost[0];
            var lumber = cost == null ? 0 : cost[1];
            var world = (IWorld)this;
            if (world.StateOf(buyer, PlayerState.Gold) < gold || world.StateOf(buyer, PlayerState.Lumber) < lumber)
            {
                return false;
            }

            if (added != null)
            {
                added[0]--;
            }
            else
            {
                own![typeId]--;
            }

            if (gold != 0)
            {
                world.SetState(buyer, PlayerState.Gold, world.StateOf(buyer, PlayerState.Gold) - gold);
            }

            if (lumber != 0)
            {
                world.SetState(buyer, PlayerState.Lumber, world.StateOf(buyer, PlayerState.Lumber) - lumber);
            }

            if (isItem)
            {
                var made = NewItem(typeId);
                if (Listening.Contains(GameEvent.Sale))
                {
                    Selling.FromGame(Selling.ItemSold, shop, by, made, null);
                }

                GiveItem(by, made);
            }
            else
            {
                var made = SpawnUnit(buyer, typeId, UnitX(shop), UnitY(shop), 270f);
                if (made != null && Listening.Contains(GameEvent.Sale))
                {
                    Selling.FromGame(Selling.UnitSold, shop, by, null, made);
                }
            }

            return true;
        }

        /// <summary>Whether a unit has a free inventory slot.</summary>
        private bool HasFreeSlot(unit unit)
        {
            foreach (var slot in SlotsOf(unit))
            {
                if (slot == null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The level set on a unit for an ability; 0 when none was set.</summary>
        public int AbilityLevel(unit unit, int abilityId)
        {
            var own = OwnAbilityLevel(unit, abilityId);
            if (own > 0)
            {
                return own;
            }

            // An item's ability is the unit's too while the unit holds the item, at level 1 (seen 12-05).
            return NewestItemInstance(unit, abilityId) != null ? 1 : 0;
        }

        /// <summary>The level set on a unit for an ability, not counting an ability a carried item gives; 0 when none was set.</summary>
        private int OwnAbilityLevel(unit unit, int abilityId)
        {
            if (abilityLevels.TryGetValue(unit, out var levels) && levels.TryGetValue(abilityId, out var level))
            {
                return level;
            }

            return 0;
        }

        /// <summary>The level set for a player's slot for an upgrade; 0 when none was set.</summary>
        public int UpgradeLevel(player p, int upgradeId)
        {
            if (upgradeLevels.TryGetValue(SlotOf(p), out var levels) && levels.TryGetValue(upgradeId, out var level))
            {
                return level;
            }

            return 0;
        }

        /// <summary>Sets the level a player's slot has of an upgrade.</summary>
        public void Research(player player, int upgradeId, int level)
        {
            SetUpgradeLevel(SlotOf(player), upgradeId, level);
        }

        /// <summary>The tech limit set for a player's slot; int.MaxValue, the game's "no limit" for a unit type, when none was set.</summary>
        public int TechMaxOf(player player, int typeId)
        {
            if (techMaxes.TryGetValue(SlotOf(player), out var maxes) && maxes.TryGetValue(typeId, out var max))
            {
                return max;
            }

            return int.MaxValue;
        }

        /// <summary>Sets the tech limit of a player's slot; a negative number reads back as no limit, as in the game.</summary>
        public void SetTechMax(player player, int typeId, int max)
        {
            var slot = SlotOf(player);
            if (!techMaxes.TryGetValue(slot, out var maxes))
            {
                maxes = new Dictionary<int, int>();
                techMaxes[slot] = maxes;
            }

            maxes[typeId] = max < 0 ? int.MaxValue : max;
        }

        /// <summary>Records a call that makes an ability available or not, as "available slot id on|off".</summary>
        public void MakeAvailable(player player, int abilityId, bool available)
        {
            AbilityCalls.Add("available " + SlotOf(player) + " " + abilityId + (available ? " on" : " off"));
        }

        /// <summary>The name set for a player's slot; "Player n", counted from 1, until one is set.</summary>
        public string NameOf(player player)
        {
            var slot = SlotOf(player);
            return names.TryGetValue(slot, out var name) ? name : "Player " + (slot + 1);
        }

        /// <summary>Sets the name of a player's slot.</summary>
        public void Rename(player player, string name)
        {
            names[SlotOf(player)] = name;
        }

        /// <summary>The colour set for a player's slot; the slot's own number until one is set.</summary>
        public int ColorOf(player player)
        {
            var slot = SlotOf(player);
            return colors.TryGetValue(slot, out var color) ? color : slot;
        }

        /// <summary>Sets the colour of a player's slot.</summary>
        public void Recolor(player player, int color)
        {
            colors[SlotOf(player)] = color;
        }

        /// <summary>The team set for a player's slot; 0 until one is set.</summary>
        public int TeamOf(player player)
        {
            return teams.TryGetValue(SlotOf(player), out var team) ? team : 0;
        }

        /// <summary>Sets the team of a player's slot.</summary>
        public void MoveToTeam(player player, int team)
        {
            teams[SlotOf(player)] = team;
        }

        /// <summary>The race set for a player's slot; Human until SetRace sets it.</summary>
        public int RaceOf(player player)
        {
            return races.TryGetValue(SlotOf(player), out var race) ? race : 0;
        }

        /// <summary>The alliance set from one slot to another; None until one is set.</summary>
        public int AllianceOf(player source, player other)
        {
            return alliances.TryGetValue(SlotOf(source) * 32 + SlotOf(other), out var alliance) ? alliance : 0;
        }

        /// <summary>Sets the alliance from one slot to another; as the game does, the giver's alliance event fires inside the call, when listened for.</summary>
        public void SetAllianceOf(player source, player other, int alliance)
        {
            alliances[SlotOf(source) * 32 + SlotOf(other)] = alliance;
            if (Listening.Contains(GameEvent.Alliance))
            {
                Inbound.AllianceChanged(source);
            }
        }

        /// <summary>Each Win and Lose, in order: "win 0", with "(no dialog)" or "(no scores)" when off, or "lose 2: message".</summary>
        public List<string> Results = new List<string>();

        /// <summary>Whether a result's box has paused the game: one with a person's box, in a game with one person, not told to keep it running.</summary>
        public bool GamePaused;

        /// <summary>Takes a player out as a winner, as the game does: its slot stays Playing.</summary>
        public void Win(player player, bool dialog, bool scores, bool pause)
        {
            Results.Add("win " + SlotOf(player) + (dialog ? "" : " (no dialog)") + (scores ? "" : " (no scores)") + (pause ? "" : " (no pause)"));
            PauseForBox(player, dialog && pause);
        }

        /// <summary>Takes a player out as a loser, as the game does: its slot turns Left.</summary>
        public void Lose(player player, string message, bool pause)
        {
            PauseForBox(player, pause);
            slotStates[SlotOf(player)] = (int)SlotState.Left;
            Results.Add("lose " + SlotOf(player) + (pause ? "" : " (no pause)") + ": " + message);
        }

        /// <summary>Takes a player out as neither winner nor loser: its slot turns Left, with no box.</summary>
        public void Draw(player player)
        {
            slotStates[SlotOf(player)] = (int)SlotState.Left;
            Results.Add("draw " + SlotOf(player));
        }

        // A person's box pauses a game with one person (bj_isSinglePlayer); a computer's result has no box.
        private void PauseForBox(player player, bool pauses)
        {
            if (!pauses || ControllerOf(player) != (int)Controller.User)
            {
                return;
            }

            var people = 0;
            foreach (var slot in controllers.Keys)
            {
                people += controllers[slot] == (int)Controller.User && slotStates.TryGetValue(slot, out var state) && state == (int)SlotState.Playing ? 1 : 0;
            }

            GamePaused |= people <= 1;
        }

        /// <summary>Whether the other is an ally: the same slot, or one the source is passive to.</summary>
        public bool IsAllyOf(player source, player other)
        {
            return SlotOf(source) == SlotOf(other) || (AllianceOf(source, other) & (int)Alliance.Passive) != 0;
        }

        /// <summary>Whether the other is an enemy: not an ally.</summary>
        public bool IsEnemyOf(player source, player other)
        {
            return !IsAllyOf(source, other);
        }

        /// <summary>Records an add-ability call; a unit that lacks the ability gets it at level 1, kept among those code gave it, and the answer is true, as UnitAddAbility does (seen 11-02); one that a carried item gives is the unit's already, so the call fails with false and keeps no copy, and the unit loses the ability with the item (seen in the game, 0.45.0).</summary>
        public bool AddAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("add " + abilityId);
            if (OwnAbilityLevel(unit, abilityId) > 0 || NewestItemInstance(unit, abilityId) != null)
            {
                return false;
            }

            SetAbilityLevel(unit, abilityId, 1);
            AddedTo(unit).Add(abilityId);
            if (abilityId == CrowForm)
            {
                crowFormed.Add(unit);
            }

            return true;
        }

        /// <summary>Sets the level of an ability the unit has, kept from 1 to its level count, and answers the level set; 0, and nothing changes, for one it lacks, as SetUnitAbilityLevel does (seen 11-02).</summary>
        public int ChangeAbilityLevel(unit unit, int abilityId, int level)
        {
            if (OwnAbilityLevel(unit, abilityId) <= 0)
            {
                return 0;
            }

            var given = level < 1 ? 1 : level;
            if (levelCounts.TryGetValue(abilityId, out var count) && given > count)
            {
                given = count;
            }

            SetAbilityLevel(unit, abilityId, given);
            return given;
        }

        /// <summary>The cooldowns, mana costs and cast ranges an ability type has at a level index in its object data, as SetAbilityData gives them.</summary>
        private readonly Dictionary<long, float> dataCooldowns = new Dictionary<long, float>();

        private readonly Dictionary<long, int> dataManaCosts = new Dictionary<long, int>();

        private readonly Dictionary<long, float> dataRanges = new Dictionary<long, float>();

        /// <summary>Gives an ability type its object data's cooldown, mana cost and cast range at a level index: what a unit's ability reads when nothing was set on that unit, and again once the ability is removed and comes back, as the game does (seen 12-02).</summary>
        public void SetAbilityData(int abilityId, int levelIndex, float cooldown, int manaCost, float range)
        {
            var key = LevelKey(abilityId, levelIndex);
            dataCooldowns[key] = cooldown;
            dataManaCosts[key] = manaCost;
            dataRanges[key] = range;
        }

        /// <summary>Drops the cooldowns, mana costs and cast ranges set on a unit's ability, at every level: the game's own numbers go with the ability when it is removed, so it comes back with its data's (seen 12-02).</summary>
        private void ForgetUnitNumbers(unit unit, int abilityId)
        {
            ForgetLevels(cooldowns, unit, abilityId);
            ForgetLevels(manaCosts, unit, abilityId);
            ForgetLevels(abilityRanges, unit, abilityId);
        }

        /// <summary>Removes a unit's entries of an ability, at every level, from one of the per-unit tables.</summary>
        private static void ForgetLevels<T>(Dictionary<unit, Dictionary<long, T>> table, unit unit, int abilityId)
        {
            if (!table.TryGetValue(unit, out var set))
            {
                return;
            }

            // The game's Lua has 32-bit integers, where abilityId * 1000 wraps, so a key divided by 1000 is not the ability there.
            // Its distance from the ability's key at level 0 wraps the same way and is the level index on both.
            var first = LevelKey(abilityId, 0);
            var gone = new List<long>();
            foreach (var key in set.Keys)
            {
                var levelIndex = key - first;
                if (levelIndex >= 0 && levelIndex < 1000)
                {
                    gone.Add(key);
                }
            }

            for (var i = 0; i < gone.Count; i++)
            {
                set.Remove(gone[i]);
            }
        }

        /// <summary>The full cooldowns set, by unit, ability and level index; 0 when none was set.</summary>
        private readonly Dictionary<unit, Dictionary<long, float>> cooldowns = new Dictionary<unit, Dictionary<long, float>>();

        /// <summary>The mana costs set, by unit, ability and level index; 0 when none was set.</summary>
        private readonly Dictionary<unit, Dictionary<long, int>> manaCosts = new Dictionary<unit, Dictionary<long, int>>();

        /// <summary>When each unit's ability's cooldown ends, in the fake's time.</summary>
        private readonly Dictionary<unit, Dictionary<int, float>> cooldownEnds = new Dictionary<unit, Dictionary<int, float>>();

        /// <summary>The ability each unit has started to cast and that has not taken effect (StartCasting), so a stop ends it inside the call, as in the game (seen 11-08).</summary>
        private readonly Dictionary<unit, int> casting = new Dictionary<unit, int>();

        /// <summary>The target StartCasting gave each unit in <c>casting</c>, which TakeEffect gives the effect event when it is given none.</summary>
        private readonly Dictionary<unit, CastAim> castAims = new Dictionary<unit, CastAim>();

        /// <summary>What a cast aims at: a unit, or a point.</summary>
        private sealed class CastAim
        {
            public unit? Target;

            public float X;

            public float Y;
        }

        /// <summary>The key of an ability's level in the cooldown and mana tables.</summary>
        private static long LevelKey(int abilityId, int levelIndex) => ((long)abilityId * 1000) + levelIndex;

        /// <summary>The full cooldown set for a unit's ability at a level; when none was set, its object data's while a Simulation plays on .NET, else 0.</summary>
        public float AbilityCooldown(unit unit, int abilityId, int levelIndex)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                return levelIndex >= 0 && levelIndex < instance.Cooldowns.Count ? instance.Cooldowns[levelIndex] : 0.0f;
            }

            return cooldowns.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var seconds) ? seconds : DeclaredCooldown(abilityId, levelIndex);
        }

        /// <summary>Sets the full cooldown of a unit's ability at a level.</summary>
        public void SetAbilityCooldown(unit unit, int abilityId, int levelIndex, float seconds)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                PutNumber(instance.Cooldowns, levelIndex, seconds);
                return;
            }

            if (!cooldowns.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, float>();
                cooldowns[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = seconds;
        }

        /// <summary>The seconds left of a unit's ability's cooldown, from the fake's time.</summary>
        public float AbilityCooldownLeft(unit unit, int abilityId)
        {
            if (!cooldownEnds.TryGetValue(unit, out var ends) || !ends.TryGetValue(abilityId, out var end))
            {
                return 0.0f;
            }

            return end > Time ? end - Time : 0.0f;
        }

        /// <summary>Starts a unit's ability's cooldown in place of what is left; 0 does nothing, as in the game (seen 11-08).</summary>
        public void StartAbilityCooldown(unit unit, int abilityId, float seconds)
        {
            if (seconds <= 0.0f)
            {
                return;
            }

            if (!cooldownEnds.TryGetValue(unit, out var ends))
            {
                ends = new Dictionary<int, float>();
                cooldownEnds[unit] = ends;
            }

            ends[abilityId] = Time + seconds;
        }

        /// <summary>Ends a unit's ability's cooldown.</summary>
        public void EndAbilityCooldown(unit unit, int abilityId)
        {
            if (cooldownEnds.TryGetValue(unit, out var ends))
            {
                ends.Remove(abilityId);
            }
        }

        /// <summary>The mana cost set for a unit's ability at a level; when none was set, its object data's while a Simulation plays on .NET, else 0.</summary>
        public int AbilityManaCost(unit unit, int abilityId, int levelIndex)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                return levelIndex >= 0 && levelIndex < instance.ManaCosts.Count ? instance.ManaCosts[levelIndex] : 0;
            }

            return manaCosts.TryGetValue(unit, out var set) && set.TryGetValue(LevelKey(abilityId, levelIndex), out var mana) ? mana : DeclaredManaCost(abilityId, levelIndex);
        }

        /// <summary>Sets the mana cost of a unit's ability at a level.</summary>
        public void SetAbilityManaCost(unit unit, int abilityId, int levelIndex, int mana)
        {
            var instance = NewestItemInstance(unit, abilityId);
            if (instance != null)
            {
                PutNumber(instance.ManaCosts, levelIndex, mana);
                return;
            }

            if (!manaCosts.TryGetValue(unit, out var set))
            {
                set = new Dictionary<long, int>();
                manaCosts[unit] = set;
            }

            set[LevelKey(abilityId, levelIndex)] = mana;
        }

        /// <summary>A unit starts to cast an ability: the channel event, delivered when the runtime listens for spells; a stop before TakeEffect ends it with its endcast inside the stop.</summary>
        public void StartCasting(unit unit, int abilityId, unit? target = null, float x = 0.0f, float y = 0.0f)
        {
            casting[unit] = abilityId;
            castAims[unit] = new CastAim { Target = target, X = x, Y = y };
            if (Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellChannel(unit, abilityId, target, x, y);
            }
        }

        /// <summary>The spell a unit started to cast takes effect (the effect event), when it was not stopped; whether it did. The event has the target and point StartCasting was given, as the game's has, unless this call gives a target or a point of its own (not 0, 0).</summary>
        public bool TakeEffect(unit unit, int abilityId, unit? target = null, float x = 0.0f, float y = 0.0f)
        {
            if (!casting.TryGetValue(unit, out var started) || started != abilityId)
            {
                return false;
            }

            casting.Remove(unit);
            if (castAims.TryGetValue(unit, out var aim))
            {
                castAims.Remove(unit);
                if (target == null && x == 0.0f && y == 0.0f)
                {
                    target = aim.Target;
                    x = aim.X;
                    y = aim.Y;
                }
            }

            if (Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellEffect(unit, abilityId, target, x, y);
            }

            return true;
        }

        /// <summary>The units given the summoned type.</summary>
        public HashSet<unit> Summoned = new HashSet<unit>();

        /// <summary>The seconds of timed life given each unit.</summary>
        public Dictionary<unit, float> TimedLives = new Dictionary<unit, float>();

        /// <summary>Gives a unit the summoned type.</summary>
        public void MakeSummoned(unit unit)
        {
            Summoned.Add(unit);
        }

        /// <summary>When each unit's timed life ends, in the world's time; Advance kills the unit then.</summary>
        private readonly Dictionary<unit, float> timedEnds = new Dictionary<unit, float>();

        /// <summary>The buff id last given to each unit by ApplyTimedLife.</summary>
        public readonly Dictionary<unit, int> TimedLifeBuffs = new Dictionary<unit, int>();

        /// <summary>Records a unit's timed life, which ends that many seconds from now (Advance kills the unit then); with one already running, the earlier of the two ends holds, as in the game (12-04). ExpireTimedLife ends it at once.</summary>
        public void ApplyTimedLife(unit unit, float seconds, int buffId = 0)
        {
            if (timedEnds.TryGetValue(unit, out var end) && end <= Time + seconds)
            {
                return;
            }

            TimedLives[unit] = seconds;
            TimedLifeBuffs[unit] = buffId;
            timedEnds[unit] = Time + seconds;
        }

        /// <summary>A unit's timed life runs out: it dies with no killer, as in the game (seen 11-08).</summary>
        public void ExpireTimedLife(unit unit)
        {
            TimedLives.Remove(unit);
            timedEnds.Remove(unit);
            SlayUnit(unit);
        }

        /// <summary>The unit whose timed life ends first, at or before a time; false when none does.</summary>
        private bool NextTimedEnd(float target, out unit first, out float end)
        {
            first = null!;
            end = 0.0f;
            var found = false;
            foreach (var pair in timedEnds)
            {
                if (pair.Value <= target + 0.001f && (!found || pair.Value < end))
                {
                    first = pair.Key;
                    end = pair.Value;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Whether an ability the unit has was marked a hero skill.</summary>
        public bool IsHeroAbility(unit unit, int abilityId)
        {
            return AbilityLevel(unit, abilityId) > 0 && heroAbilities.Contains(abilityId);
        }

        /// <summary>Records a hide-ability call.</summary>
        public void HideAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("hide " + abilityId);
        }

        /// <summary>Records a make-permanent call, and keeps (or stops keeping) the ability through a morph.</summary>
        public void MakeAbilityPermanent(unit unit, int abilityId, bool permanent = true)
        {
            AbilityCalls.Add((permanent ? "permanent " : "unpermanent ") + abilityId);
            if (!permanentAbilities.TryGetValue(unit, out var set))
            {
                if (!permanent)
                {
                    return;
                }

                set = new HashSet<int>();
                permanentAbilities[unit] = set;
            }

            if (permanent)
            {
                set.Add(abilityId);
            }
            else
            {
                set.Remove(abilityId);
            }
        }

        /// <summary>Records a remove-ability call, takes the ability from those code gave the unit, and answers whether it had it. The game fires the end-cast of a spell being cast inside the call (seen 11-02); this world fires it for every ability the unit had, which Moonwell passes over unless a cast of that ability is running.</summary>
        public bool RemoveAbility(unit unit, int abilityId)
        {
            AbilityCalls.Add("remove " + abilityId);
            var had = OwnAbilityLevel(unit, abilityId) > 0;
            SetAbilityLevel(unit, abilityId, 0);
            if (had)
            {
                ForgetUnitNumbers(unit, abilityId);
            }

            AddedTo(unit).Remove(abilityId);
            if (abilityId == CrowForm && crowFormed.Remove(unit))
            {
                floaters.Add(unit);
            }

            Dummies.AbilityRemoved(unit, abilityId);
            if (had && Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellEnded(unit, abilityId);
            }

            return had;
        }

        /// <summary>Morphs a unit as Metamorphosis or Bear Form does: it loses each ability code gave it that was not made permanent, whose level then reads 0 (seen 10-26), and each is recorded as "stripped".</summary>
        public void Morph(unit u)
        {
            var added = AddedTo(u);
            for (var i = added.Count - 1; i >= 0; i--)
            {
                if (!permanentAbilities.TryGetValue(u, out var permanent) || !permanent.Contains(added[i]))
                {
                    AbilityCalls.Add("stripped " + added[i]);
                    SetAbilityLevel(u, added[i], 0);
                    ForgetUnitNumbers(u, added[i]);
                    added.RemoveAt(i);
                }
            }
        }

        /// <summary>Whether a unit has an ability code gave it, not removed or stripped by a morph since.</summary>
        public bool HasAddedAbility(unit u, int abilityId)
        {
            return AddedTo(u).Contains(abilityId);
        }

        /// <summary>The abilities code gave a unit, in the order given.</summary>
        private List<int> AddedTo(unit u)
        {
            if (!addedAbilities.TryGetValue(u, out var added))
            {
                added = new List<int>();
                addedAbilities[u] = added;
            }

            return added;
        }

        /// <summary>The id of Crow Form (Amrf), whose adding and removing lets a ground unit show a fly height.</summary>
        public static readonly int CrowForm = ObjectTypes.FourCC("Amrf");

        /// <summary>Throws when CallsThrow is set: the runtime called the game about a unit or an item.</summary>
        private void Refuse()
        {
            if (CallsThrow)
            {
                throw new ExpectationFailed("the runtime called the game about a unit or an item");
            }
        }

        /// <summary>Counts a call on an item the world has removed.</summary>
        private void NoteGoneItem(item item)
        {
            if (ItemTypeId(item) == 0)
            {
                GoneCalls++;
            }
        }

        /// <summary>The charges of an item; 1 until set.</summary>
        public int ChargesOf(item item)
        {
            NoteGoneItem(item);
            if (vanishedItems.Contains(item))
            {
                return 0;
            }

            return itemCharges.TryGetValue(item, out var charges) ? charges : 1;
        }

        /// <summary>Sets the charges of an item and records "charges".</summary>
        public void SetCharges(item item, int charges)
        {
            NoteGoneItem(item);
            itemCharges[item] = charges;
            ItemCalls.Add("charges " + charges);
        }

        /// <summary>The player that owns an item; neutral passive until set, as a new item's is (seen 10-21), null once LoseItemOwner has been called for it.</summary>
        public player ItemOwnerOf(item item)
        {
            NoteGoneItem(item);
            var slot = itemSlots.TryGetValue(item, out var kept) ? kept : NeutralPassive;
            if (slot < 0)
            {
                return null!;
            }

            return PlayerAt(slot);
        }

        /// <summary>Makes the game give no owner for an item, as it may for an item nobody owns.</summary>
        public void LoseItemOwner(item item)
        {
            itemSlots[item] = -1;
        }

        /// <summary>Whether a unit has an item in a slot.</summary>
        public bool CarriesItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether an item is in a unit's slots or bag; false once it is removed or vanished, as the game's IsItemOwned.</summary>
        public bool IsItemHeld(item item)
        {
            NoteGoneItem(item);
            if (ItemTypeId(item) == 0)
            {
                return false;
            }

            if (bagged.Contains(item) || dropping.Contains(item))
            {
                return true;
            }

            foreach (var slots in inventories.Values)
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == item)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Moves an item to another, empty slot of the unit, as the game does when the player drags it; the game fires a drop for it (seen 10-15) while the unit still has the item.</summary>
        public void MoveItemSlot(unit unit, item item, int toSlot)
        {
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    slots[i] = null!;
                    slots[toSlot] = item;
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    return;
                }
            }
        }

        /// <summary>Sets the player of an item and records "owner" with the slot and False, since the item's colour is left alone.</summary>
        public void SetItemOwner(item item, player player)
        {
            NoteGoneItem(item);
            itemSlots[item] = SlotOf(player);
            ItemCalls.Add("owner " + SlotOf(player) + " False");
        }

        /// <summary>The x of an item; 0 until placed.</summary>
        public float ItemX(item item)
        {
            NoteGoneItem(item);
            return !vanishedItems.Contains(item) && itemPlaces.TryGetValue(item, out var place) ? place[0] : 0.0f;
        }

        /// <summary>The y of an item; 0 until placed.</summary>
        public float ItemY(item item)
        {
            NoteGoneItem(item);
            return !vanishedItems.Contains(item) && itemPlaces.TryGetValue(item, out var place) ? place[1] : 0.0f;
        }

        /// <summary>The place (x, y) the game puts every moved item at when set, as it snaps a place on a tree or past the edge to a pathable spot (seen 10-21); null puts it where it was asked.</summary>
        public float[]? ItemLandsAt;

        /// <summary>Moves an item to the place given, or to <see cref="ItemLandsAt"/> when set, and records "move".</summary>
        public void MoveItem(item item, float x, float y)
        {
            NoteGoneItem(item);
            itemPlaces[item] = ItemLandsAt != null ? new float[] { ItemLandsAt[0], ItemLandsAt[1] } : new float[] { x, y };
            ItemCalls.Add("move");
        }

        /// <summary>The items in a unit's 3.0 bag or equipment slots: held, though the unit does not count them as carried.</summary>
        private readonly HashSet<item> bagged = new HashSet<item>();

        /// <summary>The items a dying unit is dropping: out of their slots, but still held while their drop events run (seen 11-02).</summary>
        private readonly HashSet<item> dropping = new HashSet<item>();

        /// <summary>Puts an item in a unit's bag, as the game does when a hero with six full slots gets one: a pick-up event, when it is listened for, while UnitHasItem reads false (seen 10-28 and 11-02).</summary>
        public void PutInBag(unit unit, item item)
        {
            bagged.Add(item);
            ListOf(bags, unit).Add(item);
            StampHeld(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }
        }

        /// <summary>The items in a unit's 3.0 equipment slots, which are also in <see cref="bagged"/>, as both are held.</summary>
        private readonly HashSet<item> equipped = new HashSet<item>();

        /// <summary>The item type ids that are powerups: the game uses one up as a unit picks it up.</summary>
        public HashSet<int> PowerupTypes { get; } = new HashSet<int>();

        /// <summary>Whether an item is a powerup: its type id is one of <see cref="PowerupTypes"/>.</summary>
        public bool IsPowerup(item item)
        {
            return itemTypes.TryGetValue(item, out var typeId) && PowerupTypes.Contains(typeId);
        }

        /// <summary>Whether an item is in a unit's 3.0 bag, not its equipment slots. Throws for a powerup (seen 12-03) and for an item a dying unit is dropping (seen 12-06), as the game crashes on them.</summary>
        public bool IsInBag(item item)
        {
            RefusePowerup(item, "IsItemInBag");
            RefuseDeathDrop(item, "IsItemInBag");

            return bagged.Contains(item) && !equipped.Contains(item);
        }

        /// <summary>Moves an item from a unit's slots into its bag, as the game does: a drop while the unit still has it, then a pick-up (seen 10-21).</summary>
        public void MoveToBag(unit unit, item item)
        {
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    slots[i] = null!;
                    break;
                }
            }

            PutInBag(unit, item);
        }

        /// <summary>Equips an item from a unit's bag, as the game does: a drop, then a pick-up into the equipment slots (seen 10-21).</summary>
        public void Equip(unit unit, item item)
        {
            if (Listening.Contains(GameEvent.Drop))
            {
                Inbound.Dropped(unit, item);
            }

            ListOf(bags, unit).Remove(item);
            ListOf(gear, unit).Add(item);
            bagged.Add(item);
            equipped.Add(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }
        }

        /// <summary>Each unit's bag and equipment slots, in slot order.</summary>
        private readonly Dictionary<unit, List<item>> bags = new Dictionary<unit, List<item>>(), gear = new Dictionary<unit, List<item>>();

        /// <summary>The bag size of each unit given one; 0 for the rest.</summary>
        public Dictionary<unit, int> BagSizes = new Dictionary<unit, int>();

        private static List<item> ListOf(Dictionary<unit, List<item>> lists, unit unit)
        {
            if (!lists.TryGetValue(unit, out var list))
            {
                list = new List<item>();
                lists[unit] = list;
            }

            return list;
        }

        /// <summary>Whether an item is in a unit's equipment slots. Throws for a powerup and for an item a dying unit is dropping, as <see cref="IsInBag"/> does.</summary>
        public bool IsEquipped(item item)
        {
            RefusePowerup(item, "IsItemEquipped");
            RefuseDeathDrop(item, "IsItemEquipped");
            return equipped.Contains(item);
        }

        /// <summary>UnitEquipItem as the game does it: an item held in the six slots or the bag is dropped first, then picked up into the equipment slots (seen 11-08); the equipment type is not looked at. A unit equips only with both the equipment slots (AEqu) and the bag (AIni), at its type or added in play; with one of them the call does nothing, the item stays where it was and no event fires (seen 12-14).</summary>
        public void EquipItem(unit unit, item item)
        {
            if (AbilityLevel(unit, EquipmentSlotsAbility) <= 0 || BagSizeOf(unit) <= 0)
            {
                return;
            }

            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    slots[i] = null!;
                    ListOf(gear, unit).Add(item);
                    bagged.Add(item);
                    equipped.Add(item);
                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    FireEquip(unit, item);
                    return;
                }
            }

            if (bagged.Contains(item))
            {
                Equip(unit, item);
                FireEquip(unit, item);
                return;
            }

            ListOf(gear, unit).Add(item);
            bagged.Add(item);
            equipped.Add(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }

            FireEquip(unit, item);
        }

        /// <summary>The equip event the game fires after a move into the equipment slots, by code or by hand (seen 11-08 and 11-09).</summary>
        private void FireEquip(unit unit, item item)
        {
            if (Listening.Contains(GameEvent.Equip))
            {
                Inbound.EquipEvent(unit, item);
            }
        }

        /// <summary>The player drags an item from the bag into the equipment slots in the 3.0 panel: only the equip event, no drop or pick-up (probe 11-09).</summary>
        public void EquipByHand(unit unit, item item)
        {
            ListOf(bags, unit).Remove(item);
            ListOf(gear, unit).Add(item);
            equipped.Add(item);
            FireEquip(unit, item);
        }

        /// <summary>The player drags an equipped item back into the bag in the 3.0 panel: only the unequip event, which names no item (probe 11-09).</summary>
        public void UnequipByHand(unit unit, item item)
        {
            equipped.Remove(item);
            ListOf(gear, unit).Remove(item);
            ListOf(bags, unit).Add(item);
            if (Listening.Contains(GameEvent.Equip))
            {
                Inbound.UnequipEvent(unit);
            }
        }

        /// <summary>UnitUnequipItem as the game does it: a drop, then a pick-up into the bag (seen 11-08).</summary>
        public void UnequipItem(unit unit, item item)
        {
            if (!equipped.Contains(item))
            {
                return;
            }

            if (Listening.Contains(GameEvent.Drop))
            {
                Inbound.Dropped(unit, item);
            }

            equipped.Remove(item);
            ListOf(gear, unit).Remove(item);
            ListOf(bags, unit).Add(item);
            if (Listening.Contains(GameEvent.PickUp))
            {
                Inbound.PickedUp(unit, item);
            }

            if (Listening.Contains(GameEvent.Equip))
            {
                Inbound.UnequipEvent(unit);
            }
        }

        /// <summary>The item in an equipment slot, in the order the unit equipped them.</summary>
        public item? ItemInEquipmentSlot(unit unit, int slot)
        {
            var list = ListOf(gear, unit);
            return slot < list.Count ? list[slot] : null;
        }

        /// <summary>The item in a bag slot, in the order it went in.</summary>
        public item? ItemInBagSlot(unit unit, int slot)
        {
            var list = ListOf(bags, unit);
            return slot < list.Count ? list[slot] : null;
        }

        /// <summary>The ability that gives a unit the 3.0 equipment slots, Equipment Slots (Hero).</summary>
        private static readonly int EquipmentSlotsAbility = ObjectTypes.FourCC("AEqu");

        /// <summary>The ability that gives a unit the 3.0 bag, Expanded Inventory.</summary>
        private static readonly int ExpandedInventoryAbility = ObjectTypes.FourCC("AIni");

        /// <summary>A unit's bag size: BagSizes when one is set, else 30 for a unit with the bag ability (AIni, 30 seen 11-08, also when added in play, seen 12-14), else 0.</summary>
        public int BagSizeOf(unit unit)
        {
            if (BagSizes.TryGetValue(unit, out var size))
            {
                return size;
            }

            return AbilityLevel(unit, ExpandedInventoryAbility) > 0 ? 30 : 0;
        }

        /// <summary>Puts an item in a slot of a unit without the game telling anyone, as when the item was there before the runtime came.</summary>
        public void PutInSlot(unit unit, int slot, item item)
        {
            SlotsOf(unit)[slot] = item;
            StampHeld(item);
        }

        /// <summary>Counts a call on a unit the world or the runtime has removed.</summary>
        private void NoteGone(unit unit)
        {
            if (UnitTypeId(unit) == 0 || RemovedUnits.Contains(unit))
            {
                GoneCalls++;
            }
        }

        /// <summary>A value kept for a unit; 0 when none was set.</summary>
        private float Kept(Dictionary<unit, float> values, unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0.0f;
            }

            return values.TryGetValue(unit, out var value) ? value : 0.0f;
        }

        /// <summary>The life of a unit; 0 until set.</summary>
        public float LifeOf(unit unit)
        {
            return Kept(lives, unit);
        }

        /// <summary>Sets the life of a unit; above the most life, once one is set, it is clamped to it (seen 10-21); 0.405 or less kills it as KillUnit does (seen 10-20).</summary>
        public void SetLife(unit unit, float life)
        {
            NoteGone(unit);
            if (life <= 0.405f)
            {
                Die(unit, null);
                return;
            }

            lives[unit] = maxLives.TryGetValue(unit, out var most) && life > most ? most : life;
        }

        /// <summary>The most life of a unit; 0 until set.</summary>
        public float MaxLifeOf(unit unit)
        {
            return Kept(maxLives, unit);
        }

        /// <summary>Sets the most life of a unit, as given.</summary>
        public void SetMaxLife(unit unit, float life)
        {
            NoteGone(unit);
            maxLives[unit] = (int)life;
            if (lives.TryGetValue(unit, out var kept) && kept > (int)life)
            {
                lives[unit] = (int)life;
            }
        }

        /// <summary>The mana of a unit; 0 until set.</summary>
        public float ManaOf(unit unit)
        {
            return Kept(manas, unit);
        }

        /// <summary>Sets the mana of a unit; above the most mana, once one is set, it is clamped to it (seen 10-21).</summary>
        public void SetMana(unit unit, float mana)
        {
            NoteGone(unit);
            manas[unit] = maxManas.TryGetValue(unit, out var most) && mana > most ? most : mana;
        }

        /// <summary>The most mana of a unit; 0 until set.</summary>
        public float MaxManaOf(unit unit)
        {
            return Kept(maxManas, unit);
        }

        /// <summary>Sets the most mana of a unit, as given.</summary>
        public void SetMaxMana(unit unit, float mana)
        {
            NoteGone(unit);
            maxManas[unit] = (int)mana;
            if (manas.TryGetValue(unit, out var kept) && kept > (int)mana)
            {
                manas[unit] = (int)mana;
            }
        }

        /// <summary>The x of a unit; 0 until set.</summary>
        public float UnitX(unit unit)
        {
            return Kept(unitXs, unit);
        }

        /// <summary>The y of a unit; 0 until set.</summary>
        public float UnitY(unit unit)
        {
            return Kept(unitYs, unit);
        }

        /// <summary>Sets the player of a unit and records "owner" with the slot and colour change flag; delivers the change-owner event inside the call when listened for, as Charm's would come. First it ends the unit's channel, as the game stops a unit it gives away, before the change (seen 11-03).</summary>
        public void SetOwner(unit unit, player player, bool changeColor = true)
        {
            NoteGone(unit);
            Dummies.Stopped(unit);

            // The game gives a living unit it gives away a stop inside the call, before the change; to its own owner nothing (seen 11-08).
            if (!dead.Contains(unit) && (!unitSlots.TryGetValue(unit, out var before) || before != SlotOf(player)))
            {
                DeliverOrder(unit, 851972, OrderKind.None, 0f, 0f, null, null);
            }

            var previous = unitSlots.TryGetValue(unit, out var had) ? PlayerAt(had) : null;
            unitSlots[unit] = SlotOf(player);
            UnitCalls.Add("owner " + SlotOf(player) + " " + changeColor);
            if (Listening.Contains(GameEvent.OwnerChange))
            {
                Inbound.OwnerChanged(unit, previous);
            }
        }

        /// <summary>Puts a unit at the place, and records a "move"; a unit with an order gets a stop event and is left idle, as SetUnitPosition does (seen 11-03).</summary>
        public void MoveUnit(unit unit, float x, float y)
        {
            NoteGone(unit);
            UnitCalls.Add("move");
            unitXs[unit] = x;
            unitYs[unit] = y;
            if (CurrentOrderOf(unit) != 0)
            {
                DeliverOrder(unit, 851972, OrderKind.None, 0f, 0f, null, null);
            }

            TellPlace(unit);
        }

        /// <summary>Puts a unit at the place, and records a "place".</summary>
        public void PlaceUnit(unit unit, float x, float y)
        {
            NoteGone(unit);
            UnitCalls.Add("place");
            unitXs[unit] = x;
            unitYs[unit] = y;
            TellPlace(unit);
        }

        /// <summary>The facing of a unit; 0 until set.</summary>
        public float FacingOf(unit unit)
        {
            return Kept(facings, unit);
        }

        /// <summary>Records a "turn" and the facing asked for in TurnTargets; the unit's facing stays, since a turn takes time.</summary>
        public void TurnUnit(unit unit, float degrees)
        {
            NoteGone(unit);
            UnitCalls.Add("turn");
            TurnTargets[unit] = degrees;
        }

        /// <summary>Sets the facing of a unit, and records a "face-now".</summary>
        public void FaceUnitNow(unit unit, float degrees)
        {
            NoteGone(unit);
            UnitCalls.Add("face-now");
            facings[unit] = degrees;
        }

        /// <summary>Sets the level the world gives a unit.</summary>
        public void SetLevel(unit unit, int level)
        {
            levels[unit] = level;
        }

        /// <summary>The level of a unit; 1 until set.</summary>
        public int LevelOf(unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0;
            }

            return levels.TryGetValue(unit, out var level) ? level : 1;
        }

        /// <summary>Whether a unit has not been killed and is not gone: one given to RemoveUnit reads alive for the rest of its frame, and not alive from the next (seen 11-06).</summary>
        public bool IsAlive(unit unit)
        {
            NoteGone(unit);
            return !dead.Contains(unit) && !vanishedUnits.Contains(unit);
        }

        /// <summary>Kills a unit as the game does: the unit is dead with life 0, and when deaths are listened for, its death is delivered inside the call, with no killer; killing a dead unit does nothing.</summary>
        public void SlayUnit(unit unit)
        {
            NoteGone(unit);
            KillCalls++;
            KillsExploding.Add(explodedUnits.Contains(unit));
            Die(unit, null);
        }

        /// <summary>Kills a unit by a hit of the damage package's fake, with the source as the killer, as a killing hit's death comes inside its call (seen 10-20).</summary>
        public void KillBy(unit unit, unit? killer)
        {
            Die(unit, killer);
        }

        /// <summary>Stands in for what the game gives for a kill (experience and bounty), which it gives after the killing hit's damage event and before the death event (seen 11-20): a case sets it to give them with the world's own calls; it runs with the dying unit and its killer, before the death event, whether or not deaths are listened for.</summary>
        public Action<unit, unit?>? KillGift;

        /// <summary>The death itself, for KillUnit, for a life set to 0.405 or less and for damage: life 0, the death inside the call when deaths are listened for, and nothing for a unit already dead (seen 10-21).</summary>
        private void Die(unit unit, unit? killer)
        {
            if (!dead.Add(unit))
            {
                // A second KillUnit on the dead unit fires nothing (seen 10-21).
                return;
            }

            lives[unit] = 0.0f;
            UnitDied?.Invoke(unit);
            Spending.UnitHeard(unit);
            // Its channel's end-cast comes inside the kill (seen 11-06); before the death event is this fake's guess.
            Dummies.Stopped(unit);
            DropAll(unit);
            GameBuffs.TakeAll(unit);
            KillGift?.Invoke(unit, killer);
            if (Listening.Contains(GameEvent.Death))
            {
                Inbound.Died(unit, killer);
            }
        }

        /// <summary>Drops a dying unit's items as the game drops a footman's: before the death event, last slot first, each out of its slot but still held when its drop event fires, while the unit is already dead, then at the unit's place (seen 11-02). A hero keeps its items, with no event; the game decides by the inventory ability, so a unit given a hero's inventory keeps them too.</summary>
        private void DropAll(unit unit)
        {
            if (heroes.TryGetValue(unit, out var isHero) && isHero)
            {
                return;
            }

            var slots = SlotsOf(unit);
            for (var i = slots.Length - 1; i >= 0; i--)
            {
                var carried = slots[i];
                if (carried != null)
                {
                    slots[i] = null!;
                    dropping.Add(carried);
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, carried);
                    }

                    dropping.Remove(carried);
                    LandAt(unit, carried);
                }
            }
        }

        /// <summary>The calls that changed a hero, in turn, as a word and its values: "experience 500 True", "add-experience -200 True", "level 5 True", "strip 3", "strength 30 True", "skill-points 3", "revive 100 200 True".</summary>
        public List<string> HeroCalls = new List<string>();

        /// <summary>The experience of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int> experiences = new Dictionary<unit, int>();

        /// <summary>The base strength, agility and intelligence of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int[]> stats = new Dictionary<unit, int[]>();

        /// <summary>The bonus to strength, agility and intelligence of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int[]> statBonuses = new Dictionary<unit, int[]>();

        /// <summary>The skill points of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int> skillPoints = new Dictionary<unit, int>();

        /// <summary>Sets the base strength, agility and intelligence the world gives a hero.</summary>
        public void SetStats(unit hero, int strength, int agility, int intelligence)
        {
            stats[hero] = new int[] { strength, agility, intelligence };
        }

        /// <summary>Sets the bonus to strength, agility and intelligence the world gives a hero.</summary>
        public void SetStatBonuses(unit hero, int strength, int agility, int intelligence)
        {
            statBonuses[hero] = new int[] { strength, agility, intelligence };
        }

        /// <summary>Sets the skill points the world gives a hero.</summary>
        public void SetSkillPoints(unit hero, int points)
        {
            skillPoints[hero] = points;
        }

        /// <summary>The experience of a hero; 0 until set.</summary>
        public int ExperienceOf(unit hero)
        {
            NoteGone(hero);
            return !vanishedUnits.Contains(hero) && experiences.TryGetValue(hero, out var experience) ? experience : 0;
        }

        /// <summary>Sets the experience of a hero, and records an "experience". It only raises, as SetHeroXP (seen 10-21): a lower value changes nothing. A higher one gives the levels that come with it (seen 11-02).</summary>
        public void SetExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("experience " + experience + " " + Flag(showEffect));
            if (experience > ExperienceOf(hero))
            {
                GiveExperience(hero, experience);
            }
        }

        /// <summary>Adds experience to a hero, or takes it with a negative amount, and records an "add-experience": AddHeroXP with -400 lowers the experience but not the level (seen 10-21), and more gives the levels that come with it (seen 11-02); it stops at 0 (assumed). At the top level it changes nothing (seen 11-02; for a negative amount, assumed).</summary>
        public void AddExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("add-experience " + experience + " " + Flag(showEffect));
            if (LevelOf(hero) >= HeroTable.Experience.Length)
            {
                return;
            }

            var now = ExperienceOf(hero) + experience;
            GiveExperience(hero, now < 0 ? 0 : now);
        }

        /// <summary>Sets a hero's experience, which stops at the top level's (seen 10-21 and 11-02), and raises the hero to the level of the experience table it reaches; a lower experience keeps the level.</summary>
        private void GiveExperience(unit hero, int experience)
        {
            var table = HeroTable.Experience;
            var top = table[table.Length - 1];
            var now = experience > top ? top : experience;
            experiences[hero] = now;
            var level = 1;
            while (level < table.Length && now >= table[level])
            {
                level++;
            }

            if (level > LevelOf(hero))
            {
                RaiseLevel(hero, level);
            }
        }

        /// <summary>Gives a hero the level and that level's experience, and records a "level". It only raises and stops at the top level, as SetHeroLevel (seen 10-21 and 11-02): a lower level changes nothing.</summary>
        public void LevelHero(unit hero, int level, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("level " + level + " " + Flag(showEffect));
            var table = HeroTable.Experience;
            var reached = level < table.Length ? level : table.Length;
            if (reached > LevelOf(hero))
            {
                experiences[hero] = table[reached - 1];
                RaiseLevel(hero, reached);
            }
        }

        /// <summary>Raises a hero to a level and fires one level event inside the call, as the game does for a jump of several levels (seen 11-02), when the runtime listens for it.</summary>
        private void RaiseLevel(unit hero, int level)
        {
            levels[hero] = level;
            if (Listening.Contains(GameEvent.HeroLevel))
            {
                LevelEvents++;
                Inbound.HeroLevel(hero);
            }
        }

        /// <summary>Has a hero learn a skill, as SelectHeroSkill does: with a skill point, the ability's level goes up by one and the skill event fires inside the call, before the point is spent (seen 11-02); with none, nothing happens. Answers whether it learned.</summary>
        public bool LearnSkill(unit hero, int abilityId)
        {
            var points = SkillPointsOf(hero);
            if (points <= 0 || (levelCounts.TryGetValue(abilityId, out var most) && AbilityLevel(hero, abilityId) >= most))
            {
                return false;
            }

            SetAbilityLevel(hero, abilityId, AbilityLevel(hero, abilityId) + 1);
            if (Listening.Contains(GameEvent.HeroSkill))
            {
                Inbound.HeroSkill(hero, abilityId);
            }

            skillPoints[hero] = points - 1;
            return true;
        }

        /// <summary>Takes levels from a hero, down to 1, and records a "strip": UnitStripHeroLevel lowers the level and sets the experience to the lower level's (seen 11-02). What it does to the skill points is not modelled.</summary>
        public void StripLevels(unit hero, int count)
        {
            NoteGone(hero);
            HeroCalls.Add("strip " + count);
            var now = LevelOf(hero) - count;
            var level = now < 1 ? 1 : now;
            levels[hero] = level;
            var table = HeroTable.Experience;
            experiences[hero] = table[(level < table.Length ? level : table.Length) - 1];
        }

        /// <summary>A stat of a hero, 0 until set: which is 0 for strength, 1 for agility and 2 for intelligence.</summary>
        private int StatOf(unit hero, int which, bool withBonus)
        {
            NoteGone(hero);
            if (vanishedUnits.Contains(hero))
            {
                return 0;
            }

            var value = stats.TryGetValue(hero, out var set) ? set[which] : 0;
            if (withBonus && statBonuses.TryGetValue(hero, out var bonus))
            {
                value += bonus[which];
            }

            return value;
        }

        /// <summary>Sets a base stat of a hero, and records its name with the value and that it is for good.</summary>
        private void SetStat(unit hero, int which, string name, int value)
        {
            NoteGone(hero);
            HeroCalls.Add(name + " " + value + " " + Flag(true));
            if (!stats.TryGetValue(hero, out var set))
            {
                set = new int[3];
                stats[hero] = set;
            }

            set[which] = value;
        }

        /// <summary>The strength of a hero.</summary>
        public int StrengthOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 0, withBonus);
        }

        /// <summary>The agility of a hero.</summary>
        public int AgilityOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 1, withBonus);
        }

        /// <summary>The intelligence of a hero.</summary>
        public int IntelligenceOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 2, withBonus);
        }

        /// <summary>Sets the base strength of a hero.</summary>
        public void SetStrength(unit hero, int strength)
        {
            SetStat(hero, 0, "strength", strength);
        }

        /// <summary>Sets the base agility of a hero.</summary>
        public void SetAgility(unit hero, int agility)
        {
            SetStat(hero, 1, "agility", agility);
        }

        /// <summary>Sets the base intelligence of a hero.</summary>
        public void SetIntelligence(unit hero, int intelligence)
        {
            SetStat(hero, 2, "intelligence", intelligence);
        }

        /// <summary>The skill points of a hero; 0 until set.</summary>
        public int SkillPointsOf(unit hero)
        {
            NoteGone(hero);
            return !vanishedUnits.Contains(hero) && skillPoints.TryGetValue(hero, out var points) ? points : 0;
        }

        /// <summary>Adds skill points to a hero and records "skill-points"; true unless the points would go below 0, which leaves them as they were.</summary>
        public bool AddSkillPoints(unit hero, int delta)
        {
            NoteGone(hero);
            HeroCalls.Add("skill-points " + delta);
            var now = SkillPointsOf(hero) + delta;
            if (now < 0)
            {
                return false;
            }

            skillPoints[hero] = now;
            return true;
        }

        /// <summary>Revives a dead hero at the place, with full life but its mana as it was (seen 10-21), and records a "revive"; false for a hero that is not dead.</summary>
        public bool ReviveAt(unit hero, float x, float y, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("revive " + (int)x + " " + (int)y + " " + Flag(showEffect));
            if (!dead.Remove(hero))
            {
                return false;
            }

            unitXs[hero] = x;
            unitYs[hero] = y;
            lives[hero] = maxLives.TryGetValue(hero, out var most) ? most : 0.0f;
            PlaceReset?.Invoke(hero);
            UnitRevived?.Invoke(hero);
            if (Listening.Contains(GameEvent.Revive))
            {
                Inbound.Revived(hero);
            }

            return true;
        }

        /// <summary>Brings a dead hero back as an Ankh of Reincarnation does (seen 12-09): alive again at its place with the life given, and no revive event, as the game fires none.</summary>
        public bool Reincarnate(unit hero, float life)
        {
            NoteGone(hero);
            if (!dead.Remove(hero))
            {
                return false;
            }

            lives[hero] = life;
            UnitRevived?.Invoke(hero);
            return true;
        }

        /// <summary>A flag as the hero calls record it: "True" or "False", the same on .NET and in Lua.</summary>
        private static string Flag(bool value)
        {
            return value ? "True" : "False";
        }

        /// <summary>Whether a unit is paused.</summary>
        public bool IsPausedUnit(unit unit)
        {
            NoteGone(unit);
            return !vanishedUnits.Contains(unit) && PausedUnits.Contains(unit);
        }

        /// <summary>Pauses or unpauses a unit.</summary>
        public void SetPaused(unit unit, bool paused)
        {
            NoteGone(unit);
            PausedUnits.Remove(unit);
            if (paused)
            {
                PausedUnits.Add(unit);
            }
        }

        /// <summary>The scale of a unit as the game's native reads it (<c>UNIT_RF_SCALING_VALUE</c>): what <see cref="ScaleUnit"/> set, else the machine's own scale of the unit's type (<see cref="SetMachineScale"/>), else the type's declared <c>usca</c>, else 1.</summary>
        public float ScaleOf(unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0.0f;
            }

            if (scales.TryGetValue(unit, out var scale))
            {
                return scale;
            }

            var typeId = UnitTypeId(unit);
            if (machineScales.TryGetValue(typeId, out var own))
            {
                return own;
            }

            return TypeValue(typeId, "usca") is float declared && declared > 0.0f ? declared : 1.0f;
        }

        /// <summary>Makes the game's native read another scale for a unit type than its declared one, for units that were not scaled: what a machine in another graphics mode reads, where the game keeps a type's scale for each mode. The data the map's synced code reads is not changed.</summary>
        public void SetMachineScale(int typeId, float scale)
        {
            machineScales[typeId] = scale;
        }

        /// <summary>Sets the scale of a unit, and counts the call.</summary>
        public void ScaleUnit(unit unit, float scale)
        {
            NoteGone(unit);
            ScaleCalls++;
            scales[unit] = scale;
        }

        /// <summary>The name of a unit; "" until set.</summary>
        public string UnitNameOf(unit unit)
        {
            NoteGone(unit);
            return !vanishedUnits.Contains(unit) && unitNames.TryGetValue(unit, out var name) ? name : "";
        }

        /// <summary>Sets the name of a unit, and records a "rename".</summary>
        public void RenameUnit(unit unit, string name)
        {
            NoteGone(unit);
            UnitCalls.Add("rename");
            unitNames[unit] = name;
        }

        /// <summary>The icon of an object type: the one set with <see cref="SetIcon"/>, else the one its declared values hold (a unit's, ability's, item's, buff's or upgrade's); "" for an id with neither.</summary>
        public string IconOf(int typeId)
        {
            return unitIcons.TryGetValue(typeId, out var icon) ? icon : DeclaredText(typeId, "uico", "aart", "iico", "fart", "gar1");
        }

        /// <summary>The name of an object type: the one set with <see cref="SetObjectName"/>, else the one its declared values hold (a unit's, item's, ability's, buff's, destructable's or upgrade's); "" for an id with neither.</summary>
        public string ObjectNameOf(int objectId)
        {
            return objectNames.TryGetValue(objectId, out var name) ? name : DeclaredText(objectId, "unam", "anam", "gnam", "fnam", "bnam");
        }

        /// <summary>The first of the declared text fields of a type that holds a text; "" when none does.</summary>
        private string DeclaredText(int typeId, params string[] fields)
        {
            foreach (var field in fields)
            {
                if (TypeValue(typeId, field) is string text)
                {
                    return text;
                }
            }

            return "";
        }

        /// <summary>Sets the name the game gives for an object type, as an ability's.</summary>
        public void SetObjectName(int objectId, string name)
        {
            objectNames[objectId] = name;
        }

        /// <summary>Sets the icon the game gives for a unit type.</summary>
        public void SetIcon(int typeId, string icon)
        {
            unitIcons[typeId] = icon;
        }

        /// <summary>The proper name of a hero; "" until set.</summary>
        public string ProperNameOf(unit hero)
        {
            NoteGone(hero);
            return !vanishedUnits.Contains(hero) && properNames.TryGetValue(hero, out var name) ? name : "";
        }

        /// <summary>Sets the proper name of a hero, and records a "proper-name".</summary>
        public void SetProperName(unit hero, string name)
        {
            NoteGone(hero);
            HeroCalls.Add("proper-name " + name);
            properNames[hero] = name;
        }

        /// <summary>Keeps the four values a unit was tinted with.</summary>
        public void TintUnit(unit unit, int red, int green, int blue, int alpha)
        {
            NoteGone(unit);
            Tints[unit] = new int[] { red, green, blue, alpha };
        }

        /// <summary>Keeps the player colour a unit was given.</summary>
        public void SetUnitTeamColor(unit unit, int color)
        {
            NoteGone(unit);
            TeamColors[unit] = color;
        }

        /// <summary>Records an animation played by name, or queued.</summary>
        public void AnimateUnit(unit unit, string name, bool queued)
        {
            Animated(unit, (queued ? "queue " : "play ") + name);
        }

        /// <summary>Records an animation played by index.</summary>
        public void AnimateUnitByIndex(unit unit, int index)
        {
            Animated(unit, "index " + index);
        }

        /// <summary>Records an animation speed.</summary>
        public void SetUnitAnimationSpeed(unit unit, float speed)
        {
            Animated(unit, "speed " + speed.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Records a tag added or removed.</summary>
        public void TagUnitAnimation(unit unit, string tag, bool add)
        {
            Animated(unit, (add ? "tag " : "untag ") + tag);
        }

        private void Animated(unit unit, string what)
        {
            NoteGone(unit);
            if (!UnitAnimations.TryGetValue(unit, out var asked))
            {
                asked = new List<string>();
                UnitAnimations[unit] = asked;
            }

            asked.Add(what);
        }

        /// <summary>Hides a unit (into HiddenUnits) or shows it.</summary>
        public void SetUnitShown(unit unit, bool shown)
        {
            HiddenUnits.Remove(unit);
            if (!shown)
            {
                HiddenUnits.Add(unit);
            }
        }

        /// <summary>The units put away for a pool, in order.</summary>
        public List<unit> PutAwayUnits = new List<unit>();

        /// <summary>Puts a unit away for a pool: recorded, given to the keeper and hidden.</summary>
        public void PutAway(unit unit, player keeper)
        {
            PutAwayUnits.Add(unit);
            ((IWorld)this).SetOwner(unit, keeper);
            SetUnitShown(unit, false);
        }

        /// <summary>Takes off positive and/or negative game buffs of a unit (<see cref="FakeGameBuffs.RemoveMatching"/>).</summary>
        public void RemoveBuffs(unit unit, bool positive, bool negative)
        {
            GameBuffs.RemoveMatching(unit, positive, negative, false, false, false, false, false);
        }

        /// <summary>Takes off the game buffs of a unit that the filters match (<see cref="FakeGameBuffs.RemoveMatching"/>).</summary>
        public void RemoveGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel)
        {
            GameBuffs.RemoveMatching(unit, positive, negative, magic, physical, timedLife, aura, autoDispel);
        }

        /// <summary>How many game buffs of a unit the filters match (<see cref="FakeGameBuffs.CountMatching"/>).</summary>
        public int CountGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel)
        {
            return GameBuffs.CountMatching(unit, positive, negative, magic, physical, timedLife, aura, autoDispel);
        }

        /// <summary>Whether a unit is in HiddenUnits.</summary>
        public bool IsHidden(unit unit)
        {
            return HiddenUnits.Contains(unit);
        }

        /// <summary>One selection change that is waiting to reach the game's events: a unit selected or deselected, or the whole selection cleared.</summary>
        private sealed class PendingSelection
        {
            /// <summary>The game time its events come.</summary>
            internal float Due;

            /// <summary>The unit selected or deselected; null for a clear.</summary>
            internal unit? Unit;

            /// <summary>Whether the unit is selected, not deselected.</summary>
            internal bool Selected;

            /// <summary>The player whose machine made the change.</summary>
            internal player Player = null!;
        }

        /// <summary>The seconds from a selection by code to its events: the game raised them 0.1 to 0.2 s later, none inside the call or in a 0 s timer (game facts, 11-06).</summary>
        private const float SelectionDelay = 0.1f;

        /// <summary>The units the local machine has selected, as the events have told, in order.</summary>
        private readonly List<unit> selectedHere = new List<unit>();

        /// <summary>The selection changes made by code that have not reached their events yet, in order.</summary>
        private readonly List<PendingSelection> pendingSelections = new List<PendingSelection>();

        /// <summary>Records a selection change on the local machine only, and raises the game's selection events a moment later (SelectionDelay) as the game does; a unit that is dead, hidden or has Locust is not selected, with no event (game facts, 11-06).</summary>
        public void SelectFor(player player, unit unit, bool selected)
        {
            if (IsLocal(player))
            {
                SelectionCalls.Add(SlotOf(player) + (selected ? " select" : " deselect"));
                if (!selected || (!dead.Contains(unit) && !HiddenUnits.Contains(unit) && AbilityLevel(unit, LocustAbility) == 0))
                {
                    pendingSelections.Add(new PendingSelection { Due = Time + SelectionDelay, Unit = unit, Selected = selected, Player = player });
                }
            }
        }

        /// <summary>Records a clear on the local machine only; a deselected event comes for each unit selected then, a moment later.</summary>
        public void ClearSelectionFor(player player)
        {
            if (IsLocal(player))
            {
                SelectionCalls.Add(SlotOf(player) + " clear");
                pendingSelections.Add(new PendingSelection { Due = Time + SelectionDelay, Unit = null, Selected = false, Player = player });
            }
        }

        /// <summary>The game's selection event: a player in a slot selects or deselects a unit; delivered when the runtime listens for selections.</summary>
        public void PlayerSelects(unit unit, int slot, bool selected = true)
        {
            if (slot == LocalSlot + MachineShift)
            {
                selectedHere.Remove(unit);
                if (selected)
                {
                    selectedHere.Add(unit);
                }
            }

            if (Listening.Contains(GameEvent.Selection))
            {
                Inbound.Selection(unit, PlayerAt(slot), selected);
            }
        }

        /// <summary>Raises the events of the first waiting selection change when it is due by the time, moving time on to it; false when none is.</summary>
        private bool DeliverSelection(float by)
        {
            if (pendingSelections.Count == 0 || pendingSelections[0].Due > by)
            {
                return false;
            }

            var change = pendingSelections[0];
            pendingSelections.RemoveAt(0);
            if (change.Due > Time)
            {
                DeliverPendingDrops();
                EndPendingRemovals();
                Time = change.Due;
                GameBuffs.Step(Time);
                Stepped?.Invoke();
            }

            var slot = SlotOf(change.Player);
            if (change.Unit == null)
            {
                var held = new List<unit>(selectedHere);
                for (var i = 0; i < held.Count; i++)
                {
                    PlayerSelects(held[i], slot, false);
                }
            }
            else if (UnitTypeId(change.Unit) != 0 && (!change.Selected ? selectedHere.Contains(change.Unit) : !dead.Contains(change.Unit)))
            {
                PlayerSelects(change.Unit, slot, change.Selected);
            }

            return true;
        }

        /// <summary>The fly height of a unit; 0 until set.</summary>
        public float FlyHeightOf(unit unit)
        {
            return Kept(flyHeights, unit);
        }

        /// <summary>The default fly height of a unit; 0 until set by MakeFlying.</summary>
        public float DefaultFlyHeightOf(unit unit)
        {
            return Kept(defaultFlyHeights, unit);
        }

        /// <summary>Whether the unit's type flies.</summary>
        public bool CanFly(unit unit)
        {
            NoteGone(unit);
            return flyers.Contains(unit);
        }

        /// <summary>Sets the fly height of a unit.</summary>
        public void SetFlyHeight(unit unit, float height, float rate = 0.0f)
        {
            NoteGone(unit);
            flyHeights[unit] = height;
            LastFlyRate = rate;
        }

        /// <summary>Sets the number of inventory slots a unit has.</summary>
        public void SetInventorySize(unit unit, int size)
        {
            inventorySizes[unit] = size;
        }

        /// <summary>The slots of a unit's inventory, made on first use.</summary>
        private item[] SlotsOf(unit unit)
        {
            if (!inventories.TryGetValue(unit, out var slots))
            {
                slots = new item[InventorySizeOf(unit)];
                inventories[unit] = slots;
            }

            return slots;
        }

        /// <summary>Records an order and gives the answer set in OrderAnswer, or a spell's (<see cref="FakeDummies"/>), or the play's for a cast (PlayId); when the runtime listens for orders, delivers the order event inside the call, as the game does (seen 11-03), then a spell's effect; a stop ends a channel.</summary>
        public bool OrderUnit(unit unit, string order)
        {
            NoteGone(unit);
            Orders.Add("immediate " + order);
            OrderUnits.Add(unit);
            var spell = Dummies.Answer(unit, order, SpellKind.None, null);
            var id = spell == null ? PlayId(unit, OrderIdOf(order)) : OrderIdOf(order);
            var answer = spell ?? (OrderAnswer && id >= 0);
            if (answer)
            {
                DeliverOrder(unit, id, OrderKind.None, 0f, 0f, null, null);
            }

            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, null, 0f, 0f);
            }

            if (order == "stop")
            {
                Dummies.Stopped(unit);
                if (casting.TryGetValue(unit, out var started))
                {
                    casting.Remove(unit);
                    castAims.Remove(unit);
                    if (Listening.Contains(GameEvent.Spell))
                    {
                        Inbound.SpellEnded(unit, started);
                    }
                }
            }

            return answer;
        }

        /// <summary>Records an order to a place and gives the answer set in OrderAnswer, or a spell's; delivers the order event inside the call when listened for, then a spell's effect.</summary>
        public bool OrderUnitAt(unit unit, string order, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("point " + order);
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            var spell = Dummies.Answer(unit, order, SpellKind.Point, null);
            var id = spell == null ? PlayId(unit, OrderIdOf(order)) : OrderIdOf(order);
            // A channelling unit refuses a move order and channels on (seen 11-06, on Moonwell's dummy, which cannot move).
            var answer = spell ?? (OrderAnswer && id >= 0 && !(order == "move" && Dummies.Channels(unit)));
            if (answer)
            {
                DeliverOrder(unit, id, OrderKind.Place, x, y, null, null);
            }

            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, null, x, y);
            }

            return answer;
        }

        /// <summary>Records an order on a widget and gives the answer set in OrderAnswer, or a spell's; delivers the order event inside the call when listened for, then a spell's effect at the target and its place. A board answers as the game's does (seen 11-25): false on a transport whose set capacity has no room for the unit's size (CargoSizes), and true on another player's transport, the order then dropped at once.</summary>
        public bool OrderUnitOn(unit unit, string order, widget target)
        {
            NoteGone(unit);
            Orders.Add("target " + order);
            OrderUnits.Add(unit);
            OrderTargets.Add(target);
            var spell = Dummies.Answer(unit, order, SpellKind.Target, target as unit);
            var id = spell == null ? PlayId(unit, OrderIdOf(order)) : OrderIdOf(order);
            var boardsOn = spell == null && order == "board" ? target as unit : null;
            var answer = spell ?? (OrderAnswer && id >= 0 && (boardsOn == null || HasRoomFor(boardsOn, unit)));
            if (answer)
            {
                DeliverOrder(unit, id, OrderKind.Target, 0f, 0f, target as unit, target as item);
                if (boardsOn != null && OwnerOf(boardsOn) != OwnerOf(unit) && currentOrders.TryGetValue(unit, out var now) && now == id)
                {
                    currentOrders[unit] = 0;
                }
            }

            var aimed = target as unit;
            if (spell == true)
            {
                Dummies.TakeEffect(unit, order, aimed, aimed == null ? 0f : UnitX(aimed), aimed == null ? 0f : UnitY(aimed));
            }

            return answer;
        }

        /// <summary>Records an order to build as "build hhou" (the type's id), its x and y in OrderPoints, and gives the answer set in OrderAnswer; one taken is a place order with the type's id, which the unit reads while it walks (seen 11-28). Nothing is laid down.</summary>
        public bool OrderBuild(unit unit, int typeId, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("build " + Names.IdText(typeId));
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            if (OrderAnswer)
            {
                DeliverOrder(unit, typeId, OrderKind.Place, x, y, null, null);
            }

            return OrderAnswer;
        }

        /// <summary>The first id of a type: the orders' own ids are below it (see Orders in the runtime).</summary>
        private const int FirstTypeId = 0x01000000;

        /// <summary>How a by-id order reads in Orders: "id hpea" for a type's id, and the order's name or number for an order's own id ("id holybolt", "id 851974").</summary>
        private string IdOrderText(int id)
        {
            if (id >= FirstTypeId)
            {
                return "id " + Names.IdText(id);
            }

            var name = GameOrders.NameOf(id);
            return "id " + (name.Length == 0 ? id.ToString() : name);
        }

        /// <summary>Records an order by its id as "id hpea" (a type's id) and gives the answer set in OrderAnswer; one taken fires its event inside the call, where the unit reads it, and leaves the unit on the order it had, as a training building reads 0 (seen 11-29). Nothing is trained. An order's own id (below a type's) is recorded as "id " and its name, or its number when the fake knows none, and one taken is the unit's order, as a string order's is.</summary>
        public bool OrderById(unit unit, int id)
        {
            NoteGone(unit);
            Orders.Add(IdOrderText(id));
            OrderUnits.Add(unit);
            if (id < FirstTypeId)
            {
                if (OrderAnswer)
                {
                    DeliverOrder(unit, id, OrderKind.None, 0f, 0f, null, null);
                }

                return OrderAnswer;
            }

            return OrderAnswer && TrainOrdered(unit, id);
        }

        /// <summary>The event of an order by a type's id, which trains the type at a building: fired inside the call when listened for, the building left on the order it had. Gives true.</summary>
        private bool TrainOrdered(unit unit, int id)
        {
            if (Listening.Contains(GameEvent.Order))
            {
                var before = CurrentOrderOf(unit);
                currentOrders[unit] = id;
                Inbound.Ordered(unit, id, OrderKind.None, 0f, 0f, null, null, null, 1);
                if (CurrentOrderOf(unit) == id)
                {
                    currentOrders[unit] = before;
                }
            }

            return true;
        }

        /// <summary>Records an order by its id to a place as "point id" and the order's name or number, its x and y in OrderPoints, and gives the answer set in OrderAnswer; one taken is the unit's order and fires its event inside the call.</summary>
        public bool OrderByIdAt(unit unit, int id, float x, float y)
        {
            NoteGone(unit);
            Orders.Add("point " + IdOrderText(id));
            OrderUnits.Add(unit);
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            if (OrderAnswer)
            {
                DeliverOrder(unit, id, OrderKind.Place, x, y, null, null);
            }

            return OrderAnswer;
        }

        /// <summary>Records an order by its id on a widget as "target id" and the order's name or number, the widget in OrderTargets, and gives the answer set in OrderAnswer; one taken is the unit's order and fires its event inside the call.</summary>
        public bool OrderByIdOn(unit unit, int id, widget target)
        {
            NoteGone(unit);
            Orders.Add("target " + IdOrderText(id));
            OrderUnits.Add(unit);
            OrderTargets.Add(target);
            if (OrderAnswer)
            {
                DeliverOrder(unit, id, OrderKind.Target, 0f, 0f, target as unit, target as item);
            }

            return OrderAnswer;
        }

        /// <summary>Records whether a unit bursts apart at its death, as the game's SetUnitExploded is given it; ExplodedUnit reads it.</summary>
        public void SetExploded(unit unit, bool exploded)
        {
            NoteGone(unit);
            explodedUnits.Remove(unit);
            if (exploded)
            {
                explodedUnits.Add(unit);
            }
        }

        /// <summary>Whether a unit was last set to burst apart at its death; false until set.</summary>
        public bool ExplodedUnit(unit unit)
        {
            return explodedUnits.Contains(unit);
        }

        /// <summary>The units set to burst apart at their death.</summary>
        private readonly HashSet<unit> explodedUnits = new HashSet<unit>();

        /// <summary>For each KillUnit the fake was given, whether the unit was set to burst apart at that moment, so a case can see that the flag came first.</summary>
        public readonly List<bool> KillsExploding = new List<bool>();

        /// <summary>Records an item use as "useitem" and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItem(unit unit, item item)
        {
            return UsedItem(unit, item, "useitem");
        }

        /// <summary>Records an item use at a place as "useitem point", its x and y in OrderPoints, and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItemAt(unit unit, item item, float x, float y)
        {
            OrderPoints.Add(x);
            OrderPoints.Add(y);
            return UsedItem(unit, item, "useitem point");
        }

        /// <summary>Records an item use on a widget as "useitem target", the widget in OrderTargets, and gives the answer set in OrderAnswer; see UsedItem.</summary>
        public bool UseItemOn(unit unit, item item, widget target)
        {
            OrderTargets.Add(target);
            return UsedItem(unit, item, "useitem target");
        }

        /// <summary>Records an item use in Orders and gives OrderAnswer. A use taken makes the unit's current order its slot's, 852008 for the first (seen 11-03) and, assumed, one more for each slot after, with no order event; a use with no place and no target, done inside the call, leaves the unit idle again after the use event (seen 11-30), while one at a place or on a target keeps the order until the unit's own SetCurrentOrder, as the play does not walk to cast it; an item outside its inventory gives false and leaves the order.</summary>
        private bool UsedItem(unit unit, item item, string call)
        {
            NoteGone(unit);
            Orders.Add(call);
            OrderUnits.Add(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    if (OrderAnswer)
                    {
                        currentOrders[unit] = 852008 + i;
                        if (Listening.Contains(GameEvent.ItemUse))
                        {
                            Inbound.ItemUsed(unit, item);
                        }

                        // A use with no aim is done inside the call and leaves no order to read (seen 11-30), unless the event gave the unit another.
                        if (call == "useitem" && currentOrders.TryGetValue(unit, out var now) && now == 852008 + i)
                        {
                            currentOrders[unit] = 0;
                        }
                    }

                    return OrderAnswer;
                }
            }

            return false;
        }

        /// <summary>The order each unit carries out now, by id; 0 when idle.</summary>
        private readonly Dictionary<unit, int> currentOrders = new Dictionary<unit, int>();

        /// <summary>How many orders each unit has queued after the one it carries out, as a case set them; none until set.</summary>
        private readonly Dictionary<unit, int> queued = new Dictionary<unit, int>();

        /// <summary>The game's id of an order string, in any case; 0 for one the game has no id for (see GameOrders).</summary>
        public int OrderIdOf(string order)
        {
            return GameOrders.IdOf(order);
        }

        /// <summary>The order a unit carries out now, as the game's GetUnitCurrentOrder reads it.</summary>
        public int CurrentOrderOf(unit unit)
        {
            return currentOrders.TryGetValue(unit, out var id) ? id : 0;
        }

        /// <summary>The game's string of an order id; "" for one the fake does not know (see GameOrders).</summary>
        public string OrderName(int id)
        {
            return GameOrders.NameOf(id);
        }

        /// <summary>Sets the order a unit carries out now, with no event, as the game's own reading (a patrol under way reads 851991).</summary>
        public void SetCurrentOrder(unit unit, int id)
        {
            currentOrders[unit] = id;
        }

        /// <summary>Sets the orders a unit has queued after the one it starts next, as a Shift-queue leaves them.</summary>
        public void SetQueued(unit unit, int count)
        {
            queued[unit] = count;
        }

        /// <summary>Gives a unit an order as a player does, to a place: the event, when listened for, and no call recorded.</summary>
        public void PlayerOrders(unit unit, string order, float x, float y)
        {
            DeliverOrder(unit, OrderIdOf(order), OrderKind.Place, x, y, null, null);
        }

        /// <summary>Gives a unit an order as a player does, on a unit or an item.</summary>
        public void PlayerOrdersOn(unit unit, string order, widget target)
        {
            DeliverOrder(unit, OrderIdOf(order), OrderKind.Target, 0f, 0f, target as unit, target as item);
        }

        /// <summary>Gives a unit an order as a player does, with no place and no target.</summary>
        public void PlayerOrdersNone(unit unit, string order)
        {
            DeliverOrder(unit, OrderIdOf(order), OrderKind.None, 0f, 0f, null, null);
        }

        /// <summary>Fires an order event of any id, as the game does for its own orders.</summary>
        public void PlayerOrdersId(unit unit, int id, OrderKind kind)
        {
            DeliverOrder(unit, id, kind, 0f, 0f, null, null);
        }

        /// <summary>Gives a unit an order that is not a queued one: it drops the orders the unit had queued, and then starts as StartOrder does.</summary>
        private void DeliverOrder(unit unit, int id, OrderKind kind, float x, float y, unit? targetUnit, item? targetItem)
        {
            queues.Remove(unit);
            StartOrder(unit, id, kind, x, y, targetUnit, targetItem);
        }

        /// <summary>Makes an order the unit's current one and, when the runtime listens for orders, hands its event to Inbound with the queue the case set and the orders queued after it (see QueueOf); a stop leaves the unit idle after its event.</summary>
        private void StartOrder(unit unit, int id, OrderKind kind, float x, float y, unit? targetUnit, item? targetItem)
        {
            currentOrders[unit] = id;
            carried[unit] = OrderOf(id, kind, x, y, (widget?)targetUnit ?? targetItem);
            PlayOrdered(unit, id, kind, x, y, targetUnit);
            Spending.UnitHeard(unit);
            var queue = 1 + (queued.TryGetValue(unit, out var count) ? count : 0) + (queues.TryGetValue(unit, out var waiting) ? waiting.Count : 0);
            queued.Remove(unit);
            if (Listening.Contains(GameEvent.Order))
            {
                Inbound.Ordered(unit, id, kind, x, y, targetUnit, targetItem, null, queue);
            }

            // A stop leaves the unit idle, and a unit holding its position reads 0 as an idle one does (seen 11-14).
            if ((id == 851972 || id == 851993) && currentOrders.TryGetValue(unit, out var now) && now == id)
            {
                currentOrders[unit] = 0;
            }
        }

        /// <summary>The units whose acquire event the runtime watches, once for each watch.</summary>
        public List<unit> AcquireWatched = new List<unit>();

        /// <summary>The units that can fall asleep at night; none until set.</summary>
        private readonly HashSet<unit> sleepers = new HashSet<unit>();

        /// <summary>Records the watch of a unit's acquire event.</summary>
        public void WatchAcquire(unit unit)
        {
            NoteGone(unit);
            AcquireWatched.Add(unit);
        }

        /// <summary>Ends every watch of a unit's acquire event, as destroying its trigger does; the unit itself is not touched.</summary>
        public void UnwatchAcquire(unit unit)
        {
            for (var i = AcquireWatched.Count - 1; i >= 0; i--)
            {
                if (AcquireWatched[i] == unit)
                {
                    AcquireWatched.RemoveAt(i);
                }
            }
        }

        /// <summary>A unit picks a target by itself, as the game's unit AI does with no order and no order event: its acquire event, once for each watch.</summary>
        public void Acquire(unit unit)
        {
            for (var i = 0; i < AcquireWatched.Count; i++)
            {
                if (AcquireWatched[i] == unit)
                {
                    Inbound.Acquired(unit);
                }
            }
        }

        /// <summary>Whether a unit can fall asleep at night, as SetSleep left it.</summary>
        public bool CanSleep(unit unit)
        {
            NoteGone(unit);
            return sleepers.Contains(unit);
        }

        /// <summary>Lets a unit fall asleep at night, or wakes it for good.</summary>
        public void SetSleep(unit unit, bool sleep)
        {
            NoteGone(unit);
            if (sleep)
            {
                sleepers.Add(unit);
            }
            else
            {
                sleepers.Remove(unit);
            }
        }

        /// <summary>The number of inventory slots of a unit; 6 until set.</summary>
        public int InventorySizeOf(unit unit)
        {
            NoteGone(unit);
            if (vanishedUnits.Contains(unit))
            {
                return 0;
            }

            return inventorySizes.TryGetValue(unit, out var size) ? size : 6;
        }

        /// <summary>The item in a slot; null when empty or out of range.</summary>
        public item ItemInSlot(unit unit, int slot)
        {
            NoteGone(unit);
            ItemSlotReads++;
            var slots = SlotsOf(unit);
            return slot >= 0 && slot < slots.Length ? slots[slot] : null!;
        }

        /// <summary>Puts an item in the first free slot, and as the game does, delivers the pick-up when it is listened for; false, with no event, when no slot is free. An item the unit already holds keeps its slot and fires a drop and then a pick-up (seen 10-21). An item another unit holds leaves that unit's slots first, with a drop while it still has the item, and reads that unit's place from then on (seen 10-31).</summary>
        public bool GiveItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("give");
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    return true;
                }
            }

            if (IsPowerup(item))
            {
                // A powerup is used up: the pick-up fires and no slot holds it; its type id still reads after the call (seen 12-03).
                InventoryCalls.Add("give");
                TakeFromHolder(item);
                if (Listening.Contains(GameEvent.PickUp))
                {
                    Inbound.PickedUp(unit, item);
                }

                return true;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == null)
                {
                    InventoryCalls.Add("give");
                    TakeFromHolder(item);
                    // A drop reaction may have given the item elsewhere or filled the slot: an item stays in one slot.
                    if (InSlots(item) || slots[i] != null)
                    {
                        return false;
                    }

                    slots[i] = item;
                    StampHeld(item);
                    if (Listening.Contains(GameEvent.PickUp))
                    {
                        Inbound.PickedUp(unit, item);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>Stands in for the game's crash when a native is asked about a powerup (ACCESS_VIOLATION, seen 12-03).</summary>
        private void RefusePowerup(item item, string native)
        {
            if (IsPowerup(item))
            {
                throw new InvalidOperationException(native + " on a powerup: the game crashes (reads address 0)");
            }
        }

        /// <summary>Stands in for the game's crash when a native is asked about an item a dying unit is dropping (ACCESS_VIOLATION, seen 12-06).</summary>
        private void RefuseDeathDrop(item item, string native)
        {
            if (dropping.Contains(item) && !bagged.Contains(item) && !InSlots(item))
            {
                throw new InvalidOperationException(native + " on an item a dying unit is dropping: the game crashes (reads address 0)");
            }
        }

        /// <summary>Whether an item is in some unit's slots.</summary>
        private bool InSlots(item item)
        {
            foreach (var slots in inventories.Values)
            {
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == item)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>Takes an item out of the slots of the unit that holds it, if one does, with the drop event first when it is listened for.</summary>
        private void TakeFromHolder(item item)
        {
            foreach (var holder in inventories)
            {
                var slots = holder.Value;
                for (var i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == item)
                    {
                        if (Listening.Contains(GameEvent.Drop))
                        {
                            Inbound.Dropped(holder.Key, item);
                        }

                        if (slots[i] == item)
                        {
                            slots[i] = null!;
                        }

                        LandAt(holder.Key, item);
                        return;
                    }
                }
            }
        }

        /// <summary>Moves an item the unit holds into a slot, swapping it with the item there, and records "slot" with the slot; as the game (seen 11-02), it fires no event, answers true onto the item's own slot, and false for an item the unit does not hold or a slot it does not have.</summary>
        public bool MoveItemToSlot(unit unit, item item, int slot)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            if (slot < 0 || slot >= slots.Length)
            {
                return false;
            }

            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("slot " + slot);
                    slots[i] = slots[slot];
                    slots[slot] = item;

                    // The game fires 852005 on the item (seen 11-03), an instant order: the unit goes on with its own, in play too.
                    if (Listening.Contains(GameEvent.Order))
                    {
                        Inbound.Ordered(unit, 852005, OrderKind.Target, 0f, 0f, null, item, null, 1);
                    }

                    return true;
                }
            }

            return false;
        }

        /// <summary>Takes an item out of its slot and puts it at the unit's place; the game's drop event, when it is listened for, comes while the unit still has the item in the slot (seen 10-21).</summary>
        public void DropItem(unit unit, item item)
        {
            NoteGone(unit);
            var slots = SlotsOf(unit);
            for (var i = 0; i < slots.Length; i++)
            {
                if (slots[i] == item)
                {
                    InventoryCalls.Add("drop");
                    if (Listening.Contains(GameEvent.Drop))
                    {
                        Inbound.Dropped(unit, item);
                    }

                    if (slots[i] == item)
                    {
                        slots[i] = null!;
                    }

                    LandAt(unit, item);
                    return;
                }
            }

            // A bagged item drops too, with its event (seen 10-28).
            if (ListOf(bags, unit).Contains(item))
            {
                InventoryCalls.Add("drop");
                if (Listening.Contains(GameEvent.Drop))
                {
                    Inbound.Dropped(unit, item);
                }

                ListOf(bags, unit).Remove(item);
                bagged.Remove(item);
                LandAt(unit, item);
            }
        }

        /// <summary>The effects the runtime made, in the order made.</summary>
        public List<FakeEffect> Effects = new List<FakeEffect>();

        /// <summary>The ground's height at a place; flat at 0 unless a case sets it.</summary>
        public System.Func<float, float, float> Ground = (x, y) => 0.0f;

        /// <summary>How many times the runtime read the ground's height.</summary>
        public int GroundReads;

        /// <summary>The fake behind each effect handle.</summary>
        private readonly Dictionary<effect, FakeEffect> effects = new Dictionary<effect, FakeEffect>();

        /// <summary>The fake behind an effect handle the runtime was given.</summary>
        public FakeEffect EffectOf(effect fx)
        {
            return effects[fx];
        }

        /// <summary>Makes an effect of a model at a place, on the ground there.</summary>
        public effect MakeEffect(string model, float x, float y)
        {
            var made = new effect();
            var fake = new FakeEffect { Model = model, X = x, Y = y, Z = Ground(x, y) };
            effects[made] = fake;
            Effects.Add(fake);
            return made;
        }

        /// <summary>Makes an effect of a model on a unit, at an attachment point, where the unit is.</summary>
        public effect MakeEffectOn(string model, unit unit, string point)
        {
            var made = new effect();
            var fake = new FakeEffect { Model = model, Unit = unit, Point = point, X = UnitX(unit), Y = UnitY(unit) };
            effects[made] = fake;
            Effects.Add(fake);
            return made;
        }

        /// <summary>Moves an effect to a place and an absolute height, and counts the moves.</summary>
        public void PlaceEffect(effect fx, float x, float y, float z)
        {
            var fake = Live(fx);
            fake.Places++;
            fake.X = x;
            fake.Y = y;
            fake.Z = z;
        }

        /// <summary>Turns an effect, in radians.</summary>
        public void TurnEffect(effect fx, float yaw, float pitch, float roll)
        {
            var fake = Live(fx);
            fake.Yaw = yaw;
            fake.Pitch = pitch;
            fake.Roll = roll;
        }

        /// <summary>Scales an effect.</summary>
        public void ScaleEffect(effect fx, float scale)
        {
            Live(fx).Scale = scale;
        }

        /// <summary>Tints an effect: its red, green, blue and alpha.</summary>
        public void TintEffect(effect fx, int red, int green, int blue, int alpha)
        {
            Live(fx).Tint = new int[] { red, green, blue, alpha };
        }

        /// <summary>Draws an effect's team-coloured parts in a player's colour.</summary>
        public void SetEffectTeamColor(effect fx, player player)
        {
            Live(fx).TeamColor = player;
        }

        /// <summary>Plays an animation of an effect by name, or queues it.</summary>
        public void AnimateEffect(effect fx, string name, bool queued)
        {
            Live(fx).Animations.Add(queued ? "queue " + name : name);
        }

        /// <summary>Plays an animation of an effect by its kind.</summary>
        public void AnimateEffectByType(effect fx, int type)
        {
            Live(fx).Animations.Add("type " + type);
        }

        /// <summary>Adds a sub-animation to an effect, or removes it.</summary>
        public void SetEffectSubAnimation(effect fx, int subAnimation, bool on)
        {
            var held = Live(fx).SubAnimations;
            held.Remove(subAnimation);
            if (on)
            {
                held.Add(subAnimation);
            }
        }

        /// <summary>Removes every sub-animation of an effect.</summary>
        public void ClearEffectSubAnimations(effect fx)
        {
            Live(fx).SubAnimations.Clear();
        }

        /// <summary>Sets the speed of an effect's animations.</summary>
        public void SetEffectSpeed(effect fx, float speed)
        {
            Live(fx).Speed = speed;
        }

        /// <summary>The fake behind an effect handle; the runtime asking anything of an effect it has ended fails the case.</summary>
        private FakeEffect Live(effect fx)
        {
            var fake = effects[fx];
            if (fake.Ended)
            {
                throw new ExpectationFailed("the runtime asked the game about an effect it had ended");
            }

            return fake;
        }

        /// <summary>Ends an effect, with its death or at once; a second end fails the case.</summary>
        public void EndEffect(effect fx, bool playDeath)
        {
            var fake = Live(fx);
            fake.Ends++;
            fake.Ended = true;
            fake.Death = playDeath;
        }

        /// <summary>The ground's height at a place, from Ground, and counts the read.</summary>
        public float GroundZ(float x, float y)
        {
            GroundReads++;
            return Ground(x, y);
        }

        /// <summary>The weather effects, lightning, fog modifiers, pings and minimap icons the runtime made, in the order made.</summary>
        public List<FakeWeather> Weathers = new List<FakeWeather>();
        public List<FakeBolt> Bolts = new List<FakeBolt>();
        public List<FakeImage> Images = new List<FakeImage>();
        public List<FakeVision> Visions = new List<FakeVision>();
        public List<FakePing> Pings = new List<FakePing>();

        /// <summary>Every camera pan asked for any player, in order, whether or not that player is the local one.</summary>
        public List<FakeCameraPan> CameraPans = new List<FakeCameraPan>();
        public List<FakeIcon> Icons = new List<FakeIcon>();

        /// <summary>The fog of war and the black mask, on until set.</summary>
        public bool FogOn = true;
        public bool BlackMaskOn = true;

        private readonly Dictionary<weathereffect, FakeWeather> weathers = new Dictionary<weathereffect, FakeWeather>();
        private readonly Dictionary<lightning, FakeBolt> bolts = new Dictionary<lightning, FakeBolt>();
        private readonly Dictionary<image, FakeImage> images = new Dictionary<image, FakeImage>();
        private readonly Dictionary<fogmodifier, FakeVision> visions = new Dictionary<fogmodifier, FakeVision>();
        private readonly Dictionary<minimapicon, FakeIcon> icons = new Dictionary<minimapicon, FakeIcon>();

        /// <summary>The world's bounds: -4096 to 4096 both ways.</summary>
        public float[] WorldBounds()
        {
            return new float[] { -4096f, -4096f, 4096f, 4096f };
        }

        /// <summary>A weather effect over a rect, off.</summary>
        public weathereffect MakeWeather(string kind, float left, float bottom, float right, float top)
        {
            var made = new weathereffect();
            var fake = new FakeWeather { Kind = kind, Left = left, Bottom = bottom, Right = right, Top = top };
            weathers[made] = fake;
            Weathers.Add(fake);
            return made;
        }

        /// <summary>Turns a weather effect on or off.</summary>
        public void ShowWeather(weathereffect weather, bool shown)
        {
            Live(weathers[weather].Ended, "weather");
            weathers[weather].Shown = shown;
        }

        /// <summary>Removes a weather effect; a second removal fails the case.</summary>
        public void EndWeather(weathereffect weather)
        {
            Live(weathers[weather].Ended, "weather");
            weathers[weather].Ended = true;
        }

        /// <summary>A lightning between two points.</summary>
        public lightning MakeLightning(string kind, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            var made = new lightning();
            var fake = new FakeBolt { Kind = kind, X1 = x1, Y1 = y1, Z1 = z1, X2 = x2, Y2 = y2, Z2 = z2 };
            bolts[made] = fake;
            Bolts.Add(fake);
            return made;
        }

        /// <summary>Moves a lightning, and counts the moves.</summary>
        public void MoveBolt(lightning bolt, float x1, float y1, float z1, float x2, float y2, float z2)
        {
            var fake = bolts[bolt];
            Live(fake.Ended, "lightning");
            fake.Moves++;
            fake.X1 = x1;
            fake.Y1 = y1;
            fake.Z1 = z1;
            fake.X2 = x2;
            fake.Y2 = y2;
            fake.Z2 = z2;
        }

        /// <summary>Sets a lightning's colour, as this machine is asked to; a removed one fails the case.</summary>
        public bool ColourBolt(lightning bolt, float red, float green, float blue, float alpha)
        {
            var fake = bolts[bolt];
            Live(fake.Ended, "lightning");
            fake.Red = red;
            fake.Green = green;
            fake.Blue = blue;
            fake.Alpha = alpha;
            fake.Colourings++;
            return true;
        }

        /// <summary>A ground image, hidden as the game makes it; a size below 0 fails the case, as the runtime refuses it.</summary>
        public image MakeImage(string file, float left, float bottom, float width, float height, int layer)
        {
            if (width < 0f || height < 0f)
            {
                throw new ExpectationFailed("the runtime asked for an image of a size of " + width + " by " + height + ", below 0");
            }

            var made = new image();
            var fake = new FakeImage { Texture = file, Left = left, Bottom = bottom, Width = width, Height = height, Layer = layer };
            images[made] = fake;
            Images.Add(fake);
            return made;
        }

        /// <summary>Moves an image, and counts the moves.</summary>
        public void PlaceImage(image image, float left, float bottom)
        {
            var fake = images[image];
            Live(fake.Ended, "image");
            fake.Left = left;
            fake.Bottom = bottom;
            fake.Moves++;
        }

        /// <summary>Shows or hides an image at this machine.</summary>
        public void ImageShown(image image, bool shown)
        {
            Live(images[image].Ended, "image");
            images[image].Shown = shown;
        }

        /// <summary>Colours an image, and counts the colourings.</summary>
        public void ColourImage(image image, int red, int green, int blue, int alpha)
        {
            var fake = images[image];
            Live(fake.Ended, "image");
            fake.Red = red;
            fake.Green = green;
            fake.Blue = blue;
            fake.Alpha = alpha;
            fake.Colourings++;
        }

        /// <summary>Sets an image's type.</summary>
        public void SetImageLayer(image image, int layer)
        {
            Live(images[image].Ended, "image");
            images[image].Layer = layer;
        }

        /// <summary>Sets whether an image is drawn out of sight too.</summary>
        public void ImageRenderAlways(image image, bool always)
        {
            Live(images[image].Ended, "image");
            images[image].RenderAlways = always;
        }

        /// <summary>Sets whether an image is drawn above the water.</summary>
        public void ImageAboveWater(image image, bool above)
        {
            Live(images[image].Ended, "image");
            images[image].AboveWater = above;
        }

        /// <summary>Destroys an image; a second destruction fails the case.</summary>
        public void EndImage(image image)
        {
            Live(images[image].Ended, "image");
            images[image].Ended = true;
        }

        /// <summary>Removes a lightning; a second removal fails the case.</summary>
        public void EndLightning(lightning bolt)
        {
            Live(bolts[bolt].Ended, "lightning");
            bolts[bolt].Ended = true;
        }

        /// <summary>A fog modifier over a circle.</summary>
        public fogmodifier MakeVision(player player, int state, float x, float y, float radius, bool overUnits)
        {
            return Vision(new FakeVision { Player = player, State = state, X = x, Y = y, Radius = radius, OverUnits = overUnits });
        }

        /// <summary>A fog modifier over a rect.</summary>
        public fogmodifier MakeVisionRect(player player, int state, float left, float bottom, float right, float top, bool overUnits)
        {
            return Vision(new FakeVision { Player = player, State = state, Left = left, Bottom = bottom, Right = right, Top = top, OverUnits = overUnits });
        }

        /// <summary>Ends a fog modifier; a second end fails the case.</summary>
        public void EndVision(fogmodifier vision)
        {
            Live(visions[vision].Ended, "fog modifier");
            visions[vision].Ended = true;
        }

        /// <summary>Whether the fog is on.</summary>
        public bool IsFogOn()
        {
            return FogOn;
        }

        /// <summary>Sets the fog.</summary>
        public void SetFogOn(bool on)
        {
            FogOn = on;
        }

        /// <summary>Whether the black mask is on.</summary>
        public bool IsBlackMaskOn()
        {
            return BlackMaskOn;
        }

        /// <summary>Sets the black mask.</summary>
        public void SetBlackMaskOn(bool on)
        {
            BlackMaskOn = on;
        }

        /// <summary>Records a ping at this machine.</summary>
        public void Ping(float x, float y, float seconds, int red, int green, int blue, bool flashy)
        {
            Pings.Add(new FakePing { X = x, Y = y, Seconds = seconds, Red = red, Green = green, Blue = blue, Flashy = flashy });
        }

        /// <summary>Records a pan at the game's own glide.</summary>
        public void PanCamera(player p, float x, float y)
        {
            CameraPans.Add(new FakeCameraPan { Player = p, X = x, Y = y });
        }

        /// <summary>Records a pan over some seconds.</summary>
        public void PanCameraTimed(player p, float x, float y, float seconds)
        {
            CameraPans.Add(new FakeCameraPan { Player = p, X = x, Y = y, Timed = true, Seconds = seconds });
        }

        /// <summary>A minimap icon at a place.</summary>
        public minimapicon MakeIcon(string path, float x, float y, int red, int green, int blue)
        {
            return Icon(new FakeIcon { Path = path, X = x, Y = y, Red = red, Green = green, Blue = blue });
        }

        /// <summary>A minimap icon on a unit.</summary>
        public minimapicon MakeIconOn(string path, unit unit, int red, int green, int blue)
        {
            return Icon(new FakeIcon { Path = path, Unit = unit, Red = red, Green = green, Blue = blue });
        }

        /// <summary>Shows or hides a minimap icon.</summary>
        public void ShowIcon(minimapicon icon, bool shown)
        {
            Live(icons[icon].Ended, "minimap icon");
            icons[icon].Shown = shown;
        }

        /// <summary>Removes a minimap icon; a second removal fails the case.</summary>
        public void EndIcon(minimapicon icon)
        {
            Live(icons[icon].Ended, "minimap icon");
            icons[icon].Ended = true;
        }

        private fogmodifier Vision(FakeVision fake)
        {
            var made = new fogmodifier();
            visions[made] = fake;
            Visions.Add(fake);
            return made;
        }

        private minimapicon Icon(FakeIcon fake)
        {
            var made = new minimapicon();
            icons[made] = fake;
            Icons.Add(fake);
            return made;
        }

        // The runtime asking anything of what it has removed fails the case.
        private static void Live(bool ended, string what)
        {
            if (ended)
            {
                throw new ExpectationFailed("the runtime asked the game about a " + what + " it had removed");
            }
        }

        /// <summary>The floating texts the runtime made, in the order made.</summary>
        public List<FakeText> Texts = new List<FakeText>();

        /// <summary>The units the player at this machine does not see; every other unit is seen.</summary>
        public List<unit> Unseen = new List<unit>();

        private readonly Dictionary<texttag, FakeText> texts = new Dictionary<texttag, FakeText>();

        /// <summary>The fake behind a text handle the runtime was given.</summary>
        public FakeText TextOf(texttag text)
        {
            return texts[text];
        }

        /// <summary>Makes a text that stays until it is ended.</summary>
        public texttag MakeText()
        {
            var made = new texttag();
            var fake = new FakeText();
            texts[made] = fake;
            Texts.Add(fake);
            return made;
        }

        /// <summary>Writes a text's words and height.</summary>
        public void WriteText(texttag text, string words, float height)
        {
            var fake = LiveText(text);
            fake.Words = words;
            fake.LetterHeight = height;
        }

        /// <summary>Puts a text at a place and counts it.</summary>
        public void PlaceText(texttag text, float x, float y, float height)
        {
            var fake = LiveText(text);
            fake.Over = null;
            fake.X = x;
            fake.Y = y;
            fake.Height = height;
            fake.Places++;
        }

        /// <summary>Puts a text over a unit, where the unit is, and counts it.</summary>
        public void PlaceTextOver(texttag text, unit unit, float height)
        {
            var fake = LiveText(text);
            fake.Over = unit;
            fake.X = UnitX(unit);
            fake.Y = UnitY(unit);
            fake.Height = height;
            fake.Places++;
        }

        /// <summary>Colours a text and counts it.</summary>
        public void ColorText(texttag text, int red, int green, int blue, int alpha)
        {
            var fake = LiveText(text);
            fake.Color = new int[] { red, green, blue, alpha };
            fake.Colors++;
        }

        /// <summary>Sets a text's velocity.</summary>
        public void DriftText(texttag text, float xVelocity, float yVelocity)
        {
            var fake = LiveText(text);
            fake.XVelocity = xVelocity;
            fake.YVelocity = yVelocity;
        }

        /// <summary>Shows or hides a text.</summary>
        public void ShowText(texttag text, bool shown)
        {
            LiveText(text).Shown = shown;
        }

        /// <summary>Ends a text; a second end fails the case.</summary>
        public void EndText(texttag text)
        {
            LiveText(text).Ended = true;
        }

        /// <summary>Whether the player at this machine sees a unit: every unit not in Unseen.</summary>
        public bool LocalSees(unit unit)
        {
            return !Unseen.Contains(unit);
        }

        /// <summary>The fake behind a text handle; the runtime asking anything of a text it has ended fails the case, as the game gives its id to the next.</summary>
        private FakeText LiveText(texttag text)
        {
            var fake = texts[text];
            if (fake.Ended)
            {
                throw new ExpectationFailed("the runtime asked the game about a text it had ended");
            }

            return fake;
        }

        /// <summary>The sounds the runtime made, in the order made.</summary>
        public List<FakeSound> Sounds = new List<FakeSound>();

        private readonly Dictionary<sound, FakeSound> sounds = new Dictionary<sound, FakeSound>();

        /// <summary>The fake behind a sound handle the runtime was given.</summary>
        public FakeSound SoundOf(sound sound)
        {
            return sounds[sound];
        }

        /// <summary>Makes a sound.</summary>
        public sound MakeSound(string path, bool looping, bool is3D)
        {
            var made = new sound();
            var fake = new FakeSound { Path = path, Looping = looping, Is3D = is3D };
            sounds[made] = fake;
            Sounds.Add(fake);
            return made;
        }

        /// <summary>Puts a sound at a place.</summary>
        public void PlaceSound(sound sound, float x, float y, float z)
        {
            var fake = LiveSound(sound);
            fake.X = x;
            fake.Y = y;
            fake.Z = z;
        }

        /// <summary>Puts a sound on a unit.</summary>
        public void PutSoundOn(sound sound, unit unit)
        {
            LiveSound(sound).Unit = unit;
        }

        /// <summary>Sets a sound's volume and lists it.</summary>
        public void SetLoudness(sound sound, int volume)
        {
            var fake = LiveSound(sound);
            fake.Volume = volume;
            fake.Volumes.Add(volume);
        }

        /// <summary>Starts a sound.</summary>
        public void StartPlaying(sound sound)
        {
            var fake = LiveSound(sound);
            fake.Started = true;
            fake.Starts++;
        }

        /// <summary>Leaves a sound to the game to free.</summary>
        public void FreeWhenDone(sound sound)
        {
            LiveSound(sound).FreedWhenDone = true;
        }

        /// <summary>Stops a sound; a second stop fails the case.</summary>
        public void StopPlaying(sound sound)
        {
            LiveSound(sound).Stopped = true;
        }

        /// <summary>The fake behind a sound handle; the runtime asking anything of a sound it has stopped fails the case.</summary>
        private FakeSound LiveSound(sound sound)
        {
            var fake = sounds[sound];
            if (fake.Stopped)
            {
                throw new ExpectationFailed("the runtime asked the game about a sound it had stopped");
            }

            return fake;
        }

        /// <summary>What the runtime asked of this machine's music, in order: "play a", "stop fading" or "stop at once", "volume 76".</summary>
        public List<string> MusicCalls = new List<string>();

        /// <summary>The length of each music file in milliseconds, as this machine reads it; a file not here reads 0.</summary>
        public Dictionary<string, int> MusicLengths = new Dictionary<string, int>();

        /// <summary>Records a file played.</summary>
        public void StartMusic(string path)
        {
            MusicCalls.Add("play " + path);
        }

        /// <summary>Records a label played.</summary>
        public void StartMusicLabel(string label)
        {
            MusicCalls.Add("label " + label);
        }

        /// <summary>A file's length from MusicLengths.</summary>
        public int MusicLength(string path)
        {
            return MusicLengths.TryGetValue(path, out var length) ? length : 0;
        }

        /// <summary>Records a stop.</summary>
        public void StopAllMusic(bool fadeOut)
        {
            MusicCalls.Add(fadeOut ? "stop fading" : "stop at once");
        }

        /// <summary>Records a volume.</summary>
        public void SetMusicLoudness(int volume)
        {
            MusicCalls.Add("volume " + volume);
        }

        /// <summary>The units in a transport, each with the transport it is in; Load and LetOut change it as the game would.</summary>
        public Dictionary<unit, unit> LoadedIn = new Dictionary<unit, unit>();

        private readonly Dictionary<unit, int> cargoCapacities = new Dictionary<unit, int>();

        /// <summary>Whether a unit is in a transport.</summary>
        public bool IsLoaded(unit unit)
        {
            return LoadedIn.ContainsKey(unit);
        }

        /// <summary>Each unit's transported size, how much of a cargo hold it takes; 1 for a unit not in it.</summary>
        public Dictionary<unit, int> CargoSizes = new Dictionary<unit, int>();

        /// <summary>Whether a transport has room for a unit: always for one whose capacity is not set, else when the sizes of the units in it and the unit's fit its capacity, as a full zeppelin and a unit too big for the room left are refused (seen 11-25).</summary>
        private bool HasRoomFor(unit transport, unit cargo)
        {
            var capacity = CargoCapacity(transport);
            if (capacity <= 0)
            {
                return true;
            }

            var used = 0;
            foreach (var aboard in LoadedIn)
            {
                if (aboard.Value == transport)
                {
                    used += CargoSizes.TryGetValue(aboard.Key, out var size) ? size : 1;
                }
            }

            return used + (CargoSizes.TryGetValue(cargo, out var own) ? own : 1) <= capacity;
        }

        /// <summary>A unit's cargo capacity: 0 until it is set.</summary>
        public int CargoCapacity(unit unit)
        {
            return cargoCapacities.TryGetValue(unit, out var capacity) ? capacity : 0;
        }

        /// <summary>Sets a unit's cargo capacity.</summary>
        public void SetCargoCapacity(unit unit, int capacity)
        {
            cargoCapacities[unit] = capacity;
        }

        /// <summary>The game's load: the stop order the cargo is given, the cargo in the transport, its undefend order, then, when the runtime listens, the load event (seen 11-08).</summary>
        public void Load(unit cargo, unit transport)
        {
            PlayerOrdersId(cargo, 851972, OrderKind.None);
            LoadedIn[cargo] = transport;
            PlayerOrdersId(cargo, 852056, OrderKind.None);
            if (Listening.Contains(GameEvent.Cargo))
            {
                Inbound.Loaded(cargo, transport);
            }
        }

        /// <summary>The game lets a unit out of its transport: it is no longer loaded, then it is given the stop order (seen 11-08).</summary>
        public void LetOut(unit cargo)
        {
            LoadedIn.Remove(cargo);
            PlayerOrdersId(cargo, 851972, OrderKind.None);
        }

        /// <summary>The game's random numbers: low, the first allowed, unless a case sets another way to pick.</summary>
        public System.Func<int, int, int> Pick = (low, high) => low;

        /// <summary>A number from Pick.</summary>
        public int RandomBetween(int low, int high)
        {
            return Pick(low, high);
        }

        /// <summary>The game's random real numbers: low, the first allowed, unless a case sets another way to pick.</summary>
        public System.Func<float, float, float> PickReal = (low, high) => low;

        /// <summary>A number from PickReal.</summary>
        public float RandomRealBetween(float low, float high)
        {
            return PickReal(low, high);
        }

        /// <summary>A destructable the runtime asked the game to make: its type, place, facing, scale and variation.</summary>
        public sealed class DestructableSpawn
        {
            /// <summary>The type asked for.</summary>
            public int TypeId;

            /// <summary>The x asked for.</summary>
            public float X;

            /// <summary>The y asked for.</summary>
            public float Y;

            /// <summary>The height asked for; NaN for one made without a height.</summary>
            public float Z = float.NaN;

            /// <summary>The destructable made at a height; null for one made without.</summary>
            public destructable? Made;

            /// <summary>The facing asked for.</summary>
            public float Facing;

            /// <summary>The scale asked for.</summary>
            public float Scale;

            /// <summary>The variation asked for.</summary>
            public int Variation;
        }
    }
}
