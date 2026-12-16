using System.Collections.Generic;

namespace Moonwell
{
    /// <summary>
    /// The start of a melee game (since 0.63.0), as the game's own melee start makes it, a step at a time and in the same order:
    /// the time of day, the hero limits, the town portal scroll for the first hero, gold and lumber, creeps and critters
    /// cleared from every start place, each player's hall, workers and hero token by its race, and the game's computer script
    /// for each computer. Add it to the map's components, <c>Components.Add(new MeleeStart(), new MeleeVictory())</c>; each
    /// step has a property that changes it or, set to null, false or 0, turns it off. A race comes from the lobby unless
    /// <see cref="RaceOf"/> is overridden, which a map with a race of its own does. It runs once, when the game starts, on every
    /// machine alike, and a map that ends the game by its own rules leaves out <see cref="MeleeVictory"/> and keeps this.
    /// </summary>
    public class MeleeStart : GameComponent
    {
        /// <summary>How far from a start place the nearest gold mine may be, as the game's own melee start searches.</summary>
        private const float MineRadius = 2000.0f;

        /// <summary>The unit type of a gold mine, 'ngol'.</summary>
        private static int GoldMine => ObjectTypes.FourCC("ngol");

        /// <summary>The town portal scrolls given so far to each player's heroes, by slot.</summary>
        private int[] Portals { get; } = new int[Player.MaxSlots];

        /// <summary>The hour the game starts at; 8, which the game's melee start sets, unless set. Null leaves the map's own.</summary>
        [LocalSafe]
        public float? TimeOfDay { get; set; } = 8.0f;

        /// <summary>How many heroes each player may have at once; 3 unless set. Null leaves the limit as the map has it.</summary>
        [LocalSafe]
        public int? HeroLimit { get; set; } = 3;

        /// <summary>How many of each type of hero a player may have, for the four races' heroes and the nine a tavern hires; 1 unless set. Null sets none.</summary>
        [LocalSafe]
        public int? HeroTypeLimit { get; set; } = 1;

        /// <summary>
        /// How many of a player's first heroes, trained, get a Scroll of Town Portal; 1 unless set, which is what the game
        /// gives under The Frozen Throne (Reign of Chaos gave 3). 0 gives none. A hero hired at a tavern gets none, which the game's start also gives one.
        /// </summary>
        [LocalSafe]
        public int TownPortals { get; set; } = 1;

        /// <summary>The gold each player starts with; 500 unless set (the game gave 750 under Reign of Chaos). Null leaves it.</summary>
        [LocalSafe]
        public int? Gold { get; set; } = 500;

        /// <summary>The lumber each player starts with; 150 unless set (200 under Reign of Chaos). Null leaves it.</summary>
        [LocalSafe]
        public int? Lumber { get; set; } = 150;

        /// <summary>
        /// How far around a start place that is used the neutral aggressive units (creeps) and the neutral passive units that
        /// are no buildings (critters) are removed; 1500 unless set. Null removes none.
        /// </summary>
        [LocalSafe]
        public float? ClearRadius { get; set; } = 1500.0f;

        /// <summary>Whether each player gets the units, the hero token and the camera of its race at its start place; true unless set.</summary>
        [LocalSafe]
        public bool Units { get; set; } = true;

        /// <summary>Whether each computer starts the script of its race (<see cref="MeleeRace.Ai"/>) and shares vision and control with the computers allied to it; true unless set.</summary>
        [LocalSafe]
        public bool Computers { get; set; } = true;

        /// <summary>
        /// The melee start of a player: the stock race of the lobby, or null for a race the game has none of, which gets
        /// nothing. A map with a race of its own overrides it, and returns <c>MeleeRace.Of(player.Race)</c> for the rest.
        /// </summary>
        /// <param name="player">A player who plays.</param>
        /// <returns>The race to start the player as.</returns>
        protected virtual MeleeRace? RaceOf(Player player)
        {
            return MeleeRace.Of(player.Race);
        }

        /// <summary>The race a player starts as, for the code of this package that must ask what <see cref="RaceOf"/> says.</summary>
        internal MeleeRace? StartRaceOf(Player player)
        {
            return RaceOf(player);
        }

