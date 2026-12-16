using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The guide's contents, the list in docs/guide.md: it names every chapter of docs/guide once, and under each chapter
/// every heading of it in order (## sections, ### and #### below them), each with an explicit anchor of the name the
/// heading had before the guide was split, so an old link to docs/guide.md#name still lands on its entry.
/// </summary>
public class GuideContentsTests
{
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

    // The sample projects name the Moonwell package of the release the guide describes; the release's change of line 3 changes them.
    [Fact]
    public void the_sample_projects_name_the_release_the_guide_describes()
    {
        var release = Regex.Match(Guide.Lines[2], @"^This guide describes Moonwell (\d+\.\d+\.\d+)").Groups[1].Value;
        var named = Guide.Chapters
            .SelectMany(c => c.Lines.Select(l => Regex.Match(l, @"<PackageReference Include=""Moonwell\.\w+"" Version=""([^""]+)""")))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .ToList();

        Assert.NotEmpty(named);
        Assert.All(named, version => Assert.Equal(release, version));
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
        Assert.Empty(DocLinksTests.OldAnchors.Except(ids!).ToList());
    }

    [Fact]
    public void each_id_in_the_contents_is_an_old_anchor_or_the_anchor_of_a_new_heading()
    {
        var known = DocLinksTests.OldAnchors.Concat(Guide.ChapterHeadings().Select(h => h.Anchor)).ToHashSet();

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
