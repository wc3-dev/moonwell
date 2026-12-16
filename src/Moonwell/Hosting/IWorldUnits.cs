namespace Moonwell.Hosting
{
    internal partial interface IWorld
    {
        /// <summary>Creates a unit of a type for an owner at a place and facing.</summary>
        unit SpawnUnit(player owner, int typeId, float x, float y, float facing);

        /// <summary>The type id of a unit; 0 once the game has removed it.</summary>
        int UnitTypeId(unit unit);

        /// <summary>Removes a unit from the world.</summary>
        void DeleteUnit(unit unit);

        /// <summary>The player that owns a unit; null a while after the game has removed it.</summary>
        player OwnerOf(unit unit);

        /// <summary>Sets the player that owns a unit, changing the unit's colour when <paramref name="changeColor"/> is true.</summary>
        void SetOwner(unit unit, player player, bool changeColor = true);

        /// <summary>Gives a unit the summoned type.</summary>
        void MakeSummoned(unit unit);

        /// <summary>Gives a unit timed life for so many seconds, more than 0, with the given buff id (such as 'BTLF').</summary>
        void ApplyTimedLife(unit unit, float seconds, int buffId);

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

        /// <summary>Whether a unit is alive.</summary>
        bool IsAlive(unit unit);

        /// <summary>Kills a unit through the game; the game then delivers the unit's death, with no killer, before the call returns.</summary>
        void SlayUnit(unit unit);

        /// <summary>Whether a unit is paused.</summary>
        bool IsPausedUnit(unit unit);

        /// <summary>Pauses or unpauses a unit.</summary>
        void SetPaused(unit unit, bool paused);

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

        /// <summary>Sets the height a unit flies at, at the given rate (0 is at once).</summary>
        void SetFlyHeight(unit unit, float height, float rate = 0.0f);

        /// <summary>Holds a unit, or lets one hold go (BlzPauseUnitEx): a count, so each hold is let go once; the unit stands still as under a stun and the map's pause is not touched.</summary>
        void HoldUnit(unit unit, bool held);

        /// <summary>The angle in radians a unit must face within to walk (GetUnitPropWindow; 1.0472 for a footman, where GetUnitDefaultPropWindow reads 60 degrees); 0 never walks.</summary>
        float PropWindowOf(unit unit);

        /// <summary>Sets the angle in radians a unit must face within to walk (SetUnitPropWindow, which takes what GetUnitPropWindow reads, not the degrees of the default; 60 reads back 3.4513); 0 keeps it from walking, turning, attacking and casting still allowed.</summary>
        void SetPropWindow(unit unit, float radians);

        /// <summary>Sets whether a unit bursts apart at its death (SetUnitExploded); the game has no call to read it.</summary>
        void SetExploded(unit unit, bool exploded);

        /// <summary>Whether a unit can fall asleep at night.</summary>
        bool CanSleep(unit unit);

        /// <summary>Lets a unit fall asleep at night, or wakes it for good.</summary>
        void SetSleep(unit unit, bool sleep);

        /// <summary>Whether a unit is in a transport: IsUnitLoaded.</summary>
        bool IsLoaded(unit unit);

        /// <summary>The Cargo Capacity of the unit's cargo hold, the first of its abilities that has one; 0 for a unit with none.</summary>
        int CargoCapacity(unit unit);

        /// <summary>Sets the Cargo Capacity of the unit's cargo hold, for this unit alone; nothing for a unit with none.</summary>
        void SetCargoCapacity(unit unit, int capacity);
    }
}
