using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's unit and ability numbers of 0.31.0: bounty, defense type set, cooldown reset, level count and disabled abilities.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The bounty of each unit: gold base, dice and sides, then lumber base, dice and sides.</summary>
        private readonly Dictionary<unit, int[]> bounties = new Dictionary<unit, int[]>();

        /// <summary>The abilities disabled on each unit, with whether the button is hidden too.</summary>
        private readonly Dictionary<unit, Dictionary<int, bool>> disabledAbilities = new Dictionary<unit, Dictionary<int, bool>>();

        /// <summary>The unit's bounty as its object data holds it: the gold, then the lumber, each as base, dice and sides.</summary>
        public void SetBounty(unit unit, int goldBase, int goldDice, int goldSides, int lumberBase = 0, int lumberDice = 0, int lumberSides = 0)
        {
            bounties[unit] = new[] { goldBase, goldDice, goldSides, lumberBase, lumberDice, lumberSides };
        }

        /// <summary>One number of a unit's bounty; 0 for a unit given none.</summary>
        public int BountyOf(unit unit, bool lumber, int part)
        {
            return bounties.TryGetValue(unit, out var numbers) ? numbers[(lumber ? 3 : 0) + part] : 0;
        }

        /// <summary>Sets a unit's defense type by the game's number.</summary>
        public void SetDefenseTypeOf(unit unit, int code)
        {
            NoteGone(unit);
            defenseTypes[unit] = code;
        }

        /// <summary>Ends the cooldown of every ability of the unit.</summary>
        public void ResetCooldowns(unit unit)
        {
            NoteGone(unit);
            cooldownEnds.Remove(unit);
        }

        /// <summary>The levels of an ability the unit has: the count set for it, else its level now; 0 when the unit lacks it.</summary>
        public int AbilityLevelCount(unit unit, int abilityId)
        {
            var level = AbilityLevel(unit, abilityId);
            if (level <= 0)
            {
                return 0;
            }

            return LevelCountOf(abilityId, out var count) ? count : level;
        }

        /// <summary>Disables an ability of a unit, or enables it again.</summary>
        public void DisableAbility(unit unit, int abilityId, bool disable, bool hideButton)
        {
            NoteGone(unit);
            if (!disabledAbilities.TryGetValue(unit, out var disabled))
            {
                disabled = new Dictionary<int, bool>();
                disabledAbilities[unit] = disabled;
            }

            if (disable)
            {
                disabled[abilityId] = hideButton;
            }
            else
            {
                disabled.Remove(abilityId);
            }
        }

        /// <summary>Whether an ability was disabled on the unit and not enabled since.</summary>
        public bool IsAbilityDisabled(unit unit, int abilityId)
        {
            return disabledAbilities.TryGetValue(unit, out var disabled) && disabled.ContainsKey(abilityId);
        }

        /// <summary>The facing of each unit, 0 until set.</summary>
        private readonly Dictionary<unit, float> facings = new Dictionary<unit, float>();

        /// <summary>The name of each unit, "" until set.</summary>
        private readonly Dictionary<unit, string> unitNames = new Dictionary<unit, string>();

        /// <summary>The proper name of each hero, "" until set.</summary>
        private readonly Dictionary<unit, string> properNames = new Dictionary<unit, string>();

        /// <summary>A declared value of a type; null when none was set.</summary>
        public object? TypeValue(int typeId, string field)
        {
            if (typeValues.TryGetValue(typeId, out var values) && values.TryGetValue(field, out var value))
            {
                return value;
            }

            return null;
        }

        /// <summary>The units SpawnUnit made, which UnitsInWorld lists beside PlacedUnits.</summary>
        private readonly HashSet<unit> spawnedUnits = new HashSet<unit>();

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
            spawnedUnits.Add(created);
            unitXs[created] = x;
            unitYs[created] = y;
            facings[created] = facing;
            Seed(created, typeId);
            CountFood(created);
            TellMade(created);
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

        /// <summary>Records a unit removed by the runtime. It reads as it was in this frame, as the game's does after RemoveUnit, and its type id and every number read 0 and its owner null from the next Advance, after the drop events (seen 10-21: 0 by 0.05 s later; seen 10-26: the drops fire after the call while it still reads). The unit's items leave its slots inside the call, at its place; their drop events come after the call, at the next Advance, and the items are removed with the unit (seen 10-21 for a hero).</summary>
        public void DeleteUnit(unit unit)
        {
            RemovedUnits.Add(unit);
            ReleaseFood(unit);
            BuilderGone(unit);
            BuildingGone(unit);
            EndWork(unit, false);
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

        /// <summary>Gives a unit the summoned type.</summary>
        public void MakeSummoned(unit unit)
        {
            Summoned.Add(unit);
        }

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
            MoveFood(unit, previous == null ? -1 : SlotOf(previous), SlotOf(player));
            UnitCalls.Add("owner " + SlotOf(player) + " " + changeColor);
            if (Listening.Contains(GameEvent.OwnerChange))
            {
                Inbound.OwnerChanged(unit, previous);
            }
        }

        /// <summary>Makes MoveUnit throw, so a case can see the runtime meet a failure part way through a call.</summary>
        public bool ThrowAtMove;

        /// <summary>Puts a unit at the place, and records a "move"; a unit with an order gets a stop event and is left idle, as SetUnitPosition does (seen 11-03).</summary>
        public void MoveUnit(unit unit, float x, float y)
        {
            NoteGone(unit);
            if (ThrowAtMove)
            {
                throw new System.InvalidOperationException("the fake's MoveUnit was set to fail");
            }

            UnitCalls.Add("move");
            unitXs[unit] = x;
            unitYs[unit] = y;
            if (RawOrderOf(unit) != 0)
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

        /// <summary>Holds a unit or lets one hold go, as BlzPauseUnitEx counts them (seen 12-16): the count never goes below 0, and the pause is not touched.</summary>
        public void HoldUnit(unit unit, bool held)
        {
            NoteGone(unit);
            var count = HeldCount(unit);
            count = held ? count + 1 : (count > 0 ? count - 1 : 0);
            if (count == 0)
            {
                heldUnits.Remove(unit);
            }
            else
            {
                heldUnits[unit] = count;
            }
        }

        /// <summary>How many holds a unit has now.</summary>
        public int HeldCount(unit unit)
        {
            return heldUnits.TryGetValue(unit, out var count) ? count : 0;
        }

        /// <summary>The prop window of a unit in radians: what it was set to, else 1.0472 (60 degrees), which a footman and a hero read (seen 12-16).</summary>
        public float PropWindowOf(unit unit)
        {
            NoteGone(unit);
            return propWindows.TryGetValue(unit, out var angle) ? angle : 1.0471976f;
        }

        /// <summary>Sets the prop window of a unit in radians; a unit with 0 does not walk, though its orders stay as they are (seen 12-16).</summary>
        public void SetPropWindow(unit unit, float radians)
        {
            NoteGone(unit);
            propWindows[unit] = radians;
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

        /// <summary>Hides a unit (into HiddenUnits) or shows it.</summary>
        public void SetUnitShown(unit unit, bool shown)
        {
            HiddenUnits.Remove(unit);
            if (!shown)
            {
                HiddenUnits.Add(unit);
            }
        }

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

        /// <summary>The seconds from a selection by code to its events: the game raised them 0.1 to 0.2 s later, none inside the call or in a 0 s timer (game facts, 11-06).</summary>
        private const float SelectionDelay = 0.1f;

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

        /// <summary>Sets the fly height of a unit.</summary>
        public void SetFlyHeight(unit unit, float height, float rate = 0.0f)
        {
            NoteGone(unit);
            flyHeights[unit] = height;
            LastFlyRate = rate;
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

        /// <summary>The units that can fall asleep at night; none until set.</summary>
        private readonly HashSet<unit> sleepers = new HashSet<unit>();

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

        private readonly Dictionary<unit, int> cargoCapacities = new Dictionary<unit, int>();

        /// <summary>Whether a unit is in a transport.</summary>
        public bool IsLoaded(unit unit)
        {
            return LoadedIn.ContainsKey(unit);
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
    }
}
