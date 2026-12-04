using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check a unit's hidden, pathing, invulnerable, flying and ground, defense type and timed life, and AddAbility's permanent argument.</summary>
    public static class UnitStateCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Gryphon = ObjectTypes.FourCC("hgry");
        private static readonly int Curse = ObjectTypes.FourCC("Acrs");

        /// <summary>A footman of player 0.</summary>
        private static Unit Made(FakeWorld world, int typeId)
        {
            return Unit.Of(world.NewUnit(typeId, slot: 0))!;
        }

        /// <summary>IsHidden reads ShowUnit's state and sets it.</summary>
        public static void Hidden(FakeWorld world)
        {
            var unit = Made(world, Footman);
            Expect.True(!unit.IsHidden, "shown at first");
            unit.IsHidden = true;
            Expect.True(unit.IsHidden, "hidden");
            Expect.True(world.IsHidden(unit.Handle), "the game was asked");
            unit.IsHidden = false;
            Expect.True(!unit.IsHidden && !world.IsHidden(unit.Handle), "shown again");
        }

        /// <summary>HasCollision is true until set, and the set reaches the game.</summary>
        public static void Collision(FakeWorld world)
        {
            var unit = Made(world, Footman);
            Expect.True(unit.HasCollision, "true by default");
            Expect.True(!world.NoPathing.Contains(unit.Handle), "the game has pathing on");
            unit.HasCollision = false;
            Expect.True(!unit.HasCollision, "off");
            Expect.True(world.NoPathing.Contains(unit.Handle), "the game was told");
            unit.HasCollision = true;
            Expect.True(unit.HasCollision && !world.NoPathing.Contains(unit.Handle), "on again");
        }

        /// <summary>IsInvulnerable reads and sets SetUnitInvulnerable's state.</summary>
        public static void Invulnerable(FakeWorld world)
        {
            var unit = Made(world, Footman);
            Expect.True(!unit.IsInvulnerable, "vulnerable at first");
            unit.IsInvulnerable = true;
            Expect.True(unit.IsInvulnerable && world.IsInvulnerable(unit.Handle), "invulnerable");
            unit.IsInvulnerable = false;
            Expect.True(!unit.IsInvulnerable, "vulnerable again");
        }

        /// <summary>A flyer is flying and not ground; a footman the other way.</summary>
        public static void FlyingAndGround(FakeWorld world)
        {
            var footman = Made(world, Footman);
            var gryphon = Made(world, Gryphon);
            world.MakeFlying(gryphon.Handle);
            Expect.True(!footman.IsFlying && footman.IsGround, "a footman is ground");
            Expect.True(gryphon.IsFlying && !gryphon.IsGround, "a gryphon flies");
        }

        /// <summary>DefenseType maps the game's number to the enum.</summary>
        public static void Defense(FakeWorld world)
        {
            var unit = Made(world, Footman);
            Expect.True(unit.LiveDefenseType == DefenseType.Normal, "normal until set");
            world.MakeDefenseType(unit.Handle, 2);
            Expect.True(unit.LiveDefenseType == DefenseType.Large, "2 is large");
            world.MakeDefenseType(unit.Handle, 5);
            Expect.True(unit.LiveDefenseType == DefenseType.Hero, "5 is hero");
            world.MakeDefenseType(unit.Handle, 0);
            Expect.True(unit.LiveDefenseType == DefenseType.Small, "0 is small");
        }

        /// <summary>Expire gives a timed life that ticks in simulated time and kills the unit when it runs out.</summary>
        public static void Expire(FakeWorld world)
        {
            var unit = Made(world, Footman);
            unit.Expire(5.0f);
            Expect.True(unit.IsSummoned, "a timed life makes it a summon");
            Expect.Near(5.0f, world.TimedLives[unit.Handle], "the game's timed life");
            world.Advance(4.0f);
            Expect.True(unit.IsAlive, "alive after 4 s");
            world.Advance(0.5f);
            Expect.True(unit.IsAlive, "alive after 4.5 s");
            world.Advance(0.6f);
            Expect.True(!unit.IsAlive, "dead after 5.1 s");
        }

        /// <summary>A second Expire restarts the time, and seconds of 0 do nothing.</summary>
        public static void ExpireRestarts(FakeWorld world)
        {
            var unit = Made(world, Footman);
            unit.Expire(0.0f);
            Expect.True(!world.TimedLives.ContainsKey(unit.Handle), "0 seconds gives none");
            unit.Expire(2.0f);
            world.Advance(1.5f);
            unit.Expire(3.0f);
            world.Advance(2.0f);
            Expect.True(unit.IsAlive, "alive at 3.5 s");
            world.Advance(1.5f);
            Expect.True(!unit.IsAlive, "dead at 5 s");
        }

        /// <summary>AddAbility makes the ability permanent unless told not to, by id and by class.</summary>
        public static void AddAbilityPermanent(FakeWorld world)
        {
            var kept = Made(world, Footman);
            var plain = Made(world, Footman);
            world.AbilityCalls.Clear();
            kept.AddAbility(Curse);
            Expect.True(world.AbilityCalls.Contains("permanent " + Curse), "permanent by default");
            world.AbilityCalls.Clear();
            plain.AddAbility(Curse, false);
            Expect.True(plain.HasAbility(Curse), "it has the ability");
            Expect.True(!world.AbilityCalls.Contains("permanent " + Curse), "not made permanent");
        }

        /// <summary>A unit the game has removed reads false and ignores a set.</summary>
        public static void GoneUnit(FakeWorld world)
        {
            var unit = Made(world, Footman);
            unit.HasCollision = false;
            unit.Remove();
            unit.IsHidden = true;
            unit.IsInvulnerable = true;
            unit.HasCollision = true;
            unit.Expire(3.0f);
            Expect.True(!unit.IsHidden && !unit.IsInvulnerable && !unit.IsFlying && !unit.IsGround, "reads false");
            Expect.True(!unit.HasCollision, "the value last set stays");
            Expect.True(unit.LiveDefenseType == DefenseType.Normal, "normal");
        }
    }
}
