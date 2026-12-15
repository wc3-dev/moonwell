#if !MOONWELL_LUA
using Moonwell.Objects;
#endif

namespace Moonwell.Spells
{
    /// <summary>Summons Count units of class T (decision 227) in front of the caster, for Lifetime seconds, held by this ability, with Limit and DiesWithSummoner as unit.Summon takes them. No target; Damage and Heal are not used.</summary>
    /// <typeparam name="T">The class of the units summoned.</typeparam>
    public abstract class Summon<T> : SpellTemplate
        where T : Unit
    {
        /// <summary>Makes a summon with no target.</summary>
        protected Summon()
        {
#if !MOONWELL_LUA
            Default.TargetType = ChannelType.InstantNoTarget;
#endif
        }

        /// <summary>How many each cast summons, by the cast's level, whole numbers; 1 unless set.</summary>
        [LocalSafe]
        public PerLevel Count { get; set; } = 1.0f;

        /// <summary>How long each lives, by the cast's level; 60 unless set, 0 for no time limit.</summary>
        [LocalSafe]
        public PerLevel Lifetime { get; set; } = 60.0f;

        /// <summary>The most of class T one caster keeps, the oldest dying past it, by the cast's level, whole numbers; 0, no limit, unless set.</summary>
        [LocalSafe]
        public PerLevel Limit { get; set; } = 0.0f;

        /// <summary>Whether they die with the caster; false unless set.</summary>
        [LocalSafe]
        public bool DiesWithSummoner { get; set; }

        /// <summary>Summons them 150 in front of the caster, side by side, facing as it faces.</summary>
        public override void OnCast(Cast cast)
        {
            var caster = cast.Caster;
            var facing = caster.Facing * (float)System.Math.PI / 180.0f;
            var aheadX = caster.X + 150.0f * (float)System.Math.Cos(facing);
            var aheadY = caster.Y + 150.0f * (float)System.Math.Sin(facing);
            var count = (int)Count.At(cast.Level);
            var lifetime = Lifetime.At(cast.Level);
            var limit = (int)Limit.At(cast.Level);
            for (var i = 0; i < count; i++)
            {
                var side = (i - (count - 1) / 2.0f) * 80.0f;
                var x = aheadX - side * (float)System.Math.Sin(facing);
                var y = aheadY + side * (float)System.Math.Cos(facing);
                caster.Summon<T>(x, y, lifetime, this, limit, DiesWithSummoner, caster.Facing);
            }
        }
    }
}
