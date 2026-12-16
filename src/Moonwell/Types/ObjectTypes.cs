using System;
using System.Collections.Generic;
using System.ComponentModel;

namespace Moonwell
{
    /// <summary>The object ids of the game's types, and the class each registered unit type is made as.</summary>
    public static class ObjectTypes
    {
        /// <summary>The function that makes the object of each registered unit type, keyed by its id; a lookup only.</summary>
        private static Dictionary<int, Func<Unit>> makers = new Dictionary<int, Func<Unit>>();

        /// <summary>The function that makes the object of each registered item type, keyed by its id; a lookup only.</summary>
        private static Dictionary<int, Func<Item>> itemMakers = new Dictionary<int, Func<Item>>();

        /// <summary>The function that makes the object of each registered destructable type, keyed by its id; a lookup only.</summary>
        private static Dictionary<int, Func<Destructable>> destructableMakers = new Dictionary<int, Func<Destructable>>();

        /// <summary>The function that makes the object of each registered ability type, keyed by its id; a lookup only.</summary>
        private static Dictionary<int, Func<Moonwell.Ability>> abilityMakers = new Dictionary<int, Func<Moonwell.Ability>>();

        /// <summary>The function that makes the object of each registered upgrade type, keyed by its id; a lookup only.</summary>
        private static Dictionary<int, Func<Moonwell.Upgrade>> upgradeMakers = new Dictionary<int, Func<Moonwell.Upgrade>>();

        /// <summary>The one object of each upgrade type, keyed by its id: a registered class's, made once every maker is registered, or a plain Upgrade made on first use.</summary>
        private static Dictionary<int, Moonwell.Upgrade> upgrades = new Dictionary<int, Moonwell.Upgrade>();

        /// <summary>The id each registered class is registered with, keyed by the class; a lookup only.</summary>
        private static Dictionary<Type, int> ids = new Dictionary<Type, int>();

        /// <summary>The game buff each registered buff class shows, keyed by the class; a lookup only.</summary>
        private static Dictionary<object, int> buffIds = new Dictionary<object, int>();

        /// <summary>Each declared buff class's icon, by class (BuffIcon).</summary>
        private static Dictionary<object, string> buffIcons = new Dictionary<object, string>();

        /// <summary>The hidden ability that carries each registered buff class on its unit, keyed by the class; a lookup only.</summary>
        private static Dictionary<object, int> carriers = new Dictionary<object, int>();

        /// <summary>The ids of the abilities and game buffs Moonwell puts on units for itself: each registered buff class's carrier and game buff.</summary>
        private static HashSet<int> helperAbilities = new HashSet<int>();

        /// <summary>The order string a dummy casts each spell with, keyed by the ability's id; a lookup only.</summary>
        private static Dictionary<int, string> castOrders = new Dictionary<int, string>();

        /// <summary>The order each ability class is given by code with, by id.</summary>
        private static Dictionary<int, string> abilityOrders = new Dictionary<int, string>();

        /// <summary>What each Channel class of the map takes as its target (Channel's Target Type: 0 none, 1 a unit, 2 a point, 3 a unit or a point), by id; registered by a development build only, for the report of an order of the wrong kind.</summary>
        private static Dictionary<int, int> abilityShapes = new Dictionary<int, int>();

        /// <summary>The orders of the wrong kind already reported, each once for a class and a call: the class's id, a slash and the call's name.</summary>
        private static HashSet<string> reportedShapes = new HashSet<string>();

        /// <summary>The map's abilities based on Channel (ANcl), whose follow through time is how long they channel.</summary>
        private static HashSet<int> channels = new HashSet<int>();

        /// <summary>The spells whose targets are only their caster, which land on the dummy; by the ability's id.</summary>
        private static HashSet<int> landsOnCaster = new HashSet<int>();

        /// <summary>The unit types packages keep for themselves (HelperType).</summary>
        private static HashSet<int> helperTypes = new HashSet<int>();

        /// <summary>What each ability may target at each level, in the game's target flags, keyed by the ability's id; a lookup only.</summary>
        private static Dictionary<int, int[]> targetLists = new Dictionary<int, int[]>();

        /// <summary>The research each spell requires and at what level, keyed by the ability's id; a lookup only.</summary>
        private static Dictionary<int, List<(int Tech, int Level)>> requirements = new Dictionary<int, List<(int Tech, int Level)>>();

        /// <summary>The unit types each unit type trains, keyed by the trainer's id; null until the build's table is registered.</summary>
        private static Dictionary<int, int[]>? trains;

        /// <summary>What a type that trains nothing reads.</summary>
        private static readonly int[] NoTrains = new int[0];

        /// <summary>What a spell with no requirement reads.</summary>
        private static readonly List<(int Tech, int Level)> NoRequirements = new List<(int Tech, int Level)>();

        /// <summary>The default of each unit type, keyed by its id; made on first use.</summary>
        private static Dictionary<int, UnitDefault>? unitDefaults;

        /// <summary>The default of each item type, keyed by its id; made on first use.</summary>
        private static Dictionary<int, ItemDefault>? itemDefaults;

