using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Looks up Unicode character names for the SNBT <c>\N{name}</c> escape.
/// </summary>
/// <remarks>
/// <para>
/// Java 26.3 uses <c>Character.codePointOf</c>: it trims the name, folds it to
/// upper case, looks it up in the JDK character-name table, and then checks two
/// more things: names of the form <c>prefix + code point</c> for the JDK's
/// algorithmic ranges, and the exact generator name of that code point.
/// </para>
/// <para>
/// The explicit names are stored in an embedded Brotli-compressed table built
/// from the Unicode 16.0 <c>UnicodeData.txt</c> names, plus the control-character
/// names Java 25 accepts. The algorithmic range prefixes match the Java 25
/// runtime used by the 26.3 reference.
/// </para>
/// </remarks>
internal static class UnicodeCharacterNames
{
    private const string ResourceName = "MinecraftDotNet.Nbt.UnicodeCharacterNameData.br";

    private static readonly Lazy<Dictionary<string, int>> Names =
        new(LoadNames, LazyThreadSafetyMode.ExecutionAndPublication);

    // Java 25 Character.getName uses these range prefixes followed by the upper-case hex code point.
    private static readonly (string Prefix, int Start, int End)[] RangeNames =
    [
        ("SUPPLEMENTARY PRIVATE USE AREA A ", 0xF0000, 0xFFFFD),
        ("SUPPLEMENTARY PRIVATE USE AREA B ", 0x100000, 0x10FFFD),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION B ", 0x20000, 0x2A6DF),
        ("CJK UNIFIED IDEOGRAPHS ", 0x4E00, 0x9FFF),
        ("HANGUL SYLLABLES ", 0xAC00, 0xD7A3),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION F ", 0x2CEB0, 0x2EBE0),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION A ", 0x3400, 0x4DBF),
        ("PRIVATE USE AREA ", 0xE000, 0xF8FF),
        ("TANGUT ", 0x17000, 0x187F7),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION E ", 0x2B820, 0x2CEA1),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION G ", 0x30000, 0x3134A),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION H ", 0x31350, 0x323AF),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION C ", 0x2A700, 0x2B739),
        ("LOW SURROGATES ", 0xDC00, 0xDFFF),
        ("HIGH SURROGATES ", 0xD800, 0xDB7F),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION I ", 0x2EBF0, 0x2EE5D),
        ("CJK UNIFIED IDEOGRAPHS EXTENSION D ", 0x2B740, 0x2B81D),
        ("HIGH PRIVATE USE SURROGATES ", 0xDB80, 0xDBFF),
        ("TANGUT SUPPLEMENT ", 0x18D00, 0x18D08),
    ];

    public static bool TryGetCodePoint(string input, out int codePoint)
    {
        string name = input.Trim().ToUpperInvariant();
        if (Names.Value.TryGetValue(name, out codePoint))
        {
            return true;
        }

        int lastSpace = name.LastIndexOf(' ');
        if (lastSpace >= 0
            && TryParseHex(name.AsSpan(lastSpace + 1), out int candidate)
            && IsValidCodePoint(candidate)
            && name == GetRangeName(candidate))
        {
            codePoint = candidate;
            return true;
        }

        codePoint = 0;
        return false;
    }

    private static string? GetRangeName(int codePoint)
    {
        foreach ((string prefix, int start, int end) in RangeNames)
        {
            if (codePoint >= start && codePoint <= end)
            {
                return prefix + codePoint.ToString("X", CultureInfo.InvariantCulture);
            }
        }

        return null;
    }

    private static bool IsValidCodePoint(int codePoint) => (uint)codePoint <= 0x10FFFF;

    private static bool TryParseHex(ReadOnlySpan<char> text, out int value)
    {
        value = 0;
        if (text.IsEmpty)
        {
            return false;
        }

        foreach (char c in text)
        {
            int digit = c switch
            {
                >= '0' and <= '9' => c - '0',
                >= 'A' and <= 'F' => c - 'A' + 10,
                >= 'a' and <= 'f' => c - 'a' + 10,
                _ => -1,
            };
            if (digit < 0 || value > (0x10FFFF - digit) / 16)
            {
                return false;
            }

            value = value * 16 + digit;
        }

        return true;
    }

    private static Dictionary<string, int> LoadNames()
    {
        Stream? stream = typeof(UnicodeCharacterNames).Assembly.GetManifestResourceStream(ResourceName);
        if (stream is null)
        {
            throw new InvalidOperationException($"Missing embedded resource {ResourceName}.");
        }

        using (stream)
        using (var brotli = new BrotliStream(stream, CompressionMode.Decompress))
        using (var reader = new StreamReader(brotli, Encoding.UTF8))
        {
            var names = new Dictionary<string, int>(40087, StringComparer.Ordinal);
            while (reader.ReadLine() is { } line)
            {
                int separator = line.IndexOf('\t');
                if (separator <= 0)
                {
                    continue;
                }

                names.Add(
                    line[..separator],
                    int.Parse(line[(separator + 1)..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
            }

            return names;
        }
    }
}
