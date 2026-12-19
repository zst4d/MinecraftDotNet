using System.Globalization;
using System.Text;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Parses compact SNBT text into NBT tags.
/// </summary>
/// <remarks>
/// <para>
/// Port of the compact parser in Java 26.3 <c>TagParser</c> and
/// <c>SnbtGrammar</c>. It accepts the same literal forms, spacing, numeric
/// suffixes, string escapes, arrays, lists, compounds, and built-in operations
/// (<c>bool</c> and <c>uuid</c>).
/// </para>
/// <para>
/// Java is generic over <c>DynamicOps&lt;T&gt;</c> and can return any
/// <c>NbtOps</c> result. This port has no <c>NbtOps</c> yet, so it returns
/// <see cref="Tag"/> objects directly. Brigadier <c>StringReader</c> and the
/// command-argument overloads are not ported yet; parse full strings with
/// <see cref="ParseFully"/> or <see cref="ParseCompoundFully"/>.
/// </para>
/// </remarks>
public static class TagParser
{
    public const char ElementSeparator = ',';
    public const char NameValueSeparator = ':';

    /// <summary>Parses one complete tag. Leading and trailing Java whitespace is allowed.</summary>
    public static Tag ParseFully(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return new SnbtParser(input).ParseFully();
    }

    /// <summary>Parses one complete compound tag.</summary>
    public static CompoundTag ParseCompoundFully(string input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var parser = new SnbtParser(input);
        Tag result = parser.ParseFully();
        if (result is CompoundTag compound)
        {
            return compound;
        }

        throw new SnbtParseException("Expected compound tag", parser.Cursor);
    }

    private sealed class SnbtParser
    {
        private const string ErrorTrailingData = "Unexpected trailing data";
        private const string ErrorEmptyKey = "Key cannot be empty";
        private const string ErrorExpectedIntegerType = "Expected an integer number";
        private const string ErrorExpectedNonNegative = "Expected a non-negative number";
        private const string ErrorInvalidCharacterName = "Invalid Unicode character name";
        private const string ErrorInvalidArrayElementType = "Invalid array element type";
        private const string ErrorInvalidUnquotedStart = "Unquoted strings can't start with digits 0-9, + or -";
        private const string ErrorExpectedUnquotedString = "Expected a valid unquoted string";
        private const string ErrorInvalidStringContents = "Invalid string contents";
        private const string ErrorExpectedBinaryNumeral = "Expected a binary number";
        private const string ErrorUnderscoreNotAllowed =
            "Underscore characters are not allowed at the start or end of a number";
        private const string ErrorExpectedDecimalNumeral = "Expected a decimal number";
        private const string ErrorExpectedHexNumeral = "Expected a hexadecimal number";
        private const string ErrorLeadingZeroNotAllowed = "Decimal numbers can't start with 0";
        private const string ErrorInfinityNotAllowed = "Non-finite numbers are not allowed";
        private const string ErrorExpectedNumberOrBoolean = "Expected a number or a boolean";
        private const string ErrorExpectedStringUuid = "Expected a string representing a valid UUID";

        private readonly string _input;
        private int _cursor;
        private int _errorPosition = -1;
        private string? _errorMessage;

        public SnbtParser(string input)
        {
            _input = input;
        }

        public int Cursor => _cursor;

        public Tag ParseFully()
        {
            _cursor = 0;
            _errorPosition = -1;
            _errorMessage = null;
            Tag? result = ParseLiteral();
            SkipWhitespace();
            if (result is null)
            {
                string message = _errorMessage ?? ErrorExpectedUnquotedString;
                throw new SnbtParseException(message, Math.Max(0, _errorPosition));
            }

            if (_cursor < _input.Length)
            {
                throw new SnbtParseException(ErrorTrailingData, _cursor);
            }

            return result;
        }

        private void RecordError(string message, int position)
        {
            // Packrat LongestOnly keeps the first error at the furthest position.
            if (position > _errorPosition)
            {
                _errorPosition = position;
                _errorMessage = message;
            }
        }

        private bool CanRead => _cursor < _input.Length;

        private char Peek() => _input[_cursor];

        private void SkipWhitespace()
        {
            while (CanRead && IsJavaWhitespace(_input[_cursor]))
            {
                _cursor++;
            }
        }

        private bool TryConsume(char expected)
        {
            SkipWhitespace();
            if (!CanRead || _input[_cursor] != expected)
            {
                RecordError($"Expected literal {expected}", _cursor);
                return false;
            }

            _cursor++;
            return true;
        }

        private Tag? ParseLiteral()
        {
            SkipWhitespace();
            if (!CanRead)
            {
                return ParseUnquotedOrBuiltin();
            }

            char c = _input[_cursor];
            if (CanStartNumber(c))
            {
                int start = _cursor;
                if (TryParseFloatLiteral(out Tag? floatTag))
                {
                    return floatTag;
                }

                _cursor = start;
                if (TryParseIntegerTag(out Tag? integerTag, out bool invalidValue))
                {
                    return integerTag;
                }

                _cursor = start;
                if (invalidValue)
                {
                    return null;
                }
            }
            else if (c is '"' or '\'')
            {
                return ParseQuotedStringLiteral();
            }
            else if (c == '{')
            {
                return ParseMapLiteral();
            }
            else if (c == '[')
            {
                return ParseListLiteral();
            }

            return ParseUnquotedOrBuiltin();
        }

        private Tag? ParseQuotedStringLiteral()
        {
            string? value = ParseQuotedStringValue();
            return value is null ? null : StringTag.ValueOf(value);
        }

        private string? ParseQuotedStringValue()
        {
            SkipWhitespace();
            if (!CanRead || _input[_cursor] is not ('"' or '\''))
            {
                RecordError("Expected literal \"", _cursor);
                return null;
            }

            char quote = _input[_cursor];
            _cursor++;
            var builder = new StringBuilder();
            while (true)
            {
                if (!CanRead)
                {
                    RecordError(ErrorInvalidStringContents, _cursor);
                    return null;
                }

                char c = _input[_cursor];
                if (c == quote)
                {
                    _cursor++;
                    return builder.ToString();
                }

                if (c == '\\')
                {
                    _cursor++;
                    if (!TryParseStringEscape(builder))
                    {
                        return null;
                    }

                    continue;
                }

                builder.Append(c);
                _cursor++;
            }
        }

