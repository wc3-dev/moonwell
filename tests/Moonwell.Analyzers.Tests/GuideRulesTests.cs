using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Moonwell.Analyzers.Tests;

/// <summary>
/// The guide's list of the analyzer's rules (docs/guide/rules.md) against Rules: one row for each rule there and none more, with the rule's
/// title and a warning marked; and each row's lines through every analyzer, the rejected one getting its rule and the
/// one to write instead getting none. Both must build, but a rejected line the compiler refuses too.
/// </summary>
public class GuideRulesTests
{
    private const string Heading = "The analyzer's rules";

    // The chapter of docs/guide that holds the list.
    private const string RulesChapter = "rules";

    private const string Usings = "using System;\nusing System.Collections.Generic;\nusing System.Linq;\nusing Moonwell;\nusing Moonwell.Objects;\n\n";

    // The rules whose rejected line the C# compiler refuses too: the enum is gone from Moonwell.Objects, and Damage is a field there.
    private static readonly HashSet<string> BesideTheCompiler = new() { "MW0011", "MW0050" };

    private sealed record Row(string Id, bool Warning, string Title, string Chapter, string Anchor, string Rejected, string? Instead);

    private static readonly Lazy<List<Row>> Rows = new(Read);

    private static List<Row> Read()
    {
        var chapter = Guide.Chapters.Single(c => c.Name == RulesChapter);
        var headings = Guide.Headings(chapter.Lines);
        var at = headings.Single(h => h.Level == 2 && h.Text == Heading);
        var next = headings.FirstOrDefault(h => h.Line > at.Line && h.Level <= 2);
        var end = next.Text == null ? chapter.Lines.Length : next.Line;
        var rows = new List<Row>();
        for (var i = at.Line + 1; i < end; i++)
        {
            var line = chapter.Lines[i];
            if (!line.StartsWith("| MW", StringComparison.Ordinal))
            {
                continue;
            }

            var cells = Regex.Split(line.Trim().Trim('|'), @"(?<!\\)\|").Select(c => c.Trim()).ToList();
            Assert.True(cells.Count == 4, "four cells: " + line);
            var rule = Regex.Match(cells[0], @"^(MW\d{4})( \(warning\))?$");
            Assert.True(rule.Success, "a rule's id, and (warning) for a warning: " + cells[0]);
            var link = Regex.Match(cells[1], @"^\[(.+)\]\((?:([a-z-]+)\.md)?#([^)]+)\)$");
            var title = Unescape(link.Success ? link.Groups[1].Value : cells[1]);
            var rejected = Code(cells[2]);
            Assert.True(rejected != null, rule.Groups[1].Value + " gives a rejected line in backticks");
            rows.Add(new Row(rule.Groups[1].Value, rule.Groups[2].Success, title, link.Success && link.Groups[2].Success ? link.Groups[2].Value : RulesChapter, link.Success ? link.Groups[3].Value : "", rejected!, Code(cells[3])));
        }

        return rows;
    }

    // The code a cell starts with, as GitHub shows it (\| is |); null for a cell that starts with words, which may name code further on.
    private static string? Code(string cell)
    {
        var match = Regex.Match(cell, "^`([^`]+)`");
        return match.Success ? match.Groups[1].Value.Replace(@"\|", "|") : null;
    }

    // Text as markdown shows it: a backslash before punctuation is dropped.
    private static string Unescape(string text) => Regex.Replace(text, @"\\([!-/:-@\[-`{-~])", "$1");

    private static List<DiagnosticDescriptor> Descriptors()
    {
        return typeof(Rules).GetFields(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)
            .Where(f => f.FieldType == typeof(DiagnosticDescriptor))
            .Select(f => (DiagnosticDescriptor)f.GetValue(null)!)
            .OrderBy(d => d.Id, StringComparer.Ordinal)
            .ToList();
    }

    [Fact]
    public void the_list_has_each_rule_once_by_number_and_no_other()
    {
        Assert.Equal(Descriptors().Select(d => d.Id), Rows.Value.Select(r => r.Id));
    }

    [Fact]
    public void each_row_gives_its_rules_title_and_marks_a_warning()
    {
        var rows = Rows.Value.ToDictionary(r => r.Id);
        var wrong = Descriptors()
            .Where(d => rows.ContainsKey(d.Id))
            .Where(d => rows[d.Id].Title != d.Title.ToString() || rows[d.Id].Warning != (d.DefaultSeverity == DiagnosticSeverity.Warning))
            .Select(d => d.Id + ": " + d.Title + (d.DefaultSeverity == DiagnosticSeverity.Warning ? " (warning)" : "") + ", the guide has " + rows[d.Id].Title + (rows[d.Id].Warning ? " (warning)" : ""))
            .ToList();

        Assert.Empty(wrong);
    }

    [Fact]
    public void each_title_leads_to_a_heading()
    {
        var anchors = Guide.ChapterHeadings().Select(h => (h.Chapter, h.Anchor)).ToHashSet();

        Assert.Empty(Rows.Value.Where(r => !anchors.Contains((r.Chapter, r.Anchor))).Select(r => r.Id + ": " + r.Chapter + ".md#" + r.Anchor).ToList());
    }

    public static IEnumerable<object[]> Ids() => Descriptors().Select(d => new object[] { d.Id });

    [Theory]
    [MemberData(nameof(Ids))]
    public void the_rejected_line_gets_its_rule(string id)
    {
        var row = Rows.Value.Single(r => r.Id == id);
        var (ids, errors) = MapCode.Diagnose(Source(row.Rejected));

        Assert.True(ids.Contains(id), id + " is not given for `" + row.Rejected + "`, which gets " + string.Join(", ", ids) + " " + string.Join("\n", errors));
        Assert.True(errors.Count == 0 || BesideTheCompiler.Contains(id), "`" + row.Rejected + "` does not build:\n" + string.Join("\n", errors));
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void the_line_to_write_instead_gets_no_rule(string id)
    {
        var row = Rows.Value.Single(r => r.Id == id);
        if (row.Instead == null)
        {
            return;
        }

        var (ids, errors) = MapCode.Diagnose(Source(row.Instead));

        Assert.True(ids.Count == 0 && errors.Count == 0, "`" + row.Instead + "` gets " + string.Join(", ", ids) + "\n" + string.Join("\n", errors));
    }

    /// <summary>
    /// A line as a file: statements go into a method with a player p and a unit u; anything else, which does not parse as
    /// statements, is a file's declarations, in a namespace of its own unless it declares one.
    /// </summary>
    private static string Source(string line)
    {
        var body = Usings + "namespace Map\n{\n    public static class Code\n    {\n        public static void Run(Player p, Unit u)\n        {\n" + line + "\n        }\n    }\n}\n";
        if (!CSharpSyntaxTree.ParseText(body, new CSharpParseOptions(LanguageVersion.Latest)).GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error))
        {
            return body;
        }

        return line.Contains("namespace ", StringComparison.Ordinal)
            ? Usings + line + "\n"
            : Usings + "namespace Map\n{\n" + line + "\n}\n";
    }
}
