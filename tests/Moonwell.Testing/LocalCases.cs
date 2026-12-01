using System;

namespace Moonwell.Testing
{
    /// <summary>Cases that check Local.For.</summary>
    public static class LocalCases
    {
        [MachineLocal]
        private static int tab;

        /// <summary>A field marked as one machine's compiles and holds its value, in .NET and in the game's Lua.</summary>
        public static void MarkedFieldHoldsItsValue(FakeWorld world)
        {
            tab = 0;
            Local.For(Player.Get(0), () => tab = 3);
            Expect.Equal(3, tab, "the marked field's value");
        }

        /// <summary>The action runs when the player is the one at this machine.</summary>
        public static void RunsForLocalPlayer(FakeWorld world)
        {
            var ran = 0;
            Local.For(Player.Get(0), () => ran++);
            Expect.Equal(1, ran, "runs for the local player");
        }

        /// <summary>The action does not run for another player.</summary>
        public static void SkipsOtherPlayers(FakeWorld world)
        {
            var ran = 0;
            Local.For(Player.Get(1), () => ran++);
            Expect.Equal(0, ran, "runs for another player");
        }

        /// <summary>A read inside Local.For gives the game's value but keeps nothing: once the game has removed the object, synced code reads the same value on the machine that read it locally as on one that never did.</summary>
        public static void ReadsKeepNoLastValue(FakeWorld world)
        {
            var read = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var unread = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var readHero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var unreadHero = (Hero)Unit.Of(world.NewUnit(ObjectTypes.FourCC("Hpal"), hero: true))!;
            var readItem = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            var unreadItem = Item.Of(world.NewItem(ObjectTypes.FourCC("ofoo")))!;
            read.PlaceAt(10.0f, 20.0f);
            unread.PlaceAt(10.0f, 20.0f);
            Expect.Near(10.0f, read.X, "the synced x read");
            Expect.Near(10.0f, unread.X, "the other unit's synced x read");

            // The game changes them; only the local machine reads the new values, inside Local.For.
            world.PlaceUnit(read.Handle, 50.0f, 60.0f);
            world.PlaceUnit(unread.Handle, 50.0f, 60.0f);
            world.ScaleUnit(read.Handle, 3.0f);
            world.ScaleUnit(unread.Handle, 3.0f);
            world.SetStrength(readHero.Handle, 30);
            world.SetStrength(unreadHero.Handle, 30);
            world.SetCharges(readItem.Handle, 7);
            world.SetCharges(unreadItem.Handle, 7);
            world.MoveItem(readItem.Handle, 70.0f, 80.0f);
            world.MoveItem(unreadItem.Handle, 70.0f, 80.0f);
            var seenX = 0.0f;
            var seenScale = 0.0f;
            var seenStrength = 0;
            var seenCharges = 0;
            var seenItemX = 0.0f;
            Local.For(Player.Get(0), () =>
            {
                seenX = read.X;
                seenScale = read.Scale;
                seenStrength = readHero.Strength;
                seenCharges = readItem.Charges;
                seenItemX = readItem.X;
            });
            Local.For(Player.Get(1), () =>
            {
                seenX = unread.X;
                seenScale = unread.Scale;
                seenStrength = unreadHero.Strength;
                seenCharges = unreadItem.Charges;
                seenItemX = unreadItem.X;
            });
            Expect.Near(50.0f, seenX, "the local read gives the game's x");
            Expect.Near(3.0f, seenScale, "the local read gives the game's scale");
            Expect.Equal(30, seenStrength, "the local read gives the game's strength");
            Expect.Equal(7, seenCharges, "the local read gives the game's charges");
            Expect.Near(70.0f, seenItemX, "the local read gives the game's item x");

            world.VanishUnit(read.Handle);
            world.VanishUnit(unread.Handle);
            world.VanishUnit(readHero.Handle);
            world.VanishUnit(unreadHero.Handle);
            world.VanishItem(readItem.Handle);
            world.VanishItem(unreadItem.Handle);
            world.Advance(0.3f);
            Expect.True(read.IsGone && unread.IsGone && readHero.IsGone && readItem.IsGone, "the sweep found them gone");

            Expect.Near(unread.X, read.X, "the gone unit's x");
            Expect.Near(unread.Y, read.Y, "the gone unit's y");
            Expect.Near(10.0f, read.X, "the gone unit's x is the last synced read");
            Expect.Near(unread.Scale, read.Scale, "the gone unit's scale");
            Expect.Equal(unreadHero.Strength, readHero.Strength, "the gone hero's strength");
            Expect.Equal(unreadItem.Charges, readItem.Charges, "the gone item's charges");
            Expect.Near(unreadItem.X, readItem.X, "the gone item's x");
        }

