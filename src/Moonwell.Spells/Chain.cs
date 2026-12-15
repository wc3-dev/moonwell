using System.Collections.Generic;
#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>Hits the target, then jumps to the nearest unit it can hit within JumpRange that it has not hit, Jumps times, every Delay, each jump's damage Falloff times the last's, with a lightning of the Look between; Damage and OnHit at each. Unit target.</summary>
    public abstract class Chain : SpellTemplate
    {
        /// <summary>Makes a chain cast at a unit.</summary>
        protected Chain()
        {
#if !MOONWELL_LUA
            Default.TargetType = ChannelType.UnitTarget;
#endif
        }

        /// <summary>How many jumps after the first hit; 3 unless set.</summary>
        [LocalSafe]
        public int Jumps { get; set; } = 3;

        /// <summary>How far a jump reaches; 500 unless set.</summary>
        [LocalSafe]
        public float JumpRange { get; set; } = 500.0f;

        /// <summary>Each jump's damage as a share of the last's; 0.85 unless set.</summary>
        [LocalSafe]
        public float Falloff { get; set; } = 0.85f;

        /// <summary>The seconds between jumps; 0.2 unless set.</summary>
        [LocalSafe]
        public float Delay { get; set; } = 0.2f;

        /// <summary>The lightning between two units, a LightningKind; chain lightning unless set, none when empty.</summary>
        [LocalSafe]
        public string Look { get; set; } = LightningKind.ChainLightningPrimary;

        /// <summary>Hits the target at once and jumps on, held by this ability so that it goes on after the cast has ended.</summary>
        public override void OnCast(Cast cast)
        {
            if (cast.Target != null)
            {
                Jump(cast, cast.Caster, cast.Target, 0, Damage.At(cast.Level), new List<Unit>());
            }
        }

        /// <summary>One jump: the lightning, the hit, and the next jump after Delay.</summary>
        private void Jump(Cast cast, Unit from, Unit to, int jumped, float damage, List<Unit> hit)
        {
            if (Look.Length > 0 && !from.IsGone)
            {
                Lightning.PlayOnce(Look, from, to);
            }

            hit.Add(to);
            Hit(cast, to, damage);
            if (jumped >= Jumps || to.IsGone)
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
                OwnAfter(Delay, () =>
                {
                    // The unit chosen may have died or been removed in the delay: the nearest one now takes its place.
                    var target = chosen;
                    if (target.IsGone || !CanHit(cast, target))
                    {
                        target = Nearest(cast, x, y, hit);
                    }

                    if (target != null)
                    {
                        Jump(cast, to, target, jumped + 1, damage * Falloff, hit);
                    }
                });
            }
        }

        /// <summary>The nearest unit to a place within JumpRange that the cast can hit and has not hit; null when none.</summary>
        private Unit? Nearest(Cast cast, float x, float y, List<Unit> hit)
        {
            var found = Find.InRange<Unit>(x, y, JumpRange, unit => !hit.Contains(unit) && CanHit(cast, unit));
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
