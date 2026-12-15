using System.Collections.Generic;

namespace Moonwell.Testing
{
    /// <summary>A unit component that notes the step each attack its unit starts came in.</summary>
    public sealed class SwingClock : UnitComponent
    {
        /// <summary>The play's step count, one shared array so that the clock and the cases read the same number.</summary>
        public int[] Now = new int[1];

        /// <summary>The step of each attack the unit started, in order.</summary>
        public List<int> Starts = new List<int>();

        /// <summary>Notes the step.</summary>
        public override void OnAttacking(Unit target)
        {
            Starts.Add(Now[0]);
        }
    }

    /// <summary>A unit component that notes each hit its unit took: the step, the amount and the source; and its death's killer.</summary>
    public sealed class HitClock : UnitComponent
    {
        /// <summary>The play's step count, shared with the swing clock.</summary>
        public int[] Now = new int[1];

        /// <summary>The step of each damage event, in order.</summary>
        public List<int> Steps = new List<int>();

        /// <summary>The amount of each damage event.</summary>
        public List<float> Amounts = new List<float>();

        /// <summary>The source of each damage event; null for none.</summary>
        public List<Unit?> Sources = new List<Unit?>();

        /// <summary>Whether the unit died, and by whom.</summary>
        public bool Died;

        /// <summary>The killer of its death; null for none.</summary>
        public Unit? Killer;

        /// <summary>Notes the hit.</summary>
        public override void OnDamaged(Damage damage)
        {
            Steps.Add(Now[0]);
            Amounts.Add(damage.Amount);
            Sources.Add(damage.Source);
        }

        /// <summary>Notes the death.</summary>
        public override void OnDeath(Unit? killerUnit)
        {
            Died = true;
            Killer = killerUnit;
        }
    }

    /// <summary>A unit component that notes the amount each hit reads in the damaging event (before armor) and in the damaged event (after armor), and can set another amount in either.</summary>
    public sealed class TakeLog : UnitComponent, IDamageTarget
    {
        /// <summary>The amount each hit read before armor.</summary>
        public List<float> Taking = new List<float>();

        /// <summary>The amount each hit read after armor.</summary>
        public List<float> Taken = new List<float>();

        /// <summary>An amount to set in the damaging event; 0 for none.</summary>
        public float SetTaking;

        /// <summary>An amount to set in the damaged event; 0 for none.</summary>
        public float SetTaken;

        /// <summary>Notes the amount before armor.</summary>
        public void OnTaking(Hit hit)
        {
            Taking.Add(hit.Amount);
            if (SetTaking > 0.0f)
            {
                hit.Amount = SetTaking;
            }
        }

        /// <summary>Notes the amount after armor.</summary>
        public void OnTaken(Hit hit)
        {
            Taken.Add(hit.Amount);
            if (SetTaken > 0.0f)
            {
                hit.Amount = SetTaken;
            }
        }
    }

    /// <summary>
    /// Cases for the simulation's attacks as the game played them in the runs p43-fight-c and p43-fight-d of 12-13: a melee hit
    /// lands a damage point after the swing starts, a ranged unit's missile leaves then and lands after its flight, and a swing or
    /// arrow whose target is gone, or a swing whose attacker is disturbed, does not land. Times are in steps of 0.02 s from the
    /// step the attacked event came in; the game's own are in the cases' remarks.
    /// </summary>
    public static class SimulationAttackTimingCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Archer = ObjectTypes.FourCC("earc");
        private static readonly int Rifleman = ObjectTypes.FourCC("hrif");
        private static readonly int Quarry = ObjectTypes.FourCC("hpea");
        private static readonly int Knight = ObjectTypes.FourCC("hkni");

