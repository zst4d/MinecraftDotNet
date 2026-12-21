using System.Globalization;
using System.Text;

namespace MinecraftDotNet.Util;

/// <summary>
/// String helpers used across the game. Port of the Java 26.3
/// <c>net.minecraft.util.StringUtil</c>.
/// </summary>
/// <remarks>
/// <para>
/// Java regex details are reproduced explicitly instead of using .NET's regex
/// engine: <c>\\v</c> in Java is the vertical-whitespace class
/// <c>[\n\u000B\f\r\u0085\u2028\u2029]</c>, while .NET's <c>\v</c> matches only
/// U+000B. The color-strip pattern is matched case-insensitively for ASCII
/// letters only, as Java's <c>(?i)</c> does for this pattern.
/// </para>
/// <para>
/// <see cref="IsWhitespace(int)"/> matches Java's
/// <c>Character.isWhitespace(int) || Character.isSpaceChar(int)</c>, which covers
/// the Unicode space/line/paragraph separators plus the ASCII control whitespace
/// characters. .NET's <see cref="char.IsWhiteSpace(char)"/> differs for several
/// characters (for example U+00A0 is not Java whitespace but is Java space).
/// </para>
/// </remarks>
public static class StringUtil
{
    public static string FormatTickDuration(int ticks, float tickrate)
    {
        int seconds = Mth.Floor(ticks / tickrate);
        int minutes = seconds / 60;
        seconds %= 60;
        int hours = minutes / 60;
        minutes %= 60;
        return hours > 0
            ? string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}:{2:D2}", hours, minutes, seconds)
            : string.Format(CultureInfo.InvariantCulture, "{0:D2}:{1:D2}", minutes, seconds);
    }

    public static string StripColor(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var builder = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '\u00A7' && i + 1 < input.Length && IsColorCodeCharacter(input[i + 1]))
            {
                i++;
                continue;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }

    public static bool IsNullOrEmpty(string? s) => string.IsNullOrEmpty(s);

    public static string TruncateStringIfNecessary(string s, int maxLength, bool addDotDotDotIfTruncated)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (s.Length <= maxLength)
        {
            return s;
        }

        return addDotDotDotIfTruncated && maxLength > 3
            ? string.Concat(s.AsSpan(0, maxLength - 3), "...")
            : s.Substring(0, maxLength);
    }

    public static int LineCount(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (s.Length == 0)
        {
            return 0;
        }

        int count = 1;
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\r' && i + 1 < s.Length && s[i + 1] == '\n')
            {
                count++;
                i++;
            }
            else if (IsJavaVerticalWhitespace(c))
            {
                count++;
            }
        }

        return count;
    }

    public static bool EndsWithNewLine(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        if (s.Length == 0)
        {
            return false;
        }

        char last = s[^1];
        if (last == '\n' && s.Length >= 2 && s[^2] == '\r')
        {
            return true;
        }

        return IsJavaVerticalWhitespace(last);
    }

    public static string TrimChatMessage(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        return TruncateStringIfNecessary(message, 256, false);
    }

    public static bool IsAllowedChatCharacter(int ch) => ch != 167 && ch >= 32 && ch != 127;

    public static bool IsValidPlayerName(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.Length > 16)
        {
            return false;
        }

        foreach (char c in name)
        {
            if (c <= 32 || c >= 127)
            {
                return false;
            }
        }

        return true;
    }

    public static string FilterText(string input) => FilterText(input, false);

    public static string FilterText(string input, bool multiline)
    {
        ArgumentNullException.ThrowIfNull(input);
        var builder = new StringBuilder(input.Length);
        foreach (char c in input)
        {
            if (IsAllowedChatCharacter(c))
            {
                builder.Append(c);
            }
            else if (multiline && c == '\n')
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    public static bool IsWhitespace(int codepoint)
    {
        if (codepoint is '\t' or '\n' or '\u000B' or '\f' or '\r'
            or >= '\u001C' and <= '\u001F')
        {
            return true;
        }

        if (codepoint < 0 || codepoint > 0x10FFFF)
        {
            return false;
        }

        if (codepoint is >= 0xD800 and <= 0xDFFF)
        {
            return false;
        }

        UnicodeCategory category = Rune.GetUnicodeCategory(new Rune(codepoint));
        return category is UnicodeCategory.SpaceSeparator
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator;
    }

    public static bool IsBlank(string? s)
    {
        if (string.IsNullOrEmpty(s))
        {
            return true;
        }

        foreach (char c in s)
        {
            if (!IsWhitespace(c))
            {
                return false;
            }
        }

        return true;
    }

    // Java Pattern's \v: [\n\x0B\f\r\x85\u2028\u2029].
    private static bool IsJavaVerticalWhitespace(char c) =>
        c is '\n' or '\u000B' or '\f' or '\r' or '\u0085' or '\u2028' or '\u2029';

    // Java (?i)\u00A7[0-9A-FK-OR]: ASCII letters only.
    private static bool IsColorCodeCharacter(char c) =>
        c is >= '0' and <= '9'
            or >= 'a' and <= 'f'
            or >= 'A' and <= 'F'
            or 'k' or 'K'
            or 'l' or 'L'
            or 'm' or 'M'
            or 'n' or 'N'
            or 'o' or 'O'
            or 'r' or 'R';
}
