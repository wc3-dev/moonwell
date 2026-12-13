using System.Globalization;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>The MDL text of a model: the pieces of the text and the elements over them. Edits change the pieces, so the rest of the text stays as read.</summary>
internal sealed class MdlModelStore : ModelStore
{
    // The blocks that are nodes, which number the pivots in the order they are written unless a node says ObjectId.
    private static readonly string[] NodeNames =
    [
        "Bone", "Light", "Helper", "Attachment", "ParticleEmitter", "ParticleEmitter2", "ParticleEmitterPopcorn",
        "RibbonEmitter", "EventObject", "CollisionShape",
    ];

    private readonly List<MdlLightStore> lights = [];
    private readonly bool bom;

    public MdlModelStore(MdlDocument document, bool bom)
    {
        Document = document;
        this.bom = bom;
        foreach (var element in document.Elements)
        {
            if (!element.IsBlock || element.Name.Length == 0)
            {
                throw new LightModelException($"This is not MDL: expected a block such as 'Version {{ ... }}' here, found '{Shorten(element.Text)}'.", element.Line);
            }
        }

        if (Block("Version") is null)
        {
            throw new LightModelException("This is not MDL: the text has no Version block.", document.Elements.Count > 0 ? document.Elements[0].Line : 1);
        }

        foreach (var element in document.Elements.Where(element => element.Name == "Light"))
        {
            lights.Add(new MdlLightStore(this, element));
        }
    }

    public MdlDocument Document { get; }

    public override LightModelFormat Format => LightModelFormat.Mdl;

    public override int? FormatVersion
    {
        get => IntChild(Block("Version"), "FormatVersion");
        set => SetIntChild(Block("Version"), "FormatVersion", value);
    }

    public override string? Name
    {
        get => Block("Model") is { } model && model.Head.FirstOrDefault(token => token.Kind == TokenKind.String) is { } token ? Unquote(token.Text) : null;
        set
        {
            var token = Block("Model")?.Head.FirstOrDefault(token => token.Kind == TokenKind.String)
                ?? throw new InvalidOperationException("The model has no Model \"name\" block.");
            token.Text = Quote(value!);
        }
    }

    public override int? NumLights
    {
        get => IntChild(Block("Model"), "NumLights");
        set => SetIntChild(Block("Model"), "NumLights", value);
    }

    public override int? BlendTime
    {
        get => IntChild(Block("Model"), "BlendTime");
        set => SetIntChild(Block("Model"), "BlendTime", value);
    }

    public override int SequenceCount => Anims().Count;

    public override IReadOnlyList<int> GlobalSequences =>
        [.. (Block("GlobalSequences")?.FindAll("Duration") ?? []).Select(duration => LightValues.ParseInt(duration.Head[^1]))];

    public override IReadOnlyList<LightStore> Lights => lights;

    public override string SequenceName(int index) =>
        Anims()[index].Head.FirstOrDefault(token => token.Kind == TokenKind.String) is { } token ? Unquote(token.Text) : string.Empty;

    public override void SetSequenceName(int index, string name) =>
        (Anims()[index].Head.FirstOrDefault(token => token.Kind == TokenKind.String)
            ?? throw new InvalidOperationException("The sequence has no name in quotes.")).Text = Quote(name);

    public override int SequenceStart(int index) => LightValues.ParseInt(Interval(index)[0]);

    public override int SequenceEnd(int index) => LightValues.ParseInt(Interval(index)[1]);

    public override void SetSequenceInterval(int index, int start, int end)
    {
        var tokens = Interval(index);
        SetInt(tokens[0], start);
        SetInt(tokens[1], end);
    }

    public override void SetGlobalSequence(int index, int duration)
    {
        var durations = Block("GlobalSequences")?.FindAll("Duration").ToList() ?? [];
        if ((uint)index >= (uint)durations.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The model has {durations.Count} global sequence(s).");
        }

        SetInt(durations[index].Head[^1], duration);
    }

    public override byte[] Write()
    {
        var text = Encoding.UTF8.GetBytes(Document.ToString());
        return bom ? [.. Encoding.UTF8.Preamble, .. text] : text;
    }

