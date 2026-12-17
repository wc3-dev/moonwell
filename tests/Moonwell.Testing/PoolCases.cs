namespace Moonwell.Testing
{
    /// <summary>Cases for the unit pool (decision 220): a unit of a pooled type that ends is kept hidden and given out again by Unit.Create, as a new object.</summary>
    public static class PoolCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        /// <summary>A removed unit of a pooled type is put away, not removed, and the next Unit.Create of its type gives it out with its new owner, place and facing, its life as made, shown, as a new object.</summary>
        public static void KeptAndGivenOut(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance);
            var handle = first.Handle;
            var made = first.Life;
            first.Life = 1.0f;
            first.Remove();

            Expect.Equal(1, world.PutAwayUnits.Count, "put away");
            Expect.Equal(false, world.RemovedUnits.Contains(handle), "not removed");
            Expect.Equal(true, world.IsHidden(handle), "hidden");
            Expect.Equal(true, first.HasEnded, "the old object ended");
            Expect.Same(null, Unit.Of(handle), "no object while kept");

            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance, 90.0f);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(false, first == second, "as a new object");
            Expect.Same(Player.Get(1), second.Owner, "its new owner");
            Expect.Equal(true, second.X == 30.0f && second.Y == 40.0f, "its new place");
            Expect.Equal(true, second.Life == made, "its life as made");
            Expect.Equal(false, world.IsHidden(handle), "shown");
            Expect.Same(second, Unit.Of(handle), "the handle's object");

            var third = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            Expect.Equal(false, third.Handle == handle, "none kept: a new unit made");
        }

        /// <summary>A kept unit comes out with its type's maximum life and maximum mana, and its life and mana as made, also when the last life lowered the maximums below them; a scale code set is put back to what an unset one reads.</summary>
        public static void LimitsAndScaleReset(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance);
            var handle = first.Handle;
            var life = first.Life;
            var mana = first.Mana;
            var maxLife = first.MaxLife;
            var maxMana = first.MaxMana;
            first.MaxLife = 100.0f;
            first.MaxMana = 5.0f;
            first.Scale = 1.6f;
            first.Remove();

            var calls = world.ScaleCalls;
            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(calls + 1, world.ScaleCalls, "the scale put back once");
            Expect.Near(maxLife, second.MaxLife, "maximum life as made");
            Expect.Near(maxMana, second.MaxMana, "maximum mana as made");
            Expect.Near(life, second.Life, "life as made, not cut by the old maximum");
            Expect.Near(mana, second.Mana, "mana as made, not cut by the old maximum");
            Expect.Near(second.Scale, world.ScaleOf(handle), "scale as an unset one reads");
        }

        /// <summary>A kept unit whose scale code only read, never set, is given out with no scale call: the game's own scale is left as the unit had it. (The fake makes a unit with no data, so a unit given out reads life 0 and is dead there; one reuse is all a case can check.)</summary>
        public static void UntouchedScaleNotCalled(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance);
            var handle = first.Handle;
            Expect.Equal(true, first.Scale > 0.0f, "the scale read");
            first.Remove();

            var calls = world.ScaleCalls;
            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(calls, world.ScaleCalls, "no scale call for a unit whose scale was only read");
        }

        /// <summary>A kept unit has its 3.0 equipped and bag items removed, and none is on the unit given out again.</summary>
        public static void GearRemoved(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance);
            var handle = first.Handle;
            world.SetAbilityLevel(handle, ObjectTypes.FourCC("AEqu"), 1);
            world.BagSizes[handle] = 30;
            var worn = Item.Of(world.NewItem(ObjectTypes.FourCC("ebtf")))!;
            var bagged = Item.Of(world.NewItem(ObjectTypes.FourCC("ebtf")))!;
            Expect.Equal(true, first.Equip(worn), "equipped");
            world.PutInBag(handle, bagged.Handle);
            first.Remove();

            Expect.Equal(1, world.PutAwayUnits.Count, "put away");
            Expect.Equal(true, worn.IsGone, "the equipped item removed");
            Expect.Equal(true, bagged.IsGone, "the bag item removed");
            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(0, second.Equipped.Count, "nothing equipped");
            Expect.Equal(0, second.Bag.Count, "nothing in the bag");
        }

        /// <summary>A dead unit, a unit of a type not pooled, and a scope's unit when nothing is kept are removed as before.</summary>
        public static void NotKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var dead = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            dead.Kill();
            dead.Remove();
            var other = Unit.Create(ObjectTypes.FourCC("hkni"), Player.Get(0), 0.0f, 0.0f, Game.Instance);
            other.Remove();

            Expect.Equal(0, world.PutAwayUnits.Count, "nothing put away");
            Expect.Equal(true, world.RemovedUnits.Contains(dead.Handle), "the dead one removed");
            Expect.Equal(true, world.RemovedUnits.Contains(other.Handle), "the other type removed");
        }

        /// <summary>A summoned unit of a pooled type, and one given a timed life, are removed when they end, not kept: the game cannot take "summoned" or the timed life off a unit, so a kept one would be given out as a summon that dies.</summary>
        public static void SummonedNotKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var plain = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var summoner = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hkni"), slot: 0))!;
            var summoned = summoner.Summon(Footman, 0.0f, 0.0f, 30.0f, Game.Instance);
            var timed = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            timed.Expire(30.0f);
            summoned.End();
            timed.End();

            Expect.Equal(0, world.PutAwayUnits.Count, "nothing put away");
            Expect.Equal(true, world.RemovedUnits.Contains(summoned.Handle), "the summon removed");
            Expect.Equal(true, world.RemovedUnits.Contains(timed.Handle), "the unit with a timed life removed");

            plain.End();
            Expect.Same(plain.Handle, world.PutAwayUnits[0], "a plain unit of the type is still kept");
        }

        /// <summary>A unit of a pooled type that has morphed into a type not pooled is removed, not kept: given out again it would not be of the pooled type (decision 274).</summary>
        public static void MorphedNotKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            world.MorphUnit(unit.Handle, ObjectTypes.FourCC("hkni"));
            unit.Remove();

            Expect.Equal(0, world.PutAwayUnits.Count, "nothing put away");
            Expect.Equal(true, world.RemovedUnits.Contains(unit.Handle), "the morphed one removed");
        }

        /// <summary>A unit kept when its scope ends: the pool keeps what a scope ends, not only Remove.</summary>
        public static void ScopeEnds(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var wave = new TestScope("wave", new System.Collections.Generic.List<string>());
            Game.Instance.Adopt(wave);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, wave);
            wave.End();

            Expect.Same(unit.Handle, world.PutAwayUnits[0], "kept when its scope ended");
        }

        private static readonly int Marker = ObjectTypes.FourCC("AHhb");

        /// <summary>An ability code gave a unit is taken off when the unit is kept, so the unit given out has none; a unit code changed nothing on makes no ability call.</summary>
        public static void AddedAbilityTakenOff(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var knight = ObjectTypes.FourCC("hkni");
            ObjectTypes.Pooled(knight);
            var plain = Unit.Create(knight, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            plain.Remove();
            Expect.Equal(1, world.PutAwayUnits.Count, "a unit nothing changed on is kept");
            Expect.Equal(0, CountCalls(world, "remove "), "no ability call for a unit nothing changed on");

            var first = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = first.Handle;
            first.AddAbility(Marker);
            Expect.Equal(true, world.AbilityLevel(handle, Marker) > 0, "the ability given");
            first.Remove();

            Expect.Equal(2, world.PutAwayUnits.Count, "kept");
            Expect.Equal(0, world.AbilityLevel(handle, Marker), "the ability taken off");
            var second = Unit.Create(Footman, Player.Get(1), 0.0f, 0.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(false, second.HasAbility(Marker), "no ability on the unit given out");
        }

        /// <summary>An ability of the unit's type whose level code changed is put back to its first level; a started cooldown is ended (BlzEndUnitAbilityCooldown).</summary>
        public static void AbilityLevelAndCooldownPutBack(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            world.SetLevelCount(Marker, 3);
            var first = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = first.Handle;
            world.SetAbilityLevel(handle, Marker, 1);
            var ability = first.AbilityOf(Marker);
            ability.Level = 3;
            ability.StartCooldown(30.0f);
            Expect.Equal(3, world.AbilityLevel(handle, Marker), "the level set");
            Expect.Equal(true, world.AbilityCooldownLeft(handle, Marker) > 0.0f, "cooling");
            first.Remove();

            Expect.Equal(1, world.PutAwayUnits.Count, "kept");
            Expect.Equal(1, world.AbilityLevel(handle, Marker), "the level put back");
            Expect.Equal(true, world.AbilityCooldownLeft(handle, Marker) <= 0.0f, "the cooldown ended");
        }

        /// <summary>The numbers of a unit that code changed (base damage, move speed, acquisition range, attack range, pause, fly height) are put back to what they were before the first change.</summary>
        public static void NumbersPutBack(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = first.Handle;
            world.SetBaseDamage(handle, 12, 0);
            world.SetMoveSpeed(handle, 300.0f);
            world.SetAcquireRange(handle, 500.0f);
            world.AddAttackRange(handle, 90.0f);
            var range = world.AttackRangeOf(handle);
            first.Weapon(0).BaseDamage = 40;
            first.Weapon(0).BaseDamage = 41;
            first.MoveSpeed = 200.0f;
            first.AcquireRange = 800.0f;
            first.Weapon(0).Range = 700.0f;
            first.IsPaused = true;
            first.IsInvulnerable = true;
            first.SetFlyHeight(300.0f);
            Expect.Equal(41, world.BaseDamageOf(handle, 0), "the damage set");
            first.Remove();

            Expect.Equal(1, world.PutAwayUnits.Count, "kept");
            Expect.Equal(12, world.BaseDamageOf(handle, 0), "base damage as before the first change");
            Expect.Near(300.0f, world.MoveSpeedOf(handle), "move speed put back");
            Expect.Near(500.0f, world.AcquireRangeOf(handle), "acquisition range put back");
            Expect.Near(range, world.AttackRangeOf(handle), "attack range put back");
            Expect.Equal(false, world.IsPausedUnit(handle), "not paused");
            Expect.Equal(false, world.IsInvulnerable(handle), "not invulnerable");
            Expect.Near(world.DefaultFlyHeightOf(handle), world.FlyHeightOf(handle), "fly height put back");
        }

        /// <summary>A unit given out takes its owner with the owner's colour, which puts back a team colour code set.</summary>
        public static void TeamColourGoesWithOwner(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = first.Handle;
            first.SetTeamColor(PlayerColor.Blue);
            first.Remove();
            var second = Unit.Create(Footman, Player.Get(1), 0.0f, 0.0f, Game.Instance);

            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(true, world.UnitCalls.Contains("owner 1 True"), "given to its owner with the colour change");
        }

        /// <summary>A member whose change the pool cannot put back marks the unit, and a marked unit is removed when it ends: nothing is kept.</summary>
        public static void MarkedUnitsNotKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var changes = new System.Collections.Generic.Dictionary<string, System.Action<Unit>>
            {
                ["armor"] = unit => unit.LiveArmor = 5.0f,
                ["defense type"] = unit => unit.LiveDefenseType = DefenseType.Large,
                ["tint"] = unit => unit.Tint(255, 0, 0),
                ["animation speed"] = unit => unit.AnimationSpeed = 2.0f,
                ["animation tag"] = unit => unit.AddAnimationTag("defend"),
                ["kind"] = unit => unit.AddKind(UnitKind.Worker),
                ["resources"] = unit => unit.Resources = 10,
                ["cargo capacity"] = unit => unit.CargoCapacity = 4,
                ["name"] = unit => unit.Name = "Renamed",
                ["explodes"] = unit => unit.Explodes = true,
                ["dice"] = unit => unit.Weapon(0).DiceCount = 2,
                ["weapon cooldown"] = unit => unit.Weapon(0).Cooldown = 2.0f,
                ["attack enabled"] = unit => unit.Weapon(0).Enabled = false,
                ["selected by code"] = unit => Player.Get(0).Select(unit),
                ["removed own ability"] = unit =>
                {
                    world.SetAbilityLevel(unit.Handle, Marker, 1);
                    unit.RemoveAbility(Marker);
                },
                ["number of own ability"] = unit =>
                {
                    world.SetAbilityLevel(unit.Handle, Marker, 1);
                    unit.AbilityOf(Marker).LiveCooldown = 1.0f;
                },
                ["move speed outside 150 to 400"] = unit =>
                {
                    world.MinMoveSpeed = 50.0f;
                    world.SetMoveSpeed(unit.Handle, 100.0f);
                    unit.MoveSpeed = 200.0f;
                },
                ["own ability disabled"] = unit =>
                {
                    world.SetAbilityLevel(unit.Handle, Marker, 1);
                    unit.AbilityOf(Marker).Disable();
                },
                ["own ability permanent"] = unit =>
                {
                    world.SetAbilityLevel(unit.Handle, Marker, 1);
                    unit.AbilityOf(Marker).Permanent = true;
                },
            };

            foreach (var pair in changes)
            {
                var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
                var handle = unit.Handle;
                pair.Value(unit);
                unit.Remove();
                Expect.Equal(true, world.RemovedUnits.Contains(handle), pair.Key + ": removed, not kept");
            }

            Expect.Equal(0, world.PutAwayUnits.Count, "nothing kept");
            var plain = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            plain.Remove();
            Expect.Same(plain.Handle, world.PutAwayUnits[0], "a unit nothing changed on is kept");
        }

        /// <summary>An ability code gave and then took off leaves nothing to put back, and a unit that was given one and lost it is kept.</summary>
        public static void AddedThenRemovedKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            unit.AddAbility(Marker);
            unit.RemoveAbility(Marker);
            unit.Remove();
            Expect.Same(unit.Handle, world.PutAwayUnits[0], "kept");
        }

        /// <summary>A modifier on the move speed that ended before the unit did (a slow that ran out) leaves nothing: the unit is kept and has its speed.</summary>
        public static void SlowThatRanOutKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = unit.Handle;
            world.SetMoveSpeed(handle, 300.0f);
            var slow = new TestScope("slow", new System.Collections.Generic.List<string>());
            Game.Instance.Adopt(slow);
            unit.Modify(Stat.MoveSpeed, -100.0f, slow);
            Expect.Near(200.0f, world.MoveSpeedOf(handle), "slowed");
            slow.End();
            Expect.Near(300.0f, world.MoveSpeedOf(handle), "the slow over");
            unit.Remove();

            Expect.Same(handle, world.PutAwayUnits[0], "kept: a sheet that held a modifier does not keep the unit out");
            Expect.Near(300.0f, world.MoveSpeedOf(handle), "its speed as before");
        }

        /// <summary>A modifier still on when the unit ends, held by a scope that lives on, is ended with the unit: the number is put back and the unit kept.</summary>
        public static void SlowStillOnKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = unit.Handle;
            world.SetMoveSpeed(handle, 300.0f);
            var other = new TestScope("other", new System.Collections.Generic.List<string>());
            Game.Instance.Adopt(other);
            var slow = unit.Modify(Stat.MoveSpeed, -100.0f, other);
            unit.Modify(Stat.MaxLife, 50.0f, other);
            Expect.Near(200.0f, world.MoveSpeedOf(handle), "slowed");
            unit.Remove();

            Expect.Same(handle, world.PutAwayUnits[0], "kept");
            Expect.Equal(true, slow.HasEnded, "the modifier ended with the unit");
            Expect.Near(300.0f, world.MoveSpeedOf(handle), "the speed put back");
            Expect.Equal(true, other.HasEnded == false, "the scope that held it lives on");
        }

        /// <summary>A class or type with a base for a game stat comes in with a sheet: the unit is kept, and given out it has the base put again as a new one has.</summary>
        public static void TypedBaseKept(FakeWorld world)
        {
            // A type of its own: in Lua a stat's base for a type stays for the cases after.
            var peasant = ObjectTypes.FourCC("hpea");
            ObjectTypes.Pooled(peasant);
            Stat.MaxMana.SetBase(peasant, 400.0f);
            var unit = Unit.Create(peasant, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = unit.Handle;
            Expect.Near(400.0f, world.MaxManaOf(handle), "the type's base put");
            unit.Modify(Stat.MaxMana, 100.0f, Game.Instance);
            Expect.Near(500.0f, world.MaxManaOf(handle), "with a modifier");
            unit.Remove();

            Expect.Same(handle, world.PutAwayUnits[0], "kept");
            Expect.Near(400.0f, world.MaxManaOf(handle), "the base, no modifier");
            var second = Unit.Create(peasant, Player.Get(1), 0.0f, 0.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "given out again");
            Expect.Near(400.0f, world.MaxManaOf(handle), "the base put again");
        }

        /// <summary>A base the unit set itself on a game stat is put back to the number before the set; a unit whose number had a buff or an item in it is not kept.</summary>
        public static void OwnBaseWrittenBack(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = unit.Handle;
            world.SetMoveSpeed(handle, 300.0f);
            unit.SetBase(Stat.MoveSpeed, 220.0f);
            unit.Modify(Stat.MoveSpeed, 10.0f, Game.Instance);
            Expect.Near(230.0f, world.MoveSpeedOf(handle), "owned base and a modifier");
            unit.Remove();

            Expect.Same(handle, world.PutAwayUnits[0], "kept");
            Expect.Near(300.0f, world.MoveSpeedOf(handle), "the number before the first set");

            var rifleman = ObjectTypes.FourCC("hrif");
            ObjectTypes.Pooled(rifleman);
            var other = Unit.Create(rifleman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            world.GameBuffs.Give(other.Handle, ObjectTypes.FourCC("BPSE"), 5.0f);
            other.SetBase(Stat.MoveSpeed, 220.0f);
            other.Remove();
            Expect.Equal(true, world.RemovedUnits.Contains(other.Handle), "a number read with a game buff on is not put back: removed");
        }

        /// <summary>A modifier on a stat that writes the unit's ability numbers marks the unit: they are not undone when the unit ends.</summary>
        public static void AbilityNumberStatsNotKept(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            unit.Modify(Stat.CastSpeed, 20.0f, Game.Instance);
            unit.Remove();

            Expect.Equal(true, world.RemovedUnits.Contains(unit.Handle), "removed, not kept");
        }

        /// <summary>A first number read with an item in an equipment slot is not the unit's own, so a unit that set its speed then is not kept; a unit that wears nothing is.</summary>
        public static void WornItemNotClean(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var worn = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            world.SetAbilityLevel(worn.Handle, ObjectTypes.FourCC("AEqu"), 1);
            world.BagSizes[worn.Handle] = 30;
            world.SetMoveSpeed(worn.Handle, 300.0f);
            Expect.Equal(true, worn.Equip(Item.Of(world.NewItem(ObjectTypes.FourCC("ebtf")))!), "equipped");
            worn.MoveSpeed = 200.0f;
            worn.Remove();
            Expect.Equal(true, world.RemovedUnits.Contains(worn.Handle), "removed, not kept: the read had the item in it");

            var bare = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            world.SetAbilityLevel(bare.Handle, ObjectTypes.FourCC("AEqu"), 1);
            world.SetMoveSpeed(bare.Handle, 300.0f);
            bare.MoveSpeed = 200.0f;
            bare.Remove();
            Expect.Same(bare.Handle, world.PutAwayUnits[0], "kept with the slots empty");
            Expect.Near(300.0f, world.MoveSpeedOf(bare.Handle), "its speed put back");
        }

        /// <summary>Modifiers and bases on several stats of one unit are ended and written back in the order the stats were first used, which is the same on every machine (the sheet keeps them in an OrderedMap, not a Dictionary: in Lua that is walked in the order of its keys' hashes).</summary>
        public static void StatsReleasedInOrderOfUse(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var unit = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = unit.Handle;
            world.SetMoveSpeed(handle, 300.0f);
            unit.Modify(Stat.MaxMana, 10.0f, Game.Instance);
            unit.Modify(Stat.MoveSpeed, 10.0f, Game.Instance);
            unit.Modify(Stat.Armor, 1.0f, Game.Instance);
            unit.Modify(Stat.MaxLife, 10.0f, Game.Instance);
            unit.SetBase(Stat.Armor, 5.0f);
            unit.SetBase(Stat.MaxLife, 500.0f);
            unit.SetBase(Stat.MaxMana, 100.0f);
            unit.SetBase(Stat.MoveSpeed, 250.0f);
            world.StatCalls.Clear();
            unit.Remove();

            Expect.Same(handle, world.PutAwayUnits[0], "kept");
            var calls = world.StatCalls;
            var first = new System.Collections.Generic.List<string>();
            var last = new System.Collections.Generic.List<string>();
            for (var i = 0; i < calls.Count; i++)
            {
                if (!first.Contains(calls[i]))
                {
                    first.Add(calls[i]);
                }

                last.Remove(calls[i]);
                last.Add(calls[i]);
            }

            Expect.Equal("mana speed armor life", string.Join(" ", first), "modifiers ended in the order of their first use");
            Expect.Equal("armor life mana speed", string.Join(" ", last), "numbers written back in the order of the bases: " + string.Join(" ", calls));
        }

        /// <summary>A unit whose Scale code set is given the scale the game reads for its type on this machine (Classic's 1.0 where the data's is 0.8), not the data's: the world sets it in one call. An unset Scale on the unit given out still reads the data's, the same on every machine.</summary>
        public static void ScaleIsTheMachinesOwn(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            world.SetTypeValue(Footman, "usca", 0.8f);
            world.SetMachineScale(Footman, 1.0f);
            var first = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var handle = first.Handle;
            first.Scale = 1.6f;
            Expect.Near(1.6f, world.ScaleOf(handle), "the scale set");
            first.Remove();

            var second = Unit.Create(Footman, Player.Get(1), 0.0f, 0.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Near(1.0f, world.ScaleOf(handle), "the machine's own scale put back, as an untouched unit has");
            Expect.Near(0.8f, second.Scale, "an unset Scale reads the data's, the same on every machine");
        }

        /// <summary>A pooled class that logs its OnCreated with what the unit reads there.</summary>
        private sealed class Quiet : Unit
        {
            protected override void OnCreated() => TestLog.Lines.Add("created " + Describe(this));
        }

        /// <summary>A pooled class that also listens for its own change of owner.</summary>
        private sealed class Hearing : Unit
        {
            protected override void OnCreated() => TestLog.Lines.Add("created " + Describe(this));

            public override void OnOwnerChanged(Player previous) => TestLog.Lines.Add("class owner " + previous.Slot + " to " + Owner.Slot);
        }

        /// <summary>Logs the map's OnUnitCreated.</summary>
        private sealed class CreatedLog : GameComponent
        {
            public override void OnUnitCreated(Unit unit) => TestLog.Lines.Add("unitCreated " + Describe(unit));
        }

        /// <summary>Logs the map's OnUnitOrdered.</summary>
        private sealed class OrderLog : GameComponent
        {
            public override void OnUnitOrdered(Order order) => TestLog.Lines.Add("ordered");
        }

        /// <summary>Logs the map's OnUnitOwnerChanged.</summary>
        private sealed class OwnerLog : GameComponent
        {
            public override void OnUnitOwnerChanged(Unit unit, Player previous) => TestLog.Lines.Add("map owner " + previous.Slot + " to " + unit.Owner.Slot);
        }

        private static FakeWorld played = null!;

        /// <summary>What a new unit reads: its place, facing, owner, life, mana, maximums, scale, and whether it is shown.</summary>
        private static string Describe(Unit unit)
        {
            return "x=" + (int)unit.X + " y=" + (int)unit.Y + " face=" + (int)unit.Facing + " owner=" + unit.Owner.Slot + " life=" + (int)unit.Life + "/" + (int)unit.MaxLife + " mana=" + (int)unit.Mana + "/" + (int)unit.MaxMana + " scale=" + (int)(unit.Scale * 100.0f) + " shown=" + !played.IsHidden(unit.Handle);
        }

        private static string Heard()
        {
            var lines = string.Join(" | ", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            return lines;
        }

        /// <summary>Makes one unit of the class, ends it, and makes another of another owner; returns what the map heard of the second, and checks that the first's end said nothing. The second is given out from the pool.</summary>
        private static string Reuse(FakeWorld world, System.Func<Unit> maker, bool order, bool owner, bool created)
        {
            played = world;
            TestLog.Lines.Clear();
            ObjectTypes.Unit(Footman, maker);
            ObjectTypes.Pooled(Footman);
            if (order)
            {
                Game.Instance.Add(new OrderLog());
            }

            if (owner)
            {
                Game.Instance.Add(new OwnerLog());
            }

            if (created)
            {
                Game.Instance.Add(new CreatedLog());
            }

            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance, 45.0f);
            var handle = first.Handle;
            var asNew = Describe(first);
            first.Scale = 1.6f;
            first.Life = 1.0f;
            TestLog.Lines.Clear();
            first.Remove();
            Expect.Equal("", Heard(), "the map hears nothing of a unit put away");
            Expect.Equal(1, world.PutAwayUnits.Count, "kept");

            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance, 90.0f);
            Expect.Same(handle, second.Handle, "the kept unit given out");
            Expect.Equal(asNew.Replace("x=10 y=20 face=45 owner=0", "x=30 y=40 face=90 owner=1"), Describe(second), "as a new unit reads");
            return Heard();
        }

        /// <summary>A map that listens for orders hears nothing of a unit being given out, and OnCreated runs once, after the unit is ready, then OnUnitCreated.</summary>
        public static void GivenOutHearingOrders(FakeWorld world)
        {
            var heard = Reuse(world, () => new Quiet(), true, false, true);
            var lines = heard.Split(new[] { " | " }, System.StringSplitOptions.None);
            Expect.Equal(2, lines.Length, "OnCreated and OnUnitCreated: " + heard);
            Expect.Equal(true, lines[0].StartsWith("created x=30 y=40 face=90 owner=1 "), "OnCreated at the new place: " + heard);
            Expect.Equal(true, lines[1].StartsWith("unitCreated x=30 y=40 face=90 owner=1 "), "then OnUnitCreated: " + heard);
            Expect.Equal(lines[0].Substring("created ".Length), lines[1].Substring("unitCreated ".Length), "the same unit read twice: " + heard);
        }

        /// <summary>A map that listens for a change of owner hears nothing of a unit being given out.</summary>
        public static void GivenOutHearingOwners(FakeWorld world)
        {
            var heard = Reuse(world, () => new Quiet(), false, true, true);
            var lines = heard.Split(new[] { " | " }, System.StringSplitOptions.None);
            Expect.Equal(2, lines.Length, "OnCreated and OnUnitCreated, no owner change: " + heard);
            Expect.Equal(true, lines[0].StartsWith("created x=30 y=40 face=90 owner=1 "), "OnCreated at the new place: " + heard);
            Expect.Equal(true, lines[1].StartsWith("unitCreated x=30 y=40 "), "then OnUnitCreated: " + heard);
        }

        /// <summary>A class that listens for its own change of owner hears nothing of its unit being given out or put away.</summary>
        public static void GivenOutToAClassHearingOwners(FakeWorld world)
        {
            var heard = Reuse(world, () => new Hearing(), false, false, true);
            var lines = heard.Split(new[] { " | " }, System.StringSplitOptions.None);
            Expect.Equal(2, lines.Length, "OnCreated and OnUnitCreated, no owner change: " + heard);
            Expect.Equal(true, lines[0].StartsWith("created x=30 y=40 face=90 owner=1 "), "OnCreated at the new place: " + heard);
            Expect.Equal(true, lines[1].StartsWith("unitCreated x=30 y=40 "), "then OnUnitCreated: " + heard);
        }

        /// <summary>All the listeners together: the same. (The fake makes a unit with no data, so a unit given out reads dead and is not kept again; one reuse is all a case can check.)</summary>
        public static void GivenOutHearingEverything(FakeWorld world)
        {
            var heard = Reuse(world, () => new Hearing(), true, true, true);
            var lines = heard.Split(new[] { " | " }, System.StringSplitOptions.None);
            Expect.Equal(2, lines.Length, "OnCreated and OnUnitCreated only: " + heard);
            Expect.Equal(true, lines[0].StartsWith("created x=30 y=40 face=90 owner=1 "), "OnCreated at the new place: " + heard);
        }

        /// <summary>A unit that fails part way out of the pool is not lost and not held twice: the next Unit.Create gives it out, and the one after makes a new unit.</summary>
        public static void FailureLeavesTheUnitKept(FakeWorld world)
        {
            played = world;
            ObjectTypes.Pooled(Footman);
            var first = Unit.Create(Footman, Player.Get(0), 10.0f, 20.0f, Game.Instance);
            var handle = first.Handle;
            first.Remove();

            world.ThrowAtMove = true;
            var threw = false;
            try
            {
                Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            }
            catch (System.InvalidOperationException)
            {
                threw = true;
            }

            world.ThrowAtMove = false;
            Expect.Equal(true, threw, "the failure reaches the caller");
            Expect.Same(null, Unit.Of(handle), "still kept, not taken in");
            var second = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            Expect.Same(handle, second.Handle, "the unit is given out by the next Create");
            var third = Unit.Create(Footman, Player.Get(1), 30.0f, 40.0f, Game.Instance);
            Expect.Equal(false, third.Handle == handle, "and only once");
        }

        /// <summary>A kept unit that raw map code has removed is passed over and leaves the pool: the next kept unit is given out, and then a new unit is made.</summary>
        public static void RemovedKeptUnitPassedOver(FakeWorld world)
        {
            ObjectTypes.Pooled(Footman);
            var a = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var b = Unit.Create(Footman, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            var aHandle = a.Handle;
            var bHandle = b.Handle;
            a.Remove();
            b.Remove();
            world.VanishUnit(bHandle);

            var first = Unit.Create(Footman, Player.Get(1), 5.0f, 6.0f, Game.Instance);
            Expect.Same(aHandle, first.Handle, "the removed one passed over, the other given out");
            var second = Unit.Create(Footman, Player.Get(1), 5.0f, 6.0f, Game.Instance);
            Expect.Equal(false, second.Handle == bHandle || second.Handle == aHandle, "a new unit; the removed one is not kept any more");
            Expect.Equal(true, second.Handle != null && world.UnitTypeId(second.Handle) != 0, "a living unit");
        }

        /// <summary>Unit.Create of a type Moonwell never takes in throws a MoonwellException that says so and leaves no unit in the game.</summary>
        public static void HelperTypeRefused(FakeWorld world)
        {
            var helper = ObjectTypes.FourCC("h0hp");
            ObjectTypes.HelperType(helper);
            var message = "";
            try
            {
                Unit.Create(helper, Player.Get(0), 0.0f, 0.0f, Game.Instance);
            }
            catch (MoonwellException error)
            {
                message = error.Message;
            }

            Expect.Equal(true, message.Contains("h0hp") && message.Contains("takes in"), "says why: " + message);
            Expect.Equal(1, world.RemovedUnits.Count, "the unit the game made is removed");
            Expect.Equal(0, KnownUnits.Live.Count, "no unit taken in");
        }

        private static int CountCalls(FakeWorld world, string start)
        {
            var count = 0;
            for (var i = 0; i < world.AbilityCalls.Count; i++)
            {
                if (world.AbilityCalls[i].StartsWith(start))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
