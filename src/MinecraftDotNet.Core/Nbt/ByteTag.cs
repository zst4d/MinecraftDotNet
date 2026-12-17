namespace MinecraftDotNet.Nbt;

/// <summary>The byte tag, id 1. Immutable, with all 256 values cached.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.ByteTag</c> record.</remarks>
public sealed class ByteTag : NumericTag, IEquatable<ByteTag>
{
    public static readonly TagType Type = new(Tag.TagByte, "BYTE", "TAG_Byte", Load, Parse, 1);

    private static readonly ByteTag[] Cache = CreateCache();

    public static readonly ByteTag Zero = Cache[128];

    public static readonly ByteTag One = Cache[129];

    private ByteTag(sbyte value) => Value = value;

    public sbyte Value { get; }

    /// <summary>Returns the cached tag for the value. All 256 byte values are cached.</summary>
    public static ByteTag ValueOf(sbyte data) => Cache[unchecked(128 + data)];

    /// <summary>Returns <see cref="One"/> for true and <see cref="Zero"/> for false.</summary>
    public static ByteTag ValueOf(bool data) => data ? One : Zero;

    private static ByteTag[] CreateCache()
    {
        var cache = new ByteTag[256];
        for (int i = 0; i < cache.Length; i++)
        {
            cache[i] = new ByteTag(unchecked((sbyte)(i - 128)));
        }

        return cache;
    }

    public sbyte GetId() => Tag.TagByte;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 9;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitByte(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteByte(output, Value);
    }

    public sbyte ByteValue() => Value;

    public short ShortValue() => Value;

    public int IntValue() => Value;

    public long LongValue() => Value;

    public float FloatValue() => Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(ByteTag? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as ByteTag);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value + "b";

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(9L);
        return output.Visit(NbtBinary.ReadByte(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(9L);
        return ValueOf(NbtBinary.ReadByte(input));
    }
}
