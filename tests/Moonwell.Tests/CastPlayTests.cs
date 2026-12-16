using Moonwell.Objects;
using Moonwell.Testing;

namespace Moonwell.Tests
{
    /// <summary>The play of a cast at its times, on .NET: an item used on a target or at a place walks into the item ability's range and casts 0.12 s after the order at the earliest, a spell's effect comes the caster's cast point after the cast starts and its finish a backswing after that.</summary>
    public class CastPlayTests
    {
        private static readonly int CasterType = ObjectTypes.FourCC("h0cp");
        private static readonly int FoeType = ObjectTypes.FourCC("h0cf");
        private static readonly int WandType = ObjectTypes.FourCC("I0cw");
        private static readonly int WandSpell = ObjectTypes.FourCC("A0cw");
        private static readonly int BoltSpell = ObjectTypes.FourCC("A0cb");

        private sealed class EmptyMap : Map
        {
        }

        /// <summary>The simulation of the cast under test; its play step is what the log's times are read from.</summary>
        private static Simulation sim = null!;

        private static void Note(string line)
        {
            TestLog.Lines.Add(line + "@" + sim.World.PlayedSteps);
        }

        /// <summary>A unit that logs the events of its casts and item uses with the play step they come in.</summary>
        private sealed class CastLogger : Unit
        {
            public override void OnCasting(Cast cast)
            {
                Note("unit-casting");
            }

            public override void OnCast(Cast cast)
            {
                Note("unit-cast");
            }

            public override void OnCastEnded(Cast cast)
            {
                Note("unit-ended" + (cast.RanToEnd ? "-ran" : ""));
            }

            public override void OnItemUsed(Item item)
            {
                Note("used" + (item.IsGone ? "-gone" : "") + "-charges-" + item.Charges);
            }
        }

        /// <summary>An ability class that logs its reactions with the item's charges, which a wand's ability reads off the wand.</summary>
        private sealed class SpyAbility : Ability
        {
            public override void OnCasting(Cast cast)
            {
                Note("casting");
            }

            public override void OnCast(Cast cast)
            {
                Note("cast-" + (cast.Target == null ? "" : "unit-") + (int)cast.X + "," + (int)cast.Y);
            }

            public override void OnFinished(Cast cast)
            {
                Note("finished");
            }
        }

        private static Unit Make(int type, float x, float y, Player owner)
        {
            return Unit.Create(type, owner, x, y, Game.Instance);
        }

        /// <summary>A caster of speed 300 with a wand of 3 charges and a spell (range 600) of its own, and a foe 300 or more away.</summary>
        private static Unit Start(int wandCharges, bool perishable, float cast, float backswing)
        {
            sim = Simulation.Start(new EmptyMap());
            sim.SetNumbers(CasterType, new UnitNumbers { Life = 500.0f, MoveSpeed = 300.0f, MaxMana = 200.0f, Mana = 200.0f, CastPoint = cast, CastBackswing = backswing });
            sim.SetNumbers(FoeType, new UnitNumbers { Life = 500.0f });
            ObjectTypes.Unit(CasterType, () => new CastLogger());
            ObjectTypes.Ability(WandSpell, () => new SpyAbility());
            ObjectTypes.Ability(BoltSpell, () => new SpyAbility());
            sim.World.SetTypeValue(WandType, "iuse", wandCharges);
            sim.World.SetTypeValue(WandType, "iper", perishable);
            sim.World.SetItemAbilityData(WandType, WandSpell, 0, 0.0f, 0, 600.0f);
            TestLog.Lines.Clear();
            return Make(CasterType, 0.0f, 0.0f, Player.One);
        }

        private static void Steps(int count)
        {
            for (var i = 0; i < count; i++)
            {
                sim.Run(0.02f);
            }
        }

        /// <summary>A wand of 3 used on a foe 300 away, in the 600 range: nothing at the order and for 5 steps, then at the 6th step (0.12 s, seen 12-14) the ability's and the unit's channel and effect events and the ability's finish, then the use event reading 2, and the unit idle. Before the change no event came and the charge stayed 3.</summary>
        [Fact]
        public void AWandUsedOnATargetInRangeCastsAfterTwelveHundredthsOfASecond()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var wand = Item.Create(WandType, caster, Game.Instance);
            var at = sim.World.PlayedSteps;

