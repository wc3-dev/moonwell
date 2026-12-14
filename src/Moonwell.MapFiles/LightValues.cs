using System.Globalization;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>The kind of a light, as the MDL text names it.</summary>
public enum LightType
{
    /// <summary><c>Omnidirectional</c>: shines in every direction from its pivot. Not seen in the editor's sample.</summary>
    Omnidirectional,

    /// <summary><c>Directional</c>: the sun. The only kind in the editor's sample and in the game's day and night models.</summary>
    Directional,

    /// <summary><c>Ambient</c>. Not seen in the editor's sample.</summary>
    Ambient,
}

/// <summary>How a key track runs between its keys: the word at the top of the track.</summary>
public enum LightInterpolation
{
    /// <summary><c>DontInterp</c>: a key holds until the next. Has no tangents.</summary>
    DontInterp,

    /// <summary><c>Linear</c>: a straight line between keys. Has no tangents.</summary>
    Linear,

    /// <summary><c>Hermite</c>: a curve with an <c>InTan</c> and an <c>OutTan</c> at each key.</summary>
    Hermite,

    /// <summary><c>Bezier</c>: a curve with an <c>InTan</c> and an <c>OutTan</c> at each key. Not seen in the editor's sample.</summary>
    Bezier,
}

/// <summary>
/// One key of a track: the time (in the model's own milliseconds, within its sequence or global sequence), the value
/// (one number for a scalar, three for a colour, four for a rotation) and, for a Hermite or Bezier track, its two tangents.
/// </summary>
public sealed class LightKey
{
    /// <summary>A key; <paramref name="inTan"/> and <paramref name="outTan"/> are null for a track without tangents.</summary>
    public LightKey(int time, float[] value, float[]? inTan = null, float[]? outTan = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        Time = time;
        Value = value;
        InTan = inTan;
        OutTan = outTan;
    }

    /// <summary>
    /// A key of a colour track from red, green and blue, stored blue, green, red as every track holds it, in MDL and in MDX
    /// (seen in the game 12-14; see <see cref="ModelLight.Color"/>). The tangents, when given, are red, green, blue too and are stored in the same order.
    /// </summary>
    public static LightKey FromRgb(int time, float red, float green, float blue, float[]? inTan = null, float[]? outTan = null)
    {
        if (inTan is not null && inTan.Length != 3)
        {
            throw new ArgumentException("A colour's in tangent has three numbers.", nameof(inTan));
        }

        if (outTan is not null && outTan.Length != 3)
        {
            throw new ArgumentException("A colour's out tangent has three numbers.", nameof(outTan));
        }

        return new LightKey(time, [blue, green, red], inTan is null ? null : [inTan[2], inTan[1], inTan[0]], outTan is null ? null : [outTan[2], outTan[1], outTan[0]]);
    }

    /// <summary>The key's time.</summary>
    public int Time { get; }

    /// <summary>The key's value.</summary>
    public float[] Value { get; }

    /// <summary>The tangent coming in, null when the track has none.</summary>
    public float[]? InTan { get; }

    /// <summary>The tangent going out, null when the track has none.</summary>
    public float[]? OutTan { get; }
}

/// <summary>A key track: how it runs, the global sequence that times it (null when the model's sequence does), and its keys.</summary>
public sealed class LightTrack
{
    /// <summary>A track.</summary>
    public LightTrack(LightInterpolation interpolation, int? globalSeqId, IReadOnlyList<LightKey> keys)
    {
        ArgumentNullException.ThrowIfNull(keys);
        Interpolation = interpolation;
        GlobalSeqId = globalSeqId;
        Keys = keys;
    }

    /// <summary>How the track runs between its keys.</summary>
    public LightInterpolation Interpolation { get; }

    /// <summary>The index of the global sequence that times the track, or null (the <c>GlobalSeqId</c> line is not there).</summary>
    public int? GlobalSeqId { get; }

    /// <summary>The keys, in the order written.</summary>
    public IReadOnlyList<LightKey> Keys { get; }
}

