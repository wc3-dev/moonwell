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
        ["UNIT_IF_GOLD_BOUNTY_AWARDED_BASE"] = "ubba bountyplus (read 2026-12-09)",
        ["UNIT_IF_GOLD_BOUNTY_AWARDED_NUMBER_OF_DICE"] = "ubdi bountydice (read 2026-12-09)",
        ["UNIT_IF_GOLD_BOUNTY_AWARDED_SIDES_PER_DIE"] = "ubsi bountysides (read 2026-12-09)",
        ["UNIT_IF_LUMBER_BOUNTY_AWARDED_BASE"] = "ulba lumberbountyplus (read 2026-12-09)",
        ["UNIT_IF_LUMBER_BOUNTY_AWARDED_NUMBER_OF_DICE"] = "ulbd lumberbountydice (read 2026-12-09)",
        ["UNIT_IF_LUMBER_BOUNTY_AWARDED_SIDES_PER_DIE"] = "ulbs lumberbountysides (read 2026-12-09)",
        ["UNIT_WEAPON_BF_ATTACKS_ENABLED"] = "uaen weapsOn",
        ["UNIT_WEAPON_IF_ATTACK_ATTACK_TYPE"] = "ua1t atkType1",
        ["UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED"] = "ua1g targs1",
        ["UNIT_WEAPON_RF_ATTACK_RANGE"] = "ua1r rangeN1",
    };

    // The weapon fields the source can pass with weapon index 1, the second weapon. The constants are named for the first
    // weapon, but index 1 makes the game read the second weapon's row of the metadata (read the same way and day as above;
    // useUnit, useHero and useBuilding all 1 for each): the value is that row's id and name. UNIT_WEAPON_BF_ATTACKS_ENABLED
    // has no second row, weapsOn is one field for both weapons. The game was seen reading and setting a Gryphon Rider's weapon
    // index 1 without a crash, and a footman's index 1 reads zeros (disabled), seen 12-04.
    private static readonly Dictionary<string, string> SecondWeapon = new()
    {
        ["UNIT_WEAPON_BF_ATTACKS_ENABLED"] = "uaen weapsOn (one row for both weapons)",
        ["UNIT_WEAPON_IF_ATTACK_ATTACK_TYPE"] = "ua2t atkType2",
        ["UNIT_WEAPON_IF_ATTACK_TARGETS_ALLOWED"] = "ua2g targs2",
        ["UNIT_WEAPON_RF_ATTACK_RANGE"] = "ua2r rangeN2",
    };

    // The fields the source passes that some kind lacks, each reached only behind a check of the unit's kind that
    // returns the documented default (or throws) without calling the native. None today.
    private static readonly HashSet<string> Guarded = new();

    private static readonly Regex Call = new(@"\bBlz(?:Get|Set)Unit(?<weapon>Weapon)?\w*Field\s*\((?<args>[^;]*)", RegexOptions.Compiled);
    private static readonly Regex Field = new(@"\bUNIT_(?:WEAPON_)?[IRBS]F_[A-Z_0-9]+\b", RegexOptions.Compiled);

    private const string Why = "The game crashes to the desktop (an access violation that pcall does not catch) when a unit field is read or set on a unit whose kind lacks it in Units\\UnitMetaData.slk (useUnit, useHero, useBuilding), such as a hero's attribute fields on a unit that is not a hero. "
        + "Read the field's row in the metadata (moonwell game extract Units\\UnitMetaData.slk), and for a weapon field that can be passed index 1 also its second-weapon row (ua2*). If useUnit, useHero and useBuilding are all 1, add the field to EveryKindHas (and a weapon field to SecondWeapon) with its id, and say where and when you read it; otherwise guard the call by the unit's kind (IsHeroUnitId, IsUnitType STRUCTURE), return the documented default without calling the native, say so in the member's doc comment, and add the field to Guarded.";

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
    public void Every_weapon_field_that_can_be_passed_index_1_has_a_second_weapon_row_every_kind_has_or_is_guarded()
    {
        var reachable = new Dictionary<string, string>();
        foreach (var (file, call, weapon, args) in AllCalls().Where(item => item.Weapon))
        {
            var parts = SplitArguments(args);
            // The weapon natives take (unit, field, index[, value]); an index of 0 is the first weapon, anything else (1, a
            // variable, a parameter) can be the second.
            Assert.True(parts.Count >= 3, "A weapon field native's arguments could not be read, so this test cannot see its index:\n" + file + ": " + call.Trim());
            if (parts[2] != "0")
            {
                foreach (Match match in Field.Matches(parts[1]))
                {
                    reachable.TryAdd(match.Value, file);
                }
            }
        }

        Assert.True(reachable.Count > 0, "the scan found no weapon field passed an index that can be 1; the pattern has gone stale");
        var unchecked_ = reachable.Where(pair => !SecondWeapon.ContainsKey(pair.Key) && !Guarded.Contains(pair.Key)).Select(pair => pair.Key + " (" + pair.Value + ")").Order(StringComparer.Ordinal).ToList();
        Assert.True(unchecked_.Count == 0, "Source can pass weapon index 1 (the second weapon, read as the field's ua2* row) with a field whose second-weapon row is not yet checked against the game's unit metadata:\n" + string.Join("\n", unchecked_) + "\n" + Why);

        var stale = SecondWeapon.Keys.Where(field => !reachable.ContainsKey(field)).Order(StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0, "These fields are listed in SecondWeapon but no source passes them an index that can be 1 any more; remove them:\n" + string.Join("\n", stale));
    }

    [Fact]
    public void The_table_and_the_guard_list_hold_only_fields_the_source_passes()
    {
        var passed = Calls().SelectMany(item => Field.Matches(item.Call).Select(match => match.Value)).ToHashSet(StringComparer.Ordinal);
        var stale = EveryKindHas.Keys.Concat(Guarded).Where(field => !passed.Contains(field)).Order(StringComparer.Ordinal).ToList();
        Assert.True(stale.Count == 0, "These fields are listed but no source passes them any more; remove them:\n" + string.Join("\n", stale));
        Assert.Empty(EveryKindHas.Keys.Intersect(Guarded));
    }

    private static IEnumerable<(string File, string Call)> Calls() => AllCalls().Select(item => (item.File, item.Call));

    // Splits a call's text after its opening parenthesis at the commas outside any brackets, stopping at the closing one.
    // shortcut: ignores commas inside string or char literals; no weapon call passes one, revisit if one does.
    private static List<string> SplitArguments(string args)
    {
        var parts = new List<string>();
        var depth = 0;
        var start = 0;
        for (var i = 0; i < args.Length; i++)
        {
            var c = args[i];
            if (c is '(' or '[' or '{')
            {
                depth++;
            }
            else if (c is ')' or ']' or '}')
            {
                if (depth == 0)
                {
                    parts.Add(args[start..i].Trim());
                    return parts;
                }

                depth--;
            }
            else if (c == ',' && depth == 0)
            {
                parts.Add(args[start..i].Trim());
                start = i + 1;
            }
        }

        parts.Add(args[start..].Trim());
        return parts;
    }

    private static IEnumerable<(string File, string Call, bool Weapon, string Args)> AllCalls()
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
                yield return (relative, match.Value, match.Groups["weapon"].Success, match.Groups["args"].Value);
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
