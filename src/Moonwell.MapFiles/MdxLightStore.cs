using System.Buffers.Binary;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>
/// One key track of an MDX light as its bytes: the tag, the key count, the interpolation (0 DontInterp, 1 Linear,
/// 2 Hermite, 3 Bezier), the global sequence (-1 for none), and the keys (a time, the value, and for Hermite and Bezier
/// an in tangent and an out tangent).
/// </summary>
internal sealed class MdxTrack(string tag, int components, byte[] raw)
{
    public const int HeaderSize = 16;

    public string Tag { get; } = tag;

    public int Components { get; } = components;

    public byte[] Raw { get; set; } = raw;

    public int Count => (int)BinaryPrimitives.ReadUInt32LittleEndian(Raw.AsSpan(4));

    public int Interpolation => (int)BinaryPrimitives.ReadUInt32LittleEndian(Raw.AsSpan(8));

    public int KeyStride => Stride(Components, Interpolation);

    public static int Stride(int components, int interpolation) => 4 + (components * 4 * (interpolation > 1 ? 3 : 1));

    /// <summary>Reads a track from the front of <paramref name="data"/> at <paramref name="at"/>; returns the track and moves <paramref name="at"/> past it.</summary>
    public static MdxTrack Read(byte[] data, ref int at, int end, int components)
    {
        if (at + HeaderSize > end)
        {
            throw new LightModelException($"A track in the MDX model is cut short, at byte {at} of its chunk.", 0);
        }

        var count = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at + 4));
        var interpolation = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at + 8));
        if (interpolation > 3)
        {
            throw new LightModelException($"A track in the MDX model has interpolation {interpolation}, which is not DontInterp, Linear, Hermite or Bezier.", 0);
        }

        var size = HeaderSize + ((long)count * Stride(components, (int)interpolation));
        if (size > end - at)
        {
            throw new LightModelException($"A track in the MDX model has {count} keys, more than its bytes hold, at byte {at} of its chunk.", 0);
        }

        var track = new MdxTrack(Encoding.ASCII.GetString(data, at, 4), components, data.AsSpan(at, (int)size).ToArray());
        at += (int)size;
        return track;
    }

    public static MdxTrack Build(string tag, int components, LightTrack track)
    {
        var interpolation = (int)track.Interpolation;
        var stride = Stride(components, interpolation);
        var raw = new byte[HeaderSize + (track.Keys.Count * stride)];
        Encoding.ASCII.GetBytes(tag, raw);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(4), (uint)track.Keys.Count);
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(8), (uint)interpolation);
        BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(12), track.GlobalSeqId ?? -1);
        for (var i = 0; i < track.Keys.Count; i++)
        {
            var key = track.Keys[i];
            var at = HeaderSize + (i * stride);
            BinaryPrimitives.WriteInt32LittleEndian(raw.AsSpan(at), key.Time);
            WriteFloats(raw, at + 4, key.Value);
            if (interpolation > 1)
            {
                WriteFloats(raw, at + 4 + (components * 4), key.InTan!);
                WriteFloats(raw, at + 4 + (components * 8), key.OutTan!);
            }
        }

        return new MdxTrack(tag, components, raw);
    }

    public LightTrack ToLightTrack()
    {
        var interpolation = Interpolation;
        var stride = KeyStride;
        var sequence = BinaryPrimitives.ReadInt32LittleEndian(Raw.AsSpan(12));
        var keys = new List<LightKey>();
        for (var i = 0; i < Count; i++)
        {
            var at = HeaderSize + (i * stride);
            keys.Add(new LightKey(
                BinaryPrimitives.ReadInt32LittleEndian(Raw.AsSpan(at)),
                ReadFloats(Raw, at + 4, Components),
                interpolation > 1 ? ReadFloats(Raw, at + 4 + (Components * 4), Components) : null,
                interpolation > 1 ? ReadFloats(Raw, at + 4 + (Components * 8), Components) : null));
        }

        return new LightTrack((LightInterpolation)interpolation, sequence < 0 ? null : sequence, keys);
    }

    public int KeyAt(int index, string name)
    {
        if ((uint)index >= (uint)Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"{name} has {Count} key(s).");
        }

        return HeaderSize + (index * KeyStride);
    }

    public static float[] ReadFloats(byte[] data, int at, int count) =>
        [.. Enumerable.Range(0, count).Select(i => BinaryPrimitives.ReadSingleLittleEndian(data.AsSpan(at + (i * 4))))];

    public static void WriteFloats(byte[] data, int at, float[] values)
    {
        for (var i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(at + (i * 4)), values[i]);
        }
    }
}

