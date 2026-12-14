using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>Cases for the unit, hero and ability additions of release/0.31.0: level count, bounty, armor and defense type, the current type's default, learning, cooldown reset, disabling, game buffs and destructables in an area.</summary>
    public static class Release031UnitCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Skill = ObjectTypes.FourCC("A0lc");

        /// <summary>A buff class with a game buff of its own.</summary>
        private sealed class Frosted : Buff
        {
        }

        /// <summary>An upgrade class.</summary>
        private sealed class Plating : Upgrade
        {
        }

        /// <summary>A hero class that logs the skills it learns.</summary>
        private sealed class Learner : Hero
        {
            public override void OnSkillLearned(Ability learnedAbility)
            {
                TestLog.Lines.Add("learned " + learnedAbility.Level);
            }
        }

        /// <summary>A skill of three levels.</summary>
        private sealed class Learnable : Ability
        {
        }

        /// <summary>A hero of a registered class with a skill of three levels.</summary>
        private static Hero Learner3(FakeWorld world)
        {
            TestLog.Lines.Clear();
            ObjectTypes.Unit(ObjectTypes.FourCC("H0lc"), () => new Learner());
            ObjectTypes.Ability(Skill, () => new Learnable());
            world.SetLevelCount(Skill, 3);
            world.MarkHeroAbility(Skill);
            var hero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("H0lc"), slot: 0, hero: true))!;
            hero.AbilityOf(Skill);
            TestLog.Lines.Clear();
            return hero;
        }

        /// <summary>LiveLevelCount reads how many levels the ability has, and 0 for a unit without it or one that is gone.</summary>
        public static void LevelCount(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            world.SetLevelCount(Skill, 3);
            var ability = unit.AbilityOf(Skill);
            Expect.Equal(0, ability.LiveLevelCount, "the unit lacks it");
            unit.AddAbility(Skill);
            Expect.Equal(3, ability.LiveLevelCount, "its levels");
            ability.Level = 2;
            Expect.Equal(3, ability.LiveLevelCount, "the level does not change it");
            unit.Remove();
            Expect.Equal(0, ability.LiveLevelCount, "a unit that is gone");
        }

        /// <summary>Bounty and LumberBounty read the base, dice and sides the game holds, and 0 once the unit is gone.</summary>
        public static void Bounty(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;
            Expect.Equal(0, unit.Bounty.Base, "none given");
            world.SetBounty(handle, 10, 2, 6, 3, 1, 4);
            Expect.Equal(10, unit.Bounty.Base, "the gold base");
            Expect.Equal(2, unit.Bounty.Dice, "the gold dice");
            Expect.Equal(6, unit.Bounty.Sides, "the gold sides");
            Expect.Equal(3, unit.LumberBounty.Base, "the lumber base");
            Expect.Equal(1, unit.LumberBounty.Dice, "the lumber dice");
            Expect.Equal(4, unit.LumberBounty.Sides, "the lumber sides");
            unit.Remove();
            Expect.Equal(0, unit.Bounty.Base, "gone: gold");
            Expect.Equal(0, unit.LumberBounty.Sides, "gone: lumber");
        }

        /// <summary>LiveArmor reads and sets the game's armor; a modifier of Stat.Armor stays on top of a set one; a stat Moonwell owns takes the set as its base; a unit that is gone reads 0.</summary>
        public static void Armor(FakeWorld world)
        {
            var holder = Game.Instance.Add(new Holder());
            var plain = Unit.Of(world.NewUnit(Footman))!;
            world.SetArmor(plain.Handle, 2.0f);
            Expect.Near(2.0f, plain.LiveArmor, "the game's armor");
            plain.LiveArmor = 7.0f;
            Expect.Near(7.0f, world.ArmorOf(plain.Handle), "set with no stats writes the game");
            Expect.Near(7.0f, plain.Get(Stat.Armor), "and Get reads it");

            var flat = Unit.Of(world.NewUnit(Footman))!;
            world.SetArmor(flat.Handle, 2.0f);
            flat.Modify(Stat.Armor, 5.0f, heldBy: holder);
            Expect.Near(7.0f, flat.LiveArmor, "the modifier is in the game's armor");
            flat.LiveArmor = 4.0f;
            Expect.Near(9.0f, flat.LiveArmor, "the set is the new base, the modifier on top");
            Expect.Near(9.0f, flat.Get(Stat.Armor), "Get is the base and the modifier");
            Expect.Near(4.0f, flat.GetBase(Stat.Armor), "GetBase reads the set");

            var owned = Unit.Of(world.NewUnit(Footman))!;
            owned.SetBase(Stat.Armor, 3.0f);
            owned.Modify(Stat.Armor, 2.0f, heldBy: holder);
            owned.LiveArmor = 6.0f;
            Expect.Near(6.0f, owned.GetBase(Stat.Armor), "an owned stat takes the set as its base");
            Expect.Near(8.0f, owned.LiveArmor, "with the modifier on top");

            var gone = Unit.Of(world.NewUnit(Footman))!;
            world.SetArmor(gone.Handle, 3.0f);
            gone.Remove();
            Expect.Near(0.0f, gone.LiveArmor, "a unit that is gone reads 0");
            gone.LiveArmor = 9.0f;
            Expect.Near(0.0f, gone.LiveArmor, "and takes nothing");
            holder.End();
        }

        /// <summary>LiveDefenseType is set as well as read, for good, and a unit that is gone takes nothing.</summary>
        public static void DefenseTypeSet(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            Expect.Equal((int)DefenseType.Normal, (int)unit.LiveDefenseType, "the type it starts with");
            unit.LiveDefenseType = DefenseType.Hero;
            Expect.Equal((int)DefenseType.Hero, (int)unit.LiveDefenseType, "set");
            unit.LiveDefenseType = DefenseType.Fortified;
            Expect.Equal((int)DefenseType.Fortified, (int)unit.LiveDefenseType, "set again");
            unit.Remove();
            unit.LiveDefenseType = DefenseType.Small;
            Expect.Equal((int)DefenseType.Normal, (int)unit.LiveDefenseType, "a unit that is gone reads Normal");
        }

        /// <summary>After a morph or an upgrade Default stays the first type's and TypeDefault is the current type's.</summary>
        public static void TypeDefaultFollowsMorph(FakeWorld world)
        {
            var first = ObjectTypes.FourCC("h0t1");
            var second = ObjectTypes.FourCC("h0t2");
            var unit = Unit.Of(world.NewUnit(first))!;
            Expect.Equal(first, unit.TypeDefault.TypeId, "before");
            world.MorphUnit(unit.Handle, second);
            Expect.Equal(second, unit.TypeId, "the new type");
            Expect.Equal(first, unit.Default.TypeId, "Default keeps the type it came in as");
            Expect.Equal(second, unit.TypeDefault.TypeId, "TypeDefault follows");
            Expect.Same(unit.TypeDefault, unit.TypeDefault, "one object for the type");
        }

        /// <summary>Learn spends a skill point on a skill and gives whether it was learned: false without a point, at the last level, and for a unit that is gone; the learn reactions run.</summary>
        public static void HeroLearn(FakeWorld world)
        {
            var hero = Learner3(world);
            world.SetSkillPoints(hero.Handle, 0);
            Expect.True(!hero.Learn<Learnable>(), "no skill point");
            Expect.Equal(0, hero.AbilityOf(Skill).Level, "no level");

            world.SetSkillPoints(hero.Handle, 5);
            Expect.True(hero.Learn<Learnable>(), "the first level");
            Expect.Equal(1, hero.AbilityOf(Skill).Level, "level 1");
            Expect.Equal(4, hero.SkillPoints, "a point spent");
            Expect.Equal("learned 1", string.Join(",", TestLog.Lines), "the learn reaction ran");
            Expect.True(hero.Learn(Skill), "the second level, by id");
            Expect.True(hero.Learn(Skill), "the third level");
            Expect.Equal(3, hero.AbilityOf(Skill).Level, "level 3");
            Expect.True(!hero.Learn(Skill), "past the last level");
            Expect.Equal(2, hero.SkillPoints, "no point spent for it");

            var gone = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("H0lc"), slot: 0, hero: true))!;
            world.SetSkillPoints(gone.Handle, 2);
            gone.Remove();
            Expect.True(!gone.Learn(Skill), "a hero that is gone");
        }

        /// <summary>ResetCooldowns ends the cooldown of every ability of the unit.</summary>
        public static void ResetCooldowns(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            var first = unit.AddAbility(Skill);
            var second = unit.AddAbility(ObjectTypes.FourCC("A0ld"));
            first.StartCooldown(10.0f);
            second.StartCooldown(20.0f);
            Expect.Near(10.0f, first.CooldownLeft, "cooling");
            unit.ResetCooldowns();
            Expect.Near(0.0f, first.CooldownLeft, "the first is ready");
            Expect.Near(0.0f, second.CooldownLeft, "so is the second");
            unit.Remove();
            unit.ResetCooldowns();
        }

        /// <summary>Disable and Enable pass to the game, Disabled reads what was set, and a unit without the ability is left alone.</summary>
        public static void DisableAbility(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            var ability = unit.AddAbility(Skill);
            Expect.True(!ability.Disabled, "enabled to begin with");
            ability.Disable();
            Expect.True(ability.Disabled, "disabled");
            Expect.True(world.IsAbilityDisabled(unit.Handle, Skill), "in the game");
            ability.Enable();
            Expect.True(!ability.Disabled, "enabled again");
            Expect.True(!world.IsAbilityDisabled(unit.Handle, Skill), "in the game too");
            ability.Disable(true);
            unit.RemoveAbility(Skill);
            Expect.True(!ability.Disabled, "taken off with the ability");
            ability.Disable();
            Expect.True(!ability.Disabled, "a unit without the ability is left alone");
        }

        /// <summary>HasGameBuff asks the game for a buff by its id.</summary>
        public static void GameBuffById(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            var buff = ObjectTypes.FourCC("Bclf");
            Expect.True(!unit.HasGameBuff(buff), "none");
            world.SetAbilityLevel(unit.Handle, buff, 1);
            Expect.True(unit.HasGameBuff(buff), "the game's buff");
            unit.Remove();
            Expect.True(!unit.HasGameBuff(buff), "a unit that is gone");
        }

        /// <summary>HasGameBuff of a buff class asks the game for the class's id, and throws for a class that is not registered.</summary>
        public static void GameBuffByClass(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            var buff = ObjectTypes.FourCC("B0fr");
            Expect.Throws<MoonwellException>(() => unit.HasGameBuff<Frosted>(), "a class with no id");
            ObjectTypes.Id<Frosted>(buff);
            Expect.True(!unit.HasGameBuff<Frosted>(), "none");
            world.SetAbilityLevel(unit.Handle, buff, 1);
            Expect.True(unit.HasGameBuff<Frosted>(), "the game's buff of the class");
            unit.Remove();
            Expect.True(!unit.HasGameBuff<Frosted>(), "a unit that is gone");
        }

        /// <summary>Research of an upgrade class orders the building by the upgrade's id, as Train orders a unit by its type's.</summary>
        public static void ResearchByClass(FakeWorld world)
        {
            var upgrade = ObjectTypes.FourCC("R0pl");
            ObjectTypes.Upgrade(upgrade, () => new Plating());
            var smith = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h0sm")))!;
            Expect.True(smith.Research<Plating>(), "taken");
            Expect.Equal("id R0pl", world.Orders[world.Orders.Count - 1], "the order is the upgrade's id");
            smith.Remove();
            var before = world.Orders.Count;
            Expect.True(!smith.Research<Plating>(), "a building that is gone");
            Expect.Equal(before, world.Orders.Count, "no call to the game");
        }

        /// <summary>Destructable.InRange lists the destructables whose place is within the radius, takes in the ones it finds, applies the filter and fills the list it is given.</summary>
        public static void DestructablesInRange(FakeWorld world)
        {
            var type = ObjectTypes.FourCC("LTlt");
            var near = world.NewDestructable(type);
            var edge = world.NewDestructable(type);
            var far = world.NewDestructable(type);
            world.PlaceDestructable(near, 10.0f, 10.0f);
            world.PlaceDestructable(edge, 200.0f, 0.0f);
            world.PlaceDestructable(far, 500.0f, 0.0f);

            var found = Destructable.InRange(0.0f, 0.0f, 200.0f);
            Expect.Equal(2, found.Count, "two within 200");
            Expect.Same(Destructable.Of(near), found[0], "the near one, taken in");
            Expect.Same(Destructable.Of(edge), found[1], "the one on the edge");

            var list = new List<Destructable>();
            list.Add(found[0]);
            Expect.Equal(1, Destructable.InRange(0.0f, 0.0f, 100.0f, list), "one within 100, the list cleared first");
            Expect.Equal(1, list.Count, "the list");
            Expect.Equal(1, Destructable.InRange(0.0f, 0.0f, 600.0f, list, d => d.X > 400.0f), "the filter keeps one");
            Expect.Same(Destructable.Of(far), list[0], "the far one");
            Expect.Equal(0, Destructable.InRange(0.0f, 0.0f, -1.0f, list), "a negative radius finds nothing");
        }

        private sealed class Holder : GameComponent
        {
        }
    }
}
