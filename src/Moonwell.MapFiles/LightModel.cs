using System.Globalization;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>
/// A light model of World Editor 3.0's Light Editor: the model a map's custom day and night light is saved as. It is
/// read and written in both forms the editor uses, MDL text (a UUID-named <c>.mdl</c> in the map's root) and MDX
/// binary (a preset under <c>EnvLights</c>, and the game's own <c>DNC</c> models), through the same members.
/// <para>
/// A model that is written without a change gives back the bytes it was read from, whatever the form: MDL keeps each
/// number's text, the comments, the order and the line ends (LF or CRLF); MDX keeps every chunk as bytes, so the chunks
/// and tracks this code has no part for stay as they were. A set rewrites only what it sets: in MDL that value's
/// number text, in MDX that value's four bytes. A block or chunk the type does not know is never rejected or dropped:
/// MDL's are reached through <see cref="Elements"/>, MDX's through <see cref="ChunkTags"/> and <see cref="Chunk"/>.
/// </para>
/// <para>
/// What was seen: the editor's MDL (World Editor 3.0.1.24371, CRLF line ends, tabs, two comment lines at the top, numbers
/// as C <c>%g</c> with 6 significant digits and an exponent of three digits, as <c>1e-005</c>) and the three MDX shapes of the
/// game's own models (a directional light with static values and a rotation track, with or without Hermite colour tracks,
/// and Linear intensity tracks; one model with two lights). What was not seen is named in the members' remarks: an
/// omnidirectional or ambient light, a Bezier track, a light's visibility or translation or scaling, other lights' tracks.
/// </para>
/// </summary>
public sealed class LightModel
{
    private readonly ModelStore store;
    private List<ModelLight>? lights;

    private LightModel(ModelStore store) => this.store = store;

    /// <summary>The form this model is in, and is written in.</summary>
    public LightModelFormat Format => store.Format;

    /// <summary>
    /// The model's version (<c>FormatVersion</c>): 1800 in everything seen. An MDX model's lights are read in version
    /// 1800 only (the layout of a version 800 light has no shadow values and no unknown number).
    /// </summary>
    public int? FormatVersion
    {
        get => store.FormatVersion;
        set => store.FormatVersion = value;
    }

