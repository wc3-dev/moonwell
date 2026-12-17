namespace Moonwell.Testing
{
    /// <summary>Cases for what the simulation plays of walking units, on the game's own footman.</summary>
    public static class SimulationReportedCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        private static void Steps(Simulation sim, int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>A move goes on at the move speed the unit has at each step: a speed set mid-walk, down or up, is the speed of the steps after it, from where the unit stands, and the walk still ends exactly on the point.</summary>
        public static void WalkFollowsSpeedChange(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var unit = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            unit.OrderAt("move", 2000.0f, 0.0f); // 270 a second: ceil(2000 x 50 / 270) = 371 steps, ready at 9
            Steps(sim, 50); // 42 walking steps
            var before = unit.X;
            Expect.Near(2000.0f * 42.0f / 371.0f, before, "at 270 after a second"); // 226.42
            unit.MoveSpeed = 150.0f;
            // The next step plans again from there: 1773.58 to go at 150 is ceil(591.19) = 592 steps of 2.996.
            Steps(sim, 50);
            Expect.Near((2000.0f - before) * 50.0f / 592.0f, unit.X - before, "at 150 in the next second"); // 149.80
            unit.MoveSpeed = 300.0f;
            // 1623.8 to go at 300 is ceil(270.6) = 271 steps of 5.99.
            var middle = unit.X;
            Steps(sim, 50);
            Expect.Near((2000.0f - middle) * 50.0f / 271.0f, unit.X - middle, "at 300 after that");
            Expect.True(sim.RunUntil(() => unit.CurrentOrder == "", 10.0f), "it arrives");
            Expect.True(unit.X == 2000.0f && unit.Y == 0.0f, "on the point, not " + unit.X + ", " + unit.Y);
            Expect.Equal(1, sim.OrdersOf(unit), "one order");
        }

        /// <summary>Starts a simulation and gives the footman its numbers, which the Lua run has no object data for.</summary>
        private static Simulation StartWithFootmen()
        {
            var sim = Simulation.Start();
            sim.SetNumbers(Footman, new UnitNumbers { Life = 420.0f, MoveSpeed = 270.0f, AttackRange = 90.0f, AttackCooldown = 1.35f, Damage = 12, DamageDice = 1, DamageSides = 2, AcquisitionRange = 500.0f });
            return sim;
        }

        /// <summary>A hit from code on an invulnerable unit loses no life, as the game's does not (seen by a map on 0.48.0; DAMAGED reads 0, seen 10-31): the call still answers a hit, its amount 0, whatever the kind or the area, a vulnerable unit takes it again, and a kill by code or a set life still works.</summary>
        public static void InvulnerableTakesNoDamageFromCode(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var source = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create(Footman, Player.Two, 100.0f, 0.0f, Game.Instance);
            target.IsInvulnerable = true;
            var hit = source.Damage(target, 50.0f, DamageKind.Universal);
            Expect.Near(420.0f, target.Life, "a universal hit loses nothing");
            Expect.True(hit != null, "the call answers a hit");
            Expect.Near(0.0f, hit!.Amount, "of nothing");
            source.Damage(target, 50.0f, DamageKind.Normal);
            source.Damage(target, 50.0f, area: true);
            Expect.Near(420.0f, target.Life, "nor does a normal hit or an area one");
            Expect.True(target.IsAlive, "and it lives");

            target.IsInvulnerable = false;
            source.Damage(target, 50.0f, DamageKind.Universal);
            Expect.Near(370.0f, target.Life, "vulnerable again it takes the hit");

            target.IsInvulnerable = true;
            target.Life = 100.0f;
            Expect.Near(100.0f, target.Life, "a set life stands");
            target.Kill();
            Expect.True(!target.IsAlive, "a kill by code kills");
        }

        /// <summary>DestructablesInWorld lists the placed ones, then those made at run time in the order made; a dead or a hidden one too, a removed one not, and none twice.</summary>
        public static void DestructablesInWorldListsCreatedOnes(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var tree = ObjectTypes.FourCC("LTlt");
            var editor = sim.World.NewDestructable(tree);
            sim.World.PlacedDestructables.Add(editor);
            var first = Destructable.Create(tree, 100.0f, 100.0f, Game.Instance);
            var dead = Destructable.Create(tree, 200.0f, 100.0f, Game.Instance);
            var hidden = Destructable.Create(tree, 300.0f, 100.0f, Game.Instance);
            var gone = Destructable.Create(tree, 400.0f, 100.0f, Game.Instance);
            var last = Destructable.Create(tree, 500.0f, 100.0f, Game.Instance);
            dead.Kill();
            hidden.IsHidden = true;
            gone.Remove();
            sim.World.PlacedDestructables.Add(first.Handle);
            var found = sim.World.DestructablesInWorld();
            Expect.Equal(5, found.Count, "the placed one, the first, the dead, the hidden and the last");
            Expect.Same(editor, found[0], "the placed one first");
            Expect.Same(first.Handle, found[1], "a made one that is also placed is listed once, among the placed");
            Expect.Same(dead.Handle, found[2], "then the made ones in order, the dead one too");
            Expect.Same(hidden.Handle, found[3], "the hidden one");
            Expect.Same(last.Handle, found[4], "and the last, past the removed one");
        }

        /// <summary>ItemsInWorld lists the placed items, then those made or dropped at run time in the order they first lay on the ground; a carried item is not listed until dropped (seen 11-02) and a removed one never, and none is listed twice.</summary>
        public static void ItemsInWorldListsCreatedOnes(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var potion = ObjectTypes.FourCC("phea");
            var editor = sim.World.NewItem(potion);
            sim.World.PlacedItems.Add(editor);
            var carrier = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var first = Item.Create(potion, 100.0f, 0.0f, Game.Instance);
            var carried = Item.Create(potion, 200.0f, 0.0f, Game.Instance);
            var gone = Item.Create(potion, 300.0f, 0.0f, Game.Instance);
            var last = Item.Create(potion, 400.0f, 0.0f, Game.Instance);
            Expect.True(carrier.Give(carried), "the carrier takes one");
            gone.Remove();
            sim.World.PlacedItems.Add(first.Handle);
            var found = sim.World.ItemsInWorld();
            Expect.Equal(3, found.Count, "the placed one, the first and the last");
            Expect.Same(editor, found[0], "the placed one first");
            Expect.Same(first.Handle, found[1], "a made one that is also placed is listed once");
            Expect.Same(last.Handle, found[2], "then the made ones, past the carried and the removed");
            carrier.Drop(carried);
            found = sim.World.ItemsInWorld();
            Expect.Equal(4, found.Count, "the dropped one is on the ground again");
            Expect.Same(carried.Handle, found[2], "in the order it was made");
        }

        /// <summary>A hidden unit neither acquires nor is acquired: two idle enemy footmen 50 apart, one hidden, do nothing for 5 s (seen 12-12).</summary>
        public static void HiddenUnitsDoNotFight(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var hidden = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var shown = Unit.Create(Footman, Player.Two, 50.0f, 0.0f, Game.Instance);
            hidden.IsHidden = true;
            Steps(sim, 250);
            Expect.Near(420.0f, hidden.Life, "the hidden one is not hit");
            Expect.Near(420.0f, shown.Life, "the shown one is not hit");
            Expect.Equal("", shown.CurrentOrder, "the shown one acquired nothing");
            Expect.Equal(0, sim.OrdersOf(shown), "and was given no order");
        }

        /// <summary>A unit in a transport is as a hidden one: it neither acquires nor is acquired (seen 12-12). The transport is out of the enemy's range here.</summary>
        public static void LoadedUnitsDoNotFight(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var cargo = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var transport = Unit.Create(Footman, Player.One, 2500.0f, 0.0f, Game.Instance);
            var enemy = Unit.Create(Footman, Player.Two, 50.0f, 0.0f, Game.Instance);
            sim.World.Load(cargo.Handle, transport.Handle);
            Expect.True(sim.World.IsLoaded(cargo.Handle), "it is loaded");
            Steps(sim, 250);
            Expect.Near(420.0f, cargo.Life, "the loaded one is not hit");
            Expect.Near(420.0f, enemy.Life, "the enemy is not hit");
            Expect.Equal(0, sim.OrdersOf(enemy), "the enemy was given no order");
        }

        /// <summary>An attack order on a hidden unit is taken, the unit walks up to it, and then the order is gone with no swing and no damage (seen 12-12). The unit stands at its range from the hidden one, and the order ends in the step it arrives (a choice: the game's drop was seen within half a second of arriving).</summary>
        public static void AttackOnAHiddenUnitWalksUpAndEnds(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var attacker = Unit.Create(Footman, Player.One, 300.0f, 0.0f, Game.Instance);
            var hidden = Unit.Create(Footman, Player.Two, 0.0f, 0.0f, Game.Instance);
            hidden.IsHidden = true;
            Expect.True(attacker.OrderOn("attack", hidden), "the order is taken");
            Expect.Equal("attack", attacker.CurrentOrder, "and reads attack at once");
            Steps(sim, 20);
            Expect.True(attacker.X < 300.0f && attacker.X > 152.0f, "it walks up, at " + attacker.X);
            Expect.Equal("attack", attacker.CurrentOrder, "still on the order on the way");
            Expect.True(sim.RunUntil(() => attacker.CurrentOrder == "", 5.0f), "the order ends");
            Expect.Near(152.0f, attacker.X, "at its range and both collision sizes from the hidden one"); // 90 + 31 + 31
            Steps(sim, 150);
            Expect.Near(420.0f, hidden.Life, "no damage");
            Expect.Near(420.0f, attacker.Life, "none back");
            Expect.Equal("", attacker.CurrentOrder, "no order after");
            Expect.Equal(1, sim.OrdersOf(attacker), "and none given again");
        }

        /// <summary>A hidden unit shown again is acquired and acquires, as any idle pair does (seen 12-12).</summary>
        public static void ShownAgainFights(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var first = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var second = Unit.Create(Footman, Player.Two, 50.0f, 0.0f, Game.Instance);
            first.IsHidden = true;
            Steps(sim, 125);
            Expect.Near(420.0f, second.Life, "nothing while hidden");
            first.IsHidden = false;
            Steps(sim, 150);
            Expect.True(first.Life < 420.0f, "the first is hit once shown");
            Expect.True(second.Life < 420.0f, "and the second");
        }

        /// <summary>An attack a unit took on its own ends when its target becomes an ally: two idle enemy footmen 50 apart, fighting, stop hitting each other after MakeAllies.</summary>
        public static void AcquiredAttackEndsAtAlliance(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var first = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var second = Unit.Create(Footman, Player.Two, 50.0f, 0.0f, Game.Instance);
            Steps(sim, 100);
            Expect.True(first.Life < 420.0f && second.Life < 420.0f, "they fight first");
            Player.One.MakeAllies(Player.Two);
            Steps(sim, 50);
            var firstLife = first.Life;
            var secondLife = second.Life;
            Steps(sim, 200);
            Expect.Near(firstLife, first.Life, "the first is hit no more");
            Expect.Near(secondLife, second.Life, "nor the second");
            Expect.Equal("", first.CurrentOrder, "the first reads no order");
            Expect.Equal("", second.CurrentOrder, "nor the second");
        }

        /// <summary>An attack ordered on a unit goes on after it becomes an ally, as documented; the target's own acquired attack ends.</summary>
        public static void OrderedAttackGoesOnAtAlliance(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var attacker = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create(Footman, Player.Two, 50.0f, 0.0f, Game.Instance);
            Expect.True(attacker.OrderOn("attack", target), "the order is taken");
            Steps(sim, 100);
            Player.One.MakeAllies(Player.Two);
            Steps(sim, 50);
            var attackerLife = attacker.Life;
            var targetLife = target.Life;
            Steps(sim, 200);
            Expect.True(target.Life < targetLife, "the ordered attack goes on");
            Expect.Near(attackerLife, attacker.Life, "the target's acquired attack ended");
        }

        /// <summary>UnitsInWorld lists every unit in the world, as the game's enumeration over every player slot does: the units a map placed and those Unit.Create made, a dead one and a hidden one too, and none the game has removed; one that is also in PlacedUnits (the old workaround) is listed once.</summary>
        public static void UnitsInWorldListsCreatedUnits(FakeWorld world)
        {
            var sim = StartWithFootmen();
            var editor = sim.World.NewUnit(Footman);
            sim.World.PlacedUnits.Add(editor);
            var scout = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var dead = Unit.Create(Footman, Player.One, 100.0f, 0.0f, Game.Instance);
            var hidden = Unit.Create(Footman, Player.Two, 200.0f, 0.0f, Game.Instance);
            var gone = Unit.Create(Footman, Player.Two, 300.0f, 0.0f, Game.Instance);
            dead.Kill();
            hidden.IsHidden = true;
            gone.Remove();
            var found = sim.World.UnitsInWorld();
            Expect.True(found.Contains(editor), "the placed unit");
            Expect.True(found.Contains(scout.Handle), "the created unit");
            Expect.True(found.Contains(dead.Handle), "the dead one");
            Expect.True(found.Contains(hidden.Handle), "the hidden one");
            Expect.True(!found.Contains(gone.Handle), "not the removed one");
            sim.World.PlacedUnits.Add(scout.Handle);
            var times = 0;
            foreach (var one in sim.World.UnitsInWorld())
            {
                times += one == scout.Handle ? 1 : 0;
            }

            Expect.Equal(1, times, "a created unit that is also placed is listed once");
        }
    }
}
