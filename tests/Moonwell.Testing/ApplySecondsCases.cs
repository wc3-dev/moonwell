namespace Moonwell.Testing
{
    /// <summary>Cases that check the length of a buff given at Apply, instead of the class's Duration.</summary>
    public static class ApplySecondsCases
    {
        /// <summary>Registers a Striker as the target unit, and makes it.</summary>
        private static Unit Target(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new Striker());
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001")))!;
        }

        /// <summary>A buff whose class has no duration lasts the seconds given at Apply, and then ends.</summary>
        public static void GivesALengthToAClassWithNone(FakeWorld world)
        {
            var target = Target(world);
            var buff = target.Apply(new Lasting(), seconds: 2f);
            world.Advance(1.9f);
            Expect.True(!buff.HasEnded, "still on at 1.9 s");
            Expect.Near(2f, buff.Duration, "the duration is the seconds given");
            world.Advance(0.2f);
            Expect.True(buff.HasEnded, "ended after 2 s");
        }

        /// <summary>The seconds given at Apply replace the class's Duration, and the class's own is used when none are given.</summary>
        public static void ReplacesTheClassDuration(FakeWorld world)
        {
            var target = Target(world);
            var brief = target.Apply(new Burn(), seconds: 1f);
            var plain = target.Apply(new Lasting());
            world.Advance(1.1f);
            Expect.True(brief.HasEnded, "a burn of 3 s given 1 s ended at 1.1 s");
            Expect.True(!plain.HasEnded, "a buff given no seconds keeps its class's duration, here none");
            var burn = target.Apply(new Burn());
            world.Advance(2.9f);
            Expect.True(!burn.HasEnded, "a burn given no seconds lasts its 3 s");
            world.Advance(0.2f);
            Expect.True(burn.HasEnded, "and ends at 3 s");
        }

        /// <summary>A refresh takes the seconds of the apply that refreshes it, from then on; 0 seconds lasts until removed.</summary>
        public static void RefreshTakesTheNewSeconds(FakeWorld world)
        {
            var target = Target(world);
            var first = target.Apply(new Burn(), seconds: 2f);
            world.Advance(1f);
            var second = target.Apply(new Burn(), seconds: 5f);
            Expect.Same(first, second, "the buff on the unit");
            world.Advance(4.9f);
            Expect.True(!first.HasEnded, "on at 5.9 s: 5 s from the refresh at 1 s");
            world.Advance(0.2f);
            Expect.True(first.HasEnded, "ended at 6.1 s");
            var held = target.Apply(new Burn(), seconds: 2f);
            target.Apply(new Burn(), seconds: 0f);
            world.Advance(50f);
            Expect.True(!held.HasEnded, "0 seconds lasts until it is removed");
        }

        /// <summary>A buff Apply refuses (one that has ended) is left as it is: the seconds are not set on it.</summary>
        public static void RefusedIsLeftAsItIs(FakeWorld world)
        {
            var target = Target(world);
            var buff = target.Apply(new Lasting());
            buff.End();
            target.Apply(buff, seconds: 5f);
            Expect.Near(0f, buff.Duration, "the duration of a refused buff is its class's");
        }

        /// <summary>A strongest buff takes the seconds of each apply.</summary>
        public static void StrongestTakesTheSeconds(FakeWorld world)
        {
            var target = Target(world);
            Renewing.RenewsLeft = 0;
            var buff = target.Apply(new Renewing(), seconds: 1f);
            world.Advance(0.9f);
            Expect.True(!buff.HasEnded, "on at 0.9 s");
            world.Advance(0.2f);
            Expect.True(buff.HasEnded, "ended at 1.1 s, not at the class's 5 s");
        }
    }
}