    /// <summary>The model's name (<c>Model "DNCLordaeronTerrain"</c>); null when the model has none.</summary>
    public string? Name
    {
        get => store.Name;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            store.Name = value;
        }
    }

    /// <summary>
    /// <c>NumLights</c>. In MDL it is a number written in the text, which a set changes and which nothing keeps in step with the lights;
    /// in MDX it is the number of lights and cannot be set to another.
    /// </summary>
    public int? NumLights
    {
        get => store.NumLights;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            store.NumLights = value;
        }
    }

    /// <summary><c>BlendTime</c>, the milliseconds the game blends from one animation to the next; 150 in everything seen.</summary>
    public int? BlendTime
    {
        get => store.BlendTime;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            store.BlendTime = value;
        }
    }

    /// <summary>The sequences (<c>Stand</c>, 333 to 60333 in everything seen).</summary>
    public IReadOnlyList<LightSequence> Sequences => [.. Enumerable.Range(0, store.SequenceCount).Select(i => new LightSequence(store, i))];

    /// <summary>The durations of the global sequences; the one seen has duration 0 and is the one the rotation's <c>GlobalSeqId 0</c> names.</summary>
    public IReadOnlyList<int> GlobalSequences => store.GlobalSequences;

    /// <summary>The lights, in the order written. Their number is fixed: a model has the lights it was read with or made with.</summary>
    public IReadOnlyList<ModelLight> Lights => lights ??= [.. store.Lights.Select(light => new ModelLight(this, light))];

    /// <summary>
    /// The top level of an MDL model as read, comments aside: <c>Version</c>, <c>Model</c>, <c>Sequences</c>, <c>Light</c> and every block the type
    /// does not know. An empty list for an MDX model.
    /// </summary>
    public IReadOnlyList<MdlElement> Elements => store is MdlModelStore mdl ? mdl.Document.Elements : [];

    /// <summary>The line ends of an MDL model, <c>"\n"</c> or <c>"\r\n"</c> (what it was read with, and what an insert uses); null for MDX.</summary>
    public string? LineEnding => store is MdlModelStore mdl ? mdl.Document.LineEnding : null;

    /// <summary>The tags of an MDX model's chunks in order (<c>VERS</c>, <c>MODL</c>, <c>SEQS</c>, <c>GLBS</c>, <c>LITE</c>, <c>PIVT</c>); empty for MDL.</summary>
    public IReadOnlyList<string> ChunkTags => store is MdxModelStore mdx ? [.. mdx.Chunks.Select(chunk => chunk.Tag)] : [];

    /// <summary>A copy of the bytes of the MDX chunk at <paramref name="index"/> in <see cref="ChunkTags"/>, as the model holds them now.</summary>
    public byte[] Chunk(int index) =>
        store is MdxModelStore mdx ? (byte[])mdx.Chunks[index].Data.Clone() : throw new InvalidOperationException("Only an MDX model has chunks.");

    internal ModelStore Store => store;

    /// <summary>
    /// Reads a model from the bytes of its file: MDX when they start with <c>MDLX</c>, MDL text otherwise (UTF-8, with or without a byte order mark,
    /// LF or CRLF line ends). Throws a <see cref="LightModelException"/> naming the line (of MDL text) or byte (of MDX) when the file is not a model.
    /// </summary>
    public static LightModel Read(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        if (bytes.Length >= 4 && bytes.AsSpan(0, 4).SequenceEqual("MDLX"u8))
        {
            return new LightModel(MdxModelStore.Read(bytes));
        }

        var bom = bytes.AsSpan().StartsWith(Encoding.UTF8.Preamble);
        string text;
        try
        {
            text = new UTF8Encoding(false, true).GetString(bytes, bom ? 3 : 0, bytes.Length - (bom ? 3 : 0));
        }
        catch (DecoderFallbackException e)
        {
            throw new LightModelException("This is not MDL: the file is not UTF-8 text.", 1, e);
        }

        return new LightModel(new MdlModelStore(MdlDocument.Parse(text), bom));
    }

    /// <summary>Reads a model from MDL text.</summary>
    public static LightModel Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new LightModel(new MdlModelStore(MdlDocument.Parse(text), false));
    }

    /// <summary>
    /// Makes a new model from <paramref name="spec"/>. A new MDL file has CRLF line ends and tabs, as the editor writes
    /// (seen in its save of 2026-12-13), and no comment lines at the top (the editor's two are a version and a date). A new MDX file
    /// has the chunks of the game's own models in their order, with the values the format has and a spec does not (bounds, an animation file, a
    /// sequence's flags and speed, the unknown number of a light) as zeros, as in the game's models.
    /// </summary>
    public static LightModel Create(LightModelSpec spec, LightModelFormat format = LightModelFormat.Mdl)
    {
        ArgumentNullException.ThrowIfNull(spec);
        return format switch
        {
            LightModelFormat.Mdl => new LightModel(new MdlModelStore(MdlDocument.Parse(MdlBuilder.Build(spec, "\r\n")), false)),
            LightModelFormat.Mdx => new LightModel(MdxModelStore.Build(spec)),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
        };
    }

    /// <summary>Makes a new model of one directional light (<see cref="LightModelSpec.Directional"/>), in MDL unless told otherwise.</summary>
    public static LightModel CreateDirectional(
        LightValueData? color = null,
        LightValueData? ambColor = null,
        LightModelFormat format = LightModelFormat.Mdl) =>
        Create(LightModelSpec.Directional(color, ambColor), format);

    /// <summary>
    /// The values of the model: what <see cref="Create"/> takes. Unknown blocks and chunks, comments, the number's text, and
    /// what an MDX light has that MDL does not (the unknown number, a static value under a track) are not in it. Colours are
    /// in the API's order (blue, green, red), so <see cref="ConvertTo"/> keeps the picture.
    /// </summary>
    public LightModelSpec ToSpec()
    {
        var spec = new LightModelSpec
        {
            ModelName = Name ?? string.Empty,
            BlendTime = BlendTime ?? 0,
            FormatVersion = FormatVersion ?? 1800,
        };
        foreach (var sequence in Sequences)
        {
            spec.Sequences.Add(new SequenceSpec(sequence.Name, sequence.Start, sequence.End));
        }

        spec.GlobalSequences.AddRange(GlobalSequences);
        foreach (var light in Lights)
        {
            var entry = new LightSpec
            {
                Name = light.Name ?? string.Empty,
                Type = light.Type ?? LightType.Directional,
                Pivot = light.Pivot ?? [0, 0, 0],
            };
            foreach (var (name, _) in LightValueNames.All)
            {
                if (light.Value(name).Data is { } data)
                {
                    entry.Values[name] = data;
                }
            }

            spec.Lights.Add(entry);
        }

        return spec;
    }

    /// <summary>A new model of the same values in the other form (MDL to MDX or MDX to MDL), made through <see cref="ToSpec"/>.</summary>
    public LightModel ConvertTo(LightModelFormat format) => Create(ToSpec(), format);

    /// <summary>The model's file: the bytes it was read with, changed only where a set changed them.</summary>
    public byte[] Write() => store.Write();

    /// <summary>The text of an MDL model.</summary>
    public string ToText() =>
        store is MdlModelStore mdl ? mdl.Document.ToString() : throw new InvalidOperationException("Only an MDL model is text; use Write for MDX.");

    /// <summary>
    /// Sets the duration of global sequence <paramref name="index"/>.
    /// </summary>
    public void SetGlobalSequence(int index, int duration) => store.SetGlobalSequence(index, duration);

    /// <summary>
    /// Formats a number the way the editor's MDL does: C's <c>%g</c> with 6 significant digits. Seen in the editor's files:
    /// whole numbers without a point (<c>80</c>, <c>0</c>), fractions with the zeros after the last digit dropped
    /// (<c>1.3</c>, <c>0.0005</c>, <c>0.0145619</c>), a minus sign (<c>-0.147828</c>), six digits (<c>444.411</c>,
    /// <c>0.996078</c>), and a small number as an exponent with three digits (<c>1e-005</c>). Assumed from <c>%g</c> and not seen:
    /// a large number as <c>1e+006</c> (an exponent from 6, a sign and three digits), the fixed form down to <c>0.0001</c> and the
    /// exponent below it, and <c>-0</c> for a negative zero. A number that is not finite throws an <see cref="ArgumentException"/>.
    /// </summary>
    public static string FormatNumber(float value)
    {
        if (!float.IsFinite(value))
        {
            throw new ArgumentException("A light's number must be finite.", nameof(value));
        }

        if (value == 0)
        {
            return float.IsNegative(value) ? "-0" : "0";
        }

        var e = ((double)value).ToString("E5", CultureInfo.InvariantCulture);
        var negative = e[0] == '-';
        if (negative)
        {
            e = e[1..];
        }

        var at = e.IndexOf('E');
        var exponent = int.Parse(e[(at + 1)..], CultureInfo.InvariantCulture);
        var digits = (e[0] + e[2..at]).TrimEnd('0');
        if (digits.Length == 0)
        {
            digits = "0";
        }

        string text;
        if (exponent is < -4 or >= 6)
        {
            var mantissa = digits.Length > 1 ? digits[0] + "." + digits[1..] : digits;
            text = mantissa + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("000", CultureInfo.InvariantCulture);
        }
        else if (exponent >= 0)
        {
            var whole = digits.Length > exponent + 1 ? digits[..(exponent + 1)] : digits.PadRight(exponent + 1, '0');
            text = digits.Length > exponent + 1 ? whole + "." + digits[(exponent + 1)..] : whole;
        }
        else
        {
            text = "0." + new string('0', -exponent - 1) + digits;
        }

        return negative ? "-" + text : text;
    }
}

