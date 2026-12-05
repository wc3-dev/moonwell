using System;
using System.Collections.Generic;
using static Moonwell.AI.Nodes;

namespace Moonwell.AI.Combat
{
    /// <summary>
    /// <para>
    /// A ready unit brain that walks a route and fights what it meets, then goes on: <c>unit.Add(new LaneWalker(route) {
    /// Targets = { Target.Weakest }, Spells = { ... } })</c>. Its settings are its fighter's. It thinks every 0.25 s with
    /// full control, set in its OnAdded, so a map's own OnAdded changes them after <c>base.OnAdded()</c>. Its tree, from
    /// <c>Root</c>, is built at its first think: pull back while it should, else fight while it meets an enemy, else walk
    /// its route. A map inherits it and overrides <c>Root</c> for a tree of its own from the same nodes.
    /// </para>
    /// <para>
    /// With <c>ByAttackMove</c> it marches instead and leaves the fighting to the game: it gives the unit an attack-move to
    /// the next point ahead on its route with the later points queued after it, and the game walks the unit on and picks its
    /// targets. It has no full control, and <c>Targets</c>, <c>Spells</c>, <c>PullBack</c>, <c>MeetRange</c> and
    /// <c>Leash</c> do not apply. <c>Resend</c> sends units that stand idle on their way on again.
    /// </para>
    /// </summary>
    public class LaneWalker : UnitBrain
    {
        /// <summary>The brain's tree; null until its first think. Internal, not private, for the reason Scope gives.</summary>
        internal Tree? tree;

        /// <summary>The idle re-send the walker has joined; null for none.</summary>
        internal IdleResend? joined;

        /// <summary>Whether the walker was sent on again by its idle re-send.</summary>
        internal bool resent;

        /// <summary>The game time it was last sent on again at.</summary>
        internal float resentAt;

        /// <summary>A lane walker on a route; with none, it stands and fights where it is.</summary>
        public LaneWalker(Route? route = null)
        {
            Fighter = new Fighter(this) { Route = route };
        }

        /// <summary>The brain's fighter, whose settings the brain's are and whose target, counts and pulling back a map reads.</summary>
        [LocalSafe]
        public Fighter Fighter { get; }

        /// <summary>The route it walks, as the fighter's <c>Route</c>.</summary>
        [LocalSafe]
        public Route? Route
        {
            get { return Fighter.Route; }
            set { Fighter.Route = value; }
        }

        /// <summary>How far it meets enemies, as the fighter's <c>MeetRange</c>: 0, the default, takes the unit's acquisition range.</summary>
        [LocalSafe]
        public float MeetRange
        {
            get { return Fighter.MeetRange; }
            set { Fighter.MeetRange = value; }
        }

        /// <summary>How far from where its fight started an enemy is fought, as the fighter's <c>Leash</c>: 2,100, the default.</summary>
        [LocalSafe]
        public float Leash
        {
            get { return Fighter.Leash; }
            set { Fighter.Leash = value; }
        }

        /// <summary>Which units it fights, as the fighter's <c>Fights</c>: a unit it says false for is neither met nor counted. The default leaves out Neutral Passive's units; null takes every unit.</summary>
        [LocalSafe]
        public Func<Unit, bool>? Fights
        {
            get { return Fighter.Fights; }
            set { Fighter.Fights = value; }
        }

        /// <summary>The rules its target is picked by, the fighter's <c>Targets</c>; with none, the nearest.</summary>
        public List<Target> Targets => Fighter.Targets;

        /// <summary>The spells it casts while it fights, the fighter's <c>Spells</c>.</summary>
        public List<Spell> Spells => Fighter.Spells;

        /// <summary>When it pulls back and comes back, the fighter's <c>PullBack</c>, set in braces: <c>PullBack = { Below = 0.25f }</c>.</summary>
        [LocalSafe]
        public PullBack PullBack
        {
            get { return Fighter.PullBack; }
            set { Fighter.PullBack = value; }
        }

