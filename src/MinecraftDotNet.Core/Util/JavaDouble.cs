using System.Globalization;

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

    public static string ToString(double value)
    {
        if (double.IsNaN(value))
        {
            return "NaN";
        }

        if (double.IsPositiveInfinity(value))
        {
            return "Infinity";
        }

        if (double.IsNegativeInfinity(value))
        {
            return "-Infinity";
        }

        if (value == 0.0)
        {
            return BitConverter.DoubleToInt64Bits(value) < 0 ? "-0.0" : "0.0";
        }

        string text = value.ToString("R", CultureInfo.InvariantCulture);
        int exponentIndex = text.IndexOf('E');
        if (exponentIndex >= 0)
        {
            string mantissa = text[..exponentIndex];
            if (!mantissa.Contains('.'))
            {
                mantissa += ".0";
            }

            string exponent = text[(exponentIndex + 1)..];
            char sign = exponent[0];
            string digits = exponent[1..].TrimStart('0');
            if (digits.Length == 0)
            {
                digits = "0";
            }

            return sign == '-' ? $"{mantissa}E-{digits}" : $"{mantissa}E{digits}";
        }

        return text.Contains('.') ? text : text + ".0";
    }
}
