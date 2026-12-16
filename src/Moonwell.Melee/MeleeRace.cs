namespace Moonwell
{
    /// <summary>
    /// One race's melee start as data (since 0.63.0): the hall it starts with, its workers and the others beside them, its
    /// heroes, the computer script that plays it and what it does to a gold mine. <see cref="Human"/>, <see cref="Orc"/>,
    /// <see cref="Undead"/> and <see cref="NightElf"/> are the game's four, made as the game's own melee start makes them; a
    /// map with a race of its own makes <c>new MeleeRace { ... }</c> and has its <see cref="MeleeStart.RaceOf"/> give it. The
    /// object is read when the game starts and holds no state of the game, so the same one may serve every player.
    /// </summary>
    public class MeleeRace
    {
        /// <summary>The unit type of the hall the player starts with, which stands at the start place (see <see cref="HallDistance"/>).</summary>
        [LocalSafe]
        public int Hall { get; set; }

        /// <summary>The unit type of the workers.</summary>
        [LocalSafe]
        public int Worker { get; set; }

        /// <summary>How many workers the player starts with; 5 unless set.</summary>
        [LocalSafe]
        public int Workers { get; set; } = 5;

        /// <summary>
        /// The unit types of others that start beside the workers, one of each, as the Undead start with a Ghoul; none unless
        /// set. The start of a computer's AI lets each of them go from the guard post the game gives a new unit.
        /// </summary>
        [LocalSafe]
        public int[] Others { get; set; } = new int[0];

        /// <summary>The unit types of the heroes the race trains, each limited to one by <see cref="MeleeStart.HeroTypeLimit"/>; none unless set.</summary>
        [LocalSafe]
        public int[] Heroes { get; set; } = new int[0];

        /// <summary>The name of the computer script that plays the race, such as "human.ai"; null has a computer of this race do nothing.</summary>
        [LocalSafe]
        public string? Ai { get; set; }

        /// <summary>The line a player is shown when it has buildings but no hall, before it is revealed to its enemies; null gives the game's own for the four stock races and a plain English one for any other.</summary>
        [LocalSafe]
        public string? CrippledWarning { get; set; }

        /// <summary>The title of the timer window a crippled player sees; null gives the game's own for the four stock races and a plain English one for any other.</summary>
        [LocalSafe]
        public string? CrippledTitle { get; set; }

        /// <summary>
        /// How far from the nearest gold mine, toward the start place, the hall stands when it is not at the start place, as
        /// the Night Elves' Tree of Life stands by its mine; 0, the start place itself, unless set. With no mine the hall
        /// stands at the start place whatever this is.
        /// </summary>
        [LocalSafe]
        public float HallDistance { get; set; }

        /// <summary>How far the hall may stand from the mine in each direction when <see cref="HallDistance"/> is set; the hall is moved into the square of that half-side around the mine. 0 allows any.</summary>
        [LocalSafe]
        public float HallReach { get; set; }

        /// <summary>How far the workers may stand from the mine in each direction, as <see cref="HallReach"/> says of the hall; 0 allows any.</summary>
        [LocalSafe]
        public float WorkerReach { get; set; }

        /// <summary>
        /// Where the workers stand by a mine, as pairs of x and y in units of 64, from the point 320 from the mine toward the
        /// hall: the first pair is the first worker. Null gives five places for five workers. A map with another count sets
        /// it; one that sets <see cref="Workers"/> and no places has the first of the five, and further workers one after the
        /// other in a row below them.
        /// </summary>
        [LocalSafe]
        public float[]? MineSpots { get; set; }

        /// <summary>The ability types the hall gets, permanently, when it starts, as the Humans' Town Hall gets the Call to Arms; none unless set.</summary>
        [LocalSafe]
        public int[] HallAbilities { get; set; } = new int[0];

        /// <summary>The text key the game's localised cripple lines of a stock race are found by, such as "HUMAN"; null for a race of the map's own.</summary>
        internal string? TextKey { get; set; }

        /// <summary>The first <paramref name="count"/> places of a row of workers beside a mine, as <see cref="MineSpots"/> gives them.</summary>
        internal float[] SpotsFor(int count)
        {
            var spots = MineSpots;
            if (spots != null && spots.Length >= count * 2)
            {
                return spots;
            }

            var found = new float[count * 2];
            for (var i = 0; i < count; i++)
            {
                if (spots != null && i * 2 + 1 < spots.Length)
                {
                    found[i * 2] = spots[i * 2];
                    found[i * 2 + 1] = spots[i * 2 + 1];
                }
                else if (i < 5)
                {
                    found[i * 2] = i == 0 ? 0.0f : i == 1 ? 1.0f : i == 2 ? -1.0f : i == 3 ? 0.6f : -0.6f;
                    found[i * 2 + 1] = i == 0 ? 1.0f : i < 3 ? 0.15f : -1.0f;
                }
                else
                {
                    found[i * 2] = (i - 5) * 1.0f - 2.0f;
                    found[i * 2 + 1] = -2.0f;
                }
            }

            return found;
        }

        /// <summary>
        /// Runs once the player's start units stand, for what a race does to the mine it starts by (the Undead haunt it and
        /// blight the ground, the Night Elves entangle it): the player, its hall and the nearest gold mine, or null when
        /// there is none. The mine is the unit the game found; one a race replaces (the Undead's haunted mine) is passed on as
        /// the new unit. Does nothing unless a race overrides it.
        /// </summary>
        /// <param name="player">The player who starts.</param>
        /// <param name="hall">The hall the player starts with.</param>
        /// <param name="mine">The nearest gold mine within 2000 of the start place, or null.</param>
        /// <param name="startX">The x of the start place.</param>
        /// <param name="startY">The y of the start place.</param>
        /// <returns>The mine the player has after it, which a start of the same game uses to place what follows; the mine passed in unless the race made another.</returns>
        public virtual Unit? OnStart(Player player, Unit hall, Unit? mine, float startX, float startY)
        {
            return mine;
        }

        /// <summary>The Humans' start: a Town Hall with the Call to Arms, five Peasants, the four Human heroes, "human.ai".</summary>
        public static MeleeRace Human => new MeleeRace
        {
            Hall = ObjectTypes.FourCC("htow"),
            Worker = ObjectTypes.FourCC("hpea"),
            Heroes = new[] { ObjectTypes.FourCC("Hamg"), ObjectTypes.FourCC("Hmkg"), ObjectTypes.FourCC("Hpal"), ObjectTypes.FourCC("Hblm") },
            Ai = "human.ai",
            TextKey = "HUMAN",
            HallAbilities = new[] { ObjectTypes.FourCC("Amic") },
        };

        /// <summary>The Orcs' start: a Great Hall, five Peons, the four Orc heroes, "orc.ai".</summary>
        public static MeleeRace Orc => new MeleeRace
        {
            Hall = ObjectTypes.FourCC("ogre"),
            Worker = ObjectTypes.FourCC("opeo"),
            Heroes = new[] { ObjectTypes.FourCC("Obla"), ObjectTypes.FourCC("Ofar"), ObjectTypes.FourCC("Otch"), ObjectTypes.FourCC("Oshd") },
            Ai = "orc.ai",
            TextKey = "ORC",
        };

        /// <summary>The Undead's start: a Necropolis, three Acolytes and a Ghoul, the nearest mine haunted with a patch of blight around it, the four Undead heroes, "undead.ai".</summary>
        public static MeleeRace Undead => new UndeadStart();

        /// <summary>The Night Elves' start: a Tree of Life by the nearest mine, which it entangles, five Wisps, the four Night Elf heroes, "elf.ai".</summary>
        public static MeleeRace NightElf => new NightElfStart();

        /// <summary>The stock race for a race of the lobby; null for Demon and Other, which the game's melee start gives a flock of sheep and no hall, and this gives nothing.</summary>
        public static MeleeRace? Of(Race race)
        {
            switch (race)
            {
                case Race.Human:
                    return Human;
                case Race.Orc:
                    return Orc;
                case Race.Undead:
                    return Undead;
                case Race.NightElf:
                    return NightElf;
                default:
                    return null;
            }
        }

        private sealed class UndeadStart : MeleeRace
        {
            public UndeadStart()
            {
                Hall = ObjectTypes.FourCC("unpl");
                Worker = ObjectTypes.FourCC("uaco");
                Workers = 3;
                Others = new[] { ObjectTypes.FourCC("ugho") };
                Heroes = new[] { ObjectTypes.FourCC("Udea"), ObjectTypes.FourCC("Udre"), ObjectTypes.FourCC("Ulic"), ObjectTypes.FourCC("Ucrl") };
                Ai = "undead.ai";
                TextKey = "UNDEAD";
                MineSpots = new[] { 0.0f, 0.5f, 0.65f, -0.5f, -0.65f, -0.5f };
            }

            /// <summary>Replaces the mine with a haunted one of the same gold and makes the patch of blight, 768 around where the workers stand or around the start place with no mine.</summary>
            public override Unit? OnStart(Player player, Unit hall, Unit? mine, float startX, float startY)
            {
                if (mine == null)
                {
                    Runtime.World.Blight(player.Handle, startX, startY, 768.0f);
                    return null;
                }

                var gold = mine.Resources;
                var mineX = mine.X;
                var mineY = mine.Y;
                mine.Remove();
                var made = Runtime.World.SpawnHauntedMine(player.Handle, mineX, mineY, Unit.DefaultFacing);
                var haunted = made == null ? null : KnownUnits.TakeIn(made, Game.Instance, true);
                if (haunted != null)
                {
                    if (haunted.Parent == null)
                    {
                        Game.Instance.Adopt(haunted);
                    }

                    haunted.Resources = gold;
                }

                var x = MeleeStart.Toward(mineX, mineY, startX, startY, 320.0f, true);
                var y = MeleeStart.Toward(mineX, mineY, startX, startY, 320.0f, false);
                Runtime.World.Blight(player.Handle, x, y, 768.0f);
                return haunted;
            }
        }
        private sealed class NightElfStart : MeleeRace
        {
            public NightElfStart()
            {
                Hall = ObjectTypes.FourCC("etol");
                Worker = ObjectTypes.FourCC("ewsp");
                Heroes = new[] { ObjectTypes.FourCC("Edem"), ObjectTypes.FourCC("Ekee"), ObjectTypes.FourCC("Emoo"), ObjectTypes.FourCC("Ewar") };
                Ai = "elf.ai";
                TextKey = "NIGHTELF";
                HallDistance = 650.0f;
                HallReach = 448.0f;
                WorkerReach = 224.0f;
                MineSpots = new[] { 0.0f, 1.0f, 1.0f, 0.15f, -1.0f, 0.15f, 0.58f, -1.0f, -0.58f, -1.0f };
            }

            /// <summary>Has the Tree of Life entangle the mine.</summary>
            public override Unit? OnStart(Player player, Unit hall, Unit? mine, float startX, float startY)
            {
                if (mine != null)
                {
                    hall.OrderOn("entangleinstant", mine);
                }

                return mine;
            }
        }
    }
}
