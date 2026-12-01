namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The guide's contents, the list before its first section: it names every ## section in order, and each of its links,
/// like every other link to a place in the guide, leads to a heading.
/// </summary>
public class GuideContentsTests
{
    // The contents' items: the lines starting "- " before the first ## heading, each with its continuation lines.
    private static List<string> Items()
    {
        var first = Guide.Headings().First(h => h.Level == 2).Line;
        var items = new List<string>();
        foreach (var line in Guide.Lines.Take(first))
        {
            if (line.StartsWith("- ", StringComparison.Ordinal))
            {
                items.Add(line);
            }
            else if (line.StartsWith("  ", StringComparison.Ordinal) && items.Count > 0)
            {
                items[^1] += " " + line.Trim();
            }
        }

        return items;
    }

    [Fact]
    public void the_contents_name_every_section_in_order()
    {
        var sections = Guide.Headings().Where(h => h.Level == 2).Select(h => h.Anchor).ToList();
        var listed = Items().Select(item => Guide.AnchorLinks(item).FirstOrDefault() ?? "(no link) " + item).ToList();

        Assert.Equal(sections, listed);
    }

    [Fact]
    public void each_link_of_the_contents_leads_to_a_heading()
    {
        var anchors = Guide.Headings().Select(h => h.Anchor).ToHashSet();
        var links = Items().SelectMany(Guide.AnchorLinks).ToList();

        Assert.NotEmpty(links);
        Assert.Empty(links.Where(link => !anchors.Contains(link)).ToList());
    }

    [Fact]
    public void each_link_to_a_place_in_the_guide_leads_to_a_heading()
    {
        var anchors = Guide.Headings().Select(h => h.Anchor).ToHashSet();
        var broken = Guide.Lines
            .SelectMany((line, i) => Guide.AnchorLinks(line).Where(link => !anchors.Contains(link)).Select(link => (i + 1) + ": #" + link))
            .ToList();

        Assert.Empty(broken);
    }
}
