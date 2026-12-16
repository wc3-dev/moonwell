#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>A missile at a unit, which it follows, or at a place: it hits the first unit it can hit, the unit it is ordered at among them, with Damage, Heal and OnHit, and ends there or at the place. Unit target unless the map sets TargetType.</summary>
    public abstract class Bolt : SpellTemplate
    {
        /// <summary>Makes a bolt cast at a unit.</summary>
        protected Bolt()
        {
#if !MOONWELL_LUA
            Default.TargetType = ChannelType.UnitTarget;
            listsTargets = true;
            WriteTargets();
#endif
        }

        /// <summary>The missile's model; none unless set.</summary>
        [LocalSafe]
        public string Model { get; set; } = string.Empty;

        /// <summary>The missile's speed, by the cast's level; 900 unless set.</summary>
        [LocalSafe]
        public PerLevel Speed { get; set; } = 900.0f;

        /// <summary>The missile's arc, as the game's Missile Arc, by the cast's level; 0, straight, unless set.</summary>
        [LocalSafe]
        public PerLevel Arc { get; set; } = 0.0f;

        /// <summary>The most a missile at a unit turns a second, in degrees, by the cast's level; 0, the default, turns it at the unit at once.</summary>
        [LocalSafe]
        public PerLevel TurnRate { get; set; } = 0.0f;

        /// <summary>Fires the missile, held by this ability so that it lands after an instant cast has ended.</summary>
        public override void OnCast(Cast cast)
        {
            var target = cast.Target;
            var missile = new BoltMissile(this, cast, target != null);
            if (target != null)
            {
                cast.Caster.Fire(missile, target, this);
                return;
            }

            missile.MaxDistance = DistanceTo(cast.Caster, cast.X, cast.Y);
            cast.Caster.Fire(missile, cast.X, cast.Y, this);
        }

        /// <summary>The bolt's missile.</summary>
        private sealed class BoltMissile : Missile
        {
            private readonly Bolt bolt;
            private readonly Cast cast;

            /// <summary>Makes the missile of a cast, following its target when it has one.</summary>
            public BoltMissile(Bolt bolt, Cast cast, bool follows)
            {
                this.bolt = bolt;
                this.cast = cast;
                Model = bolt.Model;
                Speed = bolt.Speed.At(cast.Level);
                Arc = bolt.Arc.At(cast.Level);
                if (follows)
                {
                    Components.Add(new Homing { TurnRate = bolt.TurnRate.At(cast.Level) });
                }
            }

            /// <summary>Meets only units the cast can hit; the caster is not met as the missile leaves it, unless the cast is ordered at the caster.</summary>
            public override bool CanHit(Actor other)
            {
                return other is Unit unit && (unit != cast.Caster || unit == cast.Target) && bolt.CanHit(cast, unit);
            }

            /// <summary>Hits the unit it meets.</summary>
            public override void OnImpact(Impact impact)
            {
                if (impact.Unit != null)
                {
                    bolt.Hit(cast, impact.Unit);
                }
            }
        }
    }
}
