using System.Buffers.Binary;
using System.Text;

namespace Moonwell.MapFiles;

/// <summary>One chunk of an MDX model: a four-character tag, a size, and the bytes.</summary>
internal sealed class MdxChunk(string tag, byte[] data)
{
    public string Tag { get; } = tag;

    public byte[] Data { get; set; } = data;
}

/// <summary>
/// The MDX form of a model: its chunks in order, each kept as the bytes read. A chunk is read into parts only where a light
/// is (the LITE chunk) and rewritten only when one of its lights was changed, so everything else, and every chunk this
/// code has no part for, is written back as it was. Reads and writes the chunk layout of version 1800 models, which the
/// game's own models are (the layout of MdxFile in Moonwell.Build is where the chunk framing is the same; it is copied
/// here, not shared, because Moonwell.MapFiles cannot reference Moonwell.Build). The static <c>Color</c> and <c>AmbColor</c>
/// of a light are red, green, blue in the bytes and blue, green, red through this store (see <c>MdxLightStore.StaticFileOrder</c>).
/// </summary>
internal sealed class MdxModelStore : ModelStore
{
    private const int NameLength = 80;
    private const int SequenceSize = 132;
    private const int BlendTimeAt = NameLength + 260 + 28;

    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("MDLX");

    private readonly List<MdxChunk> chunks = [];
    private readonly List<MdxLightStore> lights = [];

    private MdxModelStore()
    {
    }

    public override LightModelFormat Format => LightModelFormat.Mdx;

    public IReadOnlyList<MdxChunk> Chunks => chunks;

    public override IReadOnlyList<LightStore> Lights => lights;

    public override int? FormatVersion
    {
        get => Find("VERS") is { Data.Length: >= 4 } chunk ? (int)BinaryPrimitives.ReadUInt32LittleEndian(chunk.Data) : null;
        set => BinaryPrimitives.WriteUInt32LittleEndian((Find("VERS") ?? throw new InvalidOperationException("The model has no VERS chunk.")).Data, (uint)value!.Value);
    }

    public override string? Name
    {
        get => Find("MODL") is { } chunk ? ReadName(chunk.Data, 0) : null;
        set => WriteName((Find("MODL") ?? throw new InvalidOperationException("The model has no MODL chunk.")).Data, 0, value!);
    }

    public override int? NumLights
    {
        get => lights.Count;
        set
        {
            if (value != lights.Count)
            {
                throw new InvalidOperationException("An MDX model has no count of lights to set: it is the number of lights in it.");
            }
        }
    }

    public override int? BlendTime
    {
        get => Find("MODL") is { } chunk && chunk.Data.Length >= BlendTimeAt + 4 ? (int)BinaryPrimitives.ReadUInt32LittleEndian(chunk.Data.AsSpan(BlendTimeAt)) : null;
        set => BinaryPrimitives.WriteUInt32LittleEndian((Find("MODL") ?? throw new InvalidOperationException("The model has no MODL chunk.")).Data.AsSpan(BlendTimeAt), (uint)value!.Value);
    }

    public override int SequenceCount => (Find("SEQS")?.Data.Length ?? 0) / SequenceSize;

    public override IReadOnlyList<int> GlobalSequences
    {
        get
        {
            var data = Find("GLBS")?.Data ?? [];
            return [.. Enumerable.Range(0, data.Length / 4).Select(i => (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(i * 4)))];
        }
    }

    public static MdxModelStore Read(byte[] bytes)
    {
        var store = new MdxModelStore();
        var at = 4;
        while (at < bytes.Length)
        {
            if (at + 8 > bytes.Length || BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 4)) > (uint)(bytes.Length - at - 8))
            {
                throw new LightModelException($"The MDX model is cut short in the chunk at byte {at}.", 0);
            }

