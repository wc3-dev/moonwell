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

        /// <summary>The spell-immune units, besides those that have Spell Immunity (Amim), which a unit of a type that carries it is from the start: a hit of a magic damage type, or of attack type magic, fires no damage event and takes no life, though the game answers true (seen 10-31).</summary>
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

        /// <summary>The units a map's editor placed, which UnitsInWorld returns first; the units SpawnUnit made (Unit.Create) it lists too, without being added here.</summary>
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

        /// <summary>The destructables SpawnDestructable made, in the order made, which DestructablesInWorld lists after the placed ones.</summary>
        private readonly List<destructable> spawnedDestructables = new List<destructable>();

        /// <summary>The items in the order they first got a place on the ground, which ItemsInWorld lists after the placed ones.</summary>
        private readonly List<item> itemsLaid = new List<item>();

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

        /// <summary>How many holds each unit has (BlzPauseUnitEx): a hold keeps a unit still as a stun does, a count that each hold let go lowers by one, and the pause is not touched.</summary>
        private readonly Dictionary<unit, int> heldUnits = new Dictionary<unit, int>();

        /// <summary>The prop window each unit was set to; a unit not in it has 1.0472 radians (60 degrees), the game's for a footman.</summary>
        private readonly Dictionary<unit, float> propWindows = new Dictionary<unit, float>();

        /// <summary>The sets of a unit's armor, move speed, maximum life and maximum mana, in the order they were made: "armor", "speed", "life", "mana".</summary>
        public List<string> StatCalls = new List<string>();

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

        /// <summary>The hero spells of each unit made from a type whose object data gave them, as { ability id, levels, required hero level, level skip } in the order the data lists them; a unit with no entry has no cap on its skill points (FakeWorldHeroes).</summary>
        private readonly Dictionary<unit, int[][]> heroSpells = new Dictionary<unit, int[][]>();

        /// <summary>The units made amphibious (MakeAmphibious).</summary>
        private readonly HashSet<unit> amphibians = new HashSet<unit>();

        /// <summary>The units that can show a fly height: those whose type flies and those that had Amrf added and removed.</summary>
        private readonly HashSet<unit> floaters = new HashSet<unit>();

        /// <summary>The units that have been killed.</summary>
        private readonly HashSet<unit> dead = new HashSet<unit>();

        /// <summary>The level of each unit, 1 until set.</summary>
        private readonly Dictionary<unit, int> levels = new Dictionary<unit, int>();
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

        /// <summary>The upgrade levels of each player slot, keyed by slot and then by upgrade id.</summary>
        private readonly Dictionary<int, Dictionary<int, int>> upgradeLevels = new Dictionary<int, Dictionary<int, int>>();

        /// <summary>The x of each player slot's start location, for the slots that have one set.</summary>
        private readonly Dictionary<int, float> startXs = new Dictionary<int, float>();

        /// <summary>The y of each player slot's start location, for the slots that have one set.</summary>
        private readonly Dictionary<int, float> startYs = new Dictionary<int, float>();

        /// <summary>The slot state of each slot SetSlot set.</summary>
        private readonly Dictionary<int, int> slotStates = new Dictionary<int, int>();

        /// <summary>Who controls each slot SetSlot set.</summary>
        private readonly Dictionary<int, int> controllers = new Dictionary<int, int>();

        /// <summary>The slot of each player made.</summary>
        private readonly Dictionary<player, int> slots = new Dictionary<player, int>();

        /// <summary>The names set for player slots.</summary>
        private readonly Dictionary<int, string> names = new Dictionary<int, string>();

        private float hourOfDay;
        private float dayScale = 1.0f;
        private bool dayStopped;

        /// <summary>The slots made observers.</summary>
        private readonly HashSet<int> observers = new HashSet<int>();

        /// <summary>The AI difficulties set for player slots.</summary>
        private readonly Dictionary<int, int> difficulties = new Dictionary<int, int>();

        /// <summary>The races set for player slots.</summary>
        private readonly Dictionary<int, int> races = new Dictionary<int, int>();

        /// <summary>The declared values of each type, keyed by type id, then by field id, as the build's table gives them.</summary>
        private readonly Dictionary<int, Dictionary<string, object>> typeValues = new Dictionary<int, Dictionary<string, object>>();

        private readonly Dictionary<int, string> unitIcons = new Dictionary<int, string>();

        private readonly Dictionary<int, string> objectNames = new Dictionary<int, string>();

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

        /// <summary>What the input package's fake does for a camera pan asked for a player: the player, the place and the seconds (0 for the game's own glide, which has none here); null for nothing.</summary>
        internal Action<player, float, float, float>? CameraPanned;

        /// <summary>What the input package's fake does for a slot whose person has left (a slot that was Playing, set to Left); null for nothing.</summary>
        internal Action<int>? SlotLeft;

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

        /// <summary>Makes an item with a type id, not placed in the world, with the charges its type declares (see SeedCharges).</summary>
        public item NewItem(int typeId)
        {
            var created = new item();
            itemTypes[created] = typeId;
            SeedCharges(created, typeId);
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

        /// <summary>A building starts researching an upgrade, as the game's research start event: the level is unchanged, and the building's research reactions run when something listens for them (seen 11-08).</summary>
        public void StartResearch(unit building, int upgradeId)
        {
            if (Listening.Contains(GameEvent.Research))
            {
                Researching.FromGame(building, OwnerOf(building), upgradeId, Researching.Started);
            }
        }

        /// <summary>A building's research is cancelled, as the game's research cancel event: the level is unchanged (seen 11-08).</summary>
        public void CancelResearch(unit building, int upgradeId)
        {
            if (Listening.Contains(GameEvent.Research))
            {
                Researching.FromGame(building, OwnerOf(building), upgradeId, Researching.Cancelled);
            }
        }

        /// <summary>
        /// A building finishes researching an upgrade, as the game's research finish event: the building's owner has one level more
        /// of it already (seen 11-08), the upgrade's OnResearched runs for that level, then the building's research reactions
        /// and its components'. The level goes up whether or not something listens, as the game's does; it is not held to the
        /// upgrade's top level, which the game's order keeps it to.
        /// </summary>
        public void FinishResearch(unit building, int upgradeId)
        {
            var owner = OwnerOf(building);
            if (owner != null)
            {
                SetUpgradeLevel(SlotOf(owner), upgradeId, UpgradeLevel(owner, upgradeId) + 1);
            }

            if (Listening.Contains(GameEvent.Research))
            {
                Researching.FromGame(building, owner!, upgradeId, Researching.Finished);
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

        /// <summary>Makes a unit one whose type is amphibious: IsGround reads false for it, as the game's does (neither ground nor flying, seen 12-14), while it still walks and is targeted as ground, so ground-only attacks and spells land on it.</summary>
        public void MakeAmphibious(unit u)
        {
            amphibians.Add(u);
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

        /// <summary>Makes a player slot an observer, or not.</summary>
        public void SetObserver(int slot, bool observer)
        {
            PlayerAt(slot);
            if (observer)
            {
                observers.Add(slot);
            }
            else
            {
                observers.Remove(slot);
            }
        }

        /// <summary>Sets how hard the AI plays a player slot; it is read for a slot a computer controls.</summary>
        public void SetDifficulty(int slot, AIDifficulty difficulty)
        {
            PlayerAt(slot);
            difficulties[slot] = (int)difficulty;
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

        /// <summary>The Locust ability's id, 'Aloc'.</summary>
        private const int LocustAbility = 0x416C6F63;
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

        /// <summary>The damage itself, for DealDamage and the play's swings. With the damage package installed it is played as the game plays it (PlayHit: the amount is before armor); otherwise it is delivered to Inbound inside the call, with isAttack as the event's, when the runtime listens for damage, and the amount is the one that lands. Then the life drops by what the reactions left, and 0.405 or less kills with the source as the killer; a unit whose life was never set keeps its 0. A dead unit gets no event and takes nothing, and the answer is true.</summary>
        internal bool Hurt(unit? source, unit target, float amount, bool isAttack, int attackType = 0, int damageType = 0, int weaponType = 0)
        {
            if (dead.Contains(target))
            {
                hitLanded = false;
                return true;
            }

            if (damageInstalled)
            {
                PlayHit(source, target, amount, isAttack, attackType, damageType, weaponType);
                return true;
            }

            // An invulnerable unit takes nothing: the damaged event reads 0 and the life is unchanged (seen 10-31).
            var invulnerable = IsInvulnerable(target);
            var left = invulnerable ? 0.0f : amount;
            if (Listening.Contains(GameEvent.Damage))
            {
                left = Inbound.Damaged(target, source, left, isAttack);
            }

            if (!invulnerable)
            {
                LoseLife(source, target, left);
            }

            hitLanded = !invulnerable && left > 0.0f;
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

        /// <summary>Sets a slot's state and who controls it.</summary>
        public void SetSlot(int slot, SlotState state, Controller controller)
        {
            PlayerAt(slot);
            slotStates.TryGetValue(slot, out var before);
            slotStates[slot] = (int)state;
            controllers[slot] = (int)controller;
            if (before == (int)SlotState.Playing && state == SlotState.Left)
            {
                SlotLeft?.Invoke(slot);
            }
        }

        /// <summary>The chat lines shown, as "viewer slot, sender slot, channel: line", in the order shown.</summary>
        public List<string> ShownChats = new List<string>();

        private int realSeconds;

        /// <summary>Whether a simulation shared the date for a map that names RealTime: then a change of RealSeconds is the date that arrives.</summary>
        internal bool SharesDate;

        /// <summary>This machine's clock, in seconds since 1970; 0 until a case sets it. In a simulation of a map that names RealTime it is the shared date too: set again, RealTime.Now reads the new date from then on, and goes on with the game's time.</summary>
        public int RealSeconds
        {
            get => realSeconds;
            set
            {
                realSeconds = value;
                if (SharesDate)
                {
                    RealClock.Arrived(value);
                }
            }
        }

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

        /// <summary>The player files of each slot's machine, by slot.</summary>
        private readonly Dictionary<int, Dictionary<string, List<string>>> filesBySlot = new Dictionary<int, Dictionary<string, List<string>>>();

        /// <summary>The files written with <see cref="WritePreloadTexts"/> on each slot's machine, by slot.</summary>
        private readonly Dictionary<int, Dictionary<string, List<string>>> rawFilesBySlot = new Dictionary<int, Dictionary<string, List<string>>>();

        /// <summary>This machine's player files, by their path in CustomMapData: the pieces written. The machine is the local player's (LocalSlot); the other seated people's are in <see cref="FilesOf"/>, and what the map's code reads on this machine is these.</summary>
        public Dictionary<string, List<string>> Files
        {
            get => FilesOf(LocalSlot + MachineShift);
            set => filesBySlot[LocalSlot + MachineShift] = value;
        }

        /// <summary>This machine's files written with <see cref="WritePreloadTexts"/>, by their path in CustomMapData: the Preload texts as written.</summary>
        public Dictionary<string, List<string>> RawFiles
        {
            get => RawFilesOf(LocalSlot + MachineShift);
            set => rawFilesBySlot[LocalSlot + MachineShift] = value;
        }

        /// <summary>The player files on the machine of the person in a slot, by their path in CustomMapData: the pieces written, as <see cref="Files"/> has them for the local player. A person's file is read on their machine and shared with the others (<c>Load</c>, <c>ReadFile</c>), so a test puts a file in front of each person that has one.</summary>
        public Dictionary<string, List<string>> FilesOf(int slot)
        {
            if (!filesBySlot.TryGetValue(slot, out var files))
            {
                files = new Dictionary<string, List<string>>();
                filesBySlot[slot] = files;
            }

            return files;
        }

        /// <summary>The files written with <see cref="WritePreloadTexts"/> on the machine of the person in a slot, as <see cref="RawFiles"/> has them for the local player.</summary>
        public Dictionary<string, List<string>> RawFilesOf(int slot)
        {
            if (!rawFilesBySlot.TryGetValue(slot, out var files))
            {
                files = new Dictionary<string, List<string>>();
                rawFilesBySlot[slot] = files;
            }

            return files;
        }

        /// <summary>Drops this machine's messages not yet delivered, as a replay does: there the recorded ones arrive instead.</summary>
        public void DropPendingSync()
        {
            pendingSync.Clear();
            pendingSyncSlots.Clear();
        }

        /// <summary>The sharing messages this machine sent, in order.</summary>
        public List<string> SentSync = new List<string>();

        /// <summary>The slots whose sharing messages are listened for.</summary>
        public List<int> ListenedSync = new List<int>();

        /// <summary>This machine's messages, delivered at the next Advance, as the game delivers them a moment later.</summary>
        private readonly List<string> pendingSync = new List<string>();

        /// <summary>The slot whose machine sent each of <see cref="pendingSync"/>, in the same order.</summary>
        private readonly List<int> pendingSyncSlots = new List<int>();

        /// <summary>The slots whose chat lines are listened for.</summary>
        public List<int> ListenedChat = new List<int>();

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
            var senders = new List<int>(pendingSyncSlots);
            pendingSync.Clear();
            pendingSyncSlots.Clear();
            for (var i = 0; i < waiting.Count; i++)
            {
                DeliverSync(Player.Get(senders[i]), waiting[i]);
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

        /// <summary>Puts an item that leaves a unit's slots on the ground at the unit's place.</summary>
        private void LandAt(unit unit, item item)
        {
            unitXs.TryGetValue(unit, out var x);
            unitYs.TryGetValue(unit, out var y);
            PutItemPlace(item, new float[] { x, y });
        }

        /// <summary>The calls that changed how a destructable looks or what it takes, in turn: "show True", "animate death", "queue stand", "speed 0.5", "tint 1 2 3 4", "invulnerable True", "occluder 5".</summary>
        public List<string> DestructableCalls = new List<string>();

        /// <summary>The doodad animations played, in turn: "near typeId x y radius nearestOnly name" or "in typeId left bottom right top name".</summary>
        public List<string> DoodadAnimations = new List<string>();

        /// <summary>The name every destructable's type reads.</summary>
        public string DestructableName = "Summer Tree Wall";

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

        /// <summary>Each shop's goods put on sale by AddStock: the count and the most, by item id.</summary>
        public Dictionary<unit, Dictionary<int, int[]>> Stock = new Dictionary<unit, Dictionary<int, int[]>>();

        /// <summary>What is left of each shop's goods of its own data (Items Sold, Units Sold), by type id, as SetSold gave it. The fake has no object data of a shop, so a good a case did not set is not sold.</summary>
        public Dictionary<unit, Dictionary<int, int>> Sold = new Dictionary<unit, Dictionary<int, int>>();

        /// <summary>The type ids SetSold was told are units, which a shop sells as mercenaries.</summary>
        private readonly HashSet<int> soldUnitTypes = new HashSet<int>();

        /// <summary>The gold and lumber each good costs, by type id, as SetCost gave it; a good with none costs nothing.</summary>
        private readonly Dictionary<int, int[]> goodCosts = new Dictionary<int, int[]>();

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

        /// <summary>The level set on a unit for an ability, not counting an ability a carried item gives; 0 when none was set.</summary>
        private int OwnAbilityLevel(unit unit, int abilityId)
        {
            if (abilityLevels.TryGetValue(unit, out var levels) && levels.TryGetValue(abilityId, out var level))
            {
                return level;
            }

            return 0;
        }

        /// <summary>Each Win and Lose, in order: "win 0", with "(no dialog)" or "(no scores)" when off, or "lose 2: message".</summary>
        public List<string> Results = new List<string>();

        /// <summary>Whether a result's box has paused the game: one with a person's box, in a game with one person, not told to keep it running.</summary>
        public bool GamePaused;

        /// <summary>The cooldowns, mana costs and cast ranges an ability type has at a level index in its object data, as SetAbilityData gives them.</summary>
        private readonly Dictionary<long, float> dataCooldowns = new Dictionary<long, float>();

        private readonly Dictionary<long, int> dataManaCosts = new Dictionary<long, int>();

        private readonly Dictionary<long, float> dataRanges = new Dictionary<long, float>();

        /// <summary>The follow through time and Disable Other Abilities a Channel ability type has at a level index in its object data, as SetAbilityChannel gives them.</summary>
        private readonly Dictionary<long, float> dataFollowThroughs = new Dictionary<long, float>();

        private readonly Dictionary<long, bool> dataLocks = new Dictionary<long, bool>();

        /// <summary>Gives a Channel ability type its object data's Follow Through Time and Disable Other Abilities at a level index: how long a played cast of it channels and whether, while it does, a stop is taken with no effect and a move refused (seen 12-15), when nothing else was set. On .NET the data of the map's class or the standard ability is read when none is given; in Lua, where there is none, a case gives them.</summary>
        public void SetAbilityChannel(int abilityId, int levelIndex, float followThrough, bool disablesOtherAbilities)
        {
            var key = LevelKey(abilityId, levelIndex);
            dataFollowThroughs[key] = followThrough;
            dataLocks[key] = disablesOtherAbilities;
        }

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

        /// <summary>When each unit's timed life ends, in the world's time; Advance kills the unit then.</summary>
        private readonly Dictionary<unit, float> timedEnds = new Dictionary<unit, float>();

        /// <summary>The buff id last given to each unit by ApplyTimedLife.</summary>
        public readonly Dictionary<unit, int> TimedLifeBuffs = new Dictionary<unit, int>();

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

        /// <summary>Makes the game give no owner for an item, as it may for an item nobody owns.</summary>
        public void LoseItemOwner(item item)
        {
            itemSlots[item] = -1;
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

        /// <summary>The place (x, y) the game puts every moved item at when set, as it snaps a place on a tree or past the edge to a pathable spot (seen 10-21); null puts it where it was asked.</summary>
        public float[]? ItemLandsAt;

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

        /// <summary>Sets the level the world gives a unit.</summary>
        public void SetLevel(unit unit, int level)
        {
            levels[unit] = level;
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
            ReleaseFood(unit);
            BuilderGone(unit);
            BuildingGone(unit);
            UnitDied?.Invoke(unit);
            Spending.UnitHeard(unit);
            EndWork(unit, true);
            // Its channel's end-cast comes inside the kill (seen 11-06, a dummy's); before the death event is this fake's guess, for a played unit's cast too.
            Dummies.Stopped(unit);
            if (played.TryGetValue(unit, out var unitPlay))
            {
                // A played unit's cast ends too, with the end-cast event and no finish.
                EndPlayedCast(unit, unitPlay);
            }

            DropAll(unit);
            GameBuffs.TakeAll(unit);
            KillGift?.Invoke(unit, killer);
            GiveKillExperience(unit, killer);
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

        /// <summary>Makes the game's native read another scale for a unit type than its declared one, for units that were not scaled: what a machine in another graphics mode reads, where the game keeps a type's scale for each mode. The data the map's synced code reads is not changed.</summary>
        public void SetMachineScale(int typeId, float scale)
        {
            machineScales[typeId] = scale;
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

        /// <summary>The units put away for a pool, in order.</summary>
        public List<unit> PutAwayUnits = new List<unit>();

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

        /// <summary>The units the local machine has selected, as the events have told, in order.</summary>
        private readonly List<unit> selectedHere = new List<unit>();

        /// <summary>The selection changes made by code that have not reached their events yet, in order.</summary>
        private readonly List<PendingSelection> pendingSelections = new List<PendingSelection>();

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

        /// <summary>The first id of a type: the orders' own ids are below it (see Orders in the runtime).</summary>
        private const int FirstTypeId = 0x01000000;

        /// <summary>The event of an order by a type's id, which trains the type at a building: fired inside the call when listened for, the building left on the order it had. Gives true.</summary>
        private bool TrainOrdered(unit unit, int id)
        {
            if (Listening.Contains(GameEvent.Order))
            {
                var before = RawOrderOf(unit);
                currentOrders[unit] = id;
                Inbound.Ordered(unit, id, OrderKind.None, 0f, 0f, null, null, null, 1);
                if (RawOrderOf(unit) == id)
                {
                    currentOrders[unit] = before;
                }
            }

            return true;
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

        /// <summary>The order each unit carries out now, by id; 0 when idle.</summary>
        private readonly Dictionary<unit, int> currentOrders = new Dictionary<unit, int>();

        /// <summary>How many orders each unit has queued after the one it carries out, as a case set them; none until set.</summary>
        private readonly Dictionary<unit, int> queued = new Dictionary<unit, int>();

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
            DeliverOrder(unit, OrderIdOf(order), OrderKind.Target, 0f, 0f, target as unit, target as item, target as destructable);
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
        private void DeliverOrder(unit unit, int id, OrderKind kind, float x, float y, unit? targetUnit, item? targetItem, destructable? targetDestructable = null)
        {
            queues.Remove(unit);
            StartOrder(unit, id, kind, x, y, targetUnit, targetItem, targetDestructable);
        }

        /// <summary>Makes an order the unit's current one and, when the runtime listens for orders, hands its event to Inbound with the queue the case set and the orders queued after it (see QueueOf); a stop leaves the unit idle after its event.</summary>
        private void StartOrder(unit unit, int id, OrderKind kind, float x, float y, unit? targetUnit, item? targetItem, destructable? targetDestructable = null)
        {
            BuilderOrdered(unit);
            currentOrders[unit] = id;
            carried[unit] = OrderOf(id, kind, x, y, (widget?)targetUnit ?? (widget?)targetItem ?? targetDestructable);
            PlayOrdered(unit, id, kind, x, y, targetUnit);
            Spending.UnitHeard(unit);
            var queue = 1 + (queued.TryGetValue(unit, out var count) ? count : 0) + (queues.TryGetValue(unit, out var waiting) ? waiting.Count : 0);
            queued.Remove(unit);
            if (Listening.Contains(GameEvent.Order))
            {
                Inbound.Ordered(unit, id, kind, x, y, targetUnit, targetItem, targetDestructable, queue);
            }

            // A stop leaves the unit idle, and a unit holding its position reads 0 as an idle one does (seen 11-14).
            if ((id == 851972 || id == 851993) && currentOrders.TryGetValue(unit, out var now) && now == id)
            {
                currentOrders[unit] = 0;
            }
        }

        /// <summary>The units whose acquire event the runtime watches, once for each watch.</summary>
        public List<unit> AcquireWatched = new List<unit>();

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
        private readonly Dictionary<minimapicon, FakeIcon> icons = new Dictionary<minimapicon, FakeIcon>();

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

        /// <summary>The sounds the runtime made, in the order made.</summary>
        public List<FakeSound> Sounds = new List<FakeSound>();

        private readonly Dictionary<sound, FakeSound> sounds = new Dictionary<sound, FakeSound>();

        /// <summary>The fake behind a sound handle the runtime was given.</summary>
        public FakeSound SoundOf(sound sound)
        {
            return sounds[sound];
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

        /// <summary>The units in a transport, each with the transport it is in; Load and LetOut change it as the game would.</summary>
        public Dictionary<unit, unit> LoadedIn = new Dictionary<unit, unit>();

        /// <summary>Each unit's transported size, how much of a cargo hold it takes; 1 for a unit not in it.</summary>
        public Dictionary<unit, int> CargoSizes = new Dictionary<unit, int>();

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
