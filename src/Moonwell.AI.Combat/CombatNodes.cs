using static Moonwell.AI.Nodes;

namespace Moonwell.AI.Combat
{
    /// <summary>
    /// The combat nodes a lane walker's tree is built of, for a map's own tree too: <c>using static
    /// Moonwell.AI.Combat.CombatNodes;</c>. <c>Fight</c>, <c>PullBack</c> and <c>WalkLane</c> each make a new node of a
    /// fighter, which the fighter's own brain runs; <c>KeepPlace</c> and <c>Lead</c> each make one of a squad.
    /// </summary>
    public static class CombatNodes
    {
        /// <summary>
        /// Fights the fighter's target, read at every pass: casts the first of its spells whose aim has someone, whose
        /// condition holds and that is ready, Running while the unit carries the cast out, as <c>Cast</c> watches it, and
        /// wakes the brain when the cast ends, as the game then leaves the unit idle; then it goes back to attacking the
        /// target. A spell the game refuses gives way to the next, and the attack the unit carries out is left alone. A
        /// target whose attack the game refuses, or that the unit left alive, idle after the attack, is set aside for 3 s
        /// and the next best fought. Failed with no target left, and for a dead or removed unit. Put it under
        /// <c>When(fighter.Meets, ...)</c>, whose check picks the target.
        /// </summary>
        public static Node Fight(Fighter fighter)
        {
            return new FightNode(fighter);
        }

        /// <summary>
        /// Pulls the fighter back with move orders, which never fight on the way: to its PullBack's <c>To</c>, else back
        /// along its route point by point to the start, from the start of the stretch between two points nearest the unit,
        /// the earlier of two equally near, else to where its fight started. There, as near as it gets, or with nowhere to
        /// go, it stands on hold position. Running while the unit lives; Failed for a dead or removed unit and a refused
        /// order. Put it under <c>When(fighter.ShouldPullBack, ...)</c>, which holds until the unit is there.
        /// </summary>
        public static Node PullBack(Fighter fighter)
        {
            return new PullBackNode(fighter);
        }

        /// <summary>
        /// Walks the fighter's route as <c>FollowRoute</c> does, with move orders, taking it up at the end of the stretch
        /// between two points nearest the unit, so after a fight it goes on from where it is. With no route, it walks back to
        /// where its last fight started, then fails, as there is nothing to walk. A fighter it is made for keeps the spot
        /// where its fight started until it is back, on its route or at the spot; one in a tree with no WalkLane forgets it
        /// when the fight is over.
        /// </summary>
        public static Node WalkLane(Fighter fighter)
        {
            fighter.walksBack = true;
            return Select(
                When(fighter.ReturnsToSpot, MoveTo(() => fighter.spotX, () => fighter.spotY)),
                FollowRoute(() => fighter.Route));
        }

        /// <summary>
        /// Walks the unit with a squad it is a member of, in the tree of its own brain: to its spot when the squad stands, and
        /// when it marches from spot to spot, waiting in each for those behind. Succeeded, with no order, once within 64 of
        /// its spot around the squad's place, and Running until then. Failed for a unit that is dead, removed or no member, a
        /// squad with no place, a refused order, or a unit idle short of where it goes just after the order, as
        /// <c>MoveTo</c>, which the squad then doesn't wait for. Every member's brain needs it: one that doesn't walk holds
        /// the march up.
        /// </summary>
        /// <param name="squad">The squad, whose <c>Stand</c> or <c>March</c> gives the place.</param>
        /// <param name="order">The order on the way: <c>Orders.Attack</c> is an attack-move.</param>
        public static Node KeepPlace(Squad squad, string order = Orders.Move)
        {
            return new KeepPlaceNode(squad, order);
        }

        /// <summary>
        /// Orders all of a squad's members at each pass, as its <c>Order</c> does, in the tree of any brain, a player's or the
        /// game's too: Running until the squad has arrived, then Succeeded. Failed with no place, or no living member outside
        /// a transport. It is for members with no brain of their own that orders them.
        /// </summary>
        /// <param name="squad">The squad, whose <c>Stand</c> or <c>March</c> gives the place.</param>
        /// <param name="order">The order on the way: <c>Orders.Attack</c> is an attack-move.</param>
        public static Node Lead(Squad squad, string order = Orders.Move)
        {
            return new LeadNode(squad, order);
        }
    }
}
