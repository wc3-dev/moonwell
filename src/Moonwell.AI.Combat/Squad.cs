using System;
using System.Collections.Generic;

namespace Moonwell.AI.Combat
{
    /// <summary>
    /// Units that stand and march together: <c>Stand</c> gives each its own spot around a place, and <c>March</c> also keeps
    /// them together on the way. On a march each member walks to its spot around a point ahead of the squad, which moves on
    /// by <c>Step</c> once the member farthest from its spot is within half of it: the fast wait in their spots, and the
    /// slowest goes on without a stop. The faster have the spots in front, so none waits in a slower one's way, and the spots
    /// turn with the way. No move speed is changed. Once that farthest member has come no nearer for 3 s, as one
    /// jammed or in a fight, the point moves on all the same. A squad gives no orders by itself: call <c>Order</c> about every
    /// 0.25 s, or put <c>Lead</c> in the tree of a brain that orders them all, or <c>KeepPlace</c> in that of each member's
    /// own brain.
    /// </summary>
    public sealed class Squad
    {
        /// <summary>The rings of spots around the place, at most.</summary>
        private const int Rings = 16;

        /// <summary>The seconds between two checks of the members, at least: 0.1, so a brain on each member doesn't go through them all at each of its thinks.</summary>
        private const float CheckEvery = 0.1f;

        /// <summary>How near a place is the same place, squared: 32, as a brain's orders count it.</summary>
        private const float SamePlace = 32f * 32f;

        /// <summary>The seconds before a member stuck at the end of the way is tried again: 2.</summary>
        private const float TryAgainAfter = 2f;

        /// <summary>The seconds with the farthest member no nearer after which the point ahead moves on all the same: 3.</summary>
        private const float StallAfter = 3f;

        /// <summary>The least a step counts as.</summary>
        private const float LeastStep = 128f;

        /// <summary>How far apart the points on the way to a spot are asked whether they fit, at most: 32, the game's cell.</summary>
        private const float Cell = 32f;

        /// <summary>The members, in the order added.</summary>
        private readonly List<SquadMember> members = new List<SquadMember>();

        /// <summary>Each member by its unit, to look one up; never gone through.</summary>
        private readonly Dictionary<Unit, SquadMember> byUnit = new Dictionary<Unit, SquadMember>();

        /// <summary>The points of the way, from the squad's centre at its start to the place.</summary>
        private readonly List<Vector2> path = new List<Vector2>();

        /// <summary>The route of the march; null when they go straight.</summary>
        private Route? route;

        /// <summary>The place the spots are around.</summary>
        private Vector2 place;

        /// <summary>How near the place is among the spots, squared: the farthest spot's distance from the place and 64.</summary>
        private float near;

        /// <summary>Whether they march; false while they stand.</summary>
        private bool marching;

        /// <summary>The way the march's last part goes, of length 1, which the spots around the place are laid out for.</summary>
        private Vector2 heading;

        /// <summary>The way the part of the path the point ahead is on goes, of length 1.</summary>
        private Vector2 facing;

        /// <summary>The length of the path; 0 when they stand.</summary>
        private float length;

        /// <summary>How far along the path the point ahead is.</summary>
        private float gone;

        /// <summary>The point ahead.</summary>
        private Vector2 ahead;

        /// <summary>How far the farthest member was from its spot when leastAt was set.</summary>
        private float least;

        /// <summary>The game's seconds when the farthest member last came nearer by 32, or the point ahead moved.</summary>
        private float leastAt;

        /// <summary>The game's seconds at the last check; below 0 to check anew.</summary>
        private float checkedAt = -1f;

        /// <summary>A squad of the units given, with no place yet.</summary>
        public Squad(params Unit[] units)
        {
            foreach (var unit in units)
            {
                Add(unit);
            }
        }

        /// <summary>The distance between two spots side by side: 176, the default, so a footman or a knight can walk between two that stand. It counts from the next Stand or March to another place.</summary>
        [LocalSafe]
        public float Spacing { get; set; } = 176f;

        /// <summary>How far the point ahead of a march moves on at a time: 400, the default, so a member gets an order for each 400 of the way. A longer step gives fewer orders and lets the squad spread more. Below 128 counts as 128.</summary>
        [LocalSafe]
        public float Step { get; set; } = 400f;

