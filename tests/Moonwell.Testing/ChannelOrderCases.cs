namespace Moonwell.Testing
{
    /// <summary>Cases for ordering a unit's own ability by its class: each of two abilities on one unit has an order of its own, and the order by class casts it.</summary>
    public static class ChannelOrderCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int One = ObjectTypes.FourCC("A0R1");
        private static readonly int Two = ObjectTypes.FourCC("A0R2");
        private static readonly int Kept = ObjectTypes.FourCC("A0R3");

        /// <summary>A spell of the cases.</summary>
        private sealed class SpellOne : Ability
        {
        }

        /// <summary>Another.</summary>
        private sealed class SpellTwo : Ability
        {
        }

        /// <summary>A third, with the order the map set.</summary>
        private sealed class SpellKept : Ability
        {
        }

        /// <summary>A simulation with a footman that has the three spells, each with a cooldown, and an order registered for each, as the build registers a Channel class's.</summary>
        private static Unit Arena(Simulation sim)
        {
            ObjectTypes.Ability(One, () => new SpellOne());
            ObjectTypes.Ability(Two, () => new SpellTwo());
            ObjectTypes.Ability(Kept, () => new SpellKept());
            ObjectTypes.AbilityOrder(One, "shockwave");
            ObjectTypes.AbilityOrder(Two, "stampede");
            ObjectTypes.AbilityOrder(Kept, "blizzard");
            sim.World.SetAbilityOrder(One, "shockwave");
            sim.World.SetAbilityOrder(Two, "stampede");
            sim.World.SetAbilityOrder(Kept, "blizzard");
            sim.SetNumbers(Footman, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f });
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.AddAbility<SpellOne>().LiveCooldown = 7.0f;
            unit.AddAbility<SpellTwo>().LiveCooldown = 9.0f;
            unit.AddAbility<SpellKept>().LiveCooldown = 11.0f;
            return unit;
        }

        /// <summary>Two abilities on one unit are each ordered by class and each casts its own: its cooldown starts and the other's does not; the order given is the ability's own.</summary>
        public static void TwoSpellsEachCastTheirOwn(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim);
            Expect.True(unit.OrderAt<SpellOne>(300.0f, 0.0f), "the first order is taken");
            Expect.Equal("shockwave", unit.LastOrder!.Name, "the first spell's own order");
            sim.Run(0.5f);
            Expect.True(unit.AbilityOf<SpellOne>().CooldownLeft > 0.0f, "the first went off");
            Expect.Near(0.0f, unit.AbilityOf<SpellTwo>().CooldownLeft, "and the second did not");
            Expect.True(unit.OrderAt<SpellTwo>(300.0f, 0.0f), "the second order is taken");
            Expect.Equal("stampede", unit.LastOrder!.Name, "the second spell's own order");
            sim.Run(0.5f);
            Expect.True(unit.AbilityOf<SpellTwo>().CooldownLeft > 0.0f, "the second went off");
            Expect.Near(0.0f, unit.AbilityOf<SpellKept>().CooldownLeft, "and the third did not");
        }

        /// <summary>Of two abilities of a unit with one order, the one added last casts, as the game does (seen 12-15); the other's cooldown does not start.</summary>
        public static void SameOrderLastAddedCasts(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim);
            sim.World.SetAbilityOrder(Two, "shockwave");
            Expect.True(unit.OrderAt<SpellOne>(300.0f, 0.0f), "the order is taken");
            sim.Run(0.5f);
            Expect.True(unit.AbilityOf<SpellTwo>().CooldownLeft > 0.0f, "the one added last went off");
            Expect.Near(0.0f, unit.AbilityOf<SpellOne>().CooldownLeft, "and the first did not");
        }

        /// <summary>An order the map set is the one the class is ordered with.</summary>
        public static void SetOrderIsKept(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim);
            Expect.True(unit.OrderAt<SpellKept>(300.0f, 0.0f), "the order is taken");
            Expect.Equal("blizzard", unit.LastOrder!.Name, "by the order it set");
            sim.Run(0.5f);
            Expect.True(unit.AbilityOf<SpellKept>().CooldownLeft > 0.0f, "it went off");
        }

        /// <summary>An order by class is false on a unit without the ability, and gives no order.</summary>
        public static void OrderByClassWithoutTheAbility(FakeWorld world)
        {
            var sim = Simulation.Start();
            Arena(sim);
            var bare = Unit.Create(Footman, Player.One, 500.0f, 0.0f, Game.Instance);
            var before = sim.OrdersOf(bare);
            Expect.True(!bare.OrderAt<SpellOne>(300.0f, 500.0f), "at a place");
            Expect.True(!bare.Order<SpellOne>(), "with none");
            Expect.True(!bare.OrderOn<SpellOne>(bare), "on a unit");
            Expect.Equal(before, sim.OrdersOf(bare), "no order was given");
        }
#if DEBUG

        /// <summary>A development build says, once for each class and call, which order fits a class of another kind, and says nothing for an order the game takes or was not seen to refuse.</summary>
        public static void WrongKindOfOrderIsSaid(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim);
            ObjectTypes.AbilityShape(One, 0);
            ObjectTypes.AbilityShape(Two, 1);
            ObjectTypes.AbilityShape(Kept, 3);
            unit.OrderAt<SpellOne>(300.0f, 0.0f);
            Expect.Equal(1, sim.Errors.From("OrderAt").Count, "a place for a class with no target is said");
            Expect.True(sim.Errors[0].Message.Contains("SpellOne takes no target") && sim.Errors[0].Message.Contains("use Order<SpellOne>()"), "and which call fits: " + sim.Errors[0].Message);
            unit.OrderAt<SpellOne>(300.0f, 0.0f);
            Expect.Equal(1, sim.Errors.Count, "once for the class and the call");
            unit.OrderAt<SpellTwo>(300.0f, 0.0f);
            Expect.Equal(2, sim.Errors.Count, "again for another class");
            Expect.True(sim.Errors[1].Message.Contains("use OrderOn<SpellTwo>(target)"), "a unit target: " + sim.Errors[1].Message);
            unit.Order<SpellTwo>();
            Expect.Equal(3, sim.Errors.Count, "and for another call on a class");
            unit.Order<SpellKept>();
            Expect.True(sim.Errors[3].Message.Contains("use OrderOn<SpellKept>(target) or OrderAt<SpellKept>(x, y)"), "a unit or a point with none: " + sim.Errors[3].Message);
            unit.OrderOn<SpellOne>(unit);
            Expect.Equal(5, sim.Errors.Count, "a unit for a class with no target is said as well");
            Expect.True(sim.Errors[4].Message.Contains("takes no target, so the game refuses an order on a unit") && sim.Errors[4].Message.Contains("use Order<SpellOne>()"), "and which call fits: " + sim.Errors[4].Message);
            var fine = sim.Errors.Count;
            unit.Order<SpellOne>();
            unit.OrderAt<SpellKept>(300.0f, 0.0f);
            unit.OrderOn<SpellKept>(unit);
            unit.OrderOn<SpellTwo>(unit);
            Expect.Equal(fine, sim.Errors.Count, "an order the game takes, or was not seen to refuse, is not said");
        }

        /// <summary>A class with no registered kind (a stock ability, a release build) is never said to be of the wrong kind.</summary>
        public static void UnknownKindIsQuiet(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Arena(sim);
            unit.OrderAt<SpellOne>(300.0f, 0.0f);
            unit.Order<SpellTwo>();
            Expect.Equal(0, sim.Errors.Count, "nothing said");
        }
#endif
    }
}
