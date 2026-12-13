using Moonwell.Build;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The object classes of the template and of some Build fixtures as 0.42.0 had them (MigrationSources), migrated, then compiled against
/// the new assemblies with the analyzers: no compiler error and no MW diagnostic is left but what the migration reported for the hand.
/// </summary>
public class ObjectMigrationEndToEndTests
{
    public static IEnumerable<object[]> Projects() => MigrationSources.Projects.Select(project => new object[] { project.Name });

    private static (string Path, string Text)[] FilesOf(string name) => MigrationSources.Projects.Single(project => project.Name == name).Files;

    [Theory]
    [MemberData(nameof(Projects))]
    public void the_migrated_project_compiles_with_no_diagnostic_but_the_places_left_for_the_hand(string name)
    {
        var files = FilesOf(name);
        var outcome = ObjectMigrationTests.Run(files);

        Assert.Empty(outcome.Unreadable);
        Assert.NotEmpty(outcome.Changes);
        Assert.True(DoesNotPass(files), "the project as 0.42.0 had it passes the compiler and the analyzers, so there is nothing to migrate");
        var migrated = files.Select(file => (file.Path, outcome.Texts.TryGetValue(file.Path, out var text) ? text : file.Text)).ToArray();
        var diagnostics = MapCode.CheckFiles(migrated);

        Assert.Equal(Expected.GetValueOrDefault(name) ?? new List<string>(), diagnostics);
        Assert.Equal(HandPlaces.GetValueOrDefault(name) ?? new List<string>(), outcome.LeftForHand.Select(left => left.File + ":" + left.Line).ToList());

        // A second run changes nothing.
        var again = ObjectMigrationTests.Run(migrated);
        Assert.Empty(again.Changes);
    }

    // The old shape either fails to compile (a bare GoldCost) or is MW0012 (a live name such as MaxLife set in a constructor).
    private static bool DoesNotPass((string Path, string Text)[] files)
    {
        try
        {
            return MapCode.CheckFiles(files).Count > 0;
        }
        catch (Xunit.Sdk.XunitException)
        {
            return true;
        }
    }

    // What the Objects fixture does on purpose and the migration leaves for the hand: a field set in a lambda in a constructor (MW0054 says so
    // once it is written through Default), and a default compared with another read of the same type's default, which are two views now.
    private static readonly Dictionary<string, List<string>> HandPlaces = new()
    {
        ["Objects"] = new() { "Objects.cs:131", "Objects.cs:271", "Objects.cs:290", "Report.cs:38", "Report.cs:38" },
    };

    private static readonly Dictionary<string, List<string>> Expected = new()
    {
        ["Objects"] = new() { "Objects.cs: MW0054: Default.Abilities.Add<Firebolt>()" },
    };
}
