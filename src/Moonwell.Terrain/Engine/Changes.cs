using System;
using System.Collections.Generic;
using Moonwell.Hosting;

namespace Moonwell.Engine
{
    /// <summary>
    /// The terrain changes a map holds, and how each is made and taken back. Pathing and tiles keep what the ground was
    /// before any change touched a cell or corner, and work out each one again from that and the changes still held, oldest
    /// first, so the newest wins. Blight can't be read back cell by cell, so ending one takes its blight off and makes every
    /// blight change still held again, oldest first. A raise moves each corner it reaches by a whole number of quarters,
    /// each with a crater of the game's at that corner alone (duration 1, which both graphics modes draw), and is taken
    /// back by the opposite craters: the game keeps its ground in quarters and rounds what a crater moves a corner by down
    /// to one, so whole quarters move it exactly both ways (game facts, 12-01). A load shows the map's own tiles, so the
    /// tiles held are painted again then; and the ground the raises held is read and set right where the game's differs.
    /// </summary>
    internal static class Changes
    {
        /// <summary>The width of a tile, between corners.</summary>
        private const float TileSize = 128f;

        /// <summary>The white tint, packed: the water as it started.</summary>
        private const int White = -1;

        /// <summary>The changes held now, in the order they were made.</summary>
        private static readonly List<TerrainChange> held = new List<TerrainChange>();

        /// <summary>A cell's four flags before any change touched it, by the cell's number.</summary>
        private static readonly Dictionary<int, int> cellsBefore = new Dictionary<int, int>();

        /// <summary>A corner's tile before any change touched it, by the corner's number.</summary>
        private static readonly Dictionary<int, int> tilesBefore = new Dictionary<int, int>();

        /// <summary>A corner's variation before any change touched it, by the corner's number.</summary>
        private static readonly Dictionary<int, int> variationsBefore = new Dictionary<int, int>();

        /// <summary>How long a corner's crater may take to show: at most 1 s, as the game starts (game facts, 12-01).</summary>
        private const float Settle = 1f;

        /// <summary>How many times a load looks again after the first, each once the raises have settled.</summary>
        private const int LoadLooks = 2;


        /// <summary>Whether the game has several people (0 not decided, 1 one person, 2 several), decided once at the first raise or tile change from the slots every machine reads alike: computers do not count, and who leaves later changes nothing.</summary>
        private static int people;

        /// <summary>
        /// Whether this is a game of several people, decided at its first call. A load then makes the same craters on every
        /// machine, whatever each reads (<see cref="Replay"/>); with one person the look reads the machine's own ground.
        /// </summary>
        private static bool Several()
        {
            if (people == 0)
            {
                people = Player.Users.Count > 1 ? 2 : 1;
            }

            return people == 2;
        }

        /// <summary>The game time a step of a look waits for the next.</summary>
        private const float StepWait = 0.01f;

        /// <summary>The corners of the raises made or ended in the last Settle, and when: a look leaves them, as their craters may not show yet.</summary>
        private static readonly List<int[]> recentCorners = new List<int[]>();

        /// <summary>When each of recentCorners was asked to move, in game time.</summary>
        private static readonly List<float> recentTimes = new List<float>();

        /// <summary>
        /// For each corner a raise ever moved: the game's own ground there, read once, when Moonwell first raised it. This
        /// machine's own reading (GetLocationZ), so only a load's look reads it, and only to choose this machine's own
        /// corrections; nothing the machines share depends on it.
        /// </summary>
        private static readonly Dictionary<int, float> ownGround = new Dictionary<int, float>();

        /// <summary>For each corner a raise ever moved: Height there then, the map's own height, which only raises change.</summary>
        private static readonly Dictionary<int, float> mapGround = new Dictionary<int, float>();

        /// <summary>
        /// The most corner craters asked of the game in a second of game time. Made faster, the game makes each slower and
        /// slower and its frames reach seconds: at 20,000 a second a crater cost 11 µs at first and 600 µs past 200,000, with
        /// frames of 5 and 36 s; at 5,000 a second 220,000 cost 9 to 16 µs each the whole way, with no frame past 94 ms
        /// (game facts, 12-01).
        /// </summary>
        private const float CratersPerSecond = 5000f;

