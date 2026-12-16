using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check damage: its order of reactions, the amount a reaction changes, a damage inside a damage, and removal mid-dispatch.</summary>
    public static class DamageCases
    {
        /// <summary>Checks that the log is exactly the expected lines, in order.</summary>
        private static void ExpectLog(string[] expected, string what)
        {
            Expect.Equal(expected.Length, TestLog.Lines.Count, what + ": line count");
            for (var i = 0; i < expected.Length; i++)
            {
                Expect.Equal(expected[i], TestLog.Lines[i], what + ": line " + i);
            }
        }

        /// <summary>Registers the striker and the dummy, a game component and a player component for each of the two players.</summary>
        private static void Arena()
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("H001"), () => new Striker());
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            Game.Instance.Add(new GameWatch());
            Player.Get(0).Add(new PlayerWatch("p0"));
            Player.Get(1).Add(new PlayerWatch("p1"));
        }

        /// <summary>Damage runs the source's type and components, then the target's, the game's, then the target's player and the source's player.</summary>
        public static void Order(FakeWorld world)
        {
            Arena();
            var striker = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), slot: 0))!;
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            TestLog.Lines.Clear();
            var amount = Inbound.Damaged(dummy.Handle, striker.Handle, 100f, true);
            ExpectLog(new string[] { "striker dealt", "striker comp dealt", "dummy damaged", "dummy comp damaged", "game damaged", "p1 damaged", "p0 damaged" }, "the log");
            Expect.Near(100f, amount, "the amount");
        }

        /// <summary>A target component that halves the damage makes the call return the halved amount.</summary>
        public static void ChangeAmount(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            dummy.Add(new Halver());
            Expect.Near(50f, Inbound.Damaged(dummy.Handle, null, 100f, true), "the amount after the halving");
        }

        /// <summary>With no reaction anywhere, damage between units the runtime does not hold returns the amount and makes no objects.</summary>
        public static void UnknownUnits(FakeWorld world)
        {
            var target = world.NewUnit(ObjectTypes.FourCC("ofoo"));
            var source = world.NewUnit(ObjectTypes.FourCC("ofoo"));
            Expect.Near(100f, Inbound.Damaged(target, source, 100f, true), "the amount");
            Expect.True(KnownUnits.Find(target) == null, "the target is not made");
            Expect.True(KnownUnits.Find(source) == null, "the source is not made");
        }

        /// <summary>Unit.Damage asks the game to deal the damage with the game's numbers: magic, spells and no sound unless given.</summary>
        public static void DealFromCode(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1))!;
            var plain = source.Damage(target, 10f);
            Expect.True(plain != null, "the damage was dealt");
            Expect.Equal(1, world.Dealt.Count, "the damage the game was asked to deal");
            Expect.Equal("10 attack:False ranged:False 0 14 0", world.Dealt[0], "the plain damage's numbers");
            source.Damage(target, 5f, DamageKind.Fire, AttackType.Siege, isAttack: true, ranged: true, sound: WeaponSound.MetalLightChop);
            Expect.Equal("5 attack:True ranged:True 3 8 1", world.Dealt[1], "the given numbers");
        }

        /// <summary>Unit.Damage carries its area and power to the damage the reactions see and the call returns; damage the game made, and a call with neither given, is no area's with a power of 1.</summary>
        public static void DealAreaAndPower(FakeWorld world)
        {
            var watch = new AreaWatch();
            Game.Instance.Add(watch);
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1))!;
            var area = source.Damage(target, 5f, area: true, power: 0.5f);
            var plain = source.Damage(target, 5f);
            Inbound.Damaged(target.Handle, source.Handle, 5f, false);
            Expect.Equal("area 5|plain 10|plain 10", string.Join("|", watch.Seen), "what the reactions saw");
            Expect.True(area!.IsArea && plain!.IsArea == false, "the damage each call returned: area");
            Expect.Near(0.5f, area.Power, "the returned power");
            Expect.Near(1f, plain!.Power, "the default power");
        }

        /// <summary>Damage from code to a dead unit gives null: the game answers true, but deals nothing and fires no event (seen 10-31). The hit that kills is dealt.</summary>
        public static void DealToTheDead(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var handle = world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1);
            var target = Unit.Of(handle)!;
            world.SetLife(handle, 20f);
            Expect.True(source.Damage(target, 30f) != null, "the hit that killed was dealt");
            Expect.True(!target.IsAlive, "the target died");
            Expect.True(source.Damage(target, 30f) == null, "nothing was dealt to the dead");
        }

        /// <summary>Damage dealt from code runs the reactions inside the call, and returns the damage they saw.</summary>
        public static void DealRunsReactions(FakeWorld world)
        {
            Arena();
            var striker = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), slot: 0))!;
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            dummy.Add(new Halver());
            TestLog.Lines.Clear();
            var damage = striker.Damage(dummy, 100f);
            Expect.True(TestLog.Lines.Contains("dummy damaged"), "the target's reaction ran");
            Expect.Same(dummy, damage!.Target, "the damage's target");
            Expect.Same(striker, damage.Source, "the damage's source");
            Expect.Near(50f, damage.Amount, "the amount after the reactions");
        }

        /// <summary>Damage dealt from code as an attack reads as one in the reactions, although the game's event says it is not.</summary>
        public static void DealIsAttack(FakeWorld world)
        {
            var watch = new AttackWatch();
            Game.Instance.Add(watch);
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1))!;
            source.Damage(target, 5f, isAttack: true);
            source.Damage(target, 5f);
            Expect.Equal("attack|no attack", string.Join("|", watch.Seen), "what the reactions saw");
        }

        /// <summary>Damage from a unit to a destructable asks the game to deal it with the game's numbers, the source and the destructable's handles.</summary>
        public static void DealToDestructable(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var handle = world.NewDestructable(ObjectTypes.FourCC("dfoo"));
            var target = Destructable.Of(handle)!;
            source.Damage(target, 10f);
            Expect.Equal(1, world.DealtToDestructables.Count, "the damage the game was asked to deal");
            Expect.Same(source.Handle, world.DealtToDestructableSources[0], "the source");
            Expect.Same(handle, world.DealtToDestructableTargets[0], "the destructable");
            Expect.Equal("10 attack:False ranged:False 0 14 0", world.DealtToDestructables[0], "the plain damage's numbers");
            source.Damage(target, 5f, DamageKind.Fire, AttackType.Siege, isAttack: true, ranged: true, sound: WeaponSound.MetalLightChop);
            Expect.Equal("5 attack:True ranged:True 3 8 1", world.DealtToDestructables[1], "the given numbers");
            Expect.Equal(0, world.Dealt.Count, "nothing was dealt to a unit");
        }

        /// <summary>Damage to a destructable that has ended deals nothing and raises no error.</summary>
        public static void DealToDestructableGone(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Destructable.Of(world.NewDestructable(ObjectTypes.FourCC("dfoo")))!;
            target.Remove();
            Expect.True(target.HasEnded, "the destructable has ended");
            source.Damage(target, 10f);
            Expect.Equal(0, world.DealtToDestructables.Count, "the damage the game was asked to deal");
            Expect.Equal(0, world.Logged.Count, "the lines logged");
        }

        /// <summary>Damage to a destructable takes its life by the amount whatever the attack and damage type, as the game does (no armor), and leaves it at 0.5 or 0.41 alive.</summary>
        public static void DestructableTakesLife(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var handle = world.NewDestructable(ObjectTypes.FourCC("dfoo"));
            var target = Destructable.Of(handle)!;
            Expect.Near(50f, target.Life, "the life at the start");
            source.Damage(target, 10f);
            Expect.Near(40f, target.Life, "a spell's magic");
            source.Damage(target, 10f, DamageKind.Normal, AttackType.Normal, isAttack: true);
            Expect.Near(30f, target.Life, "an attack");
            source.Damage(target, 7.5f, DamageKind.Fire, AttackType.Siege, isAttack: true, ranged: true);
            Expect.Near(22.5f, target.Life, "a fraction, with other types");
            source.Damage(target, 0f);
            source.Damage(target, -20f);
            Expect.Near(22.5f, target.Life, "0 and a negative amount take nothing and heal nothing");
            source.Damage(target, 22.09f);
            Expect.Near(0.41f, target.Life, "0.41 is left");
            Expect.True(target.IsAlive, "and lives");
        }

        /// <summary>Damage that leaves a destructable 0.405 or less kills it inside the call: its life reads 0 and its death reactions run once; a hit on the dead takes nothing and runs nothing.</summary>
        public static void DestructableDies(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Destructable.Of(world.NewDestructable(ObjectTypes.FourCC("dfoo")))!;
            target.Add(new GatePart());
            TestLog.Lines.Clear();
            source.Damage(target, 49.6f);
            Expect.Near(0f, target.Life, "0.4 left is dead");
            Expect.True(!target.IsAlive, "not alive");
            Expect.Equal(1, TestLog.Lines.Count, "its death ran inside the call");
            source.Damage(target, 10f);
            Expect.Equal(1, TestLog.Lines.Count, "a hit on the dead runs nothing");
            Expect.Near(0f, target.Life, "and it stays at 0");
            var big = Destructable.Of(world.NewDestructable(ObjectTypes.FourCC("dfoo")))!;
            source.Damage(big, 5000f);
            Expect.Near(0f, big.Life, "an overkill reads 0");
            Expect.True(!big.IsAlive, "and is dead");
        }

        /// <summary>An invulnerable destructable takes no damage, however much, though the call is recorded.</summary>
        public static void DestructableInvulnerableTakesNone(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Destructable.Of(world.NewDestructable(ObjectTypes.FourCC("dfoo")))!;
            target.Invulnerable = true;
            source.Damage(target, 5000f);
            Expect.Near(50f, target.Life, "its life");
            Expect.True(target.IsAlive, "alive");
            Expect.Equal(1, world.DealtToDestructables.Count, "the call was made");
        }

        /// <summary>When the game deals nothing, Unit.Damage returns null.</summary>
        public static void DealRefused(FakeWorld world)
        {
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1))!;
            world.RefuseDamage = true;
            Expect.True(source.Damage(target, 10f) == null, "nothing was dealt");
        }

        /// <summary>The world is asked to deliver damage only once a class overrides OnDamaged.</summary>
        public static void Listen(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.Damage), "Damage is not listened for before a class needs it");
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            Expect.True(world.Listening.Contains(GameEvent.Damage), "Damage is listened for");
        }

        /// <summary>A damage dealt from inside OnDamaged runs fully inside the call, and the outer damage keeps its own amount.</summary>
        public static void Nested(FakeWorld world)
        {
            Arena();
            var striker = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), slot: 0))!;
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            dummy.Get<DummyComp>()!.Reply = striker.Handle;
            TestLog.Lines.Clear();
            var amount = Inbound.Damaged(dummy.Handle, striker.Handle, 100f, true);
            ExpectLog(new string[] { "striker dealt", "striker comp dealt", "dummy damaged", "dummy comp damaged", "game damaged", "p0 damaged", "p1 damaged", "game damaged", "p1 damaged", "p0 damaged" }, "the log");
            Expect.Near(100f, amount, "the outer amount");
        }

        /// <summary>A reaction that removes its own unit stops the unit's later reactions, nothing is reported, and the map's reactions still run.</summary>
        public static void ActorEndsMidDispatch(FakeWorld world)
        {
            Arena();
            var striker = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), slot: 0))!;
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            dummy.Add(new Remover());
            dummy.Add(new B());
            TestLog.Lines.Clear();
            var amount = Inbound.Damaged(dummy.Handle, striker.Handle, 100f, true);
            ExpectLog(new string[] { "striker dealt", "striker comp dealt", "dummy damaged", "dummy comp damaged", "game damaged", "p1 damaged", "p0 damaged" }, "the log");
            Expect.Equal(0, world.Logged.Count, "the lines logged");
            Expect.True(dummy.HasEnded, "the dummy has ended");
            Expect.Near(100f, amount, "the amount");
        }

        /// <summary>Damage between two units of one player runs that player's reactions once.</summary>
        public static void SamePlayer(FakeWorld world)
        {
            Arena();
            var striker = Unit.Of(world.NewUnit(ObjectTypes.FourCC("H001"), slot: 0))!;
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 0))!;
            TestLog.Lines.Clear();
            Inbound.Damaged(dummy.Handle, striker.Handle, 100f, true);
            ExpectLog(new string[] { "striker dealt", "striker comp dealt", "dummy damaged", "dummy comp damaged", "game damaged", "p0 damaged" }, "the log");
        }

        /// <summary>The tag given to Unit.Damage is the damage's Tag inside the reactions, as well as on the damage it returns.</summary>
        public static void DealTagInReactions(FakeWorld world)
        {
            var watch = new TagWatch();
            Game.Instance.Add(watch);
            var source = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 0))!;
            var target = Unit.Of(world.NewUnit(ObjectTypes.FourCC("ofoo"), slot: 1))!;
            var tag = new object();
            var damage = source.Damage(target, 5f, tag: tag);
            Expect.Equal(1, watch.Seen.Count, "the damages the reaction saw");
            Expect.Same(tag, watch.Seen[0], "the Tag inside OnUnitDamaged");
            Expect.Same(tag, damage!.Tag, "the Tag of the returned damage");
        }

        /// <summary>A reaction that throws is reported, and the reactions after it still run.</summary>
        public static void ErrorIsolated(FakeWorld world)
        {
            ObjectTypes.Unit(ObjectTypes.FourCC("h000"), () => new Dummy());
            var dummy = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h000"), slot: 1))!;
            dummy.Add(new A());
            dummy.Add(new B());
            TestLog.Lines.Clear();
            Inbound.Damaged(dummy.Handle, null, 100f, true);
            ExpectLog(new string[] { "dummy damaged", "dummy comp damaged", "b damaged" }, "the log");
            Expect.Equal(1, world.Logged.Count, "the lines logged");
            Expect.Equal("Moonwell: A.OnDamaged failed: boom", world.Logged[0], "the error line");
        }
    }

    /// <summary>A game component that records the Tag of each damage it sees.</summary>
    public class TagWatch : GameComponent
    {
        /// <summary>The Tag of each damage, in order.</summary>
        public readonly System.Collections.Generic.List<object?> Seen = new System.Collections.Generic.List<object?>();

        /// <summary>Records the damage's Tag.</summary>
        public override void OnUnitDamaged(Damage damage)
        {
            Seen.Add(damage.Tag);
        }
    }

    /// <summary>A game component that records whether each damage it sees is an area's, and its power.</summary>
    public class AreaWatch : GameComponent
    {
        /// <summary>"area" or "plain" with ten times the power, for each damage, in order.</summary>
        public readonly System.Collections.Generic.List<string> Seen = new System.Collections.Generic.List<string>();

        /// <summary>Records the damage.</summary>
        public override void OnUnitDamaged(Damage damage)
        {
            Seen.Add((damage.IsArea ? "area " : "plain ") + (int)(damage.Power * 10.0f));
        }
    }

    /// <summary>A game component that records whether each damage it sees is an attack.</summary>
    public class AttackWatch : GameComponent
    {
        /// <summary>"attack" or "no attack" for each damage, in order.</summary>
        public readonly System.Collections.Generic.List<string> Seen = new System.Collections.Generic.List<string>();

        /// <summary>Records the damage.</summary>
        public override void OnUnitDamaged(Damage damage)
        {
            Seen.Add(damage.IsAttack ? "attack" : "no attack");
        }
    }
}
