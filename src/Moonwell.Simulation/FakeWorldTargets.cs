using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>The fake world's target lists and the states they read: a unit's weapons and Targeted As, invulnerability, spell immunity and the ethereal state, and each ability's lists.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>A unit's two weapons: whether each is enabled, what it may attack and whether its attack is magic.</summary>
        private sealed class Weapons
        {
            internal readonly bool[] Enabled = new bool[2];
            internal readonly int[] Targets = new int[2];
            internal readonly bool[] Magic = new bool[2];
        }

        private readonly Dictionary<unit, Weapons> weapons = new Dictionary<unit, Weapons>();

        private readonly Dictionary<unit, int> targetedAs = new Dictionary<unit, int>();

        private readonly HashSet<unit> invulnerables = new HashSet<unit>();

        private readonly HashSet<unit> ethereals = new HashSet<unit>();

        private readonly Dictionary<int, int[]> abilityTargets = new Dictionary<int, int[]>();

        /// <summary>Gives a unit a weapon, 0 for its first and 1 for its second, enabled, with what it may attack as the object data writes it ("ground,structure,enemies"), and whether its attack type is magic.</summary>
        public void SetWeapon(unit unit, int weapon, string targets, bool magic = false)
        {
            if (!weapons.TryGetValue(unit, out var held))
            {
                held = new Weapons();
                weapons[unit] = held;
            }

            held.Enabled[weapon] = true;
            held.Targets[weapon] = TargetLists.Parse(targets);
            held.Magic[weapon] = magic;
        }

        /// <summary>Turns a unit's weapon off, as a unit with no attack has it.</summary>
        public void DisableWeapon(unit unit, int weapon)
        {
            if (weapons.TryGetValue(unit, out var held))
            {
                held.Enabled[weapon] = false;
            }
        }

        /// <summary>Sets what a unit is targeted as, as the object data writes it ("air"); until set, a structure is targeted as a structure, a unit whose type flies as air, and any other as ground.</summary>
        public void SetTargetedAs(unit unit, string kinds)
        {
            targetedAs[unit] = TargetLists.Parse(kinds);
        }

        /// <summary>Makes a unit invulnerable or not, as SetUnitInvulnerable does.</summary>
        public void MakeInvulnerable(unit unit, bool invulnerable)
        {
            if (invulnerable)
            {
                invulnerables.Add(unit);
            }
            else
            {
                invulnerables.Remove(unit);
            }
        }

        /// <summary>Makes a unit ethereal or not, as Banish does.</summary>
        public void MakeEthereal(unit unit, bool ethereal)
        {
            if (ethereal)
            {
                ethereals.Add(unit);
            }
            else
            {
                ethereals.Remove(unit);
            }
        }

        /// <summary>Sets what an ability may target at each level, from level 1, as the object data writes each list.</summary>
        public void SetAbilityTargets(int abilityId, params string[] levels)
        {
            var lists = new int[levels.Length];
            for (var i = 0; i < levels.Length; i++)
            {
                lists[i] = TargetLists.Parse(levels[i]);
            }

            abilityTargets[abilityId] = lists;
        }

        /// <summary>Whether a unit was made invulnerable.</summary>
        public bool IsInvulnerable(unit unit) => invulnerables.Contains(unit);

        /// <summary>Makes a unit invulnerable or not, as MakeInvulnerable does.</summary>
        public void SetInvulnerable(unit unit, bool invulnerable) => MakeInvulnerable(unit, invulnerable);

        /// <summary>Whether a unit reads as a ground unit: one whose type neither flies, is amphibious nor is a structure (the game reads a barracks and a town hall as not ground, 3.0.1.24371, and an amphibious type neither ground nor flying, seen 12-14). Only this reading says so: what a ground-only attack or spell takes (TargetedAsOf), where a unit walks (CanFly in Paths) and its movement type still take an amphibious unit as ground.</summary>
        public bool IsGround(unit unit) => !CanFly(unit) && !IsStructure(unit) && !amphibians.Contains(unit);

        /// <summary>The units SetPathing turned pathing off for.</summary>
        public HashSet<unit> NoPathing = new HashSet<unit>();

        /// <summary>Turns a unit's pathing off (into NoPathing) or on.</summary>
        public void SetPathing(unit unit, bool on)
        {
            if (on)
            {
                NoPathing.Remove(unit);
            }
            else
            {
                NoPathing.Add(unit);
            }
        }

        /// <summary>The ability that makes a unit immune to spells, Spell Immunity.</summary>
        private static readonly int SpellImmunityAbility = ObjectTypes.FourCC("Amim");

        /// <summary>Whether a unit is immune to spells: one in SpellImmune, or one that has Spell Immunity (Amim), at its type or added in play, and no more once removed (the game's, seen for a unit of such a type in 0.46.0; that an ability added or removed in play changes it is not seen).</summary>
        public bool IsMagicImmune(unit unit) => SpellImmune.Contains(unit) || AbilityLevel(unit, SpellImmunityAbility) > 0;

        /// <summary>Whether a unit was made ethereal.</summary>
        public bool IsEthereal(unit unit) => ethereals.Contains(unit);

        /// <summary>What a unit is targeted as: what was set or seeded, else a structure as a structure, a unit whose type flies as air, any other as ground.</summary>
        public int TargetedAsOf(unit unit)
        {
            if (targetedAs.TryGetValue(unit, out var kinds))
            {
                return kinds;
            }

            return structures.Contains(unit) ? TargetLists.Structure : CanFly(unit) ? TargetLists.Air : TargetLists.Ground;
        }

        /// <summary>Whether a unit's weapon was given and is enabled; none is until SetWeapon or a seeded type gives one.</summary>
        public bool AttackEnabledOf(unit unit, int weapon) => weapons.TryGetValue(unit, out var held) && weapon >= 0 && weapon < 2 && held.Enabled[weapon];

        /// <summary>What a unit's weapon may attack; 0 for one not given.</summary>
        public int AttackTargetsOf(unit unit, int weapon) => weapons.TryGetValue(unit, out var held) && weapon >= 0 && weapon < 2 ? held.Targets[weapon] : 0;

        /// <summary>
        /// Whether an enabled weapon of a unit may attack a unit by what the target is (seen 12-15): the kind it is targeted as, ground, air,
        /// a structure or a ward, against the lists of the weapons that are on (a Footman takes no flyer, a Flying Machine only flyers, a Siege
        /// Engine only buildings). A list with no kind takes ground, air and structures. A unit with no weapon given is not asked: it takes
        /// every kind, as before. Whose the target is, and whether it is invulnerable, are not asked here. Read with no call counted.
        /// </summary>
        private bool MayAttack(unit attacker, unit target)
        {
            if (!weapons.TryGetValue(attacker, out var held))
            {
                return true;
            }

            var reached = TargetKindsOf(target);
            for (var weapon = 0; weapon < 2; weapon++)
            {
                if (held.Enabled[weapon] && ((held.Targets[weapon] == 0 ? TargetLists.EmptyKinds : held.Targets[weapon]) & reached) != 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The kinds (ground, air, structure, ward) a unit is targeted as, as TargetedAsOf reads them, with no call counted.</summary>
        private int TargetKindsOf(unit target)
        {
            return (targetedAs.TryGetValue(target, out var set) ? set : structures.Contains(target) ? TargetLists.Structure : flyers.Contains(target) ? TargetLists.Air : TargetLists.Ground) & TargetLists.Kinds;
        }

        /// <summary>A weapon's attack type as the natives number it: 4 (magic) for a magic weapon, else 1 (World Editor's normal).</summary>
        public int AttackTypeOf(unit unit, int weapon) => weapons.TryGetValue(unit, out var held) && weapon >= 0 && weapon < 2 && held.Magic[weapon] ? 4 : 1;

        /// <summary>Turns a unit's weapon on or off, giving the unit a weapon with no targets when it had none.</summary>
        public void SetAttackEnabled(unit unit, int weapon, bool enabled)
        {
            if (weapon < 0 || weapon > 1)
            {
                return;
            }

            if (!weapons.TryGetValue(unit, out var held))
            {
                held = new Weapons();
                weapons[unit] = held;
            }

            held.Enabled[weapon] = enabled;
        }

        /// <summary>The collision sizes a case gave units; a unit with none reads 31, a footman's.</summary>
        public readonly Dictionary<unit, float> CollisionSizes = new Dictionary<unit, float>();

        /// <summary>A unit's collision size: the one a case gave it, else 31.</summary>
        public float CollisionSizeOf(unit unit) => CollisionSizes.TryGetValue(unit, out var size) ? size : 31.0f;

        /// <summary>The rally units a case gave buildings.</summary>
        public readonly Dictionary<unit, unit> RallyUnits = new Dictionary<unit, unit>();

        /// <summary>A building's rally unit: the one a case gave it; null when none.</summary>
        public unit? RallyUnitOf(unit unit) => RallyUnits.TryGetValue(unit, out var rally) && UnitTypeId(rally) != 0 ? rally : null;

        /// <summary>The units a case made unselectable.</summary>
        public readonly HashSet<unit> Unselectables = new HashSet<unit>();

        /// <summary>Whether a unit can be selected: true unless a case made it not.</summary>
        public bool IsSelectable(unit unit) => !Unselectables.Contains(unit);

        /// <summary>The slot controllers SetControllerOf was given, in order, as "slot controller".</summary>
        public readonly List<string> ControllerSets = new List<string>();

        /// <summary>Sets who controls a player's slot.</summary>
        public void SetControllerOf(player player, int controller)
        {
            controllers[SlotOf(player)] = controller;
            ControllerSets.Add(SlotOf(player) + " " + controller);
        }

        private readonly Dictionary<int, int[]> buttonPositions = new Dictionary<int, int[]>();

        /// <summary>Moves an ability's button; a button never moved reads column 0, row 0.</summary>
        public void SetButtonPosition(int abilityId, int column, int row)
        {
            buttonPositions[abilityId] = new[] { column, row };
        }

        /// <summary>An ability's button column or row.</summary>
        public int ButtonPositionOf(int abilityId, bool row)
        {
            return buttonPositions.TryGetValue(abilityId, out var at) ? at[row ? 1 : 0] : 0;
        }

        /// <summary>Whether an ability has lists: SetAbilityTargets's, on .NET its object data's, or the map's registered ones.</summary>
        public bool CarriesAbilityTargets(int abilityId)
        {
            if (abilityTargets.TryGetValue(abilityId, out var lists) && lists.Length > 0)
            {
                return true;
            }

#if !MOONWELL_LUA
            var numbers = SpellOf(abilityId);
            if (numbers != null && numbers.Targets.Length > 0)
            {
                return true;
            }
#endif
            return ObjectTypes.CarriesTargets(abilityId);
        }

        /// <summary>What an ability may target at a level index: SetAbilityTargets's lists, else on .NET its object data's, else what the map registered; 0 for none.</summary>
        public int AbilityTargetsOf(int abilityId, int levelIndex)
        {
            if (abilityTargets.TryGetValue(abilityId, out var lists) && lists.Length > 0)
            {
                return lists[SpellNumbersIndex(lists.Length, levelIndex)];
            }

#if !MOONWELL_LUA
            var numbers = SpellOf(abilityId);
            if (numbers != null && numbers.Targets.Length > 0)
            {
                return numbers.Targets[SpellNumbers.Index(numbers.Targets.Length, levelIndex)];
            }
#endif
            return ObjectTypes.TargetsOf(abilityId, levelIndex);
        }

        private static int SpellNumbersIndex(int count, int levelIndex) => levelIndex < 0 ? 0 : levelIndex >= count ? count - 1 : levelIndex;

        /// <summary>Seeds a unit's weapons and Targeted As from its type's numbers.</summary>
        private void SeedTargets(unit made, UnitNumbers numbers)
        {
            if (numbers.TargetedAs != 0)
            {
                targetedAs[made] = numbers.TargetedAs;
            }

            var held = new Weapons();
            for (var weapon = 0; weapon < 2; weapon++)
            {
                held.Enabled[weapon] = (numbers.AttacksEnabled & (1 << weapon)) != 0;
                held.Targets[weapon] = numbers.AttackTargets[weapon];
                held.Magic[weapon] = numbers.MagicAttacks[weapon];
            }

            weapons[made] = held;
        }

        /// <summary>Whether the unit's type flies.</summary>
        public bool CanFly(unit unit)
        {
            NoteGone(unit);
            return flyers.Contains(unit);
        }
    }
}
