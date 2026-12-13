namespace Moonwell.MapFiles;

/// <summary>Which form a light model is in.</summary>
public enum LightModelFormat
{
    /// <summary>MDL, the model as text (what the Light Editor saves into a map as a UUID-named <c>.mdl</c>).</summary>
    Mdl,

    /// <summary>MDX, the model as binary chunks (what the Light Editor saves as a preset under <c>EnvLights</c>, and what the game's own day and night models are).</summary>
    Mdx,
}

/// <summary>The values of a light the Light Editor edits, by the MDL names, in the order the sample writes them; and how many numbers each has.</summary>
internal static class LightValueNames
{
    public static readonly (string Name, int Components)[] All =
    [
        ("AttenuationStart", 1),
        ("AttenuationEnd", 1),
        ("Intensity", 1),
        ("Color", 3),
        ("AmbIntensity", 1),
        ("AmbColor", 3),
        ("ShadowIntensity", 1),
        ("ShadowCastingStart", 1),
        ("ShadowCastingEnd", 1),
        ("QuadraticFalloff", 1),
        ("LinearFalloff", 1),
        ("Damping", 1),
        ("Translation", 3),
        ("Rotation", 4),
        ("Scaling", 3),
        ("Visibility", 1),
    ];

    public static int Components(string name) => All.First(entry => entry.Name == name).Components;
}

/// <summary>What a form keeps of one model; <see cref="LightModel"/> and its light, sequence and value objects work through it.</summary>
internal abstract class ModelStore
{
    public abstract LightModelFormat Format { get; }

    public abstract int? FormatVersion { get; set; }

    public abstract string? Name { get; set; }

    public abstract int? NumLights { get; set; }

    public abstract int? BlendTime { get; set; }

    public abstract int SequenceCount { get; }

    public abstract string SequenceName(int index);

    public abstract void SetSequenceName(int index, string name);

    public abstract int SequenceStart(int index);

    public abstract int SequenceEnd(int index);

    public abstract void SetSequenceInterval(int index, int start, int end);

    public abstract IReadOnlyList<int> GlobalSequences { get; }

    public abstract void SetGlobalSequence(int index, int duration);

    public abstract IReadOnlyList<LightStore> Lights { get; }

    public abstract byte[] Write();
}

/// <summary>What a form keeps of one light.</summary>
internal abstract class LightStore
{
    public abstract string? Name { get; set; }

    public abstract LightType? Type { get; set; }

    public abstract int? ObjectId { get; }

    public abstract float[]? Pivot { get; }

    public abstract void SetPivot(float[] value);

    public abstract MdlElement? Element { get; }

    public abstract bool Has(string name);

    public abstract LightValueData? Get(string name);

    public abstract void SetStatic(string name, float[] values);

    public abstract void SetTrack(string name, LightTrack track);

    public abstract void SetKeyTime(string name, int index, int time);

    public abstract void SetKeyPart(string name, int index, KeyPart part, float[] value);
}
