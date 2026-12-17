using System.Text.RegularExpressions;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// Every relative link of the repository's markdown (the README, the template) leads to a file or folder that
/// exists and, where it names an anchor, to a heading of that file by GitHub's rule or to an explicit id there.
/// </summary>
public class DocLinksTests
{
    private static List<string> MarkdownFiles()
    {
        var root = Markdown.RepositoryRoot();
        var files = new List<string> { Path.Combine(root, "README.md") };
        files.AddRange(Directory.GetFiles(Path.Combine(root, "template"), "*.md", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar) && !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)));
        return files;
    }

    // The text of a file without its code blocks and code spans, whose brackets are not links.
    private static string Prose(string[] lines)
    {
        var kept = new List<string>();
        var inCode = false;
        foreach (var line in lines)
        {
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                inCode = !inCode;
                continue;
            }

            kept.Add(inCode ? "" : Regex.Replace(line, "`[^`]*`", ""));
        }

        return string.Join("\n", kept);
    }

    // The anchors a file offers: its headings as GitHub names them, and its explicit ids.
    private static HashSet<string> Anchors(string file, Dictionary<string, HashSet<string>> cache)
    {
        if (!cache.TryGetValue(file, out var anchors))
        {
            var lines = File.ReadAllLines(file);
            anchors = Markdown.Headings(lines).Select(h => h.Anchor).ToHashSet();
            foreach (Match id in Regex.Matches(Prose(lines), @"<a (?:id|name)=""([^""]+)"""))
            {
                anchors.Add(id.Groups[1].Value);
            }

            cache[file] = anchors;
        }

        return anchors;
    }

    /// <summary>The relative links of the files that lead nowhere, each as "file:line: target and what is missing"; web links are not looked at.</summary>
    public static List<string> BrokenLinks(string root, IEnumerable<string> files)
    {
        var cache = new Dictionary<string, HashSet<string>>();
        var broken = new List<string>();
        foreach (var file in files)
        {
            var lines = File.ReadAllLines(file);
            var prose = Prose(lines).Split('\n');
            for (var i = 0; i < prose.Length; i++)
            {
                foreach (Match link in Regex.Matches(prose[i], @"\]\(([^)\s]*)(?:\s+""[^""]*"")?\)"))
                {
                    var target = link.Groups[1].Value;
                    if (target.Length == 0 || Regex.IsMatch(target, @"^[a-zA-Z][a-zA-Z0-9+.-]*:"))
                    {
                        continue;
                    }

                    var hash = target.IndexOf('#');
                    var path = hash < 0 ? target : target.Substring(0, hash);
                    var anchor = hash < 0 ? null : target.Substring(hash + 1);
                    var where = Path.GetRelativePath(root, file).Replace('\\', '/') + ":" + (i + 1) + ": " + target;
                    var resolved = path.Length == 0 ? file : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, Uri.UnescapeDataString(path)));
                    if (!File.Exists(resolved) && !Directory.Exists(resolved))
                    {
                        broken.Add(where + " (no such file)");
                    }
                    else if (anchor != null && anchor.Length > 0)
                    {
                        if (!File.Exists(resolved) || !resolved.EndsWith(".md", StringComparison.OrdinalIgnoreCase) || !Anchors(resolved, cache).Contains(anchor))
                        {
                            broken.Add(where + " (no such heading or id)");
                        }
                    }
                }
            }
        }

        return broken;
    }

    [Fact]
    public void every_relative_link_and_anchor_leads_somewhere()
    {
        var files = MarkdownFiles();

        Assert.Contains(files, f => f.EndsWith("README.md", StringComparison.Ordinal));
        Assert.Empty(BrokenLinks(Markdown.RepositoryRoot(), files));
    }

    [Fact]
    public void a_broken_file_link_and_a_broken_anchor_are_found()
    {
        var root = Path.Combine(Path.GetTempPath(), "moonwell-links-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "guide"));
        try
        {
            File.WriteAllText(Path.Combine(root, "a.md"), "# A\n\n[ok](guide/b.md#the-b) [id](guide/b.md#old) [self](#a) [web](https://example.com/x#y)\n"
                + "[no file](guide/none.md) [no heading](guide/b.md#nope) [no self](#nope) `[in code](gone.md)`\n```\n[in block](gone.md)\n```\n");
            File.WriteAllText(Path.Combine(root, "guide", "b.md"), "# The B\n\n## The B\n\n<a id=\"old\"></a>\n");

            var broken = BrokenLinks(root, new[] { Path.Combine(root, "a.md"), Path.Combine(root, "guide", "b.md") });

            Assert.Equal(new[]
            {
                "a.md:4: guide/none.md (no such file)",
                "a.md:4: guide/b.md#nope (no such heading or id)",
                "a.md:4: #nope (no such heading or id)",
            }, broken);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}
