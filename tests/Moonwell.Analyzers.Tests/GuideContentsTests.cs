using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The guide's contents, the list in docs/guide.md: it names every chapter of docs/guide once, and under each chapter
/// every heading of it in order (## sections, ### and #### below them), each with an explicit anchor of the name the
/// heading had before the guide was split, so an old link to docs/guide.md#name still lands on its entry.
/// </summary>
public class GuideContentsTests
{
    // The anchors of every ##, ### and #### heading of the guide when it was one file.
    private static readonly string[] OldAnchors =
    {
        "start-a-map", "the-project", "the-maps-settings", "the-playable-area-lighting-and-sounds",
        "the-minimaps-picture", "the-loading-screen", "the-command-cards-buttons", "objects", "turning",
        "setup-that-classes-share", "the-default-object-and-the-name", "what-a-member-means", "migrating-from-0420",
        "components-and-reactions", "units-heroes-and-items", "weapons", "transports", "placed-things",
        "stats-and-scores", "a-stat-and-its-formula", "bases", "modifiers-and-stacking", "reading",
        "knowing-when-a-stat-changes", "stats-from-other-stats", "the-games-stats-and-owning-one", "one-time-steps",
        "below-0", "saving", "data", "ready-made-stats", "scores", "spells", "casting-real-spells", "summons", "pets",
        "special-effects", "floating-text", "sound-and-music", "weather-lightning-vision-and-the-minimap", "damage",
        "heals", "maths", "terrain", "changing-the-ground", "pathing", "grids-and-flow-fields-for-mazing-since-0400",
        "procedural-terrain", "ai-brains-and-blackboards", "full-control", "building-and-training",
        "ai-choosing-by-scores", "scoring-a-list", "ai-behaviour-trees", "ai-combat", "squads", "ai-tools",
        "fast-simulation", "interactions-and-finding", "physics-and-missiles", "spell-templates", "areas",
        "mouse-keyboard-and-camera", "frames", "quests", "cinematics", "the-ui-kit", "hud-parts", "boards-and-dialogs",
        "colours-and-text", "random-numbers", "players", "research", "construction-training-and-deliveries",
        "a-buildings-upgrade", "a-units-type-changing", "the-30-bag-and-equipment-slots", "shops", "multiplayer",
        "dictionary-order", "files-and-sharing", "game-cache-and-w3mmd", "saves", "json", "data-files",
        "code-that-runs-while-the-map-builds", "the-games-tables-with-your-maps", "lua-libraries", "old-maps",
        "only-another-maps-terrain", "another-size-for-the-ground", "c-the-games-lua-cannot-run", "assets",
        "the-build", "debug-mode", "the-leak-check", "the-analyzers-rules"
    };

    private sealed record Entry(int Depth, string? Id, string Text, string Chapter, string? Anchor);

    // The contents' entries: the list lines of docs/guide.md, nested two spaces for each level of heading below the chapter.
    private static List<Entry> Entries()
    {
        var entries = new List<Entry>();
        foreach (var line in Guide.Lines.Where(l => l.TrimStart().StartsWith("- ", StringComparison.Ordinal)))
        {
            var match = Regex.Match(line, @"^( *)- (?:<a id=""([^""]+)""></a>)?\[([^\]]+)\]\(guide/([a-z-]+)\.md(?:#([^)]+))?\)$");
            Assert.True(match.Success, "an entry is - [text](guide/chapter.md#anchor), after <a id=\"old-anchor\"></a> below a chapter: " + line);
            entries.Add(new Entry(match.Groups[1].Length / 2, match.Groups[2].Success ? match.Groups[2].Value : null, match.Groups[3].Value, match.Groups[4].Value, match.Groups[5].Success ? match.Groups[5].Value : null));
        }

        return entries;
    }

    [Fact]
    public void the_entry_keeps_the_release_it_describes_on_lines_3_and_4()
    {
        Assert.Equal("# Making a map with Moonwell", Guide.Lines[0]);
        Assert.StartsWith("This guide describes Moonwell ", Guide.Lines[2]);
        Assert.Contains("the guide for ", Guide.Lines[2] + Guide.Lines[3]);
    }

    [Fact]
    public void each_chapter_starts_with_its_title_and_a_link_back_to_the_contents()
    {
        var wrong = Guide.Chapters
            .Where(c => !(c.Lines[0].StartsWith("# ", StringComparison.Ordinal) && c.Lines[1] == "" && c.Lines[2] == "[Guide](../guide.md)" && c.Lines[3] == ""))
            .Select(c => c.Name)
            .ToList();

        Assert.NotEmpty(Guide.Chapters);
        Assert.Empty(wrong);
    }

    [Fact]
    public void the_contents_name_every_chapter_once()
    {
        var listed = Entries().Where(e => e.Depth == 0).Select(e => e.Chapter).ToList();

        Assert.Equal(Guide.Chapters.Select(c => c.Name).OrderBy(n => n, StringComparer.Ordinal), listed.OrderBy(n => n, StringComparer.Ordinal));
        Assert.Equal(listed.Count, listed.Distinct().Count());
    }

    [Fact]
    public void the_contents_name_every_heading_of_each_chapter_in_order()
    {
        var expected = Guide.ChapterHeadings()
            .Where(h => h.Level >= 2)
            .Select(h => (h.Chapter, Depth: h.Level - 1, h.Text, Anchor: (string?)h.Anchor));
        var listed = Entries().Where(e => e.Depth > 0).Select(e => (e.Chapter, e.Depth, e.Text, e.Anchor));

        Assert.Equal(expected, listed);
    }

    [Fact]
    public void the_contents_follow_the_chapters_titles()
    {
        var titles = Guide.ChaptersInContentsOrder().Select(c => c.Lines[0].Substring(2)).ToList();

        Assert.Equal(titles, Entries().Where(e => e.Depth == 0).Select(e => e.Text).ToList());
    }

    [Fact]
    public void each_old_anchor_is_an_id_in_the_contents_once()
    {
        var ids = Entries().Where(e => e.Depth > 0).Select(e => e.Id).ToList();

        Assert.DoesNotContain(null, ids);
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Empty(OldAnchors.Except(ids!).ToList());
    }

    [Fact]
    public void each_id_in_the_contents_is_an_old_anchor_or_the_anchor_of_a_new_heading()
    {
        var known = OldAnchors.Concat(Guide.ChapterHeadings().Select(h => h.Anchor)).ToHashSet();

        Assert.Empty(Entries().Where(e => e.Id != null && !known.Contains(e.Id)).Select(e => e.Id).ToList());
    }

    [Fact]
    public void each_link_to_a_place_in_a_chapter_leads_to_a_heading()
    {
        var anchors = Guide.Chapters.ToDictionary(c => c.Name, c => Guide.Headings(c.Lines).Select(h => h.Anchor).ToHashSet());
        var broken = Guide.Chapters
            .SelectMany(c => c.Lines.SelectMany((line, i) => Guide.AnchorLinks(line)
                .Where(link => !anchors[link.Chapter == "" ? c.Name : link.Chapter].Contains(link.Anchor))
                .Select(link => c.Name + ".md:" + (i + 1) + ": " + link.Chapter + ".md#" + link.Anchor)))
            .ToList();

        Assert.Empty(broken);
    }
}
