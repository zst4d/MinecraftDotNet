using System.Globalization;
using System.Text;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Formats a float the way Java's <c>Float.toString</c> does.
/// </summary>
/// <remarks>
/// <para>
/// Java uses scientific notation when the decimal exponent is at least 7 or at
/// most -4, and plain notation otherwise. Shortest digits come from the .NET
/// round-trip format. When that format has only one significant digit, the
/// closest two-significant-digit form is used instead, matching Java's shortest
/// representation (for example <c>Double.MIN_VALUE</c> is <c>4.9E-324</c>, not
/// <c>5.0E-324</c>). The exponent is written with one <c>E</c> and no <c>+</c>
/// sign, and the mantissa always has a decimal point.
/// </para>
/// <para>
/// Special values follow Java: <c>NaN</c>, <c>Infinity</c>, <c>-Infinity</c>,
/// and <c>-0.0</c> for negative zero.
/// </para>
/// </remarks>
internal static class JavaFloatText
{
    internal static string Format(float value)
    {
        if (float.IsNaN(value))
        {
            return "NaN";
        }

        if (float.IsPositiveInfinity(value))
        {
            return "Infinity";
        }

        if (float.IsNegativeInfinity(value))
        {
            return "-Infinity";
        }

        if (value == 0.0F)
        {
            return BitConverter.SingleToInt32Bits(value) < 0 ? "-0.0" : "0.0";
        }

        string digits = JavaFloatTextFormatter.SourceText(value);
        return JavaFloatTextFormatter.Rewrite(digits);
    }
}

/// <summary>
/// Formats a double the way Java's <c>Double.toString</c> does.
/// </summary>
/// <remarks>
/// Same rules as <see cref="JavaFloatText"/>, with the plain/scientific switch at
/// an exponent of at least 7 or at most -4 as well (Java uses the same bounds for
/// both float and double).
/// </remarks>
internal static class JavaDoubleText
{
    internal static string Format(double value)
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

        string digits = JavaFloatTextFormatter.SourceText(value);
        return JavaFloatTextFormatter.Rewrite(digits);
    }
}

/// <summary>
/// Rewrites a .NET round-trip number string into Java's <c>toString</c> form.
/// </summary>
/// <remarks>
/// .NET may print plain form where Java needs scientific form, and the other way
/// round. The digits are rebuilt from the .NET digits, so the value is unchanged.
/// </remarks>
internal static class JavaFloatTextFormatter
{
    internal static string SourceText(float value) => SourceText(value.ToString("R", CultureInfo.InvariantCulture), value.ToString("E1", CultureInfo.InvariantCulture));

    internal static string SourceText(double value) => SourceText(value.ToString("R", CultureInfo.InvariantCulture), value.ToString("E1", CultureInfo.InvariantCulture));

    private static string SourceText(string shortest, string twoDigit)
    {
        int count = 0;
        foreach (char c in shortest)
        {
            if (c == 'E' || c == 'e')
            {
                break;
            }

            if (c >= '1' && c <= '9' && ++count > 1)
            {
                return shortest;
            }
        }

        return count == 1 ? twoDigit : shortest;
    }

    internal static string Rewrite(string text)
    {
        ParseParts(text, out bool negative, out StringBuilder digits, out int magnitude);
        bool scientific = magnitude >= 7 || magnitude <= -4;

        var result = new StringBuilder();
        if (negative)
        {
            result.Append('-');
        }

        if (!scientific)
        {
            AppendPlain(result, digits, magnitude);
        }
        else
        {
            AppendScientific(result, digits, magnitude);
        }

        return result.ToString();
    }

    private static void ParseParts(string text, out bool negative, out StringBuilder digits, out int magnitude)
    {
        negative = false;
        digits = new StringBuilder();
        magnitude = 0;

        int i = 0;
        if (text.Length > 0 && text[0] == '-')
        {
            negative = true;
            i = 1;
        }

        int dotIndex = -1;
        int explicitExponent = 0;
        int exponentSign = 1;
        bool inExponent = false;

        for (; i < text.Length; i++)
        {
            char c = text[i];
            if (c == 'E' || c == 'e')
            {
                inExponent = true;
                continue;
            }

            if (inExponent)
            {
                if (c == '-')
                {
                    exponentSign = -1;
                }
                else if (c >= '0' && c <= '9')
                {
                    explicitExponent = explicitExponent * 10 + (c - '0');
                }

                continue;
            }

            if (c == '.')
            {
                dotIndex = digits.Length;
                continue;
            }

            digits.Append(c);
        }

        if (dotIndex < 0)
        {
            dotIndex = digits.Length;
        }

        explicitExponent *= exponentSign;
        int digitsBeforeDot = dotIndex;

        // Strip leading zeros, then trailing zeros.
        int start = 0;
        while (start < digits.Length && digits[start] == '0')
        {
            start++;
        }

        int end = digits.Length;
        // Decimal exponent of the first significant digit.
        magnitude = explicitExponent + digitsBeforeDot - 1 - start;
        while (end > start && digits[end - 1] == '0')
        {
            end--;
        }

        string trimmed = digits.ToString(start, end - start);
        digits.Clear();
        digits.Append(trimmed);

    }

    private static void AppendPlain(StringBuilder result, StringBuilder digits, int exponent)
    {
        int pointPos = exponent + 1;
        if (pointPos <= 0)
        {
            result.Append("0.");
            result.Append('0', -pointPos);
            result.Append(digits);
        }
        else if (pointPos >= digits.Length)
        {
            result.Append(digits);
            result.Append('0', pointPos - digits.Length);
            result.Append(".0");
        }
        else
        {
            result.Append(digits.ToString(0, pointPos));
            result.Append('.');
            result.Append(digits.ToString(pointPos, digits.Length - pointPos));
        }
    }

    private static void AppendScientific(StringBuilder result, StringBuilder digits, int magnitude)
    {
        result.Append(digits[0]);
        result.Append('.');
        if (digits.Length > 1)
        {
            result.Append(digits.ToString(1, digits.Length - 1));
        }
        else
        {
            result.Append('0');
        }

        result.Append('E');
        result.Append(magnitude.ToString(CultureInfo.InvariantCulture));
    }
}