        /// <summary>The most corner craters asked in one moment with none waiting: a tenth of a second's worth.</summary>
        private const float CraterBurst = 500f;

        /// <summary>The corner craters waiting their turn, in order: x, y and the amount, three floats each.</summary>
        private static readonly List<float> waiting = new List<float>();

        /// <summary>Where the next waiting crater is in waiting.</summary>
        private static int waitingNext;

        /// <summary>How many craters may be asked now, filled at CratersPerSecond up to CraterBurst.</summary>
        private static float allowance = CraterBurst;

        /// <summary>The game time allowance was last filled.</summary>
        private static float filledAt;

        /// <summary>Whether a step to ask the waiting craters is set to come.</summary>
        private static bool draining;

        /// <summary>The game time the last waiting crater was asked, so a load's look waits a second past it.</summary>
        private static float drainedAt = -1000f;

        /// <summary>How many corner craters wait their turn; Height has them all already.</summary>
        internal static int Waiting => (waiting.Count - waitingNext) / 3;

        /// <summary>How many corner craters the limiter has asked of the game in all: a load's look reads it to leave the game its pace.</summary>
        private static int asked;

        /// <summary>asked when the look under way took its last step.</summary>
        private static int askedAtStep;

        /// <summary>The looks a load still has to start, the one under way included.</summary>
        private static int looksLeft;

        /// <summary>Which look is under way, so a step of an older one, still waiting, stops.</summary>
        private static int lookNumber;

        /// <summary>The raises the look under way walks, as they were when it started.</summary>
        private static TerrainChange[] walking = new TerrainChange[0];

        /// <summary>Where the look under way is: the raise in walking and the corner in it.</summary>
        private static int walkRaise;

        /// <summary>The corner in the raise the look under way is at.</summary>
        private static int walkCorner;

        /// <summary>The corners the look under way has read, so a corner two raises share is read once.</summary>
        private static readonly HashSet<int> walked = new HashSet<int>();

        /// <summary>What the look under way has set right so far: this machine's own count, as its corrections are.</summary>
        [MachineLocal]
        private static int walkSet;

        /// <summary>How many corners each finished look of the last load set right on this machine, in order, for a check map to read.</summary>
        [MachineLocal]
        internal static readonly List<int> SetRightByLook = new List<int>();

        /// <summary>
        /// A saved game was loaded. The game shows the map's own tiles again, so every tile change held paints its corners
        /// again. A load drops the ground the raises' craters wrote: at the load event the game read its own ground at
        /// every raised corner, in classic and Reforged (game facts, 12-01, played by a person); the craters can't be
        /// stopped before a save, and the save does not keep their ground. So every corner a raise holds is read, and moved
        /// only where it reads the game's own ground there (read when Moonwell first raised it) with none of the raises
        /// held: there the load dropped them, and they are made again at that corner. A corner reading anything else is left
        /// as it is: kept by a load of another game or mode, or changed by the map's own code, which Moonwell can't tell
        /// apart and does not touch. So the read stays, though both modes drop every corner. A save reads nothing. Until the
        /// look has passed a corner its raised ground is flat, while Height is right at once: the look reads at the game's
        /// pace, so a whole generated 480 map is flat for up to about 44 s after a load. It looks three times, each once no
        /// crater waits and the last has had a second to show, a second apart, in case the game changes its ground a moment
        /// after the load, as it did with the old craters (game facts, 11-11). A look leaves the corners of a raise made or
        /// ended in the last second, whose craters may not show yet. Pathing, blight and the water's tint set by code last
        /// through a load. The first raise or tile change asks for the load to be heard. In a game of several people no machine
        /// reads its own ground: see <see cref="StartReplay"/>.
        /// </summary>
        internal static void Loaded()
        {
            for (var k = 0; k < held.Count; k++)
            {
                if (held[k].Kind == TerrainChange.Tiles)
                {
                    EachCorner(held[k]);
                }
            }

            SetRightByLook.Clear();
            if (Several())
            {
                StartReplay();
                return;
            }

            looksLeft = LoadLooks + 1;
            StartLook();
        }

