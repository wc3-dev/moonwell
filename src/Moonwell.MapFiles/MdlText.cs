using System.Text;

namespace Moonwell.MapFiles;

/// <summary>What a piece of an MDL text is.</summary>
internal enum TokenKind
{
    Space,
    Comment,
    Word,
    Number,
    String,
    Punct,
}

/// <summary>One piece of the text, kept exactly as written; a number's text is what an edit replaces.</summary>
internal sealed class Token(TokenKind kind, string text, int line)
{
    public TokenKind Kind { get; } = kind;

    public string Text { get; set; } = text;

    public int Line { get; set; } = line;

    public bool Is(char punct) => Kind == TokenKind.Punct && Text[0] == punct;
}

/// <summary>
/// One element of an MDL text, read without knowing what it means: a header (the words, numbers, strings and colons
/// before the brace or comma), then either a block between braces with the elements inside it or nothing, then the
/// comma that ends it when there is one. <c>Light "FDirectSun" { ... }</c>, <c>static Intensity 1.3,</c>,
/// <c>333: { 0.8, 0.5, 0.3 },</c> and the block <c>{ 30.4879, -24.1937, 444.411 }</c> are each one element.
/// Everything the typed <see cref="LightModel"/> does not know stays here, so it is reachable and written back as read.
/// </summary>
public sealed class MdlElement
{
    private readonly MdlDocument document;

    internal MdlElement(MdlDocument document) => this.document = document;

    internal List<Token> Head { get; set; } = [];

    internal Token? Open { get; set; }

    internal Token? Close { get; set; }

    internal Token? Comma { get; set; }

    internal List<MdlElement> Kids { get; set; } = [];

    /// <summary>The first word of the header (<c>Light</c>, <c>static</c>, <c>InTan</c>), or an empty text when it has none.</summary>
    public string Name => Head.Count > 0 && Head[0].Kind == TokenKind.Word ? Head[0].Text : string.Empty;

    /// <summary>The header's pieces as written: <c>Light</c>, <c>"FDirectSun"</c>; <c>333</c>, <c>:</c>.</summary>
    public IReadOnlyList<string> Header => [.. Head.Select(token => token.Text)];

    /// <summary>Whether the element has a block between braces.</summary>
    public bool IsBlock => Open is not null;

    /// <summary>The elements inside the block, empty for an element without one.</summary>
    public IReadOnlyList<MdlElement> Children => Kids;

    /// <summary>The line of its first piece, counted from 1.</summary>
    public int Line => First.Line;

    /// <summary>The text of the element as written, from its first piece to its last (its comma too), comments inside included.</summary>
    public string Text
    {
        get
        {
            var tokens = document.Tokens;
            var from = tokens.IndexOf(First);
            var to = tokens.IndexOf(Last);
            var text = new StringBuilder();
            for (var i = from; i <= to; i++)
            {
                text.Append(tokens[i].Text);
            }

            return text.ToString();
        }
    }

    internal Token First => Head.Count > 0 ? Head[0] : Open!;

    internal Token Last => Comma ?? Close ?? Head[^1];

    /// <summary>The first child named <paramref name="name"/> (a <c>static Name</c> child counts as named <c>Name</c>), or null.</summary>
    public MdlElement? Find(string name) => Kids.FirstOrDefault(kid => kid.Matches(name));

    /// <summary>Every child named <paramref name="name"/>, in the order written.</summary>
    public IEnumerable<MdlElement> FindAll(string name) => Kids.Where(kid => kid.Matches(name));

    internal bool Matches(string name) =>
        Head.Count > 0 && (Head[0].Text == name || (Head[0].Text == "static" && Head.Count > 1 && Head[1].Text == name));

    internal bool IsStatic => Head.Count > 0 && Head[0].Text == "static";
}

/// <summary>The text's pieces in order and the elements built over them; an edit changes the pieces and the elements together.</summary>
internal sealed class MdlDocument
{
    private const int MaxDepth = 64;

    private MdlDocument(List<Token> tokens)
    {
        Tokens = tokens;
        var significant = tokens.Where(token => token.Kind is not (TokenKind.Space or TokenKind.Comment)).ToList();
        var at = 0;
        Elements = ParseElements(significant, ref at, null, 0);
        LineEnding = FindLineEnding(tokens);
    }

    public List<Token> Tokens { get; }

    public List<MdlElement> Elements { get; }