        /// <summary>The object each registered unit type's class made when it was registered, keyed by the type's id: the one object whose constructor ran for the class, which its default is read from. Made at the registration, or at the first read of the default if that comes first; never made twice.</summary>
        private static Dictionary<int, Unit>? unitHolders;

        /// <summary>The object each registered item type's class made when it was registered, as unitHolders.</summary>
        private static Dictionary<int, Item>? itemHolders;

        /// <summary>The default of each unit or item class that is not registered, keyed by the class (a UnitDefault or an ItemDefault); made on first use.</summary>
        private static Dictionary<Type, object>? classDefaults;

        /// <summary>The classes and type ids whose default is being made, so that one read while its constructor runs fails rather than making it again; made on first use.</summary>
        [InStep("holds a key only while its default object is being made, and is empty again when that ends")]
        private static HashSet<object>? making;

        /// <summary>While Registering runs its register step, the registrations' listens, which run their classes' constructors once every maker is registered; null otherwise, when a registration listens at once.</summary>
        private static List<Action>? waiting;

        /// <summary>Registers a unit type with its id and the function that makes its object, and listens for the events its class needs.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Unit<T>(int id, Func<T> make)
            where T : Moonwell.Unit
        {
            if (makers.ContainsKey(id))
            {
                throw new MoonwellException("ObjectTypes.Unit: " + id + " is registered twice");
            }

            ids[typeof(T)] = id;
            makers[id] = make;
            Listen(() =>
            {
                var made = HeldUnit(id, typeof(T), make);
                Events.NeedOf(made, Moonwell.Unit.HooksOf(made));
            });
        }

        /// <summary>Marks a unit type pooled: its [Pooled] class's units are kept when they end and given out again (decision 220).</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Pooled(int id)
        {
            UnitPool.Mark(id);
        }

        /// <summary>Registers an item type with its id and the function that makes its object, and listens for the events its class needs.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Item<T>(int id, Func<T> make)
            where T : Moonwell.Item
        {
            if (itemMakers.ContainsKey(id))
            {
                throw new MoonwellException("ObjectTypes.Item: " + id + " is registered twice");
            }

            ids[typeof(T)] = id;
            itemMakers[id] = make;
            Listen(() => Events.NeedOf(HeldItem(id, typeof(T), make), Moonwell.Item.ItemHooks));
        }

        /// <summary>Registers a destructable type with its id and the function that makes its object, and listens for the events its class needs.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Destructable<T>(int id, Func<T> make)
            where T : Moonwell.Destructable
        {
            if (destructableMakers.ContainsKey(id))
            {
                throw new MoonwellException("ObjectTypes.Destructable: " + id + " is registered twice");
            }

            ids[typeof(T)] = id;
            destructableMakers[id] = make;
            Listen(() => Events.NeedOf(make(), Moonwell.Destructable.DestructableHooks));
        }

        /// <summary>Registers an ability type with its id and the function that makes its object, and listens for the events its class needs.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Ability<T>(int id, Func<T> make)
            where T : Moonwell.Ability
        {
            if (abilityMakers.ContainsKey(id))
            {
                throw new MoonwellException("ObjectTypes.Ability: " + id + " is registered twice");
            }

            ids[typeof(T)] = id;
            abilityMakers[id] = make;
            Listen(() => Events.NeedOf(make(), Moonwell.Ability.AbilityHooks));
        }

        /// <summary>Registers an upgrade type with its id and the function that makes its one object, and listens for the events its class needs (decision 213).</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Upgrade<T>(int id, Func<T> make)
            where T : Moonwell.Upgrade
        {
            if (upgradeMakers.ContainsKey(id))
            {
                throw new MoonwellException("ObjectTypes.Upgrade: " + id + " is registered twice");
            }

            ids[typeof(T)] = id;
            upgradeMakers[id] = make;
            Listen(() =>
            {
                var made = make();
                made.TypeId = id;
                made.Mask = Hooks.MaskOf(made, Moonwell.Upgrade.UpgradeHooks, out made.Mask2);
                upgrades[id] = made;
                Events.Need(made.Mask, made.Mask2);
            });
        }

        /// <summary>The one object of an upgrade type: its registered class's, else a plain Upgrade of the id, made once.</summary>
        internal static Moonwell.Upgrade UpgradeOf(int id)
        {
            if (!upgrades.TryGetValue(id, out var upgrade))
            {
                upgrade = new Moonwell.Upgrade { TypeId = id };
                upgrades[id] = upgrade;
            }

            return upgrade;
        }

        /// <summary>
        /// Runs a register step, then the constructors its registrations run to find the events their classes need: every maker is
        /// registered before any constructor runs, so that a constructor that reads the default object of a class registered after
        /// its own (<c>Unit.Default&lt;Lancer&gt;()</c>) gets that class's, made by its maker. Runtime.Install runs the map's registry with it.
        /// A register step or a constructor that throws is reported, and the rest still run.
        /// </summary>
        internal static void Registering(Action register)
        {
            var listens = new List<Action>();
            waiting = listens;
            try
            {
                register();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Setup", error);
            }
            finally
            {
                waiting = null;
            }

            for (var i = 0; i < listens.Count; i++)
            {
                RunListen(listens[i]);
            }
        }

