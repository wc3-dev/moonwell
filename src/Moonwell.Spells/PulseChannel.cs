#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>A channel that pulses at once and every Interval while it lasts, hitting every unit it can within Radius, with Damage, Heal and OnHit, and playing Model; it stops with the channel. The channel lasts its Follow Through Time, 5 s unless the map sets it. The game's Channel ability has Disable Other Abilities on, so for that time (and the cast point) the caster's other abilities are refused, while Unit.CanCast answers true, and no order stops it: a stop is answered true and changes nothing, every other order is refused, and it pulses to its end (seen in the game, 3.0.1.24371); set Default.DisableOtherAbilities = false (Levels(false, false, false)) on a pulse that need not lock or that a player should be able to break off, and a stop then ends it at once. Seen in the game on 0.46.0, in both graphics modes, only for a hero with a Follow Through Time of 1.6 s: its other channel order was refused at 1.0 s and 1.8 s and taken at 2.6 s. Point target; with AroundCaster, no target, around the caster where it stands at each pulse.</summary>
    public abstract class PulseChannel : SpellTemplate
    {
        /// <summary>Whether it pulses around the caster.</summary>
        internal bool aroundCaster;

        /// <summary>Makes a channel of 5 s cast at a place.</summary>
        protected PulseChannel()
        {
#if !MOONWELL_LUA
            Default.TargetType = ChannelType.PointTarget;
            Default.FollowThroughTime = 5.0f;
#endif
        }

        /// <summary>The seconds between pulses, by the cast's level; 1 unless set.</summary>
        [LocalSafe]
        public PerLevel Interval { get; set; } = 1.0f;

        /// <summary>How far from its middle a pulse hits, by the cast's level; 250 unless set.</summary>
        [LocalSafe]
        public PerLevel Radius { get; set; } = 250.0f;

        /// <summary>The model played at each pulse; none unless set.</summary>
        [LocalSafe]
        public string Model { get; set; } = string.Empty;

        /// <summary>Whether it pulses around the caster, with no target, instead of at a place; false unless set.</summary>
        [LocalSafe]
        public bool AroundCaster
        {
            get => aroundCaster;
            set
            {
                aroundCaster = value;
#if !MOONWELL_LUA
                Default.TargetType = value ? ChannelType.InstantNoTarget : ChannelType.PointTarget;
#endif
            }
        }

        /// <summary>Pulses now and on the cast, which ends with the channel.</summary>
        public override void OnCast(Cast cast)
        {
            var radius = Radius.At(cast.Level);
            Pulse(cast, radius);
            cast.OwnEvery(Interval.At(cast.Level), () => Pulse(cast, radius));
        }

        /// <summary>One pulse.</summary>
        private void Pulse(Cast cast, float radius)
        {
            var x = AroundCaster ? cast.Caster.X : cast.X;
            var y = AroundCaster ? cast.Caster.Y : cast.Y;
            if (Model.Length > 0)
            {
                SpecialEffect.PlayOnce(Model, x, y);
            }

            HitAround(cast, x, y, radius);
        }
    }
}
