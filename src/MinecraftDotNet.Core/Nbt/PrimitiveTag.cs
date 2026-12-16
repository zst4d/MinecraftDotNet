namespace MinecraftDotNet.Nbt;

/// <summary>
/// A leaf tag: a numeric tag or a string tag.
/// Port of the Java 26.3 <c>net.minecraft.nbt.PrimitiveTag</c>.
/// </summary>
/// <remarks>
/// Java makes <c>copy()</c> return <c>this</c> here: primitive tags are immutable.
/// In C# the sealed descendant classes are immutable, so their <c>Copy()</c>
/// implementations also return <c>this</c>.
/// </remarks>
public interface PrimitiveTag : Tag
{
}

/// <summary>
/// A numeric tag. There is one class per numeric kind.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NumericTag</c> interface.
/// </summary>
/// <remarks>
/// Conversion follows the Java <c>Number</c> rules exactly: integral kinds mask to
/// the low bits when narrowing, and float/double kinds go through
/// <see cref="Util.Mth.Floor(float)"/> / <see cref="Util.Mth.Floor(double)"/> first.
/// See the concrete classes for the per-kind table.
/// </remarks>
public interface NumericTag : PrimitiveTag
{
    sbyte ByteValue();

    short ShortValue();

    int IntValue();

    long LongValue();

    float FloatValue();

    double DoubleValue();

    /// <summary>
    /// The boxed value (<see cref="sbyte"/>, <see cref="short"/>, <see cref="int"/>,
    /// <see cref="long"/>, <see cref="float"/>, or <see cref="double"/>).
    /// </summary>
    object Box();

    object? Tag.AsNumber() => Box();
}
