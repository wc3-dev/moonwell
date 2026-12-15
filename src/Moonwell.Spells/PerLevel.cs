namespace Moonwell.Spells
{
    /// <summary>A number of a spell template with a value for each level, from level 1: <c>Damage = 75f</c> for every level, <c>Damage = new PerLevel(75f, 150f, 225f)</c> for one each. A level past the last takes the last. A whole number (<c>Count</c>, <c>Jumps</c>, <c>Limit</c>) is given as one (<c>Count = 3</c>) and read as <c>(int)Count.At(level)</c>. A tooltip written with <c>Default.Describe</c> shows it as it shows a field's: <c>tip[Damage]</c>.</summary>
    public sealed class PerLevel : ILevelNumber
    {
        /// <summary>The value of every level when one was given; the first of the values otherwise.</summary>
        private readonly float single;

        /// <summary>The value of each level, in order; null for one value at every level.</summary>
        private readonly float[]? values;

        /// <summary>Holds one value for every level.</summary>
        public PerLevel(float value)
        {
            single = value;
        }

        /// <summary>Holds a value for each level, in order; none is 0 at every level.</summary>
        public PerLevel(params float[] values)
        {
            single = values.Length > 0 ? values[0] : 0.0f;
            this.values = values.Length > 1 ? values : null;
        }

        /// <summary>One value for every level.</summary>
        [LocalSafe]
        public static implicit operator PerLevel(float value)
        {
            return new PerLevel(value);
        }

        /// <summary>The value at a level: below 1 takes level 1's, past the last the last one's.</summary>
        [LocalSafe]
        public float At(int level)
        {
            if (values == null)
            {
                return single;
            }

            var index = level < 1 ? 0 : level > values.Length ? values.Length - 1 : level - 1;
            return values[index];
        }
    }
}