        private bool TryParseStringEscape(StringBuilder builder)
        {
            // Java terminals skip whitespace between the backslash and the escape letter.
            SkipWhitespace();
            if (!CanRead)
            {
                RecordError("Expected literal b", _cursor);
                return false;
            }

            char c = _input[_cursor];
            switch (c)
            {
                case 'b':
                    _cursor++;
                    builder.Append('\b');
                    return true;
                case 's':
                    _cursor++;
                    builder.Append(' ');
                    return true;
                case 't':
                    _cursor++;
                    builder.Append('\t');
                    return true;
                case 'n':
                    _cursor++;
                    builder.Append('\n');
                    return true;
                case 'f':
                    _cursor++;
                    builder.Append('\f');
                    return true;
                case 'r':
                    _cursor++;
                    builder.Append('\r');
                    return true;
                case '\\':
                    _cursor++;
                    builder.Append('\\');
                    return true;
                case '\'':
                    _cursor++;
                    builder.Append('\'');
                    return true;
                case '"':
                    _cursor++;
                    builder.Append('"');
                    return true;
                case 'x':
                    _cursor++;
                    if (!TryReadHexEscape(2, out uint byteValue))
                    {
                        return false;
                    }

                    builder.Append((char)byteValue);
                    return true;
                case 'u':
                    _cursor++;
                    if (!TryReadHexEscape(4, out uint codePoint4))
                    {
                        return false;
                    }

                    AppendCodePoint(builder, (int)codePoint4);
                    return true;
                case 'U':
                    _cursor++;
                    if (!TryReadHexEscape(8, out uint codePoint8))
                    {
                        return false;
                    }

                    if (codePoint8 > 0x10FFFF)
                    {
                        RecordError(
                            FormattableString.Invariant($"Invalid Unicode character value: U+{codePoint8:X8}"),
                            _cursor);
                        return false;
                    }

                    AppendCodePoint(builder, (int)codePoint8);
                    return true;
                case 'N':
                    return TryParseNamedUnicodeEscape(builder);
                default:
                    RecordError("Expected literal b", _cursor);
                    return false;
            }
        }

        private bool TryParseNamedUnicodeEscape(StringBuilder builder)
        {
            _cursor++; // N
            SkipWhitespace();
            if (!CanRead || _input[_cursor] != '{')
            {
                RecordError("Expected literal {", _cursor);
                return false;
            }

            _cursor++;
            int nameStart = _cursor;
            // The Java name pattern starts directly after '{'; whitespace is part of the name pattern only if it is a space.
            while (CanRead && IsUnicodeNameCharacter(_input[_cursor]))
            {
                _cursor++;
            }

            if (_cursor == nameStart)
            {
                RecordError(ErrorInvalidCharacterName, _cursor);
                return false;
            }

            string name = _input[nameStart.._cursor];
            SkipWhitespace();
            if (!CanRead || _input[_cursor] != '}')
            {
                RecordError("Expected literal }", _cursor);
                return false;
            }

            _cursor++;
            if (!UnicodeCharacterNames.TryGetCodePoint(name, out int codePoint))
            {
                RecordError(ErrorInvalidCharacterName, _cursor);
                return false;
            }

            AppendCodePoint(builder, codePoint);
            return true;
        }

        private bool TryReadHexEscape(int length, out uint value)
        {
            int start = _cursor;
            value = 0;
            for (int i = 0; i < length; i++)
            {
                if (!CanRead || !TryHexValue(_input[_cursor], out int digit))
                {
                    RecordError(
                        FormattableString.Invariant($"Expected a character literal of length {length}"),
                        start);
                    return false;
                }

                value = value * 16 + (uint)digit;
                _cursor++;
            }

            return true;
        }

        private static void AppendCodePoint(StringBuilder builder, int codePoint)
        {
            if (codePoint <= 0xFFFF)
            {
                builder.Append((char)codePoint);
                return;
            }

            int supplementary = codePoint - 0x10000;
            builder.Append((char)(0xD800 + (supplementary >> 10)));
            builder.Append((char)(0xDC00 + (supplementary & 0x3FF)));
        }

        private Tag? ParseMapLiteral()
        {
            if (!TryConsume('{'))
            {
                return null;
            }

            var compound = new CompoundTag();
            bool first = true;
            while (true)
            {
                int beforeSeparator = _cursor;
                if (!first)
                {
                    SkipWhitespace();
                    if (CanRead && _input[_cursor] == ElementSeparator)
                    {
                        _cursor++;
                    }
                    else
                    {
                        RecordError($"Expected literal {ElementSeparator}", _cursor);
                        _cursor = beforeSeparator;
                        break;
                    }
                }

                int afterSeparator = _cursor;
                string? key = ParseMapKey();
                if (key is null)
                {
                    _cursor = afterSeparator;
                    break;
                }

                if (!TryConsume(NameValueSeparator))
                {
                    _cursor = afterSeparator;
                    break;
                }

                Tag? value = ParseLiteral();
                if (value is null)
                {
                    _cursor = afterSeparator;
                    break;
                }

                if (key.Length == 0)
                {
                    RecordError(ErrorEmptyKey, _cursor);
                    _cursor = afterSeparator;
                    break;
                }

                compound.Put(key, value);
                first = false;
            }

            return TryConsume('}') ? compound : null;
        }

        private string? ParseMapKey()
        {
            SkipWhitespace();
            int keyStart = _cursor;
            if (!CanRead || _input[_cursor] != '"')
            {
                // The quoted-string alternative is tried first in Java.
                RecordError("Expected literal \"", keyStart);
            }

            if (!CanRead)
            {
                RecordError(ErrorExpectedUnquotedString, keyStart);
                return null;
            }

            if (_input[_cursor] is '"' or '\'')
            {
                return ParseQuotedStringValue();
            }

            string key = ReadUnquotedString();
            if (key.Length == 0)
            {
                RecordError(ErrorExpectedUnquotedString, _cursor);
                return null;
            }

            return key;
        }