        /// <summary>Runs an action once every maker is registered: at once outside the register step, and in it once its registrations have run.</summary>
        internal static void AfterRegistering(Action action)
        {
            Listen(action);
        }

        /// <summary>Runs a registration's listen, which makes an object of its class: at once, or once the register step Registering runs has registered every maker.</summary>
        private static void Listen(Action listen)
        {
            if (waiting != null)
            {
                waiting.Add(listen);
            }
            else
            {
                RunListen(listen);
            }
        }

        /// <summary>Runs a listen; a constructor that throws is reported, and its class listens for nothing.</summary>
        private static void RunListen(Action listen)
        {
            try
            {
                listen();
            }
            catch (Exception error)
            {
                Errors.Report("Moonwell.Setup", error);
            }
        }

        /// <summary>Registers a class with its object id and no maker, for kinds such as doodads, upgrades and buffs; throws when the class is registered twice.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Id<T>(int id)
            where T : class
        {
            if (ids.ContainsKey(typeof(T)))
            {
                throw new MoonwellException("ObjectTypes.Id: " + typeof(T).Name + " is registered twice");
            }

            ids[typeof(T)] = id;
        }

#if !MOONWELL_LUA
        /// <summary>Registers a standard class with its game id and maker, each unless one is registered already, with no listen as a standard class has no reactions: a simulation knows every standard class (decision 382).</summary>
        internal static void Standard(Type type, int id, Func<object> make)
        {
            if (!ids.ContainsKey(type))
            {
                ids[type] = id;
            }

            if (typeof(Moonwell.Unit).IsAssignableFrom(type) && !makers.ContainsKey(id))
            {
                makers[id] = () => (Moonwell.Unit)make();
            }
            else if (typeof(Moonwell.Item).IsAssignableFrom(type) && !itemMakers.ContainsKey(id))
            {
                itemMakers[id] = () => (Moonwell.Item)make();
            }
            else if (typeof(Moonwell.Destructable).IsAssignableFrom(type) && !destructableMakers.ContainsKey(id))
            {
                destructableMakers[id] = () => (Moonwell.Destructable)make();
            }
            else if (typeof(Moonwell.Ability).IsAssignableFrom(type) && !abilityMakers.ContainsKey(id))
            {
                abilityMakers[id] = () => (Moonwell.Ability)make();
            }
        }
#endif

        /// <summary>Registers a buff class with the game buff it shows and the hidden ability that carries it on its unit; a buff of the class shows only with this.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void BuffDisplay<T>(int buffId, int carrierId)
            where T : Buff
        {
            var key = Names.ClassOfType(typeof(T));
            if (carriers.ContainsKey(key))
            {
                throw new MoonwellException("ObjectTypes.BuffDisplay: " + typeof(T).Name + " is registered twice");
            }

            buffIds[key] = buffId;
            carriers[key] = carrierId;
            helperAbilities.Add(buffId);
            helperAbilities.Add(carrierId);
        }

        /// <summary>Registers a declared buff class's icon, its object data's, which a kit BuffRow shows when the class sets no HudIcon (decision 351).</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void BuffIcon<T>(string icon)
            where T : Buff
        {
            buffIcons[Names.ClassOfType(typeof(T))] = icon;
        }

        /// <summary>A buff's class's icon from its object data; empty for a class with none registered.</summary>
        internal static string BuffIconOf(Buff buff)
        {
            return buffIcons.TryGetValue(Names.ClassOf(buff), out var icon) ? icon : string.Empty;
        }

        /// <summary>Registers a buff class that an ability lists, by its game buff, so that a buff the game puts on runs its code (decision 152).</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void WatchedBuff<T>(int buffId, Func<Buff> make)
            where T : Buff
        {
            SpellBuffs.Watch(buffId, make);
        }

        /// <summary>Registers an ability that lists a watched buff, and whether it is an aura.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void ListsBuff(int abilityId, int buffId, bool aura)
        {
            SpellBuffs.List(abilityId, buffId, aura);
        }

        /// <summary>Registers the unit type of the dummy that casts spells for <c>CastOn</c> and <c>CastAt</c>, which the build declares.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void DummyType(int unitTypeId)
        {
            DummyTypeId = unitTypeId;
        }

        /// <summary>Registers a unit type a package keeps for itself, such as the pathing package's hidden units that try places: Moonwell never takes a unit of it in, so map code never meets one.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void HelperType(int unitTypeId)
        {
            helperTypes.Add(unitTypeId);
        }

        /// <summary>Whether a unit type is the casting dummy's or one a package registered with HelperType.</summary>
        internal static bool IsHelper(int unitTypeId)
        {
            return unitTypeId == DummyTypeId || helperTypes.Contains(unitTypeId);
        }

        /// <summary>Registers the order string a unit is given to cast its own ability of a class (<c>unit.Order&lt;T&gt;()</c>).</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void AbilityOrder(int abilityId, string order)
        {
            abilityOrders[abilityId] = order;
        }

        /// <summary>Registers what a Channel class of the map takes as its target: its Target Type, 0 none, 1 a unit, 2 a point, 3 a unit or a point. A development build writes it for the report of an order of the wrong kind (<c>unit.OrderAt&lt;T&gt;()</c> on a class that takes no target); a release build writes none.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void AbilityShape(int abilityId, int targetType)
        {
            abilityShapes[abilityId] = targetType;
        }

