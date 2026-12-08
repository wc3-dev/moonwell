using System.Collections.Generic;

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

            return levelCounts.TryGetValue(abilityId, out var count) ? count : level;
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
    }
}