/// <summary>
/// One light of an MDX model, read from its bytes. The node (name, id, parent, flags, and the translation, rotation and
/// scaling tracks), the type, a number whose meaning is not known (kept as read), the static values in the order the
/// format has them, then the tracks of the light. A track whose tag is not known, and whatever follows it, is kept as bytes.
/// </summary>
internal sealed class MdxLightStore : LightStore
{
    // The static values, as the byte offset in the block after the type: a number not known (4 bytes), then these.
    private static readonly Dictionary<string, int> StaticAt = new()
    {
        ["AttenuationStart"] = 4,
        ["AttenuationEnd"] = 8,
        ["Color"] = 12,
        ["Intensity"] = 24,
        ["AmbColor"] = 28,
        ["AmbIntensity"] = 40,
        ["ShadowIntensity"] = 44,
        ["ShadowCastingStart"] = 48,
        ["ShadowCastingEnd"] = 52,
        ["QuadraticFalloff"] = 56,
        ["LinearFalloff"] = 60,
        ["Damping"] = 64,
    };

    /// <summary>
    /// The one place where the order of a static colour is turned between the API and the file. The API holds a colour blue,
    /// green, red (as MDL text and every track do); the two static colour fields of an MDX light, <c>Color</c> and
    /// <c>AmbColor</c>, hold red, green, blue (seen in the game 12-14). Reading and writing both go through this, and it is
    /// its own inverse; any other value is returned as it is.
    /// </summary>
    internal static float[] StaticFileOrder(string name, float[] values) =>
        name is "Color" or "AmbColor" && values.Length == 3 ? [values[2], values[1], values[0]] : values;

    private static readonly Dictionary<string, string> LightTags = new()
    {
        ["AttenuationStart"] = "KLAS",
        ["AttenuationEnd"] = "KLAE",
        ["Color"] = "KLAC",
        ["Intensity"] = "KLAI",
        ["AmbIntensity"] = "KLBI",
        ["AmbColor"] = "KLBC",
        ["Visibility"] = "KVIS",
    };

    private static readonly Dictionary<string, string> NodeTags = new()
    {
        ["Translation"] = "KGTR",
        ["Rotation"] = "KGRT",
        ["Scaling"] = "KGSC",
    };

    // The order the format writes the tracks in, which a new track is put by.
    private static readonly string[] LightTagOrder = ["KLAS", "KLAE", "KLAC", "KLAI", "KLBI", "KLBC", "KVIS"];
    private static readonly string[] NodeTagOrder = ["KGTR", "KGRT", "KGSC"];

    private const int NodeHeadSize = 96;
    private const int FixedSize = 68;

    private readonly MdxModelStore model;
    private readonly byte[] original;
    private readonly byte[] nodeHead;
    private readonly List<MdxTrack> nodeTracks = [];
    private readonly byte[] nodeTail;
    private byte[] fixedBytes;
    private uint type;
    private readonly List<MdxTrack> lightTracks = [];
    private readonly byte[] tail;

    public MdxLightStore(MdxModelStore model, byte[] raw)
    {
        this.model = model;
        original = raw;
        var nodeSize = raw.Length >= 8 ? (int)BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(4)) : 0;
        if (nodeSize < NodeHeadSize || 4 + nodeSize + 4 + FixedSize > raw.Length)
        {
            throw new LightModelException($"A light in the MDX model is cut short or has a node of {nodeSize} bytes.", 0);
        }

