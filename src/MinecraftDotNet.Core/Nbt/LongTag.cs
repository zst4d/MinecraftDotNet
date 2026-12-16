namespace MinecraftDotNet.Nbt;

/// <summary>The long tag, id 4. Immutable. Values from -128 to 1024 are cached.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.LongTag</c> record.</remarks>
public sealed class LongTag : NumericTag, IEquatable<LongTag>
{
    public static readonly TagType Type = new(Tag.TagLong, "LONG", "TAG_Long", Load, Parse, 8);

    private const long Low = -128L;
    private const long High = 1024L;

    private static readonly LongTag[] Cache = CreateCache();

    private LongTag(long value) => Value = value;

    public long Value { get; }

    /// <summary>
    /// Returns the cached tag for values from -128 to 1024, and a new tag otherwise.
    /// </summary>
    public static LongTag ValueOf(long i) =>
        i >= Low && i <= High ? Cache[unchecked((int)i - (int)Low)] : new LongTag(i);

    private static LongTag[] CreateCache()
    {
        var cache = new LongTag[High - Low + 1];
        for (int i = 0; i < cache.Length; i++)
        {
            cache[i] = new LongTag(Low + i);
        }

        return cache;
    }

    public sbyte GetId() => Tag.TagLong;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 16;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitLong(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt64(output, Value);
    }

    public sbyte ByteValue() => unchecked((sbyte)(Value & 0xFF));

    public short ShortValue() => unchecked((short)(Value & 0xFFFF));

    public int IntValue() => unchecked((int)Value);

    public long LongValue() => Value;

    public float FloatValue() => Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(LongTag? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as LongTag);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value + "L";

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(16L);
        return output.Visit(NbtBinary.ReadInt64(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(16L);
        return ValueOf(NbtBinary.ReadInt64(input));
    }
}
