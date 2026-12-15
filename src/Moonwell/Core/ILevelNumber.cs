namespace Moonwell
{
    /// <summary>A number with a value for each level that is no object field, which a tooltip written with <c>Default.Describe</c> shows as it does a field's: <c>tip[Damage]</c> for a spell template's numbers (<c>PerLevel</c>).</summary>
    public interface ILevelNumber
    {
        /// <summary>The value at a level, counted from 1.</summary>
        float At(int level);
    }
}
