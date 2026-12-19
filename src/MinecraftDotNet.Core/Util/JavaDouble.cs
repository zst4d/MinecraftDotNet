using MinecraftDotNet.Nbt;

namespace MinecraftDotNet.Util;

/// <summary>
/// Small helpers matching Java <c>Double</c> semantics that .NET does not share.
/// </summary>
internal static class JavaDouble
{
    private const long CanonicalNaNBits = 0x7FF8000000000000L;

    public static long DoubleToLongBits(double value) =>
        double.IsNaN(value) ? CanonicalNaNBits : BitConverter.DoubleToInt64Bits(value);

    public static int Compare(double left, double right)
    {
        if (left < right)
        {
            return -1;
        }

        if (left > right)
        {
            return 1;
        }

        long leftBits = DoubleToLongBits(left);
        long rightBits = DoubleToLongBits(right);
        return leftBits == rightBits ? 0 : leftBits < rightBits ? -1 : 1;
    }

    public static int HashCode(double value)
    {
        long bits = DoubleToLongBits(value);
        return unchecked((int)(bits ^ (bits >>> 32)));
    }

    public static double NextUp(double value)
    {
        if (double.IsNaN(value) || double.IsPositiveInfinity(value))
        {
            return value;
        }

        if (value == 0.0)
        {
            return double.Epsilon;
        }

        long bits = BitConverter.DoubleToInt64Bits(value);
        bits += value > 0.0 ? 1L : -1L;
        return BitConverter.Int64BitsToDouble(bits);
    }

    public static double NextDown(double value)
    {
        if (double.IsNaN(value) || double.IsNegativeInfinity(value))
        {
            return value;
        }

        if (value == 0.0)
        {
            return -double.Epsilon;
        }

        long bits = BitConverter.DoubleToInt64Bits(value);
        bits += value > 0.0 ? -1L : 1L;
        return BitConverter.Int64BitsToDouble(bits);
    }

    public static string ToString(double value) => JavaDoubleText.Format(value);
}