        /// <summary>The corners a game of several people asks again after a load, by their number.</summary>
        private static int[] replayCorners = new int[0];

        /// <summary>What each of replayCorners is raised by, in quarters.</summary>
        private static float[] replayBy = new float[0];

        /// <summary>Where the replay under way is in replayCorners.</summary>
        private static int replayNext;

        /// <summary>
        /// A load in a game of several people. The load dropped the ground of every crater asked before it, on every
        /// machine alike (game facts, 12-01), so each asks again, at once and in the same order, what Height holds at the
        /// load less what still waits its turn (asked after the load, so not dropped): the same craters whatever a machine
        /// reads, and none of them decided by a read. A raise made after the load, and a take-back of one, ask their own
        /// craters on top, so the ground ends as Height. It does not look again: nothing it did is decided by a read, so a
        /// second look would only ask the craters twice. This has not been played by two people.
        /// </summary>
        private static void StartReplay()
        {
            var grid = Terrain.Grid;
            var queued = new Dictionary<int, float>();
            for (var q = waitingNext; q + 2 < waiting.Count; q += 3)
            {
                var corner = (int)Math.Floor((waiting[q + 1] - grid.Bottom) / TileSize + 0.5f) * grid.Columns + (int)Math.Floor((waiting[q] - grid.Left) / TileSize + 0.5f);
                queued.TryGetValue(corner, out var already);
                queued[corner] = already + waiting[q + 2];
            }

            var at = new List<int>();
            var by = new List<float>();
            var counted = new HashSet<int>();
            for (var k = 0; k < held.Count; k++)
            {
                var corners = held[k].Kind == TerrainChange.Raise ? held[k].Corners : null;
                for (var c = 0; corners != null && c < corners.Length; c++)
                {
                    if (!counted.Add(corners[c]) || !mapGround.TryGetValue(corners[c], out var map))
                    {
                        continue;
                    }

                    queued.TryGetValue(corners[c], out var waits);
                    var amount = Quarter(grid.Z(corners[c] % grid.Columns, corners[c] / grid.Columns) - map) - waits;
                    if (amount != 0f)
                    {
                        at.Add(corners[c]);
                        by.Add(amount);
                    }
                }
            }

            replayCorners = at.ToArray();
            replayBy = by.ToArray();
            replayNext = 0;
            walkSet = 0;
            askedAtStep = asked;
            lookNumber++;
            Replay(lookNumber);
        }

        /// <summary>One step of a replay, every StepWait: asks as many of its craters as the game's pace leaves after the craters the limiter asked since the last step, directly, as the look does.</summary>
        private static void Replay(int look)
        {
            if (look != lookNumber)
            {
                return;
            }

            var grid = Terrain.Grid;
            var share = (int)(CratersPerSecond * StepWait) - (asked - askedAtStep);
            askedAtStep = asked;
            for (var done = 0; done < share && replayNext < replayCorners.Length; done++)
            {
                var corner = replayCorners[replayNext];
                Terrain.World.RaiseCorner(grid.Left + corner % grid.Columns * TileSize, grid.Bottom + corner / grid.Columns * TileSize, replayBy[replayNext]);
                replayNext++;
                walkSet++;
            }

            if (replayNext < replayCorners.Length)
            {
                Game.Instance.After(StepWait, () => Replay(look));
                return;
            }

            SetRightByLook.Add(walkSet);
        }

        /// <summary>Asks the game for a corner's crater now, or puts it in line when the game has had its share this second.</summary>
        private static void Crater(float x, float y, float by)
        {
            Fill();
            if (Waiting == 0 && allowance >= 1f)
            {
                allowance -= 1f;
                asked++;
                Terrain.World.RaiseCorner(x, y, by);
                return;
            }

            waiting.Add(x);
            waiting.Add(y);
            waiting.Add(by);
            if (!draining)
            {
                draining = true;
                Game.Instance.After(0.01f, Drain);
            }
        }

