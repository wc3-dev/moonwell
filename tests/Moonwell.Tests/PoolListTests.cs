using System.Reflection;
using Moonwell.Hosting;
using Moonwell.Testing;

namespace Moonwell.Tests;

/// <summary>
/// The reviewed lists of every world member that changes a unit, for the unit pool (J792): each is on one list, and a new
/// member on none of them fails by name. A unit of a [Pooled] class is given out again as a new one, so a member that
/// changes the game's unit must be put back by the pool, or mark the unit so that it is removed when it ends, or leave
/// nothing that lasts.
/// </summary>
public class PoolListTests
{
    /// <summary>Members the pool puts back when a unit is kept, only when code changed them, each with how.</summary>
    private static readonly Dictionary<string, string> PutBack = new()
    {
        ["SetOwner"] = "Take gives the new owner, with the owner's colour (which also puts back a team colour)",
        ["SetUnitTeamColor"] = "the owner change in Take, with the colour change: a unit set blue and then given an owner with the colour change showed the owner's colour (by eye, game-facts line 1689)",
        ["MoveUnit"] = "Take moves the unit",
        ["PlaceUnit"] = "Take moves the unit",
        ["IPhysicsWorld.PlaceUnitX"] = "Take moves the unit",
        ["IPhysicsWorld.PlaceUnitY"] = "Take moves the unit",
        ["FaceUnitNow"] = "Take faces the unit",
        ["TurnUnit"] = "Take faces the unit, and the stop order of PutAway ends the turn",
        ["SetPathing"] = "Take turns pathing on",
        ["SetUnitShown"] = "Take shows the unit",
        ["SetLife"] = "Take sets the life as made",
        ["SetMana"] = "Take sets the mana as made",
        ["SetMaxLife"] = "Take sets the maximum life as made, when it differs",
        ["SetMaxMana"] = "Take sets the maximum mana as made, when it differs",
        ["ScaleUnit"] = "when code set Scale, Take gives the type's scale back through ResetScale",
        ["ResetScale"] = "the pool's own: the scale the game reads for the type on this machine, set in one call (it differs by graphics mode: 1.0 in Classic, 0.8 for a Footman in Reforged, game-facts line 7407)",
        ["AddAbility"] = "an ability code gave is taken off when the unit is kept: UnitRemoveAbility answers true and the level reads 0 (seen 11-02, game-facts line 2815)",
        ["ChangeAbilityLevel"] = "the level an ability of the unit's type had before the first change is set back: SetUnitAbilityLevel answers the level it set (seen 11-02, game-facts line 2819)",
        ["SetInvulnerable"] = "the flag before the first change is set back: true and false read back through BlzIsUnitInvulnerable on a footman (seen 11-08, game-facts line 1633)",
        ["StartAbilityCooldown"] = "a started cooldown is ended: BlzEndUnitAbilityCooldown makes it 0 (seen 11-08, game-facts line 3081)",
        ["SetBaseDamage"] = "the base damage before the first change is set back: BlzSetUnitBaseDamage reads back (seen 11-20, game-facts line 1860)",
        ["AddAttackRange"] = "the attack range before the first change is set back by an add of the difference: +800 then -800 read the first range again (seen 11-20, game-facts line 1846)",
        ["SetAcquireRange"] = "the acquisition range before the first change is set back, when it was above 50 (the game takes 51 and up, seen, game-facts line 2697)",
        ["SetMoveSpeed"] = "the move speed before the first change is set back, when it is 150 to 400 (the game holds a set to that, game-facts line 1835) and was read with no game buff and no item on the unit; with the unit's stats, the stat sheet notes the number before the first set",
        ["SetFlyHeight"] = "the fly height is set to the type's default at once (a set reads at once, game-facts line 1838)",
        ["SetPaused"] = "the unit is unpaused when kept: held units carried out their orders after PauseUnit(false) (game-facts line 1797)",
        ["PutBonus"] = "a stat's bonus ability (damage, armor, attack speed): every modifier ends before the unit is kept, each put as it ends, so the bonus is 0 (StatSheet.ReleaseForPool)",
        ["SetAverageDamage"] = "a stat's write: the number noted before the first set is written back, or the type's base put again (StatSheet.ReleaseForPool)",
        ["SetRegen"] = "a stat's write: the same",
        ["GiveItem"] = "the six slots, the equipment slots and the bag are emptied (items removed) when the unit is kept",
        ["EquipItem"] = "the equipment slots are emptied when the unit is kept",
        ["UnequipItem"] = "the bag is emptied when the unit is kept",
        ["MoveItemToSlot"] = "the slots are emptied when the unit is kept",
        ["BuyFrom"] = "the bought item is in a slot, which is emptied when the unit is kept",
    };