        /// <summary>
        /// Whether it marches by attack-move: at its first think it gives the unit an attack-move to the next point ahead on its
        /// route and queues the later points, as <c>CombatNodes.AttackMoveRoute</c> does, and the game walks the unit and picks
        /// its targets. False, the default, walks the route with move orders and picks targets itself. When true, <c>Targets</c>,
        /// <c>Spells</c>, <c>PullBack</c>, <c>MeetRange</c> and <c>Leash</c> do not apply, and the brain has no full control,
        /// which would answer the game's own picks with hold position. Set it before the brain is added to its unit.
        /// </summary>
        [LocalSafe]
        public bool ByAttackMove { get; set; }

        /// <summary>
        /// Sends the walker's unit on again when it stands idle, shared with every walker given the same instance; null, the
        /// default, sends nothing again. It applies only with <c>ByAttackMove</c>.
        /// </summary>
        [LocalSafe]
        public IdleResend? Resend { get; set; }

        /// <summary>Notes an attacker for the fighter, which wakes the brain when it is new; with <c>ByAttackMove</c> it does nothing. A map's own override calls <c>base.OnDamaged(damage)</c>.</summary>
        public override void OnDamaged(Damage damage)
        {
            if (!ByAttackMove)
            {
                Fighter.Hurt(damage);
            }
        }

        /// <summary>Thinks every 0.25 s, with full control of its unit unless it marches by attack-move.</summary>
        protected override void OnAdded()
        {
            ThinkEvery = 0.25f;
            FullControl = !ByAttackMove;
        }

        /// <summary>Builds the tree at the first think, then runs it. A walker that marches by attack-move joins its <c>Resend</c> at the first think that finds it set.</summary>
        protected override void Think()
        {
            if (ByAttackMove && joined != Resend)
            {
                joined?.Leave(this);
                joined = Resend;
                joined?.Join(this);
            }

            if (tree == null)
            {
                tree = new Tree(this, Root());
            }

            tree.Run();
        }

        /// <summary>Leaves its <c>Resend</c> as the brain ends.</summary>
        internal override void Finish()
        {
            joined?.Leave(this);
            joined = null;
            base.Finish();
        }

        /// <summary>Whether the brain has ended or its unit is gone or dead, for the <c>IdleResend</c> that holds it.</summary>
        internal bool Gone()
        {
            return HasEnded || ending || Unit.IsGone || !Unit.IsAlive;
        }

        /// <summary>
        /// Sends the unit on along its route again, as its first order did, when it is idle and was not sent on in the last
        /// throttle seconds; true when it was, false for a unit that is busy, held back, at the last point or refused.
        /// </summary>
        internal bool SendOnIfIdle(float now, float throttle)
        {
            var route = Route;
            if (Unit.CurrentOrder != "" || route == null || route.Points.Count == 0)
            {
                return false;
            }

            if (resent && now - resentAt < throttle - 0.0005f)
            {
                return false;
            }

            if (AttackMarch.Send(Unit, route) != Marched.Sent)
            {
                return false;
            }

            resent = true;
            resentAt = now;
            return true;
        }

        /// <summary>The root of the brain's tree, asked for once, at its first think: <c>Select(When(Fighter.ShouldPullBack, PullBack(Fighter)), When(Fighter.Meets, Fight(Fighter)), WalkLane(Fighter))</c>; with <c>ByAttackMove</c>, <c>AttackMoveRoute(Fighter)</c> alone.</summary>
        protected virtual Node Root()
        {
            if (ByAttackMove)
            {
                return CombatNodes.AttackMoveRoute(Fighter);
            }

            return Select(
                When(Fighter.ShouldPullBack, CombatNodes.PullBack(Fighter)),
                When(Fighter.Meets, CombatNodes.Fight(Fighter)),
                CombatNodes.WalkLane(Fighter));
        }
    }
}