        /// <summary>What an ability class takes as its target (see <see cref="AbilityShape"/>); -1 when none is registered.</summary>
        internal static int ShapeOf(int abilityId)
        {
            return abilityShapes.TryGetValue(abilityId, out var shape) ? shape : -1;
        }

        /// <summary>Whether the call is the first of its name made on a class: true once for each class and call, so an order of the wrong kind is reported once.</summary>
        internal static bool FirstWrongCall(int abilityId, string call)
        {
            return reportedShapes.Add(abilityId + "/" + call);
        }

        /// <summary>The order string a unit is given to cast an ability: the one registered for its class (<see cref="AbilityOrder"/>), else the one a dummy casts it with; null when none is known.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static string? OrderFor(int abilityId)
        {
            return abilityOrders.TryGetValue(abilityId, out var order) ? order : OrderOf(abilityId);
        }

        /// <summary>Registers the order string a dummy casts a spell with, and whether the spell's targets are only its caster.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void CastOrder(int abilityId, string order, bool selfOnly)
        {
            castOrders[abilityId] = order;
            if (selfOnly)
            {
                landsOnCaster.Add(abilityId);
            }
        }

        /// <summary>Registers an ability of the map's based on Channel (ANcl), declared or from World Editor, so that its cast reads its follow through time.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Channel(int abilityId)
        {
            channels.Add(abilityId);
        }

        /// <summary>Whether an ability is Channel (ANcl) or based on it: only its follow through time is how long it channels, as the game reads that field from every spell's first data field (Flame Strike's gave its damage, seen 11-28).</summary>
        internal static bool IsChannel(int abilityId)
        {
            return abilityId == ChannelId || channels.Contains(abilityId);
        }

        /// <summary>The standard Channel's id, ANcl.</summary>
        private const int ChannelId = 0x414E636C;

        /// <summary>Registers a research a spell requires, at the level it requires, for the report of a refused dummy cast.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void Requires(int abilityId, int techId, int level)
        {
            if (!requirements.TryGetValue(abilityId, out var list))
            {
                list = new List<(int Tech, int Level)>();
                requirements[abilityId] = list;
            }

            list.Add((techId, level));
        }

        /// <summary>Registers the unit types a unit type trains, as its object data lists them, for <c>TrainsOf</c>: the natives read no type's list, so the build writes each type's for a map whose code asks it.</summary>
        /// <param name="unitTypeId">The trainer's type id.</param>
        /// <param name="trained">The four-character ids of the types it trains, separated by commas.</param>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void RegisterTrains(int unitTypeId, string trained)
        {
            if (trains == null)
            {
                trains = new Dictionary<int, int[]>();
            }

            var parts = trained.Split(',');
            var list = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                list[i] = FourCC(parts[i]);
            }

            trains[unitTypeId] = list;
        }

        /// <summary>
        /// The unit types a unit type trains: a building's units and an altar's heroes, as its object data lists them (World Editor's
        /// Techtree - Units Trained), standard or the map's own, in that order, empty when it trains none. The natives read no such
        /// list, so the build writes the table of every standard type and every type of the map for a map whose code names this method;
        /// a call from code the build did not see (a package's) in a map that has no table throws.
        /// </summary>
        /// <param name="unitTypeId">The trainer's type id, such as <c>FourCC("htow")</c> or the id a class is registered with.</param>
        /// <returns>The trained types' ids.</returns>
        /// <exception cref="InvalidOperationException">The map has no table of what types train.</exception>
        [LocalSafe]
        public static IReadOnlyList<int> TrainsOf(int unitTypeId)
        {
            if (trains == null)
            {
                throw new InvalidOperationException("what a unit type trains is not known: the build writes the table only for a map whose own code calls ObjectTypes.TrainsOf. In a simulation the table is the one the map's last moonwell build wrote (build/generated/SimulatedStart.g.cs): build the map, then compile the tests again");
            }

            return trains.TryGetValue(unitTypeId, out var list) ? list : NoTrains;
        }

        /// <summary>Registers what an ability may target at each level, from level 1, as its object data writes each list ("air,ground,enemies"): the natives read no ability's targets, so the build writes them for a map whose code asks Ability.CanTarget.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void TargetsAllowed(int abilityId, string[] levels)
        {
            var lists = new int[levels.Length];
            for (var i = 0; i < levels.Length; i++)
            {
                lists[i] = TargetLists.Parse(levels[i]);
            }

            targetLists[abilityId] = lists;
        }

        /// <summary>
        /// Registers the lists of the standard abilities, in pairs: a list as the object data writes it, then the four-character
        /// ids of the abilities that have it at every level, run together ("AHtbAHhb"). An ability already registered keeps its
        /// own, which the build writes for those the map changes or whose levels differ.
        /// </summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public static void StandardTargets(string[] groups)
        {
            for (var i = 0; i + 1 < groups.Length; i += 2)
            {
                var lists = new[] { TargetLists.Parse(groups[i]) };
                var ids = groups[i + 1];
                for (var at = 0; at + 4 <= ids.Length; at += 4)
                {
                    var id = FourCC(ids.Substring(at, 4));
                    if (!targetLists.ContainsKey(id))
                    {
                        targetLists[id] = lists;
                    }
                }
            }
        }

