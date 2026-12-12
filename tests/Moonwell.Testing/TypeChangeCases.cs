using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check the reaction to a unit's type changing (a morph, a building's upgrade): who hears it and in what order, with which types, once, and never for a unit that is gone or a type that stayed.</summary>
    public static class TypeChangeCases
    {
        private static readonly int Foot = ObjectTypes.FourCC("hfoo");
        private static readonly int Knight = ObjectTypes.FourCC("hkni");
        private static readonly int HallId = ObjectTypes.FourCC("h020");
        private static readonly int KeepId = ObjectTypes.FourCC("h021");
        private static readonly int Shape = 7001;

        /// <summary>The stat whose per-type base shows which type's row the unit has when a reaction runs.</summary>
        private static Stat Rage = null!;

        /// <summary>A unit class that logs its type reactions with the stat it reads.</summary>
        private sealed class Shifter : Unit
        {
            public override void OnTypeChanged(int previousTypeId)
            {
                TestLog.Lines.Add("class " + Names.IdText(previousTypeId) + ">" + Names.IdText(TypeId) + " rage " + (int)GetBase(Rage));
            }

            public override void OnUpgradeFinished(int previousTypeId)
            {
                TestLog.Lines.Add("class upgraded");
            }
        }

        /// <summary>A unit component that logs the type reaction.</summary>
        private sealed class ShiftPart : UnitComponent
        {
            public override void OnTypeChanged(int previousTypeId)
            {
                TestLog.Lines.Add("component " + Names.IdText(previousTypeId) + ">" + Names.IdText(Unit.TypeId));
            }

            public override void OnUpgradeFinished(int previousTypeId)
            {
                TestLog.Lines.Add("component upgraded");
            }
        }

        /// <summary>A game component that logs the type reaction.</summary>
        private sealed class ShiftWatch : GameComponent
        {
            public override void OnUnitTypeChanged(Unit unit, int previousTypeId)
            {
                TestLog.Lines.Add("game " + Names.IdText(previousTypeId) + ">" + Names.IdText(unit.TypeId));
            }

            public override void OnUpgradeFinished(Unit building, int previousTypeId)
            {
                TestLog.Lines.Add("game upgraded");
            }
        }

        /// <summary>A player component that logs its slot at a type change.</summary>
        private sealed class ShiftPlayer : PlayerComponent
        {
            public override void OnUnitTypeChanged(Unit unit, int previousTypeId)
            {
                TestLog.Lines.Add("player " + Player.Slot);
            }
        }

        /// <summary>A game component that declares nothing about types.</summary>
        private sealed class Quiet : GameComponent
        {
        }

        private static string Lines()
        {
            var lines = string.Join(",", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            return lines;
        }

        private static Unit Arena(FakeWorld world, int typeId, bool rows = false)
        {
            Rage = new Stat("Type rage", 1.0f);
            if (rows)
            {
                Rage.SetBases(new[] { Foot, Knight }, new[] { 10.0f, 30.0f });
            }

            ObjectTypes.Unit(typeId, () => new Shifter());
            Game.Instance.Add(new ShiftWatch());
            Player.Get(0).Add(new ShiftPlayer());
            Player.Get(1).Add(new ShiftPlayer());
            var unit = Unit.Of(world.NewUnit(typeId, slot: 0))!;
            unit.Add(new ShiftPart());
            TestLog.Lines.Clear();
            return unit;
        }

        /// <summary>A morph runs the reaction once, on the class, its components, the game's components and the owner's, not another player's, with the old type as the argument and the new as TypeId, after the stats are the new type's row; the sweep that follows runs nothing more, and a second morph runs it again.</summary>
        public static void MorphRunsOnce(FakeWorld world)
        {
            var unit = Arena(world, Foot, true);
            world.MorphUnit(unit.Handle, Knight);
            Expect.Equal("class hfoo>hkni rage 30,component hfoo>hkni,game hfoo>hkni,player 0", Lines(), "the reaction in order");
            world.Advance(0.6f);
            Expect.Equal("", Lines(), "the sweep runs nothing more");
            world.MorphUnit(unit.Handle, Foot);
            Expect.Equal("class hkni>hfoo rage 10,component hkni>hfoo,game hkni>hfoo,player 0", Lines(), "and back");
            Expect.Same(unit, Unit.Of(unit.Handle)!, "the same object");
        }

        /// <summary>A morph nothing tells of is caught by the sweep, within a quarter second, once.</summary>
        public static void SweepCatchesQuietMorph(FakeWorld world)
        {
            var unit = Arena(world, Foot);
            world.ChangeTypeQuietly(unit.Handle, Knight);
            Expect.Equal("", Lines(), "nothing at once");
            world.Advance(0.3f);
            Expect.Equal("class hfoo>hkni rage 1,component hfoo>hkni,game hfoo>hkni,player 0", Lines(), "the sweep ran it");
            world.Advance(1.0f);
            Expect.Equal("", Lines(), "once");
        }

        /// <summary>A spell's finish and end events that already read the new type run the reaction at once, before the sweep, and only once.</summary>
        public static void SpellEventIsImmediate(FakeWorld world)
        {
            var unit = Arena(world, Foot);
            world.MorphBySpell(unit.Handle, Knight, Shape);
            Expect.Equal("class hfoo>hkni rage 1,component hfoo>hkni,game hfoo>hkni,player 0", Lines(), "at the event");
            world.Advance(1.0f);
            Expect.Equal("", Lines(), "not again");
        }

        /// <summary>A building's upgrade finish runs OnUpgradeFinished first, on the class, components and game, then the type reaction on the same four in the same order.</summary>
        public static void UpgradeFinishRunsBoth(FakeWorld world)
        {
            Rage = new Stat("Type rage", 1.0f);
            ObjectTypes.Unit(HallId, () => new Shifter());
            Game.Instance.Add(new ShiftWatch());
            Player.Get(0).Add(new ShiftPlayer());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            hall.Add(new ShiftPart());
            world.StartUpgrade(hall.Handle);
            TestLog.Lines.Clear();
            world.FinishUpgrade(hall.Handle, KeepId);
            Expect.Equal("class upgraded,component upgraded,game upgraded,class h020>h021 rage 1,component h020>h021,game h020>h021,player 0", Lines(), "the upgrade, then the type");
            world.Advance(1.0f);
            Expect.Equal("", Lines(), "once");
        }

        /// <summary>A cancelled upgrade and a time with no type change run nothing.</summary>
        public static void NothingWhenTypeStays(FakeWorld world)
        {
            Rage = new Stat("Type rage", 1.0f);
            ObjectTypes.Unit(HallId, () => new Shifter());
            Game.Instance.Add(new ShiftWatch());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            TestLog.Lines.Clear();
            world.StartUpgrade(hall.Handle);
            world.CancelUpgrade(hall.Handle);
            world.Advance(1.0f);
            Expect.Equal("", Lines(), "a cancelled upgrade");
            world.MorphBySpell(hall.Handle, HallId, Shape);
            world.Advance(1.0f);
            Expect.Equal("", Lines(), "a spell that left the type alone, as a skin change does");
        }

        /// <summary>A unit the game has removed reads type 0, which is no type change: nothing runs, not at the sweep that ends it.</summary>
        public static void RemovedUnitRunsNothing(FakeWorld world)
        {
            var unit = Arena(world, Foot);
            world.VanishUnit(unit.Handle);
            world.Advance(1.0f);
            Expect.True(unit.IsGone, "the sweep found it gone");
            Expect.Equal("", Lines(), "no reaction");
        }

        /// <summary>A map that declares no type reaction listens for nothing extra; one that declares it listens for spells and upgrades.</summary>
        public static void NothingRegisteredWithoutHook(FakeWorld world)
        {
            Game.Instance.Add(new Quiet());
            ObjectTypes.Unit(Foot, () => new Dummy());
            world.NewUnit(Foot, slot: 0);
            Expect.True(!world.Listening.Contains(GameEvent.Spell), "no spell events");
            Expect.True(!world.Listening.Contains(GameEvent.Upgrade), "no upgrade events");
            Game.Instance.Add(new ShiftWatch());
            Expect.True(world.Listening.Contains(GameEvent.Spell), "spell events once declared");
            Expect.True(world.Listening.Contains(GameEvent.Upgrade), "upgrade events once declared");
        }
    }
}
