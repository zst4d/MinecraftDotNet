namespace MinecraftDotNet.Nbt;

/// <summary>The int tag, id 3. Immutable. Values from -128 to 1024 are cached.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.IntTag</c> record.</remarks>
public sealed class IntTag : NumericTag, IEquatable<IntTag>
{
    public static readonly TagType Type = new(Tag.TagInt, "INT", "TAG_Int", Load, Parse, 4);

    private const int Low = -128;
    private const int High = 1024;

    private static readonly IntTag[] Cache = CreateCache();

    private IntTag(int value) => Value = value;

    public int Value { get; }

    /// <summary>
    /// Returns the cached tag for values from -128 to 1024, and a new tag otherwise.
    /// </summary>
    public static IntTag ValueOf(int i) =>
        i >= Low && i <= High ? Cache[i - Low] : new IntTag(i);

    private static IntTag[] CreateCache()
    {
        var cache = new IntTag[High - Low + 1];
        for (int i = 0; i < cache.Length; i++)
        {
            cache[i] = new IntTag(Low + i);
        }

        return cache;
    }

    public sbyte GetId() => Tag.TagInt;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 12;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitInt(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt32(output, Value);
    }

    public sbyte ByteValue() => unchecked((sbyte)(Value & 0xFF));

    public short ShortValue() => unchecked((short)(Value & 0xFFFF));

    public int IntValue() => Value;

    public long LongValue() => Value;

    public float FloatValue() => Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(IntTag? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as IntTag);

    public override int GetHashCode() => Value.GetHashCode();

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(12L);
        return output.Visit(NbtBinary.ReadInt32(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(12L);
        return ValueOf(NbtBinary.ReadInt32(input));
    }
}