        /// <summary>Whether a unit can walk at a point, as <c>Terrain.IsWalkable</c>: asked at most each 32 from the place to each spot, and on a march from the point ahead, so no spot is beyond a wall or cliff. Null, the default, takes every spot.</summary>
        [LocalSafe]
        public Func<Vector2, bool>? Fits { get; set; }

        /// <summary>How many members it has, the dead too.</summary>
        [LocalSafe]
        public int Count => members.Count;

        /// <summary>Whether it has a place, which the first Stand or March gives it.</summary>
        [LocalSafe]
        public bool HasPlace { get; private set; }

        /// <summary>Whether the point ahead is at the place, and every living member that is not in a transport is within 64 of its spot, or as near as it gets; false with no place, or no such member.</summary>
        [LocalSafe]
        public bool Arrived
        {
            get
            {
                if (!HasPlace || !IsLast)
                {
                    return false;
                }

                var any = false;
                for (var i = 0; i < members.Count; i++)
                {
                    var member = members[i];
                    if (!Counts(member))
                    {
                        continue;
                    }

                    if (!member.HasSpot || (!member.Stuck && !IsAt(member)))
                    {
                        return false;
                    }

                    any = true;
                }

                return any;
            }
        }

        /// <summary>Whether the point ahead is at the place, as it always is for a squad that stands.</summary>
        internal bool IsLast => gone >= length;

        /// <summary>Adds a unit; with a place already, it gets the first free spot. One it already has is left as it is.</summary>
        public void Add(Unit unit)
        {
            if (byUnit.ContainsKey(unit))
            {
                return;
            }

            var member = new SquadMember(unit);
            members.Add(member);
            byUnit[unit] = member;
            checkedAt = -1f;
        }

        /// <summary>Takes a unit out, so the others no longer wait for it; they keep their spots. False when it is no member.</summary>
        public bool Remove(Unit unit)
        {
            if (!byUnit.TryGetValue(unit, out var member))
            {
                return false;
            }

            byUnit.Remove(unit);
            members.Remove(member);
            checkedAt = -1f;
            return true;
        }

        /// <summary>Whether a unit is a member.</summary>
        [LocalSafe]
        public bool Contains(Unit unit)
        {
            return byUnit.ContainsKey(unit);
        }

        /// <summary>The spot a member has around the place; null for no member, or one with no spot yet.</summary>
        [LocalSafe]
        public Vector2? SpotOf(Unit unit)
        {
            if (byUnit.TryGetValue(unit, out var member) && member.HasSpot)
            {
                return member.Spot;
            }

            return null;
        }

        /// <summary>
        /// Gives each living member a spot of its own around a place, for them to go straight to and stand at: the place
        /// itself, then rings around it, <c>Spacing</c> apart. A member less than half of that from a spot keeps it, and the
        /// others get theirs by where they are among them, so their ways don't cross. With no spot left, past 16 rings, a
        /// member gets the place itself. Standing already at a place within 32 of it, it changes nothing, so it can be called
        /// at every think.
        /// </summary>
        public void Stand(float x, float y)
        {
            Go(x, y, null, false);
        }

        /// <summary>
        /// Marches straight to a place, to spots around it: the faster members' in front, and among those of one speed each by
        /// where the member is in the squad now. For a way round walls, give the route. Marching already to a place within 32 of it, it changes nothing,
        /// so it can be called at every think.
        /// </summary>
        public void March(float x, float y)
        {
            Go(x, y, null, true);
        }

        /// <summary>
        /// Marches along a route, <c>unit.FindPath(x, y)</c> or a procgen road, to spots around its end, taking it up at the
        /// point after the one nearest the squad's centre. With <c>Fits</c> set, a spot on the way that can't be walked to
        /// straight from the route is moved in toward it, as in a narrow pass. Marching it already, it changes nothing.
        /// </summary>
        /// <exception cref="ArgumentException">The route has no points.</exception>
        public void March(Route route)
        {
            var points = route.Points;
            if (points.Count == 0)
            {
                throw new ArgumentException("the route has no points", nameof(route));
            }

            var end = points[points.Count - 1];
            Go(end.X, end.Y, route, true);
        }

