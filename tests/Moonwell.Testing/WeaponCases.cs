namespace Moonwell.Testing
{
    /// <summary>Cases for a unit's weapons (J296): the base damage, dice, cooldown and range of each, the acquisition range, and how they sit with the stats that work on the same numbers.</summary>
    public static class WeaponCases
    {
        private sealed class Holder : GameComponent
        {
        }

        private static readonly int TypeId = ObjectTypes.FourCC("s0w1");

        private static readonly int DummyId = ObjectTypes.FourCC("s0w2");

        private static Unit Made(Simulation sim, float x = 0.0f)
        {
            sim.SetNumbers(TypeId, new UnitNumbers
            {
                Life = 500.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10, DamageDice = 2, DamageSides = 6, AcquisitionRange = 200.0f,
                SecondDamage = 4, SecondDamageDice = 1, SecondDamageSides = 3, SecondAttackCooldown = 2.5f, SecondAttackRange = 600.0f,
            });
            return Unit.Create(TypeId, Player.One, x, 0.0f, Game.Instance);
        }

        /// <summary>Each weapon reads its own numbers (the first from the type's first attack, the second from its second), and each is set on its own: the first weapon's base damage moves the middle of its white damage and the dice move it too, the second weapon's leaves the first alone.</summary>
        public static void ReadAndSet(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Made(sim);
            var first = unit.Weapon(0);
            var second = unit.Weapon(1);
            Expect.Equal(10, first.BaseDamage, "the first weapon's base damage");
            Expect.Equal(2, first.DiceCount, "its dice");
            Expect.Equal(6, first.DiceSides, "its sides");
            Expect.Near(1.0f, first.Cooldown, "its cooldown");
            Expect.Near(100.0f, first.Range, "its range");
            Expect.Equal(4, second.BaseDamage, "the second weapon's base damage");
            Expect.Equal(1, second.DiceCount, "its dice");
            Expect.Equal(3, second.DiceSides, "its sides");
            Expect.Near(2.5f, second.Cooldown, "its cooldown");
            Expect.Near(600.0f, second.Range, "its range");
            Expect.Equal(0, first.Index, "the first is 0");
            Expect.Equal(1, second.Index, "the second is 1");
            Expect.Equal(1, unit.Weapon(7).Index, "any other number is the second");

            first.BaseDamage = 25;
            Expect.Equal(25, first.BaseDamage, "set");
            Expect.Near(25.0f + 7.0f, sim.World.AverageDamageOf(unit.Handle), "the middle of the white damage is the base and the middle of the dice");
            first.DiceCount = 3;
            first.DiceSides = 4;
            Expect.Equal(25, first.BaseDamage, "the dice leave the base");
            Expect.Near(25.0f + 7.5f, sim.World.AverageDamageOf(unit.Handle), "the middle follows the dice");
            second.BaseDamage = 50;
            second.DiceCount = 0;
            second.Cooldown = 4.0f;
            Expect.Equal(50, second.BaseDamage, "the second weapon set");
            Expect.Near(4.0f, second.Cooldown, "its cooldown set");
            Expect.Near(32.5f, sim.World.AverageDamageOf(unit.Handle), "the first weapon's damage is where it was");
            Expect.Near(1.0f, first.Cooldown, "and its cooldown");
            first.Cooldown = 0.5f;
            Expect.Near(0.5f, unit.LiveAttackCooldown, "the unit's own cooldown read is the first weapon's");
        }

        /// <summary>A weapon's attack range: set on the first weapon it is the number read and the game's, the acquisition range is not moved by it, a negative number is 0 and the second weapon's range is refused and left.</summary>
        public static void RangeSet(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Made(sim);
            unit.Weapon(0).Range = 350.0f;
            Expect.Near(350.0f, unit.Weapon(0).Range, "set");
            Expect.Near(350.0f, sim.World.AttackRangeOf(unit.Handle), "the game's range");
            Expect.Near(200.0f, unit.AcquireRange, "the acquisition range stays");
            unit.Weapon(0).Range = -40.0f;
            Expect.Near(0.0f, unit.Weapon(0).Range, "never below 0");
            unit.AcquireRange = 450.0f;
            Expect.Near(450.0f, unit.AcquireRange, "the acquisition range is set");
            Expect.Near(450.0f, sim.World.AcquireRangeOf(unit.Handle), "in the game");
            unit.Weapon(1).Range = 10.0f;
            Expect.Near(600.0f, unit.Weapon(1).Range, "the second weapon's range is left");
            Expect.Near(0.0f, unit.Weapon(0).Range, "and the first's");
        }

        /// <summary>The weapon's damage and Stat.Damage: a percent and a flat of the stat stay on a base set here, the dice count in the middle the stat works from, and a base owned with SetBase moves by the same amount.</summary>
        public static void DamageWithStat(FakeWorld world)
        {
            var sim = Simulation.Start();
            var holder = Game.Instance.Add(new Holder());
            var unit = Made(sim);
            var handle = unit.Handle;
            Expect.Near(17.0f, unit.Get(Stat.Damage), "the stat reads the middle of the white damage");
            var percent = unit.Modify(Stat.Damage, holder, percent: 100.0f);
            Expect.Near(34.0f, unit.Get(Stat.Damage), "a percent on it");
            unit.Weapon(0).BaseDamage = 20;
            Expect.Near(54.0f, unit.Get(Stat.Damage), "the percent is of the new white damage, 27");
            Expect.Equal(20, unit.Weapon(0).BaseDamage, "the base damage is what was set, the stat's bonus is not in it");
            unit.Weapon(0).DiceCount = 0;
            Expect.Near(40.0f, unit.Get(Stat.Damage), "and of the dice's new middle");
            Expect.Equal(20, unit.Weapon(0).BaseDamage, "the base stays under it");
            percent.End();
            Expect.Near(20.0f, unit.Get(Stat.Damage), "no modifier, the base set");
            Expect.Near(0.0f, sim.World.BonusOf(handle, ObjectTypes.FourCC("AMWd")), "no bonus left");

            var owner = Made(sim, 500.0f);
            owner.SetBase(Stat.Damage, 40.0f);
            owner.Modify(Stat.Damage, 10.0f, heldBy: holder);
            Expect.Near(50.0f, owner.Get(Stat.Damage), "an owned base and a flat");
            owner.Weapon(0).BaseDamage = 5;
            Expect.Equal(5, owner.Weapon(0).BaseDamage, "the weapon's base is what was set");
            Expect.Near(22.0f, owner.Get(Stat.Damage), "the owned base moved by the same amount: it is not put back over the set");
        }

        /// <summary>The weapon's range and Stat.AttackRange: a bonus of the stat stays on a range set here, a percent is of it, the acquisition range the stat raised comes back as the number set here, and a base owned with SetBase is replaced.</summary>
        public static void RangeWithStat(FakeWorld world)
        {
            var sim = Simulation.Start();
            var holder = Game.Instance.Add(new Holder());
            var unit = Made(sim);
            var handle = unit.Handle;
            var flat = unit.Modify(Stat.AttackRange, 400.0f, heldBy: holder);
            Expect.Near(500.0f, unit.Weapon(0).Range, "the stat adds 400");
            Expect.Near(500.0f, unit.AcquireRange, "and raises the acquisition range to it");
            unit.Weapon(0).Range = 150.0f;
            Expect.Near(550.0f, unit.Weapon(0).Range, "a range set here is the base: the bonus stays on top");
            Expect.Near(150.0f, unit.GetBase(Stat.AttackRange), "the stat's base is the number set");
            Expect.Near(400.0f, unit.GetBonus(Stat.AttackRange), "and its bonus is the stat's");
            Expect.Near(550.0f, unit.AcquireRange, "the acquisition range follows the range");
            unit.AcquireRange = 700.0f;
            Expect.Near(700.0f, unit.AcquireRange, "an acquisition range above the range is taken");
            unit.AcquireRange = 300.0f;
            Expect.Near(550.0f, unit.AcquireRange, "one below it reads the range while the stat's part holds");
            flat.End();
            Expect.Near(150.0f, unit.Weapon(0).Range, "the bonus off: the base");
            Expect.Near(300.0f, unit.AcquireRange, "and the acquisition range that was set while it was raised");

            var percent = unit.Modify(Stat.AttackRange, holder, percent: 100.0f);
            unit.Weapon(0).Range = 300.0f;
            Expect.Near(600.0f, sim.World.AttackRangeOf(handle), "a percent is of the number set");
            percent.End();
            Expect.Near(300.0f, sim.World.AttackRangeOf(handle), "and gone with it");

            var owner = Made(sim, 500.0f);
            owner.SetBase(Stat.AttackRange, 200.0f);
            owner.Modify(Stat.AttackRange, 50.0f, heldBy: holder);
            owner.Weapon(0).Range = 120.0f;
            Expect.Near(170.0f, sim.World.AttackRangeOf(owner.Handle), "an owned base is the number set, the bonus on it");
            Expect.Near(120.0f, owner.GetBase(Stat.AttackRange), "the base");
        }

        /// <summary>A weapon's cooldown and Stat.AttackSpeed work on separate numbers: the cooldown set reads back whatever the stat says, and a played unit swings every cooldown over one plus the bonus.</summary>
        public static void CooldownAndSpeed(FakeWorld world)
        {
            var sim = Simulation.Start();
            var holder = Game.Instance.Add(new Holder());
            sim.SetNumbers(DummyId, new UnitNumbers { Life = 100000.0f, MoveSpeed = 0.0f });
            var unit = Made(sim);
            var target = Unit.Create(DummyId, Player.Two, 50.0f, 0.0f, Game.Instance);
            unit.Weapon(0).Cooldown = 2.0f;
            unit.Weapon(0).BaseDamage = 10;
            unit.Weapon(0).DiceCount = 0;
            unit.OrderOn("attack", target);
            sim.Run(6.5f);
            var hits = 100000.0f - target.Life;
            Expect.Near(40.0f, hits, "swings at 0, 2, 4 and 6 s of 10 each");
            unit.Modify(Stat.AttackSpeed, 100.0f, heldBy: holder);
            Expect.Near(2.0f, unit.Weapon(0).Cooldown, "the attack speed bonus is not in the cooldown read");
            unit.Weapon(0).Cooldown = 1.0f;
            Expect.Near(1.0f, unit.Weapon(0).Cooldown, "a set after it reads as set");
            Expect.Near(100.0f, unit.Get(Stat.AttackSpeed), "and the stat is untouched");
            var before = target.Life;
            sim.Run(5.1f);
            Expect.True(before - target.Life >= 70.0f, "at a second's cooldown and twice the speed it swings every half second");
        }

        /// <summary>Once the unit is removed, a read gives 0 and a set does nothing.</summary>
        public static void Gone(FakeWorld world)
        {
            var sim = Simulation.Start();
            var unit = Made(sim);
            var weapon = unit.Weapon(0);
            Expect.Equal(10, weapon.BaseDamage, "read while there");
            unit.Remove();
            Expect.True(weapon.BaseDamage == 0 && weapon.DiceCount == 0 && weapon.DiceSides == 0 && weapon.Cooldown == 0.0f && weapon.Range == 0.0f, "none once removed");
            weapon.BaseDamage = 77;
            weapon.Cooldown = 9.0f;
            weapon.Range = 900.0f;
            unit.AcquireRange = 900.0f;
            Expect.Equal(0, weapon.BaseDamage, "a set does nothing");
            Expect.Near(0.0f, unit.AcquireRange, "nor on the acquisition range");
        }
    }
}
