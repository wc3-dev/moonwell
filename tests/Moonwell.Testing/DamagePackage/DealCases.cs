namespace Moonwell.Testing
{
    /// <summary>Cases that check damage dealt from code, and chains of hits dealt from reactions.</summary>
    public static class DealCases
    {
        /// <summary>Makes another TargetUnit for a slot.</summary>
        private static TargetUnit Another(FakeWorld world, int slot)
        {
            return (TargetUnit)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h001"), slot: slot))!;
        }

        /// <summary>Unit.Damage returns the hit, marked as code with its tag and type, after the target lost the amount.</summary>
        public static void DealReturnsHit(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            var hit = (Hit?)source.Damage(target, 30f, DamageKind.Fire, tag: "t");
            Expect.True(hit != null, "a hit is returned");
            Expect.True(hit!.IsCode, "the hit is code's");
            Expect.True((string?)hit.Tag == "t", "the hit has the tag");
            Expect.Equal((int)DamageKind.Fire, (int)hit.DamageKind, "the damage type");
            Expect.Near(30f, hit.Original, "the original amount");
            Expect.Near(70f, fake.Body(target.Handle).Life, "the target lost 30");
        }

        /// <summary>Two units that hit back after armor through the raw native, not Unit.Damage: the chain still ends at 8 hits, the ninth is set to 0 and runs no reaction, and one error is reported.</summary>
        public static void RawDealChainCut(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            var other = Another(world, 0);
            var taken = 0;
            target.Taken = hit =>
            {
                taken++;
                if (taken < 40)
                {
                    fake.Deal(target.Handle, hit.Source!.Handle, 1f, false, false, 0, 4, 0);
                }
            };
            other.Taken = hit =>
            {
                taken++;
                if (taken < 40)
                {
                    fake.Deal(other.Handle, hit.Source!.Handle, 1f, false, false, 0, 4, 0);
                }
            };
            fake.Hit(other.Handle, target.Handle, 1f, damageType: 4);
            Expect.Equal(8, taken, "eight hits in the chain");
            Expect.Equal(1, world.Logged.Count, "one error is reported");
            Expect.True(world.Logged[0].Contains("a chain of 8"), "the report: " + world.Logged[0]);
            Expect.Near(192f, fake.Body(target.Handle).Life + fake.Body(other.Handle).Life, "the eight hits took 1 each and the ninth nothing");
        }

        /// <summary>A damage event with no target, and a death with no dying unit, run no reaction and report nothing, in the package and in core; a hit after them still runs its stages.</summary>
        public static void EventWithNoTarget(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            fake.HitWithNoTarget(source.Handle, 5f);
            fake.HitWithNoTarget(null, 5f);
            Expect.Equal(0, TestLog.Lines.Count, "no reaction ran for an event with no target");
            Expect.Near(5f, Inbound.Damaged(null!, source.Handle, 5f, false), "core gives the amount back, unchanged");
            Inbound.Died(null!, source.Handle);
            var told = 0;
            var logged = 0;
            for (var i = 0; i < world.Printed.Count; i++)
            {
                if (world.Printed[i].Contains("gave a"))
                {
                    told++;
                }
            }

            for (var i = 0; i < world.Logged.Count; i++)
            {
                if (world.Logged[i].Contains("gave a"))
                {
                    logged++;
                }
            }
#if DEBUG
            Expect.Equal(1, told, "a development build says it once on the screen, whatever the number of events");
            Expect.Equal(1, logged, "and once in the log");
            Expect.True(world.Printed[0].Contains("damaging") && world.Printed[0].Contains("amount 5"), "with the stage and the amount: " + world.Printed[0]);
#else
            Expect.Equal(0, told + logged, "a release build says nothing");
#endif
            Expect.Equal(told, world.Logged.Count, "and nothing else was reported");
            Expect.True(KnownUnits.Find(null) == null, "nothing is known of no unit");
            var hit = (Hit?)source.Damage(target, 30f);
            Expect.True(hit != null, "a hit after them is dealt");
            Expect.Near(70f, fake.Body(target.Handle).Life, "and takes its life");
        }

        /// <summary>A hit of 0 from code is what the map asked for: it runs every stage, and Unit.Damage returns it.</summary>
        public static void CodeDealOfZeroRuns(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var hit = source.Damage(target, 0f);
            Expect.True(hit != null, "a hit is returned");
            Expect.True(TestLog.Lines.Contains("target taking") && TestLog.Lines.Contains("target taken"), "the target's reactions ran");
        }

        /// <summary>Magic from code on a spell-immune unit deals nothing, so Unit.Damage returns null, as the guide says.</summary>
        public static void DealStoppedReturnsNull(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            fake.Body(target.Handle).Immune = true;
            var hit = source.Damage(target, 10f);
            Expect.True(hit == null, "Unit.Damage returned null");
            Expect.Near(100f, fake.Body(target.Handle).Life, "the immune target lost nothing");
        }

        /// <summary>The attack type given to Unit.Damage reaches the game in its number, and a hit with none is a spell's.</summary>
        public static void DealAttackType(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            var during = -1;
            target.Taking = hit => during = fake.EventAttackType();
            var siege = (Hit?)source.Damage(target, 10f, attackType: AttackType.Siege);
            Expect.Equal(3, during, "the game's attack type of the siege hit");
            Expect.Equal((int)AttackType.Siege, (int)siege!.AttackType, "the hit's attack type");
            Expect.True(!siege.IsSpell, "a siege hit is not a spell's");
            var plain = (Hit?)source.Damage(target, 10f);
            Expect.Equal(0, during, "the game's attack type of a hit with none");
            Expect.Equal((int)AttackType.Spells, (int)plain!.AttackType, "the hit's default attack type");
            Expect.True(plain.IsSpell, "a hit with none is a spell's");
        }

        /// <summary>With no reaction anywhere, the first Unit.Damage makes the package listen, so the hit is filled in.</summary>
        public static void DealStartsListening(FakeWorld world)
        {
            var fake = new FakeDamageWorld();
            DamageSystem.Install(fake);
            ObjectTypes.Unit(ObjectTypes.FourCC("h002"), () => new Unit());
            var first = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h002"), slot: 0))!;
            var second = Unit.Of(world.NewUnit(ObjectTypes.FourCC("h002"), slot: 1))!;
            Expect.True(!fake.Listening, "not listening before");
            var hit = first.Damage(second, 10f);
            Expect.True(fake.Listening, "listening after");
            Expect.True(hit != null, "a hit is returned");
        }

        /// <summary>Damage dealt before armor runs whole inside the outer hit, before the outer's after armor.</summary>
        public static void DealInsideReactionNests(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            Hit? inner = null;
            var sourceLifeInTaken = 0f;
            target.Taking = hit =>
            {
                if (inner == null)
                {
                    inner = (Hit?)target.Damage(source, 5f, DamageKind.Normal);
                }
            };
            target.Taken = hit => sourceLifeInTaken = fake.Body(source.Handle).Life;
            fake.Hit(source.Handle, target.Handle, 10f, damageType: 4);
            Expect.True(inner != null && inner.IsCode, "the inner hit was dealt");
            Expect.Near(95f, sourceLifeInTaken, "the inner hit landed before the outer's after armor");
        }

        /// <summary>Two units that hit back after armor make a chain of 8 hits, then the next is refused and reported once.</summary>
        public static void ChainCut(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            var other = Another(world, 0);
            var taken = 0;
            target.Taken = hit =>
            {
                taken++;
                target.Damage(hit.Source!, 1f, DamageKind.Normal);
            };
            other.Taken = hit =>
            {
                taken++;
                other.Damage(hit.Source!, 1f, DamageKind.Normal);
            };
            fake.Hit(other.Handle, target.Handle, 1f, damageType: 4);
            Expect.Equal(8, taken, "eight hits in the chain");
            Expect.Equal(1, world.Logged.Count, "one error is reported");
            Expect.True(world.Logged[0].Contains("a chain of 8"), "the report: " + world.Logged[0]);
        }

        /// <summary>Hitting back from core's OnDamaged counts too: with the package, the chain stops at 8.</summary>
        public static void ChainThroughOnDamaged(FakeWorld world)
        {
            var fake = new FakeDamageWorld();
            DamageSystem.Install(fake);
            ObjectTypes.Unit(ObjectTypes.FourCC("h003"), () => new CoreHitback());
            var first = (CoreHitback)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h003"), slot: 0))!;
            var second = (CoreHitback)Unit.Of(world.NewUnit(ObjectTypes.FourCC("h003"), slot: 1))!;
            CoreHitback.Count = 0;
            fake.Hit(first.Handle, second.Handle, 1f, damageType: 4);
            Expect.Equal(8, CoreHitback.Count, "eight hits in the chain");
            Expect.Equal(1, world.Logged.Count, "one error is reported");
            Expect.True(world.Logged[0].Contains("a chain of 8"), "the report: " + world.Logged[0]);
        }

        /// <summary>The same with OnHurt, across 0 s timers: the chain still stops at 8.</summary>
        public static void ChainAcrossFrames(FakeWorld world)
        {
            StageCases.Arena(world, out var source, out var target);
            var fake = StageCases.Fake;
            var other = Another(world, 0);
            var hurt = 0;
            target.Hurt = hit =>
            {
                hurt++;
                target.Damage(hit.Source!, 1f, DamageKind.Normal);
            };
            other.Hurt = hit =>
            {
                hurt++;
                other.Damage(hit.Source!, 1f, DamageKind.Normal);
            };
            fake.Hit(other.Handle, target.Handle, 1f, damageType: 4);
            var rounds = 0;
            while (fake.RunZero() && rounds < 20)
            {
                rounds++;
            }

            Expect.Equal(8, hurt, "eight hits landed");
            Expect.Equal(1, world.Logged.Count, "one error is reported");
            Expect.True(world.Logged[0].Contains("a chain of 8"), "the report: " + world.Logged[0]);
        }
    }

    /// <summary>A unit whose core OnDamaged hits the source back for 1, counting every hit it takes.</summary>
    public class CoreHitback : Unit
    {
        /// <summary>The hits every CoreHitback has taken.</summary>
        public static int Count;

        /// <summary>Counts the hit and hits back.</summary>
        public override void OnDamaged(Damage damage)
        {
            Count++;
            if (damage.Source != null)
            {
                this.Damage(damage.Source, 1f, DamageKind.Normal);
            }
        }
    }
}