        /// <summary>
        /// Gives the members the orders they are due, for units with no brain that orders them: <c>Every(0.25f, () =&gt;
        /// squad.Order())</c>, or a player brain's Think. A member gets one only when where it goes changes, and one more when
        /// it is found idle short of it; idle again within 32 of where it stood then, it is as near as it gets, and no one
        /// waits for it until it moves. Once the point ahead is at the place, one farther out than the spots is tried again
        /// every 2 s. Any other order a member carries out is left alone until then. The dead, and those in or boarding a
        /// transport, get none. <c>Orders.Attack</c> is an attack-move.
        /// </summary>
        public void Order(string order = Orders.Move)
        {
            Check();
            if (!HasPlace)
            {
                return;
            }

            // Going backwards, so a member a map takes out in an order's reaction doesn't upset it.
            for (var i = members.Count - 1; i >= 0; i--)
            {
                if (i < members.Count && Counts(members[i]) && members[i].HasSpot)
                {
                    Send(members[i], order);
                }
            }
        }

        /// <summary>The member of a unit; null for none.</summary>
        internal SquadMember? Of(Unit unit)
        {
            return byUnit.TryGetValue(unit, out var member) ? member : null;
        }

        /// <summary>Whether a member is waited for and ordered: alive, and neither in a transport nor on its way in.</summary>
        internal static bool Counts(SquadMember member)
        {
            var unit = member.Unit;
            return unit.IsAlive && unit.Transport == null && !unit.IsBoarding;
        }