/// <summary>A value of a light: either static (<see cref="Static"/>) or a key track (<see cref="Track"/>), never both.</summary>
public sealed class LightValueData
{
    private LightValueData(float[]? staticValue, LightTrack? track)
    {
        Static = staticValue;
        Track = track;
    }

    /// <summary>The static value (one number, three for a colour, four for a rotation), null for a track.</summary>
    public float[]? Static { get; }

    /// <summary>The key track, null for a static value.</summary>
    public LightTrack? Track { get; }

    /// <summary>Whether the value is static.</summary>
    public bool IsStatic => Static is not null;

    /// <summary>A static value.</summary>
    public static LightValueData Of(params float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        return new LightValueData(values, null);
    }

    /// <summary>
    /// A static colour from red, green and blue, held blue, green, red as the API does. It is right for an MDL model and for
    /// an MDX model, whose static field the store reverses (seen in the game 12-14; see <see cref="ModelLight.Color"/>).
    /// </summary>
    public static LightValueData OfRgb(float red, float green, float blue) => Of(blue, green, red);

    /// <summary>A key track.</summary>
    public static LightValueData Of(LightTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        return new LightValueData(null, track);
    }
}

/// <summary>
/// One value of a light, found by its name each time it is used (so it stays right while the model is edited): whether
/// the light has it, whether it is static or a key track, and the way to set it. A set changes only what changed:
/// a changed number replaces that number (its text in MDL, its four bytes in MDX), a value set to what it already is
/// is left alone, and a new shape (static to track, other keys) rewrites that one value and nothing around it.
/// </summary>
public sealed class LightValue
{
    private readonly ModelLight light;

    internal LightValue(ModelLight light, string name, int components)
    {
        this.light = light;
        Name = name;
        Components = components;
    }

    /// <summary>The MDL name: <c>Color</c>, <c>AttenuationStart</c>. The MDX form has the same values under the same names.</summary>
    public string Name { get; }

    /// <summary>How many numbers one value has: 1 for a scalar, 3 for a colour, translation or scaling, 4 for the rotation.</summary>
    public int Components { get; }

    /// <summary>Whether the light has the value at all (in an MDX model the static values are always there).</summary>
    public bool Exists => light.Store.Has(Name);

    /// <summary>Whether the value is there and static.</summary>
    public bool IsStatic => Data is { IsStatic: true };

    /// <summary>Whether the value is there and a key track.</summary>
    public bool IsTrack => Data is { IsStatic: false };

    /// <summary>
    /// The value as it is stored now; null when the light does not have it.
    /// Throws a <see cref="LightModelException"/> when what is stored is not a static value or a key track.
    /// </summary>
    public LightValueData? Data => light.Store.Get(Name);

    /// <summary>The static value, null when absent or a track.</summary>
    public float[]? Static => Data?.Static;

    /// <summary>The key track, null when absent or static.</summary>
    public LightTrack? Track => Data?.Track;

    /// <summary>
    /// Sets a static value; a colour is blue, green, red whatever the form. A value already static changes only the numbers that differ. An MDX model's translation,
    /// rotation, scaling and visibility have no static form (an <see cref="InvalidOperationException"/>).
    /// </summary>
    public void SetStatic(params float[] values)
    {
        ArgumentNullException.ThrowIfNull(values);
        CheckLength(values, "value");
        light.Store.SetStatic(Name, values);
    }

    /// <summary>
    /// Sets a key track: written new, in the form the editor's sample has. An MDX model has a track only for the values
    /// that have a track tag in the format (not the shadow values, the falloffs or the damping): an <see cref="InvalidOperationException"/> otherwise.
    /// </summary>
    public void SetTrack(LightTrack track)
    {
        ArgumentNullException.ThrowIfNull(track);
        Validate(track);
        light.Store.SetTrack(Name, track);
    }

    /// <summary>
    /// Sets a static colour from red, green and blue, held blue, green, red as the API does; it is right for an MDL and an
    /// MDX model (see <see cref="ModelLight.Color"/>). Only <c>Color</c> and <c>AmbColor</c> are colours: another value
    /// throws an <see cref="InvalidOperationException"/>. Seen in the game 12-14 for both colours (Reforged graphics; classic
    /// graphics were not looked at).
    /// </summary>
    public void SetStaticRgb(float red, float green, float blue)
    {
        if (Name is not ("Color" or "AmbColor"))
        {
            throw new InvalidOperationException($"{Name} is not a colour.");
        }

        SetStatic(blue, green, red);
    }

