using System.Collections.Generic;

namespace Moonwell.Engine
{
    internal sealed partial class NativeWorld
    {
        /// <summary>Creates a unit of a type for an owner at a place and facing.</summary>
        public unit SpawnUnit(player owner, int typeId, float x, float y, float facing)
        {
            return Natives.CreateUnit(owner, typeId, x, y, facing);
        }

        /// <summary>The type id of a unit; 0 once the game has removed it.</summary>
        public int UnitTypeId(unit unit)
        {
            return Natives.GetUnitTypeId(unit);
        }

        /// <summary>Removes a unit from the world.</summary>
        public void DeleteUnit(unit unit)
        {
            Natives.RemoveUnit(unit);
        }

        /// <summary>The player that owns a unit.</summary>
        public player OwnerOf(unit unit)
        {
            return Natives.GetOwningPlayer(unit);
        }

        /// <summary>Sets the owner of a unit and optionally its colour: SetUnitOwner.</summary>
        public void SetOwner(unit unit, player player, bool changeColor = true)
        {
            Natives.SetUnitOwner(unit, player, changeColor);
        }

        /// <summary>ShowUnit.</summary>
        public void SetUnitShown(unit unit, bool shown)
        {
            Natives.ShowUnit(unit, shown);
        }

        /// <summary>Stops the unit, takes its buffs off, gives it to the keeper and hides it.</summary>
        public void PutAway(unit unit, player keeper)
        {
            Natives.IssueImmediateOrder(unit, "stop");
            Natives.UnitRemoveBuffs(unit, true, true);
            Natives.SetUnitOwner(unit, keeper, false);
            Natives.ShowUnit(unit, false);
        }

        /// <summary>UnitRemoveBuffs.</summary>
        public void RemoveBuffs(unit unit, bool positive, bool negative)
        {
            Natives.UnitRemoveBuffs(unit, positive, negative);
        }

        /// <summary>UnitRemoveBuffsEx.</summary>
        public void RemoveGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel)
        {
            Natives.UnitRemoveBuffsEx(unit, positive, negative, magic, physical, timedLife, aura, autoDispel);
        }

        /// <summary>UnitCountBuffsEx.</summary>
        public int CountGameBuffs(unit unit, bool positive, bool negative, bool magic, bool physical, bool timedLife, bool aura, bool autoDispel)
        {
            return Natives.UnitCountBuffsEx(unit, positive, negative, magic, physical, timedLife, aura, autoDispel);
        }

        /// <summary>Gives a unit the summoned type, so dispels hurt it as the game's summons (seen 11-08).</summary>
        public void MakeSummoned(unit unit)
        {
            Natives.UnitAddType(unit, Natives.UNIT_TYPE_SUMMONED);
        }

        /// <summary>Gives a unit the game's timed life with a buff id (UnitApplyTimedLife), which kills it with no killer when it runs out (seen 11-08).</summary>
        public void ApplyTimedLife(unit unit, float seconds, int buffId)
        {
            Natives.UnitApplyTimedLife(unit, buffId, seconds);
        }

        /// <summary>The x of a unit, from the game.</summary>
        public float UnitX(unit unit)
        {
            return Natives.GetUnitX(unit);
        }

        /// <summary>The y of a unit, from the game.</summary>
        public float UnitY(unit unit)
        {
            return Natives.GetUnitY(unit);
        }

        /// <summary>Moves a unit through the game's pathing: SetUnitPosition.</summary>
        public void MoveUnit(unit unit, float x, float y)
        {
            Natives.SetUnitPosition(unit, x, y);
        }

        /// <summary>Puts a unit at a place with no pathing: SetUnitX and SetUnitY.</summary>
        public void PlaceUnit(unit unit, float x, float y)
        {
            Natives.SetUnitX(unit, x);
            Natives.SetUnitY(unit, y);
        }

        /// <summary>The facing of a unit, from the game.</summary>
        public float FacingOf(unit unit)
        {
            return Natives.GetUnitFacing(unit);
        }