        /// <summary>Makes the start, once the game has started.</summary>
        public override void OnGameStart()
        {
            var playing = Seated();
            if (TimeOfDay != null)
            {
                Game.TimeOfDay = TimeOfDay.Value;
            }

            for (var i = 0; i < playing.Count; i++)
            {
                LimitHeroes(playing[i]);
            }

            for (var i = 0; i < playing.Count; i++)
            {
                if (Gold != null)
                {
                    playing[i].Gold = Gold.Value;
                }

                if (Lumber != null)
                {
                    playing[i].Lumber = Lumber.Value;
                }
            }

            if (ClearRadius != null)
            {
                for (var i = 0; i < playing.Count; i++)
                {
                    Clear(playing[i].StartX, playing[i].StartY, ClearRadius.Value);
                }
            }

            var guards = new List<Unit>();
            var guarded = new List<Player>();
            if (Units)
            {
                for (var i = 0; i < playing.Count; i++)
                {
                    var race = RaceOf(playing[i]);
                    if (race != null)
                    {
                        Place(playing[i], race, guards, guarded);
                    }
                }
            }

            if (Computers)
            {
                for (var i = 0; i < playing.Count; i++)
                {
                    StartComputer(playing[i], playing, guards, guarded);
                }
            }
        }

        /// <summary>Gives a trained hero the town portal scroll, while the player's first heroes have not all had one.</summary>
        public override void OnTrained(Unit building, Unit trainedUnit)
        {
            GiveScroll(trainedUnit);
        }

        /// <summary>Gives a hero hired at a tavern the town portal scroll, as a trained one gets it, while the player's first heroes have not all had one.</summary>
        public override void OnUnitSold(Unit soldUnit, Unit sellingShop, Unit buyingUnit)
        {
            GiveScroll(soldUnit);
        }

        private void GiveScroll(Unit hero)
        {
            var owner = hero.Owner;
            if (TownPortals > 0 && Runtime.World.IsHero(hero.Handle) && Portals[owner.Slot] < TownPortals)
            {
                Portals[owner.Slot]++;
                Item.Create(ObjectTypes.FourCC("stwp"), hero, Game.Instance);
            }
        }
        /// <summary>The players in the game, people and computers, but no observer: the game gives an observer no start and no result.</summary>
        internal static List<Player> Seated()
        {
            var found = Player.Playing;
            for (var i = found.Count - 1; i >= 0; i--)
            {
                if (found[i].IsObserver)
                {
                    found.RemoveAt(i);
                }
            }

            return found;
        }

        /// <summary>The x or the y of the point <paramref name="distance"/> from a point toward another.</summary>
        internal static float Toward(float fromX, float fromY, float toX, float toY, float distance, bool wantX)
        {
            var angle = (float)System.Math.Atan2(toY - fromY, toX - fromX);
            return wantX ? fromX + distance * (float)System.Math.Cos(angle) : fromY + distance * (float)System.Math.Sin(angle);
        }

        /// <summary>A value moved into the span of <paramref name="reach"/> each side of a centre; as it is when the reach is 0.</summary>
        private static float Within(float value, float centre, float reach)
        {
            if (reach <= 0.0f)
            {
                return value;
            }

            return value < centre - reach ? centre - reach : value > centre + reach ? centre + reach : value;
        }

        private void LimitHeroes(Player player)
        {
            if (HeroLimit != null)
            {
                player.MaxHeroes = HeroLimit.Value;
            }

            if (HeroTypeLimit == null)
            {
                return;
            }

            var races = new[] { MeleeRace.Human, MeleeRace.Orc, MeleeRace.Undead, MeleeRace.NightElf };
            for (var i = 0; i < races.Length; i++)
            {
                Reduce(player, races[i].Heroes);
            }

            Reduce(player, new[] { "Npbm", "Nbrn", "Nngs", "Nplh", "Nbst", "Nalc", "Ntin", "Nfir", "Npal" });
            var own = RaceOf(player);
            if (own != null)
            {
                Reduce(player, own.Heroes);
            }
        }

        private void Reduce(Player player, string[] codes)
        {
            var ids = new int[codes.Length];
            for (var i = 0; i < codes.Length; i++)
            {
                ids[i] = ObjectTypes.FourCC(codes[i]);
            }

            Reduce(player, ids);
        }

        // Lowers a limit, never raises one the map set lower.
        private void Reduce(Player player, int[] ids)
        {
            for (var i = 0; i < ids.Length; i++)
            {
                if (player.MaxAllowed(ids[i]) > HeroTypeLimit!.Value)
                {
                    player.SetMaxAllowed(ids[i], HeroTypeLimit.Value);
                }
            }
        }

        private static void Clear(float x, float y, float radius)
        {
            var near = Unit.InRange(x, y, radius);
            for (var i = 0; i < near.Count; i++)
            {
                var unit = near[i];
                if (unit.Owner == Player.NeutralAggressive || (unit.Owner == Player.NeutralPassive && !unit.IsStructure))
                {
                    unit.Remove();
                }
            }
        }