    /// <summary>Members whose change the pool cannot put back: the member marks the unit (UnitPool.Refuse), and a marked unit is removed when it ends.</summary>
    private static readonly Dictionary<string, string> Keeps = new()
    {
        ["RemoveAbility"] = "of an ability of the unit's type: giving it back is not known to restore its level, permanence or numbers; one code added only leaves the list",
        ["DisableAbility"] = "enabling again is seen only on a hero skill's card, by eye (game-facts line 4926); an order taken again after it is not seen. An ability code added goes whole when it is taken off (a raw remove and add clears the disable, seen 12-09, line 7083)",
        ["MakeAbilityPermanent"] = "of an ability of the unit's type; an ability code added is taken off whole",
        ["SetAbilityCooldown"] = "of an ability of the unit's type: the numbers go with a removed ability and come back as the data's (seen 12-02, game-facts line 2839) but removing the type's own is not put back; one code added is taken off whole",
        ["SetAbilityManaCost"] = "the same",
        ["SetAbilityRange"] = "the same",
        ["MakeSummoned"] = "a summoned unit is never kept: the reused unit read summoned and died of the old timed life (seen 12-14, game-facts line 7404)",
        ["ApplyTimedLife"] = "a timed life is not taken off: a reused unit died of the old timed life (seen 12-14, game-facts line 7404)",
        ["AddKind"] = "the game's way back (UnitRemoveType) is not seen",
        ["RemoveKind"] = "the game's way back is not seen",
        ["AddStock"] = "a shop's stock: its way back is not seen",
        ["RemoveStock"] = "a shop's stock: its way back is not seen",
        ["SetBaseArmor"] = "the armor read has items and bonuses in it, and the set takes the whole armor (seen 12-09, game-facts line 7082), so the value to go back to is not known",
        ["SetDefenseTypeOf"] = "setting the type back is not seen",
        ["SetAttackEnabled"] = "setting a weapon's flag is not seen",
        ["SetDiceNumber"] = "setting dice is not seen",
        ["SetDiceSides"] = "setting dice is not seen",
        ["SetWeaponCooldown"] = "setting a weapon's cooldown is not seen",
        ["SetCargoCapacity"] = "rare, and the way back is not seen",
        ["SetExploded"] = "rare, and the game has no read for it",
        ["SetResources"] = "rare (a gold mine)",
        ["SetUnitAnimationSpeed"] = "that 1 is what an untouched unit has is not seen",
        ["TagUnitAnimation"] = "the way back is not seen on a unit given out again",
        ["TintUnit"] = "that a white tint is an untouched one is not seen: the tint fields read the type's data, never the unit's own tint (seen 12-05, game-facts line 1996)",
        ["RenameUnit"] = "a name is the player's language when read, so the first name read is not the same on every machine",
        ["SetCastPoint"] = "written by Stat.CastSpeed; a modifier or base on it marks the unit, as ending the unit does not put the numbers again",
        ["SetCastBackswing"] = "the same",
        ["ReleaseGuard"] = "a creep guard's release: the way back is not seen",
#if DEBUG
        ["IDebugWorld.SetInvulnerable"] = "the debug command -god: the way back is not seen",
#endif
    };