    /// <summary>Sets the value to <paramref name="data"/>, static or a track.</summary>
    public void Set(LightValueData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (data.Static is { } values)
        {
            SetStatic(values);
        }
        else
        {
            SetTrack(data.Track!);
        }
    }

    /// <summary>Changes the time of key <paramref name="index"/> of the track; only that number changes.</summary>
    public void SetKeyTime(int index, int time) => light.Store.SetKeyTime(Name, index, time);

    /// <summary>Changes the value of key <paramref name="index"/>; only the numbers that differ change.</summary>
    public void SetKeyValue(int index, params float[] value)
    {
        CheckLength(value, "key value");
        light.Store.SetKeyPart(Name, index, KeyPart.Value, value);
    }

    /// <summary>Changes the in tangent of key <paramref name="index"/>; the track must be Hermite or Bezier.</summary>
    public void SetKeyInTan(int index, params float[] value)
    {
        CheckLength(value, "InTan");
        light.Store.SetKeyPart(Name, index, KeyPart.InTan, value);
    }

    /// <summary>Changes the out tangent of key <paramref name="index"/>; the track must be Hermite or Bezier.</summary>
    public void SetKeyOutTan(int index, params float[] value)
    {
        CheckLength(value, "OutTan");
        light.Store.SetKeyPart(Name, index, KeyPart.OutTan, value);
    }

    internal void Validate(LightTrack track)
    {
        if (track.Keys.Count == 0)
        {
            throw new ArgumentException("A key track needs a key.", nameof(track));
        }

        var needsTangents = track.Interpolation is LightInterpolation.Hermite or LightInterpolation.Bezier;
        foreach (var key in track.Keys)
        {
            CheckLength(key.Value, "key value");
            if (needsTangents)
            {
                if (key.InTan is null || key.OutTan is null)
                {
                    throw new ArgumentException($"A {track.Interpolation} track needs an InTan and an OutTan at every key.", nameof(track));
                }

                CheckLength(key.InTan, "InTan");
                CheckLength(key.OutTan, "OutTan");
            }
            else if (key.InTan is not null || key.OutTan is not null)
            {
                throw new ArgumentException($"A {track.Interpolation} track has no tangents.", nameof(track));
            }
        }
    }

    private void CheckLength(float[] values, string what)
    {
        if (values.Length != Components)
        {
            throw new ArgumentException($"{Name} takes {Components} number(s) in a {what}, not {values.Length}.");
        }
    }
}

/// <summary>Which number of a key an edit changes.</summary>
internal enum KeyPart
{
    Value,
    InTan,
    OutTan,
}

/// <summary>Reading and setting the numbers of MDL text.</summary>
internal static class LightValues
{
    // The numbers of an element's value: the numbers in its block, or those in the header after its first 'skip' pieces.
    public static List<Token> ValueTokens(MdlElement element, int skip)
    {
        var tokens = new List<Token>();
        if (element.IsBlock)
        {
            foreach (var kid in element.Kids)
            {
                tokens.AddRange(kid.Head.Where(token => token.Kind == TokenKind.Number));
            }
        }
        else
        {
            tokens.AddRange(element.Head.Skip(skip).Where(token => token.Kind == TokenKind.Number));
        }

        return tokens;
    }

    public static float ParseFloat(Token token)
    {
        if (!float.TryParse(token.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !float.IsFinite(value))
        {
            throw new LightModelException($"'{token.Text}' is not a number a light can hold.", token.Line);
        }

        return value;
    }

    public static int ParseInt(Token token)
    {
        if (token.Kind != TokenKind.Number || !int.TryParse(token.Text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            throw new LightModelException($"'{token.Text}' is not a whole number.", token.Line);
        }

        return value;
    }

    public static void SetNumber(Token token, float old, float value)
    {
        if (old != value)
        {
            token.Text = LightModel.FormatNumber(value);
        }
    }
}