            Assert.True(caster.UseItemOn(wand, foe));
            Assert.Equal(3, wand.Charges);
            Steps(5);
            Assert.Equal(3, wand.Charges);
            Assert.Empty(TestLog.Lines);
            Assert.Equal(852008, caster.CurrentOrderId);

            Steps(1);
            var k = "@" + (at + 6);
            Assert.Equal(new[] { "casting" + k, "unit-casting" + k, "cast-unit-300,0" + k, "unit-cast" + k, "finished" + k, "used-charges-2" + k }, TestLog.Lines);
            Assert.Equal(2, wand.Charges);
            Assert.Equal("", caster.CurrentOrder);
            Assert.Equal(0.0f, caster.X);
            Steps(10);
            Assert.Equal(6, TestLog.Lines.Count);
        }

        /// <summary>A foe 1500 away, out of the 600 range: the unit walks up (to 900, 600 from the foe) with the charge kept, and the cast comes the step after it stands in range. Before the change the unit never moved.</summary>
        [Fact]
        public void AWandUsedOnATargetOutOfRangeCastsAfterTheWalk()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 1500.0f, 0.0f, Player.Two);
            var wand = Item.Create(WandType, caster, Game.Instance);
            var at = sim.World.PlayedSteps;

            Assert.True(caster.UseItemOn(wand, foe));
            Steps(100);
            Assert.Equal(3, wand.Charges);
            Assert.Empty(TestLog.Lines);
            Assert.InRange(caster.X, 590.0f, 610.0f);

            Steps(60);
            Assert.Equal(2, wand.Charges);
            Assert.Equal(6, TestLog.Lines.Count);
            Assert.Equal("casting@" + (at + 151), TestLog.Lines[0]);
            Assert.Equal("used-charges-2@" + (at + 151), TestLog.Lines[5]);
            Assert.Equal(900.0f, caster.X, 0.01f);
        }

        /// <summary>A perishable wand on its last charge, used on a foe: it is whole until the cast; inside the use event it is still there with 0 charges, as the game has it (seen 12-14); one step after the cast (the zero-second timer that finds the game's type id 0, as in the game) it is gone. A wand that is not perishable stays with 0 charges.</summary>
        [Fact]
        public void TheLastTargetedUseOfAPerishableItemEndsIt()
        {
            var caster = Start(1, true, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var wand = Item.Create(WandType, caster, Game.Instance);
            var at = sim.World.PlayedSteps;

            Assert.True(caster.UseItemOn(wand, foe));
            Assert.False(wand.IsGone);
            Steps(5);
            Assert.False(wand.IsGone);
            Assert.Equal(1, wand.Charges);

            Steps(1);
            Assert.Equal("used-charges-0@" + (at + 6), TestLog.Lines[TestLog.Lines.Count - 1]);
            Assert.False(wand.IsGone);
            Assert.Equal(0, wand.Charges);
            Steps(1);
            Assert.True(wand.IsGone);
            Assert.Equal(0, wand.Charges);
        }

        /// <summary>The same wand that is not perishable keeps its type and reads 0 charges, not gone, after its last use.</summary>
        [Fact]
        public void TheLastTargetedUseOfAnItemThatIsNotPerishableLeavesIt()
        {
            var caster = Start(1, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var wand = Item.Create(WandType, caster, Game.Instance);
            var at = sim.World.PlayedSteps;

            Assert.True(caster.UseItemOn(wand, foe));
            Steps(6);
            Assert.Equal("used-charges-0@" + (at + 6), TestLog.Lines[TestLog.Lines.Count - 1]);
            Steps(10);
            Assert.False(wand.IsGone);
            Assert.Equal(0, wand.Charges);
        }
        /// <summary>A wand used at a place 500 away: the events have the place and no target, and the charge goes at the use event.</summary>
        [Fact]
        public void AWandUsedAtAPlaceCastsThere()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var wand = Item.Create(WandType, caster, Game.Instance);
            var at = sim.World.PlayedSteps;

            Assert.True(caster.UseItemAt(wand, 500.0f, -200.0f));
            Steps(5);
            Assert.Equal(3, wand.Charges);
            Steps(1);
            var k = "@" + (at + 6);
            Assert.Equal(new[] { "casting" + k, "unit-casting" + k, "cast-500,-200" + k, "unit-cast" + k, "finished" + k, "used-charges-2" + k }, TestLog.Lines);
        }

        /// <summary>A unit ordered on to something else before the cast casts nothing and keeps its charge.</summary>
        [Fact]
        public void ANewOrderBeforeTheCastDropsTheUse()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var wand = Item.Create(WandType, caster, Game.Instance);

            Assert.True(caster.UseItemOn(wand, foe));
            Steps(3);
            Assert.True(caster.Order("stop"));
            Steps(20);
            Assert.Empty(TestLog.Lines);
            Assert.Equal(3, wand.Charges);
        }

        /// <summary>A unit with a cast point of 0.30 and a backswing of 0.50 ordered to cast: the channel event as the cast starts (the order's hold of 8 steps over), the effect 15 steps later with the mana spent and the cooldown started then, the finish and end-cast 25 steps after that. Before the change all three came in one step and the mana was gone at the channel event.</summary>
        [Fact]
        public void ASpellTakesEffectAfterTheCastPointAndFinishesAfterTheBackswing()
        {
            var caster = Start(3, false, 0.3f, 0.5f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            sim.World.PlaySpellEvents = true;
            sim.World.SetAbilityOrder(BoltSpell, "thunderbolt");
            var bolt = caster.AddAbility(BoltSpell);
            bolt.LiveManaCost = 50;
            bolt.LiveCooldown = 6.0f;
            var at = sim.World.PlayedSteps;

            Assert.True(caster.OrderOn("thunderbolt", foe));
            Steps(8);
            Assert.Empty(TestLog.Lines);
            Steps(1);
            Assert.Equal(new[] { "casting@" + (at + 9), "unit-casting@" + (at + 9) }, TestLog.Lines);
            Assert.Equal(200.0f, caster.Mana, 0.01f);
            Assert.Equal(0.0f, bolt.CooldownLeft, 0.01f);
            Assert.Equal("thunderbolt", caster.CurrentOrder);

            Steps(14);
            Assert.Equal(2, TestLog.Lines.Count);
            Steps(1);
            Assert.Equal(new[] { "casting@" + (at + 9), "unit-casting@" + (at + 9), "cast-unit-300,0@" + (at + 24), "unit-cast@" + (at + 24) }, TestLog.Lines);
            Assert.Equal(150.0f, caster.Mana, 0.01f);
            Assert.Equal(6.0f, bolt.CooldownLeft, 0.1f);

            Steps(24);
            Assert.Equal(4, TestLog.Lines.Count);
            Steps(1);
            Assert.Equal(new[] { "finished@" + (at + 49), "unit-ended-ran@" + (at + 49) }, TestLog.Lines.GetRange(4, 2));
            Assert.Equal("", caster.CurrentOrder);
        }

        /// <summary>A spell order at a unit its Targets Allowed does not take is refused at the order, as the game refuses it: false, and no mana spent. A list of enemies takes a foe and refuses the caster's own unit and an invulnerable foe; one of allies the reverse.</summary>
        [Fact]
        public void ASpellOrderAtAUnitItsTargetsAllowedRefusesIsRefused()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var own = Make(FoeType, 300.0f, 100.0f, Player.One);
            var guarded = Make(FoeType, 300.0f, 200.0f, Player.Two);
            guarded.IsInvulnerable = true;
            sim.World.SetAbilityOrder(BoltSpell, "thunderbolt");
            sim.World.SetAbilityTargets(BoltSpell, "air,ground,structure,vulnerable,enemies,neutral");
            var bolt = caster.AddAbility(BoltSpell);
            bolt.LiveManaCost = 50;

            Assert.False(caster.OrderOn("thunderbolt", own), "an own unit is not an enemy");
            Assert.False(caster.OrderOn("thunderbolt", guarded), "an invulnerable unit");
            Assert.Equal(200.0f, caster.Mana, 0.01f);
            Assert.True(caster.OrderOn("thunderbolt", foe));

            sim.World.SetAbilityTargets(BoltSpell, "air,ground,structure,vulnerable,player,allies,self");
            Assert.False(caster.OrderOn("thunderbolt", foe), "a foe is not an ally");
            Assert.True(caster.OrderOn("thunderbolt", own));
        }

        /// <summary>The order by class (OrderOn of the ability's class) at a unit the ability's Targets Allowed does not take is refused as the order by string is: false, and no mana spent.</summary>
        [Fact]
        public void ASpellOrderByClassAtAUnitItsTargetsAllowedRefusesIsRefused()
        {
            var caster = Start(3, false, 0.0f, 0.0f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            var own = Make(FoeType, 300.0f, 100.0f, Player.One);
            sim.World.SetAbilityOrder(BoltSpell, "thunderbolt");
            ObjectTypes.AbilityOrder(BoltSpell, "thunderbolt");
            sim.World.SetAbilityTargets(BoltSpell, "air,ground,structure,vulnerable,enemies,neutral");
            var bolt = caster.AddAbility(BoltSpell);
            bolt.LiveManaCost = 50;

            Assert.False(caster.OrderOn<SpyAbility>(own), "an own unit is not an enemy");
            Assert.Equal(200.0f, caster.Mana, 0.01f);
            Assert.True(caster.OrderOn<SpyAbility>(foe));

            sim.World.SetAbilityTargets(BoltSpell, "air,ground,structure,vulnerable,player,allies,self");
            Assert.False(caster.OrderOn<SpyAbility>(foe), "a foe is not an ally");
            Assert.True(caster.OrderOn<SpyAbility>(own));
        }

        /// <summary>A new order inside the cast point ends the cast with the end-cast event, no effect and nothing spent (seen 11-19); one inside the backswing ends it with no finish.</summary>
        [Fact]
        public void ANewOrderEndsACastInItsCastPointOrBackswing()
        {
            var caster = Start(3, false, 0.3f, 0.5f);
            var foe = Make(FoeType, 300.0f, 0.0f, Player.Two);
            sim.World.PlaySpellEvents = true;
            sim.World.SetAbilityOrder(BoltSpell, "thunderbolt");
            var bolt = caster.AddAbility(BoltSpell);
            bolt.LiveManaCost = 50;
            bolt.LiveCooldown = 6.0f;

            caster.OrderOn("thunderbolt", foe);
            Steps(15);
            Assert.Equal(2, TestLog.Lines.Count);
            Assert.True(caster.Order("stop"));
            Assert.Equal("unit-ended", TestLog.Lines[2].Substring(0, 10));
            Steps(40);
            Assert.Equal(3, TestLog.Lines.Count);
            Assert.Equal(200.0f, caster.Mana, 0.01f);
            Assert.Equal(0.0f, bolt.CooldownLeft, 0.01f);

            TestLog.Lines.Clear();
            caster.OrderOn("thunderbolt", foe);
            Steps(9 + 15);
            Assert.Equal(4, TestLog.Lines.Count);
            Assert.True(caster.Order("stop"));
            Steps(40);
            Assert.Equal(5, TestLog.Lines.Count);
            Assert.StartsWith("unit-ended@", TestLog.Lines[4]);
            Assert.Equal(150.0f, caster.Mana, 0.01f);
        }

        /// <summary>An Archmage and a Mountain King read their types' cast point and backswing from the object data, the field the game's effect followed.</summary>
        [Fact]
        public void ATypeReadsItsCastPointFromItsObjectData()
        {
            sim = Simulation.Start(new EmptyMap());
            var archmage = Unit.Create(ObjectTypes.FourCC("Hamg"), Player.One, 0.0f, 0.0f, Game.Instance);
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);

            Assert.Equal(0.3f, sim.World.CastPointOf(archmage.Handle), 0.001f);
            Assert.Equal(2.4f, sim.World.CastBackswingOf(archmage.Handle), 0.001f);
            Assert.Equal(0.4f, sim.World.CastPointOf(king.Handle), 0.001f);
            Assert.Equal(0.5f, sim.World.CastBackswingOf(king.Handle), 0.001f);
        }
    }
}
