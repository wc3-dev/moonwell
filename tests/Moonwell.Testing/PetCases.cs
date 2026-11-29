using System;

namespace Moonwell.Testing
{
    /// <summary>Cases that check pets (J71): linked both ways, one master each, let go at a death or a removal, and the reactions.</summary>
    public static class PetCases
    {
        private static readonly int Keeper = ObjectTypes.FourCC("H002");

        /// <summary>A master class that logs its pet's change, and whether Pet is none by then.</summary>
        private sealed class Handler : Unit
        {
            public override void OnPetChanged(Unit? before)
            {
                TestLog.Lines.Add("master " + (before == null) + " " + (Pet == null));
            }
        }

        /// <summary>A unit component that logs OnPetChanged.</summary>
        private sealed class Leash : UnitComponent
        {
            public override void OnPetChanged(Unit? before)
            {
                TestLog.Lines.Add("component");
            }
        }

        /// <summary>A game component that logs whose pet changed, by the unit's player.</summary>
        private sealed class Watch : GameComponent
        {
            public override void OnUnitPetChanged(Unit unit, Unit? before)
            {
                TestLog.Lines.Add("game " + unit.Owner.Slot);
            }
        }

        /// <summary>A player component that logs OnUnitPetChanged.</summary>
        private sealed class PlayerWatch : PlayerComponent
        {
            public override void OnUnitPetChanged(Unit unit, Unit? before)
            {
                TestLog.Lines.Add("player");
            }
        }

        private static Unit Footman(FakeWorld world, int slot = 0)
        {
            return Unit.Of(world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: slot))!;
        }

        private static string Lines()
        {
            var lines = string.Join(", ", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            return lines;
        }

        /// <summary>A pet and its master know each other; another pet, another master and null change both sides.</summary>
        public static void Linked(FakeWorld world)
        {
            var master = Footman(world);
            var other = Footman(world);
            var first = Footman(world);
            var second = Footman(world);
            Expect.True(master.Pet == null && first.Master == null, "none at first");
            master.Pet = first;
            Expect.Same(first, master.Pet, "the pet");
            Expect.Same(master, first.Master, "its master");
            master.Pet = second;
            Expect.True(first.Master == null, "the one before has no master");
            other.Pet = second;
            Expect.True(master.Pet == null, "taken from its old master");
            Expect.Same(other, second.Master, "its new master");
            other.Pet = null;
            Expect.True(other.Pet == null && second.Master == null, "null lets it go");
        }

        /// <summary>A pet that dies or is removed is let go; a master that dies keeps its pet, and one removed frees it.</summary>
        public static void LetGo(FakeWorld world)
        {
            var master = Footman(world);
            var dying = Footman(world);
            master.Pet = dying;
            dying.Kill();
            Expect.True(master.Pet == null && dying.Master == null, "let go as it died");
            var removed = Footman(world);
            master.Pet = removed;
            removed.Remove();
            Expect.True(master.Pet == null && removed.Master == null, "let go as it was removed");
            var left = Footman(world);
            master.Pet = left;
            master.Kill();
            Expect.Same(left, master.Pet, "a dead master keeps its pet");
            master.Remove();
            Expect.True(left.Master == null && left.IsAlive, "a removed master frees it, alive");
        }

        /// <summary>The master's class, its components, the game's and its player's hear each change, once, with Pet already changed; a pet that moves is the old master's change first; the same pet again and a removed master run none.</summary>
        public static void Reactions(FakeWorld world)
        {
            ObjectTypes.Unit(Keeper, () => new Handler());
            Game.Instance.Add(new Watch());
            Player.Get(0).Add(new PlayerWatch());
            var master = Unit.Of(world.NewUnit(Keeper, slot: 0))!;
            master.Add(new Leash());
            var other = Footman(world, 1);
            var pet = Footman(world);
            TestLog.Lines.Clear();
            master.Pet = pet;
            Expect.Equal("master True False, component, game 0, player", Lines(), "in order, the pet set");
            master.Pet = pet;
            Expect.Equal("", Lines(), "no change, no reaction");
            other.Pet = pet;
            Expect.Equal("master False True, component, game 0, player, game 1", Lines(), "the old master's first");
            master.Pet = pet;
            Lines();
            pet.Kill();
            Expect.Equal("master False True, component, game 0, player", Lines(), "its death");
            master.Pet = other;
            Lines();
            other.Remove();
            Expect.Equal("master False True, component, game 0, player", Lines(), "its removal");
            master.Pet = Footman(world);
            Lines();
            master.Remove();
            Expect.Equal("", Lines(), "none for a removed master");
        }

        /// <summary>A unit itself, a dead pet and a master that has left are refused, and change nothing.</summary>
        public static void Refused(FakeWorld world)
        {
            var master = Footman(world);
            var dead = Footman(world);
            var pet = Footman(world);
            master.Pet = pet;
            dead.Kill();
            Expect.Throws<MoonwellException>(() => master.Pet = master, "itself");
            Expect.Throws<MoonwellException>(() => master.Pet = dead, "a dead pet");
            Expect.Same(pet, master.Pet, "the pet kept");
            master.Remove();
            Expect.Throws<MoonwellException>(() => master.Pet = pet, "a master that has left");
            master.Pet = null;
            Expect.True(pet.Master == null, "null is fine");
        }
    }
}