        /// <summary>Fills the allowance for the game time since it was last filled.</summary>
        private static void Fill()
        {
            var now = Game.Time;
            allowance = Math.Min(CraterBurst, allowance + (now - filledAt) * CratersPerSecond);
            filledAt = now;
        }

        /// <summary>Asks as many waiting craters as the allowance lets, in order, and comes again until none waits.</summary>
        private static void Drain()
        {
            Fill();
            while (Waiting > 0 && allowance >= 1f)
            {
                allowance -= 1f;
                asked++;
                Terrain.World.RaiseCorner(waiting[waitingNext], waiting[waitingNext + 1], waiting[waitingNext + 2]);
                waitingNext += 3;
            }

            if (Waiting > 0)
            {
                Game.Instance.After(0.01f, Drain);
                return;
            }

            waiting.Clear();
            waitingNext = 0;
            draining = false;
            drainedAt = Game.Time;
        }

        /// <summary>Starts a look at the raises held now, once no crater waits and the last one asked has had a second to show.</summary>
        private static void StartLook()
        {
            var since = Game.Time - drainedAt;
            if (Waiting > 0 || since < Settle)
            {
                Game.Instance.After(Waiting > 0 ? Settle : Settle - since + 0.05f, StartLook);
                return;
            }

            var raises = new List<TerrainChange>();
            for (var k = 0; k < held.Count; k++)
            {
                if (held[k].Kind == TerrainChange.Raise)
                {
                    raises.Add(held[k]);
                }
            }

            walking = raises.ToArray();
            walkRaise = 0;
            walkCorner = 0;
            walkSet = 0;
            walked.Clear();
            askedAtStep = asked;
            lookNumber++;
            Walk(lookNumber);
        }

        /// <summary>
        /// One step of a look, every StepWait. It reads as many corners as the game's pace leaves after the craters the
        /// limiter asked since the last step (CratersPerSecond x StepWait, 50, less those), so the look and the raises
        /// together ask at most that pace; every corner read counts, whether or not it needed setting right, so how many
        /// steps and timers a look takes depends on shared state alone and is the same on every machine. A whole 480 map's
        /// 220,000 corners take about 44 s a look. A corner the load dropped is set right with a crater at that corner
        /// alone, asked of the game directly, outside the limiter: the read is this machine's own, and two machines can read
        /// a corner differently (another deformation passing there at the save), so a correction must change nothing the
        /// machines share. These craters belong to no raise, so a raise's end still takes off exactly its own.
        /// </summary>
        private static void Walk(int look)
        {
            if (look != lookNumber)
            {
                return;
            }

            // The corners a raise made or ended in the last second moves are left: its craters may not show yet. A corner
            // read once in this look is left too, as its crater may not show yet either.
            Forget();
            for (var r = 0; r < recentCorners.Count; r++)
            {
                var corners = recentCorners[r];
                for (var c = 0; c < corners.Length; c++)
                {
                    walked.Add(corners[c]);
                }
            }

            var grid = Terrain.Grid;
            var read = 0;
            var share = (int)(CratersPerSecond * StepWait) - (asked - askedAtStep);
            askedAtStep = asked;
            while (walkRaise < walking.Length && read < share)
            {
                var corners = walking[walkRaise].Corners;
                if (corners == null || walkCorner >= corners.Length)
                {
                    walkRaise++;
                    walkCorner = 0;
                    continue;
                }

                var at = corners[walkCorner];
                walkCorner++;
                if (!walked.Add(at))
                {
                    continue;
                }

                read++;
                var i = at % grid.Columns;
                var j = at / grid.Columns;
                var x = grid.Left + i * TileSize;
                var y = grid.Bottom + j * TileSize;
                var raised = 0f;
                var own = 0f;
                if (mapGround.TryGetValue(at, out var map))
                {
                    raised = Quarter(grid.Z(i, j) - map);
                    own = ownGround[at];
                }

                var off = Quarter(own + raised - Terrain.World.LocationZ(x, y));
                if (off != 0f && off == raised)
                {
                    Terrain.World.SetRightCorner(x, y, off);
                    walkSet++;
                }
            }

            if (walkRaise < walking.Length)
            {
                Game.Instance.After(StepWait, () => Walk(look));
                return;
            }

            SetRightByLook.Add(walkSet);
            looksLeft--;
            if (looksLeft > 0)
            {
                Game.Instance.After(Settle, StartLook);
            }
        }

