using System.Text;

namespace MinecraftDotNet.Nbt;

/// <summary>The string tag, id 8. Immutable.</summary>
/// <remarks>
/// Port of the Java 26.3 <c>net.minecraft.nbt.StringTag</c> record. The quote and
/// escape helpers match Java exactly; control characters use the SNBT escape names
/// from <c>SnbtGrammar</c> (<c>\b</c>, <c>\f</c>, <c>\n</c>, <c>\r</c>, <c>\t</c>),
/// or <c>\xHH</c> with upper-case hex digits for other characters below U+0020.
/// </remarks>
public sealed class StringTag : PrimitiveTag, IEquatable<StringTag>
{
    public static readonly TagType Type = new(Tag.TagString, "STRING", "TAG_String", Load, Parse, Skip);

    private static readonly StringTag Empty = new("");

    private StringTag(string value) => Value = value;

    public string Value { get; }

    /// <summary>Returns the shared empty tag for an empty string, and a new tag otherwise.</summary>
    public static StringTag ValueOf(string data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.Length == 0 ? Empty : new StringTag(data);
    }

    public sbyte GetId() => Tag.TagString;

    public new TagType GetType() => Type;

    public Tag Copy() => this;

    public int SizeInBytes() => 36 + 2 * Value.Length;

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteUtf(output, Value);
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitString(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(Value);
    }

    string? Tag.AsString() => Value;

    public bool Equals(StringTag? other) => other is not null && Value == other.Value;

    public override bool Equals(object? obj) => Equals(obj as StringTag);

    public override int GetHashCode() => JavaStringHash(Value);

    public override string ToString() => QuoteAndEscape(Value);

    /// <summary>
    /// Quotes and escapes a string for SNBT output. The quote character is chosen to
    /// avoid escaping the other quote where possible, as in Java.
    /// </summary>
    public static string QuoteAndEscape(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var result = new StringBuilder();
        QuoteAndEscape(input, result);
        return result.ToString();
    }

    /// <summary>Appends <see cref="QuoteAndEscape(string)"/> to an existing builder.</summary>
    public static void QuoteAndEscape(string input, StringBuilder result)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(result);
        int quoteMarkIndex = result.Length;
        result.Append(' ');
        char quote = '\0';

        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '\\')
            {
                result.Append("\\\\");
            }
            else if (c != '"' && c != '\'')
            {
                string? escaped = EscapeControlCharacter(c);
                if (escaped is not null)
                {
                    result.Append('\\');
                    result.Append(escaped);
                }
                else
                {
                    result.Append(c);
                }
            }
            else
            {
                if (quote == '\0')
                {
                    quote = c == '"' ? '\'' : '"';
                }

                if (quote == c)
                {
                    result.Append('\\');
                }

                result.Append(c);
            }
        }

        if (quote == '\0')
        {
            quote = '"';
        }

        result[quoteMarkIndex] = quote;
        result.Append(quote);
    }

    /// <summary>Escapes quotes, backslashes, and control characters, without adding quotes.</summary>
    public static string EscapeWithoutQuotes(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var result = new StringBuilder();
        EscapeWithoutQuotes(input, result);
        return result.ToString();
    }

    /// <summary>Appends <see cref="EscapeWithoutQuotes(string)"/> to an existing builder.</summary>
    public static void EscapeWithoutQuotes(string input, StringBuilder result)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(result);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            switch (c)
            {
                case '"':
                case '\'':
                case '\\':
                    result.Append('\\');
                    result.Append(c);
                    break;
                default:
                    string? escaped = EscapeControlCharacter(c);
                    if (escaped is not null)
                    {
                        result.Append('\\');
                        result.Append(escaped);
                    }
                    else
                    {
                        result.Append(c);
                    }

                    break;
            }
        }
    }

    // SnbtGrammar.escapeControlCharacters: null when the character needs no escape.
    internal static string? EscapeControlCharacter(char c) => c switch
    {
        '\b' => "b",
        '\f' => "f",
        '\n' => "n",
        '\r' => "r",
        '\t' => "t",
        < ' ' => $"x{(int)c:X2}",
        _ => null,
    };

    // Java String.hashCode: h = 31 * h + c over UTF-16 code units, wrapping.
    internal static int JavaStringHash(string value)
    {
        unchecked
        {
            int hash = 0;
            foreach (char c in value)
            {
                hash = 31 * hash + c;
            }

            return hash;
        }
    }

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(36L);
        string data = NbtBinary.ReadUtf(input);
        accounter.AccountBytes(2L, data.Length);
        return output.Visit(data);
    }

    private static void Skip(Stream input, NbtAccounter accounter) =>
        NbtBinary.SkipString(input);

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(36L);
        string data = NbtBinary.ReadUtf(input);
        accounter.AccountBytes(2L, data.Length);
        return ValueOf(data);
    }
}
