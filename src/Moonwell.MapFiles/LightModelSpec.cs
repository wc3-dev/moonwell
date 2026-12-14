using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>A sequence of a new model: a name and an interval in milliseconds.</summary>
public sealed class SequenceSpec(string name, int start, int end)
{
    /// <summary>The name.</summary>
    public string Name { get; set; } = name;

    /// <summary>The interval's start.</summary>
    public int Start { get; set; } = start;

    /// <summary>The interval's end.</summary>
    public int End { get; set; } = end;
}

/// <summary>A light of a new model: its name, kind, pivot point, and the values it has (by their MDL names, as <c>Color</c>).</summary>
public sealed class LightSpec
{
    /// <summary>The light's name.</summary>
    public string Name { get; set; } = "FDirectSun";

    /// <summary>The kind of light.</summary>
    public LightType Type { get; set; } = LightType.Directional;

    /// <summary>The pivot point (x, y, z).</summary>
    public float[] Pivot { get; set; } = [0, 0, 0];

    /// <summary>The values, by name; one the light does not have is left out.</summary>
    public Dictionary<string, LightValueData> Values { get; } = [];
}

/// <summary>
/// What a new light model is made from (<see cref="LightModel.Create"/>), and what a model gives back as its values
/// (<see cref="LightModel.ToSpec"/>). <see cref="Directional"/> gives the structure of the editor's own file: one
/// directional light with its values static or keyed over the day.
/// </summary>
public sealed class LightModelSpec
{
    /// <summary>The model's name: <c>DNCLordaeronTerrain</c> in the editor's samples, the name of the stock model the light started from. What the game does with it is not known.</summary>
    public string ModelName { get; set; } = "DNCLordaeronTerrain";

    /// <summary>The <c>FormatVersion</c>, 1800.</summary>
    public int FormatVersion { get; set; } = 1800;

    /// <summary>The <c>BlendTime</c>.</summary>
    public int BlendTime { get; set; } = 150;

    /// <summary>The sequences.</summary>
    public List<SequenceSpec> Sequences { get; } = [];

    /// <summary>The durations of the global sequences.</summary>
    public List<int> GlobalSequences { get; } = [];

    /// <summary>The lights.</summary>
    public List<LightSpec> Lights { get; } = [];

    /// <summary>
    /// The editor's structure with the editor's values for everything but the colours: sequence <c>Stand</c> 333 to 60333, global sequence 0 of duration 0,
    /// one light <c>FDirectSun</c> (attenuation 80 to 200, intensity 1.3, ambient intensity 0.2, shadow intensity 0.4, shadow casting 0 to 0, quadratic
    /// falloff 0.0005, linear falloff 0, damping 1e-5) with the editor's rotation as a <c>DontInterp</c> key on global sequence 0, and its pivot point.
    /// The colours are the ones given (a static value, or a track such as the editor's Hermite keys over the day), by default the editor's
    /// values at midday (0.996078 white; 0.980392, 0.839852, 0.839852 ambient).
    /// </summary>
    public static LightModelSpec Directional(LightValueData? color = null, LightValueData? ambColor = null)
    {
        var spec = new LightModelSpec();
        spec.Sequences.Add(new SequenceSpec("Stand", 333, 60333));
        spec.GlobalSequences.Add(0);
        var light = new LightSpec { Pivot = [30.4879f, -24.1937f, 444.411f] };
        light.Values["AttenuationStart"] = LightValueData.Of(80f);
        light.Values["AttenuationEnd"] = LightValueData.Of(200f);
        light.Values["Intensity"] = LightValueData.Of(1.3f);
        light.Values["Color"] = color ?? LightValueData.Of(0.996078f, 0.996078f, 0.996078f);
        light.Values["AmbIntensity"] = LightValueData.Of(0.2f);
        light.Values["AmbColor"] = ambColor ?? LightValueData.Of(0.980392f, 0.839852f, 0.839852f);
        light.Values["ShadowIntensity"] = LightValueData.Of(0.4f);
        light.Values["ShadowCastingStart"] = LightValueData.Of(0f);
        light.Values["ShadowCastingEnd"] = LightValueData.Of(0f);
        light.Values["QuadraticFalloff"] = LightValueData.Of(0.0005f);
        light.Values["LinearFalloff"] = LightValueData.Of(0f);
        light.Values["Damping"] = LightValueData.Of(1e-5f);
        light.Values["Rotation"] = LightValueData.Of(new LightTrack(
            LightInterpolation.DontInterp,
            0,
            [new LightKey(333, [0.381539f, -0.215864f, -0.442587f, 0.782271f])]));
        spec.Lights.Add(light);
        return spec;
    }
}

