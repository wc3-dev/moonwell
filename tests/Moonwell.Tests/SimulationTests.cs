using Moonwell.Hosting;
using Moonwell.Objects;
using Moonwell.Testing;

// The hero bonus a built map's HeroBonus.g.cs gives its assembly: the game's standard 25 life a point of strength and 15 mana a point of intelligence.
[assembly: System.Reflection.AssemblyMetadata("Moonwell.LifePerStrength", "25")]
[assembly: System.Reflection.AssemblyMetadata("Moonwell.ManaPerIntelligence", "15")]

namespace Moonwell.Tests
{
    /// <summary>The fast simulation with Moonwell.Objects, on .NET only: a standard unit plays by its object data, with no SetNumbers.</summary>
    public class SimulationTests
    {
        private static readonly int Footman = ObjectTypes.FourCC("hfoo");

        /// <summary>A map with nothing in it: Start(map) registers the standard classes this assembly names, as a built map's registry would.</summary>
        private sealed class EmptyMap : Map
        {
        }

        /// <summary>A Mountain King of the map's own that keeps the life his strength gives while it takes his strength down to 1.</summary>
        [ObjectId("H0K1")]
        private sealed class SteadyKing : Human.Units.MountainKing
        {
            public SteadyKing()
            {
                var life = MaxLife;
                Strength = 1;
                MaxLife = life;
            }
        }

        /// <summary>A map with a name, and slots with names: a person's, a computer's, and a computer's with none.</summary>
        private sealed class NamedMap : Map
        {
            private static readonly Team Blue = new Team("Blue");

            public NamedMap(string saveFolder = "")
            {
                Name = "My Rpg!";
                SaveFolder = saveFolder;
                Slots.Add(
                    new Slot(0, Blue, Controller.User) { Name = "Hero" },
                    new Slot(1, Blue, Controller.Computer) { Name = "MMAI" },
                    new Slot(2, Blue, Controller.Computer));
            }
        }

        /// <summary>The file a player's write made, by its folder.</summary>
        private static bool Wrote(Simulation sim, string folder)
        {
            PlayerFile.Write(Player.One, "settings.txt", "x");
            return sim.World.Files.ContainsKey(folder + "\\settings.txt");
        }

        /// <summary>Start(map) puts player files where the build would: the map's SaveFolder, else its name, else the project's, in letters, digits, hyphens and underscores.</summary>
        [Fact]
        public void FilesGoInTheMapsSaveFolder()
        {
            Expect.True(Wrote(Simulation.Start(new NamedMap("Kept")), "Kept"), "the SaveFolder");
            Expect.True(Wrote(Simulation.Start(new NamedMap()), "MyRpg"), "the map's name");
            Expect.True(Wrote(Simulation.Start(new EmptyMap()), "MoonwellTests"), "the project's name");
            Expect.True(Wrote(Simulation.Start(), "Map"), "an empty game");
        }

        /// <summary>A computer's slot has its Slot's name, as in the game; a person's keeps their own, and a slot with no name is "Player n".</summary>
        [Fact]
        public void ComputerSlotsTakeTheirNames()
        {
            Simulation.Start(new NamedMap());
            Expect.Equal("MMAI", Player.Get(1).Name, "the named computer");
            Expect.Equal("Player 3", Player.Get(2).Name, "the computer with no name");
            Expect.Equal("Player 1", Player.One.Name, "the person");
        }

        /// <summary>A footman made by its class takes its life and move speed from its object data.</summary>
        [Fact]
        public void FootmanFromObjectData()
        {
            Simulation.Start(new EmptyMap());
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Near(420.0f, footman.Life, "life");
            Expect.Near(420.0f, footman.MaxLife, "max life");
            Expect.Near(270.0f, footman.Get(Stat.MoveSpeed), "move speed");
            Expect.Near(2.0f, footman.Get(Stat.Armor), "armor");
        }

        /// <summary>The steps from an attacker's first swing to its first hit on a paused footman, both made by their classes with no SetNumbers: the damage point and the flight come from the object data.</summary>
        private static int HitDelayFrom(Simulation sim, Unit attacker, float gap)
        {
            var quarry = Unit.Create<Human.Units.Footman>(Player.Two, gap, 0.0f, Game.Instance);
            quarry.IsPaused = true;
            var swings = attacker.Add(new SwingClock());
            var hits = quarry.Add(new HitClock());
            var now = new int[1];
            swings.Now = now;
            hits.Now = now;
            Expect.True(attacker.OrderOn("attack", quarry), "ordered");
            for (var i = 0; i < 200 && hits.Steps.Count == 0; i++)
            {
                sim.Run(0.02f);
                now[0]++;
            }

            Expect.True(swings.Starts.Count > 0 && hits.Steps.Count > 0, "a swing and a hit came");
            return hits.Steps[0] - swings.Starts[0];
        }