    /// <summary>The pivot of a node: the one at its ObjectId, or its place among the nodes when it says none.</summary>
    public MdlElement? PivotElement(MdlElement node)
    {
        var id = node.Find("ObjectId") is { IsBlock: false, Head.Count: 2 } objectId
            ? LightValues.ParseInt(objectId.Head[1])
            : Document.Elements.Where(element => NodeNames.Contains(element.Name)).ToList().IndexOf(node);
        var kids = Block("PivotPoints")?.Kids;
        return kids is not null && (uint)id < (uint)kids.Count ? kids[id] : null;
    }

    public static string Quote(string text)
    {
        if (text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
        {
            throw new ArgumentException("A name cannot hold a quote or a line break.", nameof(text));
        }

        return "\"" + text + "\"";
    }

    public static string Unquote(string text) => text[1..^1];

    public static void SetInt(Token token, int value)
    {
        if (LightValues.ParseInt(token) != value)
        {
            token.Text = value.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static string Shorten(string text) => text.Length <= 30 ? text : text[..30] + "...";

    private MdlElement? Block(string name) => Document.Elements.FirstOrDefault(element => element.Name == name);

    private List<MdlElement> Anims() => [.. Block("Sequences")?.FindAll("Anim") ?? []];

    private List<Token> Interval(int index)
    {
        var anims = Anims();
        if ((uint)index >= (uint)anims.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The model has {anims.Count} sequence(s).");
        }

        var tokens = anims[index].Find("Interval") is { } interval ? LightValues.ValueTokens(interval, 0) : [];
        return tokens.Count == 2
            ? tokens
            : throw new LightModelException("A sequence's Interval does not hold two numbers.", anims[index].Line);
    }

    private static int? IntChild(MdlElement? block, string name) =>
        block?.Find(name) is { IsBlock: false, Head.Count: 2 } child ? LightValues.ParseInt(child.Head[1]) : null;

    private void SetIntChild(MdlElement? block, string name, int? value)
    {
        if (block is null)
        {
            throw new InvalidOperationException("The model has no such block.");
        }

        ArgumentNullException.ThrowIfNull(value);
        if (block.Find(name) is { IsBlock: false, Head.Count: 2 } child)
        {
            SetInt(child.Head[1], value.Value);
            return;
        }

        var after = block.Kids.Count > 0 ? block.Kids[^1] : null;
        var indent = block.Kids.Count > 0 ? Document.IndentOf(block.Kids[0]) : Document.IndentOf(block) + "\t";
        Document.InsertAfter(block, after, $"{name} {value.Value.ToString(CultureInfo.InvariantCulture)},", indent);
    }
}

/// <summary>One light of an MDL text.</summary>
internal sealed class MdlLightStore(MdlModelStore model, MdlElement element) : LightStore
{
    public override MdlElement? Element => element;

    public override string? Name
    {
        get => element.Head.FirstOrDefault(token => token.Kind == TokenKind.String) is { } token ? MdlModelStore.Unquote(token.Text) : null;
        set => (element.Head.FirstOrDefault(token => token.Kind == TokenKind.String)
            ?? throw new InvalidOperationException("The light has no name in quotes.")).Text = MdlModelStore.Quote(value!);
    }

    public override LightType? Type
    {
        get => TypeElement() is { } type ? Enum.Parse<LightType>(type.Head[0].Text) : null;
        set => (TypeElement() ?? throw new InvalidOperationException("The light has no type."))
            .Head[0].Text = value!.Value.ToString();
    }

    public override int? ObjectId =>
        element.Find("ObjectId") is { IsBlock: false, Head.Count: 2 } child ? LightValues.ParseInt(child.Head[1]) : null;

    public override float[]? Pivot =>
        model.PivotElement(element) is { } pivot ? [.. LightValues.ValueTokens(pivot, 0).Select(LightValues.ParseFloat)] : null;

    public override void SetPivot(float[] value)
    {
        var pivot = model.PivotElement(element) ?? throw new InvalidOperationException("The model has no pivot point for this light.");
        var tokens = LightValues.ValueTokens(pivot, 0);
        if (tokens.Count != value.Length)
        {
            throw new LightModelException($"A pivot point here has {tokens.Count} number(s), not {value.Length}.", pivot.Line);
        }

        for (var i = 0; i < value.Length; i++)
        {
            LightValues.SetNumber(tokens[i], LightValues.ParseFloat(tokens[i]), value[i]);
        }
    }

    public override bool Has(string name) => element.Find(name) is not null;

    public override LightValueData? Get(string name) => element.Find(name) is { } found ? ReadData(name, found) : null;

    public override void SetStatic(string name, float[] values)
    {
        var found = element.Find(name);
        if (found is { IsStatic: true } && ReadStatic(name, found) is { } old && old.Length == values.Length)
        {
            var tokens = LightValues.ValueTokens(found, 2);
            for (var i = 0; i < values.Length; i++)
            {
                LightValues.SetNumber(tokens[i], old[i], values[i]);
            }

            return;
        }

        Write(name, LightValueData.Of(values));
    }

    public override void SetTrack(string name, LightTrack track) => Write(name, LightValueData.Of(track));

    public override void SetKeyTime(string name, int index, int time) => MdlModelStore.SetInt(KeyElement(name, index).Head[0], time);

    public override void SetKeyPart(string name, int index, KeyPart part, float[] value)
    {
        var target = part == KeyPart.Value ? KeyElement(name, index) : Tangent(name, index, part == KeyPart.InTan ? "InTan" : "OutTan");
        var tokens = LightValues.ValueTokens(target, part == KeyPart.Value ? 2 : 1);
        if (tokens.Count != value.Length)
        {
            throw new LightModelException($"The numbers here are {tokens.Count}, not {value.Length}.", target.Line);
        }

        for (var i = 0; i < value.Length; i++)
        {
            LightValues.SetNumber(tokens[i], LightValues.ParseFloat(tokens[i]), value[i]);
        }
    }

    /// <summary>The text of a value in the form the editor's sample has it: <paramref name="indent"/> is the indent of its first line.</summary>
    public static string Text(string name, LightValueData data, string indent, string ending)
    {
        var text = new StringBuilder();
        if (data.Static is { } values)
        {
            text.Append("static ").Append(name).Append(' ');
            text.Append(values.Length == 1 ? LightModel.FormatNumber(values[0]) : Block(values)).Append(',');
            return text.ToString();
        }

        var track = data.Track!;
        var inner = indent + "\t";
        var deeper = indent + "\t\t";
        text.Append(name).Append(' ').Append(track.Keys.Count.ToString(CultureInfo.InvariantCulture)).Append(" {").Append(ending);
        text.Append(inner).Append(track.Interpolation).Append(',').Append(ending);
        if (track.GlobalSeqId is { } sequence)
        {
            text.Append(inner).Append("GlobalSeqId ").Append(sequence.ToString(CultureInfo.InvariantCulture)).Append(',').Append(ending);
        }

        foreach (var key in track.Keys)
        {
            text.Append(inner).Append(key.Time.ToString(CultureInfo.InvariantCulture)).Append(": ").Append(Block(key.Value)).Append(',').Append(ending);
            if (track.Interpolation is LightInterpolation.Hermite or LightInterpolation.Bezier)
            {
                text.Append(deeper).Append("InTan ").Append(Block(key.InTan!)).Append(',').Append(ending);
                text.Append(deeper).Append("OutTan ").Append(Block(key.OutTan!)).Append(',').Append(ending);
            }
        }

        text.Append(indent).Append('}');
        return text.ToString();
    }

    // One number is written bare ("InTan 0"), several in braces ("InTan { 0, 0, 0 }"), as the editor's sample has them.
    public static string Block(float[] values) =>
        values.Length == 1 ? LightModel.FormatNumber(values[0]) : "{ " + string.Join(", ", values.Select(LightModel.FormatNumber)) + " }";

    private static LightValueData ReadData(string name, MdlElement found) =>
        found.IsStatic ? LightValueData.Of(ReadStatic(name, found)!) : LightValueData.Of(ReadTrack(name, found));

    private static float[]? ReadStatic(string name, MdlElement found)
    {
        var tokens = LightValues.ValueTokens(found, 2);
        if (tokens.Count == 0)
        {
            throw new LightModelException($"static {name} has no value.", found.Line);
        }

        return [.. tokens.Select(LightValues.ParseFloat)];
    }

    private static LightTrack ReadTrack(string name, MdlElement found)
    {
        if (!found.IsBlock)
        {
            throw new LightModelException($"{name} is neither static nor a key track.", found.Line);
        }

        LightInterpolation? interpolation = null;
        int? sequence = null;
        var keys = new List<LightKey>();
        var kids = found.Kids;
        for (var i = 0; i < kids.Count; i++)
        {
            var kid = kids[i];
            if (!kid.IsBlock && kid.Head.Count == 1 && Enum.TryParse<LightInterpolation>(kid.Name, false, out var kind))
            {
                interpolation = kind;
            }
            else if (kid.Name == "GlobalSeqId" && !kid.IsBlock && kid.Head.Count == 2)
            {
                sequence = LightValues.ParseInt(kid.Head[1]);
            }
            else if (IsKey(kid))
            {
                float[]? inTan = null;
                float[]? outTan = null;
                for (var j = i + 1; j < kids.Count && !IsKey(kids[j]); j++)
                {
                    if (kids[j].Name == "InTan")
                    {
                        inTan = [.. LightValues.ValueTokens(kids[j], 1).Select(LightValues.ParseFloat)];
                    }
                    else if (kids[j].Name == "OutTan")
                    {
                        outTan = [.. LightValues.ValueTokens(kids[j], 1).Select(LightValues.ParseFloat)];
                    }
                }

                keys.Add(new LightKey(LightValues.ParseInt(kid.Head[0]), [.. LightValues.ValueTokens(kid, 2).Select(LightValues.ParseFloat)], inTan, outTan));
            }
        }

        return interpolation is null
            ? throw new LightModelException($"The key track {name} has none of DontInterp, Linear, Hermite and Bezier.", found.Line)
            : new LightTrack(interpolation.Value, sequence, keys);
    }

    private static bool IsKey(MdlElement kid) => kid.Head.Count >= 2 && kid.Head[0].Kind == TokenKind.Number && kid.Head[1].Is(':');

    private MdlElement? TypeElement() =>
        element.Kids.FirstOrDefault(kid => !kid.IsBlock && kid.Head.Count == 1 && Enum.TryParse<LightType>(kid.Name, false, out _));

    private MdlElement KeyElement(string name, int index)
    {
        var track = element.Find(name);
        if (track is null || track.IsStatic)
        {
            throw new InvalidOperationException($"{name} is not a key track.");
        }

        var keys = track.Kids.Where(IsKey).ToList();
        return (uint)index < (uint)keys.Count
            ? keys[index]
            : throw new ArgumentOutOfRangeException(nameof(index), index, $"{name} has {keys.Count} key(s).");
    }

    private MdlElement Tangent(string name, int index, string tangent)
    {
        var track = element.Find(name)!;
        var key = KeyElement(name, index);
        for (var at = track.Kids.IndexOf(key) + 1; at < track.Kids.Count && !IsKey(track.Kids[at]); at++)
        {
            if (track.Kids[at].Name == tangent)
            {
                return track.Kids[at];
            }
        }

        throw new InvalidOperationException($"Key {index} of {name} has no {tangent}.");
    }

    // Writes the value over the old element (in its indent), or inserts it where the editor's order puts it.
    private void Write(string name, LightValueData data)
    {
        var document = model.Document;
        var found = element.Find(name);
        if (found is not null)
        {
            document.Replace(found, Text(name, data, document.IndentOf(found), document.LineEnding));
            return;
        }

        var indent = element.Kids.Count > 0 ? document.IndentOf(element.Kids[0]) : document.IndentOf(element) + "\t";
        document.InsertAfter(element, PreviousInOrder(name), Text(name, data, indent, document.LineEnding), indent);
    }

    // The element a new value goes after: the nearest value before it in the sample's order that the light has, else its type, else nothing (first).
    private MdlElement? PreviousInOrder(string name)
    {
        var order = LightValueNames.All.Select(entry => entry.Name).ToList();
        for (var i = order.IndexOf(name) - 1; i >= 0; i--)
        {
            if (element.Find(order[i]) is { } previous)
            {
                return previous;
            }
        }

        return TypeElement();
    }
}