/// <summary>Writes a spec as MDL text, in the layout of the editor's file.</summary>
internal static class MdlBuilder
{
    public static string Build(LightModelSpec spec, string ending)
    {
        var text = new StringBuilder();
        void Line(string line) => text.Append(line).Append(ending);
        static string Int(int value) => value.ToString(CultureInfo.InvariantCulture);

        Line("Version {");
        Line("\tFormatVersion " + Int(spec.FormatVersion) + ",");
        Line("}");
        Line("Model " + MdlModelStore.Quote(spec.ModelName) + " {");
        Line("\tNumLights " + Int(spec.Lights.Count) + ",");
        Line("\tBlendTime " + Int(spec.BlendTime) + ",");
        Line("}");
        Line("Sequences " + Int(spec.Sequences.Count) + " {");
        foreach (var sequence in spec.Sequences)
        {
            Line("\tAnim " + MdlModelStore.Quote(sequence.Name) + " {");
            Line("\t\tInterval { " + Int(sequence.Start) + ", " + Int(sequence.End) + " },");
            Line("\t}");
        }

        Line("}");
        if (spec.GlobalSequences.Count > 0)
        {
            Line("GlobalSequences " + Int(spec.GlobalSequences.Count) + " {");
            foreach (var duration in spec.GlobalSequences)
            {
                Line("\tDuration " + Int(duration) + ",");
            }

            Line("}");
        }

        foreach (var light in spec.Lights)
        {
            Line("Light " + MdlModelStore.Quote(light.Name) + " {");
            Line("\t" + light.Type + ",");
            foreach (var (name, components) in LightValueNames.All)
            {
                if (light.Values.TryGetValue(name, out var data))
                {
                    Check(name, components, data);
                    Line("\t" + MdlLightStore.Text(name, data, "\t", ending));
                }
            }

            Line("}");
        }

        Line("PivotPoints " + Int(spec.Lights.Count) + " {");
        foreach (var light in spec.Lights)
        {
            if (light.Pivot.Length != 3)
            {
                throw new ArgumentException("A pivot point has three numbers.");
            }

            Line("\t" + MdlLightStore.Block(light.Pivot) + ",");
        }

        Line("}");
        return text.ToString();
    }

    public static void Check(string name, int components, LightValueData data)
    {
        if (data.Static is { } values)
        {
            if (values.Length != components)
            {
                throw new ArgumentException($"{name} takes {components} number(s), not {values.Length}.");
            }

            return;
        }

        var track = data.Track!;
        if (track.Keys.Count == 0)
        {
            throw new ArgumentException($"The key track {name} needs a key.");
        }

        var tangents = track.Interpolation is LightInterpolation.Hermite or LightInterpolation.Bezier;
        foreach (var key in track.Keys)
        {
            if (key.Value.Length != components
                || (tangents && (key.InTan?.Length != components || key.OutTan?.Length != components))
                || (!tangents && (key.InTan is not null || key.OutTan is not null)))
            {
                throw new ArgumentException($"A key of {name} has the wrong number of numbers or tangents for {track.Interpolation}.");
            }
        }
    }
}

/// <summary>Writes a spec as an MDX model: the chunks of the game's own models, in their order.</summary>
internal static class MdxBuilder
{
    public static byte[] Build(LightModelSpec spec)
    {
        var chunks = new List<(string Tag, byte[] Data)>
        {
            ("VERS", U32((uint)spec.FormatVersion)),
            ("MODL", Model(spec)),
            ("SEQS", [.. spec.Sequences.SelectMany(Sequence)]),
        };
        if (spec.GlobalSequences.Count > 0)
        {
            chunks.Add(("GLBS", [.. spec.GlobalSequences.SelectMany(duration => U32((uint)duration))]));
        }

        if (spec.Lights.Count > 0)
        {
            chunks.Add(("LITE", [.. spec.Lights.SelectMany((light, index) => Light(light, index))]));
            chunks.Add(("PIVT", [.. spec.Lights.SelectMany(light => light.Pivot.Length == 3
                ? Floats(light.Pivot)
                : throw new ArgumentException("A pivot point has three numbers."))]));
        }

        var all = new List<byte>("MDLX"u8.ToArray());
        foreach (var (tag, data) in chunks)
        {
            all.AddRange(Encoding.ASCII.GetBytes(tag));
            all.AddRange(U32((uint)data.Length));
            all.AddRange(data);
        }

        return [.. all];
    }

