using System.Text;
using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The map maker's guide read as GitHub shows it: docs/guide.md, its entry with the contents, and the chapters in
/// docs/guide, in the order the contents lists them, with their headings and the anchors GitHub gives them.
/// </summary>
internal static class Guide
{
    private static readonly Lazy<string[]> Read = new(() => File.ReadAllLines(Path.Combine(RepositoryRoot(), "docs", "guide.md")));

    private static readonly Lazy<List<(string Name, string[] Lines)>> Files = new(() =>
        Directory.GetFiles(Path.Combine(RepositoryRoot(), "docs", "guide"), "*.md")
            .OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => (Path.GetFileNameWithoutExtension(f), File.ReadAllLines(f)))
            .ToList());

    /// <summary>The lines of docs/guide.md: its title, the release it describes, and the contents.</summary>
    public static string[] Lines => Read.Value;

    /// <summary>The chapter files of docs/guide, by name without .md, in alphabetical order.</summary>
    public static List<(string Name, string[] Lines)> Chapters => Files.Value;

    /// <summary>The chapters named by the contents, in the order it lists them.</summary>
    public static List<(string Name, string[] Lines)> ChaptersInContentsOrder()
    {
        var byName = Chapters.ToDictionary(c => c.Name);
        return Lines
            .Select(line => Regex.Match(line, @"^- \[[^\]]+\]\(guide/([a-z-]+)\.md\)$"))
            .Where(m => m.Success)
            .Select(m => byName[m.Groups[1].Value])
            .ToList();
    }

    /// <summary>The headings of the chapters in the contents' order: the chapter's name, then the heading as <see cref="Headings(string[])"/> gives it.</summary>
    public static List<(string Chapter, int Line, int Level, string Text, string Anchor)> ChapterHeadings()
    {
        return ChaptersInContentsOrder()
            .SelectMany(c => Headings(c.Lines).Select(h => (c.Name, h.Line, h.Level, h.Text, h.Anchor)))
            .ToList();
    }

    /// <summary>The headings of lines outside code blocks, in order: the line index, the level (2 for ##), the text and the anchor GitHub gives it.</summary>
    public static List<(int Line, int Level, string Text, string Anchor)> Headings(string[] lines)
    {
        var headings = new List<(int, int, string, string)>();
        var used = new Dictionary<string, int>();
        var inCode = false;
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            var match = Regex.Match(line, "^(#{1,6}) (.+)$");
            if (inCode || !match.Success)
            {
                continue;
            }

            var text = match.Groups[2].Value.Trim();
            var anchor = Slug(text);
            used.TryGetValue(anchor, out var count);
            used[anchor] = count + 1;
            headings.Add((i, match.Groups[1].Length, text, count == 0 ? anchor : anchor + "-" + count));
        }

        return headings;
    }

    /// <summary>The anchor GitHub makes of a heading: lower case, a hyphen for each space, and every character but letters, digits, hyphens and underscores dropped.</summary>
    public static string Slug(string heading)
    {
        var slug = new StringBuilder();
        foreach (var c in heading.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c) || c == '-' || c == '_')
            {
                slug.Append(c);
            }
            else if (c == ' ')
            {
                slug.Append('-');
            }
        }

        return slug.ToString();
    }

    /// <summary>The links of a line to a heading of a guide chapter: the chapter's name (empty for the file the line is in) and the anchor after the #.</summary>
    public static IEnumerable<(string Chapter, string Anchor)> AnchorLinks(string line)
    {
        return Regex.Matches(line, @"\]\((?:(?:guide/|\./)?([a-z-]+)\.md)?#([^)\s]+)\)").Select(m => (m.Groups[1].Value, m.Groups[2].Value));
    }

    /// <summary>The folder that holds Moonwell.slnx.</summary>
    public static string RepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder != null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "Moonwell.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("Moonwell.slnx is not above " + AppContext.BaseDirectory);
    }
}
