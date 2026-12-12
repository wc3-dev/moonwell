namespace Moonwell.Testing
{
    /// <summary>A unit component that counts the attacks its unit starts (the game's attacked event) and how many of them were on one unit.</summary>
    public sealed class SwingLog : UnitComponent
    {
        /// <summary>The unit whose attacks on it are counted in OnIt.</summary>
        public Unit? Watched;

        /// <summary>Every attack the unit started.</summary>
        public int Swings;

        /// <summary>The attacks on the watched unit.</summary>
        public int OnIt;

        /// <summary>Counts the attack.</summary>
        public override void OnAttacking(Unit target)
        {
            Swings++;
            if (target == Watched)
            {
                OnIt++;
            }
        }
    }

    /// <summary>
    /// Cases for what the simulation does with a unit hidden or loaded in the middle of a fight, on the run p42-hide-mid-fight of
    /// 12-12: H is hidden (ShowUnit false) or loaded while it and its attacker T are already hitting each other. Each case asks
    /// what the run showed of its twin (c1 to c8), with the times of the run: the hide comes after T's second attack on H. The
    /// types play by the numbers the game read for them (the damage point, the archer's missile), so a swing or arrow in the air
    /// at the hide is in the air here too; the last cases are what the runs p43-fight-a and p43-fight-b of 12-13 showed.
    /// </summary>
    public static class SimulationHideFightCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Archer = ObjectTypes.FourCC("earc");

        /// <summary>The footman's hit in these cases: 12 + 1d2 at its middle, armor 0.</summary>
        private const float FootmanHit = 13.5f;

        /// <summary>The archer's hit: 9 + 1d2 at its middle, armor 0.</summary>
        private const float ArcherHit = 10.5f;

        /// <summary>The two fighters of a case, their logs and the simulation.</summary>
        private sealed class Pair
        {
            public Simulation Sim = null!;
            public Unit H = null!;
            public Unit T = null!;
            public SwingLog HSwings = null!;
            public SwingLog TSwings = null!;
            public float Hit;
            public float FullLife;
        }

        private static void Steps(Simulation sim, int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>Two enemies fighting: footmen 50 apart, or archers 400 apart (the run's cases), T ordered to attack H or both acquiring.</summary>
        private static Pair Fighters(bool ranged, bool ordered)
        {
            var pair = new Pair();
            var sim = Simulation.Start();
            sim.SetNumbers(Footman, new UnitNumbers { Life = 420.0f, MoveSpeed = 270.0f, AttackRange = 90.0f, AttackCooldown = 1.35f, Damage = 12, DamageDice = 1, DamageSides = 2, AcquisitionRange = 500.0f, AttackDamagePoint = 0.5f });
            sim.SetNumbers(Archer, new UnitNumbers { Life = 275.0f, MoveSpeed = 270.0f, AttackRange = 500.0f, AttackCooldown = 1.5f, Damage = 9, DamageDice = 1, DamageSides = 2, AcquisitionRange = 800.0f, AttackDamagePoint = 0.72f, AttackMissileSpeed = 900.0f, AttackLaunchY = 62.0f });
            var type = ranged ? Archer : Footman;
            pair.Sim = sim;
            pair.Hit = ranged ? ArcherHit : FootmanHit;
            pair.FullLife = ranged ? 275.0f : 420.0f;
            pair.H = Unit.Create(type, Player.One, 0.0f, 0.0f, Game.Instance);
            pair.T = Unit.Create(type, Player.Two, ranged ? 400.0f : 50.0f, 0.0f, Game.Instance);
            pair.HSwings = pair.H.Add(new SwingLog());
            pair.TSwings = pair.T.Add(new SwingLog());
            pair.HSwings.Watched = pair.T;
            pair.TSwings.Watched = pair.H;
            if (ordered)
            {
                Expect.True(pair.T.OrderOn("attack", pair.H), "T is ordered to attack H");
            }

            // The run's first control reading: both hit each other, T's second attack on H comes within seconds.
            Expect.True(sim.RunUntil(() => pair.TSwings.OnIt == 2, 6.0f), "T attacks H twice");
            return pair;
        }

        /// <summary>Waits for the delay after T's second attack, in steps (the run's: 0.4 of the damage point, the damage point and 0.15, the damage point and 0.3).</summary>
        private static void WaitAfterSecondAttack(Pair pair, int steps)
        {
            Steps(pair.Sim, steps);
        }

        /// <summary>The checks every hide case shares, from the run: H's life does not fall after the hide, and T attacks H no more while H is gone. The swing or arrow in the air at the hide (c3, c4, c5, c6, c7) did not land, so H keeps only the hits that had landed before it: the given number, each within half a point of the middle of a hit.</summary>
        private static void AfterTheHide(Pair pair, float hLifeAtHide, int landed)
        {
            Steps(pair.Sim, 250);
            Expect.True(pair.H.Life >= hLifeAtHide - 0.001f, "H lost no life after the hide");
            Expect.True(System.Math.Abs(pair.H.Life - (pair.FullLife - landed * pair.Hit)) <= landed * 0.5f + 0.01f, "H kept " + landed + " hit(s) and not the swing or arrow in the air: its life " + pair.H.Life + " of " + pair.FullLife);
            Expect.Equal(2, pair.TSwings.OnIt, "T made no third attack on H while it was gone");
        }

        /// <summary>c1: the control, nobody hidden: both swing every cooldown and both lose life.</summary>
        public static void MeleeControl(FakeWorld world)
        {
            var pair = Fighters(false, false);
            Steps(pair.Sim, 250);
            Expect.True(pair.TSwings.OnIt >= 5 && pair.HSwings.OnIt >= 5, "both swing every 1.35 s, T " + pair.TSwings.OnIt + " and H " + pair.HSwings.OnIt);
            Expect.True(pair.H.Life < pair.FullLife - 3.0f * pair.Hit && pair.T.Life < pair.FullLife - 3.0f * pair.Hit, "both lose life");
        }

        /// <summary>c2: the archers' control, nobody hidden: both shoot every 1.5 s and both lose life.</summary>
        public static void RangedControl(FakeWorld world)
        {
            var pair = Fighters(true, false);
            Steps(pair.Sim, 250);
            Expect.True(pair.TSwings.OnIt >= 5 && pair.HSwings.OnIt >= 5, "both shoot every 1.5 s, T " + pair.TSwings.OnIt + " and H " + pair.HSwings.OnIt);
            Expect.True(pair.H.Life < pair.FullLife - 3.0f * pair.Hit && pair.T.Life < pair.FullLife - 3.0f * pair.Hit, "both lose life");
        }

        /// <summary>c3 (melee, both acquired, H hidden 0.2 s after T's second swing, before it lands): T starts no swing at H, and the hidden H goes on attacking T and hurts it (seen 12-12).</summary>
        public static void HideBeforeTheSwingLands(FakeWorld world)
        {
            var pair = Fighters(false, false);
            WaitAfterSecondAttack(pair, 10);
            var tLife = pair.T.Life;
            var hSwings = pair.HSwings.Swings;
            pair.H.IsHidden = true;
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 1);
            Expect.True(pair.HSwings.OnIt > hSwings || pair.HSwings.Swings > hSwings, "the hidden H went on attacking T");
            Expect.True(pair.T.Life < tLife, "and T lost life after the hide");
        }

        /// <summary>c4 (archers, both acquired, H hidden 0.87 s after T's second shot, the arrow in the air): T shoots no more at H. The run's c4 never fought, so this reads c7, whose twin the melee c3 and c6 show alike for acquired and ordered.</summary>
        public static void HideWithTheArrowInTheAir(FakeWorld world)
        {
            var pair = Fighters(true, false);
            WaitAfterSecondAttack(pair, 44);
            var tLife = pair.T.Life;
            pair.H.IsHidden = true;
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 1);
            Expect.True(pair.T.Life < tLife, "the hidden H went on shooting T");
        }

        /// <summary>c5 (melee, both acquired, H loaded 0.2 s after T's second swing): the load order stops H at once, T makes no more swings and stands where it is (position and life unchanged for 5 s), and H, loaded, never attacks again (seen 12-12).</summary>
        public static void LoadBeforeTheSwingLands(FakeWorld world)
        {
            var pair = Fighters(false, false);
            var transport = Unit.Create(Footman, Player.One, 2500.0f, 0.0f, Game.Instance);
            WaitAfterSecondAttack(pair, 10);
            var tLife = pair.T.Life;
            var hSwings = pair.HSwings.Swings;
            pair.Sim.World.Load(pair.H.Handle, transport.Handle);
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 1);
            Expect.Equal(hSwings, pair.HSwings.Swings, "loaded H attacked no more");
            Expect.Near(tLife, pair.T.Life, "T lost no life after the load");
            Expect.Near(50.0f, pair.T.X, "T stood where it was");
            Expect.Equal("", pair.T.CurrentOrder, "with no order");
        }

        /// <summary>c6 (melee, T ordered attack on H, H hidden 0.2 s after T's second swing): as c3, and when H is shown again T and H fight within a second (seen 12-12: T's attack 0.29 s after the show).</summary>
        public static void HideWithAnOrderedAttack(FakeWorld world)
        {
            var pair = Fighters(false, true);
            WaitAfterSecondAttack(pair, 10);
            var tLife = pair.T.Life;
            pair.H.IsHidden = true;
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 1);
            Expect.True(pair.T.Life < tLife, "the hidden H went on attacking T");
            pair.H.IsHidden = false;
            Steps(pair.Sim, 50);
            Expect.True(pair.TSwings.OnIt > 2, "T attacks H again within a second of the show");
        }

        /// <summary>c7 (archers, T ordered attack on H, H hidden 0.87 s after T's second shot, the arrow in the air): T shoots no more at H, and the hidden H goes on shooting T (seen 12-12).</summary>
        public static void HideWithAnOrderedShot(FakeWorld world)
        {
            var pair = Fighters(true, true);
            WaitAfterSecondAttack(pair, 44);
            var tLife = pair.T.Life;
            pair.H.IsHidden = true;
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 1);
            Expect.True(pair.T.Life < tLife, "the hidden H went on shooting T");
        }

        /// <summary>c8 (melee, both acquired, H hidden 0.8 s after T's second swing, the swing landed): H keeps both hits, T makes no third swing at H, the hidden H goes on attacking T, and when H is shown again they fight within a second (seen 12-12: T's attack 0.32 s after the show).</summary>
        public static void HideInTheBackswing(FakeWorld world)
        {
            var pair = Fighters(false, false);
            WaitAfterSecondAttack(pair, 40);
            var tLife = pair.T.Life;
            pair.H.IsHidden = true;
            var hLife = pair.H.Life;
            AfterTheHide(pair, hLife, 2);
            Expect.Near(pair.FullLife - 2.0f * pair.Hit, pair.H.Life, "H keeps both hits, the second had landed");
            Expect.True(pair.T.Life < tLife, "the hidden H went on attacking T");
            pair.H.IsHidden = false;
            Steps(pair.Sim, 50);
            Expect.True(pair.TSwings.OnIt > 2, "T attacks H again within a second of the show");
        }

        /// <summary>A unit unloaded in the middle of a fight fights again (seen 12-13, p43-fight-a, U8 to U10: out of the zeppelin, it acquired T 0.02 s later, T acquired it 0.08 s after that, and both swung within 0.2 s): H loaded 0.2 s after T's second swing, let out 3.5 s later, and T and H hit each other within a second.</summary>
        public static void UnloadedUnitFightsAgain(FakeWorld world)
        {
            var pair = Fighters(false, false);
            var transport = Unit.Create(Footman, Player.One, 2500.0f, 0.0f, Game.Instance);
            WaitAfterSecondAttack(pair, 10);
            pair.Sim.World.Load(pair.H.Handle, transport.Handle);
            Steps(pair.Sim, 175);
            var tSwings = pair.TSwings.OnIt;
            var hSwings = pair.HSwings.Swings;
            Expect.Equal(2, tSwings, "T swung no more while H was aboard");
            pair.Sim.World.LetOut(pair.H.Handle);
            Steps(pair.Sim, 50);
            Expect.True(pair.TSwings.OnIt > tSwings, "T attacked H within a second of the unload");
            Expect.True(pair.HSwings.Swings > hSwings, "and H attacked within a second of it");
        }

        /// <summary>Shown again, T acquires H where H stands within its acquisition range and fights on, and does not where it is beyond it (seen 12-13, p43-fight-a, A4 and A6: T walked 300 and 600 from H and acquired it 0.4 and 0.1 s after the show; A7: 1100 from H, acquisition range 800, nothing came). Footmen, acquisition range 500, 300 and 800 away.</summary>
        public static void ShownAgainFightsOnlyWithinAcquisitionRange(FakeWorld world)
        {
            var near = Fighters(false, false);
            near.H.IsHidden = true;
            near.T.OrderAt("move", 300.0f, 0.0f);
            Steps(near.Sim, 150);
            var before = near.TSwings.OnIt;
            near.H.IsHidden = false;
            Steps(near.Sim, 100);
            Expect.True(near.TSwings.OnIt > before, "T, 250 from H, acquired it and attacked it");
            var far = Fighters(false, false);
            far.H.IsHidden = true;
            far.H.Stop();
            far.T.OrderAt("move", 800.0f, 0.0f);
            Steps(far.Sim, 250);
            var kept = far.TSwings.OnIt;
            far.H.IsHidden = false;
            Steps(far.Sim, 100);
            Expect.Equal(kept, far.TSwings.OnIt, "T, 750 from H, did not attack it");
        }
    }
}