        /// <summary>Orders a unit to turn at its turn rate: SetUnitFacing.</summary>
        public void TurnUnit(unit unit, float degrees)
        {
            Natives.SetUnitFacing(unit, degrees);
        }

        /// <summary>Sets the facing of a unit at once: BlzSetUnitFacingEx.</summary>
        public void FaceUnitNow(unit unit, float degrees)
        {
            Natives.BlzSetUnitFacingEx(unit, degrees);
        }

        /// <summary>The level of a unit, from the game.</summary>
        public int LevelOf(unit unit)
        {
            return Natives.GetUnitLevel(unit);
        }

        /// <summary>The name of a unit, from the game: GetUnitName.</summary>
        public string UnitNameOf(unit unit)
        {
            return Natives.GetUnitName(unit);
        }

        /// <summary>Sets the name of one unit: BlzSetUnitName.</summary>
        public void RenameUnit(unit unit, string name)
        {
            Natives.BlzSetUnitName(unit, name);
        }

        /// <summary>The name of an object type, from the game: GetObjectName.</summary>
        public string ObjectNameOf(int objectId)
        {
            return Natives.GetObjectName(objectId);
        }

        /// <summary>The icon of a unit type, from the game: BlzGetAbilityIcon, which takes a unit type too.</summary>
        public string IconOf(int typeId)
        {
            return Natives.BlzGetAbilityIcon(typeId);
        }

        /// <summary>A hero's proper name, from the game: GetHeroProperName.</summary>
        public string ProperNameOf(unit hero)
        {
            return Natives.GetHeroProperName(hero);
        }

        /// <summary>Sets a hero's proper name: BlzSetHeroProperName.</summary>
        public void SetProperName(unit hero, string name)
        {
            Natives.BlzSetHeroProperName(hero, name);
        }

        /// <summary>The value a type declares for a field, from the table the build appends to the script.</summary>
        public object? TypeValue(int typeId, string field)
        {
            return TypeValueOf(typeId, field);
        }

        // MoonwellTypeValues = { [typeId] = { [fieldId] = value } }, written by the build only for a map that reads Default;
        // nil when there is no table or no entry.
        /// @CSharpLua.Template = "(MoonwellTypeValues and MoonwellTypeValues[{0}] and MoonwellTypeValues[{0}][{1}])"
        private static object? TypeValueOf(int typeId, string field)
        {
            return null;
        }

        /// <summary>Whether the game counts a unit as alive.</summary>
        public bool IsAlive(unit unit)
        {
            return Natives.UnitAlive(unit);
        }

        /// <summary>Kills a unit in the game: KillUnit.</summary>
        public void SlayUnit(unit unit)
        {
            Natives.KillUnit(unit);
        }

        /// <summary>Whether a unit is paused, from the game.</summary>
        public bool IsPausedUnit(unit unit)
        {
            return Natives.IsUnitPaused(unit);
        }

        /// <summary>Pauses or unpauses a unit in the game.</summary>
        public void SetPaused(unit unit, bool paused)
        {
            Natives.PauseUnit(unit, paused);
        }

        /// <summary>Holds a unit or lets one hold go: BlzPauseUnitEx.</summary>
        public void HoldUnit(unit unit, bool held)
        {
            Natives.BlzPauseUnitEx(unit, held);
        }

        /// <summary>The angle in radians a unit must face within to walk: GetUnitPropWindow.</summary>
        public float PropWindowOf(unit unit)
        {
            return Natives.GetUnitPropWindow(unit);
        }

        /// <summary>Sets the angle in radians a unit must face within to walk: SetUnitPropWindow.</summary>
        public void SetPropWindow(unit unit, float radians)
        {
            Natives.SetUnitPropWindow(unit, radians);
        }

        /// <summary>Whether a unit is hidden: IsUnitHidden.</summary>
        public bool IsHidden(unit unit)
        {
            return Natives.IsUnitHidden(unit);
        }