        /// <summary>Whether an ability's lists are registered.</summary>
        internal static bool CarriesTargets(int abilityId)
        {
            return targetLists.TryGetValue(abilityId, out var lists) && lists.Length > 0;
        }

        /// <summary>What an ability may target at a level index, in the game's target flags (negative with Ancient, the top bit), the last level's past its levels; 0 when none is registered.</summary>
        internal static int TargetsOf(int abilityId, int levelIndex)
        {
            if (!targetLists.TryGetValue(abilityId, out var lists) || lists.Length == 0)
            {
                return 0;
            }

            return lists[levelIndex < 0 ? 0 : levelIndex >= lists.Length ? lists.Length - 1 : levelIndex];
        }

        /// <summary>The dummy's unit type; 0 when the map's code casts with none.</summary>
        internal static int DummyTypeId { get; private set; }

        /// <summary>
        /// The order string a dummy casts a spell with: the one registered for it, else the engine's order of a standard spell
        /// whose data has no <c>Order</c> (<c>EngineOrders</c>); null when none is known.
        /// </summary>
        internal static string? OrderOf(int abilityId)
        {
            if (castOrders.TryGetValue(abilityId, out var order))
            {
                return order;
            }

            return EngineOrders.TryGetValue(abilityId, out var engine) ? engine : null;
        }

        /// <summary>
        /// The orders of the standard spells that the game's data gives no <c>Order</c> for: they take their order from the
        /// ability they are made from, in the game's code. Life Drain (ANdr, ACdr) is "drain" and Firebolt (ANfb, ACfb, Awfb)
        /// "firebolt" (not yet seen in the game; the guide lists them). A registered order wins over these.
        /// </summary>
        private static readonly Dictionary<int, string> EngineOrders = new Dictionary<int, string>
        {
            { 0x414E6472, "drain" },
            { 0x41436472, "drain" },
            { 0x414E6662, "firebolt" },
            { 0x41436662, "firebolt" },
            { 0x41776662, "firebolt" },
        };

        /// <summary>Whether a spell's targets are only its caster, so that a dummy's cast lands on the dummy.</summary>
        internal static bool SelfOnly(int abilityId)
        {
            return landsOnCaster.Contains(abilityId);
        }

        /// <summary>The name of the class registered with an id, for a report; the id's text when none is.</summary>
        internal static string NameOfId(int id)
        {
            foreach (var entry in ids)
            {
                if (entry.Value == id)
                {
                    return entry.Key.Name;
                }
            }

            return Names.IdText(id);
        }

        /// <summary>The research a spell requires, each with its level; none when the spell requires none.</summary>
        internal static IReadOnlyList<(int Tech, int Level)> RequirementsOf(int abilityId)
        {
            return requirements.TryGetValue(abilityId, out var list) ? list : NoRequirements;
        }

        /// <summary>
        /// The name of an object type by its id, as the game gives it in this machine's language (GetObjectName): a unit, ability or
        /// upgrade type's, standard or the map's own. The game gives it in each player's language, so it is read only inside
        /// Local.For. The game can't give a buff's or a destructable's (it reads "Default string" for a new one and nothing for a
        /// standard one; a destructable's name needs an instance, <c>Destructable.Name</c>), and an item type's was not seen to
        /// read. What the game reads for an id it has no data for was not seen. In the simulation, the name the world was given, else the type's declared one, else empty.
        /// </summary>
        /// <param name="id">The object id, such as <c>FourCC("hfoo")</c> or the id a class is registered with.</param>
        [MachineLocal]
        public static string NameOf(int id)
        {
            return Runtime.World.ObjectNameOf(id);
        }

        /// <summary>
        /// The icon of an object type by its id, as a path (BlzGetAbilityIcon): a unit type's or an ability's, standard or the map's
        /// own. A standard unit type's can differ between machines in different graphics modes, so it is read only inside
        /// Local.For. The game gives no buff's icon (it reads the temporary icon for any buff id), and an item's and an upgrade's
        /// were not seen to read. In the simulation, the icon the world was given, else the type's declared one, else empty.
        /// </summary>
        /// <param name="id">The object id, such as <c>FourCC("hfoo")</c> or the id a class is registered with.</param>
        [MachineLocal]
        public static string IconOf(int id)
        {
            return Runtime.World.IconOf(id);
        }

        /// <summary>The object id a class is registered with; throws when the class is not registered.</summary>
        [LocalSafe]
        public static int IdOf<T>()
        {
            if (!ids.TryGetValue(typeof(T), out var id))
            {
                throw new MoonwellException(typeof(T).Name + " has no object id: it is not registered");
            }

            return id;
        }

        /// <summary>The object id a class is registered with; 0 when the class is not registered. The Lua side of a class's default reads its type id with it.</summary>
        [LocalSafe]
        internal static int IdOfOrZero<T>()
        {
            return ids.TryGetValue(typeof(T), out var id) ? id : 0;
        }

