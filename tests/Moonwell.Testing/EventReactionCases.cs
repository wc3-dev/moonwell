using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check the reactions to a unit starting an attack, using an item, starting to cast, changing hands, a building's training and a hero's revive (J435, J456, J480, J489, J490).</summary>
    public static class EventReactionCases
    {
        private static readonly int PlainType = ObjectTypes.FourCC("h0ev");
        private static readonly int HeroType = ObjectTypes.FourCC("H0ev");
        private static readonly int ItemType = ObjectTypes.FourCC("I0ev");
        private static readonly int SpellId = ObjectTypes.FourCC("A0ev");

        /// <summary>A unit class that logs every reaction of this file.</summary>
        private sealed class Logging : Unit
        {
            public override void OnAttacking(Unit target) => TestLog.Lines.Add("unit attacking " + target.Owner.Slot);

            public override void OnAttacked(Unit attacker) => TestLog.Lines.Add("unit attacked by " + attacker.Owner.Slot);

            public override void OnItemUsed(Item item) => TestLog.Lines.Add("unit used");

            public override void OnCasting(Cast cast) => TestLog.Lines.Add("unit casting");

            public override void OnCastEnded(Cast cast) => TestLog.Lines.Add("unit cast ended " + cast.TookEffect + " " + cast.HasEnded);

            public override void OnOwnerChanged(Player previous) => TestLog.Lines.Add("unit owner " + previous.Slot + " to " + Owner.Slot);

            public override void OnTrained(Unit trainedUnit) => TestLog.Lines.Add("unit trained");
        }

        /// <summary>A hero class that logs its revive.</summary>
        private sealed class RevivingHero : Hero
        {
            public override void OnRevived() => TestLog.Lines.Add("hero revived " + IsAlive);
        }

        /// <summary>A unit component that logs the same.</summary>
        private sealed class Part : UnitComponent
        {
            public override void OnAttacking(Unit target) => TestLog.Lines.Add("component attacking");

            public override void OnAttacked(Unit attacker) => TestLog.Lines.Add("component attacked");

            public override void OnItemUsed(Item item) => TestLog.Lines.Add("component used");

            public override void OnCasting(Cast cast) => TestLog.Lines.Add("component casting");

            public override void OnCastEnded(Cast cast) => TestLog.Lines.Add("component cast ended");

            public override void OnOwnerChanged(Player previous) => TestLog.Lines.Add("component owner");

            public override void OnRevived() => TestLog.Lines.Add("component revived");
        }

        /// <summary>The map reactions, as a game component.</summary>
        private sealed class GameWatch : GameComponent
        {
            private readonly string who;

            public GameWatch(string who)
            {
                this.who = who;
            }

            public override void OnUnitAttacked(Unit attacker, Unit target) => TestLog.Lines.Add(who + " attacked " + attacker.Owner.Slot + ">" + target.Owner.Slot);

            public override void OnItemUsed(Unit usingUnit, Item usedItem) => TestLog.Lines.Add(who + " used");

            public override void OnUnitCasting(Cast cast) => TestLog.Lines.Add(who + " casting " + cast.Ability.Id.ToString());

            public override void OnUnitCastEnded(Cast cast) => TestLog.Lines.Add(who + " cast ended " + cast.Ability.Id.ToString());

            public override void OnUnitOwnerChanged(Unit unit, Player previous) => TestLog.Lines.Add(who + " owner " + previous.Slot + " to " + unit.Owner.Slot);

            public override void OnTrainStarted(Unit building, int unitTypeId) => TestLog.Lines.Add(who + " train started " + unitTypeId.ToString());

            public override void OnTrainCancelled(Unit building, int unitTypeId) => TestLog.Lines.Add(who + " train cancelled " + unitTypeId.ToString());

            public override void OnTrained(Unit building, Unit trainedUnit) => TestLog.Lines.Add(who + " trained " + building.Owner.Slot + ">" + trainedUnit.Owner.Slot);

            public override void OnHeroRevived(Hero revivedHero) => TestLog.Lines.Add(who + " revived");
        }

        /// <summary>The map reactions, as a player component.</summary>
        private sealed class PlayerWatch : PlayerComponent
        {
            private readonly string who;

            public PlayerWatch(string who)
            {
                this.who = who;
            }

            public override void OnUnitAttacked(Unit attacker, Unit target) => TestLog.Lines.Add(who + " attacked " + attacker.Owner.Slot + ">" + target.Owner.Slot);

            public override void OnItemUsed(Unit usingUnit, Item usedItem) => TestLog.Lines.Add(who + " used");

            public override void OnUnitCasting(Cast cast) => TestLog.Lines.Add(who + " casting " + cast.Ability.Id.ToString());

            public override void OnUnitCastEnded(Cast cast) => TestLog.Lines.Add(who + " cast ended " + cast.Ability.Id.ToString());

            public override void OnUnitOwnerChanged(Unit unit, Player previous) => TestLog.Lines.Add(who + " owner " + previous.Slot + " to " + unit.Owner.Slot);

            public override void OnTrainStarted(Unit building, int unitTypeId) => TestLog.Lines.Add(who + " train started " + unitTypeId.ToString());

            public override void OnTrainCancelled(Unit building, int unitTypeId) => TestLog.Lines.Add(who + " train cancelled " + unitTypeId.ToString());

            public override void OnTrained(Unit building, Unit trainedUnit) => TestLog.Lines.Add(who + " trained " + building.Owner.Slot + ">" + trainedUnit.Owner.Slot);

            public override void OnHeroRevived(Hero revivedHero) => TestLog.Lines.Add(who + " revived");
        }

        /// <summary>Makes a Logging unit of a player with a component.</summary>
        private static Unit Made(FakeWorld world, int slot)
        {
            var made = Unit.Of(world.NewUnit(PlainType, slot: slot))!;
            made.Add(new Part());
            return made;
        }

        /// <summary>Registers the classes, and adds a game and a player 0 and 1 watcher.</summary>
        private static void Arena()
        {
            TestLog.Lines.Clear();
            ObjectTypes.Unit(PlainType, () => new Logging());
            ObjectTypes.Unit(HeroType, () => new RevivingHero());
            Game.Instance.Add(new GameWatch("game"));
            Player.Get(0).Add(new PlayerWatch("p0"));
            Player.Get(1).Add(new PlayerWatch("p1"));
        }

        private static string Lines()
        {
            var lines = string.Join(", ", TestLog.Lines.ToArray());
            TestLog.Lines.Clear();
            return lines;
        }

        /// <summary>A started attack runs the attacker's reaction and its components', the attacked unit's and its components', then the game's, the attacker's player's and the attacked unit's; one player that owns both hears it once. It is listened for only once a reaction needs it.</summary>
        public static void Attack(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.Attack), "not listened for before a reaction needs it");
            Arena();
            Expect.True(world.Listening.Contains(GameEvent.Attack), "listened for");
            var attacker = Made(world, 0);
            var target = Made(world, 1);
            TestLog.Lines.Clear();
            world.StartAttack(attacker.Handle, target.Handle);
            Expect.Equal("unit attacking 1, component attacking, unit attacked by 0, component attacked, game attacked 0>1, p0 attacked 0>1, p1 attacked 0>1", Lines(), "two players");
            var friend = Made(world, 0);
            TestLog.Lines.Clear();
            world.StartAttack(attacker.Handle, friend.Handle);
            Expect.Equal("unit attacking 0, component attacking, unit attacked by 0, component attacked, game attacked 0>0, p0 attacked 0>0", Lines(), "one player");
        }

        /// <summary>A unit and a target Moonwell has not seen are taken in for a map reaction; one with nothing wanting the event runs nothing.</summary>
        public static void AttackUnseen(FakeWorld world)
        {
            TestLog.Lines.Clear();
            var plain = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 0);
            var other = world.NewUnit(ObjectTypes.FourCC("hfoo"), slot: 1);
            world.StartAttack(plain, other);
            Expect.Equal("", Lines(), "nothing listens");
            Game.Instance.Add(new GameWatch("game"));
            world.StartAttack(plain, other);
            Expect.Equal("game attacked 0>1", Lines(), "the map hears units it had not seen");
            Expect.True(Unit.Of(plain) != null && Unit.Of(other) != null, "both taken in");
        }

        /// <summary>A used item runs the unit's reaction, its components', the game's and the unit's player's, for an item of any kind.</summary>
        public static void ItemUsed(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.ItemUse), "not listened for before a reaction needs it");
            Arena();
            Expect.True(world.Listening.Contains(GameEvent.ItemUse), "listened for");
            var user = Made(world, 0);
            var item = world.NewItem(ItemType);
            world.GiveItem(user.Handle, item);
            TestLog.Lines.Clear();
            Expect.True(world.UseItem(user.Handle, item), "the item is used");
            Expect.Equal("unit used, component used, game used, p0 used", Lines(), "the reactions");
            Expect.True(!world.UseItem(user.Handle, world.NewItem(ItemType)), "an item it does not hold is not used");
            Expect.Equal("", Lines(), "no reaction");
        }

        /// <summary>A cast's start runs the caster's reaction, its components', the game's and the caster's player's, for an ability with no class too, and one the ability's OnCasting refuses runs none.</summary>
        public static void CastStarts(FakeWorld world)
        {
            Arena();
            var caster = Made(world, 0);
            world.SetAbilityLevel(caster.Handle, SpellId, 1);
            TestLog.Lines.Clear();
            world.StartCasting(caster.Handle, SpellId);
            Expect.Equal("unit casting, component casting, game casting " + SpellId + ", p0 casting " + SpellId, Lines(), "an ability with no class");
            Expect.True(world.TakeEffect(caster.Handle, SpellId), "it takes effect");
            ObjectTypes.Ability(SpellId, () => new Refusing());
            var second = Made(world, 0);
            world.SetAbilityLevel(second.Handle, SpellId, 1);
            TestLog.Lines.Clear();
            world.StartCasting(second.Handle, SpellId);
            Expect.Equal("ability casting", Lines(), "a refused cast starts nothing for the unit");
        }

        /// <summary>A cast's end runs the caster's reaction, its components', the game's and the caster's player's, once, with the cast not yet ended and its effect known: for a cast stopped before its effect, for one that took effect, for an ability with no class, and not for a cast the caster's next cast already ended.</summary>
        public static void CastEnds(FakeWorld world)
        {
            Arena();
            var caster = Made(world, 0);
            world.SetAbilityLevel(caster.Handle, SpellId, 1);
            world.StartCasting(caster.Handle, SpellId);
            TestLog.Lines.Clear();
            world.OrderUnit(caster.Handle, "stop");
            Expect.Equal("unit cast ended False False, component cast ended, game cast ended " + SpellId + ", p0 cast ended " + SpellId, Lines(), "stopped before its effect");
            world.StartCasting(caster.Handle, SpellId);
            Expect.True(world.TakeEffect(caster.Handle, SpellId), "it takes effect");
            TestLog.Lines.Clear();
            Inbound.SpellEnded(caster.Handle, SpellId);
            Expect.Equal("unit cast ended True False, component cast ended, game cast ended " + SpellId + ", p0 cast ended " + SpellId, Lines(), "ended after its effect");
            Inbound.SpellEnded(caster.Handle, SpellId);
            Expect.Equal("", Lines(), "nothing left to end");
        }

        /// <summary>An ability class that refuses every cast.</summary>
        private sealed class Refusing : Ability
        {
            public override void OnCasting(Cast cast)
            {
                TestLog.Lines.Add("ability casting");
                cast.Refuse("no");
            }

            public override void OnCast(Cast cast)
            {
            }
        }

        /// <summary>A unit given to another player runs its reaction, its components', the game's, the new owner's and the previous owner's, with the previous player; a unit given to the player that has it runs none.</summary>
        public static void OwnerChanged(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.OwnerChange), "not listened for before a reaction needs it");
            Arena();
            Expect.True(world.Listening.Contains(GameEvent.OwnerChange), "listened for");
            var unit = Made(world, 0);
            TestLog.Lines.Clear();
            unit.Owner = Player.Get(1);
            Expect.Equal("unit owner 0 to 1, component owner, game owner 0 to 1, p1 owner 0 to 1, p0 owner 0 to 1", Lines(), "from code");
            unit.Owner = Player.Get(1);
            Expect.Equal("", Lines(), "to its own player");
            world.SetOwner(unit.Handle, world.PlayerAt(0));
            Expect.Equal("unit owner 1 to 0, component owner, game owner 1 to 0, p0 owner 1 to 0, p1 owner 1 to 0", Lines(), "by the game");
        }

        /// <summary>A map component hears a building's training start, cancel and finish for any building, with the building's own OnTrained first and the trained unit taken in; the game's components, then the building's owner's.</summary>
        public static void MapTraining(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.Train), "not listened for before a reaction needs it");
            Arena();
            Expect.True(world.Listening.Contains(GameEvent.Train), "listened for");
            var barracks = world.NewUnit(ObjectTypes.FourCC("hbar"), slot: 0);
            var footman = ObjectTypes.FourCC("hfoo");
            world.StartTraining(barracks, footman);
            world.CancelTraining(barracks, footman);
            Expect.Equal("game train started " + footman + ", p0 train started " + footman + ", game train cancelled " + footman + ", p0 train cancelled " + footman, Lines(), "start and cancel");
            var held = Unit.Of(world.NewUnit(PlainType, slot: 0))!;
            world.FinishTraining(held.Handle, world.NewUnit(footman, slot: 0));
            Expect.Equal("unit trained, game trained 0>0, p0 trained 0>0", Lines(), "a finish, on a building with a class");
            world.FinishTraining(barracks, world.NewUnit(footman, slot: 0));
            Expect.Equal("game trained 0>0, p0 trained 0>0", Lines(), "a finish, on a building Moonwell had not seen");
        }

        /// <summary>A hero that used an Ankh and died is heard as revived when it reads alive again, though the game fires no revive event for it, once; a hero that used no Ankh is not watched, a look gives up after 12 s, and the game's own revive event first is heard once.</summary>
        public static void Reincarnation(FakeWorld world)
        {
            Arena();
            var hero = (Hero)Unit.Of(world.NewUnit(HeroType, slot: 0, hero: true))!;
            hero.Add(new Part());
            var ankh = world.NewItem(ObjectTypes.FourCC("ankh"));
            world.GiveItem(hero.Handle, ankh);
            Expect.True(world.UseItem(hero.Handle, ankh), "the ankh is used");
            hero.Kill();
            world.Advance(1f);
            TestLog.Lines.Clear();
            Expect.True(!hero.IsAlive, "still dead");
            world.Advance(1f);
            Expect.Equal("", Lines(), "not heard while dead");
            Expect.True(world.Reincarnate(hero.Handle, 500f), "the game brings it back");
            world.Advance(0.5f);
            Expect.Equal("hero revived True, component revived, game revived, p0 revived", Lines(), "heard once, alive");
            world.Advance(20f);
            Expect.Equal("", Lines(), "not again");
            var plain = (Hero)Unit.Of(world.NewUnit(HeroType, slot: 0, hero: true))!;
            plain.Kill();
            world.Reincarnate(plain.Handle, 500f);
            world.Advance(5f);
            Expect.Equal("", Lines(), "a hero that used no ankh is not watched");
            var lost = (Hero)Unit.Of(world.NewUnit(HeroType, slot: 0, hero: true))!;
            var second = world.NewItem(ObjectTypes.FourCC("ankh"));
            world.GiveItem(lost.Handle, second);
            world.UseItem(lost.Handle, second);
            lost.Kill();
            world.Advance(15f);
            TestLog.Lines.Clear();
            world.Reincarnate(lost.Handle, 500f);
            world.Advance(5f);
            Expect.Equal("", Lines(), "the look gave up after 12 s");
            var altar = (Hero)Unit.Of(world.NewUnit(HeroType, slot: 0, hero: true))!;
            var third = world.NewItem(ObjectTypes.FourCC("ankh"));
            world.GiveItem(altar.Handle, third);
            world.UseItem(altar.Handle, third);
            altar.Kill();
            TestLog.Lines.Clear();
            Expect.True(altar.Revive(1f, 2f), "revived by the game's event");
            world.Advance(5f);
            Expect.Equal("hero revived True, game revived, p0 revived", Lines(), "once, not twice");
        }

        /// <summary>A hero revived runs the hero's OnRevived, its components', the game's and the hero's player's, with the hero alive; it is listened for only once a reaction needs it.</summary>
        public static void Revive(FakeWorld world)
        {
            Expect.True(!world.Listening.Contains(GameEvent.Revive), "not listened for before a reaction needs it");
            Arena();
            Expect.True(world.Listening.Contains(GameEvent.Revive), "listened for");
            var hero = (Hero)Unit.Of(world.NewUnit(HeroType, slot: 0, hero: true))!;
            hero.Add(new Part());
            TestLog.Lines.Clear();
            Expect.True(!hero.Revive(1f, 2f), "a living hero is not revived");
            Expect.Equal("", Lines(), "no reaction");
            hero.Kill();
            TestLog.Lines.Clear();
            Expect.True(hero.Revive(1f, 2f), "the dead hero is revived");
            Expect.Equal("hero revived True, component revived, game revived, p0 revived", Lines(), "the reactions");
        }
    }
}