    private static byte[] U32(uint value)
    {
        var bytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, value);
        return bytes;
    }

    private static byte[] Floats(float[] values)
    {
        var bytes = new byte[values.Length * 4];
        MdxTrack.WriteFloats(bytes, 0, values);
        return bytes;
    }

    private static byte[] Model(LightModelSpec spec)
    {
        var data = new byte[372];
        MdxModelStore.WriteName(data, 0, spec.ModelName);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(368), (uint)spec.BlendTime);
        return data;
    }

    private static byte[] Sequence(SequenceSpec sequence)
    {
        var data = new byte[132];
        MdxModelStore.WriteName(data, 0, sequence.Name);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(80), (uint)sequence.Start);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(84), (uint)sequence.End);
        return data;
    }

    private static byte[] Light(LightSpec light, int index)
    {
        foreach (var (name, components) in LightValueNames.All)
        {
            if (light.Values.TryGetValue(name, out var data))
            {
                MdlBuilder.Check(name, components, data);
            }
        }

        foreach (var name in new[] { "ShadowIntensity", "ShadowCastingStart", "ShadowCastingEnd", "QuadraticFalloff", "LinearFalloff", "Damping" })
        {
            if (light.Values.TryGetValue(name, out var data) && data.Track is not null)
            {
                throw new ArgumentException($"{name} has no key track in an MDX model.");
            }
        }

        foreach (var name in new[] { "Translation", "Rotation", "Scaling", "Visibility" })
        {
            if (light.Values.TryGetValue(name, out var data) && data.Track is null)
            {
                throw new ArgumentException($"{name} of an MDX model is a key track; it has no static form.");
            }
        }

        // Defaults of a value the spec leaves out or gives as a track: the colours white and the other numbers the editor's.
        var statics = new Dictionary<string, float[]>
        {
            ["AttenuationStart"] = [80],
            ["AttenuationEnd"] = [200],
            ["Color"] = [1, 1, 1],
            ["Intensity"] = [1.3f],
            ["AmbColor"] = [1, 1, 1],
            ["AmbIntensity"] = [0.2f],
            ["ShadowIntensity"] = [0.4f],
            ["ShadowCastingStart"] = [0],
            ["ShadowCastingEnd"] = [0],
            ["QuadraticFalloff"] = [0.0005f],
            ["LinearFalloff"] = [0],
            ["Damping"] = [1e-5f],
        };
        var order = new[] { "AttenuationStart", "AttenuationEnd", "Color", "Intensity", "AmbColor", "AmbIntensity", "ShadowIntensity", "ShadowCastingStart", "ShadowCastingEnd", "QuadraticFalloff", "LinearFalloff", "Damping" };
        var fixedBytes = new List<byte>(U32(0));
        foreach (var name in order)
        {
            var value = statics[name];
            if (light.Values.TryGetValue(name, out var data) && data.Static is { } given)
            {
                value = given;
            }

            fixedBytes.AddRange(Floats(MdxLightStore.StaticFileOrder(name, value)));
        }

        var node = new List<byte>(new byte[4]);
        var head = new byte[92];
        MdxModelStore.WriteName(head, 0, light.Name);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(80), index);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(84), -1);
        BinaryPrimitives.WriteUInt32LittleEndian(head.AsSpan(88), 0x200);
        node.AddRange(head);
        foreach (var (name, tag, components) in new[] { ("Translation", "KGTR", 3), ("Rotation", "KGRT", 4), ("Scaling", "KGSC", 3) })
        {
            if (light.Values.TryGetValue(name, out var data))
            {
                node.AddRange(MdxTrack.Build(tag, components, data.Track!).Raw);
            }
        }

        var nodeBytes = node.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(nodeBytes, (uint)nodeBytes.Length);

        var body = new List<byte>(nodeBytes);
        body.AddRange(U32((uint)light.Type));
        body.AddRange(fixedBytes);
        foreach (var (name, tag, components) in new[]
        {
            ("AttenuationStart", "KLAS", 1), ("AttenuationEnd", "KLAE", 1), ("Color", "KLAC", 3), ("Intensity", "KLAI", 1),
            ("AmbIntensity", "KLBI", 1), ("AmbColor", "KLBC", 3), ("Visibility", "KVIS", 1),
        })
        {
            if (light.Values.TryGetValue(name, out var data) && data.Track is { } track)
            {
                body.AddRange(MdxTrack.Build(tag, components, track).Raw);
            }
        }

        var all = new byte[4 + body.Count];
        BinaryPrimitives.WriteUInt32LittleEndian(all, (uint)all.Length);
        body.CopyTo(all, 4);
        return all;
    }
}
