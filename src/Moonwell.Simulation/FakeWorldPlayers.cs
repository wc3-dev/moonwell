using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's players, as IWorldPlayers declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The player made for each slot, once it is asked for.</summary>
        private readonly Dictionary<int, player> players = new Dictionary<int, player>();

        /// <summary>The states set on players, by slot times 16 plus the state.</summary>
        private readonly Dictionary<int, int> states = new Dictionary<int, int>();

        /// <summary>The colours set for player slots.</summary>
        private readonly Dictionary<int, int> colors = new Dictionary<int, int>();

        /// <summary>The teams set for player slots.</summary>
        private readonly Dictionary<int, int> teams = new Dictionary<int, int>();

        /// <summary>The alliances set, keyed by the source slot times 32 plus the other slot.</summary>
        private readonly Dictionary<int, int> alliances = new Dictionary<int, int>();

        /// <summary>The tech limits set, keyed by slot, then by type id.</summary>
        private readonly Dictionary<int, Dictionary<int, int>> techMaxes = new Dictionary<int, Dictionary<int, int>>();

        /// <summary>The count a case set; 0 until set.</summary>
        public int TechCount(player player, int techId)
        {
            return Dummies.TechCount(player, techId);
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

        /// <summary>Whether the slot was made an observer by SetObserver; no slot is one until then.</summary>
        public bool IsObserverOf(player player)
        {
            return observers.Contains(SlotOf(player));
        }

        /// <summary>The difficulty set for a player's slot; normal until SetDifficulty sets it.</summary>
        public int DifficultyOf(player player)
        {
            return difficulties.TryGetValue(SlotOf(player), out var difficulty) ? difficulty : 1;
        }

        /// <summary>The alliance set from one slot to another; until one is set, what the game starts with (StartingAlliance).</summary>
        public int AllianceOf(player source, player other)
        {
            var from = SlotOf(source);
            var to = SlotOf(other);
            return alliances.TryGetValue(from * 32 + to, out var alliance) ? alliance : StartingAlliance(from, to);
        }

        /// <summary>
        /// What one slot gives another before anything sets it, as the game starts (3.0.1.24371): Neutral Passive and every other
        /// slot give each other the passive bit, so each is the other's ally; Neutral Hostile and Neutral Victim give it to each
        /// other, and Neutral Victim to every player, though no player gives it to Neutral Victim. Neutral Extra is an enemy of the
        /// players and of Neutral Hostile, both ways. A pair not measured (Neutral Extra with Neutral Victim, and Neutral Passive
        /// with Neutral Victim and Neutral Extra) is set as Neutral Passive's pairs with the players are, and Neutral Extra with
        /// Neutral Victim gives nothing.
        /// </summary>
        private int StartingAlliance(int from, int to)
        {
            if (from == to || from < 0 || to < 0)
            {
                return 0;
            }

            var passive = (int)Alliance.Passive;
            if (from == NeutralPassive || to == NeutralPassive)
            {
                return passive;
            }

            if (from == NeutralVictim)
            {
                return to <= NeutralAggressive ? passive : 0;
            }

            return from == NeutralAggressive && to == NeutralVictim ? passive : 0;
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
    }
}