    public string LineEnding { get; }

    public static MdlDocument Parse(string text) => new(Lex(text));

    public override string ToString()
    {
        var text = new StringBuilder();
        foreach (var token in Tokens)
        {
            text.Append(token.Text);
        }

        return text.ToString();
    }

    /// <summary>Replaces the element's text with <paramref name="text"/> (one element); the element object stays and takes the new content.</summary>
    public void Replace(MdlElement target, string text)
    {
        var (tokens, element) = ParseFragment(text);
        var from = Tokens.IndexOf(target.First);
        var to = Tokens.IndexOf(target.Last);
        Tokens.RemoveRange(from, to - from + 1);
        Tokens.InsertRange(from, tokens);
        target.Head = element.Head;
        target.Open = element.Open;
        target.Close = element.Close;
        target.Comma = element.Comma;
        target.Kids = element.Kids;
        Renumber();
    }

    /// <summary>
    /// Inserts one element (<paramref name="text"/>) on a line of its own after <paramref name="after"/>, or first in
    /// <paramref name="parent"/>'s block (a null <paramref name="parent"/> is the top level) when <paramref name="after"/> is null.
    /// </summary>
    public MdlElement InsertAfter(MdlElement? parent, MdlElement? after, string text, string indent)
    {
        var (tokens, element) = ParseFragment(text);
        var siblings = parent is null ? Elements : parent.Kids;
        Token anchor;
        if (after is not null)
        {
            if (!after.IsBlock && after.Comma is null)
            {
                // A last element written without its comma: the new one needs it to be a separate element.
                var comma = new Token(TokenKind.Punct, ",", after.Line);
                Tokens.Insert(Tokens.IndexOf(after.Last) + 1, comma);
                after.Comma = comma;
            }

            anchor = after.Last;
        }
        else
        {
            anchor = parent!.Open!;
        }

        var inserted = new List<Token> { new(TokenKind.Space, LineEnding + indent, 0) };
        inserted.AddRange(tokens);
        Tokens.InsertRange(Tokens.IndexOf(anchor) + 1, inserted);
        siblings.Insert(after is null ? 0 : siblings.IndexOf(after) + 1, element);
        Renumber();
        return element;
    }

    /// <summary>The indent of the line the element starts on (the spaces and tabs before it), empty when it does not start a line.</summary>
    public string IndentOf(MdlElement element)
    {
        var at = Tokens.IndexOf(element.First);
        if (at > 0 && Tokens[at - 1].Kind == TokenKind.Space)
        {
            var space = Tokens[at - 1].Text;
            var newline = space.LastIndexOf('\n');
            return newline >= 0 ? space[(newline + 1)..] : string.Empty;
        }

        return string.Empty;
    }

    private static string FindLineEnding(List<Token> tokens)
    {
        foreach (var token in tokens)
        {
            if (token.Kind is TokenKind.Space or TokenKind.Comment)
            {
                var newline = token.Text.IndexOf('\n');
                if (newline >= 0)
                {
                    return newline > 0 && token.Text[newline - 1] == '\r' ? "\r\n" : "\n";
                }
            }
        }

        return "\n";
    }

    private void Renumber()
    {
        var line = 1;
        foreach (var token in Tokens)
        {
            token.Line = line;
            if (token.Kind is TokenKind.Space or TokenKind.Comment)
            {
                line += token.Text.Count(c => c == '\n');
            }
        }
    }

    private (List<Token> Tokens, MdlElement Element) ParseFragment(string text)
    {
        var tokens = Lex(text);
        var significant = tokens.Where(token => token.Kind is not (TokenKind.Space or TokenKind.Comment)).ToList();
        var at = 0;
        var elements = ParseElements(significant, ref at, null, 0);
        if (elements.Count != 1)
        {
            throw new InvalidOperationException("The text is not one MDL element.");
        }

        return (tokens, elements[0]);
    }

