using System;
using System.Collections.Generic;

namespace Moonwell.AI.Combat
{
    /// <summary>
    /// Units that stand and march together: <c>Stand</c> gives each its own spot around a place, and <c>March</c> also keeps
    /// them together on the way, so they arrive together. On a march a member that has less way left than the farthest
    /// behind, by more than <c>Ahead</c>, stops until it is ahead by no more than half of it, so the squad keeps its slowest
    /// member's pace; the farthest behind never stops, and no move speed is changed. It gives no orders by itself: call
    /// <c>Order</c> about every 0.25 s, or put <c>Lead</c> in the tree of a brain that orders them all, or <c>KeepPlace</c>
    /// in the tree of each member's own brain.
    /// </summary>
    public sealed class Squad
    {
        /// <summary>The rings of spots around the place, at most.</summary>
        private const int Rings = 16;

        /// <summary>The seconds between two counts of the members' ways, at least: 0.1, so a brain on each member doesn't count them all at each of its thinks.</summary>
        private const float CountEvery = 0.1f;

        /// <summary>How near a place is the same place, squared: 32, as a brain's orders count it.</summary>
        private const float SamePlace = 32f * 32f;

        /// <summary>The seconds before a member stuck on the way is tried again: 2.</summary>
        private const float TryAgainAfter = 2f;

        /// <summary>The members, in the order added.</summary>
        private readonly List<SquadMember> members = new List<SquadMember>();

        /// <summary>Each member by its unit, to look one up; never gone through.</summary>
        private readonly Dictionary<Unit, SquadMember> byUnit = new Dictionary<Unit, SquadMember>();

        /// <summary>The length of the route from each of its points to its end.</summary>
        private readonly List<float> lengths = new List<float>();

        /// <summary>The route of the march; null when they go straight to their spots.</summary>
        private Route? route;

        /// <summary>The place the spots are around.</summary>
        private Vector2 place;

        /// <summary>How near a point of the route a member goes on to the next, squared: the farthest spot's distance from the place and 64.</summary>
        private float near;

        /// <summary>Whether they march; false while they stand.</summary>
        private bool marching;

        /// <summary>The game's seconds when the members' ways were last counted; below 0 to count them anew.</summary>
        private float countedAt = -1f;

        /// <summary>A squad of the units given, with no place yet.</summary>
        public Squad(params Unit[] units)
        {
            foreach (var unit in units)
            {
                Add(unit);
            }
        }

        /// <summary>The distance between two spots side by side: 128, the default. It counts from the next Stand or March to another place.</summary>
        [LocalSafe]
        public float Spacing { get; set; } = 128f;

        /// <summary>How much less way a marching member may have left than the farthest behind before it stops for it: 200, the default. 0 or less never stops one.</summary>
        [LocalSafe]
        public float Ahead { get; set; } = 200f;

        /// <summary>Whether a spot can be used, asked as the spots are given: <c>Terrain.IsWalkable</c> leaves out ground that can't be walked on. Null, the default, takes every spot.</summary>
        [LocalSafe]
        public Func<Vector2, bool>? Fits { get; set; }

        /// <summary>How many members it has, the dead too.</summary>
        [LocalSafe]
        public int Count => members.Count;

        /// <summary>Whether it has a place, which the first Stand or March gives it.</summary>
        [LocalSafe]
        public bool HasPlace { get; private set; }

        /// <summary>Whether every living member that is not in a transport is within 64 of its spot, or as near as it gets; false with no place, or no such member.</summary>
        [LocalSafe]
        public bool Arrived
        {
            get
            {
                if (!HasPlace)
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

                    if (!member.HasSpot || (!member.Stuck && !IsThere(member)))
                    {
                        return false;
                    }

                    any = true;
                }

                return any;
            }
        }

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
            countedAt = -1f;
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
            countedAt = -1f;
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
        /// itself, then rings around it, <c>Spacing</c> apart. Each spot that <c>Fits</c> takes goes to the member nearest
        /// it, so one standing at the place stays there. A member left with no spot, past 16 rings, gets the place itself.
        /// Standing already at a place within 32 of it, it changes nothing, so it can be called at every think.
        /// </summary>
        public void Stand(float x, float y)
        {
            Go(x, y, null, false);
        }

