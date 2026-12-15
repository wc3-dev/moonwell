using System.Collections.Generic;
#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>Hits the target, then jumps to the nearest unit it can hit within JumpRange that it has not hit, Jumps times, every Delay, each jump's damage and heal Falloff times the last's, with a lightning of the Look between; Damage, Heal and OnHit at each. Unit target.</summary>
    public abstract class Chain : SpellTemplate
    {
        /// <summary>Makes a chain cast at a unit.</summary>
        protected Chain()
        {
#if !MOONWELL_LUA
            Default.TargetType = ChannelType.UnitTarget;
            listsTargets = true;
            WriteTargets();
#endif
        }

        /// <summary>How many jumps after the first hit, by the cast's level, whole numbers; 3 unless set.</summary>
        [LocalSafe]
        public PerLevel Jumps { get; set; } = 3.0f;

        /// <summary>How far a jump reaches, by the cast's level; 500 unless set.</summary>
        [LocalSafe]
        public PerLevel JumpRange { get; set; } = 500.0f;

        /// <summary>Each jump's damage and heal as a share of the last's, by the cast's level; 0.85 unless set.</summary>
        [LocalSafe]
        public PerLevel Falloff { get; set; } = 0.85f;

        /// <summary>The seconds between jumps, by the cast's level; 0.2 unless set.</summary>
        [LocalSafe]
        public PerLevel Delay { get; set; } = 0.2f;

        /// <summary>Which hit OnHit is running for: 0 for the unit the cast is ordered at, 1 for the first jump, and so on. Read it inside OnHit only: it is the last hit's anywhere else.</summary>
        protected int JumpNumber { get; private set; }

        /// <summary>The lightning between two units, a LightningKind; chain lightning unless set, none when empty.</summary>
        [LocalSafe]
        public string Look { get; set; } = LightningKind.ChainLightningPrimary;

        /// <summary>Hits the target at once and jumps on, held by this ability so that it goes on after the cast has ended.</summary>
        public override void OnCast(Cast cast)
        {
            if (cast.Target != null)
            {
                Jump(cast, cast.Caster, cast.Target, 0, 1.0f, new List<Unit>());
            }
        }

        /// <summary>One jump: the lightning, the hit, and the next jump after Delay.</summary>
        private void Jump(Cast cast, Unit from, Unit to, int jumped, float scale, List<Unit> hit)
        {
            if (Look.Length > 0 && !from.IsGone)
            {
                Lightning.PlayOnce(Look, from, to);
            }

            hit.Add(to);
            JumpNumber = jumped;
            Hit(cast, to, scale);
            if (jumped >= (int)Jumps.At(cast.Level) || to.IsGone)
            {
                return;
            }

            // The place is kept: the unit jumped from may be gone by the time the jump is made.
            var x = to.X;
            var y = to.Y;
            var next = Nearest(cast, x, y, hit);
            if (next != null)
            {
                var chosen = next;
                OwnAfter(Delay.At(cast.Level), () =>
                {
                    // The unit chosen may have died or been removed in the delay: the nearest one now takes its place.
                    var target = chosen;
                    if (target.IsGone || !CanHit(cast, target))
                    {
                        target = Nearest(cast, x, y, hit);
                    }

                    if (target != null)
                    {
                        Jump(cast, to, target, jumped + 1, scale * Falloff.At(cast.Level), hit);
                    }
                });
            }
        }

        /// <summary>The nearest unit to a place within JumpRange that the cast can hit and has not hit; null when none.</summary>
        private Unit? Nearest(Cast cast, float x, float y, List<Unit> hit)
        {
            var found = Find.InRange<Unit>(x, y, JumpRange.At(cast.Level), unit => !hit.Contains(unit) && CanHit(cast, unit));
            Unit? nearest = null;
            var best = 0.0f;
            for (var i = 0; i < found.Count; i++)
            {
                var dx = found[i].X - x;
                var dy = found[i].Y - y;
                var distance = dx * dx + dy * dy;
                if (nearest == null || distance < best)
                {
                    nearest = found[i];
                    best = distance;
                }
            }

            return nearest;
        }
    }
}