    private List<MdlElement> ParseElements(List<Token> tokens, ref int at, Token? opener, int depth)
    {
        if (depth > MaxDepth)
        {
            throw new LightModelException($"Braces nest deeper than {MaxDepth} levels.", tokens[at].Line);
        }

        var elements = new List<MdlElement>();
        while (at < tokens.Count)
        {
            var token = tokens[at];
            if (token.Is('}'))
            {
                if (opener is null)
                {
                    throw new LightModelException("A '}' closes no block.", token.Line);
                }

                return elements;
            }

            var element = new MdlElement(this);
            while (at < tokens.Count && !tokens[at].Is('{') && !tokens[at].Is('}') && !tokens[at].Is(','))
            {
                element.Head.Add(tokens[at++]);
            }

            if (at < tokens.Count && tokens[at].Is('{'))
            {
                element.Open = tokens[at++];
                element.Kids = ParseElements(tokens, ref at, element.Open, depth + 1);
                if (at >= tokens.Count)
                {
                    throw new LightModelException("A '{' is never closed.", element.Open.Line);
                }

                element.Close = tokens[at++];
            }
            else if (element.Head.Count == 0)
            {
                throw new LightModelException("A ',' with nothing before it.", tokens[at].Line);
            }

            if (at < tokens.Count && tokens[at].Is(','))
            {
                element.Comma = tokens[at++];
            }

            elements.Add(element);
        }

        if (opener is not null)
        {
            throw new LightModelException("A '{' is never closed.", opener.Line);
        }

        return elements;
    }

    private static List<Token> Lex(string text)
    {
        var tokens = new List<Token>();
        var line = 1;
        var i = 0;
        while (i < text.Length)
        {
            var c = text[i];
            var start = i;
            if (char.IsWhiteSpace(c))
            {
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }

                Add(TokenKind.Space);
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '/')
            {
                while (i < text.Length && text[i] != '\n' && text[i] != '\r')
                {
                    i++;
                }

                Add(TokenKind.Comment);
            }
            else if (c == '/' && i + 1 < text.Length && text[i + 1] == '*')
            {
                var end = text.IndexOf("*/", i + 2, StringComparison.Ordinal);
                if (end < 0)
                {
                    throw new LightModelException("A '/*' comment is never closed.", line);
                }

                i = end + 2;
                Add(TokenKind.Comment);
            }
            else if (c == '"')
            {
                i++;
                while (i < text.Length && text[i] != '"' && text[i] != '\n' && text[i] != '\r')
                {
                    i++;
                }

                if (i >= text.Length || text[i] != '"')
                {
                    throw new LightModelException("A text in quotes is not closed on its line.", line);
                }

                i++;
                Add(TokenKind.String);
            }
            else if (char.IsAsciiLetter(c) || c == '_')
            {
                while (i < text.Length && (char.IsAsciiLetterOrDigit(text[i]) || text[i] == '_'))
                {
                    i++;
                }

                Add(TokenKind.Word);
            }
            else if (char.IsAsciiDigit(c) || c == '-' || c == '+' || c == '.')
            {
                i = ScanNumber(text, i, line);
                Add(TokenKind.Number);
            }
            else if (c is '{' or '}' or ',' or ':')
            {
                i++;
                Add(TokenKind.Punct);
            }
            else
            {
                throw new LightModelException($"This is not MDL: unexpected character '{Printable(c)}'.", line);
            }

            void Add(TokenKind kind)
            {
                var piece = text[start..i];
                tokens.Add(new Token(kind, piece, line));
                if (kind is TokenKind.Space or TokenKind.Comment)
                {
                    line += piece.Count(ch => ch == '\n');
                }
            }
        }

        return tokens;
    }

    private static int ScanNumber(string text, int i, int line)
    {
        var start = i;
        if (text[i] is '-' or '+')
        {
            i++;
        }

        var digits = 0;
        while (i < text.Length && char.IsAsciiDigit(text[i]))
        {
            i++;
            digits++;
        }

        if (i < text.Length && text[i] == '.')
        {
            i++;
            while (i < text.Length && char.IsAsciiDigit(text[i]))
            {
                i++;
                digits++;
            }
        }

        if (digits == 0)
        {
            throw new LightModelException($"This is not MDL: '{text[start]}' does not start a number.", line);
        }

        if (i < text.Length && (text[i] == 'e' || text[i] == 'E'))
        {
            var at = i + 1;
            if (at < text.Length && text[at] is '-' or '+')
            {
                at++;
            }

            if (at < text.Length && char.IsAsciiDigit(text[at]))
            {
                while (at < text.Length && char.IsAsciiDigit(text[at]))
                {
                    at++;
                }

                i = at;
            }
        }

        return i;
    }

    private static string Printable(char c) => char.IsControl(c) ? $"U+{(int)c:X4}" : c.ToString();
}