        /// <summary>Notes the corners a raise just asked to move, for the looks to leave a second.</summary>
        private static void Moved(int[]? corners)
        {
            Forget();
            if (corners != null && corners.Length > 0)
            {
                recentCorners.Add(corners);
                recentTimes.Add(Game.Time);
            }
        }

        /// <summary>Forgets the raises asked to move more than a second ago.</summary>
        private static void Forget()
        {
            var now = Game.Time;
            var keep = 0;
            while (keep < recentTimes.Count && now - recentTimes[keep] >= Settle)
            {
                keep++;
            }

            if (keep > 0)
            {
                recentTimes.RemoveRange(0, keep);
                recentCorners.RemoveRange(0, keep);
            }
        }

        /// <summary>Forgets every change, at install.</summary>
        internal static void Reset()
        {
            held.Clear();
            cellsBefore.Clear();
            tilesBefore.Clear();
            variationsBefore.Clear();
            recentCorners.Clear();
            recentTimes.Clear();
            ownGround.Clear();
            mapGround.Clear();
            waiting.Clear();
            waitingNext = 0;
            allowance = CraterBurst;
            filledAt = 0f;
            draining = false;
            drainedAt = -1000f;
            asked = 0;
            askedAtStep = 0;
            looksLeft = 0;
            lookNumber = 0;
            people = 0;
            replayCorners = new int[0];
            replayBy = new float[0];
            replayNext = 0;
            walking = new TerrainChange[0];
            walkRaise = 0;
            walkCorner = 0;
            walked.Clear();
            walkSet = 0;
            SetRightByLook.Clear();
        }

        /// <summary>An amount rounded to the nearest quarter, the step the game keeps its ground in (game facts, 12-01).</summary>
        internal static float Quarter(float amount)
        {
            return (float)Math.Floor(amount * 4f + 0.5f) / 4f;
        }

        /// <summary>Makes a change in a scope, unless the scope has ended, and gives it.</summary>
        internal static TerrainChange Make(TerrainChange change, Scope scope)
        {
            scope.Adopt(change);
            if (change.HasEnded)
            {
                return change;
            }

            change.Applied = true;
            switch (change.Kind)
            {
                case TerrainChange.Raise:
                    held.Add(change);
                    Several();
                    Events.Listen(GameEvent.Loaded);
                    Raise(change, 1f);
                    break;
                case TerrainChange.Paths:
                    held.Add(change);
                    EachCell(change);
                    break;
                case TerrainChange.Tiles:
                    held.Add(change);
                    Several();
                    Events.Listen(GameEvent.Loaded);
                    EachCorner(change);
                    break;
                case TerrainChange.Blights:
                    held.Add(change);
                    Blight(change, change.On);
                    if (!change.On && Terrain.World.IsBlighted(change.X, change.Y))
                    {
                        Dev.Report("Terrain.Cleanse", "the ground at its centre is still blighted after the cleanse: the game can't take off the blight of a building, so one standing near it (a Necropolis, a Haunted Gold Mine) may hold it");
                    }

                    break;
                default:
                    held.Add(change);
                    Tint(change.Value);
                    break;
            }

            return change;
        }

        /// <summary>Takes a change back, when it or its scope ends.</summary>
        internal static void End(TerrainChange change)
        {
            if (!change.Applied)
            {
                return;
            }

            change.Applied = false;
            held.Remove(change);
            if (change.Kind == TerrainChange.Raise)
            {
                Raise(change, -1f);
                return;
            }

            switch (change.Kind)
            {
                case TerrainChange.Paths:
                    EachCell(change);
                    break;
                case TerrainChange.Tiles:
                    EachCorner(change);
                    break;
                case TerrainChange.Blights:
                    if (change.On)
                    {
                        Blight(change, false);
                    }

                    for (var k = 0; k < held.Count; k++)
                    {
                        if (held[k].Kind == TerrainChange.Blights)
                        {
                            Blight(held[k], held[k].On);
                        }
                    }

                    break;
                default:
                    var tint = White;
                    for (var k = 0; k < held.Count; k++)
                    {
                        if (held[k].Kind == TerrainChange.Water)
                        {
                            tint = held[k].Value;
                        }
                    }

                    Tint(tint);
                    break;
            }
        }

