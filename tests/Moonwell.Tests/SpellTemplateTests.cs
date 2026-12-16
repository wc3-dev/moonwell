using System.Linq;
using Moonwell.Spells;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The spell templates (decision 226) on the fake worlds: what each hits, when, and for how much. In .NET only (see Moonwell.Tests.csproj); the Spells build fixture loads them in Lua.</summary>
    public class SpellTemplateTests
    {
        private static readonly int Id = ObjectTypes.FourCC("A0SP");
        private static readonly int Wolf = ObjectTypes.FourCC("o0SW");

        private sealed class TestBlast : Blast
        {
            public TestBlast(bool around)
            {
                Radius = 300.0f;
                Damage = new PerLevel(50.0f, 100.0f);
                AroundCaster = around;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("hit " + (int)target.X);
        }

        private sealed class TestPulse : PulseChannel
        {
            public TestPulse()
            {
                Interval = 1.0f;
                Damage = 10.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("pulse");
        }

        private sealed class TestChain : Chain
        {
            public TestChain()
            {
                Damage = 100.0f;
                Jumps = 2;
                Falloff = 0.5f;
                Look = string.Empty;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("chain " + (int)target.X);
        }

        private sealed class SpiritWolf : Unit
        {
        }

        private sealed class TestSummon : Summon<SpiritWolf>
        {
            public TestSummon()
            {
                Count = 3;
                Lifetime = 30.0f;
                Limit = 4;
            }
        }

        private sealed class TestBolt : Bolt
        {
            public TestBolt()
            {
                Damage = 75.0f;
            }

            public bool Picky { get; set; }

            public override bool CanHit(Cast cast, Unit target) => !Picky && base.CanHit(cast, target);

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("bolt " + (int)target.X);
        }

        private sealed class TestDash : Dash
        {
            public TestDash()
            {
                Damage = 40.0f;
                Distance = 500.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("dash " + (int)target.Y);
        }

        private sealed class TestWave : Wave
        {
            public TestWave()
            {
                Damage = 30.0f;
                Distance = 700.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("wave " + (int)target.X);
        }

        private sealed class TestLeap : Leap
        {
            public TestLeap()
            {
                Damage = 60.0f;
                Radius = 200.0f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("leap " + (int)target.X);
        }

        private sealed class TestHeal : Blast
        {
            public TestHeal()
            {
                Radius = 300.0f;
                Heal = new PerLevel(30.0f, 60.0f);
                Affects = Affected.Allies;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("healed " + (int)target.X);
        }

        /// <summary>A template of the map's own that sends two hits of its own, a half and a whole, through Hit.</summary>
        private sealed class TestFan : Wave
        {
            public TestFan()
            {
                Damage = 100.0f;
            }

            public override void OnCast(Cast cast)
            {
                var found = Find.InRange<Unit>(cast.X, cast.Y, 100.0f, unit => CanHit(cast, unit));
                Hit(cast, found[0], 0.5f);
                Hit(cast, found[0], area: true);
            }
        }

        private sealed class TestJumps : Chain
        {
            public TestJumps()
            {
                Damage = 10.0f;
                Look = string.Empty;
                Jumps = new PerLevel(1.0f, 2.0f);
                JumpRange = new PerLevel(300.0f, 500.0f);
                Delay = 0.1f;
            }

            public override void OnHit(Cast cast, Unit target) => TestLog.Lines.Add("jump " + JumpNumber + " at " + (int)target.X);
        }

        private sealed class TestWolves : Summon<SpiritWolf>
        {
            public TestWolves()
            {
                Count = new PerLevel(1.0f, 3.0f);
                Lifetime = new PerLevel(10.0f, 20.0f);
                Limit = new PerLevel(0.0f, 2.0f);
            }
        }

        /// <summary>Installs the interactions, physics and terrain packages on fake worlds, with flat ground.</summary>
        private static void Packages()
        {
            Interactions.Install(new FakeInteractionWorld());
            Physics.Install(new FakePhysicsWorld());
            var flat = GridText.Corner(0.0f, 2);
            Terrain.Install(new FakeTerrainWorld(), 2, 2, 0.0f, 0.0f, GridText.Tile(flat, flat, flat, flat));
            TestLog.Lines.Clear();
        }

        /// <summary>Gives a unit 500 most life and the life.</summary>
        private static void Hurt(FakeWorld world, Unit unit, float life)
        {
            world.SetMaxLife(unit.Handle, 500.0f);
            world.SetLife(unit.Handle, life);
        }

        /// <summary>A footman of a slot at a place.</summary>
        private static Unit At(FakeWorld world, int slot, float x, float y)
        {
            var handle = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot);
            world.MoveUnit(handle, x, y);
            return Unit.Of(handle)!;
        }

        /// <summary>Casts the registered template from a caster at level 1 or the given one.</summary>
        private static void Cast(FakeWorld world, Unit caster, Unit? target, float x, float y, int level = 1)
        {
            world.SetAbilityLevel(caster.Handle, Id, level);
            Inbound.SpellEffect(caster.Handle, Id, target?.Handle, x, y);
        }

        /// <summary>Moves the game on in steps of the interactions package.</summary>
        private static void Steps(FakeWorld world, int count)
        {
            for (var i = 0; i < count; i++)
            {
                world.Advance(Interactions.Step);
            }
        }

        /// <summary>A blast hits the enemies within its radius of the place, once, at the cast's level, and not allies or the far.</summary>
        [Fact]
        public void BlastHitsEnemiesNear()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBlast(false));
            var caster = At(world, 0, 0.0f, 0.0f);
            At(world, 1, 1100.0f, 0.0f);
            At(world, 1, 1500.0f, 0.0f);
            At(world, 0, 1050.0f, 0.0f);
            Cast(world, caster, null, 1000.0f, 0.0f, level: 2);
            Expect.Equal("hit 1100", string.Join(",", TestLog.Lines), "the units hit");
            Expect.Equal(1, world.Dealt.Count, "damage dealt once");
            Expect.True(world.Dealt[0].StartsWith("100 ", System.StringComparison.Ordinal), "level 2's damage: " + world.Dealt[0]);
        }

        /// <summary>By default a blast hits the units of the neutral players that are enemies, and leaves out Neutral Passive's, an invulnerable unit and one with Locust.</summary>
        [Fact]
        public void BlastLeavesOutWhatTheGameLeavesOut()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBlast(false));
            var caster = At(world, 0, 0.0f, 0.0f);
            At(world, 1, 1001.0f, 0.0f);
            At(world, world.NeutralPassiveSlot(), 1002.0f, 0.0f);
            At(world, world.NeutralVictimSlot(), 1003.0f, 0.0f);
            At(world, world.NeutralExtraSlot(), 1004.0f, 0.0f);
            At(world, world.NeutralAggressiveSlot(), 1005.0f, 0.0f);
            At(world, 1, 1006.0f, 0.0f).IsInvulnerable = true;
            world.AddAbility(At(world, 1, 1007.0f, 0.0f).Handle, ObjectTypes.FourCC("Aloc"));
            At(world, 0, 1008.0f, 0.0f);
            Cast(world, caster, null, 1000.0f, 0.0f);
            Expect.Equal("hit 1001,hit 1003,hit 1004,hit 1005", string.Join(",", TestLog.Lines), "the units hit");
        }

        /// <summary>A bolt at a place flies on past an invulnerable unit and one of Neutral Passive's and hits the enemy behind them.</summary>
        [Fact]
        public void BoltFliesPastWhatItCannotHit()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBolt());
            var caster = At(world, 0, 100.0f, 500.0f);
            At(world, 1, 250.0f, 500.0f).IsInvulnerable = true;
            At(world, world.NeutralPassiveSlot(), 300.0f, 500.0f);
            At(world, 1, 600.0f, 500.0f);
            Cast(world, caster, null, 800.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal("bolt 600", string.Join(",", TestLog.Lines), "the enemy behind hit once");
        }

        /// <summary>A bolt cast at a unit of Neutral Passive's, which the game's order takes as its Storm Bolt does, hits it: the ordered unit is the one the default CanHit takes, whoever it belongs to.</summary>
        [Fact]
        public void BoltHitsTheUnitItIsOrderedAt()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBolt());
            var caster = At(world, 0, 100.0f, 500.0f);
            var target = At(world, world.NeutralPassiveSlot(), 400.0f, 500.0f);
            Cast(world, caster, target, 400.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal("bolt 400", string.Join(",", TestLog.Lines), "the ordered unit hit");
            Expect.Equal(1, world.Dealt.Count, "its damage");
        }

        /// <summary>A bolt of the allies' side does not hit its own caster as it leaves: it flies to the ally it is ordered at and hits that one.</summary>
        [Fact]
        public void ABoltOfTheAlliesSideLeavesItsCasterAlone()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBolt { Affects = Affected.Allies });
            var caster = At(world, 0, 100.0f, 500.0f);
            var target = At(world, 0, 400.0f, 500.0f);
            Cast(world, caster, target, 400.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal("bolt 400", string.Join(",", TestLog.Lines), "only the ordered ally");
        }

        /// <summary>With Affects = Allies a template that travels away from the caster or carries it (Bolt, Wave, Dash, Leap) leaves the caster out, and one that works where it is cast or jumps (Blast, PulseChannel, a Chain's jump) takes the caster as an ally; each hits the ally it was aimed at or passes.</summary>
        [Theory]
        [InlineData("bolt", false)]
        [InlineData("wave", false)]
        [InlineData("dash", false)]
        [InlineData("leap", false)]
        [InlineData("blast", true)]
        [InlineData("pulse", true)]
        [InlineData("chain", true)]
        public void TemplatesOfTheAlliesSideAndTheCaster(string kind, bool takesCaster)
        {
            var world = FakeWorld.Install();
            Packages();
            SpellTemplate template = kind switch
            {
                "bolt" => new SideBolt(),
                "wave" => new SideWave(),
                "dash" => new SideDash(),
                "leap" => new SideLeap(),
                "blast" => new SideBlast(),
                "pulse" => new SidePulse(),
                _ => new SideChain(),
            };
            template.Affects = Affected.Allies;
            ObjectTypes.Ability(Id, () => template);
            var caster = At(world, 0, 0.0f, 500.0f);
            var ally = At(world, 0, 200.0f, 500.0f);
            Unit? aimed = kind == "bolt" || kind == "chain" ? ally : null;
            Cast(world, caster, aimed, kind == "blast" || kind == "pulse" ? 100.0f : 400.0f, 500.0f);
            Steps(world, 96);
            var lines = TestLog.Lines.OrderBy(line => line, System.StringComparer.Ordinal).ToList();
            Expect.True(lines.Contains("other"), kind + " hits the ally: " + string.Join(",", lines));
            Expect.Equal(takesCaster, lines.Contains("caster"), kind + " and the caster: " + string.Join(",", lines));
        }

        private static void Side(Cast cast, Unit target) => TestLog.Lines.Add(target == cast.Caster ? "caster" : "other");

        private sealed class SideBolt : Bolt
        {
            public SideBolt() { Damage = 10.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SideWave : Wave
        {
            public SideWave() { Damage = 10.0f; Distance = 700.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SideDash : Dash
        {
            public SideDash() { Damage = 10.0f; Distance = 500.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SideLeap : Leap
        {
            public SideLeap() { Damage = 10.0f; Radius = 300.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SideBlast : Blast
        {
            public SideBlast() { Damage = 10.0f; Radius = 300.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SidePulse : PulseChannel
        {
            public SidePulse() { Damage = 10.0f; Interval = 1.0f; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        private sealed class SideChain : Chain
        {
            public SideChain() { Damage = 10.0f; Jumps = 1; Falloff = 1.0f; Look = string.Empty; }

            public override void OnHit(Cast cast, Unit target) => Side(cast, target);
        }

        /// <summary>A bolt whose class refuses the unit it is ordered at in CanHit flies to it and hits nothing: the game took the order, and the mana with it.</summary>
        [Fact]
        public void BoltAtAUnitCanHitRefusesHitsNothing()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBolt { Picky = true });
            var caster = At(world, 0, 100.0f, 500.0f);
            var target = At(world, 1, 400.0f, 500.0f);
            Cast(world, caster, target, 400.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal(string.Empty, string.Join(",", TestLog.Lines), "no hit");
            Expect.Equal(0, world.Dealt.Count, "no damage");
        }

        /// <summary>Affects says whose units the default CanHit takes: allies are the player's own and its allies', the caster among them, and not Neutral Passive's; everyone is every unit; enemies the default.</summary>
        [Theory]
        [InlineData(Affected.Enemies, "hit 1001,hit 1004")]
        [InlineData(Affected.Allies, "hit 1000,hit 1002,hit 1003")]
        [InlineData(Affected.Everyone, "hit 1000,hit 1001,hit 1002,hit 1003,hit 1004,hit 1005")]
        public void AffectsChoosesTheSide(Affected affects, string expected)
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBlast(false) { Affects = affects });
            var caster = At(world, 0, 0.0f, 0.0f);
            At(world, 0, 1000.0f, 0.0f);
            At(world, 1, 1001.0f, 0.0f);
            Player.Get(0).SetAlliance(Player.Get(2), Alliance.Passive);
            At(world, 2, 1002.0f, 0.0f);
            At(world, 0, 1003.0f, 0.0f);
            At(world, world.NeutralVictimSlot(), 1004.0f, 0.0f);
            At(world, world.NeutralPassiveSlot(), 1005.0f, 0.0f);
            Cast(world, caster, null, 1000.0f, 0.0f);
            var order = TestLog.Lines.OrderBy(line => line, System.StringComparer.Ordinal);
            Expect.Equal(expected, string.Join(",", order), "the units hit");
        }

        /// <summary>A blast around the caster hits near the caster, wherever the cast's place reads.</summary>
        [Fact]
        public void BlastAroundCaster()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBlast(true));
            var caster = At(world, 0, 2000.0f, 0.0f);
            At(world, 1, 2100.0f, 0.0f);
            At(world, 1, 100.0f, 0.0f);
            Cast(world, caster, null, 0.0f, 0.0f);
            Expect.Equal("hit 2100", string.Join(",", TestLog.Lines), "the unit near the caster");
        }

        /// <summary>A pulsing channel pulses at once and every interval, and stops with the channel.</summary>
        [Fact]
        public void PulseUntilChannelEnds()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestPulse());
            var caster = At(world, 0, 0.0f, 0.0f);
            At(world, 1, 100.0f, 0.0f);
            Cast(world, caster, null, 100.0f, 0.0f);
            Expect.Equal(1, TestLog.Lines.Count, "a pulse at once");
            world.Advance(2.05f);
            Expect.Equal(3, TestLog.Lines.Count, "a pulse each second");
            Inbound.SpellEnded(caster.Handle, Id);
            world.Advance(3.0f);
            Expect.Equal(3, TestLog.Lines.Count, "none after the channel");
        }

        /// <summary>A chain hits its target, then jumps to the nearest it has not hit, each jump after its delay and weaker by its falloff, as many jumps as set.</summary>
        [Fact]
        public void ChainJumps()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestChain());
            var caster = At(world, 0, 0.0f, 0.0f);
            var first = At(world, 1, 100.0f, 0.0f);
            At(world, 1, 400.0f, 0.0f);
            At(world, 1, 800.0f, 0.0f);
            At(world, 1, 1200.0f, 0.0f);
            Cast(world, caster, first, 100.0f, 0.0f);
            Expect.Equal("chain 100", string.Join(",", TestLog.Lines), "the first hit at once");
            world.Advance(0.25f);
            world.Advance(0.25f);
            Expect.Equal("chain 100,chain 400,chain 800", string.Join(",", TestLog.Lines), "two jumps, the nearest first, and no more");
            Expect.True(world.Dealt[0].StartsWith("100 ", System.StringComparison.Ordinal) && world.Dealt[1].StartsWith("50 ", System.StringComparison.Ordinal) && world.Dealt[2].StartsWith("25 ", System.StringComparison.Ordinal), "each jump half the last");
        }

        /// <summary>A chain whose next target is removed or killed in the delay does not hit it: it jumps to the nearest living enemy there is then.</summary>
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ChainJumpsPastATargetLostInTheDelay(bool remove)
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestChain());
            var caster = At(world, 0, 0.0f, 0.0f);
            var first = At(world, 1, 100.0f, 0.0f);
            var lost = At(world, 1, 300.0f, 0.0f);
            At(world, 1, 450.0f, 0.0f);
            Cast(world, caster, first, 100.0f, 0.0f);
            Expect.Equal("chain 100", string.Join(",", TestLog.Lines), "the first hit at once");
            world.Advance(0.1f);
            if (remove)
            {
                lost.Remove();
            }
            else
            {
                lost.Kill();
            }

            world.Advance(0.25f);
            world.Advance(0.25f);
            Expect.Equal("chain 100,chain 450", string.Join(",", TestLog.Lines), "the lost unit is not hit, the next nearest is");
        }

        /// <summary>A summon template summons its count for its lifetime, kept to its limit.</summary>
        [Fact]
        public void SummonsToLimit()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Unit(Wolf, () => new SpiritWolf());
            ObjectTypes.Ability(Id, () => new TestSummon());
            var caster = At(world, 0, 0.0f, 0.0f);
            Cast(world, caster, null, 0.0f, 0.0f);
            Expect.Equal(3, caster.Summons.Count, "three summoned");
            Expect.True(caster.Summons[0] is SpiritWolf, "of the class");
            Expect.Near(30.0f, world.TimedLives[caster.Summons[0].Handle], "their lifetime");
            Cast(world, caster, null, 0.0f, 0.0f);
            Expect.Equal(4, caster.Summons.Count, "kept to four");
        }

        /// <summary>A bolt at a unit flies to it and hits it once with its damage.</summary>
        [Fact]
        public void BoltHitsTarget()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestBolt());
            var caster = At(world, 0, 100.0f, 500.0f);
            var target = At(world, 1, 400.0f, 500.0f);
            Cast(world, caster, target, 400.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal("bolt 400", string.Join(",", TestLog.Lines), "the target hit once");
            Expect.True(world.Dealt.Count == 1 && world.Dealt[0].StartsWith("75 ", System.StringComparison.Ordinal), "its damage");
        }

        /// <summary>A dash pushes the caster towards the place and hits each unit it passes once.</summary>
        [Fact]
        public void DashHitsAlongTheWay()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestDash());
            var caster = At(world, 0, 0.0f, 300.0f);
            At(world, 1, 200.0f, 300.0f);
            At(world, 1, 200.0f, 900.0f);
            Cast(world, caster, null, 400.0f, 300.0f);
            Steps(world, 32);
            Expect.Equal("dash 300", string.Join(",", TestLog.Lines), "the unit on the way, once");
            Expect.True(caster.X > 300.0f, "the caster went most of the way: " + caster.X);
        }

        /// <summary>A wave goes its distance and hits each unit it passes once, and none past its end.</summary>
        [Fact]
        public void WaveHitsEachOnce()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestWave());
            var caster = At(world, 0, 0.0f, 500.0f);
            At(world, 1, 300.0f, 500.0f);
            At(world, 1, 600.0f, 500.0f);
            At(world, 1, 1000.0f, 500.0f);
            Cast(world, caster, null, 200.0f, 500.0f);
            Steps(world, 64);
            Expect.Equal("wave 300,wave 600", string.Join(",", TestLog.Lines), "each unit on the way, once");
        }

        /// <summary>A leap slams where the caster lands, after its flight, hitting what is near the landing.</summary>
        [Fact]
        public void LeapSlamsOnLanding()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestLeap());
            var caster = At(world, 0, 0.0f, 500.0f);
            At(world, 1, 500.0f, 500.0f);
            At(world, 1, 100.0f, 500.0f);
            Cast(world, caster, null, 500.0f, 500.0f);
            Expect.Equal(0, TestLog.Lines.Count, "nothing hit on the way up");
            Steps(world, 96);
            Expect.Equal("leap 500", string.Join(",", TestLog.Lines), "the unit at the landing");
            Expect.True(caster.X > 400.0f, "the caster landed near the place: " + caster.X);
        }

        /// <summary>A heal template gives each unit it hits the heal of the cast's level, never past the most life, to the units of its side and no others; without the damage package it adds to the life.</summary>
        [Fact]
        public void HealGivesLifeToAlliesAtTheLevel()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestHeal());
            var caster = At(world, 0, 0.0f, 0.0f);
            var hurt = At(world, 0, 1000.0f, 0.0f);
            var nearlyWhole = At(world, 0, 1001.0f, 0.0f);
            var enemy = At(world, 1, 1002.0f, 0.0f);
            Hurt(world, hurt, 400.0f);
            Hurt(world, nearlyWhole, 490.0f);
            Hurt(world, enemy, 400.0f);
            Cast(world, caster, null, 1000.0f, 0.0f, level: 2);
            Expect.Near(460.0f, hurt.Life, "level 2's heal added");
            Expect.Near(500.0f, nearlyWhole.Life, "not past the most");
            Expect.Near(400.0f, enemy.Life, "an enemy not healed");
            Expect.Equal(0, world.Dealt.Count, "no damage");
            Expect.Equal("healed 1000,healed 1001", string.Join(",", TestLog.Lines), "OnHit ran for the allies");
        }

        /// <summary>With the damage package started, a template's heal is the caster's heal through its stages, with the ability as its tag.</summary>
        [Fact]
        public void HealGoesThroughTheDamagePackageWhenItIsStarted()
        {
            var world = FakeWorld.Install();
            Packages();
            var seen = new System.Collections.Generic.List<string>();
            Events.HealDealer = (source, target, amount, tag) => seen.Add((int)amount + " " + (tag is TestHeal));
            ObjectTypes.Ability(Id, () => new TestHeal());
            var caster = At(world, 0, 0.0f, 0.0f);
            var hurt = At(world, 0, 1000.0f, 0.0f);
            Hurt(world, hurt, 400.0f);
            Cast(world, caster, null, 1000.0f, 0.0f);
            Expect.Equal("30 True", string.Join(",", seen), "the heal handed over, tagged with the ability");
            Expect.Near(400.0f, hurt.Life, "the package does the adding");
        }

        /// <summary>A class that derives from a template reaches the template's hit: a share of the damage at the cast's level, then OnHit, and the area mark when asked.</summary>
        [Fact]
        public void ADerivedClassHitsThroughTheTemplate()
        {
            var world = FakeWorld.Install();
            Packages();
            var watch = new AreaWatch();
            Game.Instance.Add(watch);
            ObjectTypes.Ability(Id, () => new TestFan());
            var caster = At(world, 0, 0.0f, 0.0f);
            At(world, 1, 500.0f, 0.0f);
            Cast(world, caster, null, 500.0f, 0.0f);
            Expect.Equal(2, world.Dealt.Count, "two hits");
            Expect.True(world.Dealt[0].StartsWith("50 ", System.StringComparison.Ordinal) && world.Dealt[1].StartsWith("100 ", System.StringComparison.Ordinal), "a half, then a whole: " + string.Join(",", world.Dealt));
            Expect.Equal("plain 10|area 10", string.Join("|", watch.Seen), "marked as asked");
        }

        /// <summary>A chain says which jump OnHit runs for: 0 for the ordered unit, then 1, 2.</summary>
        [Fact]
        public void ChainSaysWhichJumpItIs()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestJumps());
            var caster = At(world, 0, 0.0f, 0.0f);
            var first = At(world, 1, 100.0f, 0.0f);
            At(world, 1, 250.0f, 0.0f);
            At(world, 1, 400.0f, 0.0f);
            Cast(world, caster, first, 100.0f, 0.0f, level: 2);
            world.Advance(0.15f);
            world.Advance(0.15f);
            Expect.Equal("jump 0 at 100,jump 1 at 250,jump 2 at 400", string.Join(",", TestLog.Lines), "the number of each hit");
        }

        /// <summary>A chain's numbers take a value for each level: level 1 has one jump of 300, level 2 two of 500.</summary>
        [Theory]
        [InlineData(1, "jump 0 at 100,jump 1 at 250")]
        [InlineData(2, "jump 0 at 100,jump 1 at 250,jump 2 at 600")]
        public void AChainsNumbersTakeAValueForEachLevel(int level, string expected)
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Ability(Id, () => new TestJumps());
            var caster = At(world, 0, 0.0f, 0.0f);
            var first = At(world, 1, 100.0f, 0.0f);
            At(world, 1, 250.0f, 0.0f);
            At(world, 1, 600.0f, 0.0f);
            Cast(world, caster, first, 100.0f, 0.0f, level: level);
            world.Advance(0.15f);
            world.Advance(0.15f);
            Expect.Equal(expected, string.Join(",", TestLog.Lines), "the jumps");
        }

        /// <summary>A summon's count, time and limit take a value for each level.</summary>
        [Fact]
        public void ASummonsNumbersTakeAValueForEachLevel()
        {
            var world = FakeWorld.Install();
            Packages();
            ObjectTypes.Unit(Wolf, () => new SpiritWolf());
            ObjectTypes.Ability(Id, () => new TestWolves());
            var caster = At(world, 0, 0.0f, 0.0f);
            Cast(world, caster, null, 0.0f, 0.0f, level: 1);
            Expect.Equal(1, caster.Summons.Count, "level 1 summons one");
            Expect.Near(10.0f, world.TimedLives[caster.Summons[0].Handle], "level 1's time");
            Cast(world, caster, null, 0.0f, 0.0f, level: 2);
            Expect.Equal(2, caster.Summons.Count, "three came and level 2's limit is two");
            Expect.Near(20.0f, world.TimedLives[caster.Summons[caster.Summons.Count - 1].Handle], "level 2's time");
        }

        /// <summary>A template cast at a unit writes its side to the ability's Targets Allowed, so the game refuses an order at the wrong side before it costs anything; an area template writes none (the build test reads it from the built object).</summary>
        [Fact]
        public void UnitTemplatesWriteTheirSideToTargetsAllowed()
        {
            var bolt = new TestBolt();
            var enemies = bolt.Default.TargetsAllowed[1];
            Expect.True((enemies & Moonwell.Objects.Targets.Enemies) != 0 && (enemies & Moonwell.Objects.Targets.Neutral) != 0 && (enemies & Moonwell.Objects.Targets.Allies) == 0 && (enemies & Moonwell.Objects.Targets.Invulnerable) == 0, "enemies and Neutral Passive's, not allies nor the invulnerable: " + enemies);
            bolt.Affects = Affected.Allies;
            var allies = bolt.Default.TargetsAllowed[1];
            Expect.True((allies & Moonwell.Objects.Targets.Allies) != 0 && (allies & Moonwell.Objects.Targets.Player) != 0 && (allies & Moonwell.Objects.Targets.Self) != 0 && (allies & Moonwell.Objects.Targets.Enemies) == 0, "the player's and allies', itself too: " + allies);
            bolt.Affects = Affected.Everyone;
            var everyone = bolt.Default.TargetsAllowed[1];
            Expect.True((everyone & (Moonwell.Objects.Targets.Enemies | Moonwell.Objects.Targets.Allies | Moonwell.Objects.Targets.Player | Moonwell.Objects.Targets.Neutral)) == 0 && (everyone & Moonwell.Objects.Targets.Ground) != 0, "no owner named takes any");
            var chain = new TestChain();
            Expect.True((chain.Default.TargetsAllowed[1] & Moonwell.Objects.Targets.Enemies) != 0, "a chain too");
        }

        /// <summary>Runs a scenario with a game component that records each damage as an area's or not, and returns what it saw.</summary>
        private static string Marks(System.Action<FakeWorld> scenario)
        {
            var world = FakeWorld.Install();
            Packages();
            var watch = new AreaWatch();
            Game.Instance.Add(watch);
            scenario(world);
            return string.Join("|", watch.Seen);
        }

        /// <summary>The templates that hit everything in a radius or a line (a blast, a pulse, a dash, a wave, a leap) mark each hit as an area's, with the power 1.</summary>
        [Fact]
        public void AreaTemplatesMarkTheirHits()
        {
            Expect.Equal("area 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestBlast(false));
                var caster = At(world, 0, 0.0f, 0.0f);
                At(world, 1, 1100.0f, 0.0f);
                Cast(world, caster, null, 1000.0f, 0.0f);
            }), "a blast");
            Expect.Equal("area 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestPulse());
                var caster = At(world, 0, 0.0f, 0.0f);
                At(world, 1, 100.0f, 0.0f);
                Cast(world, caster, null, 100.0f, 0.0f);
            }), "a pulse");
            Expect.Equal("area 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestDash());
                var caster = At(world, 0, 0.0f, 300.0f);
                At(world, 1, 200.0f, 300.0f);
                Cast(world, caster, null, 400.0f, 300.0f);
                Steps(world, 32);
            }), "a dash");
            Expect.Equal("area 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestWave());
                var caster = At(world, 0, 0.0f, 500.0f);
                At(world, 1, 300.0f, 500.0f);
                Cast(world, caster, null, 200.0f, 500.0f);
                Steps(world, 64);
            }), "a wave");
            Expect.Equal("area 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestLeap());
                var caster = At(world, 0, 0.0f, 500.0f);
                At(world, 1, 500.0f, 500.0f);
                Cast(world, caster, null, 500.0f, 500.0f);
                Steps(world, 96);
            }), "a leap");
        }

        /// <summary>A bolt and a chain jump hit one unit each, so their hits are not marked as an area's.</summary>
        [Fact]
        public void SingleTargetTemplatesDoNotMarkTheirHits()
        {
            Expect.Equal("plain 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestBolt());
                var caster = At(world, 0, 100.0f, 500.0f);
                var target = At(world, 1, 400.0f, 500.0f);
                Cast(world, caster, target, 400.0f, 500.0f);
                Steps(world, 64);
            }), "a bolt");
            Expect.Equal("plain 10|plain 10", Marks(world =>
            {
                ObjectTypes.Ability(Id, () => new TestChain());
                var caster = At(world, 0, 0.0f, 0.0f);
                var first = At(world, 1, 100.0f, 0.0f);
                At(world, 1, 400.0f, 0.0f);
                Cast(world, caster, first, 100.0f, 0.0f);
                world.Advance(0.25f);
            }), "a chain's first two hits");
        }
    }
}
