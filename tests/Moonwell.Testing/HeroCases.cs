using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases that check a hero: its experience, level, stats, skill points and revive.</summary>
    public static class HeroCases
    {
        /// <summary>Makes a Paladin the game made as a hero, with no class registered for its type.</summary>
        private static Hero NewHero(FakeWorld world, out unit handle)
        {
            handle = world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true);
            return (Hero)Unit.Of(handle)!;
        }

        /// <summary>A hero handle without a registered class gives a Hero; a unit that is not a hero does not.</summary>
        public static void UnregisteredIsHero(FakeWorld world)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true);
            var found = Unit.Of(handle);
            Expect.True(found is Hero, "the unit of a hero handle is a Hero");
            Expect.Equal("Hero", Names.NameOf(found!), "the class of the hero");
            Expect.True(!(Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"))) is Hero), "a footman is not a Hero");
        }

        /// <summary>Experience reads the game's and sets it with the level-up effect; the game is asked once per set.</summary>
        public static void Experience(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            Expect.Equal(0, hero.Experience, "the experience before");

            hero.Experience = 500;

            Expect.Equal(500, hero.Experience, "the experience after");
            Expect.Equal(500, world.ExperienceOf(handle), "the game's experience");
            Expect.Equal(1, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("experience 500 True", world.HeroCalls[0], "the call");
        }

        /// <summary>SetLevel gives the hero the level in the game, with the effect unless it is turned off; Level reads it.</summary>
        public static void Level(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            Expect.Equal(1, hero.Level, "the level before");

            hero.SetLevel(5);

            Expect.Equal(5, hero.Level, "the level after");
            hero.SetLevel(8, false);
            Expect.Equal(8, hero.Level, "the level after the second");
            Expect.Equal(2, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("level 5 True", world.HeroCalls[0], "the first call");
            Expect.Equal("level 8 False", world.HeroCalls[1], "the second call");
        }

        /// <summary>LevelUp gives the hero one level in the game, with the effect unless it is turned off; at the top level it asks nothing.</summary>
        public static void LevelUp(FakeWorld world)
        {
            var hero = NewHero(world, out _);

            hero.LevelUp();
            hero.LevelUp(false);

            Expect.Equal(3, hero.Level, "the level after two");
            Expect.Equal(2, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("level 2 True", world.HeroCalls[0], "the first call");
            Expect.Equal("level 3 False", world.HeroCalls[1], "the second call");

            hero.SetLevel(10);
            hero.LevelUp();
            Expect.Equal(10, hero.Level, "the top level");
            Expect.Equal(3, world.HeroCalls.Count, "no call at the top level");
        }

        /// <summary>AddExperience adds to the game's experience, or takes with a negative amount, with the effect unless it is turned off.</summary>
        public static void AddExperience(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);

            hero.AddExperience(150);
            Expect.Equal(150, hero.Experience, "the experience after adding");
            hero.AddExperience(-50, false);

            Expect.Equal(100, hero.Experience, "the experience after taking");
            Expect.Equal(100, world.ExperienceOf(handle), "the game's experience");
            Expect.Equal(2, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("add-experience 150 True", world.HeroCalls[0], "the first call");
            Expect.Equal("add-experience -50 False", world.HeroCalls[1], "the second call");
        }

        /// <summary>The experience to the next level and the progress through the level come from the standard table (seen 11-02): 0 and 100 at the top level, and no progress below the level's own experience.</summary>
        public static void ExperienceToNextLevel(FakeWorld world)
        {
            var hero = NewHero(world, out _);
            Expect.Equal(200, hero.ExperienceToNextLevel, "a new hero needs level 2's");
            Expect.Near(0.0f, hero.LevelProgress, "a new hero's progress");

            hero.SetLevel(5);
            hero.Experience = 1700;

            Expect.Equal(300, hero.ExperienceToNextLevel, "level 6 is at 2000");
            Expect.Near(50.0f, hero.LevelProgress, "half of 1400 to 2000");

            hero.AddExperience(-1000);
            Expect.Equal(1300, hero.ExperienceToNextLevel, "lowered below its level's");
            Expect.Near(0.0f, hero.LevelProgress, "no progress below its level's");

            hero.SetLevel(10);
            hero.Experience = 5400;
            Expect.Equal(0, hero.ExperienceToNextLevel, "nothing past the top level");
            Expect.Near(100.0f, hero.LevelProgress, "the top level is full");
        }

        /// <summary>A table the build installs replaces the standard one, and its last level is the top.</summary>
        public static void InstalledExperience(FakeWorld world)
        {
            Runtime.InstallHeroExperience(new int[] { 0, 100, 300, 495 });
            var hero = NewHero(world, out _);
            Expect.Equal(100, hero.ExperienceToNextLevel, "a new hero needs the table's level 2");

            hero.SetLevel(3);
            hero.Experience = 400;

            Expect.Equal(95, hero.ExperienceToNextLevel, "level 4 is at 495");
            Expect.Near(100.0f * 100.0f / 195.0f, hero.LevelProgress, "100 of 300 to 495");

            hero.SetLevel(4);
            Expect.Equal(0, hero.ExperienceToNextLevel, "the table's last level is the top");
            Expect.Near(100.0f, hero.LevelProgress, "the top level is full");
            var calls = world.HeroCalls.Count;
            hero.LevelUp();
            Expect.Equal(calls, world.HeroCalls.Count, "no call at the table's top level");
        }

        /// <summary>Once the game has removed the hero, the reads come from the last level and experience read, and LevelUp and AddExperience ask nothing.</summary>
        public static void ExperienceGone(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            hero.SetLevel(5);
            hero.Experience = 1700;

            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(hero.IsGone, "the sweep found the hero gone");
            world.GoneCalls = 0;
            var calls = world.HeroCalls.Count;

            hero.LevelUp();
            hero.AddExperience(100);

            Expect.Equal(300, hero.ExperienceToNextLevel, "from the last values");
            Expect.Near(50.0f, hero.LevelProgress, "from the last values");
            Expect.Equal(1700, hero.Experience, "the experience kept");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone hero");
            Expect.Equal(calls, world.HeroCalls.Count, "no call that changes the hero");
        }

        /// <summary>A hero with no handle, in its constructor or as a default object, reads as a new hero, asking the game nothing.</summary>
        public static void ExperienceWithoutHandle(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("H0rx");
            ObjectTypes.Unit(id, () => new TypedHero());
            var hero = new TypedHero();
            world.CallsThrow = true;

            var left = hero.ExperienceToNextLevel;
            var progress = hero.LevelProgress;

            world.CallsThrow = false;
            Expect.Equal(200, left, "a new hero needs level 2's");
            Expect.Near(0.0f, progress, "a new hero's progress");
        }

        /// <summary>Experience gives the levels of the experience table that come with it, as the game does (seen 11-02): taking experience keeps the level, past the top level the experience stops at the top level's, and at the top level adding changes nothing.</summary>
        public static void ExperienceGivesLevels(FakeWorld world)
        {
            var hero = NewHero(world, out _);

            hero.AddExperience(500);
            Expect.Equal("3 500", hero.Level + " " + hero.Experience, "after adding 500");
            hero.Experience = 1450;
            Expect.Equal("5 1450", hero.Level + " " + hero.Experience, "after setting 1450");
            hero.AddExperience(-1000);
            Expect.Equal("5 450", hero.Level + " " + hero.Experience, "taking keeps the level");
            hero.Experience = 99999;
            Expect.Equal("10 5400", hero.Level + " " + hero.Experience, "past the top level");
            hero.AddExperience(100);
            Expect.Equal("10 5400", hero.Level + " " + hero.Experience, "adding at the top level");
        }

        /// <summary>A higher level gives the hero that level's experience, up to the top level, and a lower one sets it to the lower level's, as SetHeroLevel and UnitStripHeroLevel do (seen 10-21 and 11-02).</summary>
        public static void LevelGivesExperience(FakeWorld world)
        {
            var hero = NewHero(world, out _);

            hero.SetLevel(5);
            Expect.Equal("5 1400", hero.Level + " " + hero.Experience, "raised to 5");
            hero.SetLevel(12);
            Expect.Equal("10 5400", hero.Level + " " + hero.Experience, "raised past the top level");
            hero.SetLevel(3);
            Expect.Equal("3 500", hero.Level + " " + hero.Experience, "lowered to 3");
        }

        /// <summary>The levels experience gives come from the table the build installs.</summary>
        public static void InstalledExperienceGivesLevels(FakeWorld world)
        {
            Runtime.InstallHeroExperience(new int[] { 0, 100, 300, 495 });
            var hero = NewHero(world, out _);

            hero.AddExperience(350);
            Expect.Equal("3 350", hero.Level + " " + hero.Experience, "after adding 350");
            hero.Experience = 9999;
            Expect.Equal("4 495", hero.Level + " " + hero.Experience, "past the table's top level");
        }

        /// <summary>A hero of the killer's player at a place, with a level, for the cases of a kill's experience.</summary>
        private static unit HeroAt(FakeWorld world, float x, int level, int slot = 0)
        {
            var hero = world.SpawnUnit(world.PlayerAt(slot), ObjectTypes.FourCC("Hpal"), x, 0.0f, 0.0f);
            world.LevelHero(hero, level, false);
            return hero;
        }

        /// <summary>A creep of Neutral Aggressive at a place, of a level, killed by the hero: the experience the hero got.</summary>
        private static int KillOne(FakeWorld world, unit killer, int level, float x = 100.0f)
        {
            var creep = world.SpawnUnit(world.PlayerAt(world.NeutralAggressive), ObjectTypes.FourCC("nftr"), x, 0.0f, 0.0f);
            world.SetLevel(creep, level);
            var before = world.ExperienceOf(killer);
            world.KillBy(creep, killer);
            return world.ExperienceOf(killer) - before;
        }

        /// <summary>A kill gives a hero the base of the dead unit's level by the hero's level, as the game does (seen 12-15): 80, 70, 60, 50 and 0 percent of 40 for a level 2 unit, from hero level 1 on, and nothing with the world's switch off.</summary>
        public static void KillExperienceByHeroLevel(FakeWorld world)
        {
            world.KillsGiveExperience = true;
            var expected = new[] { 32, 28, 24, 20, 0, 0 };
            for (var level = 1; level <= 6; level++)
            {
                var hero = HeroAt(world, level * 10000.0f, level);
                Expect.Equal(expected[level - 1], KillOne(world, hero, 2, level * 10000.0f + 100.0f), "hero level " + level + " kills a level 2 unit");
            }

            var third = HeroAt(world, 100000.0f, 1);
            Expect.Equal(48, KillOne(world, third, 3, 100100.0f), "a level 3 unit is 60 at 80 percent");
            world.KillsGiveExperience = false;
            Expect.Equal(0, KillOne(world, third, 2, 100100.0f), "none with the switch off");
        }

        /// <summary>The base is split equally among the heroes within range first, then each share is cut by the hero's level (seen 12-15: levels 5 and 4 got 0 and 10, levels 4 and 1 got 10 and 16); a hero out of range does not share, and a kill with no killer or of the killer's own unit gives none.</summary>
        public static void KillExperienceIsSplitAmongHeroesInRange(FakeWorld world)
        {
            world.KillsGiveExperience = true;
            var five = HeroAt(world, 0.0f, 5);
            var four = HeroAt(world, 80.0f, 4);
            Expect.Equal(10, KillOne(world, four, 2), "levels 5 and 4: the level 4 hero's share");
            Expect.Equal(1400, world.ExperienceOf(five), "levels 5 and 4: the level 5 hero got none");

            var other = HeroAt(world, 50000.0f, 4);
            var one = HeroAt(world, 50080.0f, 1);
            var far = HeroAt(world, 51800.0f, 1);
            var otherBefore = world.ExperienceOf(other);
            Expect.Equal(16, KillOne(world, one, 2, 50100.0f), "levels 4 and 1: the level 1 hero's share, the hero 1700 away not counted");
            Expect.Equal(10, world.ExperienceOf(other) - otherBefore, "levels 4 and 1: the level 4 hero's share");
            Expect.Equal(0, world.ExperienceOf(far), "no experience out of range");

            var creep = world.SpawnUnit(world.PlayerAt(world.NeutralAggressive), ObjectTypes.FourCC("nftr"), 50100.0f, 0.0f, 0.0f);
            world.SetLevel(creep, 2);
            var before = world.ExperienceOf(one);
            world.SlayUnit(creep);
            Expect.Equal(before, world.ExperienceOf(one), "no killer, none");

            var mine = world.SpawnUnit(world.PlayerAt(0), ObjectTypes.FourCC("hfoo"), 50100.0f, 0.0f, 0.0f);
            world.KillBy(mine, one);
            Expect.Equal(before, world.ExperienceOf(one), "a unit of its own player gives none");
        }

        /// <summary>The map's constants a build installs are the ones a kill goes by: a list of unit experience, the factor list, the range; a level past the list follows the formula, and a level past the top unit level counts as it.</summary>
        public static void KillExperienceFollowsInstalledConstants(FakeWorld world)
        {
            world.KillsGiveExperience = true;
            Runtime.InstallKillExperience(new float[] { 30.0f, 50.0f }, new float[] { 2.0f, 1.0f, 10.0f }, 4, new float[] { 100.0f }, new float[] { 1.0f, 0.0f, 100.0f }, new float[] { 100.0f }, 900.0f, false, 0.5f);
            var hero = HeroAt(world, 0.0f, 1);
            Expect.Equal(30, KillOne(world, hero, 1, 800.0f), "level 1 is the list's first");
            Expect.Equal(50, KillOne(world, hero, 2, 800.0f), "level 2 is the list's second");
            Expect.Equal(113, KillOne(world, hero, 3, 800.0f), "level 3 is 2 * 50 + 3 + 10");
            Expect.Equal(240, KillOne(world, hero, 4, 800.0f), "level 4 is 2 * 113 + 4 + 10");
            Expect.Equal(240, KillOne(world, hero, 9, 800.0f), "level 9 counts as the top unit level, 4");
            var near = HeroAt(world, 1500.0f, 1);
            var nearBefore = world.ExperienceOf(near);
            Expect.Equal(0, KillOne(world, hero, 1, 950.0f), "950 away is out of the range of 900");
            Expect.Equal(30, world.ExperienceOf(near) - nearBefore, "the hero within 900 of the kill takes it all");
            nearBefore = world.ExperienceOf(near);
            Expect.Equal(15, KillOne(world, hero, 1, 3000.0f), "none within 900: all the player's heroes share");
            Expect.Equal(15, world.ExperienceOf(near) - nearBefore, "the other hero's half, wherever it is");
        }

        /// <summary>The stats are the game's base values, and With Bonus adds what items and auras give; setting changes the base for good.</summary>
        public static void Stats(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetStats(handle, 22, 13, 17);
            world.SetStatBonuses(handle, 4, 5, 6);

            Expect.Equal(22, hero.Strength, "strength");
            Expect.Equal(13, hero.Agility, "agility");
            Expect.Equal(17, hero.Intelligence, "intelligence");
            Expect.Equal(26, hero.StrengthWithBonus, "strength with bonus");
            Expect.Equal(18, hero.AgilityWithBonus, "agility with bonus");
            Expect.Equal(23, hero.IntelligenceWithBonus, "intelligence with bonus");
            Expect.Equal(0, world.HeroCalls.Count, "reading asks nothing to change");

            hero.Strength = 30;
            hero.Agility = 31;
            hero.Intelligence = 32;

            Expect.Equal(30, hero.Strength, "strength after");
            Expect.Equal(31, hero.Agility, "agility after");
            Expect.Equal(32, hero.Intelligence, "intelligence after");
            Expect.Equal(34, hero.StrengthWithBonus, "strength with bonus after");
            Expect.Equal(36, hero.AgilityWithBonus, "agility with bonus after");
            Expect.Equal(38, hero.IntelligenceWithBonus, "intelligence with bonus after");
            Expect.Equal(3, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("strength 30 True", world.HeroCalls[0], "the strength call is permanent");
            Expect.Equal("agility 31 True", world.HeroCalls[1], "the agility call is permanent");
            Expect.Equal("intelligence 32 True", world.HeroCalls[2], "the intelligence call is permanent");
        }

        /// <summary>A stat's bonus is what items and auras add: the stat with bonus less the base. A new base keeps it, and once the hero is gone it is the difference of the last values read.</summary>
        public static void StatBonus(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetStats(handle, 22, 13, 17);
            world.SetStatBonuses(handle, 4, 5, 6);

            Expect.Equal(4, hero.StrengthBonus, "strength bonus");
            Expect.Equal(5, hero.AgilityBonus, "agility bonus");
            Expect.Equal(6, hero.IntelligenceBonus, "intelligence bonus");
            Expect.Equal(0, world.HeroCalls.Count, "reading asks nothing to change");

            hero.Strength = 30;
            Expect.Equal(4, hero.StrengthBonus, "a new base keeps the bonus");
            world.SetStatBonuses(handle, 0, 5, 6);
            Expect.Equal(0, hero.StrengthBonus, "no bonus");
            world.SetStatBonuses(handle, 4, 5, 6);
            Expect.Equal(4, hero.StrengthBonus, "the bonus read last");

            world.VanishUnit(handle);
            world.Advance(0.3f);
            Expect.True(hero.IsGone, "the sweep found the hero gone");
            world.GoneCalls = 0;

            Expect.Equal(4, hero.StrengthBonus, "the gone hero's strength bonus");
            Expect.Equal(5, hero.AgilityBonus, "the gone hero's agility bonus");
            Expect.Equal(6, hero.IntelligenceBonus, "the gone hero's intelligence bonus");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone hero");
        }

        /// <summary>A hero with no handle, in its constructor, has no bonus: it reads 0, asking the game nothing, whatever base its type declares.</summary>
        public static void StatBonusWithoutHandle(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("H0rb");
            ObjectTypes.Unit(id, () => new TypedHero());
            world.SetTypeValue(id, "ustr", 22);
            var hero = new TypedHero();
            var standing = Hero.DefaultOf<TypedHero>();
            world.CallsThrow = true;

            var strength = hero.StrengthBonus;
            var agility = hero.AgilityBonus;
            var intelligence = hero.IntelligenceBonus;
            
            world.CallsThrow = false;
            Expect.Equal(0, strength, "strength bonus without a handle");
            Expect.Equal(0, agility, "agility bonus without a handle");
            Expect.Equal(0, intelligence, "intelligence bonus without a handle");
            Expect.Equal(22, standing.Strength, "the default's strength is the type's, not a bonus");
        }

        /// <summary>A new hero has 1 skill point (a new Paladin has, seen 10-21) and each level it gains gives one (a Paladin read 5 at level 5 and 10 at level 10, seen 11-02): by SetLevel, by experience, and on points set by hand; a unit that is not a hero has none, and a hero that has gained levels can learn a skill. A hero of a plain FakeWorld has no object data, so its points are not capped by its spells' levels (SimulationTests covers the cap).</summary>
        public static void SkillPointsFromLevels(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            Expect.Equal(1, hero.SkillPoints, "a new hero has one point");
            hero.SetLevel(5);
            Expect.Equal(5, hero.SkillPoints, "five at level 5");
            world.AddExperience(handle, 600, false);
            Expect.Equal(6, hero.Level, "experience took it to level 6");
            Expect.Equal(6, hero.SkillPoints, "and gave a point");
            Expect.True(world.LearnSkill(handle, ObjectTypes.FourCC("A0hl")), "a hero that gained levels learns");
            Expect.Equal(5, hero.SkillPoints, "and spends one");
            world.SetSkillPoints(handle, 2);
            world.LevelHero(handle, 8, false);
            Expect.Equal(4, hero.SkillPoints, "points set by hand keep what the levels add");
            world.StripLevels(handle, 2);
            Expect.Equal(6, hero.Level, "two levels taken");
            Expect.Equal(2, hero.SkillPoints, "each level lost takes a point");
            world.StripLevels(handle, 9);
            Expect.Equal(0, hero.SkillPoints, "and never below 0");

            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Expect.Equal(0, world.SkillPointsOf(other.Handle), "a unit that is not a hero has none");
        }

        /// <summary>SkillPoints reads the game's, and setting it adds or takes the difference.</summary>
        public static void SkillPoints(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetSkillPoints(handle, 2);
            Expect.Equal(2, hero.SkillPoints, "the points before");

            hero.SkillPoints = 5;
            Expect.Equal(5, hero.SkillPoints, "the points after raising");
            Expect.Equal("skill-points 3", world.HeroCalls[0], "the difference added");

            hero.SkillPoints = 1;
            Expect.Equal(1, hero.SkillPoints, "the points after lowering");
            Expect.Equal("skill-points -4", world.HeroCalls[1], "the difference taken");

            hero.SkillPoints = 1;
            Expect.Equal(2, world.HeroCalls.Count, "setting the same value asks nothing");
        }

        /// <summary>A dead hero revives at the place, with the effect unless it is turned off, and is alive; a living hero is not revived and the game is not asked.</summary>
        public static void Revive(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            Expect.True(!hero.Revive(10.0f, 20.0f), "a living hero is not revived");
            Expect.Equal(0, world.HeroCalls.Count, "the game is not asked about a living hero");

            hero.Kill();
            Expect.True(!hero.IsAlive, "dead after Kill");

            Expect.True(hero.Revive(100.0f, 200.0f), "the dead hero is revived");

            Expect.True(hero.IsAlive, "alive after Revive");
            Expect.Near(100.0f, hero.X, "x after Revive");
            Expect.Near(200.0f, hero.Y, "y after Revive");
            Expect.Equal(1, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("revive 100 200 True", world.HeroCalls[0], "the call");

            hero.Kill();
            Expect.True(hero.Revive(5.0f, 6.0f, false), "revived again");
            Expect.Equal("revive 5 6 False", world.HeroCalls[1], "the call without the effect");
        }

        /// <summary>A hero the game has removed gives the values it last read or set, ignores setters, and Revive says false; the game is not asked.</summary>
        public static void Gone(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetStats(handle, 22, 13, 17);
            world.SetStatBonuses(handle, 4, 5, 6);
            hero.SetLevel(6);
            world.SetSkillPoints(handle, 2);
            hero.Experience = 2100;
            Expect.Equal(22, hero.Strength, "strength read");
            Expect.Equal(13, hero.Agility, "agility read");
            Expect.Equal(17, hero.Intelligence, "intelligence read");
            Expect.Equal(26, hero.StrengthWithBonus, "strength with bonus read");
            Expect.Equal(18, hero.AgilityWithBonus, "agility with bonus read");
            Expect.Equal(23, hero.IntelligenceWithBonus, "intelligence with bonus read");
            Expect.Equal(2, hero.SkillPoints, "skill points read");
            Expect.Equal(6, hero.Level, "level read");

            // Set and never read: the setters keep the value.
            var unread = NewHero(world, out var unreadHandle);
            unread.Experience = 300;
            unread.Strength = 40;
            unread.Agility = 41;
            unread.Intelligence = 42;
            unread.SkillPoints = 4;

            world.VanishUnit(handle);
            world.VanishUnit(unreadHandle);
            world.Advance(0.3f);
            Expect.True(hero.IsGone && unread.IsGone, "the sweep found both gone");
            world.GoneCalls = 0;
            var calls = world.HeroCalls.Count;

            hero.Experience = 1;
            hero.SetLevel(9);
            hero.Strength = 1;
            hero.Agility = 1;
            hero.Intelligence = 1;
            hero.SkillPoints = 9;

            Expect.True(!hero.Revive(1.0f, 2.0f), "a gone hero is not revived");
            Expect.Equal(2100, hero.Experience, "experience");
            Expect.Equal(6, hero.Level, "level");
            Expect.Equal(22, hero.Strength, "strength");
            Expect.Equal(13, hero.Agility, "agility");
            Expect.Equal(17, hero.Intelligence, "intelligence");
            Expect.Equal(26, hero.StrengthWithBonus, "strength with bonus");
            Expect.Equal(18, hero.AgilityWithBonus, "agility with bonus");
            Expect.Equal(23, hero.IntelligenceWithBonus, "intelligence with bonus");
            Expect.Equal(2, hero.SkillPoints, "skill points");
            Expect.Equal(300, unread.Experience, "unread experience");
            Expect.Equal(40, unread.Strength, "unread strength");
            Expect.Equal(41, unread.Agility, "unread agility");
            Expect.Equal(42, unread.Intelligence, "unread intelligence");
            Expect.Equal(4, unread.SkillPoints, "unread skill points");
            Expect.Equal(0, world.GoneCalls, "no call to the game for the gone hero");
            Expect.Equal(calls, world.HeroCalls.Count, "no call that changes the hero");
        }


        /// <summary>The game removes a hero and every number reads 0 before the sweep finds it (seen 10-21): the stats, experience, level and skill points stay as last read.</summary>
        public static void GoneBeforeSweep(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetStats(handle, 22, 13, 17);
            world.SetStatBonuses(handle, 4, 5, 6);
            hero.SetLevel(6);
            world.SetSkillPoints(handle, 2);
            hero.Experience = 2100;
            Expect.Equal(22, hero.Strength, "strength read");
            Expect.Equal(13, hero.Agility, "agility read");
            Expect.Equal(17, hero.Intelligence, "intelligence read");
            Expect.Equal(26, hero.StrengthWithBonus, "strength with bonus read");
            Expect.Equal(18, hero.AgilityWithBonus, "agility with bonus read");
            Expect.Equal(23, hero.IntelligenceWithBonus, "intelligence with bonus read");
            Expect.Equal(2, hero.SkillPoints, "skill points read");
            Expect.Equal(2100, hero.Experience, "experience read");
            Expect.Equal(6, hero.Level, "level read");

            world.VanishUnit(handle);

            Expect.True(!hero.IsGone, "the sweep has not run");
            Expect.Equal(22, hero.Strength, "strength");
            Expect.Equal(13, hero.Agility, "agility");
            Expect.Equal(17, hero.Intelligence, "intelligence");
            Expect.Equal(26, hero.StrengthWithBonus, "strength with bonus");
            Expect.Equal(18, hero.AgilityWithBonus, "agility with bonus");
            Expect.Equal(23, hero.IntelligenceWithBonus, "intelligence with bonus");
            Expect.Equal(2, hero.SkillPoints, "skill points");
            Expect.Equal(2100, hero.Experience, "experience");
            Expect.Equal(6, hero.Level, "level");
            world.Advance(0.3f);
            Expect.True(hero.IsGone, "the sweep found the hero gone");
            Expect.Equal(22, hero.Strength, "strength after the sweep");
            Expect.Equal(2100, hero.Experience, "experience after the sweep");
        }

        /// <summary>A hero's proper name is the game's: read inside Local.For, set for every machine; once the hero is gone, the last value set (a read keeps nothing), and a set calls nothing.</summary>
        public static void ProperName(FakeWorld world)
        {
            var hero = NewHero(world, out var handle);
            world.SetProperName(handle, "Uther");
            world.HeroCalls.Clear();
            var seen = "";
            Local.For(Player.Get(0), () => seen = hero.ProperName);
            Expect.Equal("Uther", seen, "the game's proper name");

            hero.ProperName = "Arthas";

            Local.For(Player.Get(0), () => seen = hero.ProperName);
            Expect.Equal("Arthas", seen, "the new proper name");
            Expect.Equal("Arthas", world.ProperNameOf(handle), "the game's proper name after the set");
            Expect.Equal(1, world.HeroCalls.Count, "calls that changed the hero");
            Expect.Equal("proper-name Arthas", world.HeroCalls[0], "the call");

            hero.Remove();
            hero.ProperName = "Later";

            Local.For(Player.Get(0), () => seen = hero.ProperName);
            Expect.Equal("Arthas", seen, "the gone hero's last proper name");
            Expect.Equal(1, world.HeroCalls.Count, "no call for the gone hero");

            var unset = NewHero(world, out _);
            world.SetProperName(unset.Handle, "Read only");
            Local.For(Player.Get(0), () => seen = unset.ProperName);
            unset.Remove();
            Local.For(Player.Get(0), () => seen = unset.ProperName);
            Expect.Equal("", seen, "a gone hero whose proper name was only read");
        }

        /// <summary>A hero of a class registered for a type, made with no handle.</summary>
        private sealed class TypedHero : Hero
        {
        }

        /// <summary>A hero with no handle calls no native for its stats: a set does nothing and a read gives 0, its level too; what its type declares is on its Default, and a hero's default level is 1.</summary>
        public static void SharedWithoutHandle(FakeWorld world)
        {
            var id = ObjectTypes.FourCC("H0rc");
            ObjectTypes.Unit(id, () => new TypedHero());
            world.SetTypeValue(id, "ustr", 22);
            var hero = new TypedHero();
            world.CallsThrow = true;

            hero.Strength = 30;
            hero.Agility = 31;
            hero.Intelligence = 32;
            var strength = hero.Strength;
            var agility = hero.Agility;
            var intelligence = hero.Intelligence;
            var level = hero.Level;
            var declared = hero.Default.Strength;
            var declaredLevel = hero.Default.Level;

            world.CallsThrow = false;
            Expect.Equal(0, strength, "strength with no handle");
            Expect.Equal(0, agility, "agility");
            Expect.Equal(0, intelligence, "intelligence");
            Expect.Equal(0, level, "level");
            Expect.Equal(22, declared, "the strength its type declares, on its default");
            Expect.Equal(1, declaredLevel, "the level of a hero's default");
        }
    }
}
