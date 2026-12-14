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
    }
}
