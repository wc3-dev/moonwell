using Moonwell.Hosting;

namespace Moonwell.Testing
{
    /// <summary>Cases that check a building's own upgrade (a Town Hall to a Keep): the reactions on the building, its components and the map's components, and what the unit is afterwards.</summary>
    public static class UpgradeCases
    {
        private static readonly int HallId = ObjectTypes.FourCC("h020");
        private static readonly int KeepId = ObjectTypes.FourCC("h021");

        /// <summary>A building class that logs its upgrade reactions with its type id.</summary>
        private sealed class Hall : Unit
        {
            public override void OnUpgradeStarted()
            {
                TestLog.Lines.Add("started " + Names.IdText(TypeId));
            }

            public override void OnUpgradeCancelled()
            {
                TestLog.Lines.Add("cancelled " + Names.IdText(TypeId));
            }

            public override void OnUpgradeFinished(int previousTypeId)
            {
                TestLog.Lines.Add("finished " + Names.IdText(TypeId) + " from " + Names.IdText(previousTypeId));
            }
        }

        /// <summary>A unit component that logs the upgrade reactions.</summary>
        private sealed class Scaffold : UnitComponent
        {
            public override void OnUpgradeStarted()
            {
                TestLog.Lines.Add("component started");
            }

            public override void OnUpgradeCancelled()
            {
                TestLog.Lines.Add("component cancelled");
            }

            public override void OnUpgradeFinished(int previousTypeId)
            {
                TestLog.Lines.Add("component finished " + Names.IdText(previousTypeId));
            }
        }

        /// <summary>A game component that logs the upgrade reactions.</summary>
        private sealed class Watch : GameComponent
        {
            public override void OnUpgradeStarted(Unit building)
            {
                TestLog.Lines.Add("game started " + Names.IdText(building.TypeId));
            }

            public override void OnUpgradeCancelled(Unit building)
            {
                TestLog.Lines.Add("game cancelled");
            }

            public override void OnUpgradeFinished(Unit building, int previousTypeId)
            {
                TestLog.Lines.Add("game finished " + Names.IdText(building.TypeId) + " from " + Names.IdText(previousTypeId));
            }
        }

        /// <summary>A player component that logs its slot at an upgrade's finish.</summary>
        private sealed class PlayerWatch : PlayerComponent
        {
            public override void OnUpgradeFinished(Unit building, int previousTypeId)
            {
                TestLog.Lines.Add("player " + Player.Slot);
            }
        }

        /// <summary>A game component whose finish throws.</summary>
        private sealed class Throwing : GameComponent
        {
            public override void OnUpgradeFinished(Unit building, int previousTypeId)
            {
                throw new MoonwellException("thrown");
            }
        }

        /// <summary>An upgrade's start, cancel and finish run on the building's class, then its components, then the game's components, then its owner's, not another player's; the type id is the old one until the finish, and the finish is given the old type. A building class that overrides one listens for upgrades.</summary>
        public static void ReactionOrder(FakeWorld world)
        {
            ObjectTypes.Unit(HallId, () => new Hall());
            Expect.True(world.Listening.Contains(GameEvent.Upgrade), "the building class listens for upgrades");
            Expect.True(!world.Listening.Contains(GameEvent.Construction), "not for construction");
            Game.Instance.Add(new Watch());
            Player.Get(0).Add(new PlayerWatch());
            Player.Get(1).Add(new PlayerWatch());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            hall.Add(new Scaffold());
            TestLog.Lines.Clear();
            world.StartUpgrade(hall.Handle);
            world.CancelUpgrade(hall.Handle);
            world.StartUpgrade(hall.Handle);
            world.FinishUpgrade(hall.Handle, KeepId);
            Expect.Equal("started h020,component started,game started h020,cancelled h020,component cancelled,game cancelled,started h020,component started,game started h020,finished h021 from h020,component finished h020,game finished h021 from h020,player 0", string.Join(",", TestLog.Lines), "the reactions");
        }

        /// <summary>The unit is the same object after the upgrade, of the class it came in as with the new type id, and the finish runs on that object whether or not the map has a class for the new type; a second upgrade is given the type it came from.</summary>
        public static void SameObjectThroughUpgrade(FakeWorld world)
        {
            ObjectTypes.Unit(HallId, () => new Hall());
            ObjectTypes.Unit(KeepId, () => new Dummy());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            var castle = ObjectTypes.FourCC("h022");
            world.StartUpgrade(hall.Handle);
            TestLog.Lines.Clear();
            world.FinishUpgrade(hall.Handle, KeepId);
            Expect.Same(hall, Unit.Of(hall.Handle)!, "the same object");
            Expect.True(hall is Hall, "of the class it came in as, not the new type's");
            Expect.Equal(KeepId, hall.TypeId, "the new type");
            Expect.Equal(HallId, hall.Default.TypeId, "the default object stays the first type's");
            Expect.Equal("finished h021 from h020", string.Join(",", TestLog.Lines), "the finish ran on it");
            TestLog.Lines.Clear();
            world.StartUpgrade(hall.Handle);
            world.FinishUpgrade(hall.Handle, castle);
            Expect.Equal("started h021,finished h022 from h021", string.Join(",", TestLog.Lines), "the second upgrade comes from the Keep");
        }

