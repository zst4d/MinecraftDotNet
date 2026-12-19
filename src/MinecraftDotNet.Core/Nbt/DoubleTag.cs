namespace MinecraftDotNet.Nbt;

/// <summary>The double tag, id 6. Immutable. Java double equality applies.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.DoubleTag</c> record.</remarks>
public sealed class DoubleTag : NumericTag, IEquatable<DoubleTag>
{
    public static readonly TagType Type = new(Tag.TagDouble, "DOUBLE", "TAG_Double", Load, Parse, 8);

    public static readonly DoubleTag Zero = new(0.0);

    private DoubleTag(double value) => Value = value;

    public double Value { get; }

    /// <summary>Returns <see cref="Zero"/> for any zero (including -0.0), and a new tag otherwise.</summary>
    public static DoubleTag ValueOf(double data) => data == 0.0 ? Zero : new DoubleTag(data);

    public sbyte GetId() => Tag.TagDouble;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 16;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitDouble(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteDouble(output, Value);
    }

    public sbyte ByteValue() => unchecked((sbyte)(Util.Mth.Floor(Value) & 0xFF));

    public short ShortValue() => unchecked((short)(Util.Mth.Floor(Value) & 0xFFFF));

    public int IntValue() => Util.Mth.Floor(Value);

    public long LongValue() => Util.Mth.DoubleToLong(Math.Floor(Value)); // Java: (long) Math.floor(value)

    public float FloatValue() => (float)Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(DoubleTag? other) =>
        other is not null && JavaDoubleEquals(Value, other.Value);

    public override bool Equals(object? obj) => Equals(obj as DoubleTag);

    public override int GetHashCode() => JavaDoubleHash(Value);

    public override string ToString() => JavaDoubleText.Format(Value) + "d";

    // Java Double.equals uses doubleToLongBits: NaN equals NaN, +0.0 does not equal -0.0.
    internal static bool JavaDoubleEquals(double a, double b) =>
        double.IsNaN(a) && double.IsNaN(b)
            || BitConverter.DoubleToInt64Bits(a) == BitConverter.DoubleToInt64Bits(b);

    internal static int JavaDoubleHash(double v)
    {
        long bits = double.IsNaN(v) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(v);
        return unchecked((int)(bits ^ (bits >>> 32)));
    }

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(16L);
        return output.Visit(NbtBinary.ReadDouble(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(16L);
        return ValueOf(NbtBinary.ReadDouble(input));
    }
}