/// <summary>One sequence of a model: its name and its interval in milliseconds.</summary>
public sealed class LightSequence
{
    private readonly ModelStore store;
    private readonly int index;

    internal LightSequence(ModelStore store, int index)
    {
        this.store = store;
        this.index = index;
    }

    /// <summary>The sequence's name (<c>Stand</c>).</summary>
    public string Name
    {
        get => store.SequenceName(index);
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            store.SetSequenceName(index, value);
        }
    }

    /// <summary>The interval's start (333 in everything seen).</summary>
    public int Start
    {
        get => store.SequenceStart(index);
        set => store.SetSequenceInterval(index, value, End);
    }

    /// <summary>The interval's end (60333 in everything seen).</summary>
    public int End
    {
        get => store.SequenceEnd(index);
        set => store.SetSequenceInterval(index, Start, value);
    }
}

/// <summary>
/// One light of a model, and the values the Light Editor edits. Each value is a <see cref="LightValue"/>: static or a key track.
/// An MDL light has the values it is written with; an MDX light always has its static values, and the translation, rotation, scaling
/// and visibility only as tracks.
/// </summary>
public sealed class ModelLight
{
    private readonly LightModel model;

    internal ModelLight(LightModel model, LightStore store)
    {
        this.model = model;
        Store = store;
    }

