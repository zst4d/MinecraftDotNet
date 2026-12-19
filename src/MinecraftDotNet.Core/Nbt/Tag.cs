namespace MinecraftDotNet.Nbt;

/// <summary>
/// One NBT value.
/// Port of the Java 26.3 <c>net.minecraft.nbt.Tag</c> interface.
/// </summary>
/// <remarks>
/// <para>
/// Java <c>Optional&lt;T&gt;</c> results become nullable values here: a getter returns
/// <c>null</c> when the tag does not provide that kind of value. In particular
/// <see cref="AsNumber"/> returns a boxed <see cref="object"/> that is a
/// <see cref="sbyte"/>, <see cref="short"/>, <see cref="int"/>, <see cref="long"/>,
/// <see cref="float"/>, or <see cref="double"/>.
/// </para>
/// <para>
/// Binary payload writing is ported as <see cref="Write"/>; the matching loader
/// is <see cref="TagType.Load"/>. Streaming visits use <see cref="Accept(StreamTagVisitor)"/>
/// or <see cref="AcceptAsRoot"/>. Compact SNBT parsing is in <see cref="TagParser"/>.
/// Not yet ported: pretty printing. See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public interface Tag
{
    public const int ObjectHeader = 8;
    public const int ArrayHeader = 12;
    public const int ObjectReference = 4;
    public const int StringSize = 28;
    public const sbyte TagEnd = 0;
    public const sbyte TagByte = 1;
    public const sbyte TagShort = 2;
    public const sbyte TagInt = 3;
    public const sbyte TagLong = 4;
    public const sbyte TagFloat = 5;
    public const sbyte TagDouble = 6;
    public const sbyte TagByteArray = 7;
    public const sbyte TagString = 8;
    public const sbyte TagList = 9;
    public const sbyte TagCompound = 10;
    public const sbyte TagIntArray = 11;
    public const sbyte TagLongArray = 12;
    public const int MaxDepth = 512;

    void Write(Stream output);

    sbyte GetId();

    TagType GetType();

    Tag Copy();

    int SizeInBytes();

    void Accept(TagVisitor visitor);

    StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor);

    void AcceptAsRoot(StreamTagVisitor output)
    {
        ArgumentNullException.ThrowIfNull(output);
        StreamTagVisitor.ValueResult entryResult = output.VisitRootEntry(GetType());
        if (entryResult == StreamTagVisitor.ValueResult.Continue)
        {
            Accept(output);
        }
    }

    // The Java default accessors, expressed directly on the interface.
    string? AsString() => null;

    object? AsNumber() => null;

    sbyte? AsByte() => AsNumber() is object number ? ToSByte(number) : null;

    short? AsShort() => AsNumber() is object number ? ToInt16(number) : null;

    int? AsInt() => AsNumber() is object number ? ToInt32(number) : null;

    long? AsLong() => AsNumber() is object number ? ToInt64(number) : null;

    float? AsFloat() => AsNumber() is object number ? ToSingle(number) : null;

    double? AsDouble() => AsNumber() is object number ? ToDouble(number) : null;

    bool? AsBoolean() => AsByte() is sbyte b ? b != 0 : null;

    byte[]? AsByteArray() => null;

    int[]? AsIntArray() => null;

    long[]? AsLongArray() => null;

    CompoundTag? AsCompound() => null;

    ListTag? AsList() => null;

    // Java Number narrowing: integral types mask to the low bits, float/double
    // go through Mth floor semantics. See the numeric tag classes.
    internal static sbyte ToSByte(object number) => number switch
    {
        sbyte v => v,
        short v => unchecked((sbyte)(v & 0xFF)),
        int v => unchecked((sbyte)(v & 0xFF)),
        long v => unchecked((sbyte)(v & 0xFF)),
        float v => unchecked((sbyte)(Util.Mth.Floor(v) & 0xFF)),
        double v => unchecked((sbyte)(Util.Mth.Floor(v) & 0xFF)),
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };

    internal static short ToInt16(object number) => number switch
    {
        sbyte v => v,
        short v => v,
        int v => unchecked((short)(v & 0xFFFF)),
        long v => unchecked((short)(v & 0xFFFF)),
        float v => unchecked((short)(Util.Mth.Floor(v) & 0xFFFF)),
        double v => unchecked((short)(Util.Mth.Floor(v) & 0xFFFF)),
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };

    internal static int ToInt32(object number) => number switch
    {
        sbyte v => v,
        short v => v,
        int v => v,
        long v => unchecked((int)v),
        float v => Util.Mth.Floor(v),
        double v => Util.Mth.Floor(v),
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };

    internal static long ToInt64(object number) => number switch
    {
        sbyte v => v,
        short v => v,
        int v => v,
        long v => v,
        float v => Util.Mth.DoubleToLong(v),
        double v => Util.Mth.DoubleToLong(Math.Floor(v)),
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };

    internal static float ToSingle(object number) => number switch
    {
        sbyte v => v,
        short v => v,
        int v => v,
        long v => v,
        float v => v,
        double v => (float)v,
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };

    internal static double ToDouble(object number) => number switch
    {
        sbyte v => v,
        short v => v,
        int v => v,
        long v => v,
        float v => v,
        double v => v,
        _ => throw new InvalidOperationException($"Not a number: {number}"),
    };
}