        /// <summary>The object id the class of an object is registered with; 0 when it is not registered.</summary>
        internal static int IdOfClass(object obj)
        {
            return ids.TryGetValue(Names.TypeOf(obj), out var id) ? id : 0;
        }

        /// <summary>The default of a class: the one of the type it is registered with, else one of its own, made with its constructor without parameters. A UnitDefault for a unit class, an ItemDefault for an item class.</summary>
        internal static object DefaultOf<T>()
            where T : Widget, new()
        {
            var kind = typeof(T);
            var unitKind = typeof(Unit).IsAssignableFrom(kind);
            if (!unitKind && !typeof(Item).IsAssignableFrom(kind))
            {
                throw new MoonwellException(kind.Name + " has no default: only units and items have one");
            }

            if (ids.TryGetValue(kind, out var id))
            {
                return unitKind ? DefaultUnit(id, false, kind) : DefaultItem(id, kind);
            }

            if (classDefaults != null && classDefaults.TryGetValue(kind, out var known))
            {
                return known;
            }

            return unitKind ? KeepClassDefault(kind, ViewOf((Unit)Make(kind, () => Another(kind)), 0)) : KeepClassDefault(kind, ViewOf((Item)Make(kind, () => Another(kind)), 0));
        }

        /// <summary>The default of a unit's type: the one of its type id, or of its class when the class has no id and is not registered (see ClassDefault).</summary>
        internal static UnitDefault DefaultOf(Unit unit, int typeId)
        {
            if (typeId != 0)
            {
                return DefaultUnit(typeId, unit is Hero, null);
            }

            return (UnitDefault)ClassDefault(unit);
        }

        /// <summary>The default of an item's type: the one of its type id, or of its class when the class has no id and is not registered.</summary>
        internal static ItemDefault DefaultOf(Item item, int typeId)
        {
            if (typeId != 0)
            {
                return DefaultItem(typeId, null);
            }

            return (ItemDefault)ClassDefault(item);
        }

        /// <summary>The default of the class of an object with no type, made once with the class's constructor, as DefaultOf makes it: the same whichever is asked first.</summary>
        private static object ClassDefault(Widget widget)
        {
            var kind = Names.TypeOf(widget);
            if (classDefaults != null && classDefaults.TryGetValue(kind, out var known))
            {
                return known;
            }

            return widget is Unit
                ? KeepClassDefault(kind, ViewOf((Unit)Make(kind, () => Another(kind)), 0))
                : KeepClassDefault(kind, ViewOf((Item)Make(kind, () => Another(kind)), 0));
        }

        /// <summary>The default a unit made with its class's constructor gives: its class's own (the one the constructor put values on), else, for a class that declares nothing, one read from the type id.</summary>
        [InStep("puts the type id on the object its caller has just made with the class's constructor for this default, which no machine holds or reads for anything else: a machine that reads a default first only makes it earlier than the others")]
        private static UnitDefault ViewOf(Unit made, int typeId)
        {
            made.TypeId = typeId;
            made.IsGone = true;
            return made.DeclaredDefault() ?? (made is Hero ? new HeroDefault(typeId) : new UnitDefault(typeId));
        }

        /// <summary>The default an item made with its class's constructor gives, as ViewOf.</summary>
        [InStep("puts the type id on the object its caller has just made with the class's constructor for this default, which no machine holds or reads for anything else: a machine that reads a default first only makes it earlier than the others")]
        private static ItemDefault ViewOf(Item made, int typeId)
        {
            made.TypeId = typeId;
            made.IsGone = true;
            return made.DeclaredDefault() ?? new ItemDefault(typeId);
        }

        /// <summary>Keeps a class's default, and gives it.</summary>
        [InStep("keeps once per class, a default its caller has just made with the class's constructor (Make), which the map's check follows: a machine that reads a class's default first only makes it earlier than the others, which make the same one at their first read")]
        private static object KeepClassDefault(Type kind, object made)
        {
            if (classDefaults == null)
            {
                classDefaults = new Dictionary<Type, object>();
            }

            classDefaults[kind] = made;
            return made;
        }

        /// <summary>A new object of a unit or item class, made with its constructor without parameters; an exception the constructor throws comes out as it is (new T() wraps it on .NET). In Lua a type's table holds the class at [1], which makes an object when called.</summary>
        /// @CSharpLua.Template = "{0}[1]()"
        private static Widget Another(Type kind)
        {
            return Construct(kind);
        }

        /// <summary>Another on .NET; CSharp.lua does not compile it.</summary>
        /// @CSharpLua.Ignore
        private static Widget Construct(Type kind)
        {
            return (Widget)Activator.CreateInstance(kind, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DoNotWrapExceptions, null, null, null)!;
        }

        /// <summary>Makes the object of a class or a registered type id (the key) with a function; throws, naming the class, when it is already being made: its constructor read its default, so making it again would never end.</summary>
        private static T Make<T>(object key, Func<T> make)
            where T : Widget
        {
            if (making == null)
            {
                making = new HashSet<object>();
            }

            if (!making.Add(key))
            {
                throw new MoonwellException(ClassNameOf(key) + "'s default object is read while its constructor runs; read the field itself");
            }

            try
            {
                return make();
            }
            finally
            {
                making.Remove(key);
            }
        }

