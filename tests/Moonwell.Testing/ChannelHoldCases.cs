namespace Moonwell.Testing
{
    /// <summary>Cases for a played channel of a Channel ability: with Disable Other Abilities on no order stops it and it runs its Follow Through Time, with it off a stop ends it (seen 12-15).</summary>
    public static class ChannelHoldCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Held = ObjectTypes.FourCC("A0H1");

        /// <summary>The cast's end as it was seen: -1 before any, 1 for RanToEnd and 0 for a cast stopped.</summary>
        private static int ended = -1;

        /// <summary>The finish as OnFinished heard it.</summary>
        private static int finished;

        /// <summary>A Channel ability of the cases that logs how its cast ended.</summary>
        private sealed class HeldSpell : Ability
        {
            public override void OnCast(Cast cast)
            {
                cast.Ended += c => ended = c.RanToEnd ? 1 : 0;
            }

            public override void OnFinished(Cast cast)
            {
                finished++;
            }
        }

        /// <summary>A simulation that plays spell events, with a footman that has a channel of 3 s and no target, and a cast point of 0.5 s.</summary>
        private static Unit Arena(Simulation sim, bool disablesOtherAbilities)
        {
            ended = -1;
            finished = 0;
            ObjectTypes.Ability(Held, () => new HeldSpell());
            ObjectTypes.Channel(Held);
            ObjectTypes.AbilityOrder(Held, "shockwave");
            sim.World.SetAbilityOrder(Held, "shockwave");
            sim.World.SetAbilityChannel(Held, 0, 3.0f, disablesOtherAbilities);
            sim.World.PlaySpellEvents = true;
            sim.SetNumbers(Footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, CastPoint = 0.5f });
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.AddAbility<HeldSpell>();
            return unit;
        }

        /// <summary>With Disable Other Abilities on a stop 1.2 s into a 3 s channel answers true and changes nothing, a move, hold position, attack and smart are refused, and the channel runs to its end: OnFinished runs and the cast ends with RanToEnd true; the order is the spell's until then.</summary>
        public static void LockedChannelRunsToItsEnd(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim, true);
            Expect.True(unit.Order<HeldSpell>(), "the cast is taken");
            sim.Run(1.7f);
            Expect.Equal("shockwave", unit.CurrentOrder, "channelling");
            Expect.Equal(-1, ended, "not over");
            Expect.True(unit.Order(Orders.Stop), "the stop is answered true");
            Expect.Equal("shockwave", unit.CurrentOrder, "and the order stays the spell's");
            Expect.True(!unit.OrderAt(Orders.Move, 300.0f, 0.0f), "a move is refused");
            Expect.Equal("shockwave", unit.CurrentOrder, "and changes nothing");
            Expect.True(!unit.Order(Orders.HoldPosition), "holding position is refused");
            Expect.True(!unit.OrderAt(Orders.Attack, 300.0f, 0.0f), "an attack at a place is refused");
            Expect.True(!unit.OrderAt(Orders.Smart, 300.0f, 0.0f), "a smart order at a place is refused");
            Expect.Equal("shockwave", unit.CurrentOrder, "none changes the order");
            sim.Run(1.5f);
            Expect.Equal(-1, ended, "the channel runs on");
            sim.Run(1.0f);
            Expect.Equal(1, ended, "to its end: RanToEnd");
            Expect.Equal(1, finished, "and OnFinished ran");
            Expect.Equal("", unit.CurrentOrder, "idle after it");
            Expect.True(unit.OrderAt(Orders.Move, 300.0f, 0.0f), "a move is taken after it");
        }

        /// <summary>With Disable Other Abilities off the same stop ends the cast at once: no finish, RanToEnd false, and the unit idle.</summary>
        public static void UnlockedChannelStops(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim, false);
            Expect.True(unit.Order<HeldSpell>(), "the cast is taken");
            sim.Run(1.7f);
            Expect.Equal("shockwave", unit.CurrentOrder, "channelling");
            Expect.True(unit.Order(Orders.Stop), "the stop is taken");
            Expect.Equal(0, ended, "the cast ended, not run to its end");
            Expect.Equal(0, finished, "with no finish");
            Expect.Equal("", unit.CurrentOrder, "idle");
            sim.Run(3.0f);
            Expect.Equal(0, finished, "and none comes later");
        }

        /// <summary>A stun ends a channel with Disable Other Abilities off, with the end-cast event and no finish; a stun in a locked channel changes nothing, and it runs to its end (seen 12-16, Storm Bolt's stun).</summary>
        public static void StunEndsAnUnlockedChannelOnly(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim, false);
            Expect.True(unit.Order<HeldSpell>(), "the cast is taken");
            sim.Run(1.0f);
            sim.World.GameBuffs.Give(unit.Handle, ObjectTypes.FourCC("BPSE"), 2.0f);
            sim.Run(0.2f);
            Expect.Equal(0, ended, "the stun ended the cast, not run to its end");
            Expect.Equal(0, finished, "with no finish");
            sim.Run(3.0f);
            Expect.Equal(0, finished, "and none comes later");

            var locked = Simulation.Start();
            var held = Arena(locked, true);
            Expect.True(held.Order<HeldSpell>(), "the locked cast is taken");
            locked.Run(1.0f);
            locked.World.GameBuffs.Give(held.Handle, ObjectTypes.FourCC("BPSE"), 1.0f);
            locked.Run(1.0f);
            Expect.Equal(-1, ended, "a stun does not end a locked channel");
            locked.Run(3.0f);
            Expect.Equal(1, ended, "it runs to its end");
            Expect.Equal(1, finished, "and finishes");
        }

        /// <summary>A move ends an unlocked channel too: the cast ends with no finish and the unit walks.</summary>
        public static void MoveEndsAnUnlockedChannel(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim, false);
            unit.Order<HeldSpell>();
            sim.Run(1.7f);
            Expect.True(unit.OrderAt(Orders.Move, 300.0f, 0.0f), "the move is taken");
            Expect.Equal(0, ended, "and ends the cast");
            Expect.Equal("move", unit.CurrentOrder, "the unit walks");
        }

        /// <summary>The caster's death ends a locked channel inside the kill: the cast ends with no finish and RanToEnd false, and none comes later; its removal ends it too.</summary>
        public static void DeathAndRemovalEndAChannel(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim, true);
            Expect.True(unit.Order<HeldSpell>(), "the cast is taken");
            sim.Run(1.7f);
            Expect.Equal(-1, ended, "not over");
            unit.Kill();
            Expect.Equal(0, ended, "the cast ended inside the kill, not run to its end");
            sim.Run(3.0f);
            Expect.Equal(0, finished, "and no finish comes");

            sim = Simulation.Start();
            var second = Arena(sim, true);
            Expect.True(second.Order<HeldSpell>(), "the second cast is taken");
            sim.Run(1.7f);
            Expect.Equal(-1, ended, "the second not over");
            second.Remove();
            sim.Run(0.1f);
            Expect.Equal(0, ended, "its removal ended it");
            sim.Run(3.0f);
            Expect.Equal(0, finished, "with no finish");
        }

        /// <summary>A smart order at a place answers false in the game though the unit takes it and walks (seen 12-15, an idle footman); a move answers true.</summary>
        public static void SmartAtAPlaceAnswersFalse(FakeWorld world)
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f });
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(!unit.OrderAt(Orders.Smart, 300.0f, 0.0f), "the answer is false");
            Expect.Equal("smart", unit.CurrentOrder, "and the unit takes the order");
            Expect.True(unit.OrderAt(Orders.Move, 300.0f, 100.0f), "a move answers true");
            Expect.True(!sim.World.OrderByIdAt(unit.Handle, 851971, 300.0f, 0.0f), "by id too");
            Expect.True(sim.World.OrderByIdAt(unit.Handle, 851986, 300.0f, 0.0f), "and a move by id answers true");
        }
    }
}