        /// <summary>
        /// Works out, once, the corners a raise moves and by how much each, rounded to the nearest quarter: for a round raise
        /// its amount x cos(90 degrees x distance / radius) at each corner inside the radius; for a grid raise each crater's
        /// shape summed over the corners in its reach (a crater a corner, of a radius of 128 or less, moves its own corner
        /// alone). A corner outside the map, or moved by 0, is left out.
        /// </summary>
        private static void Plan(TerrainChange change)
        {
            var grid = Terrain.Grid;
            var corners = new List<int>();
            var moves = new List<float>();
            var amounts = change.Amounts;
            if (amounts == null)
            {
                Corners(change.MinX, change.MaxX, grid.Left, grid.Columns, out var i0, out var i1);
                Corners(change.MinY, change.MaxY, grid.Bottom, grid.Rows, out var j0, out var j1);
                for (var j = j0; j <= j1; j++)
                {
                    for (var i = i0; i <= i1; i++)
                    {
                        var dx = grid.Left + i * TileSize - change.X;
                        var dy = grid.Bottom + j * TileSize - change.Y;
                        var d = Maths.Sqrt(dx * dx + dy * dy);
                        if (d < change.Radius)
                        {
                            Keep(corners, moves, grid, i, j, change.By * Angles.Cos(90f * d / change.Radius));
                        }
                    }
                }
            }
            else
            {
                var reach = Slots.Whole(change.Radius / TileSize);
                var spacing = change.Spacing;
                var wide = (change.Across - 1) * spacing + 2 * reach + 1;
                var high = (change.Up - 1) * spacing + 2 * reach + 1;
                var sums = new float[wide * high];
                for (var dj = -reach; dj <= reach; dj++)
                {
                    for (var di = -reach; di <= reach; di++)
                    {
                        var d = TileSize * Maths.Sqrt(di * di + dj * dj);
                        if (!(d < change.Radius))
                        {
                            continue;
                        }

                        var weight = Angles.Cos(90f * d / change.Radius);
                        for (var j = 0; j < change.Up; j++)
                        {
                            for (var i = 0; i < change.Across; i++)
                            {
                                var by = amounts[j * change.Across + i];
                                if (by != 0f)
                                {
                                    sums[(j * spacing + reach + dj) * wide + i * spacing + reach + di] += by * weight;
                                }
                            }
                        }
                    }
                }

                for (var b = 0; b < high; b++)
                {
                    for (var a = 0; a < wide; a++)
                    {
                        Keep(corners, moves, grid, change.FirstColumn - reach + a, change.FirstRow - reach + b, sums[b * wide + a]);
                    }
                }
            }

            change.Corners = corners.ToArray();
            change.Moves = moves.ToArray();
        }

        /// <summary>Keeps a corner a raise moves, its amount rounded to the nearest quarter, unless it is outside the map or moved by 0.</summary>
        private static void Keep(List<int> corners, List<float> moves, HeightGrid grid, int i, int j, float by)
        {
            var quarters = Quarter(by);
            if (quarters != 0f && i >= 0 && i < grid.Columns && j >= 0 && j < grid.Rows)
            {
                corners.Add(j * grid.Columns + i);
                moves.Add(quarters);
            }
        }