        /// <summary>A building Moonwell does not hold is taken in at its upgrade, without the map's OnUnitCreated; a finish not seen starting gives the last type Moonwell read, which is the new one when it read nothing before.</summary>
        public static void PlainBuildingTakenIn(FakeWorld world)
        {
            Game.Instance.Add(new Watch());
            Expect.True(world.Listening.Contains(GameEvent.Upgrade), "a map component listens for upgrades");
            var plain = world.NewUnit(ObjectTypes.FourCC("htow"), slot: 2);
            TestLog.Lines.Clear();
            world.StartUpgrade(plain);
            Expect.Equal("game started htow", string.Join(",", TestLog.Lines), "taken in, then the reaction");
            var held = Unit.Of(plain);
            Expect.True(held != null, "held now");
            TestLog.Lines.Clear();
            world.FinishUpgrade(plain, ObjectTypes.FourCC("hkee"));
            Expect.Same(held, Unit.Of(plain), "the same object");
            Expect.Equal("game finished hkee from htow", string.Join(",", TestLog.Lines), "the finish");
            Upgrading.FromGame(null, Upgrading.Finished);
            Expect.Equal(1, TestLog.Lines.Count, "no building, no reaction");
        }

        /// <summary>A cancel keeps the type id and clears the type kept from the start.</summary>
        public static void CancelKeepsType(FakeWorld world)
        {
            ObjectTypes.Unit(HallId, () => new Hall());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            world.StartUpgrade(hall.Handle);
            world.CancelUpgrade(hall.Handle);
            Expect.Equal(HallId, hall.TypeId, "the old type");
            Expect.Equal(0, hall.upgradedFrom, "nothing kept");
        }

        /// <summary>A hall class that logs its death and a cancel, for the death mid-upgrade.</summary>
        private sealed class DyingHall : Unit
        {
            public override void OnDeath(Unit? killerUnit)
            {
                TestLog.Lines.Add("hall died " + Names.IdText(TypeId) + " default " + Names.IdText(Default.TypeId));
            }

            public override void OnUpgradeCancelled()
            {
                TestLog.Lines.Add("hall cancelled");
            }
        }

        /// <summary>A keep class that logs its death.</summary>
        private sealed class DyingKeep : Unit
        {
            public override void OnDeath(Unit? killerUnit)
            {
                TestLog.Lines.Add("keep died");
            }
        }

        /// <summary>A game component that logs a death's object.</summary>
        private sealed class DeathWatch : GameComponent
        {
            public override void OnUnitDied(Unit dyingUnit, Unit? killerUnit)
            {
                TestLog.Lines.Add("game died " + (dyingUnit is DyingHall ? "hall object" : "other object"));
            }
        }

        /// <summary>
        /// A building killed mid-upgrade dies as the upgrade's type, with no cancel (seen 12-04, game facts "0.27.0's new calls"):
        /// its death runs OnDeath on the class it came in as, not the new type's class, with TypeId the new type and Default the
        /// first type's, and the map's OnUnitDied gets the same object.
        /// </summary>
        public static void DeathMidUpgrade(FakeWorld world)
        {
            ObjectTypes.Unit(HallId, () => new DyingHall());
            ObjectTypes.Unit(KeepId, () => new DyingKeep());
            Game.Instance.Add(new DeathWatch());
            var hall = Unit.Of(world.NewUnit(HallId, slot: 0))!;
            world.StartUpgrade(hall.Handle);
            TestLog.Lines.Clear();
            // The game's type reads the new one in the death event, and no cancel or finish event comes.
            world.MorphUnit(hall.Handle, KeepId);
            world.KillBy(hall.Handle, null);
            Expect.Equal("hall died h021 default h020,game died hall object", string.Join(",", TestLog.Lines), "the hall's OnDeath, as the Keep's type");
            Expect.Same(hall, Unit.Of(hall.Handle)!, "the same object after the death");
        }

        /// <summary>A reaction that throws is reported with its name, and the next still runs.</summary>
        public static void ThrowingReactionIsReported(FakeWorld world)
        {
            Game.Instance.Add(new Throwing());
            Game.Instance.Add(new Watch());
            var hall = world.NewUnit(ObjectTypes.FourCC("htow"), slot: 0);
            world.StartUpgrade(hall);
            world.FinishUpgrade(hall, ObjectTypes.FourCC("hkee"));
            Expect.True(TestLog.Lines.Contains("game finished hkee from htow"), "the next component ran");
            var reported = false;
            for (var i = 0; i < world.Logged.Count; i++)
            {
                reported |= world.Logged[i].Contains("OnUpgradeFinished");
            }

            Expect.True(reported, "the error is logged with the reaction's name");
        }
    }
}
