using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell
{
    /// <summary>The fake world's heroes, as IWorldHeroes declares them.</summary>
    public sealed partial class FakeWorld
    {
        /// <summary>The experience of each hero, 0 until set.</summary>
        private readonly Dictionary<unit, int> experiences = new Dictionary<unit, int>();

        /// <summary>The experience of a hero; 0 until set.</summary>
        public int ExperienceOf(unit hero)
        {
            NoteGone(hero);
            return !vanishedUnits.Contains(hero) && experiences.TryGetValue(hero, out var experience) ? experience : 0;
        }

        /// <summary>Sets the experience of a hero, and records an "experience". It only raises, as SetHeroXP (seen 10-21): a lower value changes nothing. A higher one gives the levels that come with it (seen 11-02).</summary>
        public void SetExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("experience " + experience + " " + Flag(showEffect));
            if (experience > ExperienceOf(hero))
            {
                GiveExperience(hero, experience);
            }
        }

        /// <summary>Adds experience to a hero, or takes it with a negative amount, and records an "add-experience": AddHeroXP with -400 lowers the experience but not the level (seen 10-21), and more gives the levels that come with it (seen 11-02); it stops at 0 (assumed). At the top level it changes nothing (seen 11-02; for a negative amount, assumed).</summary>
        public void AddExperience(unit hero, int experience, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("add-experience " + experience + " " + Flag(showEffect));
            if (LevelOf(hero) >= HeroTable.Experience.Length)
            {
                return;
            }

            var now = ExperienceOf(hero) + experience;
            GiveExperience(hero, now < 0 ? 0 : now);
        }

        /// <summary>Sets a hero's experience, which stops at the top level's (seen 10-21 and 11-02), and raises the hero to the level of the experience table it reaches; a lower experience keeps the level.</summary>
        private void GiveExperience(unit hero, int experience)
        {
            var table = HeroTable.Experience;
            var top = table[table.Length - 1];
            var now = experience > top ? top : experience;
            experiences[hero] = now;
            var level = 1;
            while (level < table.Length && now >= table[level])
            {
                level++;
            }

            if (level > LevelOf(hero))
            {
                RaiseLevel(hero, level);
            }
        }

        /// <summary>
        /// Whether a kill gives experience, as the game does (false until set; a Simulation turns it on): the base of the dying unit's level
        /// (the gameplay constants' <c>GrantNormalXP</c> and its formula, <c>GrantHeroXP</c> for a hero) is split equally among the living
        /// heroes of the killer's player, and of each player it gives Shared Experience (<c>Alliance.SharedXp</c>, which a <c>Team</c> gives),
        /// within <c>HeroExpRange</c> of the dying unit, or among all of them wherever they are when none is within it (seen 12-16: heroes
        /// 1500 and 2500 away got 16 each). Only a kill of a unit of Neutral Aggressive, Neutral Victim or Neutral Extra cuts each share to
        /// the percent of <c>HeroFactorXP</c> for the hero's level (see KillGain for a share that takes the hero over a level); a unit of a
        /// player, also one given to it by a neutral before it died, gives the whole share at any level up to the top one, and one of Neutral
        /// Passive gives none (seen 12-16, a Footman and a level 3 hero of each, hero levels 1, 3, 5 and 10). The share is rounded and given with the
        /// levels that come with it, before the death event (seen 12-15: a Neutral Aggressive Forest Troll, base 40, gave heroes of level 1 to 4
        /// 32, 28, 24 and 20 and a hero of level 5 none, also with <c>MaxHeroLevel</c> 20; two heroes of levels 5 and 4 got 0 and 10, of 4 and 1
        /// got 10 and 16, and of 5 and 1 beside a player's footman 20 and 20). A hero of an ally in range shares the base when the killer's
        /// player gives the ally Shared Experience, and when only the ally gives it, or neither, it gets none and takes no share (seen 12-16). A
        /// unit killed by Kill(), a timed life or damage of no unit gave no hero any (seen 12-16, also a hero killed so), and a summoned unit's
        /// (a timed life or a summon) kill gave half, the base cut to a whole number first (<c>SummonedKillFactor</c>: 85 gave 42, 40 gave 20,
        /// also from a player's unit). A hero killed gave the same whatever its Stats - Level (seen 12-16). Not measured: a hero whose
        /// experience is suspended (SuspendHeroXP is not played). A hero's kill by its hero level, a building's none and the
        /// formula's unit levels 1 to 7 and 9 to 11 were read from one hero's run.
        /// </summary>
        public bool KillsGiveExperience;

        /// <summary>Gives the heroes in range the experience of a kill; see <see cref="KillsGiveExperience"/>.</summary>
        private void GiveKillExperience(unit dying, unit? killer)
        {
            if (!KillsGiveExperience || killer == null)
            {
                return;
            }

            var killerSlot = UnitSlot(killer);
            var owner = PlayerAt(killerSlot);
            if (killerSlot >= NeutralAggressive || !IsEnemyOf(owner, PlayerAt(UnitSlot(dying))))
            {
                return;
            }

            var dyingHero = heroes.TryGetValue(dying, out var wasHero) && wasHero;
            if (!dyingHero && !KillTable.BuildingsGive && structures.Contains(dying))
            {
                return;
            }

            var experience = dyingHero ? KillTable.OfHero(LevelOf(dying)) : KillTable.OfUnit(KillLevelOf(dying));
            if ((kinds.TryGetValue(dying, out var held) && held.Contains(UnitKind.Summoned)) || Summoned.Contains(dying) || TimedLives.ContainsKey(dying))
            {
                // A summon's base is half and whole (seen 12-15: 85 gave 42, and a footman's 40 with a timed life gave 20).
                experience = (int)(experience * KillTable.SummonedFactor);
            }

            var range = KillTable.Range;
            var receivers = new List<unit>();
            var anywhere = new List<unit>();
            for (var i = 0; i < madeUnits.Count; i++)
            {
                var other = madeUnits[i];
                if (!heroes.TryGetValue(other, out var isHero) || !isHero || Gone(other))
                {
                    continue;
                }

                var slot = UnitSlot(other);
                if (slot != killerSlot && (slot >= NeutralAggressive || (AllianceOf(owner, PlayerAt(slot)) & (int)Alliance.SharedXp) == 0))
                {
                    continue;
                }

                anywhere.Add(other);
                var dx = XOf(other) - XOf(dying);
                var dy = YOf(other) - YOf(dying);
                if (dx * dx + dy * dy <= range * range)
                {
                    receivers.Add(other);
                }
            }

            // With none in range the game splits it among all of them, wherever they are (seen 12-16).
            if (receivers.Count == 0)
            {
                receivers = anywhere;
            }

            // The percent of HeroFactorXP cuts only a kill of a unit of Neutral Aggressive, Neutral Victim or Neutral Extra (seen 12-16);
            // a unit of a player, also one given to it from a neutral before it died, gives the whole share at any hero level.
            var cut = UnitSlot(dying) >= NeutralAggressive;
            foreach (var hero in receivers)
            {
                var gain = KillGain(hero, experience / receivers.Count, cut);
                if (gain > 0)
                {
                    GiveExperience(hero, ExperienceOf(hero) + gain);
                }
            }
        }

        /// <summary>
        /// What a hero's share of a kill's base comes to: the share at the percent of the hero's level, and a share that takes the hero over
        /// a level is cut by the old level's percent up to that level's experience and what is left of the base by the new level's, again
        /// at each level it reaches; a level whose percent is 0 takes the rest, and the top level takes all of it. Rounded once, at the end
        /// (seen 12-15: a hero of level 1 got 66 where 85 at 80 percent is 68, taking it over level 2 at 200 from 152, and the rest at
        /// 70 percent; 65.5 read 66, 80.5 read 81, and a hero of level 4 got 94 from 220 and stopped at level 5's 1400).
        /// </summary>
        private int KillGain(unit hero, float share, bool cut)
        {
            var table = HeroTable.Experience;
            var level = LevelOf(hero);
            var have = (float)ExperienceOf(hero);
            if (!cut)
            {
                var room = table[table.Length - 1] - have;
                return (int)((share < room ? share : (room > 0.0f ? room : 0.0f)) + 0.5f);
            }

            var total = 0.0f;
            while (share > 0.0f && level < table.Length)
            {
                var percent = KillTable.FactorOf(level);
                if (percent <= 0.0f)
                {
                    break;
                }

                var gain = share * percent / 100.0f;
                var room = table[level] - (have + total);
                if (room < 0.0f)
                {
                    room = 0.0f;
                }

                if (gain < room)
                {
                    total += gain;
                    break;
                }

                total += room;
                share -= room * 100.0f / percent;
                level++;
            }

            return (int)(total + 0.5f);
        }

        /// <summary>The level the experience of a kill of a unit goes by: the level set for it, else on .NET its type's object data's, else 1.</summary>
        private int KillLevelOf(unit unit)
        {
            if (levels.TryGetValue(unit, out var set))
            {
                return set;
            }

            var numbers = unitTypes.TryGetValue(unit, out var typeId) ? NumbersOf(typeId) : null;
            return numbers == null ? 1 : numbers.Level;
        }

        /// <summary>Gives a hero the level and that level's experience, and records a "level". It only raises and stops at the top level, as SetHeroLevel (seen 10-21 and 11-02): a lower level changes nothing.</summary>
        public void LevelHero(unit hero, int level, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("level " + level + " " + Flag(showEffect));
            var table = HeroTable.Experience;
            if (level > table.Length)
            {
                Dev.Note("a hero is given a level above the top level, " + table.Length + ": a simulation takes the map's MaxHeroLevel and experience table from its last moonwell build (build/generated/SimulatedStart.g.cs), so build the map and compile the tests again after changing war3mapMisc.txt");
            }

            var reached = level < table.Length ? level : table.Length;
            if (reached > LevelOf(hero))
            {
                experiences[hero] = table[reached - 1];
                RaiseLevel(hero, reached);
            }
        }

        /// <summary>
        /// Raises a hero to a level and fires one level event inside the call, as the game does for a jump of several levels (seen 11-02),
        /// when the runtime listens for it. Each level gained gives one skill point, before the event, which reads the final points
        /// (seen 11-02): a Paladin that read 1 at level 1 read 5 at level 5, and 10 at level 10 with its points unspent (game-facts, the
        /// hero levels and the talents probes). Experience gained in play gives them the same way (a hero at level 5 by AddHeroXP alone read 5, seen 12-14, and
        /// AddHeroXP and SetHeroXP take this path). The points granted stop at the levels the hero's spells can still be learned to
        /// (Granted; a Paladin read 10 at every level from 10 to 15, seen 12-14): for a hero whose spells the object data gave, on .NET while a
        /// Simulation plays. A hero with no such data, in a plain FakeWorld, is not capped: one point for every level.
        /// </summary>
        private void RaiseLevel(unit hero, int level)
        {
            var was = levels.TryGetValue(hero, out var kept) ? kept : 1;
            if (level > was)
            {
                skillPoints[hero] = PointsOf(hero) + Granted(hero, level) - Granted(hero, was);
            }

            levels[hero] = level;
            if (Listening.Contains(GameEvent.HeroLevel))
            {
                LevelEvents++;
                Inbound.HeroLevel(hero);
            }
        }

        /// <summary>The skill points a hero has been granted by reaching a level: the level, but never more than the levels its hero spells have in all (seen 12-14: a Paladin's 10, a hero with five spells 13, a hero with none 0). A hero whose spells are not known is granted one for each level.</summary>
        private int Granted(unit hero, int level)
        {
            if (!heroSpells.TryGetValue(hero, out var spells))
            {
                return level;
            }

            var total = 0;
            foreach (var spell in spells)
            {
                total += spell[1];
            }

            return level < total ? level : total;
        }

        /// <summary>The levels a hero has learned of the spells its data lists.</summary>
        private int LearnedOf(unit hero, int[][] spells)
        {
            var total = 0;
            foreach (var spell in spells)
            {
                total += OwnAbilityLevel(hero, spell[0]);
            }

            return total;
        }

        /// <summary>
        /// Unlearns what a lower hero level takes, as UnitStripHeroLevel does (the rule is read from ten readings, seen 12-14): each learned
        /// spell is cut to the level the new hero level allows (its required level plus its level skip for each level after the first), then, while
        /// the learned levels exceed the new hero level, a level is taken from the first-listed spell that has one.
        /// </summary>
        private void Unlearn(unit hero, int[][] spells, int level)
        {
            var learned = new int[spells.Length];
            var total = 0;
            for (var i = 0; i < spells.Length; i++)
            {
                var allowed = 0;
                while (allowed < spells[i][1] && spells[i][2] + allowed * spells[i][3] <= level)
                {
                    allowed++;
                }

                var have = OwnAbilityLevel(hero, spells[i][0]);
                learned[i] = have < allowed ? have : allowed;
                total += learned[i];
            }

            for (var i = 0; i < spells.Length; i++)
            {
                while (total > level && learned[i] > 0)
                {
                    learned[i]--;
                    total--;
                }
            }

            for (var i = 0; i < spells.Length; i++)
            {
                if (OwnAbilityLevel(hero, spells[i][0]) != learned[i])
                {
                    SetAbilityLevel(hero, spells[i][0], learned[i]);
                }
            }
        }

        /// <summary>Has a hero learn a skill, as SelectHeroSkill does: with a skill point, the ability's level goes up by one and the skill event fires inside the call, before the point is spent (seen 11-02); with none, nothing happens. Answers whether it learned.</summary>
        public bool LearnSkill(unit hero, int abilityId)
        {
            var points = SkillPointsOf(hero);
            if (points <= 0 || (LevelCountOf(abilityId, out var most) && AbilityLevel(hero, abilityId) >= most))
            {
                return false;
            }

            SetAbilityLevel(hero, abilityId, AbilityLevel(hero, abilityId) + 1);
            if (Listening.Contains(GameEvent.HeroSkill))
            {
                Inbound.HeroSkill(hero, abilityId);
            }

            skillPoints[hero] = points - 1;
            return true;
        }

        /// <summary>Takes levels from a hero, down to 1, and records a "strip": UnitStripHeroLevel lowers the level and sets the experience to the lower level's (seen 11-02). For a hero whose spells the object data gave (on .NET while a Simulation plays) it unlearns first (Unlearn) and the points read the new level, up to what its spells can be learned to (Granted), less the levels still learned, never under 0 (seen 12-14, ten readings). For any other hero the learned levels are not known and nothing is unlearned: each level lost takes one point, down to 0 (from level 5 with all five unspent, taking 2 left 3, seen 12-14).</summary>
        public void StripLevels(unit hero, int count)
        {
            NoteGone(hero);
            HeroCalls.Add("strip " + count);
            var now = LevelOf(hero) - count;
            var level = now < 1 ? 1 : now;
            var lost = LevelOf(hero) - level;
            if (heroSpells.TryGetValue(hero, out var spells))
            {
                Unlearn(hero, spells, level);
                var left = Granted(hero, level) - LearnedOf(hero, spells);
                skillPoints[hero] = left < 0 ? 0 : left;
            }
            else if (lost > 0)
            {
                var left = PointsOf(hero) - lost;
                skillPoints[hero] = left < 0 ? 0 : left;
            }

            levels[hero] = level;
            var table = HeroTable.Experience;
            experiences[hero] = table[(level < table.Length ? level : table.Length) - 1];
        }

        /// <summary>A stat of a hero, 0 until set: which is 0 for strength, 1 for agility and 2 for intelligence.</summary>
        private int StatOf(unit hero, int which, bool withBonus)
        {
            NoteGone(hero);
            if (vanishedUnits.Contains(hero))
            {
                return 0;
            }

            var value = stats.TryGetValue(hero, out var set) ? set[which] : 0;
            if (withBonus && statBonuses.TryGetValue(hero, out var bonus))
            {
                value += bonus[which];
            }

            return value;
        }

        /// <summary>Sets a base stat of a hero, and records its name with the value and that it is for good.</summary>
        private void SetStat(unit hero, int which, string name, int value)
        {
            NoteGone(hero);
            HeroCalls.Add(name + " " + value + " " + Flag(true));
            if (!stats.TryGetValue(hero, out var set))
            {
                set = new int[3];
                stats[hero] = set;
            }

            set[which] = value;
        }

        /// <summary>The strength of a hero.</summary>
        public int StrengthOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 0, withBonus);
        }

        /// <summary>The agility of a hero.</summary>
        public int AgilityOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 1, withBonus);
        }

        /// <summary>The intelligence of a hero.</summary>
        public int IntelligenceOf(unit hero, bool withBonus)
        {
            return StatOf(hero, 2, withBonus);
        }

        /// <summary>Sets the base strength of a hero.</summary>
        public void SetStrength(unit hero, int strength)
        {
            SetStat(hero, 0, "strength", strength);
        }

        /// <summary>Sets the base agility of a hero.</summary>
        public void SetAgility(unit hero, int agility)
        {
            SetStat(hero, 1, "agility", agility);
        }

        /// <summary>Sets the base intelligence of a hero.</summary>
        public void SetIntelligence(unit hero, int intelligence)
        {
            SetStat(hero, 2, "intelligence", intelligence);
        }

        /// <summary>The skill points of a hero: the ones set or gained, else the 1 a new hero has (a new Paladin has 1, seen 10-21); 0 for a unit that is not a hero.</summary>
        public int SkillPointsOf(unit hero)
        {
            NoteGone(hero);
            return vanishedUnits.Contains(hero) ? 0 : PointsOf(hero);
        }

        /// <summary>The skill points a hero holds now, without counting the call: those set or gained, else 1 for a hero and 0 for any other unit.</summary>
        private int PointsOf(unit hero)
        {
            if (skillPoints.TryGetValue(hero, out var points))
            {
                return points;
            }

            return heroes.TryGetValue(hero, out var isHero) && isHero ? Granted(hero, 1) : 0;
        }

        /// <summary>Adds skill points to a hero and records "skill-points"; true unless the points would go below 0, which leaves them as they were.</summary>
        public bool AddSkillPoints(unit hero, int delta)
        {
            NoteGone(hero);
            HeroCalls.Add("skill-points " + delta);
            var now = SkillPointsOf(hero) + delta;
            if (now < 0)
            {
                return false;
            }

            skillPoints[hero] = now;
            return true;
        }

        /// <summary>Revives a dead hero at the place, with full life but its mana as it was (seen 10-21), and records a "revive"; false for a hero that is not dead.</summary>
        public bool ReviveAt(unit hero, float x, float y, bool showEffect)
        {
            NoteGone(hero);
            HeroCalls.Add("revive " + (int)x + " " + (int)y + " " + Flag(showEffect));
            if (!dead.Remove(hero))
            {
                return false;
            }

            unitXs[hero] = x;
            unitYs[hero] = y;
            lives[hero] = maxLives.TryGetValue(hero, out var most) ? most : 0.0f;
            PlaceReset?.Invoke(hero);
            UnitRevived?.Invoke(hero);
            if (Listening.Contains(GameEvent.Revive))
            {
                Inbound.Revived(hero);
            }

            return true;
        }

        /// <summary>A flag as the hero calls record it: "True" or "False", the same on .NET and in Lua.</summary>
        private static string Flag(bool value)
        {
            return value ? "True" : "False";
        }
    }
}