        /// <summary>
        /// Marches to a place: each living member gets a spot around it as <c>Stand</c> gives them, but by where it is in the
        /// squad now, so they don't cross each other, and those ahead wait for those behind. How far each has left is counted
        /// in a straight line, so for a way that winds, give the route. Marching already to a place within 32 of it, it
        /// changes nothing, so it can be called at every think.
        /// </summary>
        public void March(float x, float y)
        {
            Go(x, y, null, true);
        }

        /// <summary>
        /// Marches along a route, <c>unit.FindPath(x, y)</c> or a procgen road, to spots around its end, how far each member
        /// has left counted along it. Each takes it up at the point after the one nearest it, and goes on to the next point
        /// once within the farthest spot's distance from the end, and 64 more. Marching it already, it changes nothing.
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
        /// squad.Order())</c>, or a player brain's Think. A member gets one only when where it goes changes, when it is to
        /// stop and when it goes on, and one more when it is found idle short of where it goes; idle again within 32 of where
        /// it stood then, it is as near as it gets, and no one waits for it until it moves; on the way, farther out than the
        /// spots, it is tried again every 2 s. Any other order a member carries out is left alone until then. The dead, and those in or boarding a transport, get none. <c>Orders.Attack</c> is an attack-move.
        /// </summary>
        public void Order(string order = Orders.Move)
        {
            CountWays();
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

        /// <summary>Whether a member is within 64 of its spot.</summary>
        internal static bool IsThere(SquadMember member)
        {
            return member.HasSpot && Squared(member.Spot, member.Unit) <= Fighter.Reached;
        }

        /// <summary>Where a member goes now: its route's next point, or its spot.</summary>
        internal Vector2 Heading(SquadMember member)
        {
            return route != null && member.Next < route.Points.Count - 1 ? route.Points[member.Next] : member.Spot;
        }

        /// <summary>Notes that a member is as near where it goes as it gets, until it moves more than 32 or is there.</summary>
        internal static void SetStuck(SquadMember member)
        {
            if (!member.Stuck)
            {
                member.Stuck = true;
                member.StuckAt = new Vector2(member.Unit.X, member.Unit.Y);
                member.StuckTime = Game.Time;
            }
        }

        /// <summary>Whether a stuck member is due one more try, every 2 s: only one farther out than the spots, as one jammed on the way, while one jammed among them stays where it is.</summary>
        internal bool TriesAgain(SquadMember member)
        {
            if (!member.Stuck || Game.Time - member.StuckTime < TryAgainAfter || Squared(place, member.Unit) <= near)
            {
                return false;
            }

            member.StuckTime = Game.Time;
            return true;
        }

        /// <summary>
        /// Counts how far each member has left and which of them wait, at most every 0.1 s: drops the members gone from the
        /// game, gives one with no spot (added, or revived) the first free one, and moves each on along the route. A member
        /// as near as it gets is not waited for.
        /// </summary>
        internal void CountWays()
        {
            var now = Game.Time;
            if (!HasPlace || (countedAt >= 0f && now - countedAt < CountEvery))
            {
                return;
            }

            countedAt = now;
            var most = 0f;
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

                if (member.Stuck && (Squared(member.StuckAt, member.Unit) > SamePlace || IsThere(member)))
                {
                    member.Stuck = false;
                }

                member.Left = Left(member);
                if (!member.Stuck && member.Left > most)
                {
                    most = member.Left;
                }
            }

            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                member.Waits = marching && Ahead > 0f && Counts(member)
                    && most - member.Left > (member.Waits ? Ahead / 2f : Ahead);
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
            countedAt = -1f;
            lengths.Clear();
            if (along != null)
            {
                var points = along.Points;
                for (var i = 0; i < points.Count; i++)
                {
                    lengths.Add(0f);
                }

                for (var i = points.Count - 2; i >= 0; i--)
                {
                    lengths[i] = lengths[i + 1] + (float)Math.Sqrt(points[i].DistanceSquaredTo(points[i + 1]));
                }
            }

            GiveSpots();
        }