        private Tag? ParseListLiteral()
        {
            if (!TryConsume('['))
            {
                return null;
            }

            int afterBracket = _cursor;
            SkipWhitespace();
            if (CanRead && _input[_cursor] is 'B' or 'L' or 'I')
            {
                int prefixPosition = _cursor;
                ArrayPrefix prefix = _input[_cursor] switch
                {
                    'B' => ArrayPrefix.Byte,
                    'L' => ArrayPrefix.Long,
                    _ => ArrayPrefix.Int,
                };
                if (prefix != ArrayPrefix.Byte)
                {
                    RecordError("Expected literal B", prefixPosition);
                }

                _cursor++;
                SkipWhitespace();
                if (CanRead && _input[_cursor] == ';')
                {
                    _cursor++;
                    return ParseArrayLiteral(prefix);
                }

                RecordError("Expected literal ;", _cursor);
            }
            else
            {
                RecordError("Expected literal B", _cursor);
            }

            _cursor = afterBracket;
            var elements = new List<Tag>();
            bool first = true;
            while (true)
            {
                int beforeSeparator = _cursor;
                if (!first)
                {
                    SkipWhitespace();
                    if (CanRead && _input[_cursor] == ElementSeparator)
                    {
                        _cursor++;
                    }
                    else
                    {
                        RecordError($"Expected literal {ElementSeparator}", _cursor);
                        _cursor = beforeSeparator;
                        break;
                    }
                }

                int afterSeparator = _cursor;
                Tag? element = ParseLiteral();
                if (element is null)
                {
                    _cursor = afterSeparator;
                    break;
                }

                elements.Add(element);
                first = false;
            }

            return TryConsume(']') ? new ListTag(elements) : null;
        }

        private Tag? ParseArrayLiteral(ArrayPrefix prefix)
        {
            var entries = new List<IntegerLiteral>();
            bool first = true;
            while (true)
            {
                int beforeSeparator = _cursor;
                if (!first)
                {
                    SkipWhitespace();
                    if (CanRead && _input[_cursor] == ElementSeparator)
                    {
                        _cursor++;
                    }
                    else
                    {
                        RecordError($"Expected literal {ElementSeparator}", _cursor);
                        _cursor = beforeSeparator;
                        break;
                    }
                }

                int afterSeparator = _cursor;
                if (!TryParseIntegerLiteralSyntax(out IntegerLiteral literal))
                {
                    _cursor = afterSeparator;
                    break;
                }

                entries.Add(literal);
                first = false;
            }

            if (!TryConsume(']'))
            {
                return null;
            }

            return CreateArrayTag(prefix, entries);
        }