        /// <summary>The numbers of the types, as the game read them (SETUP lines of p43-fight-c).</summary>
        private static UnitNumbers NumbersOf(int type)
        {
            if (type == Footman)
            {
                return new UnitNumbers { Life = 420.0f, MoveSpeed = 270.0f, AttackRange = 90.0f, AttackCooldown = 1.35f, Damage = 12, AcquisitionRange = 500.0f, AttackDamagePoint = 0.5f };
            }

            if (type == Knight)
            {
                return new UnitNumbers { Life = 835.0f, MoveSpeed = 270.0f, AttackRange = 100.0f, AttackCooldown = 1.5f, Damage = 30, AcquisitionRange = 500.0f, AttackDamagePoint = 0.66f, AttackRangeBuffer = 300.0f };
            }

            if (type == Archer)
            {
                return new UnitNumbers { Life = 275.0f, MoveSpeed = 270.0f, AttackRange = 500.0f, AttackCooldown = 1.5f, Damage = 9, AcquisitionRange = 800.0f, AttackDamagePoint = 0.72f, AttackMissileSpeed = 900.0f, AttackLaunchY = 62.0f };
            }

            if (type == Rifleman)
            {
                return new UnitNumbers { Life = 535.0f, MoveSpeed = 270.0f, AttackRange = 400.0f, AttackCooldown = 1.4f, Damage = 16, AcquisitionRange = 800.0f, AttackDamagePoint = 0.17f };
            }

            return new UnitNumbers { Life = 50000.0f, MoveSpeed = 0.0f };
        }

        /// <summary>An attacker of player one ordered to attack a quarry of player two with no attack of its own, and the logs of both.</summary>
        private sealed class Rig
        {
            public Simulation Sim = null!;
            public Unit A = null!;
            public Unit X = null!;
            public SwingClock Swings = null!;
            public HitClock Hits = null!;
            public int[] Now = new int[1];
            public float QuarryLife = 50000.0f;

            /// <summary>Runs steps, counting them.</summary>
            public void Run(int steps)
            {
                for (var i = 0; i < steps; i++)
                {
                    Sim.Run(0.02f);
                    Now[0]++;
                }
            }

            /// <summary>Runs until the check holds, at most the steps; true when it did.</summary>
            public bool RunUntil(System.Func<bool> check, int steps)
            {
                for (var i = 0; i < steps; i++)
                {
                    if (check())
                    {
                        return true;
                    }

                    Run(1);
                }

                return check();
            }

            /// <summary>The step the attacker's first swing began in.</summary>
            public int First => Swings.Starts[0];

            /// <summary>Steps from the first swing's start to now.</summary>
            public int Since => Now[0] - First;
        }