        /// <summary>Gives each spot in turn to the living member nearest it: on a march, nearest with the squad's centre put on the place.</summary>
        private void GiveSpots()
        {
            var left = new List<SquadMember>();
            var sumX = 0f;
            var sumY = 0f;
            for (var i = 0; i < members.Count; i++)
            {
                var member = members[i];
                member.Clear();
                if (member.Unit.IsAlive)
                {
                    left.Add(member);
                    sumX += member.Unit.X;
                    sumY += member.Unit.Y;
                }
            }

            var shiftX = 0f;
            var shiftY = 0f;
            if (marching && left.Count > 0)
            {
                shiftX = place.X - sumX / left.Count;
                shiftY = place.Y - sumY / left.Count;
            }

            var farthest = 0f;
            var spots = Spots(left.Count);
            for (var i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                var best = 0;
                var bestDistance = float.MaxValue;
                for (var j = 0; j < left.Count; j++)
                {
                    var unit = left[j].Unit;
                    var distance = spot.DistanceSquaredTo(new Vector2(unit.X + shiftX, unit.Y + shiftY));
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        best = j;
                    }
                }

                Take(left[best], spot);
                left.RemoveAt(best);
                farthest = Math.Max(farthest, spot.DistanceSquaredTo(place));
            }

            for (var i = 0; i < left.Count; i++)
            {
                Take(left[i], place);
            }

            var reach = (float)Math.Sqrt(farthest) + 64f;
            near = reach * reach;
        }

        /// <summary>Gives a member the first spot no other has, or the place itself.</summary>
        private void TakeFree(SquadMember member)
        {
            member.Clear();
            var spots = Spots(members.Count);
            for (var i = 0; i < spots.Count; i++)
            {
                if (IsFree(spots[i]))
                {
                    Take(member, spots[i]);
                    return;
                }
            }

            Take(member, place);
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

        /// <summary>Gives a member a spot, and takes it up on the route after the point nearest it.</summary>
        private void Take(SquadMember member, Vector2 spot)
        {
            member.HasSpot = true;
            member.Spot = spot;
            if (route == null)
            {
                return;
            }

            var points = route.Points;
            var best = float.MaxValue;
            for (var i = 0; i < points.Count; i++)
            {
                var distance = Squared(points[i], member.Unit);
                if (distance < best)
                {
                    best = distance;
                    member.Next = Math.Min(i + 1, points.Count - 1);
                }
            }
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

        /// <summary>Adds a spot of the grid when more are asked for and it fits.</summary>
        private void TryAdd(List<Vector2> spots, int column, int row, int count)
        {
            if (spots.Count >= count)
            {
                return;
            }

            var spot = new Vector2(place.X + (column + row * 0.5f) * Spacing, place.Y + row * 0.8660254f * Spacing);
            if (Fits == null || Fits(spot))
            {
                spots.Add(spot);
            }
        }

        /// <summary>How far a member has left, first moving it on past the route's points it is near: to the next and on along the route, or straight to its spot.</summary>
        private float Left(SquadMember member)
        {
            if (route == null)
            {
                return (float)Math.Sqrt(Squared(member.Spot, member.Unit));
            }

            var points = route.Points;
            while (member.Next < points.Count - 1 && Squared(points[member.Next], member.Unit) <= near)
            {
                member.Next++;
            }

            return (float)Math.Sqrt(Squared(Heading(member), member.Unit)) + lengths[member.Next];
        }

        /// <summary>Stops a member that waits, once.</summary>
        private static void SendStop(SquadMember member)
        {
            if (member.Sent != Orders.Stop)
            {
                member.Sent = member.Unit.Order(Orders.Stop) ? Orders.Stop : null;
                member.Retried = false;
            }
        }

        /// <summary>Gives a member the order it is due, if any.</summary>
        private void Send(SquadMember member, string order)
        {
            var unit = member.Unit;
            if (IsThere(member))
            {
                return;
            }

            if (member.Waits)
            {
                SendStop(member);
                return;
            }

            if (TriesAgain(member))
            {
                member.Sent = null;
            }

            var to = Heading(member);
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