        private static Unit? NearestMine(float x, float y)
        {
            var mines = Unit.InRange(x, y, MineRadius, unit => unit.TypeId == GoldMine);
            Unit? best = null;
            var bestDistance = 0.0f;
            for (var i = 0; i < mines.Count; i++)
            {
                var dx = mines[i].X - x;
                var dy = mines[i].Y - y;
                var distance = (float)System.Math.Sqrt(dx * dx + dy * dy);
                if (best == null || distance < bestDistance)
                {
                    best = mines[i];
                    bestDistance = distance;
                }
            }

            return best;
        }

        private void Place(Player player, MeleeRace race, List<Unit> guards, List<Player> guarded)
        {
            var startX = player.StartX;
            var startY = player.StartY;
            var mine = NearestMine(startX, startY);
            var mineX = mine != null ? mine.X : 0.0f;
            var mineY = mine != null ? mine.Y : 0.0f;
            var hallX = startX;
            var hallY = startY;
            if (mine != null && race.HallDistance > 0.0f)
            {
                hallX = Within(Toward(mineX, mineY, startX, startY, race.HallDistance, true), mineX, race.HallReach);
                hallY = Within(Toward(mineX, mineY, startX, startY, race.HallDistance, false), mineY, race.HallReach);
            }

            var hall = Unit.Create(race.Hall, player, hallX, hallY, Game.Instance);
            for (var i = 0; i < race.HallAbilities.Length; i++)
            {
                hall.AddAbility(race.HallAbilities[i], true);
            }

            // The game's order: what a race does to its mine comes before the workers, which it would push aside.
            race.OnStart(player, hall, mine, startX, startY);
            float workX;
            float workY;
            var count = race.Workers;
            if (mine != null)
            {
                workX = Within(Toward(mineX, mineY, startX, startY, 320.0f, true), mineX, race.WorkerReach);
                workY = Within(Toward(mineX, mineY, startX, startY, 320.0f, false), mineY, race.WorkerReach);
                var otherX = Toward(startX, startY, mineX, mineY, 288.0f, true);
                var otherY = Toward(startX, startY, mineX, mineY, 288.0f, false);
                for (var i = 0; i < race.Others.Length; i++)
                {
                    var other = Unit.Create(race.Others[i], player, otherX + i * 64.0f, otherY, Game.Instance);
                    guards.Add(other);
                    guarded.Add(player);
                }

                var spots = race.SpotsFor(count);
                for (var i = 0; i < count; i++)
                {
                    Unit.Create(race.Worker, player, workX + spots[i * 2] * 64.0f, workY + spots[i * 2 + 1] * 64.0f, Game.Instance);
                }
            }
            else
            {
                workX = startX;
                workY = startY - 224.0f;
                var total = count + race.Others.Length;
                for (var i = 0; i < total; i++)
                {
                    var x = startX + (i - (total - 1) * 0.5f) * 64.0f;
                    if (i < count)
                    {
                        Unit.Create(race.Worker, player, x, workY, Game.Instance);
                    }
                    else
                    {
                        guards.Add(Unit.Create(race.Others[i - count], player, x, workY, Game.Instance));
                        guarded.Add(player);
                    }
                }
            }

            player.HeroTokens = 1;
            if (player.Controller == Controller.User)
            {
                player.PanCamera(workX, workY);
            }
        }

        private void StartComputer(Player player, List<Player> playing, List<Unit> guards, List<Player> guarded)
        {
            if (player.Controller != Controller.Computer)
            {
                return;
            }

            var race = RaceOf(player);
            if (race == null)
            {
                return;
            }

            if (race.Ai != null)
            {
                Runtime.World.StartMeleeAi(player.Handle, race.Ai);
                for (var i = 0; i < guards.Count; i++)
                {
                    if (guarded[i] == player)
                    {
                        UnitPool.Refuse(guards[i], "a creep guard released by a melee start");
                        Runtime.World.ReleaseGuard(guards[i].Handle);
                    }
                }
            }

            for (var i = 0; i < playing.Count; i++)
            {
                var other = playing[i];
                if (other != player && other.Controller == Controller.Computer && Allied(player, other))
                {
                    player.SetAlliance(other, player.AllianceWith(other) | Alliance.SharedVision | Alliance.SharedControl | Alliance.SharedAdvancedControl);
                }
            }
        }

        /// <summary>Whether two players are passive to each other, as the game's own "co-allied" is.</summary>
        internal static bool Allied(Player one, Player other)
        {
            return one.AllianceWith(other).HasFlag(Alliance.Passive) && other.AllianceWith(one).HasFlag(Alliance.Passive);
        }
    }
}