            var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(at + 4));
            store.chunks.Add(new MdxChunk(Encoding.ASCII.GetString(bytes, at, 4), bytes.AsSpan(at + 8, size).ToArray()));
            at += 8 + size;
        }

        if (store.Find("LITE") is { } lite)
        {
            if (store.FormatVersion != 1800)
            {
                throw new LightModelException($"The MDX model is version {store.FormatVersion?.ToString() ?? "unknown"}; its lights are read in version 1800 only.", 0);
            }

            var p = 0;
            while (p < lite.Data.Length)
            {
                if (p + 4 > lite.Data.Length)
                {
                    throw new LightModelException($"The LITE chunk ends in the middle of a light, at byte {p}.", 0);
                }

                var size = (int)BinaryPrimitives.ReadUInt32LittleEndian(lite.Data.AsSpan(p));
                if (size < 4 || size > lite.Data.Length - p)
                {
                    throw new LightModelException($"A light of the LITE chunk says it is {size} bytes, at byte {p}.", 0);
                }

                store.lights.Add(new MdxLightStore(store, lite.Data.AsSpan(p, size).ToArray()));
                p += size;
            }
        }

        return store;
    }

    /// <summary>Starts a model with the chunks of <paramref name="spec"/>; the lights are read back from the bytes it builds.</summary>
    public static MdxModelStore Build(LightModelSpec spec)
    {
        var bytes = MdxBuilder.Build(spec);
        return Read(bytes);
    }

    public override string SequenceName(int index) => ReadName(Find("SEQS")!.Data, Sequence(index));

    public override void SetSequenceName(int index, string name) => WriteName(Find("SEQS")!.Data, Sequence(index), name);

    public override int SequenceStart(int index) => (int)BinaryPrimitives.ReadUInt32LittleEndian(Find("SEQS")!.Data.AsSpan(Sequence(index) + NameLength));

    public override int SequenceEnd(int index) => (int)BinaryPrimitives.ReadUInt32LittleEndian(Find("SEQS")!.Data.AsSpan(Sequence(index) + NameLength + 4));

    public override void SetSequenceInterval(int index, int start, int end)
    {
        var data = Find("SEQS")!.Data;
        var at = Sequence(index);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at + NameLength), (uint)start);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(at + NameLength + 4), (uint)end);
    }

    public override void SetGlobalSequence(int index, int duration)
    {
        var data = Find("GLBS")?.Data ?? [];
        if ((uint)index >= (uint)(data.Length / 4))
        {
            throw new ArgumentOutOfRangeException(nameof(index), index, $"The model has {data.Length / 4} global sequence(s).");
        }

        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(index * 4), (uint)duration);
    }

    public override byte[] Write()
    {
        var lite = Find("LITE");
        if (lite is not null && lights.Any(light => light.Dirty))
        {
            lite.Data = [.. lights.SelectMany(light => light.ToBytes())];
        }

        using var stream = new MemoryStream();
        stream.Write(Magic);
        Span<byte> size = stackalloc byte[4];
        foreach (var chunk in chunks)
        {
            stream.Write(Encoding.ASCII.GetBytes(chunk.Tag));
            BinaryPrimitives.WriteUInt32LittleEndian(size, (uint)chunk.Data.Length);
            stream.Write(size);
            stream.Write(chunk.Data);
        }

        return stream.ToArray();
    }

    public MdxChunk? Find(string tag) => chunks.FirstOrDefault(chunk => chunk.Tag == tag);

    public static string ReadName(byte[] data, int at)
    {
        var span = data.AsSpan(at, NameLength);
        var end = span.IndexOf((byte)0);
        return Encoding.UTF8.GetString(end < 0 ? span : span[..end]);
    }

    public static void WriteName(byte[] data, int at, string name)
    {
        var bytes = Encoding.UTF8.GetBytes(name);
        if (bytes.Length >= NameLength)
        {
            throw new ArgumentException($"A name in an MDX model is at most {NameLength - 1} bytes.", nameof(name));
        }

        var span = data.AsSpan(at, NameLength);
        span.Clear();
        bytes.CopyTo(span);
    }

    // Where a sequence starts in the SEQS chunk.
    private int Sequence(int index)
    {
        var count = SequenceCount;
        return (uint)index < (uint)count
            ? index * SequenceSize
            : throw new ArgumentOutOfRangeException(nameof(index), index, $"The model has {count} sequence(s).");
    }
}