        /// <summary>The class a type id's default is made as before its maker is registered: the most derived of the class asked for and the classes registered with the id that inherit it, so that a class that replaces a standard one, whose maker is the id's, is made rather than the standard one.</summary>
        private static Type ClassOfId(int typeId, Type asked)
        {
            var chosen = asked;
            foreach (var registered in ids)
            {
                if (registered.Value == typeId && registered.Key != chosen && chosen.IsAssignableFrom(registered.Key))
                {
                    chosen = registered.Key;
                }
            }

            return chosen;
        }

        /// <summary>The name of the class Make makes a default of: the class itself, or the one registered with the type id.</summary>
        private static string ClassNameOf(object key)
        {
            if (key is Type kind)
            {
                return kind.Name;
            }

            foreach (var registered in ids)
            {
                if (registered.Value == (int)key)
                {
                    return registered.Key.Name;
                }
            }

            return key.ToString()!;
        }

        /// <summary>The object whose constructor ran for a registered unit class: the one the registration made, else, when a read of the class's default comes first, the one that read made. The class's constructor runs once for it, whichever comes first, and a default is read from it.</summary>
        private static Unit HeldUnit(int id, Type? kind, Func<Unit> make)
        {
            if (unitHolders == null)
            {
                unitHolders = new Dictionary<int, Unit>();
            }

            if (!unitHolders.TryGetValue(id, out var held) || (kind != null && Names.TypeOf(held) != kind))
            {
                held = Make(id, make);
                unitHolders[id] = held;
            }

            return held;
        }

        /// <summary>The object whose constructor ran for a registered item class, as HeldUnit's.</summary>
        private static Item HeldItem(int id, Type? kind, Func<Item> make)
        {
            if (itemHolders == null)
            {
                itemHolders = new Dictionary<int, Item>();
            }

            if (!itemHolders.TryGetValue(id, out var held) || (kind != null && Names.TypeOf(held) != kind))
            {
                held = Make(id, make);
                itemHolders[id] = held;
            }

            return held;
        }

        /// <summary>The object whose constructor ran for a registered unit type, whatever its class: as HeldUnit, for a read that has only the type's maker.</summary>
        private static Unit HeldOf(int id, Func<Unit> make)
        {
            return unitHolders != null && unitHolders.TryGetValue(id, out var held) ? held : HeldUnit(id, null, make);
        }

        /// <summary>The object whose constructor ran for a registered item type, whatever its class.</summary>
        private static Item HeldOfItem(int id, Func<Item> make)
        {
            return itemHolders != null && itemHolders.TryGetValue(id, out var held) ? held : HeldItem(id, null, make);
        }

        /// <summary>The default of a unit type, made once: the one the class registered for the type gives (read from the object its registration made, so no constructor runs for it), else, when a class registered with the id asks before its maker is registered (a setup of the map's own; Registering registers every maker first), the one that class gives (ClassOfId), else, for a type no class declares, one that reads the type's values by its id (a HeroDefault for a hero type).</summary>
        [InStep("the maker it runs is the parameterless constructor of the map's class registered for the type (ObjectTypes.Unit<T>), which the map's check follows wherever the map reads a Default inside Local.For; Moonwell's own part is a cache filled once, with a default of the same class and type id on every machine")]
        private static UnitDefault DefaultUnit(int typeId, bool hero, Type? asked)
        {
            if (unitDefaults == null)
            {
                unitDefaults = new Dictionary<int, UnitDefault>();
            }

            if (unitDefaults.TryGetValue(typeId, out var known))
            {
                return known;
            }

            var maker = UnitMaker(typeId);
            UnitDefault made;
            if (maker != null)
            {
                made = ViewOf(HeldOf(typeId, maker), typeId);
            }
            else if (asked != null)
            {
                var kind = ClassOfId(typeId, asked);
                made = ViewOf(HeldUnit(typeId, kind, () => (Unit)Another(kind)), typeId);
            }
            else
            {
                made = hero ? new HeroDefault(typeId) : new UnitDefault(typeId);
            }

            unitDefaults[typeId] = made;
            return made;
        }

        /// <summary>The default of an item type, made once: as DefaultUnit's, with an ItemDefault for a type no class declares.</summary>
        [InStep("as DefaultUnit's: the maker is the map's registered item class's constructor, which the map's check follows where it reads a Default inside Local.For")]
        private static ItemDefault DefaultItem(int typeId, Type? asked)
        {
            if (itemDefaults == null)
            {
                itemDefaults = new Dictionary<int, ItemDefault>();
            }

            if (itemDefaults.TryGetValue(typeId, out var known))
            {
                return known;
            }

            var maker = ItemMaker(typeId);
            ItemDefault made;
            if (maker != null)
            {
                made = ViewOf(HeldOfItem(typeId, maker), typeId);
            }
            else if (asked != null)
            {
                var kind = ClassOfId(typeId, asked);
                made = ViewOf(HeldItem(typeId, kind, () => (Item)Another(kind)), typeId);
            }
            else
            {
                made = new ItemDefault(typeId);
            }

            itemDefaults[typeId] = made;
            return made;
        }

