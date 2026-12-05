using System.Text.RegularExpressions;

namespace Moonwell.Tests;

/// <summary>
/// Keeps Moonwell's own source from handing the game a unit field the unit's kind lacks. The game crashes to the desktop
/// (an access violation that pcall does not catch) when BlzGetUnitIntegerField is given a field the unit's kind lacks in
/// its unit metadata, such as a hero's attribute field on a unit that is not a hero (seen 12-02, 3.0.1.24371); the Real,
/// Boolean and String getters, the setters and the weapon fields are treated as the same risk.
/// </summary>
public class UnitFieldKindTests
{
    // The unit fields Moonwell's source passes to the natives, as the game's unit metadata (Units\UnitMetaData.slk, read
    // from the installed game on 2026-12-04, 3.0.1.24371) gives them: useUnit, useHero and useBuilding all 1, so every
    // unit has each. The value is the field's four-character id and its name in the metadata.
    private static readonly Dictionary<string, string> EveryKindHas = new()
    {
        ["UNIT_IF_DEFENSE_TYPE"] = "udty defType",
        ["UNIT_IF_MOVE_TYPE"] = "umvt movetp",
        ["UNIT_IF_TARGETED_AS"] = "utar targType",
        ["UNIT_RF_CAST_POINT"] = "ucpt castpt",
        ["UNIT_RF_CAST_BACK_SWING"] = "ucbs castbsw",
        ["UNIT_RF_HIT_POINTS_REGENERATION_RATE"] = "uhpr regenHP",
        ["UNIT_RF_MANA_REGENERATION"] = "umpr regenMana",
        ["UNIT_RF_SCALING_VALUE"] = "usca modelScale",
        ["UNIT_WEAPON_BF_ATTACKS_ENABLED"] = "uaen weapsOn",
        ["UNIT_WEAPON_IF_ATTACK_ATTACK_TYPE"] = "ua1t atkType1",
        ["UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED"] = "ua1g targs1",
        ["UNIT_WEAPON_RF_ATTACK_RANGE"] = "ua1r rangeN1",
    };

    // The fields the source passes that some kind lacks, each reached only behind a check of the unit's kind that
    // returns the documented default (or throws) without calling the native. None today.
    private static readonly HashSet<string> Guarded = new();

    private static readonly Regex Call = new(@"\bBlz(?:Get|Set)Unit(?:Weapon)?\w*Field\s*\(([^;]*)", RegexOptions.Compiled);
    private static readonly Regex Field = new(@"\bUNIT_(?:WEAPON_)?[IRBS]F_[A-Z_0-9]+\b", RegexOptions.Compiled);

    private const string Why = "The game crashes to the desktop (an access violation that pcall does not catch) when a unit field is read or set on a unit whose kind lacks it in Units\\UnitMetaData.slk (useUnit, useHero, useBuilding), such as a hero's attribute fields on a unit that is not a hero. "
        + "Read the field's row in the metadata (moonwell game extract Units\\UnitMetaData.slk). If useUnit, useHero and useBuilding are all 1, add the field to EveryKindHas with its id, and say where and when you read it; otherwise guard the call by the unit's kind (IsHeroUnitId, IsUnitType STRUCTURE), return the documented default without calling the native, say so in the member's doc comment, and add the field to Guarded.";

    [Fact]
    public void Every_unit_field_the_source_passes_is_one_every_kind_has_or_is_guarded()
    {
        var found = new Dictionary<string, string>();
        var loose = new List<string>();
        foreach (var (file, call) in Calls())
        {
            var fields = Field.Matches(call).Select(match => match.Value).ToList();
            if (fields.Count == 0)
            {
                loose.Add(file + ": " + call.Trim());
            }

            foreach (var field in fields)
            {
                found.TryAdd(field, file);
            }
        }

        Assert.True(found.Count > 0, "the scan found no unit field passed to a native; the pattern has gone stale");
        Assert.True(loose.Count == 0, "A unit field native is given something that is not a named UNIT_..._F_ constant, so this test cannot check it:\n" + string.Join("\n", loose) + "\n" + Why);

        var unchecked_ = found.Where(pair => !EveryKindHas.ContainsKey(pair.Key) && !Guarded.Contains(pair.Key)).Select(pair => pair.Key + " (" + pair.Value + ")").Order(StringComparer.Ordinal).ToList();
        Assert.True(unchecked_.Count == 0, "Source passes a unit field not yet checked against the game's unit metadata:\n" + string.Join("\n", unchecked_) + "\n" + Why);
    }

    [Fact]
    public void The_table_and_the_guard_list_hold_only_fields_the_source_passes()
    {
        var passed = Calls().SelectMany(item => Field.Matches(item.Call).Select(match => match.Value)).ToHashSet(StringComparer.Ordinal);
        var stale = EveryKindHas.Keys.Concat(Guarded).Where(field => !passed.Contains(field)).Order(StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0, "These fields are listed but no source passes them any more; remove them:\n" + string.Join("\n", stale));
        Assert.Empty(EveryKindHas.Keys.Intersect(Guarded));
    }

    private static IEnumerable<(string File, string Call)> Calls()
    {
        var src = Path.Combine(RepoRoot(), "src");
        foreach (var path in Directory.EnumerateFiles(src, "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(src, path).Replace('\\', '/');
            if (relative.Contains("/bin/") || relative.Contains("/obj/") || relative.StartsWith("Moonwell.Natives/") || relative.StartsWith("Moonwell.Analyzers/") || relative.StartsWith("Moonwell.Simulation/"))
            {
                continue;
            }

            var code = string.Join("\n", File.ReadAllLines(path).Where(line => !line.TrimStart().StartsWith("//")));
            foreach (Match match in Call.Matches(code))
            {
                yield return (relative, match.Value);
            }
        }
    }

    private static string RepoRoot()
    {
        var folder = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
        {
            folder = folder.Parent!;
        }

        return folder.FullName;
    }
}
