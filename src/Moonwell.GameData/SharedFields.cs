namespace Moonwell.GameData;

/// <summary>
/// The shared fields: a field whose live value is a member of the runtime class (<c>umpm</c> is <c>Unit.MaxMana</c>), and
/// which takes the member's name. On the kind base's <c>Fields</c> it is a property like another, named and typed as the
/// live member is and hiding the core default's; the live member itself is always the object's own value. A hero's most
/// life, most mana and starting mana read and put the totals it starts with, and a hero has no level.
/// </summary>
public static class SharedFields
{
    private static readonly Dictionary<Kind, IReadOnlyDictionary<string, string>> Members = new()
    {
        [Kind.Unit] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["uhpm"] = "MaxLife",
            ["umpm"] = "MaxMana",
            ["umpi"] = "Mana",
            ["ulev"] = "Level",
            ["usca"] = "Scale",
            ["umvh"] = "FlyHeight",
            ["unam"] = "Name",
            ["uico"] = "Icon",
            ["ustr"] = "Strength",
            ["uagi"] = "Agility",
            ["uint"] = "Intelligence",
        },
        [Kind.Item] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["iuse"] = "Charges",
            ["unam"] = "Name",
        },
        [Kind.Destructable] = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["bhps"] = "MaxLife",
            ["bnam"] = "Name",
        },
    };

    private static readonly HashSet<string> HeroSetById = new(StringComparer.Ordinal) { "uhpm", "umpm", "umpi", "ulev" };

    /// <summary>The shared fields of a kind, by field id to the name of the live member; empty for a kind with none.</summary>
    public static IReadOnlyDictionary<string, string> Of(Kind kind)
    {
        return Members.TryGetValue(kind, out var members) ? members : new Dictionary<string, string>();
    }

    /// <summary>The name of the live member a field shares; null for a field that is not shared.</summary>
    public static string? MemberOf(Kind kind, string id)
    {
        return Of(kind).TryGetValue(id, out var member) ? member : null;
    }

    /// <summary>
    /// Whether a standard hero's constructor sets the field by id rather than by its live name: a hero's MaxLife, MaxMana
    /// and Mana read a total, which a put by name would declare, and its level is not declared.
    /// </summary>
    public static bool HeroSetsById(string id)
    {
        return HeroSetById.Contains(id);
    }
}