        /// <summary>A footman's hit lands its object data's damage point, 0.50 s, after the swing; an archer's arrow its damage point 0.72 and its flight at 900 a second after it, and a rifleman's instant shot its damage point 0.17: the data's numbers are what the run of 12-13 read.</summary>
        [Fact]
        public void ObjectDataGivesTheDamagePointAndTheFlight()
        {
            var sim = Simulation.Start(new EmptyMap());
            Expect.Equal(25, HitDelayFrom(sim, Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance), 60.0f), "the footman's damage point");
            sim = Simulation.Start(new EmptyMap());
            Expect.Equal(9, HitDelayFrom(sim, Unit.Create<Human.Units.Rifleman>(Player.One, 0.0f, 0.0f, Game.Instance), 400.0f), "the rifleman's, with no flight");
            sim = Simulation.Start(new EmptyMap());
            var flight = HitDelayFrom(sim, Unit.Create<NightElf.Units.Archer>(Player.One, 0.0f, 0.0f, Game.Instance), 300.0f);
            Expect.Equal(50, flight, "the archer's damage point 36 steps and a flight of 14 (launch Y 62 in its data)");
        }

        /// <summary>A unit type with no class and no standard object has no data in a simulation: reading whether it is a structure throws, naming the id, as an answer of false would be a guess; a test that says what the unit is, or gives the type numbers, gets an answer.</summary>
        [Fact]
        public void UnknownTypeIsStructureThrowsNamingTheId()
        {
            var sim = Simulation.Start(new EmptyMap());
            var imported = Unit.Create(ObjectTypes.FourCC("h0Z3"), Player.One, 0.0f, 0.0f, Game.Instance);
            var error = Assert.Throws<InvalidOperationException>(() => imported.IsStructure);
            Assert.Contains("h0Z3", error.Message);
            Expect.True(!Unit.Create(ObjectTypes.FourCC("hfoo"), Player.One, 0.0f, 0.0f, Game.Instance).IsStructure, "a standard footman");
            Expect.True(Unit.Create(ObjectTypes.FourCC("hbar"), Player.One, 0.0f, 0.0f, Game.Instance).IsStructure, "a standard barracks");
            sim.World.MakeKind(imported.Handle, UnitKind.Structure);
            Expect.True(imported.IsStructure, "once a test says what the unit is");
            var other = Unit.Create(ObjectTypes.FourCC("h0Z5"), Player.One, 0.0f, 0.0f, Game.Instance);
            sim.World.MakeKind(other.Handle, UnitKind.Worker);
            Expect.True(!other.IsStructure, "or says it is another kind");
            sim.SetNumbers(ObjectTypes.FourCC("h0Z4"), new UnitNumbers { Life = 500.0f });
            var given = Unit.Create(ObjectTypes.FourCC("h0Z4"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(!given.IsStructure, "a type a test gave numbers has no kinds");
            Expect.Near(500.0f, given.Life, "and its life");
        }

        /// <summary>A footman of the map's own with another speed and defense type.</summary>
        [ObjectId("H0K2")]
        private sealed class QuickGuard : Human.Units.Footman
        {
            public QuickGuard()
            {
                Default.Speed = 350;
                Default.DefenseType = DefenseType.Divine;
            }
        }

        /// <summary>A unit takes its defense type from its object data, as it takes its life and move speed: a standard footman's and hero's, and a map's own class's.</summary>
        [Fact]
        public void DefenseTypeFromObjectData()
        {
            var sim = Simulation.Start(new EmptyMap());
            var damage = (Moonwell.Hosting.IDamageWorld)sim.World;
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(TypeCodes.DefenseCode(new Human.Units.Footman().Default.DefenseType), damage.DefenseType(footman.Handle), "the footman's");
            Expect.True(damage.DefenseType(footman.Handle) != 4, "which is not Normal");
            var king = Unit.Create<Human.Units.MountainKing>(Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(5, damage.DefenseType(king.Handle), "a hero's");
            var guard = Unit.Create<QuickGuard>(Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(6, damage.DefenseType(guard.Handle), "the map's own class's, divine");
            Expect.Near(350.0f, guard.Get(Stat.MoveSpeed), "and its move speed");
        }

        /// <summary>
        /// Start(map) reads a hero's life with its strength counted, by the bonus the map's build used, so a class's constructor
        /// reads MaxLife as the build does: 100 and 24 strength at 25 a point make the Mountain King's 700.
        /// </summary>
        [Fact]
        public void HeroLifeCountsStrengthAsTheBuildDoes()
        {
            Simulation.Start(new EmptyMap());
            var steady = Unit.Create<SteadyKing>(Player.One, 0.0f, 0.0f, Game.Instance);
            var standard = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Near(700.0f, steady.MaxLife, "the class that keeps the total");
            Expect.Near(700.0f, steady.Life, "and starts with it");
            Expect.Near(700.0f, standard.MaxLife, "the standard Mountain King");
        }

        /// <summary>A map whose game component calls a raw native: at its start, or 0.1 s after, or never.</summary>
        private sealed class RawNativeMap : Map
        {
            public RawNativeMap(bool atStart, bool later)
            {
                Components.Add(new RawNativeStart { AtStart = atStart, Later = later });
            }
        }

        /// <summary>Calls GetWorldBounds, the game's own, where its map says; Moonwell catches and reports what a reaction throws.</summary>
        private sealed class RawNativeStart : GameComponent
        {
            public bool AtStart;
            public bool Later;

            public override void OnGameStart()
            {
                if (AtStart)
                {
                    Natives.GetWorldBounds();
                }

                After(0.1f, () =>
                {
                    if (Later)
                    {
                        Natives.GetWorldBounds();
                    }
                });
            }
        }

        /// <summary>A map that asks for a class's id in a static field, which the game sets while it makes the map, before any class is registered.</summary>
        private sealed class IdInStaticMap : Map
        {
            private static readonly int King = ObjectTypes.IdOf<SteadyKing>();

            public int KingId => King;
        }

        /// <summary>A map whose game component asks for a class's id when the game starts, after the classes are registered.</summary>
        private sealed class IdAtStartMap : Map
        {
            public static int Seen;

            public IdAtStartMap()
            {
                Components.Add(new IdAtStart());
            }
        }

        /// <summary>Asks for a class's id at the start of the game.</summary>
        private sealed class IdAtStart : GameComponent
        {
            public override void OnGameStart()
            {
                IdAtStartMap.Seen = ObjectTypes.IdOf<SteadyKing>();
            }
        }

        /// <summary>Start&lt;Map&gt;() makes the map as the game does, before the map's classes are registered: a static field set from ObjectTypes.IdOf throws (J294).</summary>
        [Fact]
        public void AStaticFieldReadingAnIdThrowsBeforeTheClassesAreRegistered()
        {
            Simulation.Start<EmptyMap>();
            var error = Record.Exception(() => Simulation.Start<IdInStaticMap>());

            var failed = Assert.IsType<TypeInitializationException>(error);
            var inner = Assert.IsType<MoonwellException>(failed.InnerException);
            Assert.Contains("SteadyKing has no object id", inner.Message);
        }

        /// <summary>The same id asked for in a reaction, once the game has started, is there: the classes are registered before the start.</summary>
        [Fact]
        public void AnIdAskedForAtTheStartIsThere()
        {
            Simulation.Start<IdAtStartMap>();

            Assert.Equal(ObjectTypes.FourCC("H0K1"), IdAtStartMap.Seen);
        }

        /// <summary>The error a simulation throws for a raw native: named, with the reaction it failed in and the way round it.</summary>
        private static void ExpectExplained(Exception error, string where)
        {
            var explained = Assert.IsType<InvalidOperationException>(error);
            Assert.Contains("Natives.GetWorldBounds runs only in the game", explained.Message);
            Assert.Contains("#if MOONWELL_LUA", explained.Message);
            Assert.Contains("#else", explained.Message);
            if (where.Length > 0)
            {
                Assert.Contains("(in " + where + ")", explained.Message);
            }

            Assert.IsType<BadImageFormatException>(explained.InnerException);
        }

        /// <summary>A raw native in a reaction at the start, which Moonwell reports and goes on from, makes Start throw with its name and the way round it.</summary>
        [Fact]
        public void ARawNativeAtTheStartIsNamed()
        {
            ExpectExplained(Record.Exception(() => Simulation.Start(new RawNativeMap(atStart: true, later: false)))!, "RawNativeStart.OnGameStart");
        }

        /// <summary>A raw native in a timer makes Run throw at that step, and one in a RunUntil's check makes RunUntil throw; a native on a path never taken throws nothing.</summary>
        [Fact]
        public void ARawNativeInARunIsNamed()
        {
            var sim = Simulation.Start(new RawNativeMap(atStart: false, later: true));
            sim.Run(0.08f);
            ExpectExplained(Record.Exception(() => sim.Run(0.04f))!, "");
            Expect.Near(0.1f, sim.Time, "at the timer's step");

            sim = Simulation.Start(new RawNativeMap(atStart: false, later: false));
            sim.Run(1.0f);
            ExpectExplained(Record.Exception(() => sim.RunUntil(() => Natives.GetWorldBounds() == null, 1.0f))!, "");
        }

        /// <summary>Start(map, components) registers the map's classes as Start(map) does, with the components given in place of the map's own.</summary>
        [Fact]
        public void GivenComponentsKeepTheMapsClasses()
        {
            Simulation.Start(new EmptyMap(), components: []);
            var steady = Unit.Create<SteadyKing>(Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(steady is SteadyKing, "the map's own class");
            Expect.Near(700.0f, steady.MaxLife, "with the build's hero bonus");
        }

        /// <summary>Start() has no map and so no build's bonus: a hero reads its base field, after a Start(map) too.</summary>
        [Fact]
        public void HeroLifeWithNoMapIsItsBaseField()
        {
            Simulation.Start(new EmptyMap());
            Simulation.Start();
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Near(100.0f, king.MaxLife, "the base field");
        }

        /// <summary>A unit's kinds come from its type's object data: a Peasant is a worker, a Town Hall a structure and a town hall, a Barracks a mechanical structure, a Ghoul undead, a Footman none of them.</summary>
        [Fact]
        public void KindsComeFromTheObjectData()
        {
            Simulation.Start();
            var peasant = Unit.Create(ObjectTypes.FourCC("hpea"), Player.One, 0.0f, 0.0f, Game.Instance);
            var hall = Unit.Create(ObjectTypes.FourCC("htow"), Player.One, 500.0f, 0.0f, Game.Instance);
            var barracks = Unit.Create(ObjectTypes.FourCC("hbar"), Player.One, 0.0f, 500.0f, Game.Instance);
            var ghoul = Unit.Create(ObjectTypes.FourCC("ugho"), Player.Two, 900.0f, 900.0f, Game.Instance);
            var footman = Unit.Create(Footman, Player.One, 100.0f, 100.0f, Game.Instance);
            Expect.True(peasant.IsWorker && !peasant.IsStructure, "the Peasant is a worker");
            Expect.True(hall.IsStructure && hall.IsTownHall && !hall.IsWorker, "the Town Hall");
            Expect.True(barracks.IsStructure && barracks.IsMechanical && !barracks.IsTownHall, "the Barracks");
            Expect.True(ghoul.IsUndead && !ghoul.IsStructure, "the Ghoul");
            Expect.True(!footman.IsStructure && !footman.IsWorker && !footman.IsSummoned && !footman.IsMechanical, "the Footman");
        }

        /// <summary>
        /// CanAttack and CanTarget read the object data's lists in a simulation: a Footman attacks a Grunt and a Farm but not a
        /// Gryphon Rider, a Rifleman the rider too; a Paladin's Holy Light (organic, not self) targets a Footman but not a Steam
        /// Tank nor the Paladin, and the standard class's list is found with no registration.
        /// </summary>
        [Fact]
        public void TargetListsComeFromTheObjectData()
        {
            Simulation.Start();
            var footman = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var rifleman = Unit.Create(ObjectTypes.FourCC("hrif"), Player.One, 100.0f, 0.0f, Game.Instance);
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 200.0f, 0.0f, Game.Instance);
            var grunt = Unit.Create(ObjectTypes.FourCC("ogru"), Player.Two, 900.0f, 0.0f, Game.Instance);
            var farm = Unit.Create(ObjectTypes.FourCC("hhou"), Player.Two, 900.0f, 900.0f, Game.Instance);
            var rider = Unit.Create(ObjectTypes.FourCC("hgry"), Player.Two, 1500.0f, 0.0f, Game.Instance);
            var tank = Unit.Create(ObjectTypes.FourCC("hmtt"), Player.One, 300.0f, 300.0f, Game.Instance);
            Expect.True(footman.CanAttack(grunt) && footman.CanAttack(farm) && !footman.CanAttack(rider), "a Footman: ground and structures, no air");
            Expect.True(rifleman.CanAttack(rider) && rifleman.CanAttack(grunt), "a Rifleman: air too");
            var holyLight = paladin.AbilityOf(ObjectTypes.FourCC("AHhb"));
            Expect.True(holyLight.CanTarget(footman) && !holyLight.CanTarget(tank) && !holyLight.CanTarget(paladin), "Holy Light: organic, not self");
        }

        /// <summary>A unit's reads come from its type's object data: a Rifleman's food, attack cooldown, acquisition range and ranged attack, a Footman's melee one, a Gold Mine's gold; a player's units are those the simulation counts alive.</summary>
        [Fact]
        public void ReadsComeFromTheObjectData()
        {
            var sim = Simulation.Start();
            var rifleman = Unit.Create(ObjectTypes.FourCC("hrif"), Player.One, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create(Footman, Player.One, 100.0f, 100.0f, Game.Instance);
            var tower = Unit.Create(ObjectTypes.FourCC("hgtw"), Player.One, 600.0f, 0.0f, Game.Instance);
            var mine = Unit.Create(ObjectTypes.FourCC("ngol"), Player.NeutralPassive, 1500.0f, 1500.0f, Game.Instance);
            var gryphon = Unit.Create(ObjectTypes.FourCC("hgyr"), Player.One, 200.0f, 200.0f, Game.Instance);
            var mortar = Unit.Create(ObjectTypes.FourCC("hmtm"), Player.One, 300.0f, 300.0f, Game.Instance);
            var farm = Unit.Create(ObjectTypes.FourCC("hhou"), Player.One, 400.0f, 400.0f, Game.Instance);
            Expect.Equal(3, rifleman.FoodUsed, "the Rifleman's food");
            Expect.Near(1.4f, rifleman.LiveAttackCooldown, "its attack cooldown");
            Expect.Near(600.0f, rifleman.AcquireRange, "its acquisition range");
            Expect.True(rifleman.IsRanged, "an instant weapon is a ranged one");
            Expect.True(!footman.IsRanged && footman.FoodUsed == 2, "the Footman is melee and uses 2 food");
            Expect.True(tower.IsRanged && tower.FoodUsed == 0, "a Guard Tower's missile is ranged, and it uses no food");
            Expect.True(footman.IsMelee && footman.AttacksGround && !footman.AttacksAir, "a Footman is melee and attacks ground only");
            Expect.True(!rifleman.IsMelee && rifleman.AttacksGround && rifleman.AttacksAir, "a Rifleman's instant attack reaches air and ground");
            Expect.True(!gryphon.IsMelee && gryphon.AttacksAir && !gryphon.AttacksGround, "a Flying Machine's enabled attack reaches air only");
            Expect.True(mortar.IsRanged && !mortar.IsMelee && mortar.AttacksGround && !mortar.AttacksAir, "a Mortar Team's artillery is ranged, and it attacks ground");
            Expect.True(!farm.IsMelee && !farm.IsRanged && !farm.AttacksGround && !farm.AttacksAir, "a Farm has no enabled attack, so it is neither melee nor ranged");
            var gargoyle = Unit.Create(ObjectTypes.FourCC("ugar"), Player.One, 500.0f, 500.0f, Game.Instance);
            Expect.True(gargoyle.IsMelee && gargoyle.IsRanged && gargoyle.AttacksGround && gargoyle.AttacksAir, "a Gargoyle's two attacks read together");
            var siege = Unit.Create(ObjectTypes.FourCC("hmtt"), Player.One, 700.0f, 700.0f, Game.Instance);
            Expect.True(siege.IsRanged && !siege.IsMelee && !siege.AttacksGround && !siege.AttacksAir, "a Siege Engine attacks structures, not ground");
            Expect.Equal(12500, mine.Resources, "the Gold Mine starts with its ability's Max Gold");
            mine.Resources = 300;
            Expect.Equal(300, mine.Resources, "and is set");
            Expect.Equal(0, rifleman.Resources, "a unit with no Gold Mine ability holds none");
            Expect.Equal(sim.Alive(Player.One), Player.One.Units.Count, "a player's units are those the simulation counts");
            Expect.True(Player.One.Units.Contains(tower) && !Player.One.Units.Contains(mine), "its own only");
        }

        /// <summary>Unit.InRange finds the units whose origin is in range, in the order made, not counting size, dead ones too; leaves out hidden, loaded and Locust units and a negative radius; keeps what a filter accepts; clears the list it fills; and takes in a unit it has not met.</summary>
        [Fact]
        public void UnitInRangeIsTheGamesQuery()
        {
            var sim = Simulation.Start();
            var near = Unit.Create(Footman, Player.One, 100.0f, 0.0f, Game.Instance);
            var edge = Unit.Create(Footman, Player.Two, 300.0f, 0.0f, Game.Instance);
            var far = Unit.Create(Footman, Player.One, 301.0f, 0.0f, Game.Instance);
            var hidden = Unit.Create(Footman, Player.One, 10.0f, 0.0f, Game.Instance);
            var locust = Unit.Create(Footman, Player.One, 20.0f, 0.0f, Game.Instance);
            var dead = Unit.Create(Footman, Player.One, 30.0f, 0.0f, Game.Instance);
            sim.World.SetUnitShown(hidden.Handle, false);
            sim.World.AddAbility(locust.Handle, ObjectTypes.FourCC("Aloc"));
            dead.Kill();

            var found = Unit.InRange(0.0f, 0.0f, 300.0f);
            Expect.Equal(3, found.Count, "near, the one on the edge and the corpse");
            Expect.True(found[0] == near && found[1] == edge && found[2] == dead, "in the order made, the edge included");
            Expect.True(!found.Contains(far) && !found.Contains(hidden) && !found.Contains(locust), "not the far, hidden or Locust unit");
            Expect.Equal(0, Unit.InRange(0.0f, 0.0f, -1.0f).Count, "a negative radius finds nothing");

            var kept = new List<Unit> { far };
            var count = Unit.InRange(0.0f, 0.0f, 300.0f, kept, unit => unit.IsAlive && unit.Owner == Player.One);
            Expect.Equal(1, count, "the filter keeps the living of player one");
            Expect.True(kept.Count == 1 && kept[0] == near, "the list was cleared first");

            Expect.Equal(1, Unit.InRange(0.0f, 0.0f, 300.0f, unit => unit == edge).Count, "a filter alone");

            var raw = sim.World.NewUnit(Footman, 0);
            sim.World.MoveUnit(raw, -50.0f, 0.0f);
            var taken = Unit.InRange(-50.0f, 0.0f, 1.0f);
            Expect.True(taken.Count == 1 && taken[0] == Unit.Of(raw), "a unit the runtime had not met is taken in");
        }

        /// <summary>Two footmen of enemy players, made by their id near each other, acquire each other and fight until one dies.</summary>
        [Fact]
        public void FootmenFightToADeath()
        {
            var sim = Simulation.Start();
            var first = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var second = Unit.Create(Footman, Player.Two, 200.0f, 0.0f, Game.Instance);
            Expect.True(sim.RunUntil(() => !first.IsAlive || !second.IsAlive, 60.0f), "one dies within 60 s");
            Expect.True(first.IsAlive != second.IsAlive, "and only one");
            var winner = first.IsAlive ? first : second;
            Expect.True(winner.Life < 420.0f, "the winner was hit too: " + winner.Life);
            Expect.Equal(1, sim.Alive(Player.One) + sim.Alive(Player.Two), "one footman left");
        }

        /// <summary>An empty game knows every standard class by its game id (J99, J135): a hero takes Storm Bolt by its class.</summary>
        [Fact]
        public void AnEmptyGameKnowsTheStandardClasses()
        {
            Simulation.Start();
            Expect.Equal(ObjectTypes.FourCC("AHtb"), ObjectTypes.IdOf<Human.Abilities.StormBolt>(), "Storm Bolt's id");
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            king.AddAbility<Human.Abilities.StormBolt>();
            Expect.True(king.HasAbility(ObjectTypes.FourCC("AHtb")), "the king has it");
        }

        /// <summary>The map's Storm Bolt in place of the standard one, which a map's start uses and an empty game does not.</summary>
        [Replaces]
        private sealed class MapBolt : Human.Abilities.StormBolt
        {
        }

        /// <summary>With the map's start, its [Replaces] class is made for the standard class's id, the standard classes registered after it.</summary>
        [Fact]
        public void TheMapsReplacingClassWins()
        {
            Simulation.Start(new EmptyMap());
            var king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(king.AddAbility<Human.Abilities.StormBolt>() is MapBolt, "the map's class");
            Simulation.Start();
            king = Unit.Create(ObjectTypes.FourCC("Hmkg"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(!(king.AddAbility<Human.Abilities.StormBolt>() is MapBolt), "the standard class in an empty game");
        }

        /// <summary>A unit starts with its type's abilities and mana from its object data (J133); a hero's hero abilities stay unlearned.</summary>
        [Fact]
        public void APriestStartsWithItsAbilitiesAndMana()
        {
            Simulation.Start();
            var priest = Unit.Create(ObjectTypes.FourCC("hmpr"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(priest.HasAbility(ObjectTypes.FourCC("Ahea")), "Heal");
            Expect.True(priest.HasAbility(ObjectTypes.FourCC("Ainf")), "Inner Fire");
            Expect.Near(75.0f, priest.Mana, "mana");
            Expect.Near(200.0f, priest.MaxMana, "max mana");
            var paladin = Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.True(!paladin.HasAbility(ObjectTypes.FourCC("AHhb")), "Holy Light unlearned");
        }

        /// <summary>The stages play on units made from object data: a rule that halves each hit its footmen take after armor makes a fight of two footmen last at least 1.6 times as long as the same fight with no rule.</summary>
        [Fact]
        public void AHalvingRuleLengthensAFootmenFight()
        {
            var sim = Simulation.Start();
            var plainFirst = Unit.Create(Footman, Player.One, 0.0f, 0.0f, Game.Instance);
            var plainSecond = Unit.Create(Footman, Player.Two, 200.0f, 0.0f, Game.Instance);
            var halvedFirst = Unit.Create(Footman, Player.One, 0.0f, 5000.0f, Game.Instance);
            var halvedSecond = Unit.Create(Footman, Player.Two, 200.0f, 5000.0f, Game.Instance);
            halvedFirst.Add(new FightRules { Keep = 0.5f });
            halvedSecond.Add(new FightRules { Keep = 0.5f });
            Expect.True(sim.RunUntil(() => !plainFirst.IsAlive || !plainSecond.IsAlive, 200.0f), "a plain footman dies");
            var plain = sim.Time;
            Expect.True(sim.RunUntil(() => !halvedFirst.IsAlive || !halvedSecond.IsAlive, 200.0f), "a halved footman dies");
            Expect.True(sim.Time > 1.6f * plain, "the halved fight lasts " + sim.Time + " s against " + plain + " s");
        }

        /// <summary>A unit's attack range is a number of its own that a later change sets: a unit of range 100 made to reach 300 stops its chase 300 from its target.</summary>
        [Fact]
        public void AnAttackRangeSetLaterIsWhereTheUnitStops()
        {
            var sim = Simulation.Start();
            var type = ObjectTypes.FourCC("s0rg");
            sim.SetNumbers(type, new UnitNumbers { Life = 100.0f, MoveSpeed = 300.0f, AttackRange = 100.0f, AttackCooldown = 1.0f, Damage = 10 });
            var attacker = Unit.Create(type, Player.One, 0.0f, 0.0f, Game.Instance);
            var target = Unit.Create(type, Player.Two, 400.0f, 0.0f, Game.Instance);
            sim.World.CollisionSizes[attacker.Handle] = 0.0f;
            sim.World.CollisionSizes[target.Handle] = 0.0f;
            sim.World.SetAttackRange(attacker.Handle, 300.0f);
            attacker.OrderOn("attack", target);
            sim.Run(2.0f);
            Expect.Near(100.0f, attacker.X, "it stopped 300 from the target");
            Expect.True(target.Life < 100.0f, "and swung from there");
        }

        /// <summary>A slot seated after the first command or chat reaction is heard: chat is listened for in every slot, not only those seated when the first was made.</summary>
        [Fact]
        public void ASlotSeatedAfterTheFirstCommandIsHeard()
        {
            var sim = Simulation.Start();
            var lines = new System.Collections.Generic.List<string>();
            Game.Instance.Command("go", (player, rest) => lines.Add("command " + player.Slot + " " + rest));
            Game.Instance.Chat((player, text) => lines.Add("chat " + player.Slot + " " + text));
            sim.World.SetSlot(0, SlotState.Playing, Controller.User);
            sim.World.SetSlot(5, SlotState.Playing, Controller.User);
            sim.World.Chat(Player.Get(5), "-go now");
            sim.World.Chat(Player.One, "hello");
            Expect.Equal(3, lines.Count, "both slots heard: " + string.Join("; ", lines));
            Expect.Equal("command 5 now", lines[0], "the command from the slot seated later");
            Expect.Equal("chat 5 -go now", lines[1], "the chat reaction from it");
            Expect.Equal("chat 0 hello", lines[2], "the slot seated first");
        }

        /// <summary>World.Chat still refuses a slot no person plays, whether it is listened for or not.</summary>
        [Fact]
        public void AChatFromASlotNoPersonPlaysIsRefused()
        {
            var sim = Simulation.Start();
            Game.Instance.Chat((player, text) => { });
            sim.World.SetSlot(2, SlotState.Playing, Controller.Computer);
            Assert.Throws<ExpectationFailed>(() => sim.World.Chat(Player.Get(2), "hi"));
            Assert.Throws<ExpectationFailed>(() => sim.World.Chat(Player.Get(7), "hi"));
        }

        /// <summary>A map whose code reads IsUnderConstruction, which the build answers with a listen for constructions from the start.</summary>
        private sealed class ConstructionMap : Map
        {
            public bool Building(Unit unit)
            {
                return unit.IsUnderConstruction;
            }
        }

        /// <summary>A simulated map that reads IsUnderConstruction listens for constructions from its start, as its build has it do, so its first building reads true while it is built.</summary>
        [Fact]
        public void AMapThatReadsConstructionListensForItFromItsStart()
        {
            var sim = Simulation.Start(new ConstructionMap());
            Expect.True(sim.World.Listening.Contains(GameEvent.Construction), "listening before any read");

            var first = sim.World.NewUnit(ObjectTypes.FourCC("hhou"));
            sim.World.StartConstruction(first);
            Expect.True(new ConstructionMap().Building(Unit.Of(first)!), "the first building is being built");
            sim.World.FinishConstruction(first);
            Expect.True(!new ConstructionMap().Building(Unit.Of(first)!), "built");
        }

        /// <summary>A Moonwell.Physics call with no simulation behind it has no world: it throws an InvalidOperationException naming the package, not a BadImageFormatException from a native.</summary>
        [Fact]
        public void PhysicsCallWithNoSimulationNamesThePackage()
        {
            Simulation.Start(new EmptyMap());
            Physics.native = null;
            var caster = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var error = Assert.Throws<InvalidOperationException>(() => caster.Fire(new Dart(), 800.0f, 0.0f, Game.Instance));
            Assert.Contains("Moonwell.Physics", error.Message);
            Assert.Contains("Simulation", error.Message);
        }

        /// <summary>A unit of a type whose object data carries Spell Immunity (a Dryad) starts spell immune, so a magic hit of 150 does nothing to it and does to a footman; the ability added to a footman makes it immune and taken away makes it not, and a hand-added SpellImmune entry still holds. Without it the Dryad read not immune and lost 150.</summary>
        [Fact]
        public void ATypeWithSpellImmunityStartsImmune()
        {
            var sim = Simulation.Start(new EmptyMap());
            var dryad = Unit.Create<NightElf.Units.Dryad>(Player.One, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.Two, 100.0f, 0.0f, Game.Instance);
            Expect.True(dryad.IsSpellImmune, "the dryad is immune from the start");
            Expect.True(!footman.IsSpellImmune, "the footman is not");
            var life = dryad.Life;
            footman.Damage(dryad, 150.0f);
            Expect.Near(life, dryad.Life, "the magic hit did nothing to the dryad");
            dryad.Damage(footman, 150.0f);
            Expect.True(footman.Life < 420.0f, "and hurt the footman");

            var spellImmunity = ObjectTypes.FourCC("Amim");
            footman.AddAbility(spellImmunity);
            Expect.True(footman.IsSpellImmune, "the ability added makes the footman immune");
            footman.RemoveAbility(spellImmunity);
            Expect.True(!footman.IsSpellImmune, "and taken away it does not");
            dryad.RemoveAbility(spellImmunity);
            Expect.True(!dryad.IsSpellImmune, "a dryad that lost it is not immune either");
            sim.World.SpellImmune.Add(footman.Handle);
            Expect.True(footman.IsSpellImmune, "a hand-added entry still makes a unit immune");
        }

        /// <summary>A unit of a flying type (a Gryphon Rider) starts flying at its data's fly height of 240, so it is not on the ground; a footman is, and MakeFlying still makes one fly. Without it the Gryphon Rider read IsFlying false and IsGround true.</summary>
        [Fact]
        public void AFlyingTypeStartsFlying()
        {
            var sim = Simulation.Start(new EmptyMap());
            var gryphon = Unit.Create<Human.Units.GryphonRider>(Player.One, 0.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 100.0f, 0.0f, Game.Instance);
            Expect.True(gryphon.IsFlying, "the gryphon flies");
            Expect.True(!gryphon.IsGround, "and is not on the ground");
            Expect.Near(240.0f, gryphon.FlyHeight, "at its data's fly height");
            Expect.True(!footman.IsFlying && footman.IsGround, "a footman walks");
            sim.World.MakeFlying(footman.Handle, 100.0f);
            Expect.True(footman.IsFlying && !footman.IsGround, "MakeFlying still makes one fly");
        }

        /// <summary>A hero's skill points stop at the levels its spells have in all, and a strip unlearns, as the game's readings of 12-14 say: a Paladin (10 levels in four spells) reads 10 at every level from 10 to 15; five spent (Holy Light 3, Divine Shield 2) at level 5 and stripped by 2 leaves level 3, Holy Light 1, Divine Shield 2, no points; stripped by 4 leaves Holy Light 0, Divine Shield 1. Without it every level gave a point and a strip left the spells as they were.</summary>
        [Fact]
        public void HeroSkillPointsStopAtWhatTheSpellsHold()
        {
            var sim = Simulation.Start(new EmptyMap());
            var holyLight = ObjectTypes.FourCC("AHhb");
            var divineShield = ObjectTypes.FourCC("AHds");
            var paladin = (Hero)Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            Expect.Equal(1, paladin.SkillPoints, "a new Paladin has one point");
            foreach (var level in new[] { 10, 11, 12, 15 })
            {
                paladin.SetLevel(level);
                Expect.Equal(10, paladin.SkillPoints, "level " + level + " reads the 10 its spells hold");
            }

            for (var spend = 0; spend < 2; spend++)
            {
                var hero = (Hero)Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
                hero.SetLevel(5);
                for (var i = 0; i < 3; i++)
                {
                    Expect.True(sim.World.LearnSkill(hero.Handle, holyLight), "Holy Light learned");
                }

                for (var i = 0; i < 2; i++)
                {
                    Expect.True(sim.World.LearnSkill(hero.Handle, divineShield), "Divine Shield learned");
                }

                Expect.Equal(0, hero.SkillPoints, "all five spent");
                hero.SetLevel(spend == 0 ? 3 : 1);
                Expect.Equal(spend == 0 ? 3 : 1, hero.Level, "the level after the strip");
                Expect.Equal(spend == 0 ? 1 : 0, sim.World.AbilityLevel(hero.Handle, holyLight), "Holy Light after the strip");
                Expect.Equal(spend == 0 ? 2 : 1, sim.World.AbilityLevel(hero.Handle, divineShield), "Divine Shield after the strip");
                Expect.Equal(0, hero.SkillPoints, "no points left");
            }

            var third = (Hero)Unit.Create(ObjectTypes.FourCC("Hpal"), Player.One, 0.0f, 0.0f, Game.Instance);
            third.SetLevel(5);
            third.SetLevel(3);
            Expect.Equal(3, third.SkillPoints, "none spent: the new level's points");
        }

        /// <summary>An amphibious type (a Dragon Turtle, an Ancient Hydra) reads neither ground nor flying, as the game's IsUnitType does (seen 12-14), yet a Footman's ground-only attack and Entangling Roots (ground only) still reach it; a Footman reads ground as before. Without it the turtle read IsGround true.</summary>
        [Fact]
        public void AnAmphibiousTypeReadsNeitherGroundNorFlying()
        {
            Simulation.Start(new EmptyMap());
            var turtle = Unit.Create(ObjectTypes.FourCC("nhyc"), Player.Two, 100.0f, 0.0f, Game.Instance);
            var hydra = Unit.Create(ObjectTypes.FourCC("nahy"), Player.Two, 200.0f, 0.0f, Game.Instance);
            var footman = Unit.Create<Human.Units.Footman>(Player.One, 0.0f, 0.0f, Game.Instance);
            var keeper = Unit.Create(ObjectTypes.FourCC("Ekee"), Player.One, 300.0f, 0.0f, Game.Instance);
            Expect.True(!turtle.IsGround && !turtle.IsFlying, "the turtle is neither");
            Expect.True(!hydra.IsGround && !hydra.IsFlying, "nor the hydra");
            Expect.True(footman.IsGround && !footman.IsFlying, "a footman is ground");
            Expect.True(footman.CanAttack(turtle) && footman.CanAttack(hydra), "a ground-only attack still reaches both");
            var roots = keeper.AbilityOf(ObjectTypes.FourCC("AEer"));
            Expect.True(roots.CanTarget(turtle) && roots.CanTarget(hydra), "so does Entangling Roots, ground only");
        }
    }
}
