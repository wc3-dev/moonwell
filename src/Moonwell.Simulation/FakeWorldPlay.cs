using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>
    /// The fake world's play, which a Simulation turns on: in each 0.02 s step the units of a type with numbers walk, chase,
    /// swing, acquire and cast, and each order stands its unit 8 steps first. Off, the fake is as it always was.
    /// </summary>
    public sealed partial class FakeWorld
    {
        /// <summary>Whether the play runs: only once a Simulation started it.</summary>
        private bool playing;

        /// <summary>The last play step run; 0 before the first.</summary>
        private int playStep;

        /// <summary>How many play steps have run.</summary>
        internal int PlayedSteps => playStep;

        /// <summary>The play step an order given now is stamped with: the next one to run.</summary>
        private int nextPlay = 1;

        /// <summary>The bonus ability Moonwell's stats put a unit's green damage on (field Iatt).</summary>
        private static readonly int damageBonusAbility = ObjectTypes.FourCC("AMWd");

        /// <summary>The bonus ability Moonwell's stats put a unit's attack speed on (field Isx1).</summary>
        private static readonly int attackSpeedBonusAbility = ObjectTypes.FourCC("AMWs");

        /// <summary>The stun's buff of a Bash and of the stun by pause, the one the game's stun was seen to carry (game facts, 11-21); a unit holding it is stunned.</summary>
        private static readonly int stunBuff = ObjectTypes.FourCC("BPSE");

        /// <summary>The stun buff of the Stunned object type, a stun by its tooltip, "cannot move, attack or cast spells"; not seen on a unit in the game, and Storm Bolt's buff is not it (game facts, 11-03).</summary>
        private static readonly int tooltipStunBuff = ObjectTypes.FourCC("BSTN");

        /// <summary>The steps from a stun's end to the earliest next swing: 0.1 s, as the game's first swing after a stun came (seen 12-13, 3.0.1.24371).</summary>
        private const int StunRecoverySteps = 5;

        /// <summary>The steps from an order to use an item on a target or at a place to the cast, when the unit is already in range: 6, 0.12 s, as the game's item-use event came (seen 12-14, a wand used on a unit 300 away; the unit's own cast point and the hold of an ordinary order are not in it).</summary>
        private const int ItemCastSteps = 6;

        /// <summary>How many slots a unit's item use orders run through, 852008 for the first.</summary>
        private const int ItemSlots = 6;

        /// <summary>The least 1 + attack speed bonus a swing is played at, so a swing still comes: five times slower at most. The game's own slow limit is not measured.</summary>
        private const float LeastAttackSpeedFactor = 0.2f;

        /// <summary>The most 1 + attack speed bonus the game's attack rate keeps: a swing comes at most five times faster (game facts, the attack rate).</summary>
        private const float MostAttackSpeedFactor = 5.0f;

        /// <summary>A way of this or less (the missile's flight less its launch Y) lands with the launch, with no flight: an archer's 88 did, an Archmage's 100 flew (seen 11-19).</summary>
        private const float LandsAtLaunch = 90.0f;

        /// <summary>The missiles in the air, in the order launched.</summary>
        private readonly List<Flight> flights = new List<Flight>();

        /// <summary>How many played units have a swing under way, so that a step with none skips the pass over them.</summary>
        private int swinging;

        /// <summary>The play's own dice, which the damage of each swing is drawn from.</summary>
        private Dice playDice = null!;

        /// <summary>The numbers of each unit type, by type id.</summary>
        private readonly Dictionary<int, UnitNumbers> typeNumbers = new Dictionary<int, UnitNumbers>();

#if !MOONWELL_LUA
        /// <summary>The types the object data gave no numbers, so that each is looked up once.</summary>
        private readonly HashSet<int> numberless = new HashSet<int>();

        /// <summary>The units made while the play ran whose type the simulation knows nothing of: no numbers were given, no class of the map declares the id and Moonwell.Objects has no standard object for it.</summary>
        private readonly HashSet<unit> dataless = new HashSet<unit>();

        /// <summary>The abilities a played cast of which was told to <c>sim.Errors</c> as cast with <see cref="PlaySpellEvents"/> off.</summary>
        private readonly HashSet<int> spellEventsTold = new HashSet<int>();

        /// <summary>The units made while the play ran whose type the simulation has numbers for, so that their abilities are known.</summary>
        private readonly HashSet<unit> abilitiesKnown = new HashSet<unit>();
#endif

        /// <summary>What the play keeps of each unit it plays.</summary>
        private readonly Dictionary<unit, PlayedUnit> played = new Dictionary<unit, PlayedUnit>();

        /// <summary>The order string each ability type is cast with, as SetAbilityOrder gives it.</summary>
        private readonly Dictionary<int, string> abilityOrders = new Dictionary<int, string>();

#if !MOONWELL_LUA
        /// <summary>The numbers each ability type's object data gave, null for none, so that each is looked up once.</summary>
        private readonly Dictionary<int, SpellNumbers?> spellNumbers = new Dictionary<int, SpellNumbers?>();
#endif

        /// <summary>Gives an ability type the order string the play casts it with; on .NET it replaces its object data's. The cooldown and mana cost a cast uses are its unit's (SetAbilityCooldown, SetAbilityManaCost), else on .NET its object data's.</summary>
        public void SetAbilityOrder(int abilityId, string order)
        {
            abilityOrders[abilityId] = order;
        }

        /// <summary>Turns the play on, with its dice from the seed and the map's random numbers (Pick) from the seed after it.</summary>
        internal void StartPlay(int seed)
        {
            playing = true;
            playDice = new Dice(seed);
            var mapDice = new Dice(seed + 1);
            Pick = (low, high) => mapDice.Int(low, high);
        }

        /// <summary>Gives a unit type its numbers, for the units of the type made from now on.</summary>
        internal void SetNumbers(int typeId, UnitNumbers numbers)
        {
            typeNumbers[typeId] = numbers;
        }

        /// <summary>What the play keeps of a unit; null for one it does not play.</summary>
        internal PlayedUnit? PlayedOf(unit unit)
        {
            return played.TryGetValue(unit, out var unitPlay) ? unitPlay : null;
        }

        /// <summary>How many units the world made that the slot owns, alive and not removed, Moonwell's dummies and helper units left out.</summary>
        internal int AliveOf(int slot)
        {
            var count = 0;
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var made = madeUnits[i];
                if (!Gone(made) && !IsHelperUnit(made) && UnitSlot(made) == slot)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// One step: its time, with Moonwell's timers due by then (the brains' step among them), then the play over the units
        /// made before it, in the order made. An order given in the timers is stamped with this step, one given in the play
        /// with the next. A dead unit, a removed one and a paused one do nothing; one seen dead and alive again (a revived hero)
        /// comes back idle.
        /// </summary>
        internal void PlayOneStep()
        {
            playStep++;
            var k = playStep;
            nextPlay = k;
            AdvanceTo(k / 50.0f);
            nextPlay = k + 1;
            LandHits(k);
            ProductionStep(k);
            var count = madeUnits.Count;
            for (var i = 0; i < count; i++)
            {
                var made = madeUnits[i];
                if (!played.TryGetValue(made, out var unitPlay))
                {
                    continue;
                }

                if (dead.Contains(made))
                {
                    unitPlay.SeenDead = true;
                    queues.Remove(made);
                    continue;
                }

                if (Gone(made))
                {
                    continue;
                }

                if (unitPlay.SeenDead)
                {
                    unitPlay.SeenDead = false;
                    currentOrders[made] = 0;
                    unitPlay.Walking = false;
                    unitPlay.Target = null;
                    unitPlay.HasPoint = false;
                    unitPlay.Holding = false;
                    unitPlay.Stunned = false;
                    unitPlay.CastStage = 0;
                    unitPlay.CastAbility = 0;
                    unitPlay.ChannelHeld = false;
                    unitPlay.ChannelFree = false;
                    unitPlay.UseItem = null;
                }

                if (PausedUnits.Contains(made))
                {
                    continue;
                }

                if (IsStunnedByBuff(made) || HeldCount(made) > 0)
                {
                    // A stunned unit does nothing: no swing, walk or acquiring (the swing under way is dropped in LandHits).
                    unitPlay.Stunned = true;
                    if (unitPlay.ChannelFree && IsStunnedByBuff(made))
                    {
                        // A stun ends a channel that Disable Other Abilities does not hold, with the end-cast event and no finish (seen 12-16: Storm Bolt's stun ended a Channel ability with it off, and Blizzard, at the bolt's landing; one with it on ran its whole time).
                        EndPlayedCast(made, unitPlay);
                        currentOrders[made] = 0;
                    }
                    else if (unitPlay.ChannelHeld && HeldCount(made) > 0)
                    {
                        // A hold ends a channel under way, and the unit is idle at its end (seen 12-16).
                        EndPlayedCast(made, unitPlay);
                        currentOrders[made] = 0;
                    }

                    continue;
                }

                if (unitPlay.Stunned)
                {
                    // Its first swing after a stun comes 0.1 s after the stun's end (seen 12-13); a longer cooldown still running holds.
                    unitPlay.Stunned = false;
                    unitPlay.NextSwing = Math.Max(unitPlay.NextSwing, k + StunRecoverySteps);
                }

                if (k < unitPlay.ReadyStep)
                {
                    // An order given in this step's play is stamped with the next: its 8 steps start there.
                    if (k >= unitPlay.ReadyStep - 8)
                    {
                        unitPlay.Stood++;
                    }

                    continue;
                }

                Act(made, unitPlay, k);
                RunDamageZero();
                StartNextQueued(made);
            }
        }

        /// <summary>Whether a unit holds a stun buff (BPSE or BSTN, any level above 0), which a test gives with <c>GameBuffs.Give</c> or a dummy spell's <c>GameBuffs.Hit</c>. The model rests on the game's stun by Storm Bolt (seen 12-13): that its buff is one of these two is not known.</summary>
        private bool IsStunnedByBuff(unit unit)
        {
            return OwnAbilityLevel(unit, stunBuff) > 0 || OwnAbilityLevel(unit, tooltipStunBuff) > 0;
        }

        /// <summary>The armor's factor on damage, as the game's: 1 - 0.06a / (1 + 0.06a) for armor of 0 or more, 2 - 0.94^n below, n the armor's whole part toward zero, at most 20 (seen 11-06).</summary>
        internal static float ArmorFactor(float armor)
        {
            if (armor >= 0.0f)
            {
                return 1.0f - 0.06f * armor / (1.0f + 0.06f * armor);
            }

            return 2.0f - (float)Math.Pow(0.94, Math.Min(20, (int)-armor));
        }

        /// <summary>Seeds a unit made while the play runs, when its type has numbers, before Moonwell takes it in: its life, mana, move speed, armor, average damage and abilities, and what the play keeps of it.</summary>
        private void Seed(unit made, int typeId)
        {
            if (!playing)
            {
                return;
            }

            var numbers = NumbersOf(typeId);
            if (numbers == null)
            {
#if !MOONWELL_LUA
                dataless.Add(made);
#endif
                return;
            }

#if !MOONWELL_LUA
            abilitiesKnown.Add(made);
#endif
            maxLives[made] = numbers.Life;
            lives[made] = numbers.Life;
            maxManas[made] = numbers.MaxMana;
            manas[made] = Math.Min(numbers.Mana, numbers.MaxMana);
            foreach (var abilityId in numbers.Abilities)
            {
                SetAbilityLevel(made, abilityId, 1);
            }

            foreach (var kind in numbers.Kinds)
            {
                MakeKind(made, kind);
            }

            SeedTargets(made, numbers);
            SeedWeapons(made, numbers);
            if (numbers.Flies)
            {
                MakeFlying(made, numbers.FlyHeight);
            }

            if (numbers.HeroSpells != null)
            {
                heroSpells[made] = numbers.HeroSpells;
            }

            if (numbers.Amphibious)
            {
                MakeAmphibious(made);
            }

            if (numbers.CastPoint > 0.0f)
            {
                castPoints[made] = numbers.CastPoint;
            }

            if (numbers.CastBackswing > 0.0f)
            {
                castBackswings[made] = numbers.CastBackswing;
            }

            moveSpeeds[made] = numbers.MoveSpeed;
            armors[made] = numbers.Armor;
            defenseTypes[made] = TypeCodes.DefenseCode(numbers.DefenseType);
            bounties[made] = numbers.Bounty;
            averageDamages[made] = numbers.Damage + numbers.DamageDice * (numbers.DamageSides + 1) / 2.0f;
            attackCooldowns[made] = numbers.AttackCooldown;
            acquireRanges[made] = numbers.AcquisitionRange;
            attackRanges[made] = numbers.AttackRange;
            foods[made] = numbers.Food;
            if (numbers.Gold > 0)
            {
                resources[made] = numbers.Gold;
            }

            var unitPlay = new PlayedUnit();
            unitPlay.AttackRange = numbers.AttackRange;
            unitPlay.AttackCooldown = numbers.AttackCooldown;
            unitPlay.Damage = numbers.Damage;
            unitPlay.DamageDice = numbers.DamageDice;
            unitPlay.DamageSides = numbers.DamageSides;
            unitPlay.AcquisitionRange = numbers.AcquisitionRange;
            unitPlay.DamagePoint = numbers.AttackDamagePoint;
            unitPlay.MissileSpeed = numbers.AttackMissileSpeed;
            unitPlay.LaunchY = numbers.AttackLaunchY;
            unitPlay.RangeBuffer = numbers.AttackRangeBuffer;
            if (numbers.CollisionSize > 0.0f && !CollisionSizes.ContainsKey(made))
            {
                CollisionSizes[made] = numbers.CollisionSize;
            }

            played[made] = unitPlay;
        }

        /// <summary>A type's numbers: those set, else on .NET those of its object data; null for none.</summary>
        private UnitNumbers? NumbersOf(int typeId)
        {
            if (typeNumbers.TryGetValue(typeId, out var known))
            {
                return known;
            }

#if !MOONWELL_LUA
            if (!numberless.Contains(typeId))
            {
                var read = ObjectNumbers.Of(typeId);
                if (read != null)
                {
                    typeNumbers[typeId] = read;
                    return read;
                }

                numberless.Add(typeId);
            }
#endif
            return null;
        }

        /// <summary>Keeps an order given to a played unit: counted, standing it 8 steps from the step it is stamped with, a walk under way dropped. An order the fake does not know (id 0) is neither counted nor held.</summary>
        private void PlayOrdered(unit ordered, int id, OrderKind kind, float x, float y, unit? target)
        {
            if (id == 0)
            {
                return;
            }

            if (!played.TryGetValue(ordered, out var unitPlay))
            {
                return;
            }

            // Any order, a stop or a move or the same attack again, drops a swing that has not reached its damage point; the cooldown it began is not spent (seen 12-13).
            DropSwing(unitPlay, true);
            EndPlayedCast(ordered, unitPlay);
            unitPlay.UseItem = null;
            unitPlay.Orders++;
            unitPlay.ReadyStep = nextPlay + 8;
            unitPlay.Walking = false;
            unitPlay.Holding = id == 851993;
            unitPlay.Cast = IsSpell(id) ? AbilityFor(ordered, id, kind) : 0;
            unitPlay.Target = target;
            unitPlay.TargetIsEnemy = false;
            unitPlay.Acquired = false;
            unitPlay.Runs = false;
            unitPlay.AnswerEnds = 0;
            unitPlay.HasPoint = kind == OrderKind.Place;
            unitPlay.PointX = x;
            unitPlay.PointY = y;
            if (target != null)
            {
                unitPlay.HasPoint = true;
                unitPlay.PointX = XOf(target);
                unitPlay.PointY = YOf(target);
                unitPlay.TargetIsEnemy = IsAttackable(ordered, target);
            }
        }

        /// <summary>A ready unit's step, by its current order. A cast goes off at the unit's first ready step and ends there, leaving it idle, as the game leaves it at the cast's end (seen 11-14); any other order the play does not carry out (attackground, one on an item) ends there too; patrol stands. Hold position reads 0, as the game's does (seen 11-14), so the play keeps it apart from idle.</summary>
        private void Act(unit made, PlayedUnit unitPlay, int k)
        {
            if (unitPlay.AnswerEnds > 0 && k >= unitPlay.AnswerEnds)
            {
                // The chase that answers a hit ends 9.0 s after the hit, even in melee with the attacker (seen 12-15): the unit walks back to where it stood.
                unitPlay.AnswerEnds = 0;
                if (RawOrderOf(made) == 851983 && unitPlay.Acquired && unitPlay.CastStage == 0)
                {
                    DropSwing(unitPlay, true);
                    currentOrders[made] = 851986;
                    unitPlay.Target = null;
                    unitPlay.TargetIsEnemy = false;
                    unitPlay.Acquired = false;
                    unitPlay.HasPoint = true;
                    unitPlay.PointX = unitPlay.HomeX;
                    unitPlay.PointY = unitPlay.HomeY;
                    unitPlay.Walking = false;
                    return;
                }
            }

            if (unitPlay.Swinging)
            {
                // A unit stands through its swing until the damage point.
                return;
            }

            if (unitPlay.CastStage != 0)
            {
                // A unit stands through its cast point and its backswing (or the casting time); another order ends the cast.
                Casting(made, unitPlay, k);
                return;
            }

            var id = RawOrderOf(made);
            if ((jobs.Count != 0 || rising.Count != 0) && BuilderActs(made, unitPlay, id))
            {
                return;
            }

            if (id == 851993 || (id == 0 && unitPlay.Holding))
            {
                Hold(made, unitPlay, k);
                return;
            }

            if (id == 0)
            {
                Acquire(made, unitPlay);
                return;
            }

            if (id == 851986 || id == 851971)
            {
                if (id == 851971 && unitPlay.Target != null && unitPlay.TargetIsEnemy)
                {
                    Fight(made, unitPlay, unitPlay.Target, k);
                }
                else if (unitPlay.HasPoint)
                {
                    Walk(made, unitPlay, unitPlay.PointX, unitPlay.PointY);
                }
                else
                {
                    currentOrders[made] = 0;
                }

                return;
            }

            if (id == 851983)
            {
                if (unitPlay.Target != null)
                {
                    // An attack taken on its own ends when its target is no longer an enemy; one ordered goes on (documented).
                    if (unitPlay.Acquired && !IsEnemyOf(PlayerAt(UnitSlot(made)), PlayerAt(UnitSlot(unitPlay.Target))))
                    {
                        unitPlay.Acquired = false;
                        currentOrders[made] = 0;
                        return;
                    }

                    Fight(made, unitPlay, unitPlay.Target, k);
                }
                else if (unitPlay.HasPoint && unitPlay.Runs)
                {
                    // The run from an attacker the unit may not attack (seen 12-15): it reads attack and walks on, whatever it meets.
                    Walk(made, unitPlay, unitPlay.PointX, unitPlay.PointY);
                    if (RawOrderOf(made) == 0)
                    {
                        unitPlay.Runs = false;
                    }
                }
                else if (unitPlay.HasPoint)
                {
                    AttackMove(made, unitPlay, k);
                }
                else
                {
                    currentOrders[made] = 0;
                }

                return;
            }

            if (unitPlay.UseItem != null && id == 852008 + unitPlay.UseSlot)
            {
                UseItemStep(made, unitPlay, k);
                return;
            }

            if (id != 851990 && id != 851972)
            {
                if (unitPlay.Cast != 0)
                {
                    GoOff(made, unitPlay.Cast, unitPlay, k);
                    unitPlay.Cast = 0;
                }

                if (unitPlay.CastStage == 0)
                {
                    currentOrders[made] = 0;
                }
            }
        }

        /// <summary>
        /// The id a played unit's order is carried out with. A spell's order (852055 to 852762, as Moonwell counts them) casts the
        /// unit's ability whose order string it is, and is -1, refused as the game refuses it, with no order event, while that
        /// ability's cooldown runs or the unit's mana is below its cost (seen 11-14); with no such ability it is 0, as an order
        /// the fake does not know. Any other order, and every order of a unit not played, keeps its id.
        /// </summary>
        private int PlayId(unit unit, int id, OrderKind kind = OrderKind.None)
        {
            if (!IsSpell(id) || !played.ContainsKey(unit))
            {
                return id;
            }

            var ability = AbilityFor(unit, id, kind);
            if (ability == 0)
            {
                return 0;
            }

            var mana = manas.TryGetValue(unit, out var kept) ? kept : 0.0f;
            return IsAbilityDisabled(unit, ability) || AbilityCooldownLeft(unit, ability) > 0.0f || mana < AbilityManaCost(unit, ability, AbilityLevel(unit, ability) - 1) ? -1 : id;
        }

        /// <summary>
        /// Makes a played unit's cast fire the spell events (false until set): the channel event when the cast starts, the effect
        /// event the caster's cast point later, then the finish and the end-cast event, in the order the game gives them (seen
        /// 11-19), so an ordered ability class's OnCasting, OnCast and OnFinished run, and so do the caster's and the map's spell
        /// reactions. The channel event comes first, a refusal in it stopping the cast with nothing spent; the mana is spent and
        /// the cooldown started with the effect (a stop before it spends nothing, seen 11-19), so the effect event finds them
        /// spent (seen 11-18). The cast point is the unit's (<see cref="CastPointOf"/>: its type's, on .NET its object data's
        /// Animation - Cast Point, the field the game's effect followed, seen 11-21) and the finish comes the ability's casting
        /// time after the effect, else the unit's cast backswing; a cast point of 0 gives the effect in the step of the channel
        /// event and a backswing of 0 the finish in the effect's. A spell with an effect given through
        /// <see cref="FakeDummies.Spell"/> has its events in the order's call already and fires none here. Off by default: the
        /// cases of an ordered spell that count the cooldown and the mana see no spell event.
        /// </summary>
        public bool PlaySpellEvents;

        /// <summary>
        /// A cast goes off at the unit's first ready step: with <see cref="PlaySpellEvents"/> set its channel event comes, and its
        /// effect, finish and end-cast follow at the caster's cast point and backswing (see <see cref="PlaySpellEvents"/>); until
        /// then the unit stands on the spell's order. Without it the ability's cooldown starts and its mana cost is spent at once,
        /// both at the ability's level now, the mana going no lower than 0, and the game is left to do the rest. The events have
        /// the order's target and its place (a unit's own place for a unit target, the point for a point order, 0 and 0 for a
        /// spell with no target, as the game reads it, seen 10-15). shortcut: the cast starts at the end of the order's hold, wherever
        /// the unit stands, where the game walks a unit out of range into it first and gives the channel event in the order's call
        /// when it is in range; the unit is not interrupted by a stun in the cast point; a channel spell's finish comes a backswing
        /// after the effect, not at the end of its channel. Revisit when a map's spell depends on them. An ability taken away in the
        /// hold does nothing.
        /// </summary>
        private void GoOff(unit caster, int ability, PlayedUnit unitPlay, int k)
        {
            var level = AbilityLevel(caster, ability);
            if (level <= 0)
            {
                return;
            }

            var events = PlaySpellEvents && !Dummies.Defines(caster, ability);
            if (!events)
            {
#if !MOONWELL_LUA
                if (!Dummies.Defines(caster, ability) && ObjectTypes.AbilityMaker(ability) != null)
                {
                    var message = "a played unit cast the ability " + Names.IdText(ability) + " of a class of the map with sim.World.PlaySpellEvents off: its mana and cooldown are spent, and its OnCasting, OnCast and OnFinished do not run; set sim.World.PlaySpellEvents = true for them";
                    Errors.Note(message);

                    // sim.Errors keeps it too, once for each ability, so a test that ends with sim.Errors.ExpectNone() or runs with FailOnError fails on it.
                    if (spellEventsTold.Add(ability))
                    {
                        Errors.Reported?.Invoke("Simulation.PlaySpellEvents", new MoonwellException(message), true);
                    }
                }
#endif
                SpendCast(caster, ability, level);
                return;
            }

            // The channel event comes before anything is spent, and a refusal in it stops the cast with nothing spent.
            var target = unitPlay.Target;
            var x = target != null ? UnitX(target) : (unitPlay.HasPoint ? unitPlay.PointX : 0.0f);
            var y = target != null ? UnitY(target) : (unitPlay.HasPoint ? unitPlay.PointY : 0.0f);
            StartCasting(caster, ability, target, x, y);
            if (!casting.ContainsKey(caster))
            {
                return;
            }

            var wait = Simulation.StepsOf(CastPointOf(caster));
            if (wait > 0)
            {
                unitPlay.CastAbility = ability;
                unitPlay.CastStage = 1;
                unitPlay.CastStep = k + wait;
                return;
            }

            TakeCastEffect(caster, ability, unitPlay, k);
        }

        /// <summary>A cast's cooldown starts and its mana cost is spent, the mana going no lower than 0.</summary>
        private void SpendCast(unit caster, int ability, int level)
        {
            StartAbilityCooldown(caster, ability, AbilityCooldown(caster, ability, level - 1));
            var mana = (manas.TryGetValue(caster, out var kept) ? kept : 0.0f) - AbilityManaCost(caster, ability, level - 1);
            manas[caster] = mana > 0.0f ? mana : 0.0f;
        }

        /// <summary>A played cast reaches its cast point: the mana is spent and the cooldown started, the effect event comes, and the finish and end-cast event come now or, after the ability's casting time (else the caster's cast backswing), in the step that is over.</summary>
        private void TakeCastEffect(unit caster, int ability, PlayedUnit unitPlay, int k)
        {
            unitPlay.CastStage = 0;
            unitPlay.CastAbility = 0;
            unitPlay.ChannelHeld = false;
            unitPlay.ChannelFree = false;
            var level = AbilityLevel(caster, ability);
            if (level <= 0)
            {
                // The ability was taken away in the cast point: the cast ends with no effect and nothing spent.
                casting.Remove(caster);
                castAims.Remove(caster);
                currentOrders[caster] = 0;
                if (Listening.Contains(GameEvent.Spell))
                {
                    Inbound.SpellEnded(caster, ability);
                }

                return;
            }

            SpendCast(caster, ability, level);
            if (!TakeEffect(caster, ability))
            {
                currentOrders[caster] = 0;
                return;
            }

            var channel = ChannelSecondsOf(caster, ability, level - 1);
            var castTime = channel > 0.0f ? channel : AbilityCastTime(caster, ability, level - 1);
            var wait = Simulation.StepsOf(castTime > 0.0f ? castTime : CastBackswingOf(caster));
            if (wait > 0)
            {
                unitPlay.CastAbility = ability;
                unitPlay.CastStage = 2;
                unitPlay.CastStep = k + wait;
                unitPlay.ChannelHeld = channel > 0.0f && ChannelLocksOf(ability, level - 1);
                unitPlay.ChannelFree = channel > 0.0f && !unitPlay.ChannelHeld;
                return;
            }

            currentOrders[caster] = 0;
            FinishCast(caster, ability);
        }

        /// <summary>A cast runs to its end: the finish event and the end-cast event.</summary>
        private void FinishCast(unit caster, int ability)
        {
            if (Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellFinished(caster, ability);
                Inbound.SpellEnded(caster, ability);
            }
        }

        /// <summary>A step of a unit in its cast: the effect once the cast point is over, the finish once the backswing is.</summary>
        private void Casting(unit made, PlayedUnit unitPlay, int k)
        {
            if (k < unitPlay.CastStep)
            {
                return;
            }

            var ability = unitPlay.CastAbility;
            if (unitPlay.CastStage == 1)
            {
                TakeCastEffect(made, ability, unitPlay, k);
                return;
            }

            unitPlay.CastStage = 0;
            unitPlay.CastAbility = 0;
            unitPlay.ChannelHeld = false;
            unitPlay.ChannelFree = false;
            currentOrders[made] = 0;
            FinishCast(made, ability);
        }

        /// <summary>A new order ends the cast a played unit is in, as the game's does (seen 11-19): before the effect with its end-cast event and nothing spent, in the backswing with the end-cast event and no finish.</summary>
        private void EndPlayedCast(unit ordered, PlayedUnit unitPlay)
        {
            if (unitPlay.CastStage == 0)
            {
                return;
            }

            var ability = unitPlay.CastAbility;
            if (unitPlay.CastStage == 1)
            {
                casting.Remove(ordered);
                castAims.Remove(ordered);
            }

            unitPlay.CastStage = 0;
            unitPlay.CastAbility = 0;
            unitPlay.ChannelHeld = false;
            unitPlay.ChannelFree = false;
            if (Listening.Contains(GameEvent.Spell))
            {
                Inbound.SpellEnded(ordered, ability);
            }
        }

        /// <summary>The ability of a unit's that a spell's order casts: the one added last whose order string has the order's id and whose kind of target takes the kind of order, as the game takes it (seen 12-13, 12-15: two Channel classes of different kinds on one order each took their own kind); 0 for none.</summary>
        private int AbilityFor(unit unit, int id, OrderKind kind = OrderKind.None)
        {
            if (abilityLevels.TryGetValue(unit, out var levels) && givenOrders.TryGetValue(unit, out var added))
            {
                for (var i = added.Count - 1; i >= 0; i--)
                {
                    if (levels.TryGetValue(added[i], out var level) && level > 0 && OrderIdOf(AbilityOrderOf(added[i])) == id && !RefusesKindOf(added[i], kind))
                    {
                        return added[i];
                    }
                }
            }

            return 0;
        }

        /// <summary>Whether an ability class refuses an order of a kind by what it takes as its target: an order at a place when it takes no target or a unit only, an order on a unit when it takes no target. A class whose kind is not known refuses none, and an order with none is never refused.</summary>
        private bool RefusesKindOf(int ability, OrderKind kind)
        {
            if (kind == OrderKind.None)
            {
                return false;
            }

            var shape = ObjectTypes.ShapeOf(ability);
#if !MOONWELL_LUA
            var numbers = SpellOf(ability);
            if (numbers != null && numbers.Shapes.Length > 0)
            {
                shape = numbers.Shapes[0];
            }
#endif
            return kind == OrderKind.Place ? shape == 0 || shape == 1 : shape == 0;
        }

        /// <summary>Whether the game refuses a played unit's spell order at a unit, as it gives it, before any mana is spent: the unit is magic immune, or the ability's Targets Allowed (its object data's on .NET, SetAbilityTargets's, or the map's) does not take it. An ability with no lists refuses nothing.</summary>
        private bool RefusesTargetOf(unit caster, int id, unit? target)
        {
            if (target == null || id < 0 || !IsSpell(id) || !played.ContainsKey(caster))
            {
                return false;
            }

            var ability = AbilityFor(caster, id);
            if (ability == 0 || !CarriesAbilityTargets(ability))
            {
                return false;
            }

            var list = AbilityTargetsOf(ability, AbilityLevel(caster, ability) - 1);
            var from = Unit.Of(caster);
            var to = Unit.Of(target);
            return from != null && to != null && (IsMagicImmune(target) || !TargetLists.Allows(list, from, to, false));
        }

        /// <summary>The order string an ability type is cast with: SetAbilityOrder's, else on .NET its object data's; "" for none.</summary>
        private string AbilityOrderOf(int abilityId)
        {
            if (abilityOrders.TryGetValue(abilityId, out var order))
            {
                return order;
            }

#if !MOONWELL_LUA
            var numbers = SpellOf(abilityId);
            if (numbers != null)
            {
                return numbers.Order;
            }
#endif
            return "";
        }

        /// <summary>An ability type's cooldown at a level index from its object data: the one SetAbilityData gave, else the play's on .NET; 0 otherwise.</summary>
        private float DeclaredCooldown(int abilityId, int levelIndex)
        {
            if (dataCooldowns.TryGetValue(LevelKey(abilityId, levelIndex), out var given))
            {
                return given;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null)
            {
                return numbers.Cooldowns[SpellNumbers.Index(numbers.Cooldowns.Length, levelIndex)];
            }
#endif
            return 0.0f;
        }

        /// <summary>An ability type's mana cost at a level index from its object data: the one SetAbilityData gave, else the play's on .NET; 0 otherwise.</summary>
        private int DeclaredManaCost(int abilityId, int levelIndex)
        {
            if (dataManaCosts.TryGetValue(LevelKey(abilityId, levelIndex), out var given))
            {
                return given;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null)
            {
                return numbers.ManaCosts[SpellNumbers.Index(numbers.ManaCosts.Length, levelIndex)];
            }
#endif
            return 0;
        }

        /// <summary>An ability type's cast range at a level index from its object data: the one SetAbilityData gave, else the play's on .NET; 0 otherwise.</summary>
        private float DeclaredRange(int abilityId, int levelIndex)
        {
            if (dataRanges.TryGetValue(LevelKey(abilityId, levelIndex), out var given))
            {
                return given;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null)
            {
                return numbers.Ranges[SpellNumbers.Index(numbers.Ranges.Length, levelIndex)];
            }
#endif
            return 0.0f;
        }

        /// <summary>How long a played cast of a Channel ability channels at a level index: its Follow Through Time, the one SetAbilityChannel gave, else a unit's own (SetAbilityFollowThrough), else the play's on .NET; 0 for any other ability, and otherwise.</summary>
        private float ChannelSecondsOf(unit caster, int abilityId, int levelIndex)
        {
            if (!ObjectTypes.IsChannel(abilityId))
            {
                return 0.0f;
            }

            if (dataFollowThroughs.TryGetValue(LevelKey(abilityId, levelIndex), out var given))
            {
                return given;
            }

            var set = AbilityFollowThrough(caster, abilityId, levelIndex);
            if (set > 0.0f)
            {
                return set;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null && numbers.FollowThroughs.Length > 0)
            {
                return numbers.FollowThroughs[SpellNumbers.Index(numbers.FollowThroughs.Length, levelIndex)];
            }
#endif
            return 0.0f;
        }

        /// <summary>Whether a Channel ability has Disable Other Abilities on at a level index: the one SetAbilityChannel gave, else the play's on .NET; false otherwise.</summary>
        private bool ChannelLocksOf(int abilityId, int levelIndex)
        {
            if (dataLocks.TryGetValue(LevelKey(abilityId, levelIndex), out var given))
            {
                return given;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null && numbers.Locks.Length > 0)
            {
                return numbers.Locks[SpellNumbers.Index(numbers.Locks.Length, levelIndex)];
            }
#endif
            return false;
        }

        /// <summary>Whether a played unit is in the channel of a Channel ability with Disable Other Abilities on: no order ends it, a stop is taken with no effect and a move refused, and it runs its Follow Through Time (seen 12-15; the game's other orders were not tried).</summary>
        private bool HeldByChannel(unit unit)
        {
            return PlaySpellEvents && played.TryGetValue(unit, out var unitPlay) && unitPlay.ChannelHeld;
        }

        /// <summary>The number of levels an ability has: the count a case gave (SetLevelCount), else on .NET while a Simulation plays the Level Count of its object data (a map's class, or the standard ability of its id); false for none.</summary>
        private bool LevelCountOf(int abilityId, out int count)
        {
            if (levelCounts.TryGetValue(abilityId, out count))
            {
                return true;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            if (numbers != null)
            {
                count = numbers.Cooldowns.Length;
                return true;
            }
#endif
            return false;
        }

        /// <summary>Whether an ability is a hero skill: marked so by a case (MarkHeroAbility), else on .NET while a Simulation plays its object data's Hero Ability.</summary>
        private bool IsHeroSkill(int abilityId)
        {
            if (heroAbilities.Contains(abilityId))
            {
                return true;
            }

#if !MOONWELL_LUA
            var numbers = playing ? SpellOf(abilityId) : null;
            return numbers != null && numbers.HeroAbility;
#else
            return false;
#endif
        }

#if !MOONWELL_LUA
        /// <summary>An ability type's numbers from its object data, looked up once; null for none.</summary>
        private SpellNumbers? SpellOf(int abilityId)
        {
            if (!spellNumbers.TryGetValue(abilityId, out var numbers))
            {
                numbers = ObjectNumbers.SpellOf(abilityId);
                spellNumbers[abilityId] = numbers;
            }

            return numbers;
        }
#endif

        /// <summary>Whether an order id is a spell's: 852055 to 852762, as Moonwell counts them.</summary>
        private static bool IsSpell(int id)
        {
            return id >= 852055 && id <= 852762;
        }

        /// <summary>An idle unit that can attack, and is not hidden or loaded (seen 12-12), takes the nearest enemy within its acquisition range as its attack, silently: no order event, not counted, not held. A watched unit's acquire event comes first, its order still reading 0, as the game's does; an order given inside it (full control's hold) is kept instead.</summary>
        private void Acquire(unit made, PlayedUnit unitPlay)
        {
            if (!CanAcquire(unitPlay) || HiddenOrLoaded(made))
            {
                return;
            }

            // An idle worker takes no enemy as its attack (seen 12-16: a peasant hit by code and left idle 485 from its attacker never attacked it).
            if (kinds.TryGetValue(made, out var workerKinds) && workerKinds.Contains(UnitKind.Worker))
            {
                return;
            }

            var found = Nearest(made, AcquiringRange(made, unitPlay), 0.0f, true, true);
            if (found == null)
            {
                return;
            }

            var orders = unitPlay.Orders;
            Acquire(made);
            if (unitPlay.Orders != orders)
            {
                return;
            }

            unitPlay.AnswerEnds = 0;
            currentOrders[made] = 851983;
            unitPlay.Target = found;
            unitPlay.TargetIsEnemy = true;
            unitPlay.Acquired = true;
            unitPlay.HasPoint = false;
            unitPlay.Walking = false;
        }

        /// <summary>How far an acquirer looks, edge to edge: its acquisition range, and for a structure, which cannot walk up to what it acquires, no more than its attack range (seen 12-14: a Guard Tower of 700 and 700 acquired a footman at centre distance 803 and not 806, with its acquisition range set to 500 at 603 and not 606, and set to 1000 still at 803).</summary>
        private float AcquiringRange(unit made, PlayedUnit unitPlay)
        {
            return structures.Contains(made) ? Math.Min(unitPlay.AcquisitionRange, unitPlay.AttackRange) : unitPlay.AcquisitionRange;
        }

        /// <summary>An attack to a point: the nearest enemy within acquisition range is fought, else the unit walks on to the point.</summary>
        private void AttackMove(unit made, PlayedUnit unitPlay, int k)
        {
            unit? found = null;
            if (CanAcquire(unitPlay) && !HiddenOrLoaded(made))
            {
                found = Nearest(made, AcquiringRange(made, unitPlay), 0.0f, true);
            }

            if (found != null)
            {
                unitPlay.Walking = false;
                Fight(made, unitPlay, found, k);
                return;
            }

            Walk(made, unitPlay, unitPlay.PointX, unitPlay.PointY);
        }

        /// <summary>Hold position: never moves, and starts a swing at the best-tiered, then nearest, enemy whose centre is within the attack range and both collision sizes when its cooldown is over (seen 12-14: a held unit swung at a target that stood still at that distance and not 3 farther, for the first swing and each later one).</summary>
        private void Hold(unit made, PlayedUnit unitPlay, int k)
        {
            if (unitPlay.Damage + unitPlay.DamageDice <= 0 || k < unitPlay.NextSwing)
            {
                return;
            }

            var found = Nearest(made, unitPlay.AttackRange, 1.0f, false);
            if (found != null)
            {
                Swing(made, unitPlay, found, k);
            }
        }

        /// <summary>A walking step toward a point: the plan is made at the first, from where the unit stands, in ceil(distance x 50 / speed) steps, and made again when the unit no longer stands where the play put it or its move speed is not the one planned at (the plan's own step then goes at the new speed); at the last the unit stands exactly on the point, idle. A walk of 0 arrives at once; a unit with no speed stands.</summary>
        private void Walk(unit made, PlayedUnit unitPlay, float toX, float toY)
        {
            if (unitPlay.Walking && (XOf(made) != unitPlay.LastX || YOf(made) != unitPlay.LastY || WalkSpeedOf(made) != unitPlay.PlanSpeed))
            {
                unitPlay.Walking = false;
            }

            if (!unitPlay.Walking)
            {
                var fromX = XOf(made);
                var fromY = YOf(made);
                var dx = toX - fromX;
                var dy = toY - fromY;
                var squared = dx * dx + dy * dy;
                if (squared == 0.0f)
                {
                    currentOrders[made] = 0;
                    return;
                }

                var speed = WalkSpeedOf(made);
                if (!(speed > 0.0f))
                {
                    return;
                }

                unitPlay.Walking = true;
                unitPlay.PlanSpeed = speed;
                unitPlay.FromX = fromX;
                unitPlay.FromY = fromY;
                unitPlay.Done = 0;

                // A hair over a whole number of steps counts as it, so that float and double give the same steps. Maths.Sqrt, as the
                // game's own square root is up to 2 parts in 100,000 high: 250 away at 250 read 50.0009 steps there, and 51.
                var steps = Maths.Sqrt(squared) * 50.0 / speed - 0.0001;
                unitPlay.Total = steps <= 1.0 ? 1 : (int)Math.Ceiling(steps);
            }

            unitPlay.Done++;
            if (unitPlay.Done >= unitPlay.Total)
            {
                Place(made, unitPlay, toX, toY);
                unitPlay.Walking = false;
                currentOrders[made] = 0;
                return;
            }

            Place(made, unitPlay, unitPlay.FromX + (toX - unitPlay.FromX) * unitPlay.Done / unitPlay.Total, unitPlay.FromY + (toY - unitPlay.FromY) * unitPlay.Done / unitPlay.Total);
        }

        /// <summary>Puts a played unit at a place, and keeps the place, so that a walk sees when something else moved the unit.</summary>
        private void Place(unit made, PlayedUnit unitPlay, float x, float y)
        {
            unitXs[made] = x;
            unitYs[made] = y;
            unitPlay.LastX = x;
            unitPlay.LastY = y;
            TellPlace(made);
        }

        /// <summary>How near the centres a unit walks to a target it was ordered to attack and may not (seen 12-15: a footman and a flying machine ordered at a gryphon rider came to 8 and read idle).</summary>
        private const float ArrivalAtUnattackable = 8.0f;

        /// <summary>An attack on a unit: ended when the target is dead or gone; in range of a hidden, loaded or invulnerable one, ended with no swing (seen 12-12, 12-13); in range, a swing when the cooldown is over; else a chase of speed / 50, stopping at the range.</summary>
        private void Fight(unit made, PlayedUnit unitPlay, unit target, int k)
        {
            if (Gone(target))
            {
                currentOrders[made] = 0;
                return;
            }

            var x = XOf(made);
            var y = YOf(made);
            var targetX = XOf(target);
            var targetY = YOf(target);
            var dx = targetX - x;
            var dy = targetY - y;
            var squared = dx * dx + dy * dy;
            if (!MayAttack(made, target))
            {
                // An order to attack what no enabled weapon may attack walks all the way to it and ends there, idle, with no swing (seen 12-15, to within 8).
                if (squared <= ArrivalAtUnattackable * ArrivalAtUnattackable + 1.0f)
                {
                    currentOrders[made] = 0;
                    return;
                }

                Approach(made, unitPlay, targetX, targetY, ArrivalAtUnattackable);
                return;
            }

            // A swing starts where the centres are as far apart as the attack range and both collision sizes (seen 12-14, melee and ranged alike).
            var range = unitPlay.AttackRange + CollisionSizeOf(made) + CollisionSizeOf(target);
            // The 1 is a margin for float: a chase stopped at the range must read as in range.
            if (squared <= range * range + 1.0f)
            {
                // shortcut: the order ends in the step the unit stands in range, where the game's ended within half a second of it (an order given on an already hidden unit, seen 12-12) or kept walking up and trying for seconds (an attacker whose target was hidden in the middle of a fight, seen 12-12: acquired ones made no more swings, ordered ones went on with attack and move orders for 3 s or more; a footman's went on for 12 s, an archer's gave up after 3 s, seen 12-13).
                if (HiddenOrLoaded(target) || IsInvulnerable(target))
                {
                    currentOrders[made] = 0;
                    return;
                }

                if (k >= unitPlay.NextSwing)
                {
                    Swing(made, unitPlay, target, k);
                }

                return;
            }

            Approach(made, unitPlay, targetX, targetY, range);
        }

        /// <summary>One step of a chase: the unit moves speed / 50 toward a place, and stops at the range from it; a unit with no speed stands.</summary>
        private void Approach(unit made, PlayedUnit unitPlay, float targetX, float targetY, float range)
        {
            var speed = WalkSpeedOf(made);
            if (!(speed > 0.0f))
            {
                return;
            }

            var x = XOf(made);
            var y = YOf(made);
            var dx = targetX - x;
            var dy = targetY - y;
            var distance = Maths.Sqrt(dx * dx + dy * dy);
            var step = speed / 50.0f;
            var towardX = dx / distance;
            var towardY = dy / distance;
            if (distance - step <= range)
            {
                Place(made, unitPlay, targetX - towardX * range, targetY - towardY * range);
            }
            else
            {
                Place(made, unitPlay, x + towardX * step, y + towardY * step);
            }
        }

        /// <summary>
        /// A swing: the damage plus a draw of the play's dice for each die plus the green damage bonus the unit has now, dealt
        /// before armor as an attack of damage type normal, which the fake's play of the hit cuts by the armor then. The attacked
        /// event comes at the swing and the next swing a cooldown later: the base over 1 + the unit's attack speed bonus now. The hit
        /// comes a damage point after the swing (divided by the same factor), as a melee hit lands or a ranged unit's missile
        /// leaves (seen 12-13); a type with no damage point lands it in the swing's own step.
        /// </summary>
        private void Swing(unit made, PlayedUnit unitPlay, unit target, int k)
        {
            // The middle of the white damage as the world has it now: one set since the unit was made (an owned damage stat) moves every swing by the same amount.
            var raw = unitPlay.Damage + AverageDamageNow(made, unitPlay);
            if (unitPlay.DamageSides >= 1)
            {
                for (var i = 0; i < unitPlay.DamageDice; i++)
                {
                    raw += playDice.Int(1, unitPlay.DamageSides);
                }
            }

            var amount = raw + BonusNow(made, damageBonusAbility);
            var factor = 1.0f + BonusNow(made, attackSpeedBonusAbility);
            factor = factor < LeastAttackSpeedFactor ? LeastAttackSpeedFactor : factor > MostAttackSpeedFactor ? MostAttackSpeedFactor : factor;
            var refund = unitPlay.NextSwing;
            unitPlay.NextSwing = k + Simulation.StepsOf(unitPlay.AttackCooldown / factor);
            amount = amount < 0.0f ? 0.0f : amount;
            var wait = Simulation.StepsOf(unitPlay.DamagePoint / factor);
            if (wait > 0)
            {
                unitPlay.Swinging = true;
                unitPlay.SwingTarget = target;
                unitPlay.SwingAmount = amount;
                unitPlay.SwingLands = k + wait;
                unitPlay.SwingRefund = refund;
                swinging++;
            }

            StartAttack(made, target);
            if (wait == 0)
            {
                Release(made, unitPlay, target, amount);
            }
        }

        /// <summary>Drops a swing that has not reached its damage point, with nothing dealt; the cooldown it began is given back when asked.</summary>
        private void DropSwing(PlayedUnit unitPlay, bool giveBack)
        {
            if (!unitPlay.Swinging)
            {
                return;
            }

            unitPlay.Swinging = false;
            unitPlay.SwingTarget = null;
            swinging--;
            if (giveBack)
            {
                unitPlay.NextSwing = unitPlay.SwingRefund;
            }
        }

        /// <summary>
        /// The hits that land in step k: each swing that reaches its damage point, then each missile in the air. A swing is dropped
        /// when its attacker is paused or stunned (the cooldown not spent), dead or removed before the damage point; at the damage point it is
        /// dropped, with nothing dealt and the cooldown not spent, when the target is dead, hidden, loaded, invulnerable or farther than the
        /// attack range, its buffer and both collision radii (seen 12-13). A missile launched is not the attacker's any more: it lands whatever happens to
        /// the attacker, a dead one's with the attacker as source and killer, a removed one's with none.
        /// </summary>
        private void LandHits(int k)
        {
            // The missiles first: one launched below flies from the next step on.
            for (var i = 0; i < flights.Count; i++)
            {
                var flight = flights[i];
                if (Gone(flight.Target) || HiddenOrLoaded(flight.Target))
                {
                    flights.RemoveAt(i);
                    i--;
                    continue;
                }

                var dx = XOf(flight.Target) - flight.X;
                var dy = YOf(flight.Target) - flight.Y;
                var distance = Maths.Sqrt(dx * dx + dy * dy);
                var step = flight.Speed / 50.0f;
                if (distance > step)
                {
                    flight.X += dx / distance * step;
                    flight.Y += dy / distance * step;
                    continue;
                }

                flights.RemoveAt(i);
                i--;
                var removed = vanishedUnits.Contains(flight.Source) || pendingRemovals.Contains(flight.Source);
                Hurt(removed ? null : flight.Source, flight.Target, flight.Amount, true, SwingAttackType, NormalDamageType, 0);
                if (!removed)
                {
                    AnswerHit(flight.Source, flight.Target);
                }

                RunDamageZero();
            }

            if (swinging > 0)
            {
                var count = madeUnits.Count;
                for (var i = 0; i < count; i++)
                {
                    var made = madeUnits[i];
                    if (!played.TryGetValue(made, out var unitPlay) || !unitPlay.Swinging)
                    {
                        continue;
                    }

                    if (Gone(made) || PausedUnits.Contains(made) || IsStunnedByBuff(made) || HeldCount(made) > 0)
                    {
                        DropSwing(unitPlay, !Gone(made));
                        continue;
                    }

                    if (k < unitPlay.SwingLands)
                    {
                        continue;
                    }

                    var target = unitPlay.SwingTarget!;
                    var amount = unitPlay.SwingAmount;
                    var reach = unitPlay.AttackRange + unitPlay.RangeBuffer + CollisionSizeOf(made) + CollisionSizeOf(target);
                    var dx = XOf(target) - XOf(made);
                    var dy = YOf(target) - YOf(made);
                    var hits = !Gone(target) && !HiddenOrLoaded(target) && !IsInvulnerable(target) && dx * dx + dy * dy <= reach * reach + 1.0f;
                    DropSwing(unitPlay, !hits);
                    if (hits)
                    {
                        Release(made, unitPlay, target, amount);
                        RunDamageZero();
                    }
                }
            }
        }

        /// <summary>How far a worker moves away from the attacker that hit it while idle, and stops (seen 12-14: a peasant hit from 700, 800, 1000 and 1100 away ended 986, 1085, 1285 and 1385 away).</summary>
        private const float WorkerFleeDistance = 285.0f;

        /// <summary>
        /// What an idle played unit does when an attack's hit lands on it (seen 12-14, a Glaive Thrower and a Mortar Team hitting idle
        /// units from 700 to 1100 away, outside their acquisition range): nothing before the hit; at the hit a footman, a knight and a
        /// tauren turned, walked straight to the attacker at their own speed and attacked it, with no leash seen to 1100, and a peasant
        /// fled, moving directly away 285 and stopping, never attacking back. The play does the same, silently as an acquire does: a
        /// worker (the classification the object data gives a peasant or a peon) moves 285 directly away, any other unit that can walk
        /// and attack takes the attacker as its target, as an acquired attack, or runs 292 straight away from an attacker it may not
        /// attack (see MayAttack; seen 12-15). Only a unit with no order answers, so a unit already fighting, walking or casting goes
        /// on, and one on hold position stands (seen 12-15); a structure never answers. A hit by code (byCode, from DealDamage) runs from an
        /// attacker the unit does not fight back against, one it may not attack or one with Locust or a helper unit (seen 12-15: 290 for each hit,
        /// a hit during the run changing nothing, a farm and a lowered life standing), and takes one it may attack as its target as a swing's hit does (seen 12-16).
        /// </summary>
        private void AnswerHit(unit attacker, unit victim, bool byCode = false)
        {
            if (!played.TryGetValue(victim, out var unitPlay) || structures.Contains(victim) || Gone(victim) || Gone(attacker) || HiddenOrLoaded(victim) || HiddenOrLoaded(attacker))
            {
                return;
            }

            if (unitPlay.AnswerEnds > 0 && unitPlay.Acquired && unitPlay.Target == attacker && RawOrderOf(victim) == 851983)
            {
                // A later hit by the attacker being chased does not restart the window, it pushes the end to at least 5.0 s after it (seen 12-15). A hit by another attacker, or during the walk home, changes nothing.
                unitPlay.AnswerEnds = Math.Max(unitPlay.AnswerEnds, playStep + LaterHitSteps);
                return;
            }

            if (RawOrderOf(victim) != 0 || unitPlay.Holding || unitPlay.Swinging || unitPlay.CastStage != 0 || !IsEnemyOf(PlayerAt(UnitSlot(victim)), PlayerAt(UnitSlot(attacker))))
            {
                return;
            }

            if (byCode && PausedUnits.Contains(victim))
            {
                // A paused unit stays as it is and takes no order from a hit by code (seen 12-15: idle, not moved).
                return;
            }

            if (byCode && !(kinds.TryGetValue(victim, out var heldKinds) && heldKinds.Contains(UnitKind.Worker)))
            {
                if (unitPlay.Damage + unitPlay.DamageDice > 0 && SpeedOf(victim) > 0.0f)
                {
                    if (!MayAttack(victim, attacker) || AbilityLevel(attacker, LocustAbility) > 0 || IsHelperUnit(attacker))
                    {
                        RunAway(victim, attacker, unitPlay);
                        return;
                    }

                    // A footman hit by code from 700 away by an enemy whose attacks were off walked straight to it at once, as after a swing (seen 12-16).
                }
                else
                {
                    return;
                }
            }

            if (kinds.TryGetValue(victim, out var held) && held.Contains(UnitKind.Worker))
            {
                var dx = XOf(victim) - XOf(attacker);
                var dy = YOf(victim) - YOf(attacker);
                var distance = Maths.Sqrt(dx * dx + dy * dy);
                var awayX = distance > 0.0f ? dx / distance : 1.0f;
                var awayY = distance > 0.0f ? dy / distance : 0.0f;
                currentOrders[victim] = 851986;
                unitPlay.Target = null;
                unitPlay.TargetIsEnemy = false;
                unitPlay.Acquired = false;
                unitPlay.HasPoint = true;
                unitPlay.PointX = XOf(victim) + awayX * WorkerFleeDistance;
                unitPlay.PointY = YOf(victim) + awayY * WorkerFleeDistance;
                unitPlay.Walking = false;
                return;
            }

            if (unitPlay.Damage + unitPlay.DamageDice <= 0 || !(SpeedOf(victim) > 0.0f))
            {
                return;
            }

            if (!MayAttack(victim, attacker))
            {
                // An attacker it may not attack is not taken as a target: the unit runs straight away from it and stops, once for each hit (seen 12-15), its order reading attack.
                RunAway(victim, attacker, unitPlay);
                return;
            }

            currentOrders[victim] = 851983;
            unitPlay.Target = attacker;
            unitPlay.TargetIsEnemy = true;
            unitPlay.Acquired = true;
            unitPlay.HasPoint = false;
            unitPlay.Walking = false;
            var hitX = XOf(attacker) - XOf(victim);
            var hitY = YOf(attacker) - YOf(victim);
            var speed = SpeedOf(victim);
            // The chase lasts by the victim's move speed (seen 12-15, a footman with its speed set, hit once from 1100: 150, 11.0 s; 180 to 300, 9.0 s; 350 to 500, 7.0 s); the edges between 150 and 180 and between 300 and 350 are not measured. The unit then walks back to where it stood.
            var steps = speed < 180.0f ? 550 : (speed < 350.0f ? 450 : 350);
            unitPlay.AnswerEnds = hitX * hitX + hitY * hitY <= NoLimitDistance * NoLimitDistance ? 0 : playStep + steps;
            unitPlay.HomeX = XOf(victim);
            unitPlay.HomeY = YOf(victim);
        }

        /// <summary>Has an idle played unit run HitRunDistance straight away from the unit that hit it and stop there, its order reading attack during the run.</summary>
        private void RunAway(unit victim, unit attacker, PlayedUnit unitPlay)
        {
            var awayDx = XOf(victim) - XOf(attacker);
            var awayDy = YOf(victim) - YOf(attacker);
            var away = Maths.Sqrt(awayDx * awayDx + awayDy * awayDy);
            currentOrders[victim] = 851983;
            unitPlay.Target = null;
            unitPlay.TargetIsEnemy = false;
            unitPlay.Acquired = false;
            unitPlay.HasPoint = true;
            unitPlay.Runs = true;
            unitPlay.PointX = XOf(victim) + (away > 0.0f ? awayDx / away : 1.0f) * HitRunDistance;
            unitPlay.PointY = YOf(victim) + (away > 0.0f ? awayDy / away : 0.0f) * HitRunDistance;
            unitPlay.Walking = false;
        }

        /// <summary>Steps a later hit by the chased attacker holds the chase for: its end is at least 5.0 s after it (seen 12-15).</summary>
        private const int LaterHitSteps = 250;

        /// <summary>An attacker this near at the first hit, centre to centre, is chased with no limit (seen 12-15: none at 500, 650 and 700, the window held at 800; the edge between is not measured, 750 is its middle).</summary>
        private const float NoLimitDistance = 750.0f;

        /// <summary>How far a unit that may not attack its attacker runs from it when hit while idle (seen 12-15: about 292, one run for each hit).</summary>
        private const float HitRunDistance = 292.0f;

        /// <summary>A swing's hit: a hit with no missile, or one whose way (the distance less the launch Y) is short, lands now; else the missile leaves, from the launch Y in front of the attacker, and turns after its target all the way (seen 11-19).</summary>
        private void Release(unit made, PlayedUnit unitPlay, unit target, float amount)
        {
            var dx = XOf(target) - XOf(made);
            var dy = YOf(target) - YOf(made);
            var distance = Maths.Sqrt(dx * dx + dy * dy);
            if (!(unitPlay.MissileSpeed > 0.0f) || distance - unitPlay.LaunchY <= LandsAtLaunch)
            {
                Hurt(made, target, amount, true, SwingAttackType, NormalDamageType, 0);
                AnswerHit(made, target);
                return;
            }

            var flight = new Flight();
            flight.Source = made;
            flight.Target = target;
            flight.Amount = amount;
            flight.Speed = unitPlay.MissileSpeed;
            flight.X = XOf(made) + dx / distance * unitPlay.LaunchY;
            flight.Y = YOf(made) + dy / distance * unitPlay.LaunchY;
            flights.Add(flight);
        }

        /// <summary>How far the middle of a unit's white damage has moved from the number it was made with; 0 when it has not.</summary>
        private float AverageDamageNow(unit unit, PlayedUnit unitPlay)
        {
            if (!averageDamages.TryGetValue(unit, out var average))
            {
                return 0.0f;
            }

            return average - (unitPlay.Damage + unitPlay.DamageDice * (unitPlay.DamageSides + 1) / 2.0f);
        }

        /// <summary>The bonus field of a Moonwell bonus ability the unit has now; 0 without the ability.</summary>
        private float BonusNow(unit unit, int abilityId)
        {
            return AbilityLevel(unit, abilityId) > 0 ? BonusOf(unit, abilityId) : 0.0f;
        }

        /// <summary>Sets how far a played unit's attack reaches from now on, centre to centre; a unit not played is left as it is. Called by the stats that change a unit's attack range.</summary>
        internal void SetAttackRange(unit unit, float range)
        {
            attackRanges[unit] = range;
            if (played.TryGetValue(unit, out var unitPlay))
            {
                unitPlay.AttackRange = range;
            }
        }

        /// <summary>A unit's armor as ArmorOf reads it, its own and its abilities' Idef bonus fields, with no call counted.</summary>
        private float ArmorAt(unit unit)
        {
            var armor = armors.TryGetValue(unit, out var own) ? own : 0.0f;
            foreach (var id in armorBonuses)
            {
                if (AbilityLevel(unit, id) > 0)
                {
                    armor += BonusOf(unit, id);
                }
            }

            return armor;
        }

        /// <summary>Whether an ordered unit takes a target as one to attack: an enemy of its owner, or a unit of Neutral Passive, which the game lets a right click attack though that player is no enemy.</summary>
        private bool IsAttackable(unit ordered, unit target)
        {
            return UnitSlot(target) == NeutralPassive || IsEnemyOf(PlayerAt(UnitSlot(ordered)), PlayerAt(UnitSlot(target)));
        }

        /// <summary>The best living enemy of the unit within a range (the best tier, TierOf, then the nearest, for an acquiring unit and a held unit's swing alike), centre to centre (the range gets both collision sizes added; an acquiring unit also needs the enemy visible to its owner, a hold position's swing does not), among the units the play plays, never Neutral Passive's (no enemy of anyone), Moonwell's dummies and helper units, or a hidden, loaded or invulnerable unit; of two as near, the one made first.</summary>
        private unit? Nearest(unit made, float range, float margin, bool acquiring, bool idle = false)
        {
            var x = XOf(made);
            var y = YOf(made);
            var owner = PlayerAt(UnitSlot(made));
            unit? nearest = null;
            var nearestSquared = 0.0f;
            var nearestTier = 0;
            var size = CollisionSizeOf(made);
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var other = madeUnits[i];
                if (other == made || !played.ContainsKey(other) || Gone(other) || IsHelperUnit(other) || HiddenOrLoaded(other) || IsInvulnerable(other))
                {
                    continue;
                }

                var slot = UnitSlot(other);
                if (!IsEnemyOf(owner, PlayerAt(slot)))
                {
                    continue;
                }

                // An idle unit of a player never acquires a hostile creep, awake or asleep (seen 12-15); one that walks to a point, or holds, does.
                if (idle && slot == NeutralAggressive && UnitSlot(made) < NeutralAggressive)
                {
                    continue;
                }

                // Only what an enabled weapon may attack is a target: a candidate that is not is skipped, and does not block a farther one (seen 12-15).
                if (!MayAttack(made, other))
                {
                    continue;
                }

                // An acquirer sees an enemy whose edge is within the range: the centres' distance is at most the range and both sizes (seen 12-14), and the enemy must be visible to the acquirer's owner (at night, seen 12-14). A held unit's swing starts by the same sum (seen 12-14).
                var reach = range + size + CollisionSizeOf(other);
                if (acquiring && !Dummies.Sees(owner, other))
                {
                    continue;
                }

                var dx = XOf(other) - x;
                var dy = YOf(other) - y;
                var squared = dx * dx + dy * dy;
                if (squared > reach * reach + margin)
                {
                    continue;
                }

                // An acquirer takes the best tier in range and the nearest within it, and a held unit's swing picks the same way (seen 12-15).
                var tier = TierOf(made, other);
                if (nearest == null || tier < nearestTier || (tier == nearestTier && squared < nearestSquared))
                {
                    nearest = other;
                    nearestSquared = squared;
                    nearestTier = tier;
                }
            }

            return nearest;
        }

        /// <summary>
        /// How an acquirer ranks a candidate, 0 the best (seen 12-15: a candidate of a better tier in range is taken over a nearer one of
        /// a worse tier, the object data's priority plays no part). Armed is an enabled weapon and a damage; can move is a speed. 0: can
        /// move, armed with a weapon that may hit the acquirer, no worker. 1: a worker, or armed with no weapon that may hit the acquirer.
        /// 2: armed, cannot move. 3: unarmed, can move. 4: unarmed, cannot move. 5 and 6: targeted as a ward, armed before unarmed. The
        /// simulation lumps what the game splits (see the guide); a unit with numbers a test made is armed by its damage and its first weapon.
        /// </summary>
        private int TierOf(unit acquirer, unit candidate)
        {
            var armed = played.TryGetValue(candidate, out var candidatePlay) && candidatePlay.Damage + candidatePlay.DamageDice > 0 && weapons.TryGetValue(candidate, out var held) && (held.Enabled[0] || held.Enabled[1]);
            if ((TargetKindsOf(candidate) & TargetLists.Ward) != 0)
            {
                return armed ? 5 : 6;
            }

            if (!armed)
            {
                return SpeedOf(candidate) > 0.0f ? 3 : 4;
            }

            if ((kinds.TryGetValue(candidate, out var kindsHeld) && kindsHeld.Contains(UnitKind.Worker)) || !MayAttack(candidate, acquirer))
            {
                return 1;
            }

            return SpeedOf(candidate) > 0.0f ? 0 : 2;
        }

        /// <summary>Whether a unit is hidden or loaded into a transport: it acquires nothing and is acquired or hit by nothing, and an attack order on it walks up and ends with no swing (seen 12-12).</summary>
        private bool HiddenOrLoaded(unit unit)
        {
            return HiddenUnits.Contains(unit) || LoadedIn.ContainsKey(unit);
        }

        /// <summary>A missile in the air: who loosed it, whom it follows, the damage it deals on landing and where it is.</summary>
        private sealed class Flight
        {
            public unit Source = null!;
            public unit Target = null!;
            public float Amount;
            public float Speed;
            public float X;
            public float Y;
        }

        /// <summary>Whether a unit acquires enemies: it has an acquisition range and a damage.</summary>
        private static bool CanAcquire(PlayedUnit unitPlay)
        {
            return unitPlay.AcquisitionRange > 0.0f && unitPlay.Damage + unitPlay.DamageDice > 0;
        }

        /// <summary>Whether a unit is dead, removed or vanished: a removed unit is pending in its frame and vanished from the next.</summary>
        private bool Gone(unit unit)
        {
            return dead.Contains(unit) || vanishedUnits.Contains(unit) || pendingRemovals.Contains(unit);
        }

        /// <summary>Whether a unit is Moonwell's casting dummy or a package's helper unit, by the type the fake keeps.</summary>
        private bool IsHelperUnit(unit unit)
        {
            return unitTypes.TryGetValue(unit, out var typeId) && typeId != 0 && ObjectTypes.IsHelper(typeId);
        }

        /// <summary>The slot of the player owning a unit, read with no call counted; 0 for one the world did not make.</summary>
        private int UnitSlot(unit unit)
        {
            return unitSlots.TryGetValue(unit, out var slot) ? slot : 0;
        }

        /// <summary>The x of a unit, read with no call counted.</summary>
        private float XOf(unit unit)
        {
            return unitXs.TryGetValue(unit, out var x) ? x : 0.0f;
        }

        /// <summary>The y of a unit, read with no call counted.</summary>
        private float YOf(unit unit)
        {
            return unitYs.TryGetValue(unit, out var y) ? y : 0.0f;
        }

        /// <summary>The speed a unit walks at now: its move speed, and none with a prop window of 0, which keeps it where it stands though its order stays (seen 12-16).</summary>
        private float WalkSpeedOf(unit unit)
        {
            return propWindows.TryGetValue(unit, out var angle) && angle <= 0.0f ? 0.0f : SpeedOf(unit);
        }

        /// <summary>The move speed of a unit now, read with no call counted.</summary>
        private float SpeedOf(unit unit)
        {
            return moveSpeeds.TryGetValue(unit, out var speed) ? speed : 0.0f;
        }
    }

    /// <summary>What the play keeps of one unit: its numbers, its counts, its order's point or target, and its walk.</summary>
    internal sealed class PlayedUnit
    {
        /// <summary>How far its attack reaches now, centre to centre; starts as its type's.</summary>
        public float AttackRange;

        /// <summary>The seconds between its swings with no attack speed bonus.</summary>
        public float AttackCooldown;

        /// <summary>The damage of a swing before the dice.</summary>
        public int Damage;

        /// <summary>How many dice a swing adds.</summary>
        public int DamageDice;

        /// <summary>The sides of each die.</summary>
        public int DamageSides;

        /// <summary>How far it looks for an enemy when idle.</summary>
        public float AcquisitionRange;

        /// <summary>The orders it was given.</summary>
        public int Orders;

        /// <summary>The steps it stood by its orders' holds.</summary>
        public int Stood;

        /// <summary>The first step it acts at after its last order.</summary>
        public int ReadyStep;

        /// <summary>The first step it may swing at again.</summary>
        public int NextSwing;

        /// <summary>The seconds from a swing's start to its hit, or to the missile's launch; 0 lands the hit in the swing's own step.</summary>
        public float DamagePoint;

        /// <summary>The speed of its attack's missile; 0 for a hit with no flight.</summary>
        public float MissileSpeed;

        /// <summary>How far in front of it the missile starts.</summary>
        public float LaunchY;

        /// <summary>How far past its range a target may stand at the damage point and still be hit.</summary>
        public float RangeBuffer;

        /// <summary>Whether a swing is under way: started, its damage point not reached.</summary>
        public bool Swinging;

        /// <summary>The unit the swing under way aims at.</summary>
        public unit? SwingTarget;

        /// <summary>The damage the swing under way deals, drawn at its start.</summary>
        public float SwingAmount;

        /// <summary>The step the swing under way reaches its damage point at.</summary>
        public int SwingLands;

        /// <summary>The step the unit could swing at before the swing under way, which a dropped swing gives back.</summary>
        public int SwingRefund;

        /// <summary>The unit its order or its acquiring aims at; null for none.</summary>
        public unit? Target;

        /// <summary>Whether Target was an enemy when ordered, or acquired.</summary>
        public bool TargetIsEnemy;

        /// <summary>Whether the unit is on a run from an attacker it may not attack: an attack order with a point it walks to, whatever it meets.</summary>
        public bool Runs;

        /// <summary>The step the chase that answers a hit ends at; 0 when the unit is on no such chase.</summary>
        public int AnswerEnds;

        /// <summary>The x the unit stood at when the hit came, which it walks back to.</summary>
        public float HomeX;

        /// <summary>The y the unit stood at when the hit came.</summary>
        public float HomeY;

        /// <summary>Whether the unit took its attack on Target on its own, with no order; it ends when Target is no longer an enemy, which an ordered attack's does not.</summary>
        public bool Acquired;

        /// <summary>Whether its order has a point: the place ordered, or where the target stood.</summary>
        public bool HasPoint;

        /// <summary>The x of its order's point.</summary>
        public float PointX;

        /// <summary>The y of its order's point.</summary>
        public float PointY;

        /// <summary>Whether a walk is under way.</summary>
        public bool Walking;

        /// <summary>Whether its last order was hold position, which reads 0 as idle does.</summary>
        public bool Holding;

        /// <summary>The ability its last order casts, which goes off at its first ready step; 0 for none.</summary>
        public int Cast;

        /// <summary>The ability whose cast the unit is in, from its channel event to its finish; 0 for none.</summary>
        public int CastAbility;

        /// <summary>Whether the cast is a channel of a Channel ability with Disable Other Abilities on, after its effect: a stop does nothing and a move is refused until it ends.</summary>
        public bool ChannelHeld;

        /// <summary>Whether the cast is a channel of a Channel ability with Disable Other Abilities off, after its effect: a stun ends it.</summary>
        public bool ChannelFree;

        /// <summary>Where the cast stands: 0 not casting, 1 before the effect (the cast point), 2 after it (the backswing or casting time).</summary>
        public int CastStage;

        /// <summary>The step the cast's stage ends at.</summary>
        public int CastStep;

        /// <summary>The item the unit's order uses on a target or at a place; null for none.</summary>
        public item? UseItem;

        /// <summary>The slot of that item.</summary>
        public int UseSlot;

        /// <summary>The ability the use casts, 0 for none known.</summary>
        public int UseAbility;

        /// <summary>The cast range of that ability.</summary>
        public float UseRange;

        /// <summary>The first step the use may cast at.</summary>
        public int UseStep;

        /// <summary>The x the walk started from.</summary>
        public float FromX;

        /// <summary>The y the walk started from.</summary>
        public float FromY;

        /// <summary>The move speed the walk was planned at.</summary>
        public float PlanSpeed;

        /// <summary>The walk's steps in all.</summary>
        public int Total;

        /// <summary>The walk's steps done.</summary>
        public int Done;

        /// <summary>The x the play last put the unit at.</summary>
        public float LastX;

        /// <summary>The y the play last put the unit at.</summary>
        public float LastY;

        /// <summary>Whether the play saw the unit dead, so that it comes back idle if it lives again.</summary>
        public bool SeenDead;

        /// <summary>Whether the play saw the unit stunned, so that its first swing after the stun waits 0.1 s.</summary>
        public bool Stunned;
    }
}