    /// <summary>Members that change nothing that lasts on a unit the pool keeps, or on none at all, each with why.</summary>
    private static readonly Dictionary<string, string> Nothing = new()
    {
        ["PutAway"] = "the pool's own call",
        ["DeleteUnit"] = "the unit ends, and is not kept",
        ["SlayUnit"] = "a dead unit is never kept",
        ["ReviveAt"] = "a hero's: a hero is never kept, and [Pooled] on a hero class fails the build",
        ["LearnSkill"] = "a hero's: a hero is never kept",
        ["LevelHero"] = "a hero's: a hero is never kept",
        ["StripLevels"] = "a hero's: a hero is never kept",
        ["AddExperience"] = "a hero's: a hero is never kept",
        ["SetExperience"] = "a hero's: a hero is never kept",
        ["AddSkillPoints"] = "a hero's: a hero is never kept",
        ["SetStrength"] = "a hero's attribute: a hero is never kept; the stats of any other unit write no attribute",
        ["SetAgility"] = "a hero's attribute: a hero is never kept; the stats of any other unit write no attribute",
        ["SetIntelligence"] = "a hero's attribute: a hero is never kept; the stats of any other unit write no attribute",
        ["SetProperName"] = "a hero's: a hero is never kept",
        ["DropItem"] = "puts the item on the ground, off the unit",
        ["CarriesItem"] = "a read",
        ["BagSizeOf"] = "a read",
        ["CountGameBuffs"] = "a read",
        ["CanSleep"] = "a read",
        ["UseItem"] = "the item's own cast: its buffs are taken off by the pool and its items removed",
        ["UseItemAt"] = "the same",
        ["UseItemOn"] = "the same",
        ["RemoveBuffs"] = "takes buffs off, as the pool does",
        ["RemoveGameBuffs"] = "takes buffs off, as the pool does",
        ["ResetCooldowns"] = "ends cooldowns, as the pool does",
        ["EndAbilityCooldown"] = "ends a cooldown, as the pool does",
        ["HideAbility"] = "only a buff's carrier ability, which ends with the buff before the unit is kept",
        ["FreeCasting"] = "only a dummy's ability: a dummy is Moonwell's own unit, not of a [Pooled] class",
        ["HoldUnit"] = "only the Stunned buff, which lets the unit go when it ends, before the unit is kept",
        ["SetPropWindow"] = "only the Rooted buff, which puts it back when it ends, before the unit is kept",
        ["SetSleep"] = "only an AI brain in control, which puts it back when it ends, before the unit is kept",
        ["WatchAcquire"] = "an AI brain's listen, which ends with the brain",
        ["UnwatchAcquire"] = "an AI brain's listen, which ends with the brain",
        ["MakeEffectOn"] = "an effect on the unit, ended with the unit's scope before it is kept",
        ["MakeIconOn"] = "a minimap icon, ended with the unit's scope before it is kept",
        ["PutSoundOn"] = "a sound on the unit, ended with the unit's scope before it is kept",
        ["AnimateUnit"] = "an animation plays out; the unit is stopped, hidden and shown again (a game probe lists it)",
        ["AnimateUnitByIndex"] = "an animation plays out; the unit is stopped, hidden and shown again (a game probe lists it)",
        ["OrderUnit"] = "an order: PutAway orders the unit to stop (a game probe lists queued orders)",
        ["OrderUnitAt"] = "the same",
        ["OrderUnitOn"] = "the same",
        ["OrderById"] = "the same",
        ["OrderByIdAt"] = "the same",
        ["OrderByIdOn"] = "the same",
        ["OrderBuild"] = "the same; the structure it makes is another unit",
        ["QueueById"] = "the same",
        ["QueueByIdAt"] = "the same",
        ["QueueByIdOn"] = "the same",
        ["ClearOrders"] = "the same",
        ["DealDamage"] = "the target's life, which Take sets as made; one that kills ends the unit, and a dead unit is not kept",
        ["DealDamageTo"] = "a destructable's life",
        ["IDamageWorld.Deal"] = "the target's life, which Take sets as made",
        ["IDamageWorld.SetArmor"] = "set and set back inside the same damage call",
        ["IDamageWorld.SetDefenseType"] = "set and set back inside the same damage call",
        ["IPathingWorld.Try"] = "a probe of a place the unit could stand in; it moves no unit of the map",
#if DEBUG
        ["IDebugWorld.Pause"] = "the development build's halt, which lets go when it ends",
#endif
    };

    private static IEnumerable<string> UnitMembers()
    {
        return GameChanging.Members.Keys
            .Where(member => member.GetParameters().Any(parameter => parameter.ParameterType.Name == "unit"))
            .Select(GameChanging.Name);
    }

    [Fact]
    public void Every_world_member_that_changes_a_unit_is_on_a_list()
    {
        var unlisted = UnitMembers()
            .Where(name => !PutBack.ContainsKey(name) && !Keeps.ContainsKey(name) && !Nothing.ContainsKey(name))
            .OrderBy(name => name)
            .ToList();
        Assert.True(
            unlisted.Count == 0,
            "World members that change a unit and are on no list of PoolListTests: " + string.Join(", ", unlisted)
            + ". A unit of a [Pooled] class is given out again as a new one: put the change back in UnitPool, or mark the unit with UnitPool.Refuse, or say why it changes nothing that lasts.");
    }

    [Fact]
    public void No_member_is_on_two_lists()
    {
        var twice = PutBack.Keys.Concat(Keeps.Keys).Concat(Nothing.Keys).GroupBy(name => name).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        Assert.True(twice.Count == 0, "On more than one list: " + string.Join(", ", twice));
    }

    [Fact]
    public void The_lists_name_members_that_exist_and_change_a_unit()
    {
        var found = UnitMembers().ToHashSet();
        var gone = PutBack.Keys.Concat(Keeps.Keys).Concat(Nothing.Keys).Where(name => !found.Contains(name)).OrderBy(name => name).ToList();
        Assert.True(gone.Count == 0, "Listed but no world member that changes a unit has the name (renamed, or no longer changes a unit): " + string.Join(", ", gone));
    }

    [Fact]
    public void Every_member_has_its_reason()
    {
        var empty = PutBack.Concat(Keeps).Concat(Nothing).Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key).ToList();
        Assert.True(empty.Count == 0, "No reason for: " + string.Join(", ", empty));
    }
}

#if DEBUG
public class PoolNoteTests
{
    // A development build says once, for each type and member, that a pooled unit is removed because of a mark.
    [Fact]
    public void A_marked_unit_is_noted_once_in_a_development_build()
    {
        var world = FakeWorld.Install();
        var footman = ObjectTypes.FourCC("hfoo");
        ObjectTypes.Pooled(footman);
        for (var i = 0; i < 2; i++)
        {
            var unit = Unit.Create(footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            unit.Tint(255, 0, 0);
            unit.Remove();
        }

        var notes = world.Printed.Where(line => line.Contains("is [Pooled], but a unit that used Tint is removed, not kept")).ToList();
        Assert.Single(notes);
    }
}
#endif