        /// <summary>
        /// Makes a raise, or takes it back with the sign -1: each corner it moves moved in Height and, by a crater at that
        /// corner alone, in the game, by the same whole quarters, so the game's ground and Height agree and a raise taken
        /// back leaves the ground exactly as it was. A crater a corner costs the game 9 to 16 µs at up to 5,000 a second,
        /// and is asked at that pace (Crater), so a raise costs that a corner it moves, both to make and to take back.
        /// </summary>
        private static void Raise(TerrainChange change, float sign)
        {
            if (change.Corners == null)
            {
                Plan(change);
            }

            var grid = Terrain.Grid;
            var corners = change.Corners!;
            var moves = change.Moves!;
            for (var k = 0; k < corners.Length; k++)
            {
                var i = corners[k] % grid.Columns;
                var j = corners[k] / grid.Columns;
                var x = grid.Left + i * TileSize;
                var y = grid.Bottom + j * TileSize;
                if (sign > 0f && !mapGround.ContainsKey(corners[k]))
                {
                    // The game's own ground here and Height's, before Moonwell first raised it; a game of several people reads no ground of its own.
                    if (!Several())
                    {
                        ownGround[corners[k]] = Terrain.World.LocationZ(x, y);
                    }

                    mapGround[corners[k]] = grid.Z(i, j);
                }

                var by = moves[k] * sign;
                grid.Raise(i, j, by);
                Crater(x, y, by);
            }

            Moved(corners);
        }

        /// <summary>The first and last corner of a grid's columns or rows from min to max, kept inside the grid (an area outside it gives an edge corner, which the area then does not hold).</summary>
        private static void Corners(float min, float max, float origin, int count, out int first, out int last)
        {
            var low = Kept((min - origin) / TileSize, count - 1);
            first = Slots.Whole(low);
            if (first < low)
            {
                first++;
            }

            last = Slots.Whole(Kept((max - origin) / TileSize, count - 1));
        }

        /// <summary>A position in tiles, kept from 0 to the last corner; a NaN is kept as 0.</summary>
        private static float Kept(float tiles, float last)
        {
            if (!(tiles > 0f))
            {
                return 0f;
            }

            return tiles < last ? tiles : last;
        }

        /// <summary>
        /// Works out every cell whose centre a pathing change holds, from what it was before and the changes held, after the
        /// change was made or ended. A grid change walks only its corners that take something, so a large grid with few
        /// blocked corners costs little.
        /// </summary>
        private static void EachCell(TerrainChange change)
        {
            var meeting = Meeting(change);
            if (change.Across > 0)
            {
                var values = change.Values!;
                for (var at = 0; at < values.Length; at++)
                {
                    if (values[at] != 0)
                    {
                        var x0 = change.MinX + at % change.Across * 128f;
                        var y0 = change.MinY + at / change.Across * 128f;
                        EachCellIn(change, meeting, x0, y0, x0 + 128f, y0 + 128f, at);
                    }
                }

                return;
            }

            EachCellIn(change, meeting, change.MinX, change.MinY, change.MaxX, change.MaxY, -1);
        }

        /// <summary>Works out the cells in a box whose centres the change holds: for a grid, those of its entry <paramref name="entry"/> alone.</summary>
        private static void EachCellIn(TerrainChange change, List<TerrainChange> meeting, float minX, float minY, float maxX, float maxY, int entry)
        {
            var paths = Terrain.Paths;
            var c0 = paths.ColumnOf(minX);
            var c1 = paths.ColumnOf(maxX);
            var r0 = paths.RowOf(minY);
            var r1 = paths.RowOf(maxY);
            for (var row = r0; row <= r1; row++)
            {
                var y = paths.CentreY(row);
                for (var column = c0; column <= c1; column++)
                {
                    var x = paths.CentreX(column);
                    if (entry >= 0 ? change.Index(x, y) != entry : !change.Contains(x, y))
                    {
                        continue;
                    }

                    var key = row * paths.Columns + column;
                    var now = paths.Flags(x, y);
                    if (!cellsBefore.TryGetValue(key, out var flags))
                    {
                        flags = now;
                        cellsBefore[key] = now;
                    }

                    var touched = false;
                    for (var k = 0; k < meeting.Count; k++)
                    {
                        var other = meeting[k];
                        if (other.Contains(x, y))
                        {
                            var kinds = other.ValueAt(x, y);
                            flags = other.On ? flags | kinds : flags & ~kinds;
                            touched = true;
                        }
                    }

                    if (!touched)
                    {
                        cellsBefore.Remove(key);
                    }

                    for (var kind = 1; kind <= 8; kind *= 2)
                    {
                        if (((now ^ flags) & kind) != 0)
                        {
                            Terrain.World.SetPathing(x, y, kind, (flags & kind) != 0);
                        }
                    }

                    paths.Store(column, row, flags);
                }
            }
        }

