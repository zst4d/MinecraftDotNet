namespace MinecraftDotNet.Nbt;

/// <summary>The float tag, id 5. Immutable. Java float equality applies.</summary>
/// <remarks>Port of the Java 26.3 <c>net.minecraft.nbt.FloatTag</c> record.</remarks>
public sealed class FloatTag : NumericTag, IEquatable<FloatTag>
{
    public static readonly TagType Type = new(Tag.TagFloat, "FLOAT", "TAG_Float", Load, Parse, 4);

    public static readonly FloatTag Zero = new(0.0F);

    private FloatTag(float value) => Value = value;

    public float Value { get; }

    /// <summary>Returns <see cref="Zero"/> for any zero (including -0.0F), and a new tag otherwise.</summary>
    public static FloatTag ValueOf(float data) => data == 0.0F ? Zero : new FloatTag(data);

    public sbyte GetId() => Tag.TagFloat;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 12;

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitFloat(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteSingle(output, Value);
    }

    public sbyte ByteValue() => unchecked((sbyte)(Util.Mth.Floor(Value) & 0xFF));

    public short ShortValue() => unchecked((short)(Util.Mth.Floor(Value) & 0xFFFF));

    public int IntValue() => Util.Mth.Floor(Value);

    public long LongValue() => Util.Mth.DoubleToLong(Value);

    public float FloatValue() => Value;

    public double DoubleValue() => Value;

    public object Box() => Value;

    public bool Equals(FloatTag? other) =>
        other is not null && JavaFloatEquals(Value, other.Value);

    public override bool Equals(object? obj) => Equals(obj as FloatTag);

    public override int GetHashCode() => JavaFloatHash(Value);

    public override string ToString() => JavaFloatText.Format(Value) + "f";

    // Java Float.equals uses floatToIntBits: NaN equals NaN, +0.0 does not equal -0.0.
    internal static bool JavaFloatEquals(float a, float b) =>
        float.IsNaN(a) && float.IsNaN(b)
            || BitConverter.SingleToInt32Bits(a) == BitConverter.SingleToInt32Bits(b);

    internal static int JavaFloatHash(float v) =>
        float.IsNaN(v) ? 0x7FC00000 : BitConverter.SingleToInt32Bits(v);

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(12L);
        return output.Visit(NbtBinary.ReadSingle(input));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(12L);
        return ValueOf(NbtBinary.ReadSingle(input));
    }
}
