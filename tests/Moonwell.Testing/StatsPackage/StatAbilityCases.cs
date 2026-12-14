namespace Moonwell.Testing
{
    /// <summary>Cases for the stats package's ability stats: cooldown reduction, mana cost reduction and cast range on every ability of a unit, and cast speed on its cast point and backswing.</summary>
    public static class StatAbilityCases
    {
        private static readonly int Slow = ObjectTypes.FourCC("Aslo");
        private static readonly int Curse = ObjectTypes.FourCC("Acrs");
        private static readonly int Fireball = ObjectTypes.FourCC("Afbk");

        /// <summary>A footman of player one with two abilities: Slow (3 levels; cooldown 10 and 20, mana 50 and 80, range 600 and 700) and Curse (cooldown 4, mana 20, range 300); the package installed.</summary>
        private static Unit Caster(FakeWorld world)
        {
            StatsSystem.Install();
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetLevelCount(Slow, 3);
            world.SetAbilityLevel(unit.Handle, Slow, 1);
            world.SetAbilityCooldown(unit.Handle, Slow, 0, 10.0f);
            world.SetAbilityCooldown(unit.Handle, Slow, 1, 20.0f);
            world.SetAbilityManaCost(unit.Handle, Slow, 0, 50);
            world.SetAbilityManaCost(unit.Handle, Slow, 1, 80);
            world.SetAbilityRange(unit.Handle, Slow, 0, 600.0f);
            world.SetAbilityRange(unit.Handle, Slow, 1, 700.0f);
            world.SetAbilityLevel(unit.Handle, Curse, 1);
            world.SetAbilityCooldown(unit.Handle, Curse, 0, 4.0f);
            world.SetAbilityManaCost(unit.Handle, Curse, 0, 20);
            world.SetAbilityRange(unit.Handle, Curse, 0, 300.0f);
            unit.AbilityOf(Slow);
            unit.AbilityOf(Curse);
            return unit;
        }

        /// <summary>Cooldown reduction takes that percent off every ability's cooldown, set again it does not compound, and at no change the scales are back to 1.</summary>
        public static void CooldownReduction(FakeWorld world)
        {
            var unit = Caster(world);
            var slow = unit.AbilityOf(Slow);
            var curse = unit.AbilityOf(Curse);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            Expect.Near(7.5f, slow.LiveCooldown, "25 percent off 10");
            Expect.Near(3.0f, curse.LiveCooldown, "and off 4");
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, slow.LiveCooldown, "40 percent works on the ability's own cooldown, not on the 7.5");
            Expect.Near(2.4f, curse.LiveCooldown, "the same for the other");
            unit.SetBase(Stat.CooldownReduction, 0.0f);
            Expect.Near(10.0f, slow.LiveCooldown, "back to the own cooldown");
            Expect.Near(4.0f, curse.LiveCooldown, "both");
            Expect.Near(1.0f, slow.CooldownScale, "the scale is 1 again");
            Expect.Near(1.0f, curse.CooldownScale, "on both");
            Expect.Near(1.0f, slow.ManaCostScale, "the other scales were never moved");
        }

        /// <summary>Mana cost reduction takes that percent off every ability's mana cost, to a whole number, and returns at no change.</summary>
        public static void ManaCostReduction(FakeWorld world)
        {
            var unit = Caster(world);
            var slow = unit.AbilityOf(Slow);
            var curse = unit.AbilityOf(Curse);
            unit.SetBase(Stat.ManaCostReduction, 20.0f);
            Expect.Equal(40, slow.LiveManaCost, "20 percent off 50");
            Expect.Equal(16, curse.LiveManaCost, "and off 20");
            unit.SetBase(Stat.ManaCostReduction, 25.0f);
            unit.SetBase(Stat.ManaCostReduction, 25.0f);
            Expect.Equal(38, slow.LiveManaCost, "25 percent off 50 is 37.5, rounded half up, and set again it does not compound");
            Expect.Equal(15, curse.LiveManaCost, "25 percent off 20");
            unit.SetBase(Stat.ManaCostReduction, 0.0f);
            Expect.Equal(50, slow.LiveManaCost, "back");
            Expect.Equal(20, curse.LiveManaCost, "both");
        }

        /// <summary>Cast range adds that percent to every ability's range, and a negative one takes it away.</summary>
        public static void CastRange(FakeWorld world)
        {
            var unit = Caster(world);
            var slow = unit.AbilityOf(Slow);
            var curse = unit.AbilityOf(Curse);
            unit.SetBase(Stat.CastRange, 50.0f);
            Expect.Near(900.0f, slow.LiveRange, "50 percent more than 600");
            Expect.Near(450.0f, curse.LiveRange, "and than 300");
            unit.SetBase(Stat.CastRange, -50.0f);
            Expect.Near(300.0f, slow.LiveRange, "50 percent less, of the own range");
            Expect.Near(150.0f, curse.LiveRange, "both");
            unit.SetBase(Stat.CastRange, 0.0f);
            Expect.Near(600.0f, slow.LiveRange, "back");
            Expect.Near(300.0f, curse.LiveRange, "both");
        }

        /// <summary>The three stats together; a new ability and a new level are scaled when the unit's abilities change, and a map's own set number stays the base.</summary>
        public static void NewAbilitiesAndLevels(FakeWorld world)
        {
            var unit = Caster(world);
            var slow = unit.AbilityOf(Slow);
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            unit.SetBase(Stat.ManaCostReduction, 50.0f);
            unit.SetBase(Stat.CastRange, 10.0f);
            world.SetAbilityCooldown(unit.Handle, Fireball, 0, 8.0f);
            world.SetAbilityManaCost(unit.Handle, Fireball, 0, 30);
            world.SetAbilityRange(unit.Handle, Fireball, 0, 500.0f);
            var fireball = unit.AddAbility(Fireball);
            Expect.Near(4.8f, fireball.LiveCooldown, "an ability added is scaled: 40 percent off 8");
            Expect.Equal(15, fireball.LiveManaCost, "half the mana");
            Expect.Near(550.0f, fireball.LiveRange, "10 percent more range");
            slow.Level = 2;
            Expect.Near(12.0f, slow.LiveCooldown, "a new level is scaled: 40 percent off 20");
            Expect.Equal(40, slow.LiveManaCost, "half of 80");
            Expect.Near(770.0f, slow.LiveRange, "10 percent over 700");
            slow.LiveCooldown = 30.0f;
            Expect.Near(18.0f, slow.LiveCooldown, "a map's own set is the new base, still reduced");
            unit.SetBase(Stat.CooldownReduction, 0.0f);
            Expect.Near(30.0f, slow.LiveCooldown, "and it is what the cooldown returns to");
            Expect.Near(10.0f, unit.AbilityOf(Slow).CooldownScale * 10.0f, "the scale is 1 again");
            slow.Level = 1;
            Expect.Near(10.0f, slow.LiveCooldown, "level 1 had its own number, put when the level was set");
        }

        /// <summary>A hero that learns a skill after its stats were set has the skill scaled the moment it is learned, at the level it has, and again at the next level: the package listens for the game's skill event itself, though no class of the map reacts to it.</summary>
        public static void SkillLearnedLater(FakeWorld world)
        {
            StatsSystem.Install();
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), slot: 0, hero: true))!;
            world.SetLevelCount(Slow, 3);
            world.SetAbilityCooldown(hero.Handle, Slow, 0, 10.0f);
            world.SetAbilityCooldown(hero.Handle, Slow, 1, 20.0f);
            world.SetAbilityRange(hero.Handle, Slow, 0, 600.0f);
            world.SetAbilityRange(hero.Handle, Slow, 1, 700.0f);
            world.SetSkillPoints(hero.Handle, 2);
            hero.SetBase(Stat.CastRange, 100.0f);
            hero.SetBase(Stat.CooldownReduction, 50.0f);
            Expect.True(world.LearnSkill(hero.Handle, Slow), "the hero learns the skill");
            var slow = hero.AbilityOf(Slow);
            Expect.Near(1200.0f, slow.LiveRange, "scaled at level 1: 600 and 100 percent");
            Expect.Near(5.0f, slow.LiveCooldown, "half of 10");
            Expect.True(world.LearnSkill(hero.Handle, Slow), "and the second level");
            Expect.Near(1400.0f, slow.LiveRange, "scaled at level 2: 700 and 100 percent");
            Expect.Near(10.0f, slow.LiveCooldown, "half of 20");
        }

        /// <summary>
        /// An ability that is removed and comes back starts from its object data's numbers, as the game gives it back (seen
        /// 12-02), times the stats: a number the map set before goes with the ability, whether a stat was set or not, and
        /// whether Moonwell removed it or something it does not see did. A map's number set after the return is the new base,
        /// and an ability a morph keeps keeps the map's number.
        /// </summary>
        public static void RelearnedStartsFromData(FakeWorld world)
        {
            StatsSystem.Install();
            world.SetAbilityData(Fireball, 0, 8.0f, 30, 500.0f);
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            var fireball = unit.AddAbility(Fireball);
            fireball.LiveCooldown = 4.0f;
            fireball.LiveManaCost = 12;
            fireball.LiveRange = 1200.0f;
            Expect.True(unit.RemoveAbility(Fireball), "removed");
            unit.AddAbility(Fireball);
            Expect.Near(8.0f, fireball.LiveCooldown, "back with its data's cooldown, as in the game");
            unit.SetBase(Stat.CooldownReduction, 50.0f);
            unit.SetBase(Stat.ManaCostReduction, 50.0f);
            unit.SetBase(Stat.CastRange, 50.0f);
            Expect.Near(4.0f, fireball.LiveCooldown, "a stat set later works on the data's 8, not on the 4 the map set before the removal");
            Expect.Equal(15, fireball.LiveManaCost, "half of the data's 30, not of 12");
            Expect.Near(750.0f, fireball.LiveRange, "half again the data's 500, not 1200");

            fireball.LiveCooldown = 6.0f;
            Expect.Near(3.0f, fireball.LiveCooldown, "a map's number is the base again");
            unit.RemoveAbility(Fireball);
            unit.AddAbility(Fireball);
            Expect.Near(4.0f, fireball.LiveCooldown, "with a stat set, the ability comes back with the data's number, scaled");
            Expect.Equal(15, fireball.LiveManaCost, "the mana too");
            Expect.Near(750.0f, fireball.LiveRange, "and the range");

            fireball.LiveCooldown = 6.0f;
            world.RemoveAbility(unit.Handle, Fireball);
            world.AddAbility(unit.Handle, Fireball);
            Expect.Near(8.0f, fireball.LiveCooldown, "removed and added by the natives, which Moonwell does not see: the game's data, unscaled");
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            Expect.Near(6.0f, fireball.LiveCooldown, "the next scale finds the game's number changed and works on it: 25 percent off 8, not off 6");
            fireball.LiveCooldown = 10.0f;
            Expect.Near(7.5f, fireball.LiveCooldown, "a number the map sets then is the base, though the game's changed");
            world.RemoveAbility(unit.Handle, Fireball);
            world.AddAbility(unit.Handle, Fireball);
            fireball.LiveCooldown = 12.0f;
            Expect.Near(9.0f, fireball.LiveCooldown, "also when the last change the game saw came before a removal Moonwell did not see");

            var kept = unit.AddAbility(Slow);
            kept.LiveCooldown = 16.0f;
            world.Morph(unit.Handle);
            unit.SetBase(Stat.CooldownReduction, 50.0f);
            Expect.Near(8.0f, kept.LiveCooldown, "an ability added by AddAbility is permanent, so a morph keeps it and the map's 16 with it");
        }

        /// <summary>A hero's skill that the game takes away and the hero learns again starts from its data, scaled at the learning.</summary>
        public static void SkillRelearnedStartsFromData(FakeWorld world)
        {
            StatsSystem.Install();
            world.SetAbilityData(Slow, 0, 10.0f, 50, 600.0f);
            var hero = Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), slot: 0, hero: true))!;
            world.SetSkillPoints(hero.Handle, 2);
            hero.SetBase(Stat.CooldownReduction, 50.0f);
            Expect.True(world.LearnSkill(hero.Handle, Slow), "learned");
            var slow = hero.AbilityOf(Slow);
            slow.LiveCooldown = 4.0f;
            Expect.Near(2.0f, slow.LiveCooldown, "the map's number, halved");
            world.RemoveAbility(hero.Handle, Slow);
            Expect.True(world.LearnSkill(hero.Handle, Slow), "learned again after a removal by the native");
            Expect.Near(5.0f, slow.LiveCooldown, "half of the data's 10, not of the 4 set before");
        }

        /// <summary>A unit that never had one of the three stats is never walked: no sheet of stats, and its abilities keep their numbers when they change.</summary>
        public static void UnitWithoutStatsUntouched(FakeWorld world)
        {
            var unit = Caster(world);
            var slow = unit.AbilityOf(Slow);
            slow.Level = 2;
            unit.AddAbility(Fireball);
            Expect.True(unit.stats == null, "no sheet of stats was made");
            Expect.Near(20.0f, slow.LiveCooldown, "the cooldown is the game's own");
            Expect.Near(1.0f, slow.CooldownScale, "the scale was never set");
        }

        /// <summary>A unit made after a type's base of cast speed and cooldown reduction was set, with nothing else changed on it, has both from the start.</summary>
        public static void TypedBases(FakeWorld world)
        {
            StatsSystem.Install();
            var type = ObjectTypes.FourCC("h0tz");
            Stat.CooldownReduction.SetBase(type, 20.0f);
            Stat.CastSpeed.SetBase(type, 100.0f);
            var handle = world.NewUnit(type, slot: 0);
            world.SetCastPoint(handle, 0.5f);
            world.SetCastBackswing(handle, 1.0f);
            world.SetAbilityLevel(handle, Slow, 1);
            world.SetAbilityCooldown(handle, Slow, 0, 10.0f);
            var unit = Unit.Of(handle)!;
            Expect.Near(8.0f, unit.AbilityOf(Slow).LiveCooldown, "20 percent off 10, from the type's base alone");
            Expect.Near(0.25f, world.CastPointOf(handle), "the cast point halved");
            Expect.Near(0.5f, world.CastBackswingOf(handle), "and the backswing");
            var plain = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetAbilityLevel(plain.Handle, Slow, 1);
            world.SetAbilityCooldown(plain.Handle, Slow, 0, 10.0f);
            Expect.Near(10.0f, plain.AbilityOf(Slow).LiveCooldown, "a unit of another type is untouched");
            Expect.True(plain.stats == null, "with no sheet of stats");
        }

        /// <summary>Cast speed divides the unit's own cast point and backswing, and the own numbers come back exactly: up, further up, down to the least, and back.</summary>
        public static void CastSpeed(FakeWorld world)
        {
            StatsSystem.Install();
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            var other = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetCastPoint(unit.Handle, 0.5f);
            world.SetCastBackswing(unit.Handle, 1.0f);
            world.SetCastPoint(other.Handle, 0.3f);
            unit.SetBase(Stat.CastSpeed, 100.0f);
            Expect.Near(0.25f, world.CastPointOf(unit.Handle), "100 percent faster halves the cast point");
            Expect.Near(0.5f, world.CastBackswingOf(unit.Handle), "and the backswing");
            unit.SetBase(Stat.CastSpeed, 300.0f);
            Expect.Near(0.125f, world.CastPointOf(unit.Handle), "300 percent divides by 4, from the own number, not from the 0.25");
            Expect.Near(0.25f, world.CastBackswingOf(unit.Handle), "the same for the backswing");
            unit.SetBase(Stat.CastSpeed, -50.0f);
            Expect.Near(1.0f, world.CastPointOf(unit.Handle), "50 percent slower doubles it");
            Expect.Near(2.0f, world.CastBackswingOf(unit.Handle), "both");
            unit.SetBase(Stat.CastSpeed, -300.0f);
            Expect.Near(5.0f, world.CastPointOf(unit.Handle), "the least is -90: divided by 0.1");
            Expect.Near(10.0f, world.CastBackswingOf(unit.Handle), "both");
            unit.SetBase(Stat.CastSpeed, 0.0f);
            Expect.Near(0.5f, world.CastPointOf(unit.Handle), "back to the unit's own cast point");
            Expect.Near(1.0f, world.CastBackswingOf(unit.Handle), "and its own backswing");
            Expect.Near(0.3f, world.CastPointOf(other.Handle), "another unit was not touched");
            unit.SetBase(Stat.CastSpeed, 100.0f);
            Expect.Near(0.25f, world.CastPointOf(unit.Handle), "and it can go again");
        }

        private static Stat? castBoost;

        private static Stat? rangeCap;

        /// <summary>
        /// A unit made after a stat of the package got a formula or a cap that gives it a number from the start has it put on its abilities as it comes in, though no type has a base for any of the six
        /// stats: a cast speed from a formula, a cooldown reduction from a formula, a cast range held down by a cap. A unit the formula gives nothing is untouched, with no sheet of stats.
        /// </summary>
        public static void FormulaOrCapFromTheStart(FakeWorld world)
        {
            StatsSystem.Install();
            // The stats made once, as their names are taken; the links given again when they are gone: on .NET each reset puts
            // the ready-made stats back as made (FakeWorld.Install), and in Lua they keep them for the cases after.
            castBoost ??= new Stat("Review cast boost");
            rangeCap ??= new Stat("Review range cap", 1000.0f);
            if (!Stat.CastSpeed.HasFormulas)
            {
                Stat.CastSpeed.From(castBoost, 1.0f);
                Stat.CooldownReduction.From(castBoost, 0.2f);
                Stat.CastRange.CappedBy(rangeCap);
            }

            var type = ObjectTypes.FourCC("h0fm");
            castBoost.SetBase(type, 100.0f);
            rangeCap.SetBase(type, -50.0f);
            var handle = world.NewUnit(type, slot: 0);
            world.SetCastPoint(handle, 0.5f);
            world.SetCastBackswing(handle, 1.0f);
            world.SetLevelCount(Slow, 3);
            world.SetAbilityLevel(handle, Slow, 1);
            world.SetAbilityCooldown(handle, Slow, 0, 10.0f);
            world.SetAbilityRange(handle, Slow, 0, 600.0f);
            var unit = Unit.Of(handle)!;
            Expect.Near(0.25f, world.CastPointOf(handle), "the cast point halved by a cast speed of 100 from a formula");
            Expect.Near(0.5f, world.CastBackswingOf(handle), "and the backswing");
            Expect.Near(8.0f, unit.AbilityOf(Slow).LiveCooldown, "20 percent off 10 from a formula");
            Expect.Near(300.0f, unit.AbilityOf(Slow).LiveRange, "a cast range of -50 from a cap: half of 600");
            Expect.True(unit.stats == null, "with no sheet of stats");
            var plain = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
            world.SetAbilityLevel(plain.Handle, Slow, 1);
            world.SetAbilityCooldown(plain.Handle, Slow, 0, 10.0f);
            Expect.Near(10.0f, plain.AbilityOf(Slow).LiveCooldown, "a unit the formula gives nothing is untouched");
            Expect.True(plain.stats == null, "with no sheet of stats");
        }

        private static readonly int ItemSpell = ObjectTypes.FourCC("Aits");
        private static readonly int Charm = ObjectTypes.FourCC("I0ch");

        /// <summary>A charm: an item of a type that gives ItemSpell, with two levels (cooldown 10 and 20, mana cost 50 and 80, cast range 600 and 700); the package installed. Each call makes another charm.</summary>
        private static item NewCharm(FakeWorld world)
        {
            StatsSystem.Install();
            world.SetItemAbilityData(Charm, ItemSpell, 0, 10.0f, 50, 600.0f);
            world.SetItemAbilityData(Charm, ItemSpell, 1, 20.0f, 80, 700.0f);
            return world.NewItem(Charm);
        }

        private static Unit NewBearer(FakeWorld world)
        {
            StatsSystem.Install();
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0))!;
        }

        /// <summary>An item's ability is the item's own instance: picked up by a unit with the three stats, every level of it has the unit's scales, at once, and the unit's own call on the ability reaches the instance and reads the same.</summary>
        public static void ItemAbilityScaledOnPickUp(FakeWorld world)
        {
            var unit = NewBearer(world);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            unit.SetBase(Stat.ManaCostReduction, 20.0f);
            unit.SetBase(Stat.CastRange, 50.0f);
            var charm = NewCharm(world);
            Expect.True(world.GiveItem(unit.Handle, charm), "picked up");
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "25 percent off 10");
            Expect.Equal(40, world.ItemAbilityManaCost(charm, ItemSpell, 0), "20 percent off 50");
            Expect.Near(900.0f, world.ItemAbilityRange(charm, ItemSpell, 0), "50 percent more than 600");
            Expect.Near(15.0f, world.ItemAbilityCooldown(charm, ItemSpell, 1), "the second level too: 25 percent off 20");
            Expect.Equal(64, world.ItemAbilityManaCost(charm, ItemSpell, 1), "20 percent off 80");
            Expect.Near(1050.0f, world.ItemAbilityRange(charm, ItemSpell, 1), "50 percent more than 700");
            var spell = unit.AbilityOf(ItemSpell);
            Expect.Near(7.5f, spell.LiveCooldown, "the unit's own call reaches the item's instance, scaled once");
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "a set again does not compound");
        }

        /// <summary>A drop gives the item's own numbers back, so the next carrier's stats work on them: no stats reads the own numbers, stats read own times its scale, never the first carrier's scale on top.</summary>
        public static void ItemAbilityGivenBackAtDrop(FakeWorld world)
        {
            var first = NewBearer(world);
            var second = NewBearer(world);
            var plain = NewBearer(world);
            first.SetBase(Stat.CooldownReduction, 25.0f);
            second.SetBase(Stat.CooldownReduction, 50.0f);
            var charm = NewCharm(world);
            world.GiveItem(first.Handle, charm);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the first carrier's scale");
            world.GiveItem(second.Handle, charm);
            Expect.Near(5.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the second works on the item's own 10, not on the 7.5");
            world.DropItem(second.Handle, charm);
            world.GiveItem(plain.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "a carrier with no stats reads the own number");
            Expect.Near(20.0f, world.ItemAbilityCooldown(charm, ItemSpell, 1), "at the second level too");
            Expect.Equal(80, world.ItemAbilityManaCost(charm, ItemSpell, 1), "and the mana cost");
            Expect.Near(700.0f, world.ItemAbilityRange(charm, ItemSpell, 1), "and the range");
            world.GiveItem(first.Handle, charm);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "and the first has it again at its own scale");
        }

        /// <summary>Two of one item on a unit are two instances: each is scaled, a stat change scales both, and a drop gives back the own numbers of the one dropped only.</summary>
        public static void TwoOfOneItemEachScaled(FakeWorld world)
        {
            var unit = NewBearer(world);
            var plain = NewBearer(world);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            var one = NewCharm(world);
            var two = NewCharm(world);
            world.GiveItem(unit.Handle, one);
            world.GiveItem(unit.Handle, two);
            Expect.Near(7.5f, world.ItemAbilityCooldown(one, ItemSpell, 0), "the first is scaled");
            Expect.Near(7.5f, world.ItemAbilityCooldown(two, ItemSpell, 0), "and the second");
            var ids = world.AbilityIdsOf(unit.Handle);
            Expect.Equal(2, ids.Count, "the unit's list has the ability twice");
            unit.SetBase(Stat.CooldownReduction, 50.0f);
            Expect.Near(5.0f, world.ItemAbilityCooldown(one, ItemSpell, 0), "a stat change scales the first, from its own number");
            Expect.Near(5.0f, world.ItemAbilityCooldown(two, ItemSpell, 0), "and the second");
            world.GiveItem(plain.Handle, one);
            Expect.Near(10.0f, world.ItemAbilityCooldown(one, ItemSpell, 0), "the one dropped has its own number back");
            world.Advance(0.1f);
            Expect.Near(5.0f, world.ItemAbilityCooldown(two, ItemSpell, 0), "the one still carried keeps its scale");
        }

        /// <summary>A stat change while the item is carried scales its instance from its own number, back to the own number when the stats return to no change, and again when they come back.</summary>
        public static void ItemAbilityFollowsStatChanges(FakeWorld world)
        {
            var unit = NewBearer(world);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            var charm = NewCharm(world);
            world.GiveItem(unit.Handle, charm);
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "40 percent works on the own 10");
            unit.SetBase(Stat.ManaCostReduction, 50.0f);
            Expect.Equal(25, world.ItemAbilityManaCost(charm, ItemSpell, 0), "half of 50");
            unit.SetBase(Stat.CooldownReduction, 0.0f);
            unit.SetBase(Stat.ManaCostReduction, 0.0f);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "no change gives the own cooldown back");
            Expect.Equal(50, world.ItemAbilityManaCost(charm, ItemSpell, 0), "and the own mana cost");
            unit.SetBase(Stat.CooldownReduction, 20.0f);
            Expect.Near(8.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "and a new change scales it again");
        }

        /// <summary>An item carried before the stats changed, or before the package ran, is unscaled until the first change, which takes it in; a unit with no stats that picks one up leaves its numbers alone.</summary>
        public static void ItemHeldBeforeTheStats(FakeWorld world)
        {
            var unit = NewBearer(world);
            var plain = NewBearer(world);
            var charm = NewCharm(world);
            world.GiveItem(unit.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "a unit with no stats leaves the item's numbers");
            Expect.True(unit.stats == null, "and made no sheet of stats");
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the change scales the item it already carried");
            world.GiveItem(plain.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "and the drop gives the own number back");
        }

        /// <summary>A unit that has the ability by code too: the item's instance is the one its own calls reach while the item is carried, so the package scales the instance of the item and leaves the unit's own alone, and puts it again a moment after the drop, at the stats then.</summary>
        public static void ItemAbilityCoveringTheUnitsOwn(FakeWorld world)
        {
            var unit = NewBearer(world);
            var plain = NewBearer(world);
            world.SetAbilityData(ItemSpell, 0, 8.0f, 30, 500.0f);
            unit.SetBase(Stat.CooldownReduction, 50.0f);
            var own = unit.AddAbility(ItemSpell);
            Expect.Near(4.0f, own.LiveCooldown, "the unit's own: half of 8");
            var charm = NewCharm(world);
            world.GiveItem(unit.Handle, charm);
            Expect.Near(5.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the item's instance: half of 10");
            Expect.Near(5.0f, own.LiveCooldown, "the unit's calls reach the item's instance while it is carried");
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "a change scales the item's instance from its own 10");
            Expect.Near(7.5f, own.LiveCooldown, "and not the instance of the unit's own, which the calls do not reach");
            world.GiveItem(plain.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the item has its own number back");
            Expect.Near(4.0f, own.LiveCooldown, "the unit's own instance was not touched while the item covered it");
            world.Advance(0.1f);
            Expect.Near(6.0f, own.LiveCooldown, "a moment after the drop it is put again: 25 percent off its own 8");
        }

        /// <summary>An item worn in the 3.0 equipment slots is scaled from its own numbers once: a change of the stats does not scale the scaled number again, for one worn before the stats were set too.</summary>
        public static void ItemAbilityWornScaledOnce(FakeWorld world)
        {
            var unit = NewBearer(world);
            var late = NewBearer(world);
            world.BagSizes[unit.Handle] = 30;
            world.SetAbilityLevel(unit.Handle, ObjectTypes.FourCC("AEqu"), 1);
            world.BagSizes[late.Handle] = 30;
            world.SetAbilityLevel(late.Handle, ObjectTypes.FourCC("AEqu"), 1);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            var charm = NewCharm(world);
            world.EquipItem(unit.Handle, charm);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "scaled as it is put on");
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "40 percent off the item's own 10, not off the 7.5");
            Expect.Near(6.0f, unit.AbilityOf(ItemSpell).LiveCooldown, "and the unit's own call reads the same");
            var other = NewCharm(world);
            world.EquipItem(late.Handle, other);
            late.SetBase(Stat.CooldownReduction, 25.0f);
            Expect.Near(7.5f, world.ItemAbilityCooldown(other, ItemSpell, 0), "one worn before the stats");
            late.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, world.ItemAbilityCooldown(other, ItemSpell, 0), "and again from its own number");
        }

        /// <summary>An item that gave its carrier no ability in one place (the bag here, as an equipment item there) is asked again once it has moved: put on, it is scaled, and so is the next carrier's.</summary>
        public static void ItemAbilityAskedAgainAfterAMove(FakeWorld world)
        {
            var unit = NewBearer(world);
            var next = NewBearer(world);
            world.BagSizes[unit.Handle] = 30;
            world.SetAbilityLevel(unit.Handle, ObjectTypes.FourCC("AEqu"), 1);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            next.SetBase(Stat.CooldownReduction, 50.0f);
            var charm = NewCharm(world);
            world.EquipItem(unit.Handle, charm);
            world.UnequipItem(unit.Handle, charm);
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            world.EquipItem(unit.Handle, charm);
            Expect.Near(6.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "put on again, it is scaled");
            world.UnequipItem(unit.Handle, charm);
            world.DropItem(unit.Handle, charm);
            world.GiveItem(next.Handle, charm);
            Expect.Near(5.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the next carrier works on the item's own 10");
        }

        /// <summary>An item taken off by hand fires no drop, so its instance is out of reach with the scale still on it: its own numbers are kept, and the next carrier, with stats or none, works on them.</summary>
        public static void ItemAbilityTakenOffByHand(FakeWorld world)
        {
            var unit = NewBearer(world);
            var plain = NewBearer(world);
            world.BagSizes[unit.Handle] = 30;
            world.SetAbilityLevel(unit.Handle, ObjectTypes.FourCC("AEqu"), 1);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            var charm = NewCharm(world);
            world.EquipItem(unit.Handle, charm);
            world.UnequipByHand(unit.Handle, charm);
            world.EquipByHand(unit.Handle, charm);
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "put on by hand again, scaled once");
            world.UnequipByHand(unit.Handle, charm);
            world.DropItem(unit.Handle, charm);
            world.GiveItem(plain.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "a carrier with no stats gets the item's own number back");
        }

        /// <summary>A consumable in the bag keeps its instance, which the unit's own call reaches: it is scaled once there, follows a stat change, and the next carrier works on its own number.</summary>
        public static void ItemAbilityConsumableInBag(FakeWorld world)
        {
            var unit = NewBearer(world);
            var next = NewBearer(world);
            world.BagSizes[unit.Handle] = 30;
            world.SetAbilityLevel(unit.Handle, ObjectTypes.FourCC("AEqu"), 1);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            world.ConsumableTypes.Add(Charm);
            var charm = NewCharm(world);
            world.PutInBag(unit.Handle, charm);
            Expect.True(world.ItemHasAbility(charm, ItemSpell), "an instance in the bag");
            Expect.Near(7.5f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "scaled as it goes in");
            Expect.Near(7.5f, unit.AbilityOf(ItemSpell).LiveCooldown, "and the unit's own call reads the same");
            unit.SetBase(Stat.CooldownReduction, 40.0f);
            Expect.Near(6.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "from its own number at a stat change");
            world.DropItem(unit.Handle, charm);
            world.GiveItem(next.Handle, charm);
            Expect.Near(10.0f, world.ItemAbilityCooldown(charm, ItemSpell, 0), "the next carrier reads its own number");
        }

        /// <summary>An item removed while carried leaves nothing behind: its drop gives nothing back to a gone instance, and the unit's next change walks on.</summary>
        public static void ItemAbilityRemovedWhileCarried(FakeWorld world)
        {
            var unit = NewBearer(world);
            unit.SetBase(Stat.CooldownReduction, 25.0f);
            var charm = NewCharm(world);
            world.GiveItem(unit.Handle, charm);
            world.DeleteItem(charm);
            world.Advance(0.1f);
            unit.SetBase(Stat.CooldownReduction, 10.0f);
            Expect.Equal(0, world.AbilityIdsOf(unit.Handle).Count, "the unit has no ability from the item");
            Expect.Equal(0, world.AbilityLevel(unit.Handle, ItemSpell), "and no level of it");
        }
    }
}
