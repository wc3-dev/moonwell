using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases for the unit, player and ability gaps closed in release/0.32.0 (J498, J499, J505): reads a combat or AI port needed, a unit type's preload, a unit's replacement, and the world calls behind them.</summary>
    public static class Release032GapCases
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");
        private static readonly int Knight = ObjectTypes.FourCC("hkni");
        private static readonly int Skill = ObjectTypes.FourCC("A0gp");

        /// <summary>A unit of a registered class that comes with 800 life and no mana.</summary>
        private sealed class BigKnight : Unit
        {
            protected override void OnCreated()
            {
                MaxLife = 800.0f;
                Life = 800.0f;
            }
        }

        /// <summary>A unit and what it reads before and after a case sets it: spell immunity, collision size, selectable and the rally unit.</summary>
        public static void UnitReads(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;
            Expect.True(!unit.IsSpellImmune, "not immune");
            world.SpellImmune.Add(handle);
            Expect.True(unit.IsSpellImmune, "immune once the game says so");
            Expect.Near(31.0f, unit.LiveCollisionSize, "a footman's collision size");
            world.CollisionSizes[handle] = 48.0f;
            Expect.Near(48.0f, unit.LiveCollisionSize, "the size the game holds");
            Expect.True(unit.IsSelectable, "selectable");
            world.Unselectables.Add(handle);
            Expect.True(!unit.IsSelectable, "not selectable once the game says so");

            var barracks = Unit.Of(world.NewUnit(ObjectTypes.FourCC("hbar")))!;
            Expect.True(barracks.RallyUnit == null, "no rally unit");
            world.RallyUnits[barracks.Handle] = handle;
            Expect.Same(unit, barracks.RallyUnit, "the unit the rally is on");

            unit.Remove();
            Expect.True(!unit.IsSpellImmune && !unit.IsSelectable, "reads false once the unit is gone");
            Expect.Near(0.0f, unit.LiveCollisionSize, "no size once the unit is gone");
            Expect.True(barracks.RallyUnit == null, "the rally unit is gone with it");
        }

        /// <summary>Serial counts the units Moonwell takes in, one after the other, and stays after the unit is gone.</summary>
        public static void Serials(FakeWorld world)
        {
            var first = Unit.Of(world.NewUnit(Footman))!;
            var second = Unit.Of(world.NewUnit(Footman))!;
            Expect.True(first.Serial > 0, "numbered from 1");
            Expect.Equal(first.Serial + 1, second.Serial, "the next unit has the next number");
            var number = first.Serial;
            first.Remove();
            Expect.Equal(number, first.Serial, "the number stays");
            var third = Unit.Of(world.NewUnit(Footman))!;
            Expect.Equal(second.Serial + 1, third.Serial, "a number is not given again");
        }

        /// <summary>The weapon view reads and sets whether a weapon attacks, and reads its target list.</summary>
        public static void WeaponEnabledAndTargets(FakeWorld world)
        {
            var attacker = Unit.Of(world.NewUnit(Footman, 0))!;
            var enemy = Unit.Of(world.NewUnit(Footman, 1))!;
            world.SetWeapon(attacker.Handle, 0, "ground,structure,enemies");
            Expect.True(attacker.Weapon(0).Enabled, "the first weapon is on");
            Expect.True(!attacker.Weapon(1).Enabled, "a unit with one weapon has the second off");
            Expect.True(attacker.Weapon(0).TargetsGround && attacker.Weapon(0).TargetsStructures, "ground and structures");
            Expect.True(!attacker.Weapon(0).TargetsAir, "not air");
            Expect.True(attacker.Weapon(0).Allows(enemy), "the list takes an enemy ground unit");
            Expect.True(attacker.CanAttack(enemy), "the unit can attack it");

            attacker.Weapon(0).Enabled = false;
            Expect.True(!attacker.Weapon(0).Enabled, "turned off");
            Expect.True(!world.AttackEnabledOf(attacker.Handle, 0), "the game's weapon is off");
            Expect.True(attacker.Weapon(0).Allows(enemy), "the list still takes it");
            Expect.True(!attacker.CanAttack(enemy), "but the unit cannot attack with it off");

            attacker.Weapon(1).Enabled = true;
            Expect.True(world.AttackEnabledOf(attacker.Handle, 1), "the second weapon is on");
            Expect.True(!attacker.Weapon(0).Allows(attacker), "not asked about itself");

            attacker.Remove();
            Expect.True(!attacker.Weapon(0).Enabled && !attacker.Weapon(0).TargetsGround, "reads false once the unit is gone");
        }

        /// <summary>RemoveKind takes a classification off, and HasGameBuffs asks the filters of CountGameBuffs.</summary>
        public static void RemoveKindAndGameBuffs(FakeWorld world)
        {
            var handle = world.NewUnit(Footman);
            var unit = Unit.Of(handle)!;
            unit.AddKind(UnitKind.Summoned);
            Expect.True(unit.IsSummoned, "summoned");
            unit.RemoveKind(UnitKind.Summoned);
            Expect.True(!unit.IsSummoned, "no longer summoned");

            Expect.True(!unit.HasGameBuffs(), "no buffs");
            world.GameBuffs.Give(handle, ObjectTypes.FourCC("Bslo"));
            Expect.True(unit.HasGameBuffs(), "a buff");
            Expect.True(unit.HasGameBuffs(GameBuffs.Negative), "a harmful one");
            Expect.True(!unit.HasGameBuffs(GameBuffs.Positive | GameBuffs.Magic), "no positive magic buff");
            world.GameBuffs.Give(handle, ObjectTypes.FourCC("Bblo"), positive: true);
            Expect.True(unit.HasGameBuffs(GameBuffs.Positive | GameBuffs.Magic), "a positive magic buff");
            unit.RemoveGameBuffs(GameBuffs.Positive | GameBuffs.Magic);
            Expect.True(!unit.HasGameBuffs(GameBuffs.Positive | GameBuffs.Magic), "dispelled");
            Expect.True(unit.HasGameBuffs(GameBuffs.Negative), "the harmful one stays");
        }

        /// <summary>IsUnderConstruction starts listening for construction at its first read and follows the start and finish of a building.</summary>
        public static void UnderConstruction(FakeWorld world)
        {
            var building = world.NewUnit(ObjectTypes.FourCC("hhou"));
            var unit = Unit.Of(building)!;
            Expect.True(!world.Listening.Contains(GameEvent.Construction), "nothing listens yet");
            Expect.True(!unit.IsUnderConstruction, "not under construction");
            Expect.True(world.Listening.Contains(GameEvent.Construction), "the read listens for construction");

            world.StartConstruction(building);
            Expect.True(unit.IsUnderConstruction, "being built");
            world.FinishConstruction(building);
            Expect.True(!unit.IsUnderConstruction, "built");

            var second = world.NewUnit(ObjectTypes.FourCC("hhou"));
            world.StartConstruction(second);
            Expect.True(Unit.Of(second)!.IsUnderConstruction, "another one being built");
            world.CancelConstruction(second);
            Expect.True(!Unit.Of(second)!.IsUnderConstruction, "cancelled");
        }

        /// <summary>A map that listens for construction from its start (the build does, for a map that reads IsUnderConstruction) reads true while its first building is built.</summary>
        public static void FirstBuildingUnderConstruction(FakeWorld world)
        {
            Moonwell.Runtime.ListenForConstruction();
            Expect.True(world.Listening.Contains(GameEvent.Construction), "listening from the start");

            var first = world.NewUnit(ObjectTypes.FourCC("hhou"));
            world.StartConstruction(first);
            Expect.True(Unit.Of(first)!.IsUnderConstruction, "the first building is being built");
            world.FinishConstruction(first);
            Expect.True(!Unit.Of(first)!.IsUnderConstruction, "built");
        }

        /// <summary>Notes whether the unit was hidden when a unit of the type was created.</summary>
        private sealed class HiddenAtCreation : GameComponent
        {
            public Unit? Old;
            public bool OldWasHidden;

            public override void OnUnitCreated(Unit createdUnit)
            {
                if (createdUnit.TypeId == Knight)
                {
                    OldWasHidden = Old!.IsHidden;
                }
            }
        }

        /// <summary>Replace makes the new unit at the old one's place for its owner, sets life by the state, moves a mine's gold and removes the old unit.</summary>
        public static void ReplaceUnit(FakeWorld world)
        {
            ObjectTypes.Unit(Knight, () => new BigKnight());
            foreach (var state in new[] { ReplaceState.Relative, ReplaceState.Absolute, ReplaceState.Defaults, ReplaceState.Maximum })
            {
                var old = Unit.Of(world.NewUnit(Footman, 1))!;
                old.MaxLife = 400.0f;
                old.Life = 100.0f;
                old.PlaceAt(120.0f, 240.0f);
                old.FaceNow(90.0f);
                old.Resources = 500;
                var seen = Game.Instance.Add(new HiddenAtCreation { Old = old });
                var made = old.Replace(Knight, Game.Instance, state);
                Expect.True(seen.OldWasHidden, "the old one is hidden before the new one is made, as ReplaceUnitBJ does (the fake world does no pushing, so the place the game would push to is not shown here): " + state);
                Expect.True(made != null, "a unit came: " + state);
                Expect.True(made is BigKnight, "of the class: " + state);
                Expect.True(!old.Exists, "the old one is removed: " + state);
                Expect.Same(Player.Two, made!.Owner, "the same owner: " + state);
                Expect.Near(120.0f, made.X, "the same place: " + state);
                Expect.Near(240.0f, made.Y, "the same place: " + state);
                Expect.Near(90.0f, made.Facing, "the same facing: " + state);
                Expect.Equal(500, made.Resources, "the gold goes across: " + state);
                var life = state == ReplaceState.Relative ? 200.0f : state == ReplaceState.Absolute ? 100.0f : 800.0f;
                Expect.Near(life, made.Life, "the life: " + state);
                Expect.True(old.Replace(Knight, Game.Instance) == null, "a unit that is gone replaces nothing: " + state);
            }
        }

        /// <summary>Preload makes a unit of the type and takes it out in the same instant, and Moonwell takes none in.</summary>
        public static void PreloadUnitType(FakeWorld world)
        {
            var watch = Game.Instance.Add(new CreatedWatch());
            var live = KnownUnits.Live.Count;
            var before = world.RemovedUnits.Count;
            Expect.True(Unit.Preload(Knight), "the game made a unit");
            Expect.Equal(before + 1, world.RemovedUnits.Count, "a unit was made and removed");
            world.Advance(0.1f);
            Expect.Equal(live, KnownUnits.Live.Count, "Moonwell holds none");
            Expect.Equal(0, watch.Seen.Count, "OnUnitCreated did not run for it");

            world.Unmakeable.Add(Knight);
            Expect.True(!Unit.Preload(Knight), "no unit for a type the game cannot make");
            Expect.Equal(before + 1, world.RemovedUnits.Count, "nothing was made");

            var real = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(1, watch.Seen.Count, "units made after it are taken in as before");
            Expect.Same(real, watch.Seen[0], "the unit it was given");
        }

        /// <summary>An ability's button moves for the ability type, and is read back.</summary>
        public static void AbilityButton(FakeWorld world)
        {
            var unit = Unit.Of(world.NewUnit(Footman))!;
            var ability = unit.AddAbility(Skill);
            Expect.Equal(0, ability.ButtonColumn + ability.ButtonRow, "where the game starts it");
            Ability.SetButtonPosition(Skill, 2, 1);
            Expect.Equal(2, ability.ButtonColumn, "the column");
            Expect.Equal(1, ability.ButtonRow, "the row");
            var other = Unit.Of(world.NewUnit(Footman))!.AddAbility(Skill);
            Expect.Equal(2, other.ButtonColumn, "another unit's ability reads the same");
        }

        /// <summary>SetController changes who controls the slot, and SetTeamNumber changes the team number and no alliance.</summary>
        public static void ControllerAndTeamNumber(FakeWorld world)
        {
            world.SetSlot(1, SlotState.Playing, Controller.User);
            Player.Two.SetController(Controller.Computer);
            Expect.True(Player.Two.Controller == Controller.Computer, "the slot reads a computer");
            Expect.True(world.ControllerSets.Contains("1 1"), "the game was asked: " + string.Join(",", world.ControllerSets));

            var alliance = Player.One.AllianceWith(Player.Two);
            Player.One.SetTeamNumber(3);
            Expect.Equal(3, world.TeamOf(Player.One.Handle), "the team number");
            Expect.True(Player.One.AllianceWith(Player.Two) == alliance, "no alliance moved");
        }

        /// <summary>A unit created inside an area is told to OnUnitCreated once, whichever of the area's enter and the world's enter comes first, with the component on a player and the unit owned by it.</summary>
        public static void CreatedInAreaForPlayerComponent(FakeWorld world)
        {
            var watch = Player.Two.Add(new PlayerCreatedWatch());
            var handle = world.NewUnit(Footman, 1);
            var made = Unit.Of(handle)!;
            Expect.Equal(0, watch.Seen.Count, "taken in by another reader before its own entry: not told yet");
            Inbound.Entered(handle);
            Expect.Equal(1, watch.Seen.Count, "told when the world's enter arrives");
            Expect.Same(made, watch.Seen[0], "the unit");
            Inbound.Entered(handle);
            Expect.Equal(1, watch.Seen.Count, "and only once");
        }

        /// <summary>A map component on a player that keeps the units OnUnitCreated is given.</summary>
        private sealed class PlayerCreatedWatch : PlayerComponent
        {
            /// <summary>The units OnUnitCreated was given.</summary>
            public readonly List<Unit> Seen = new List<Unit>();

            /// <summary>Keeps the unit.</summary>
            public override void OnUnitCreated(Unit createdUnit)
            {
                Seen.Add(createdUnit);
            }
        }
    }
}