        /// <summary>Whether any member counts.</summary>
        internal bool HasAny()
        {
            for (var i = 0; i < members.Count; i++)
            {
                if (Counts(members[i]))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Whether a member is within 64 of where it goes now.</summary>
        internal static bool IsAt(SquadMember member)
        {
            return Squared(member.Goes, member.Unit) <= Fighter.Reached;
        }

        /// <summary>Notes that a member is as near where it goes as it gets, until it moves more than 32, is there, or goes elsewhere.</summary>
        internal static void SetStuck(SquadMember member)
        {
            if (!member.Stuck)
            {
                member.Stuck = true;
                member.StuckAt = new Vector2(member.Unit.X, member.Unit.Y);
                member.StuckTime = Game.Time;
            }
        }

        /// <summary>Whether a stuck member is due one more try, every 2 s once the point ahead is at the place: only one farther out than the spots, as one jammed among them stays where it is.</summary>
        internal bool TriesAgain(SquadMember member)
        {
            if (!member.Stuck || !IsLast || Game.Time - member.StuckTime < TryAgainAfter || Squared(place, member.Unit) <= near)
            {
                return false;
            }

            member.StuckTime = Game.Time;
            return true;
        }

        /// <summary>
        /// Goes through the members, at most every 0.1 s: drops those gone from the game, gives one with no spot (added, or
        /// revived) the first free one, and moves the point ahead on once the farthest is within half a step of where it
        /// goes, or has come no nearer for 3 s. A member as near as it gets is not waited for.
        /// </summary>
        internal void Check()
        {
            var now = Game.Time;
            if (!HasPlace || (checkedAt >= 0f && now - checkedAt < CheckEvery))
            {
                return;
            }

            checkedAt = now;
            var farthest = 0f;
            for (var i = members.Count - 1; i >= 0; i--)
            {
                var member = members[i];
                if (member.Unit.IsGone)
                {
                    byUnit.Remove(member.Unit);
                    members.RemoveAt(i);
                    continue;
                }

                if (!Counts(member))
                {
                    continue;
                }

                if (!member.HasSpot)
                {
                    TakeFree(member);
                }

                if (member.Stuck && (Squared(member.StuckAt, member.Unit) > SamePlace || IsAt(member)))
                {
                    member.Stuck = false;
                }

                if (!member.Stuck)
                {
                    farthest = Math.Max(farthest, (float)Math.Sqrt(Squared(member.Goes, member.Unit)));
                }
            }

            if (IsLast)
            {
                return;
            }

            if (farthest < least - 32f)
            {
                least = farthest;
                leastAt = now;
            }

            if (farthest <= Math.Max(LeastStep, Step) / 2f || now - leastAt >= StallAfter)
            {
                MoveOn();
            }
        }

        /// <summary>Takes a new place, unless it is the one they stand at or march to already, and gives every living member its spot.</summary>
        private void Go(float x, float y, Route? along, bool march)
        {
            var to = new Vector2(x, y);
            if (HasPlace && march == marching && along == route && to.DistanceSquaredTo(place) <= SamePlace)
            {
                return;
            }

            HasPlace = true;
            place = to;
            route = along;
            marching = march;
            checkedAt = -1f;
            GiveSpots();
        }

        /// <summary>
        /// Gives the spots around the place to the living members, and starts the way there. Standing, a member less than
        /// half the spacing from a spot keeps it. On a march the slowest get the spots at the back, so one that is faster
        /// never stands in a slower one's way. Among those of one speed, all when they stand, each spot goes to the member
        /// nearest it with their centre put on the spots', and then two swap where that shortens their ways, as squares.
        /// </summary>
        private void GiveSpots()
        {
            var left = new List<SquadMember>();
            for (var i = 0; i < members.Count; i++)
            {
                members[i].Clear();
                if (members[i].Unit.IsAlive)
                {
                    left.Add(members[i]);
                }
            }

            LayPath(CentreOf(left));
            var spots = Spots(left.Count);
            var farthest = 0f;
            for (var i = 0; i < spots.Count; i++)
            {
                farthest = Math.Max(farthest, spots[i].DistanceTo(place));
            }

            near = (farthest + 64f) * (farthest + 64f);
            if (!marching)
            {
                KeepSpots(left, spots);
            }
            else
            {
                SortByWay(spots);
                SortBySpeed(left);
            }

            var first = 0;
            while (first < spots.Count)
            {
                var past = first + 1;
                while (past < spots.Count && (!marching || SameSpeed(left[first], left[past])))
                {
                    past++;
                }

                GiveAmong(left.GetRange(first, past - first), spots.GetRange(first, past - first));
                first = past;
            }

            for (var i = spots.Count; i < left.Count; i++)
            {
                Take(left[i], place);
            }

            MoveOn();
        }

        /// <summary>Gives as many members the spots, by where they are among them.</summary>
        private void GiveAmong(List<SquadMember> some, List<Vector2> spots)
        {
            var from = CentreOf(some);
            var sumX = 0f;
            var sumY = 0f;
            for (var i = 0; i < spots.Count; i++)
            {
                sumX += spots[i].X;
                sumY += spots[i].Y;
            }

            var shiftX = from.X - sumX / spots.Count;
            var shiftY = from.Y - sumY / spots.Count;
            var given = new List<SquadMember>();
            for (var i = 0; i < spots.Count; i++)
            {
                var best = Nearest(some, new Vector2(spots[i].X + shiftX, spots[i].Y + shiftY));
                Take(some[best], spots[i]);
                given.Add(some[best]);
                some.RemoveAt(best);
            }

            Swap(given);
        }

        /// <summary>Sorts the spots along the way of the march's last part, the one at the back first; equals keep their order.</summary>
        private void SortByWay(List<Vector2> spots)
        {
            for (var i = 1; i < spots.Count; i++)
            {
                var spot = spots[i];
                var at = i;
                while (at > 0 && spot.Dot(heading) < spots[at - 1].Dot(heading) - 1f)
                {
                    spots[at] = spots[at - 1];
                    at--;
                }

                spots[at] = spot;
            }
        }

        /// <summary>Reads the members' move speeds and sorts them, the slowest first; equals keep their order.</summary>
        private static void SortBySpeed(List<SquadMember> some)
        {
            for (var i = 0; i < some.Count; i++)
            {
                some[i].Speed = Runtime.World.MoveSpeedOf(some[i].Unit.Handle);
            }

            for (var i = 1; i < some.Count; i++)
            {
                var member = some[i];
                var at = i;
                while (at > 0 && member.Speed < some[at - 1].Speed)
                {
                    some[at] = some[at - 1];
                    at--;
                }

                some[at] = member;
            }
        }

        /// <summary>Whether two members' move speeds are within 1 of each other.</summary>
        private static bool SameSpeed(SquadMember one, SquadMember other)
        {
            return Math.Abs(one.Speed - other.Speed) < 1f;
        }

        /// <summary>The middle of the members' places; the squad's place for none.</summary>
        private Vector2 CentreOf(List<SquadMember> some)
        {
            if (some.Count == 0)
            {
                return place;
            }

            var sumX = 0f;
            var sumY = 0f;
            for (var i = 0; i < some.Count; i++)
            {
                sumX += some[i].Unit.X;
                sumY += some[i].Unit.Y;
            }

            return new Vector2(sumX / some.Count, sumY / some.Count);
        }

        /// <summary>Gives each spot with a member less than half the spacing from it to the nearest, taking both out of the lists.</summary>
        private void KeepSpots(List<SquadMember> left, List<Vector2> spots)
        {
            var i = 0;
            while (i < spots.Count)
            {
                var best = Nearest(left, spots[i]);
                if (Squared(spots[i], left[best].Unit) < Spacing * Spacing / 4f)
                {
                    Take(left[best], spots[i]);
                    left.RemoveAt(best);
                    spots.RemoveAt(i);
                }
                else
                {
                    i++;
                }
            }
        }

        /// <summary>The index of the member nearest a point, the first among equals.</summary>
        private static int Nearest(List<SquadMember> some, Vector2 point)
        {
            var nearest = 0;
            var best = float.MaxValue;
            for (var i = 0; i < some.Count; i++)
            {
                var distance = Squared(point, some[i].Unit);
                if (distance < best)
                {
                    best = distance;
                    nearest = i;
                }
            }

            return nearest;
        }

        /// <summary>Swaps two members' spots wherever that makes the squares of their ways sum to less, in ten rounds at most.</summary>
        private static void Swap(List<SquadMember> given)
        {
            var swapped = true;
            for (var round = 0; round < 10 && swapped; round++)
            {
                swapped = false;
                for (var i = 0; i < given.Count; i++)
                {
                    for (var j = 0; j < i; j++)
                    {
                        var one = given[i];
                        var other = given[j];
                        var now = Squared(one.Spot, one.Unit) + Squared(other.Spot, other.Unit);
                        var then = Squared(other.Spot, one.Unit) + Squared(one.Spot, other.Unit);

                        // Some units less, so a float's rounding of two equal sums swaps nothing.
                        if (then < now - 64f)
                        {
                            var spot = one.Spot;
                            one.Spot = other.Spot;
                            other.Spot = spot;
                            swapped = true;
                        }
                    }
                }
            }
        }

        /// <summary>Lays the way: none for a squad that stands; on a march from the squad's centre straight to the place, or along the route from the point after the one nearest the centre.</summary>
        private void LayPath(Vector2 centre)
        {
            path.Clear();
            path.Add(centre);
            length = 0f;
            gone = 0f;
            heading = new Vector2(1f, 0f);
            facing = heading;
            if (!marching)
            {
                return;
            }

            if (route == null)
            {
                path.Add(place);
            }
            else
            {
                var points = route.Points;
                var next = 0;
                var best = float.MaxValue;
                for (var i = 0; i < points.Count; i++)
                {
                    var distance = points[i].DistanceSquaredTo(centre);
                    if (distance < best)
                    {
                        best = distance;
                        next = Math.Min(i + 1, points.Count - 1);
                    }
                }

                for (var i = next; i < points.Count; i++)
                {
                    path.Add(points[i]);
                }
            }

            for (var i = 1; i < path.Count; i++)
            {
                var part = path[i - 1].DistanceTo(path[i]);
                length += part;
                if (part > 1f)
                {
                    heading = path[i - 1].DirectionTo(path[i]);
                }
            }
        }

        /// <summary>Moves the point ahead on by a step, at most to the place, and where each member goes with it.</summary>
        private void MoveOn()
        {
            gone = Math.Min(length, gone + Math.Max(LeastStep, Step));
            ahead = IsLast ? place : Along(gone);
            least = float.MaxValue;
            leastAt = Game.Time;
            for (var i = 0; i < members.Count; i++)
            {
                if (members[i].HasSpot)
                {
                    SetGoes(members[i]);
                }
            }
        }

        /// <summary>The point so far along the path, with facing set to the way its part goes.</summary>
        private Vector2 Along(float distance)
        {
            var left = distance;
            for (var i = 1; i < path.Count; i++)
            {
                var part = path[i - 1].DistanceTo(path[i]);
                if (left < part)
                {
                    facing = path[i - 1].DirectionTo(path[i]);
                    return Between(path[i - 1], path[i], left / part);
                }

                left -= part;
            }

            return place;
        }

        /// <summary>Sets where a member goes: its spot, or on the way its spot around the point ahead, turned from the last part's way to this one's and moved in toward the point as far as all between fits.</summary>
        private void SetGoes(SquadMember member)
        {
            member.Stuck = false;
            if (IsLast)
            {
                member.Goes = member.Spot;
                return;
            }

            var cos = heading.Dot(facing);
            var sin = heading.X * facing.Y - heading.Y * facing.X;
            var x = member.Spot.X - place.X;
            var y = member.Spot.Y - place.Y;
            member.Goes = LastFit(ahead, new Vector2(ahead.X + x * cos - y * sin, ahead.Y + x * sin + y * cos), out _);
        }

        /// <summary>The farthest point on the line from one point to another up to which every point asked fits, the first itself not asked unless it is both; reached says whether it is the other.</summary>
        private Vector2 LastFit(Vector2 from, Vector2 to, out bool reached)
        {
            reached = true;
            if (Fits == null)
            {
                return to;
            }

            var parts = (int)(from.DistanceTo(to) / Cell) + 1;
            var last = from;
            for (var i = 1; i <= parts; i++)
            {
                var point = Between(from, to, (float)i / parts);
                if (!Fits(point))
                {
                    reached = false;
                    return last;
                }

                last = point;
            }

            return to;
        }

        /// <summary>The point a share of the way from one to another.</summary>
        private static Vector2 Between(Vector2 from, Vector2 to, float share)
        {
            return new Vector2(from.X + (to.X - from.X) * share, from.Y + (to.Y - from.Y) * share);
        }

        /// <summary>Gives a member the first spot no other has, or the place itself.</summary>
        private void TakeFree(SquadMember member)
        {
            member.Clear();
            var free = place;
            var spots = Spots(members.Count);
            for (var i = 0; i < spots.Count; i++)
            {
                if (IsFree(spots[i]))
                {
                    free = spots[i];
                    break;
                }
            }

            Take(member, free);
            SetGoes(member);
        }

        /// <summary>Whether no member has a spot.</summary>
        private bool IsFree(Vector2 spot)
        {
            for (var i = 0; i < members.Count; i++)
            {
                if (members[i].HasSpot && members[i].Spot.DistanceSquaredTo(spot) <= SamePlace)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Gives a member a spot.</summary>
        private static void Take(SquadMember member, Vector2 spot)
        {
            member.HasSpot = true;
            member.Spot = spot;
        }

        /// <summary>Up to that many spots that fit: the place, then rings around it, each spot the spacing from those beside it.</summary>
        private List<Vector2> Spots(int count)
        {
            var spots = new List<Vector2>();
            TryAdd(spots, 0, 0, count);

            // The six sides of a ring, from its corner at (ring, 0): the steps along the grid's two directions, (1, 0) and (1/2, sqrt(3)/2).
            var columns = new[] { -1, -1, 0, 1, 1, 0 };
            var rows = new[] { 1, 0, -1, -1, 0, 1 };
            for (var ring = 1; ring <= Rings && spots.Count < count; ring++)
            {
                var column = ring;
                var row = 0;
                for (var side = 0; side < 6; side++)
                {
                    for (var step = 0; step < ring; step++)
                    {
                        TryAdd(spots, column, row, count);
                        column += columns[side];
                        row += rows[side];
                    }
                }
            }

            return spots;
        }

        /// <summary>Adds a spot of the grid when more are asked for, and it and all between it and the place fit.</summary>
        private void TryAdd(List<Vector2> spots, int column, int row, int count)
        {
            if (spots.Count >= count)
            {
                return;
            }

            var spot = new Vector2(place.X + (column + row * 0.5f) * Spacing, place.Y + row * 0.8660254f * Spacing);
            LastFit(place, spot, out var reached);
            if (reached)
            {
                spots.Add(spot);
            }
        }

        /// <summary>Gives a member the order it is due, if any.</summary>
        private void Send(SquadMember member, string order)
        {
            if (IsAt(member))
            {
                return;
            }

            if (TriesAgain(member))
            {
                member.Sent = null;
            }

            var unit = member.Unit;
            var to = member.Goes;
            if (member.Sent == order && to.DistanceSquaredTo(member.SentTo) <= SamePlace)
            {
                if (unit.CurrentOrder != "")
                {
                    return;
                }

                // Idle short of it: one more try, unless it stands where the last one was given.
                var at = new Vector2(unit.X, unit.Y);
                if (member.Retried && at.DistanceSquaredTo(member.RetriedAt) <= SamePlace)
                {
                    SetStuck(member);
                    return;
                }

                member.Retried = true;
                member.RetriedAt = at;
            }
            else
            {
                member.Retried = false;
            }

            member.Sent = unit.OrderAt(order, to.X, to.Y) ? order : null;
            member.SentTo = to;
            if (member.Sent == null || unit.CurrentOrder == "")
            {
                SetStuck(member);
            }
        }

        /// <summary>The distance from a point to a unit, squared.</summary>
        private static float Squared(Vector2 point, Unit unit)
        {
            return point.DistanceSquaredTo(new Vector2(unit.X, unit.Y));
        }
    }
}