        /// <summary>The rig after the attacker's first swing has started: the attacker at the origin, the quarry gap away.</summary>
        private static Rig Start(int type, float gap, float quarryLife = 50000.0f, float quarrySpeed = 0.0f)
        {
            var rig = new Rig();
            rig.Sim = Simulation.Start();
            rig.Sim.SetNumbers(Footman, NumbersOf(Footman));
            rig.Sim.SetNumbers(Archer, NumbersOf(Archer));
            rig.Sim.SetNumbers(Knight, NumbersOf(Knight));
            rig.Sim.SetNumbers(Rifleman, NumbersOf(Rifleman));
            var quarry = NumbersOf(Quarry);
            quarry.Life = quarryLife;
            quarry.MoveSpeed = quarrySpeed;
            rig.Sim.SetNumbers(Quarry, quarry);
            rig.A = Unit.Create(type, Player.One, 0.0f, 0.0f, Game.Instance);
            rig.X = Unit.Create(Quarry, Player.Two, gap, 0.0f, Game.Instance);
            rig.Swings = rig.A.Add(new SwingClock());
            rig.Hits = rig.X.Add(new HitClock());
            rig.Swings.Now = rig.Now;
            rig.Hits.Now = rig.Now;
            rig.QuarryLife = quarryLife;
            Expect.True(rig.A.OrderOn("attack", rig.X), "the attack order is taken");
            Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 1, 100), "the first swing starts");
            return rig;
        }

        /// <summary>The step, from the first swing, the quarry's first damage event came in; -1 for none within the steps.</summary>
        private static int HitAfter(Rig rig, int steps)
        {
            rig.RunUntil(() => rig.Hits.Steps.Count > 0, steps);
            return rig.Hits.Steps.Count > 0 ? rig.Hits.Steps[0] - rig.First : -1;
        }

        /// <summary>A melee hit lands a damage point after the attacked event: the footman's 0.50 s (seen 12-13, six swings in a run, 0.50 each), 25 steps.</summary>
        public static void MeleeHitLandsADamagePointAfterTheSwing(FakeWorld world)
        {
            var rig = Start(Footman, 50.0f);
            Expect.Equal(0, rig.Hits.Steps.Count, "nothing has landed in the swing's own step");
            Expect.Equal(25, HitAfter(rig, 100), "the hit comes 25 steps, 0.50 s, after the swing");
            Expect.Equal(1, rig.Swings.Starts.Count, "the second swing has not begun");
        }

        /// <summary>An archer's arrow leaves at the damage point 0.72 and flies the way less its launch 62 at 900 a second: at 300 away the hit came 0.99 s after the swing in the game (seen 12-13); 50 steps, a whole step more, here.</summary>
        public static void ArrowLandsAfterTheFlight(FakeWorld world)
        {
            var rig = Start(Archer, 300.0f);
            Expect.Equal(50, HitAfter(rig, 100), "36 steps to the launch and 14 of flight, 238 at 18 a step");
        }

        /// <summary>A shot from 150 away, 88 beyond its launch, lands with the damage point, 0.73 s in the game (seen 12-13, 0.72 in 11-19); a shot from 450 flies longer than one from 300, 1.16 s in the game.</summary>
        public static void ArrowFromCloseLandsAtOnceAndFromFarFlies(FakeWorld world)
        {
            var close = Start(Archer, 150.0f);
            Expect.Equal(36, HitAfter(close, 100), "88 of way lands with the launch, the damage point alone");
            var far = Start(Archer, 450.0f);
            Expect.Equal(58, HitAfter(far, 100), "388 of way at 18 a step is 22 steps after the 36");
        }

        /// <summary>A rifleman's instant weapon has no flight: its hit came at its damage point, 0.17 s, from 400 away (seen 12-13); the half step rounds up, 9 steps.</summary>
        public static void InstantWeaponHasNoFlight(FakeWorld world)
        {
            var rig = Start(Rifleman, 400.0f);
            Expect.Equal(9, HitAfter(rig, 100), "the damage point alone");
        }

        /// <summary>The arrow turns after a target that walks away (seen 11-19, and 12-13 where the targets walked from the hit): the hit comes later than at a standing target's and the target is farther than at the launch.</summary>
        public static void ArrowFollowsATargetThatWalksAway(FakeWorld world)
        {
            var rig = Start(Archer, 150.0f, 50000.0f, 150.0f);
            rig.X.OrderAt("move", 1500.0f, 0.0f);
            var late = HitAfter(rig, 100);
            Expect.True(late >= 48 && late <= 52, "the arrow chases at 750 a second net and lands about 1 s in, read " + late);
            Expect.True(rig.X.X > 150.0f + 150.0f * 0.72f, "the target had walked past where it stood at the launch");
        }

        /// <summary>A footman's swing lands on a target put 300 away after it starts, as the game's did for 100 to 300 (seen 12-13, X put 100, 150, 200 and 300 away 0.1 s after the swing), but not on one put 500 away.</summary>
        public static void SwingFollowsATargetMovedAwayToAPoint(FakeWorld world)
        {
            var near = Start(Footman, 50.0f);
            near.X.PlaceAt(300.0f, 0.0f);
            Expect.Equal(25, HitAfter(near, 100), "the swing landed on a target 300 away");
            var far = Start(Footman, 50.0f);
            far.X.PlaceAt(500.0f, 0.0f);
            far.Run(60);
            Expect.Equal(0, far.Hits.Steps.Count, "no hit landed on a target put 500 away");
        }

        /// <summary>A melee swing lands while the target stands within the attack range plus the buffer plus both collision radii, the 31 each of a footman and its target here (seen 12-13, p44-fight-b: X put away 0.1 s and 0.4 s after the swing began; a footman, range 90 and buffer 250, hit at 400 and not at 425; a knight, range 100 and buffer 300, at 450 and not at 475).</summary>
        public static void MeleeReachIsRangePlusBufferPlusBothRadii(FakeWorld world)
        {
            foreach (var type in new[] { Footman, Knight })
            {
                var edge = type == Footman ? 400.0f : 450.0f;
                var hit = Start(type, 50.0f);
                hit.X.PlaceAt(edge, 0.0f);
                Expect.True(HitAfter(hit, 100) > 0, "the swing landed on a target put " + edge + " away");
                var miss = Start(type, 50.0f);
                miss.X.PlaceAt(edge + 25.0f, 0.0f);
                miss.Run(60);
                Expect.Equal(0, miss.Hits.Steps.Count, "no swing landed on a target put " + (edge + 25.0f) + " away");
            }
        }

        /// <summary>An archer's arrow is not loosed at a target put 900 away before the launch (range 500, buffer 250; seen 12-13: put 900 and 1500 away, no hit from the first shot).</summary>
        public static void ArrowNotLoosedAtATargetMovedFarAway(FakeWorld world)
        {
            var rig = Start(Archer, 400.0f);
            rig.X.PlaceAt(900.0f, 0.0f);
            rig.Run(80);
            Expect.Equal(0, rig.Hits.Steps.Count, "the shot's arrow was never loosed");
        }

        /// <summary>A target killed before the damage point takes no hit and its attacker stands with no order and swings no more (seen 12-13, c1 and c2: no damage event, the attacker's order 0, one swing in 4.8 s).</summary>
        public static void TargetKilledBeforeTheHitTakesNone(FakeWorld world)
        {
            var melee = Start(Footman, 50.0f);
            melee.Run(10);
            melee.X.Kill();
            melee.Run(200);
            Expect.Equal(0, melee.Hits.Steps.Count, "no hit came for the dead footman's quarry");
            Expect.Equal(1, melee.Swings.Starts.Count, "the attacker swung once");
            Expect.Equal("", melee.A.CurrentOrder, "and stands with no order");
            var ranged = Start(Archer, 400.0f);
            ranged.Run(14);
            ranged.X.Kill();
            ranged.Run(200);
            Expect.Equal(0, ranged.Hits.Steps.Count, "no arrow came for the archer's dead quarry");
            Expect.Equal(1, ranged.Swings.Starts.Count, "and it shot once");
        }

        /// <summary>An arrow in the air to a target that dies lands on no one (seen 12-13, c3: killed 0.87 s in, no damage event, one shot).</summary>
        public static void TargetKilledInFlightTakesNoArrow(FakeWorld world)
        {
            var rig = Start(Archer, 400.0f);
            rig.Run(43);
            rig.X.Kill();
            rig.Run(200);
            Expect.Equal(0, rig.Hits.Steps.Count, "the arrow landed on no one");
            Expect.Equal(1, rig.Swings.Starts.Count, "and the archer shot once");
        }

        /// <summary>A target made invulnerable before the damage point takes no hit and is let alone: no damage event, one swing in 4.5 s, the attacker's order 0 (seen 12-13, e1 and e2).</summary>
        public static void InvulnerableTargetIsLetAloneBeforeTheHit(FakeWorld world)
        {
            var melee = Start(Footman, 50.0f);
            melee.Run(10);
            melee.X.IsInvulnerable = true;
            melee.Run(200);
            Expect.Equal(0, melee.Hits.Steps.Count, "no hit came for the invulnerable footman's quarry");
            Expect.Equal(1, melee.Swings.Starts.Count, "the footman swung once");
            Expect.Equal("", melee.A.CurrentOrder, "and stands with no order");
            var ranged = Start(Archer, 400.0f);
            ranged.Run(14);
            ranged.X.IsInvulnerable = true;
            ranged.Run(200);
            Expect.Equal(0, ranged.Hits.Steps.Count, "no arrow came for the invulnerable archer's quarry");
            Expect.Equal(1, ranged.Swings.Starts.Count, "and it shot once");
        }

        /// <summary>An arrow in the air at a target made invulnerable lands as a hit of 0, as an event with no damage (seen 12-13, e3: damaged 0.00 at 1.10 s, life unchanged).</summary>
        public static void InvulnerableInFlightTheArrowLandsForNothing(FakeWorld world)
        {
            var rig = Start(Archer, 400.0f);
            rig.Run(43);
            rig.X.IsInvulnerable = true;
            rig.Run(60);
            Expect.Equal(1, rig.Hits.Steps.Count, "the arrow landed as an event");
            Expect.Near(0.0f, rig.Hits.Amounts[0], "for nothing");
            Expect.Near(50000.0f, rig.X.Life, "and the life is whole");
        }

        /// <summary>An arrow in the air at a target made invulnerable reads its full roll in the damaging event and 0 in the damaged one, and the life is whole (seen 12-15, four runs: 16 to 18 for an archer).</summary>
        public static void InvulnerableInFlightTheDamagingEventReadsTheRoll(FakeWorld world)
        {
            var rig = Start(Archer, 400.0f);
            var log = rig.X.Add(new TakeLog());
            rig.Run(43);
            rig.X.IsInvulnerable = true;
            rig.Run(60);
            Expect.Equal(1, log.Taking.Count, "the arrow landed as an event");
            Expect.Near(9.0f, log.Taking[0], "the damaging event reads the roll");
            Expect.Near(0.0f, log.Taken[0], "the damaged event reads 0");
            Expect.Near(50000.0f, rig.X.Life, "and the life is whole");
        }

        /// <summary>A hit from code on an invulnerable unit reads the amount asked in the damaging event and 0 in the damaged one, and an amount a reaction sets in either event takes no life (seen 12-15).</summary>
        public static void InvulnerableCodeHitTakesNothingWhateverTheReactionsSet(FakeWorld world)
        {
            var rig = Start(Archer, 400.0f);
            var log = rig.X.Add(new TakeLog());
            rig.X.IsInvulnerable = true;
            rig.A.Damage(rig.X, 50.0f, DamageKind.Universal);
            Expect.Near(50.0f, log.Taking[0], "the damaging event reads the amount asked");
            Expect.Near(0.0f, log.Taken[0], "the damaged event reads 0");
            log.SetTaking = 80.0f;
            rig.A.Damage(rig.X, 50.0f, DamageKind.Universal);
            log.SetTaking = 0.0f;
            log.SetTaken = 80.0f;
            rig.A.Damage(rig.X, 50.0f, DamageKind.Universal);
            Expect.Equal(3, log.Taking.Count, "three hits");
            Expect.Near(50000.0f, rig.X.Life, "an amount set in either event takes no life");
        }

        /// <summary>A target hidden before the damage point or with the arrow in the air takes no hit (seen 12-12, p42-hide-mid-fight, and 12-13: a swing or arrow in the air does not land).</summary>
        public static void HiddenTargetTakesNoSwingNorArrow(FakeWorld world)
        {
            var melee = Start(Footman, 50.0f);
            melee.Run(10);
            melee.X.IsHidden = true;
            melee.Run(100);
            Expect.Equal(0, melee.Hits.Steps.Count, "the swing in the air did not land");
            var ranged = Start(Archer, 400.0f);
            ranged.Run(43);
            ranged.X.IsHidden = true;
            ranged.Run(100);
            Expect.Equal(0, ranged.Hits.Steps.Count, "the arrow in the air did not land");
        }

        /// <summary>A footman stopped before its damage point deals no hit and its cooldown is not spent: ordered to attack again it swings within 0.4 s, not 1.35 s, after (seen 12-13, d1 and d8: stopped at 0.2 s and at 0.45 s, the next attacked event at the re-order).</summary>
        public static void StoppedBeforeTheHitDealsNoneAndKeepsTheCooldown(FakeWorld world)
        {
            foreach (var stopAt in new[] { 10, 22 })
            {
                var rig = Start(Footman, 50.0f);
                rig.Run(stopAt);
                rig.A.Stop();
                rig.Run(5);
                Expect.Equal(0, rig.Hits.Steps.Count, "no hit from the stopped swing, stopped " + stopAt + " steps in");
                Expect.True(rig.A.OrderOn("attack", rig.X), "ordered again");
                Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 2, 40), "a second swing began");
                Expect.True(rig.Swings.Starts[1] - rig.First < 40, "within 0.8 s of the first, the cooldown not spent: " + (rig.Swings.Starts[1] - rig.First));
                Expect.Equal(25, HitAfter(rig, 100) - (rig.Swings.Starts[1] - rig.First), "its hit a damage point after it");
            }
        }

        /// <summary>An archer ordered to move before the launch, or stopped at 0.9 of the damage point, deals no hit and keeps its cooldown (seen 12-13, d11 and d18).</summary>
        public static void ArcherMovedOrStoppedBeforeTheLaunchDealsNone(FakeWorld world)
        {
            var moved = Start(Archer, 400.0f);
            moved.Run(14);
            moved.A.OrderAt("move", 0.0f, 300.0f);
            moved.Run(60);
            Expect.Equal(0, moved.Hits.Steps.Count, "no arrow from the archer ordered to move");
            var stopped = Start(Archer, 400.0f);
            stopped.Run(32);
            stopped.A.Stop();
            stopped.Run(40);
            Expect.Equal(0, stopped.Hits.Steps.Count, "no arrow from the archer stopped just before the launch");
            Expect.True(stopped.Swings.Starts.Count == 2 && stopped.Swings.Starts[1] - stopped.First < 60, "and its cooldown was not spent: it swung again, acquiring, within 1.2 s (the game's d18 did)");
        }

        /// <summary>A footman paused before its damage point deals no hit; freed 0.4 s later it swings again within 0.6 s and its cooldown is not spent (seen 12-13, d4 and d13: the next attacked event 0.03 s after the unpause).</summary>
        public static void PausedBeforeTheHitDealsNoneAndSwingsAgainWhenFreed(FakeWorld world)
        {
            var rig = Start(Footman, 50.0f);
            rig.Run(10);
            rig.A.IsPaused = true;
            rig.Run(20);
            Expect.Equal(0, rig.Hits.Steps.Count, "no hit while paused");
            rig.A.IsPaused = false;
            Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 2, 60), "a second swing began");
            Expect.True(rig.Swings.Starts[1] - rig.First < 60, "inside 1.2 s of the first, the cooldown not spent: " + (rig.Swings.Starts[1] - rig.First));
        }

        /// <summary>
        /// A stun 0.2 s into a footman's swing (the damage point is 0.50 s) drops the swing: no hit while stunned, the cooldown not
        /// spent, and the next swing begins about 0.1 s after the stun's end (seen 12-13: 0.1 s after a Storm Bolt's; here a
        /// <c>BPSE</c> buff given for 1 s, which a dummy spell's <c>GameBuffs.Hit</c> gives the same way). The next swing is 5 steps after
        /// the stun's end, 60 from the first.
        /// </summary>
        public static void StunDuringTheSwingDropsItAndSwingsAgainATenthAfter(FakeWorld world)
        {
            var rig = Start(Footman, 50.0f);
            rig.Run(10);
            rig.Sim.World.GameBuffs.Give(rig.A.Handle, ObjectTypes.FourCC("BPSE"), 1.0f);
            rig.Run(50);
            Expect.Equal(0, rig.Hits.Steps.Count, "no hit from a stunned footman, in its swing or after it");
            Expect.Equal(1, rig.Swings.Starts.Count, "no swing while stunned");
            Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 2, 30), "a second swing began after the stun");
            var gap = rig.Swings.Starts[1] - rig.First;
            Expect.True(gap >= 64 && gap <= 66, "the second swing came 0.1 s after the stun's end, 65 steps from the first, read " + gap);
            Expect.Equal(25, HitAfter(rig, 60) - gap, "and its hit a damage point after it");
        }

        /// <summary>A stunned idle footman neither acquires an enemy in its range nor walks to it; after the stun it does both. Not seen in the game: the model takes a stun as a pause for acquiring and walking.</summary>
        public static void StunnedIdleUnitDoesNotAcquireOrWalk(FakeWorld world)
        {
            var rig = new Rig();
            rig.Sim = Simulation.Start();
            rig.Sim.SetNumbers(Footman, NumbersOf(Footman));
            rig.Sim.SetNumbers(Quarry, NumbersOf(Quarry));
            rig.A = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            rig.X = Unit.Create(Quarry, Player.Two, 300.0f, 0.0f, Game.Instance);
            rig.Swings = rig.A.Add(new SwingClock());
            rig.Swings.Now = rig.Now;
            rig.Sim.World.GameBuffs.Give(rig.A.Handle, ObjectTypes.FourCC("BPSE"), 1.0f);
            rig.Run(40);
            Expect.Equal(0, rig.Swings.Starts.Count, "no swing while stunned");
            Expect.True(rig.A.X == 0.0f, "it did not walk");
            Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 1, 200), "after the stun it acquires, walks up and swings");
            Expect.True(rig.A.X > 100.0f, "it walked");
        }

        /// <summary>An attacker killed or removed before its damage point deals no hit, and a killed one's quarry keeps its life (seen 12-13, d6, d7, d9, d15, d16, d17: the quarry's life 5 stayed 6.25 by regeneration).</summary>
        public static void AttackerKilledOrRemovedBeforeTheHitDealsNone(FakeWorld world)
        {
            foreach (var removed in new[] { false, true })
            {
                var melee = Start(Footman, 50.0f, 5.0f);
                melee.Run(10);
                if (removed)
                {
                    melee.A.Remove();
                }
                else
                {
                    melee.A.Kill();
                }

                melee.Run(100);
                Expect.Equal(0, melee.Hits.Steps.Count, "no hit from the footman, removed " + removed);
                Expect.True(melee.X.Life > 4.99f, "the quarry is alive");
                var ranged = Start(Archer, 400.0f, 5.0f);
                ranged.Run(32);
                if (removed)
                {
                    ranged.A.Remove();
                }
                else
                {
                    ranged.A.Kill();
                }

                ranged.Run(100);
                Expect.Equal(0, ranged.Hits.Steps.Count, "no arrow from the archer, removed " + removed);
                Expect.True(ranged.X.Life > 4.99f, "the quarry is alive");
            }
        }

        /// <summary>A hidden attacker's swing lands: a footman hidden 0.4 s at 0.2 s into its swing hit at its damage point, hidden (seen 12-13, d3), and its cooldown was spent.</summary>
        public static void HiddenAttackerSwingLands(FakeWorld world)
        {
            var rig = Start(Footman, 50.0f);
            rig.Run(10);
            rig.A.IsHidden = true;
            Expect.Equal(25, HitAfter(rig, 100), "the hit came at the damage point with the attacker hidden");
            Expect.Equal(1, rig.Swings.Starts.Count, "and the cooldown is spent");
        }

        /// <summary>An arrow loosed lands whatever the archer then does: stopped, moved, paused or hidden 0.87 s in (seen 12-13, d21 to d24: all landed 1.10 s in, the next shot 1.50 s after the first).</summary>
        public static void ArrowInTheAirLandsWhateverTheArcherDoes(FakeWorld world)
        {
            for (var act = 0; act < 4; act++)
            {
                var rig = Start(Archer, 400.0f);
                rig.Run(43);
                if (act == 0)
                {
                    rig.A.Stop();
                }
                else if (act == 1)
                {
                    rig.A.OrderAt("move", 0.0f, 300.0f);
                }
                else if (act == 2)
                {
                    rig.A.IsPaused = true;
                }
                else
                {
                    rig.A.IsHidden = true;
                }

                Expect.True(rig.RunUntil(() => rig.Hits.Steps.Count > 0, 60), "the arrow landed, act " + act);
                Expect.Equal(55, rig.Hits.Steps[0] - rig.First, "at 36 steps and the 400's 19 of flight, act " + act);
            }
        }

        /// <summary>The arrow of an archer killed after the launch lands with the dead archer as its source and its killer; one of a removed archer lands with no source and no killer (seen 12-13, d19: killing unit the archer, player 1; d20: source none, killing unit none).</summary>
        public static void ArrowOfADeadArcherKeepsItsCredit(FakeWorld world)
        {
            var dead = Start(Archer, 400.0f, 5.0f);
            dead.Run(43);
            dead.A.Kill();
            dead.Run(60);
            Expect.Equal(1, dead.Hits.Steps.Count, "the arrow of the dead archer landed");
            Expect.True(dead.Hits.Sources[0] == dead.A, "the dead archer is its source");
            Expect.True(dead.Hits.Died && dead.Hits.Killer == dead.A, "and the quarry's killer");
            var removed = Start(Archer, 400.0f, 5.0f);
            removed.Run(43);
            removed.A.Remove();
            removed.Run(60);
            Expect.Equal(1, removed.Hits.Steps.Count, "the arrow of the removed archer landed");
            Expect.True(removed.Hits.Sources[0] == null, "with no source");
            Expect.True(removed.Hits.Died && removed.Hits.Killer == null, "and no killer");
        }

        /// <summary>The first hit of a kill: the footman's swing kills a quarry of 5 life, killer the footman (seen 12-13, f0).</summary>
        public static void HitThatKillsGivesTheAttackerTheKill(FakeWorld world)
        {
            var rig = Start(Footman, 50.0f, 5.0f);
            rig.Run(30);
            Expect.True(rig.Hits.Died, "the quarry died");
            Expect.True(rig.Hits.Killer == rig.A, "the footman killed it");
        }

        /// <summary>An attack speed bonus shortens the damage point as it does the cooldown (seen 11-19, an agility bonus: the Paladin's hit came 0.43 s after the swing at none and 0.22 s at 50): here +100 percent, the footman's 25 steps come in 13 (0.25 s, a half step up).</summary>
        public static void AttackSpeedDividesTheDamagePoint(FakeWorld world)
        {
            var rig = new Rig();
            rig.Sim = Simulation.Start();
            rig.Sim.SetNumbers(Footman, NumbersOf(Footman));
            rig.Sim.SetNumbers(Quarry, NumbersOf(Quarry));
            rig.A = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            rig.X = Unit.Create(Quarry, Player.Two, 50.0f, 0.0f, Game.Instance);
            rig.Swings = rig.A.Add(new SwingClock());
            rig.Hits = rig.X.Add(new HitClock());
            rig.Swings.Now = rig.Now;
            rig.Hits.Now = rig.Now;
            rig.A.Modify(Stat.AttackSpeed, 100.0f, heldBy: rig.A);
            Expect.True(rig.A.OrderOn("attack", rig.X), "the order is taken");
            Expect.True(rig.RunUntil(() => rig.Swings.Starts.Count == 1, 100), "the swing starts");
            Expect.Equal(13, HitAfter(rig, 100), "the damage point halved, 0.25 s rounded up");
        }
    }
}
