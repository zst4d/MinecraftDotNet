namespace MinecraftDotNet.Nbt;

/// <summary>The short tag, id 2. Immutable. Values from -128 to 1024 are cached.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.ShortTag</c> record.</remarks>
public sealed class ShortTag : NumericTag, IEquatable<ShortTag>
{
    public static readonly TagType Type = new(Tag.TagShort, "SHORT", "TAG_Short", Load, Parse, 2);

    private const int Low = -128;
    private const int High = 1024;

    private static readonly ShortTag[] Cache = CreateCache();

    private ShortTag(short value) => Value = value;

    public short Value { get; }

    /// <summary>
    /// Returns the cached tag for values from -128 to 1024, and a new tag otherwise.
    /// </summary>
    public static ShortTag ValueOf(short i) =>
        i >= Low && i <= High ? Cache[i - Low] : new ShortTag(i);

    private static ShortTag[] CreateCache()
    {
        var cache = new ShortTag[High - Low + 1];
        for (int i = 0; i < cache.Length; i++)
        {
            cache[i] = new ShortTag(unchecked((short)(Low + i)));
        }

        return cache;
    }

    public sbyte GetId() => Tag.TagShort;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 10;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitShort(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt16(output, Value);
    }

    public sbyte ByteValue() => unchecked((sbyte)(Value & 0xFF));

    public short ShortValue() => Value;

    public int IntValue() => Value;

    public long LongValue() => Value;

    public float FloatValue() => Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(ShortTag? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as ShortTag);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value + "s";

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(10L);
        return output.Visit(NbtBinary.ReadInt16(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(10L);
        return ValueOf(NbtBinary.ReadInt16(input));
    }
}