        /// <summary>Works out every corner a tile change holds, as cells are, after the change was made or ended; a corner already showing its tile is left as it is.</summary>
        private static void EachCorner(TerrainChange change)
        {
            var grid = Terrain.Grid;
            Corners(change.MinX, change.MaxX, grid.Left, grid.Columns, out var i0, out var i1);
            Corners(change.MinY, change.MaxY, grid.Bottom, grid.Rows, out var j0, out var j1);
            var meeting = Meeting(change);
            for (var j = j0; j <= j1; j++)
            {
                var y = grid.Bottom + j * TileSize;
                for (var i = i0; i <= i1; i++)
                {
                    var x = grid.Left + i * TileSize;
                    if (!change.Contains(x, y))
                    {
                        continue;
                    }

                    var key = j * grid.Columns + i;
                    var now = Terrain.World.TileAt(x, y);
                    if (!tilesBefore.TryGetValue(key, out var tile))
                    {
                        tile = now;
                        tilesBefore[key] = now;
                        variationsBefore[key] = Terrain.World.VariationAt(x, y);
                    }

                    var variation = variationsBefore[key];
                    var touched = false;
                    for (var k = 0; k < meeting.Count; k++)
                    {
                        var other = meeting[k];
                        if (other.Contains(x, y))
                        {
                            tile = other.ValueAt(x, y);
                            variation = -1;
                            touched = true;
                        }
                    }

                    if (!touched)
                    {
                        tilesBefore.Remove(key);
                        variationsBefore.Remove(key);
                    }

                    if (tile != now)
                    {
                        Terrain.World.PaintTile(x, y, tile, variation);
                    }
                }
            }
        }

        /// <summary>The changes held of a change's kind whose boxes meet its box, oldest first: the only ones that can hold its cells or corners, so many small changes, as procgen makes in steps, stay quick.</summary>
        private static List<TerrainChange> Meeting(TerrainChange change)
        {
            var meeting = new List<TerrainChange>();
            for (var k = 0; k < held.Count; k++)
            {
                var other = held[k];
                if (other.Kind == change.Kind && other.MinX <= change.MaxX && other.MaxX >= change.MinX && other.MinY <= change.MaxY && other.MaxY >= change.MinY)
                {
                    meeting.Add(other);
                }
            }

            return meeting;
        }

        /// <summary>Adds or takes off a blight change's blight over its circle or rect.</summary>
        private static void Blight(TerrainChange change, bool on)
        {
            if (change.Radius < 0f)
            {
                // The game's SetBlightRect changes the 128 tiles whose centre lies inside the rect, so a rect smaller than that, or
                // with its edges short of a centre, changed nothing (seen 12-13): ask for every tile the rect touches, edges out to the tile lines.
                var grid = Terrain.Grid;
                var minX = grid.Left + (float)Math.Floor((change.MinX - grid.Left) / 128f) * 128f;
                var minY = grid.Bottom + (float)Math.Floor((change.MinY - grid.Bottom) / 128f) * 128f;
                var maxX = grid.Left + (float)Math.Ceiling((change.MaxX - grid.Left) / 128f) * 128f;
                var maxY = grid.Bottom + (float)Math.Ceiling((change.MaxY - grid.Bottom) / 128f) * 128f;
                Terrain.World.Blight(minX, minY, maxX, maxY, on);
            }
            else
            {
                Terrain.World.Blight(change.X, change.Y, change.Radius, on);
            }
        }

        /// <summary>Tints the water by a packed colour.</summary>
        private static void Tint(int packed)
        {
            Terrain.World.TintWater((packed >> 24) & 255, (packed >> 16) & 255, (packed >> 8) & 255, packed & 255);
        }
    }
}