        /// <summary>An action that throws inside Local.For leaves no read inside it: the reads after it keep their values again. Local.For reports the error and lets nothing out.</summary>
        public static void ThrowLeavesReadsKept(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            Local.For(Player.Get(0), () => { throw new System.InvalidOperationException("thrown"); });

            unit.PlaceAt(10.0f, 20.0f);
            Expect.Near(10.0f, unit.X, "the x read after the throw");
            world.VanishUnit(unit.Handle);
            world.Advance(0.3f);
            Expect.Near(10.0f, unit.X, "the gone unit's x is the read after the throw");
        }

        /// <summary>The line a development build logs for a change of the game inside Local.For; a release build logs nothing.</summary>
        internal static void ExpectChangeReported(FakeWorld world, string what)
        {
#if DEBUG
            Expect.Equal(1, world.Logged.Count, "the lines logged");
            Expect.Equal(
                "Moonwell: Local.For failed: " + what + " inside Local.For, on one machine only; do it on every machine, outside the block, or the game desyncs",
                world.Logged[0],
                "the logged line");
#else
            Expect.Equal(0, world.Logged.Count, "the lines a release build logs");
#endif
        }

        /// <summary>A timer started inside Local.For is reported in a development build, and still starts, as in a release build. Its action runs later, outside the block, so a timer it starts is not reported.</summary>
        public static void TimerStartIsReported(FakeWorld world)
        {
            var ran = 0;
            Local.For(Player.Get(0), () =>
            {
                Game.Instance.After(1.0f, () =>
                {
                    ran++;
                    Game.Instance.After(1.0f, () => ran++);
                });
            });
            ExpectChangeReported(world, "a timer was started");
            world.Advance(2.1f);
            Expect.Equal(2, ran, "the timer started inside the block runs, and the one its action started");
            ExpectChangeReported(world, "a timer was started");
        }

        /// <summary>An event first listened for inside Local.For is reported in a development build, by its name, and still listened for.</summary>
        public static void EventListenIsReported(FakeWorld world)
        {
            Local.For(Player.Get(0), () => Runtime.ListenForSummons());
            ExpectChangeReported(world, "the game's Summon event was listened for");
            Expect.True(Events.Listens(Hosting.GameEvent.Summon), "the event is listened for");

            // Listened for already, it registers nothing more.
            Local.For(Player.Get(0), () => Runtime.ListenForSummons());
            Expect.Equal(
#if DEBUG
                1,
#else
                0,
#endif
                world.Logged.Count,
                "the lines logged after the second block");
        }

        /// <summary>
        /// A member that may be called inside Local.For, made on its first use, which listens for loads then: player.GameUi()
        /// had this shape until the frames package listened at its install, and its first call inside a block gave one machine a
        /// trigger the others lacked. The first use inside a block is reported; a later one registers nothing and is not.
        /// </summary>
        public static void FirstUseThatListensIsReported(FakeWorld world)
        {
            object? made = null;
            Func<object> firstUse = () =>
            {
                if (made == null)
                {
                    made = new object();
                    Events.Listen(Hosting.GameEvent.Loaded);
                }

                return made;
            };
            Local.For(Player.Get(0), () => firstUse());
            ExpectChangeReported(world, "the game's Loaded event was listened for");
            Local.For(Player.Get(0), () => firstUse());
            Expect.Equal(
#if DEBUG
                1,
#else
                0,
#endif
                world.Logged.Count,
                "the lines logged after a later use");
        }

        /// <summary>A block inside a block is the same block: a change after the inner one ends is still inside the outer one, and reported, once.</summary>
        public static void NestedBlockIsOneBlock(FakeWorld world)
        {
            var read = 0;
            Local.For(Player.Get(0), () =>
            {
                Local.For(Player.Get(0), () => read = Player.Get(0).Gold);
                Game.Instance.After(1.0f, () => { });
                Game.Instance.After(2.0f, () => { });
            });
            ExpectChangeReported(world, "a timer was started");
        }

        /// <summary>What may run on one machine is not reported: reads, a printed line, a player's file written, and a block for another player, which this machine skips.</summary>
        public static void LocalThingsAreSilent(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo")))!;
            var seen = 0.0f;
            Local.For(Player.Get(0), () =>
            {
                seen = unit.X + unit.Life + Player.Get(0).Gold;
                Player.Get(0).Print("only you see this");
                PlayerFile.Write(Player.Get(0), "guard.txt", "kept");
            });
            Local.For(Player.Get(1), () => Game.Instance.After(1.0f, () => { }));
            Expect.Equal(0, world.Logged.Count, "the lines logged");
        }
    }
}