    internal LightStore Store { get; }

    /// <summary>The light's name (<c>FDirectSun</c>). An MDX name is at most 79 bytes.</summary>
    public string? Name
    {
        get => Store.Name;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Store.Name = value;
        }
    }

    /// <summary>The kind of light; null when none is written (MDL) or the number is not 0, 1 or 2 (MDX). Only <see cref="LightType.Directional"/> was seen.</summary>
    public LightType? Type
    {
        get => Store.Type;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            Store.Type = value;
        }
    }

    /// <summary>The node's id: the <c>ObjectId</c> an MDL light says, or null when it says none (the light's place among the nodes is its id); an MDX light's id.</summary>
    public int? ObjectId => Store.ObjectId;

    /// <summary>The light's pivot point (the one at its id), or null when the model has none for it.</summary>
    public float[]? Pivot => Store.Pivot;

    /// <summary>The MDL element of the light, with everything the type does not know in it; null for MDX.</summary>
    public MdlElement? Element => Store.Element;

    /// <summary><c>AttenuationStart</c>, 80 in everything seen.</summary>
    public LightValue AttenuationStart => Value("AttenuationStart");

    /// <summary><c>AttenuationEnd</c>, 200 in everything seen.</summary>
    public LightValue AttenuationEnd => Value("AttenuationEnd");

    /// <summary><c>Intensity</c>.</summary>
    public LightValue Intensity => Value("Intensity");

    /// <summary>
    /// <c>Color</c>, a Hermite track over the day in the editor's lights. The API holds the three numbers blue, green, red,
    /// whatever the form. On disk an MDL model and every key track (MDX too) hold them blue, green, red, and an MDX model's
    /// static colour field holds red, green, blue; the MDX store reverses that field when it reads and writes it. Seen in
    /// the game 12-14: a directional unit light with <c>{ 0, 0, 1 }</c> lit units red and the terrain light with
    /// <c>{ 1, 0, 0 }</c> lit terrain blue, as a static MDL value, as an MDL track and as an MDX track; a static MDX
    /// colour made the same way through this API drew the same picture. To give a colour as red, green, blue use
    /// <see cref="LightValue.SetStaticRgb"/>, <see cref="LightValueData.OfRgb"/> or <see cref="LightKey.FromRgb"/>.
    /// </summary>
    public LightValue Color => Value("Color");

    /// <summary><c>AmbIntensity</c>.</summary>
    public LightValue AmbIntensity => Value("AmbIntensity");

    /// <summary>
    /// <c>AmbColor</c>, three numbers, in the same order as <see cref="Color"/>: blue, green, red in the API, in an MDL
    /// model and in a key track; red, green, blue in an MDX model's static field, which the store reverses. Seen in the game
    /// 12-14 for a static value in MDL (<c>{ 1, 0, 0 }</c> drew units blue, <c>{ 0, 0, 1 }</c> drew terrain red) and for
    /// the MDX static field (the same picture as the reversed numbers in MDL), and for a flat Linear track (<c>KLBC</c>) in MDL and
    /// in MDX alike (<c>{ 1, 0, 0 }</c> drew units blue, <c>{ 0, 0, 1 }</c> drew terrain red, as the static MDL run did). All of
    /// it with Reforged graphics; classic graphics were not looked at.
    /// </summary>
    public LightValue AmbColor => Value("AmbColor");

    /// <summary><c>ShadowIntensity</c>. Static only in an MDX model.</summary>
    public LightValue ShadowIntensity => Value("ShadowIntensity");

    /// <summary><c>ShadowCastingStart</c>. Static only in an MDX model.</summary>
    public LightValue ShadowCastingStart => Value("ShadowCastingStart");

    /// <summary><c>ShadowCastingEnd</c>. Static only in an MDX model.</summary>
    public LightValue ShadowCastingEnd => Value("ShadowCastingEnd");

    /// <summary><c>QuadraticFalloff</c>. Static only in an MDX model.</summary>
    public LightValue QuadraticFalloff => Value("QuadraticFalloff");

    /// <summary><c>LinearFalloff</c>. Static only in an MDX model.</summary>
    public LightValue LinearFalloff => Value("LinearFalloff");

    /// <summary><c>Damping</c>. Static only in an MDX model.</summary>
    public LightValue Damping => Value("Damping");

    /// <summary><c>Rotation</c>: a quaternion (x, y, z, w); a <c>DontInterp</c> track on global sequence 0 with one key in the editor's lights. Track only in an MDX model.</summary>
    public LightValue Rotation => Value("Rotation");

    /// <summary><c>Translation</c>. Not seen in the editor's lights. Track only in an MDX model.</summary>
    public LightValue Translation => Value("Translation");

    /// <summary><c>Scaling</c>. Not seen in the editor's lights. Track only in an MDX model.</summary>
    public LightValue Scaling => Value("Scaling");

    /// <summary><c>Visibility</c>. Not seen in the editor's lights. Track only in an MDX model.</summary>
    public LightValue Visibility => Value("Visibility");

    /// <summary>The value named <paramref name="name"/> (one of the MDL names above).</summary>
    public LightValue Value(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        var entry = LightValueNames.All.FirstOrDefault(known => known.Name == name);
        return entry.Name is null
            ? throw new ArgumentException($"A light has no value called {name}.", nameof(name))
            : new LightValue(this, name, entry.Components);
    }

    /// <summary>Sets the pivot point (x, y, z): only the numbers that differ change.</summary>
    public void SetPivot(params float[] value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value.Length != 3)
        {
            throw new ArgumentException("A pivot point has three numbers.", nameof(value));
        }

        Store.SetPivot(value);
    }

    internal LightModel Model => model;
}

/// <summary>A file that is not a light model, or has a value the typed members cannot read. <see cref="Line"/> is the line of the MDL text, 0 for an MDX model (the message names the byte).</summary>
public sealed class LightModelException : Exception
{
    /// <summary>A problem with a light model at <paramref name="line"/> (counted from 1, 0 when not a line of text).</summary>
    public LightModelException(string message, int line)
        : base(line > 0 ? $"Line {line}: {message}" : message)
    {
        Line = line;
    }

    /// <summary>A problem with a light model at <paramref name="line"/>, caused by <paramref name="inner"/>.</summary>
    public LightModelException(string message, int line, Exception inner)
        : base(line > 0 ? $"Line {line}: {message}" : message, inner)
    {
        Line = line;
    }

    /// <summary>The line of the text the problem is on, counted from 1; 0 when it is not on a line.</summary>
    public int Line { get; }
}