        private Tag? CreateArrayTag(ArrayPrefix prefix, List<IntegerLiteral> entries)
        {
            if (entries.Count == 0)
            {
                return prefix switch
                {
                    ArrayPrefix.Byte => new ByteArrayTag([]),
                    ArrayPrefix.Int => new IntArrayTag([]),
                    _ => new LongArrayTag([]),
                };
            }

            switch (prefix)
            {
                case ArrayPrefix.Byte:
                {
                    var values = new byte[entries.Count];
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (!TryConvertArrayEntry(entries[i], prefix, out object? number))
                        {
                            return null;
                        }

                        values[i] = unchecked((byte)(sbyte)number!);
                    }

                    return new ByteArrayTag(values);
                }
                case ArrayPrefix.Int:
                {
                    var values = new int[entries.Count];
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (!TryConvertArrayEntry(entries[i], prefix, out object? number))
                        {
                            return null;
                        }

                        values[i] = number switch
                        {
                            sbyte b => b,
                            short s => s,
                            int value => value,
                            _ => default,
                        };
                    }

                    return new IntArrayTag(values);
                }
                default:
                {
                    var values = new long[entries.Count];
                    for (int i = 0; i < entries.Count; i++)
                    {
                        if (!TryConvertArrayEntry(entries[i], prefix, out object? number))
                        {
                            return null;
                        }

                        values[i] = number switch
                        {
                            sbyte b => b,
                            short s => s,
                            int value => value,
                            long value => value,
                            _ => default,
                        };
                    }

                    return new LongArrayTag(values);
                }
            }
        }

        private bool TryConvertArrayEntry(IntegerLiteral literal, ArrayPrefix prefix, out object? number)
        {
            number = null;
            IntType actualType = literal.Suffix.Type == IntType.None
                ? DefaultArrayType(prefix)
                : literal.Suffix.Type;
            if (!IsArrayTypeAllowed(prefix, actualType))
            {
                RecordError(ErrorInvalidArrayElementType, _cursor);
                return false;
            }

            return TryConvertInteger(literal, actualType, _cursor, out number);
        }

        private static IntType DefaultArrayType(ArrayPrefix prefix) => prefix switch
        {
            ArrayPrefix.Byte => IntType.Byte,
            ArrayPrefix.Int => IntType.Int,
            _ => IntType.Long,
        };

        private static bool IsArrayTypeAllowed(ArrayPrefix prefix, IntType type) => prefix switch
        {
            ArrayPrefix.Byte => type == IntType.Byte,
            ArrayPrefix.Int => type is IntType.Byte or IntType.Short or IntType.Int,
            _ => type is IntType.Byte or IntType.Short or IntType.Int or IntType.Long,
        };

        private Tag? ParseUnquotedOrBuiltin()
        {
            SkipWhitespace();
            string contents = ReadUnquotedString();
            if (contents.Length == 0)
            {
                RecordError(ErrorExpectedUnquotedString, _cursor);
                return null;
            }

            bool hasArguments = TryParseBuiltinArguments(out List<Tag>? arguments);
            if (CanStartNumber(contents[0]))
            {
                RecordError(ErrorInvalidUnquotedStart, _cursor);
                return null;
            }

            if (hasArguments)
            {
                return ExecuteBuiltin(contents, arguments!);
            }

            if (string.Equals(contents, "true", StringComparison.OrdinalIgnoreCase))
            {
                return ByteTag.ValueOf(true);
            }

            if (string.Equals(contents, "false", StringComparison.OrdinalIgnoreCase))
            {
                return ByteTag.ValueOf(false);
            }

            return StringTag.ValueOf(contents);
        }

        private bool TryParseBuiltinArguments(out List<Tag>? arguments)
        {
            // Returns true if an opening parenthesis was present. Java keeps the
            // parsed arguments in scope even when ')' fails.
            arguments = null;
            int afterName = _cursor;
            SkipWhitespace();
            int openPosition = _cursor;
            if (!CanRead || _input[_cursor] != '(')
            {
                RecordError("Expected literal (", openPosition);
                _cursor = afterName;
                return false;
            }

            _cursor++;
            var values = new List<Tag>();
            bool first = true;
            while (true)
            {
                int beforeSeparator = _cursor;
                if (!first)
                {
                    SkipWhitespace();
                    if (CanRead && _input[_cursor] == ElementSeparator)
                    {
                        _cursor++;
                    }
                    else
                    {
                        RecordError($"Expected literal {ElementSeparator}", _cursor);
                        _cursor = beforeSeparator;
                        break;
                    }
                }

                int afterSeparator = _cursor;
                Tag? value = ParseLiteral();
                if (value is null)
                {
                    _cursor = afterSeparator;
                    break;
                }

                values.Add(value);
                first = false;
            }

            arguments = values;
            if (!TryConsume(')'))
            {
                _cursor = afterName;
            }

            return true;
        }

        private Tag? ExecuteBuiltin(string name, List<Tag> arguments)
        {
            if (name == "bool" && arguments.Count == 1)
            {
                object? number = arguments[0].AsNumber();
                if (number is null)
                {
                    RecordError(ErrorExpectedNumberOrBoolean, _cursor);
                    return null;
                }

                double value = Convert.ToDouble(number, CultureInfo.InvariantCulture);
                return ByteTag.ValueOf(value != 0.0);
            }

            if (name == "uuid" && arguments.Count == 1)
            {
                if (arguments[0] is not StringTag stringTag
                    || !TryParseJavaUuid(stringTag.Value, out IntArrayTag? uuidTag))
                {
                    RecordError(ErrorExpectedStringUuid, _cursor);
                    return null;
                }

                return uuidTag;
            }

            RecordError(
                FormattableString.Invariant($"No such operation: {name}/{arguments.Count}"),
                _cursor);
            return null;
        }

        private string ReadUnquotedString()
        {
            int start = _cursor;
            while (CanRead && IsAllowedInUnquotedString(_input[_cursor]))
            {
                _cursor++;
            }

            return _input[start.._cursor];
        }

        private static bool TryParseJavaUuid(string value, out IntArrayTag? tag)
        {
            tag = null;
            if (value.Length == 36
                && value[8] == '-'
                && value[13] == '-'
                && value[18] == '-'
                && value[23] == '-'
                && TryParse4Nibbles(value, 0, out int a)
                && TryParse4Nibbles(value, 4, out int b)
                && TryParse4Nibbles(value, 9, out int c)
                && TryParse4Nibbles(value, 14, out int d)
                && TryParse4Nibbles(value, 19, out int e)
                && TryParse4Nibbles(value, 24, out int f)
                && TryParse4Nibbles(value, 28, out int g)
                && TryParse4Nibbles(value, 32, out int h))
            {
                long most = ((long)a << 48) | ((long)b << 32) | ((long)c << 16) | (long)d;
                long least = ((long)e << 48) | ((long)f << 32) | ((long)g << 16) | (long)h;
                tag = UuidToIntArray(most, least);
                return true;
            }

            if (value.Length > 36)
            {
                return false;
            }

            int dash1 = value.IndexOf('-');
            int dash2 = IndexOfFrom(value, '-', dash1 + 1);
            int dash3 = IndexOfFrom(value, '-', dash2 + 1);
            int dash4 = IndexOfFrom(value, '-', dash3 + 1);
            int dash5 = IndexOfFrom(value, '-', dash4 + 1);
            if (dash1 < 0 || dash2 < 0 || dash3 < 0 || dash4 < 0 || dash5 >= 0)
            {
                return false;
            }

            if (!TryParseJavaLongHex(value, 0, dash1, out long part0)
                || !TryParseJavaLongHex(value, dash1 + 1, dash2, out long part1)
                || !TryParseJavaLongHex(value, dash2 + 1, dash3, out long part2)
                || !TryParseJavaLongHex(value, dash3 + 1, dash4, out long part3)
                || !TryParseJavaLongHex(value, dash4 + 1, value.Length, out long part4))
            {
                return false;
            }

            long mostSigBits = part0 & 0xFFFFFFFFL;
            mostSigBits <<= 16;
            mostSigBits |= part1 & 0xFFFFL;
            mostSigBits <<= 16;
            mostSigBits |= part2 & 0xFFFFL;
            long leastSigBits = part3 & 0xFFFFL;
            leastSigBits <<= 48;
            leastSigBits |= part4 & 0xFFFFFFFFFFFFL;
            tag = UuidToIntArray(mostSigBits, leastSigBits);
            return true;
        }

        private static IntArrayTag UuidToIntArray(long mostSignificantBits, long leastSignificantBits)
        {
            unchecked
            {
                return new IntArrayTag(
                [
                    (int)(mostSignificantBits >> 32),
                    (int)mostSignificantBits,
                    (int)(leastSignificantBits >> 32),
                    (int)leastSignificantBits,
                ]);
            }
        }

        private static bool TryParse4Nibbles(string value, int start, out int result)
        {
            result = 0;
            for (int i = 0; i < 4; i++)
            {
                if (!TryHexValue(value[start + i], out int digit))
                {
                    result = 0;
                    return false;
                }

                result = (result << 4) | digit;
            }

            return true;
        }

        private static int IndexOfFrom(string value, char target, int fromIndex)
        {
            if (fromIndex < 0)
            {
                fromIndex = 0;
            }

            return fromIndex >= value.Length ? -1 : value.IndexOf(target, fromIndex);
        }

        private static bool TryParseJavaLongHex(string value, int begin, int end, out long result)
        {
            result = 0;
            int index = begin;
            bool negative = false;
            if (index < end && value[index] is '-' or '+')
            {
                negative = value[index] == '-';
                index++;
            }

            if (index >= end)
            {
                return false;
            }

            ulong magnitude = 0;
            ulong limit = negative ? 9223372036854775808UL : long.MaxValue;
            for (; index < end; index++)
            {
                if (!TryHexValue(value[index], out int digit))
                {
                    return false;
                }

                if (magnitude > (limit - (uint)digit) / 16)
                {
                    return false;
                }

                magnitude = magnitude * 16 + (uint)digit;
            }

            if (negative)
            {
                result = magnitude == 9223372036854775808UL
                    ? long.MinValue
                    : -(long)magnitude;
            }
            else
            {
                result = (long)magnitude;
            }

            return true;
        }

        private bool TryParseIntegerTag(out Tag? tag, out bool invalidValue)
        {
            tag = null;
            invalidValue = false;
            int start = _cursor;
            if (!TryParseIntegerLiteralSyntax(out IntegerLiteral literal))
            {
                return false;
            }

            int errorPosition = _cursor;
            IntType type = literal.Suffix.Type == IntType.None ? IntType.Int : literal.Suffix.Type;
            if (!TryConvertInteger(literal, type, errorPosition, out object? number))
            {
                invalidValue = true;
                _cursor = start;
                return false;
            }

            tag = type switch
            {
                IntType.Byte => ByteTag.ValueOf((sbyte)number!),
                IntType.Short => ShortTag.ValueOf((short)number!),
                IntType.Int => IntTag.ValueOf((int)number!),
                IntType.Long => LongTag.ValueOf((long)number!),
                _ => null,
            };
            return tag is not null;
        }

        private bool TryParseIntegerLiteralSyntax(out IntegerLiteral literal)
        {
            literal = default;
            int start = _cursor;
            IntSign sign = ReadOptionalSign();
            SkipWhitespace();
            IntBase baseKind;
            string digits;

            if (CanRead && _input[_cursor] == '0')
            {
                _cursor++;
                int afterZero = _cursor;
                SkipWhitespace();
                if (CanRead && _input[_cursor] is 'x' or 'X')
                {
                    _cursor++;
                    if (!TryReadNumberRun(NumberKind.Hex, out string? hexDigits))
                    {
                        _cursor = start;
                        return false;
                    }

                    baseKind = IntBase.Hex;
                    digits = hexDigits;
                }
                else
                {
                    _cursor = afterZero;
                    SkipWhitespace();
                    RecordError("Expected literal x|X", _cursor);
                    bool binaryParsed = false;
                    digits = string.Empty;
                    baseKind = IntBase.Decimal;
                    if (CanRead && _input[_cursor] is 'b' or 'B')
                    {
                        _cursor++;
                        if (TryReadNumberRun(NumberKind.Binary, out string? binaryDigits))
                        {
                            binaryParsed = true;
                            baseKind = IntBase.Binary;
                            digits = binaryDigits;
                        }
                        else
                        {
                            _cursor = afterZero;
                        }
                    }

                    if (!binaryParsed)
                    {
                        _cursor = afterZero;
                        if (TryReadNumberRun(NumberKind.Decimal, out _))
                        {
                            RecordError(ErrorLeadingZeroNotAllowed, _cursor);
                            _cursor = start;
                            return false;
                        }

                        _cursor = afterZero;
                        baseKind = IntBase.Decimal;
                        digits = "0";
                    }
                }
            }
            else
            {
                if (!TryReadNumberRun(NumberKind.Decimal, out string? decimalDigits))
                {
                    _cursor = start;
                    return false;
                }

                baseKind = IntBase.Decimal;
                digits = decimalDigits;
            }

            int beforeSuffix = _cursor;
            if (!TryReadIntegerSuffix(out IntegerSuffix suffix))
            {
                _cursor = beforeSuffix;
                suffix = default;
            }

            literal = new IntegerLiteral(sign, baseKind, digits, suffix);
            return true;
        }

        private bool TryReadIntegerSuffix(out IntegerSuffix suffix)
        {
            suffix = default;
            int start = _cursor;
            SkipWhitespace();
            int firstPosition = _cursor;
            if (!CanRead)
            {
                RecordError("Expected literal u|U", firstPosition);
                _cursor = start;
                return false;
            }

            char first = _input[_cursor];
            if (first is 'u' or 'U')
            {
                _cursor++;
                SkipWhitespace();
                int secondPosition = _cursor;
                if (CanRead && TryMapIntType(_input[_cursor], out IntType type))
                {
                    if (type != IntType.Byte)
                    {
                        RecordError("Expected literal b|B", secondPosition);
                    }

                    _cursor++;
                    suffix = new IntegerSuffix(SignedPrefix.Unsigned, type);
                    return true;
                }

                RecordError("Expected literal b|B", secondPosition);
                _cursor = start;
                return false;
            }

            RecordError("Expected literal u|U", firstPosition);
            if (first is 's' or 'S')
            {
                _cursor++;
                int afterFirst = _cursor;
                SkipWhitespace();
                int secondPosition = _cursor;
                if (CanRead && TryMapIntType(_input[_cursor], out IntType type))
                {
                    if (type != IntType.Byte)
                    {
                        RecordError("Expected literal b|B", secondPosition);
                    }

                    _cursor++;
                    suffix = new IntegerSuffix(SignedPrefix.Signed, type);
                    return true;
                }

                // The two-character signed form failed; try the single-character short suffix.
                RecordError("Expected literal b|B", secondPosition);
                _cursor = afterFirst;
                suffix = new IntegerSuffix(SignedPrefix.None, IntType.Short);
                return true;
            }

            if (TryMapIntType(first, out IntType singleType))
            {
                _cursor++;
                suffix = new IntegerSuffix(SignedPrefix.None, singleType);
                return true;
            }

            _cursor = start;
            return false;
        }

        private static bool TryMapIntType(char c, out IntType type)
        {
            switch (c)
            {
                case 'b':
                case 'B':
                    type = IntType.Byte;
                    return true;
                case 's':
                case 'S':
                    type = IntType.Short;
                    return true;
                case 'i':
                case 'I':
                    type = IntType.Int;
                    return true;
                case 'l':
                case 'L':
                    type = IntType.Long;
                    return true;
                default:
                    type = IntType.None;
                    return false;
            }
        }

        private bool TryConvertInteger(
            IntegerLiteral literal,
            IntType type,
            int errorPosition,
            out object? number)
        {
            number = null;
            SignedPrefix signedPrefix = literal.Suffix.Signed != SignedPrefix.None
                ? literal.Suffix.Signed
                : literal.Base is IntBase.Binary or IntBase.Hex
                    ? SignedPrefix.Unsigned
                    : SignedPrefix.Signed;
            if (signedPrefix == SignedPrefix.Unsigned && literal.Sign == IntSign.Minus)
            {
                RecordError(ErrorExpectedNonNegative, errorPosition);
                return false;
            }

            string cleaned = RemoveUnderscores(literal.Digits);
            bool negative = signedPrefix == SignedPrefix.Signed && literal.Sign == IntSign.Minus;
            int radix = literal.Base switch
            {
                IntBase.Binary => 2,
                IntBase.Hex => 16,
                _ => 10,
            };

            if (signedPrefix == SignedPrefix.Signed)
            {
                ulong limit = negative
                    ? type switch
                    {
                        IntType.Byte => 128UL,
                        IntType.Short => 32768UL,
                        IntType.Int => 2147483648UL,
                        IntType.Long => 9223372036854775808UL,
                        _ => 0UL,
                    }
                    : type switch
                    {
                        IntType.Byte => 127UL,
                        IntType.Short => 32767UL,
                        IntType.Int => 2147483647UL,
                        IntType.Long => 9223372036854775807UL,
                        _ => 0UL,
                    };
                if (type == IntType.None)
                {
                    RecordError(ErrorExpectedIntegerType, errorPosition);
                    return false;
                }

                if (!TryParseMagnitude(cleaned, radix, limit, out ulong magnitude))
                {
                    RecordError(NumberParseFailure(literal, type, signedPrefix, cleaned, radix), errorPosition);
                    return false;
                }

                switch (type)
                {
                    case IntType.Byte:
                    {
                        long value = negative ? -(long)magnitude : (long)magnitude;
                        number = unchecked((sbyte)value);
                        return true;
                    }
                    case IntType.Short:
                    {
                        long value = negative ? -(long)magnitude : (long)magnitude;
                        number = unchecked((short)value);
                        return true;
                    }
                    case IntType.Int:
                    {
                        long value = negative ? -(long)magnitude : (long)magnitude;
                        number = unchecked((int)value);
                        return true;
                    }
                    case IntType.Long:
                    {
                        number = negative
                            ? magnitude == 9223372036854775808UL ? long.MinValue : -(long)magnitude
                            : (long)magnitude;
                        return true;
                    }
                }
            }
            else
            {
                ulong limit = type switch
                {
                    IntType.Byte => 255UL,
                    IntType.Short => 65535UL,
                    IntType.Int => uint.MaxValue,
                    IntType.Long => ulong.MaxValue,
                    _ => 0UL,
                };
                if (type == IntType.None)
                {
                    RecordError(ErrorExpectedIntegerType, errorPosition);
                    return false;
                }

                if (!TryParseMagnitude(cleaned, radix, limit, out ulong magnitude))
                {
                    RecordError(NumberParseFailure(literal, type, signedPrefix, cleaned, radix), errorPosition);
                    return false;
                }

                number = type switch
                {
                    IntType.Byte => unchecked((sbyte)magnitude),
                    IntType.Short => unchecked((short)magnitude),
                    IntType.Int => unchecked((int)magnitude),
                    IntType.Long => unchecked((long)magnitude),
                    _ => null,
                };
                return true;
            }

            RecordError(ErrorExpectedIntegerType, errorPosition);
            return false;
        }

        private static string NumberParseFailure(
            IntegerLiteral literal,
            IntType type,
            SignedPrefix signedPrefix,
            string cleanedDigits,
            int radix)
        {
            string fixedDigits = literal.Sign == IntSign.Minus ? "-" + cleanedDigits : cleanedDigits;
            if (signedPrefix == SignedPrefix.Signed)
            {
                if (type is IntType.Byte or IntType.Short)
                {
                    return FormattableString.Invariant(
                        $"Failed to parse number: Value out of range. Value:\"{fixedDigits}\" Radix:{radix}");
                }

                return FormattableString.Invariant($"Failed to parse number: {ParseFailureMessage(fixedDigits, radix)}");
            }

            switch (type)
            {
                case IntType.Byte:
                    if (!TryParseMagnitude(cleanedDigits, radix, int.MaxValue, out ulong byteValue))
                    {
                        return FormattableString.Invariant($"Failed to parse number: {ParseFailureMessage(cleanedDigits, radix)}");
                    }

                    return FormattableString.Invariant($"Failed to parse number: out of range: {byteValue}");
                case IntType.Short:
                    if (!TryParseMagnitude(cleanedDigits, radix, int.MaxValue, out ulong shortValue))
                    {
                        return FormattableString.Invariant($"Failed to parse number: {ParseFailureMessage(cleanedDigits, radix)}");
                    }

                    return FormattableString.Invariant($"Failed to parse number: out of range: {shortValue}");
                case IntType.Int:
                    return FormattableString.Invariant(
                        $"Failed to parse number: String value {cleanedDigits} exceeds range of unsigned int.");
                case IntType.Long:
                    return FormattableString.Invariant(
                        $"Failed to parse number: String value {cleanedDigits} exceeds range of unsigned long.");
                default:
                    return FormattableString.Invariant($"Failed to parse number: {ParseFailureMessage(fixedDigits, radix)}");
            }
        }

        private static string ParseFailureMessage(string digits, int radix) =>
            radix == 10
                ? FormattableString.Invariant($"For input string: \"{digits}\"")
                : FormattableString.Invariant($"For input string: \"{digits}\" under radix {radix}");

        private static bool TryParseMagnitude(string digits, int radix, ulong limit, out ulong value)
        {
            value = 0;
            if (digits.Length == 0)
            {
                return false;
            }

            foreach (char c in digits)
            {
                int digit = c switch
                {
                    >= '0' and <= '9' => c - '0',
                    >= 'a' and <= 'f' => c - 'a' + 10,
                    >= 'A' and <= 'F' => c - 'A' + 10,
                    _ => -1,
                };
                if (digit < 0 || digit >= radix)
                {
                    return false;
                }

                ulong unsignedDigit = (uint)digit;
                if (value > (limit - unsignedDigit) / (uint)radix)
                {
                    return false;
                }

                value = value * (uint)radix + unsignedDigit;
            }

            return true;
        }

        private static string RemoveUnderscores(string digits)
        {
            if (!digits.Contains('_', StringComparison.Ordinal))
            {
                return digits;
            }

            var builder = new StringBuilder(digits.Length);
            foreach (char c in digits)
            {
                if (c != '_')
                {
                    builder.Append(c);
                }
            }

            return builder.ToString();
        }

        private bool TryParseFloatLiteral(out Tag? tag)
        {
            tag = null;
            int start = _cursor;
            if (TryParseFloatBranch1(out tag))
            {
                return true;
            }

            _cursor = start;
            if (TryParseFloatBranch2(out tag))
            {
                return true;
            }

            _cursor = start;
            if (TryParseFloatBranch3(out tag))
            {
                return true;
            }

            _cursor = start;
            if (TryParseFloatBranch4(out tag))
            {
                return true;
            }

            _cursor = start;
            tag = null;
            return false;
        }

        private bool TryParseFloatBranch1(out Tag? tag)
        {
            tag = null;
            int start = _cursor;
            IntSign sign = ReadOptionalSign();
            if (!TryReadNumberRun(NumberKind.Decimal, out string? whole))
            {
                _cursor = start;
                return false;
            }

            SkipWhitespace();
            if (!CanRead || _input[_cursor] != '.')
            {
                RecordError("Expected literal .", _cursor);
                _cursor = start;
                return false;
            }

            _cursor++;
            string? fraction = null;
            int fractionMark = _cursor;
            if (TryReadNumberRun(NumberKind.Decimal, out string? fractionDigits))
            {
                fraction = fractionDigits;
            }
            else
            {
                _cursor = fractionMark;
            }

            SignedString? exponent = null;
            int exponentMark = _cursor;
            if (TryReadExponent(out SignedString exponentValue))
            {
                exponent = exponentValue;
            }
            else
            {
                _cursor = exponentMark;
            }

            FloatSuffix? suffix = null;
            int suffixMark = _cursor;
            if (TryReadFloatSuffix(out FloatSuffix suffixValue))
            {
                suffix = suffixValue;
            }
            else
            {
                _cursor = suffixMark;
            }

            if (!TryCreateFloat(sign, whole, fraction, exponent, suffix, out tag))
            {
                _cursor = start;
                return false;
            }

            return true;
        }

        private bool TryParseFloatBranch2(out Tag? tag)
        {
            tag = null;
            int start = _cursor;
            IntSign sign = ReadOptionalSign();
            SkipWhitespace();
            if (!CanRead || _input[_cursor] != '.')
            {
                RecordError("Expected literal .", _cursor);
                _cursor = start;
                return false;
            }

            _cursor++;
            if (!TryReadNumberRun(NumberKind.Decimal, out string? fraction))
            {
                _cursor = start;
                return false;
            }

            SignedString? exponent = null;
            int exponentMark = _cursor;
            if (TryReadExponent(out SignedString exponentValue))
            {
                exponent = exponentValue;
            }
            else
            {
                _cursor = exponentMark;
            }

            FloatSuffix? suffix = null;
            int suffixMark = _cursor;
            if (TryReadFloatSuffix(out FloatSuffix suffixValue))
            {
                suffix = suffixValue;
            }
            else
            {
                _cursor = suffixMark;
            }

            if (!TryCreateFloat(sign, null, fraction, exponent, suffix, out tag))
            {
                _cursor = start;
                return false;
            }

            return true;
        }

        private bool TryParseFloatBranch3(out Tag? tag)
        {
            tag = null;
            int start = _cursor;
            IntSign sign = ReadOptionalSign();
            if (!TryReadNumberRun(NumberKind.Decimal, out string? whole))
            {
                _cursor = start;
                return false;
            }

            if (!TryReadExponent(out SignedString exponent))
            {
                _cursor = start;
                return false;
            }

            FloatSuffix? suffix = null;
            int suffixMark = _cursor;
            if (TryReadFloatSuffix(out FloatSuffix suffixValue))
            {
                suffix = suffixValue;
            }
            else
            {
                _cursor = suffixMark;
            }

            if (!TryCreateFloat(sign, whole, null, exponent, suffix, out tag))
            {
                _cursor = start;
                return false;
            }

            return true;
        }

        private bool TryParseFloatBranch4(out Tag? tag)
        {
            tag = null;
            int start = _cursor;
            IntSign sign = ReadOptionalSign();
            if (!TryReadNumberRun(NumberKind.Decimal, out string? whole))
            {
                _cursor = start;
                return false;
            }

            SignedString? exponent = null;
            int exponentMark = _cursor;
            if (TryReadExponent(out SignedString exponentValue))
            {
                exponent = exponentValue;
            }
            else
            {
                _cursor = exponentMark;
            }

            if (!TryReadFloatSuffix(out FloatSuffix suffix))
            {
                _cursor = start;
                return false;
            }

            if (!TryCreateFloat(sign, whole, null, exponent, suffix, out tag))
            {
                _cursor = start;
                return false;
            }

            return true;
        }

        private IntSign ReadOptionalSign()
        {
            int start = _cursor;
            SkipWhitespace();
            int signPosition = _cursor;
            if (CanRead && _input[_cursor] == '+')
            {
                _cursor++;
                return IntSign.Plus;
            }

            RecordError("Expected literal +", signPosition);
            if (CanRead && _input[_cursor] == '-')
            {
                _cursor++;
                return IntSign.Minus;
            }

            _cursor = start;
            return IntSign.Plus;
        }

        private bool TryReadExponent(out SignedString exponent)
        {
            exponent = default;
            int start = _cursor;
            SkipWhitespace();
            if (!CanRead || _input[_cursor] is not ('e' or 'E'))
            {
                RecordError("Expected literal e|E", _cursor);
                _cursor = start;
                return false;
            }

            _cursor++;
            IntSign sign = ReadOptionalSign();
            if (!TryReadNumberRun(NumberKind.Decimal, out string? digits))
            {
                _cursor = start;
                return false;
            }

            exponent = new SignedString(sign, digits);
            return true;
        }

        private bool TryReadFloatSuffix(out FloatSuffix suffix)
        {
            suffix = default;
            int start = _cursor;
            SkipWhitespace();
            int suffixPosition = _cursor;
            if (CanRead && _input[_cursor] is 'f' or 'F')
            {
                _cursor++;
                suffix = FloatSuffix.Float;
                return true;
            }

            RecordError("Expected literal f|F", suffixPosition);
            if (CanRead && _input[_cursor] is 'd' or 'D')
            {
                _cursor++;
                suffix = FloatSuffix.Double;
                return true;
            }

            _cursor = start;
            return false;
        }

        private bool TryCreateFloat(
            IntSign sign,
            string? whole,
            string? fraction,
            SignedString? exponent,
            FloatSuffix? suffix,
            out Tag? tag)
        {
            tag = null;
            var builder = new StringBuilder();
            if (sign == IntSign.Minus)
            {
                builder.Append('-');
            }

            if (whole is not null)
            {
                AppendDigits(builder, whole);
            }
            else if (fraction is not null)
            {
                builder.Append('0');
            }

            if (fraction is not null)
            {
                builder.Append('.');
                AppendDigits(builder, fraction);
            }

            if (exponent is not null)
            {
                builder.Append('e');
                if (exponent.Value.Sign == IntSign.Minus)
                {
                    builder.Append('-');
                }

                AppendDigits(builder, exponent.Value.Digits);
            }

            string text = builder.ToString();
            try
            {
                if (suffix == FloatSuffix.Float)
                {
                    float value = float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (!float.IsFinite(value))
                    {
                        RecordError(ErrorInfinityNotAllowed, _cursor);
                        return false;
                    }

                    tag = FloatTag.ValueOf(value);
                    return true;
                }

                double doubleValue = double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
                if (!double.IsFinite(doubleValue))
                {
                    RecordError(ErrorInfinityNotAllowed, _cursor);
                    return false;
                }

                tag = DoubleTag.ValueOf(doubleValue);
                return true;
            }
            catch (Exception exception) when (exception is FormatException or OverflowException)
            {
                RecordError(
                    FormattableString.Invariant($"Failed to parse number: {exception.Message}"),
                    _cursor);
                return false;
            }
        }

        private static void AppendDigits(StringBuilder builder, string digits)
        {
            foreach (char c in digits)
            {
                if (c != '_')
                {
                    builder.Append(c);
                }
            }
        }

        private bool TryReadNumberRun(NumberKind kind, out string digits)
        {
            int original = _cursor;
            SkipWhitespace();
            int start = _cursor;
            while (CanRead && IsNumberCharacter(kind, _input[_cursor]))
            {
                _cursor++;
            }

            int length = _cursor - start;
            if (length == 0)
            {
                RecordError(kind switch
                {
                    NumberKind.Binary => ErrorExpectedBinaryNumeral,
                    NumberKind.Hex => ErrorExpectedHexNumeral,
                    _ => ErrorExpectedDecimalNumeral,
                }, start);
                _cursor = original;
                digits = string.Empty;
                return false;
            }

            if (_input[start] == '_' || _input[_cursor - 1] == '_')
            {
                RecordError(ErrorUnderscoreNotAllowed, start);
                _cursor = original;
                digits = string.Empty;
                return false;
            }

            digits = _input[start.._cursor];
            return true;
        }

        private static bool IsNumberCharacter(NumberKind kind, char c) => kind switch
        {
            NumberKind.Binary => c is '0' or '1' or '_',
            NumberKind.Hex => c is >= '0' and <= '9' or >= 'A' and <= 'F' or >= 'a' and <= 'f' or '_',
            _ => c is >= '0' and <= '9' or '_',
        };

        private static bool CanStartNumber(char c) =>
            c is '+' or '-' or '.' or (>= '0' and <= '9');

        private static bool IsAllowedInUnquotedString(char c) =>
            c is >= '0' and <= '9'
                or >= 'A' and <= 'Z'
                or >= 'a' and <= 'z'
                or '_'
                or '-'
                or '.'
                or '+';

        private static bool IsUnicodeNameCharacter(char c) =>
            c is >= '0' and <= '9'
                or >= 'A' and <= 'Z'
                or >= 'a' and <= 'z'
                or '-'
                or ' ';

        private static bool TryHexValue(char c, out int value)
        {
            switch (c)
            {
                case >= '0' and <= '9':
                    value = c - '0';
                    return true;
                case >= 'A' and <= 'F':
                    value = c - 'A' + 10;
                    return true;
                case >= 'a' and <= 'f':
                    value = c - 'a' + 10;
                    return true;
                default:
                    value = 0;
                    return false;
            }
        }

        // Java Character.isWhitespace(char): Unicode space separators except the
        // non-breaking spaces, plus the ASCII/control whitespace set.
        private static bool IsJavaWhitespace(char c) =>
            c is '\t' or '\n' or '\u000B' or '\f' or '\r'
                or '\u001C' or '\u001D' or '\u001E' or '\u001F'
                or '\u0020' or '\u1680'
                or (>= '\u2000' and <= '\u2006')
                or (>= '\u2008' and <= '\u200A')
                or '\u2028' or '\u2029' or '\u205F' or '\u3000';

        private enum IntSign
        {
            Plus,
            Minus,
        }

        private enum IntBase
        {
            Decimal,
            Hex,
            Binary,
        }

        private enum NumberKind
        {
            Decimal,
            Hex,
            Binary,
        }

        private enum IntType
        {
            None,
            Byte,
            Short,
            Int,
            Long,
        }

        private enum SignedPrefix
        {
            None,
            Signed,
            Unsigned,
        }

        private enum FloatSuffix
        {
            Float,
            Double,
        }

        private enum ArrayPrefix
        {
            Byte,
            Int,
            Long,
        }

        private readonly record struct IntegerSuffix(SignedPrefix Signed, IntType Type);

        private readonly record struct IntegerLiteral(IntSign Sign, IntBase Base, string Digits, IntegerSuffix Suffix);

        private readonly record struct SignedString(IntSign Sign, string Digits);
    }
}