        /// <summary>The id of the map's unit class of that name, in any case ("footman" for a Footman class), or 0 when none is registered: the debug mode's -spawn.</summary>
        internal static int UnitIdOfName(string name)
        {
            var kind = UnitClassOfName(name);
            return kind == null ? 0 : ids[kind];
        }

        /// <summary>The map's registered unit class of that name, in any case, or null when none is: a Stat's base by text.</summary>
        internal static Type? UnitClassOfName(string name)
        {
            var wanted = name.ToLower();
            foreach (var pair in ids)
            {
                if (makers.ContainsKey(pair.Value) && pair.Key.Name.ToLower() == wanted)
                {
                    return pair.Key;
                }
            }

            return null;
        }

        /// <summary>The object id made from four characters, the first one the highest byte.</summary>
        [LocalSafe]
        public static int FourCC(string code)
        {
            return ((Code(code, 0) * 256 + Code(code, 1)) * 256 + Code(code, 2)) * 256 + Code(code, 3);
        }

        /// <summary>The four characters of an object id, as World Editor shows them ("hfoo", "h00X"), the first from the highest byte; FourCC's reverse (since 0.60.0). A byte that is no letter or digit comes as its own character.</summary>
        [LocalSafe]
        public static string IdText(int id)
        {
            return Names.IdText(id);
        }

        /// <summary>The function that makes the object of a registered unit type; null for an id that is not registered.</summary>
        internal static Func<Unit>? UnitMaker(int id)
        {
            if (makers.TryGetValue(id, out var maker))
            {
                return maker;
            }

            return null;
        }

        /// <summary>The function that makes the object of a registered item type; null for an id that is not registered.</summary>
        internal static Func<Item>? ItemMaker(int id)
        {
            if (itemMakers.TryGetValue(id, out var maker))
            {
                return maker;
            }

            return null;
        }

        /// <summary>The function that makes the object of a registered destructable type; null for an id that is not registered.</summary>
        internal static Func<Destructable>? DestructableMaker(int id)
        {
            if (destructableMakers.TryGetValue(id, out var maker))
            {
                return maker;
            }

            return null;
        }

        /// <summary>The function that makes the object of a registered upgrade type; null for an id that is not registered.</summary>
        internal static Func<Moonwell.Upgrade>? UpgradeMaker(int id)
        {
            if (upgradeMakers.TryGetValue(id, out var maker))
            {
                return maker;
            }

            return null;
        }

        /// <summary>The function that makes the object of a registered ability type; null for an id that is not registered.</summary>
        internal static Func<Ability>? AbilityMaker(int id)
        {
            if (abilityMakers.TryGetValue(id, out var maker))
            {
                return maker;
            }

            return null;
        }

        /// <summary>The hidden ability that carries a buff on its unit: 0 when its class has no display.</summary>
        internal static int CarrierOf(Buff buff)
        {
            if (carriers.TryGetValue(Names.ClassOf(buff), out var carrier))
            {
                return carrier;
            }

            return 0;
        }

        /// <summary>The game buff a buff shows: 0 when its class has no display.</summary>
        internal static int BuffIdOf(Buff buff)
        {
            if (buffIds.TryGetValue(Names.ClassOf(buff), out var id))
            {
                return id;
            }

            return 0;
        }

        /// <summary>Whether an ability id is one Moonwell puts on a unit for itself, and not the map's or the game's: a stat's bonus ability, a buff's carrier or its game buff, or a game buff the map's classes watch.</summary>
        internal static bool IsHelperAbility(int abilityId)
        {
            return helperAbilities.Contains(abilityId) || StatSheet.IsBonusAbility(abilityId) || SpellBuffs.Watches(abilityId);
        }

        /// <summary>Forgets every registered type; Runtime.Reset calls it.</summary>
        internal static void Reset()
        {
            makers = new Dictionary<int, Func<Unit>>();
            itemMakers = new Dictionary<int, Func<Item>>();
            destructableMakers = new Dictionary<int, Func<Destructable>>();
            abilityMakers = new Dictionary<int, Func<Moonwell.Ability>>();
            upgradeMakers = new Dictionary<int, Func<Moonwell.Upgrade>>();
            upgrades = new Dictionary<int, Moonwell.Upgrade>();
            ids = new Dictionary<Type, int>();
            buffIds = new Dictionary<object, int>();
            buffIcons = new Dictionary<object, string>();
            carriers = new Dictionary<object, int>();
            helperAbilities = new HashSet<int>();
            castOrders = new Dictionary<int, string>();
            abilityOrders = new Dictionary<int, string>();
            abilityShapes = new Dictionary<int, int>();
            reportedShapes = new HashSet<string>();
            channels = new HashSet<int>();
            landsOnCaster = new HashSet<int>();
            requirements = new Dictionary<int, List<(int Tech, int Level)>>();
            targetLists = new Dictionary<int, int[]>();
            trains = null;
            DummyTypeId = 0;
            helperTypes = new HashSet<int>();
            SpellBuffs.Reset();
            unitDefaults = null;
            itemDefaults = null;
            unitHolders = null;
            itemHolders = null;
            classDefaults = null;
            making = null;
            waiting = null;
        }

        /// <summary>The character code at an index of a string.</summary>
        private static int Code(string code, int index)
        {
            return (int)code[index];
        }
    }
}