        nodeHead = raw.AsSpan(4, NodeHeadSize).ToArray();
        var at = 4 + NodeHeadSize;
        var nodeEnd = 4 + nodeSize;
        nodeTail = ReadTracks(raw, ref at, nodeEnd, nodeTracks, NodeTags.Values.ToDictionary(tag => tag, tag => tag == "KGRT" ? 4 : 3));
        at = nodeEnd;
        type = BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(at));
        fixedBytes = raw.AsSpan(at + 4, FixedSize).ToArray();
        at += 4 + FixedSize;
        var components = LightTags.Values.ToDictionary(tag => tag, tag => tag is "KLAC" or "KLBC" ? 3 : 1);
        tail = ReadTracks(raw, ref at, raw.Length, lightTracks, components);
    }

    public bool Dirty { get; private set; }

    public override MdlElement? Element => null;

    public override string? Name
    {
        get => MdxModelStore.ReadName(nodeHead, 4);
        set
        {
            MdxModelStore.WriteName(nodeHead, 4, value!);
            Dirty = true;
        }
    }

    public override LightType? Type
    {
        get => type <= 2 ? (LightType)type : null;
        set
        {
            type = (uint)value!.Value;
            Dirty = true;
        }
    }

    public override int? ObjectId => BinaryPrimitives.ReadInt32LittleEndian(nodeHead.AsSpan(84));

    public override float[]? Pivot
    {
        get
        {
            var data = model.Find("PIVT")?.Data;
            var at = ObjectId!.Value * 12;
            return data is not null && at >= 0 && at + 12 <= data.Length ? MdxTrack.ReadFloats(data, at, 3) : null;
        }
    }

    public override void SetPivot(float[] value)
    {
        var data = model.Find("PIVT")?.Data;
        var at = ObjectId!.Value * 12;
        if (data is null || at < 0 || at + 12 > data.Length)
        {
            throw new InvalidOperationException("The model has no pivot point for this light.");
        }

        MdxTrack.WriteFloats(data, at, value);
    }

    public byte[] ToBytes()
    {
        if (!Dirty)
        {
            return original;
        }

        var node = new List<byte>(nodeHead);
        foreach (var track in nodeTracks)
        {
            node.AddRange(track.Raw);
        }

        node.AddRange(nodeTail);
        var nodeBytes = node.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(nodeBytes, (uint)nodeBytes.Length);

        var body = new List<byte>(nodeBytes);
        var typeBytes = new byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(typeBytes, type);
        body.AddRange(typeBytes);
        body.AddRange(fixedBytes);
        foreach (var track in lightTracks)
        {
            body.AddRange(track.Raw);
        }

        body.AddRange(tail);
        var all = new byte[4 + body.Count];
        BinaryPrimitives.WriteUInt32LittleEndian(all, (uint)all.Length);
        body.CopyTo(all, 4);
        return all;
    }

    public override bool Has(string name) => FindTrack(name) is not null || StaticAt.ContainsKey(name);

    public override LightValueData? Get(string name)
    {
        if (FindTrack(name) is { } track)
        {
            return LightValueData.Of(track.ToLightTrack());
        }

        return StaticAt.TryGetValue(name, out var at)
            ? LightValueData.Of(StaticFileOrder(name, MdxTrack.ReadFloats(fixedBytes, at, LightValueNames.Components(name))))
            : null;
    }

    public override void SetStatic(string name, float[] values)
    {
        if (!StaticAt.TryGetValue(name, out var at))
        {
            throw new InvalidOperationException($"{name} has no static form in an MDX model: it is a key track or it is absent.");
        }

        var old = MdxTrack.ReadFloats(fixedBytes, at, values.Length);
        var ordered = StaticFileOrder(name, values);
        for (var i = 0; i < ordered.Length; i++)
        {
            // Only a changed number is written, so a value kept bit for bit stays what it was (a -0 stays a -0).
            if (old[i] != ordered[i])
            {
                MdxTrack.WriteFloats(fixedBytes, at + (i * 4), [ordered[i]]);
            }
        }

        if (FindTrack(name) is { } track)
        {
            lightTracks.Remove(track);
        }

        Dirty = true;
    }

    public override void SetTrack(string name, LightTrack track)
    {
        var node = NodeTags.TryGetValue(name, out var tag);
        if (!node && !LightTags.TryGetValue(name, out tag))
        {
            throw new InvalidOperationException($"{name} has no track in an MDX model.");
        }

        var built = MdxTrack.Build(tag!, LightValueNames.Components(name), track);
        var list = node ? nodeTracks : lightTracks;
        var order = node ? NodeTagOrder : LightTagOrder;
        var existing = list.FindIndex(item => item.Tag == tag);
        if (existing >= 0)
        {
            list[existing] = built;
        }
        else
        {
            var at = list.FindIndex(item => Array.IndexOf(order, item.Tag) > Array.IndexOf(order, tag));
            list.Insert(at < 0 ? list.Count : at, built);
        }

        Dirty = true;
    }

    public override void SetKeyTime(string name, int index, int time)
    {
        var track = Track(name);
        var at = track.KeyAt(index, name);
        if (BinaryPrimitives.ReadInt32LittleEndian(track.Raw.AsSpan(at)) != time)
        {
            BinaryPrimitives.WriteInt32LittleEndian(track.Raw.AsSpan(at), time);
        }

        Dirty = true;
    }

    public override void SetKeyPart(string name, int index, KeyPart part, float[] value)
    {
        var track = Track(name);
        var at = track.KeyAt(index, name) + 4;
        if (part != KeyPart.Value)
        {
            if (track.Interpolation <= 1)
            {
                throw new InvalidOperationException($"{name} has no tangents: it is not Hermite or Bezier.");
            }

            at += track.Components * 4 * (part == KeyPart.InTan ? 1 : 2);
        }

        var old = MdxTrack.ReadFloats(track.Raw, at, value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            if (old[i] != value[i])
            {
                MdxTrack.WriteFloats(track.Raw, at + (i * 4), [value[i]]);
            }
        }

        Dirty = true;
    }

    // Reads the tracks of a part of the light while their tags are known; the rest from the first tag not known is kept as bytes.
    private static byte[] ReadTracks(byte[] raw, ref int at, int end, List<MdxTrack> tracks, Dictionary<string, int> components)
    {
        while (at < end)
        {
            if (at + 4 > end || !components.TryGetValue(Encoding.ASCII.GetString(raw, at, 4), out var count))
            {
                break;
            }

            tracks.Add(MdxTrack.Read(raw, ref at, end, count));
        }

        var rest = raw.AsSpan(at, end - at).ToArray();
        at = end;
        return rest;
    }

    private MdxTrack? FindTrack(string name)
    {
        if (NodeTags.TryGetValue(name, out var tag))
        {
            return nodeTracks.FirstOrDefault(track => track.Tag == tag);
        }

        return LightTags.TryGetValue(name, out tag) ? lightTracks.FirstOrDefault(track => track.Tag == tag) : null;
    }

    private MdxTrack Track(string name) =>
        FindTrack(name) ?? throw new InvalidOperationException($"{name} is not a key track.");
}