        /// <summary>Selects or deselects a unit on the player's machine only, unit by unit, as the game takes it in a local block (game facts, Desyncs).</summary>
        public void SelectFor(player player, unit unit, bool selected)
        {
            if (Natives.GetLocalPlayer() == player)
            {
                Natives.SelectUnit(unit, selected);
            }
        }

        /// <summary>Clears a player's selection on the player's machine only.</summary>
        public void ClearSelectionFor(player player)
        {
            if (Natives.GetLocalPlayer() == player)
            {
                Natives.ClearSelection();
            }
        }

        /// <summary>The fly height of a unit, from the game.</summary>
        public float FlyHeightOf(unit unit)
        {
            return Natives.GetUnitFlyHeight(unit);
        }

        /// <summary>The default fly height of a unit's type: GetUnitDefaultFlyHeight.</summary>
        public float DefaultFlyHeightOf(unit unit)
        {
            return Natives.GetUnitDefaultFlyHeight(unit);
        }

        /// <summary>Sets the fly height of a unit at the given rate (0 is at once): SetUnitFlyHeight.</summary>
        public void SetFlyHeight(unit unit, float height, float rate = 0.0f)
        {
            Natives.SetUnitFlyHeight(unit, height, rate);
        }

        /// <summary>Sets whether a unit bursts apart at its death: SetUnitExploded.</summary>
        public void SetExploded(unit unit, bool exploded)
        {
            Natives.SetUnitExploded(unit, exploded);
        }

        /// <summary>UnitCanSleep.</summary>
        [InStep("UnitCanSleep only reads whether the unit may sleep, though the native layer marks it [ChangesState]")]
        public bool CanSleep(unit unit)
        {
            return Natives.UnitCanSleep(unit);
        }

        /// <summary>UnitAddSleep: false wakes a sleeping unit for good, where UnitWakeUp wakes it for a moment (game facts, 11-14).</summary>
        public void SetSleep(unit unit, bool sleep)
        {
            Natives.UnitAddSleep(unit, sleep);
        }

        /// <summary>IsUnitLoaded.</summary>
        public bool IsLoaded(unit unit) => Natives.IsUnitLoaded(unit);

        /// <summary>The Cargo Capacity of the unit's cargo hold, read at its first level.</summary>
        public int CargoCapacity(unit unit)
        {
            var hold = CargoHold(unit);
            return hold == null ? 0 : Natives.BlzGetAbilityIntegerLevelField(hold, Natives.ABILITY_ILF_CARGO_CAPACITY, 0);
        }

        /// <summary>Sets the Cargo Capacity of the unit's cargo hold at its first level.</summary>
        public void SetCargoCapacity(unit unit, int capacity)
        {
            var hold = CargoHold(unit);
            if (hold != null)
            {
                Natives.BlzSetAbilityIntegerLevelField(hold, Natives.ABILITY_ILF_CARGO_CAPACITY, 0, capacity);
            }
        }

        // shortcut: a map's own cargo hold is found by a capacity above 0, so one set to 0 is found no more; keep the hold per unit if that matters.
        private ability? CargoHold(unit unit)
        {
            for (var i = 0; i < MostAbilities; i++)
            {
                var found = Natives.BlzGetUnitAbilityByIndex(unit, i);
                if (found == null)
                {
                    return null;
                }

                var id = Natives.BlzGetAbilityId(found);
                if (cargoHolds.Contains(id) || Natives.BlzGetAbilityIntegerLevelField(found, Natives.ABILITY_ILF_CARGO_CAPACITY, 0) > 0)
                {
                    return found;
                }
            }

            return null;
        }

        /// <summary>The game's cargo holds: ship, zeppelin, the others with one, the orc burrow, Devour Cargo and the entangled gold mine.</summary>
        private readonly List<int> cargoHolds = new List<int> { ObjectTypes.FourCC("Sch2"), ObjectTypes.FourCC("Sch3"), ObjectTypes.FourCC("Sch4"), ObjectTypes.FourCC("Sch5"), ObjectTypes.FourCC("Abun"), ObjectTypes.FourCC("Advc"), ObjectTypes.FourCC("Aenc") };
    }
}
