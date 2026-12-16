using System.Buffers.Binary;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// Big-endian primitive and Java modified UTF-8 helpers for binary NBT.
/// </summary>
/// <remarks>
/// Java uses <c>DataInput</c>, <c>DataOutput</c>, <c>writeUTF</c>, and
/// <c>readUTF</c>. The port maps those operations to <see cref="Stream"/>.
/// </remarks>
internal static class NbtBinary
{
    internal static sbyte ReadByte(Stream input)
    {
        int value = input.ReadByte();
        if (value < 0)
        {
            throw new EndOfStreamException();
        }

        return unchecked((sbyte)value);
    }

    internal static short ReadInt16(Stream input)
    {
        Span<byte> buffer = stackalloc byte[2];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadInt16BigEndian(buffer);
    }

    internal static int ReadInt32(Stream input)
    {
        Span<byte> buffer = stackalloc byte[4];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadInt32BigEndian(buffer);
    }

    internal static long ReadInt64(Stream input)
    {
        Span<byte> buffer = stackalloc byte[8];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadInt64BigEndian(buffer);
    }

    internal static float ReadSingle(Stream input)
    {
        Span<byte> buffer = stackalloc byte[4];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadSingleBigEndian(buffer);
    }

    internal static double ReadDouble(Stream input)
    {
        Span<byte> buffer = stackalloc byte[8];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadDoubleBigEndian(buffer);
    }

    internal static void WriteByte(Stream output, sbyte value) =>
        output.WriteByte(unchecked((byte)value));

    internal static void WriteInt16(Stream output, short value)
    {
        Span<byte> buffer = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(buffer, value);
        output.Write(buffer);
    }

    internal static void WriteInt32(Stream output, int value)
    {
        Span<byte> buffer = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(buffer, value);
        output.Write(buffer);
    }

    internal static void WriteInt64(Stream output, long value)
    {
        Span<byte> buffer = stackalloc byte[8];
        BinaryPrimitives.WriteInt64BigEndian(buffer, value);
        output.Write(buffer);
    }

    internal static void WriteSingle(Stream output, float value)
    {
        Span<byte> buffer = stackalloc byte[4];
        BinaryPrimitives.WriteSingleBigEndian(buffer, value);
        output.Write(buffer);
    }

    internal static void WriteDouble(Stream output, double value)
    {
        Span<byte> buffer = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(buffer, value);
        output.Write(buffer);
    }

    internal static void SkipString(Stream input)
    {
        int length = ReadUnsignedInt16(input);
        SkipBytes(input, length);
    }

    internal static void SkipBytes(Stream input, int count)
    {
        Span<byte> buffer = stackalloc byte[256];
        int remaining = count;
        while (remaining > 0)
        {
            int chunk = Math.Min(remaining, buffer.Length);
            int read = input.Read(buffer[..chunk]);
            if (read <= 0)
            {
                // Java DataInput.skipBytes may skip fewer bytes at end of stream.
                break;
            }

            remaining -= read;
        }
    }

    internal static void WriteUtf(Stream output, string value)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(value);

        int byteLength = GetModifiedUtf8Length(value);
        if (byteLength > ushort.MaxValue || byteLength < value.Length)
        {
            if (output is NbtStringFallbackStream)
            {
                WriteUtf(output, string.Empty);
                return;
            }

            throw new IOException(TooLongMessage(value, byteLength));
        }

        Span<byte> lengthBytes = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16BigEndian(lengthBytes, (ushort)byteLength);
        output.Write(lengthBytes);

        if (byteLength == 0)
        {
            return;
        }

        byte[] bytes = new byte[byteLength];
        int index = 0;
        foreach (char c in value)
        {
            if (c >= 0x0001 && c <= 0x007F)
            {
                bytes[index++] = (byte)c;
            }
            else if (c > 0x07FF)
            {
                bytes[index++] = (byte)(0xE0 | ((c >> 12) & 0x0F));
                bytes[index++] = (byte)(0x80 | ((c >> 6) & 0x3F));
                bytes[index++] = (byte)(0x80 | (c & 0x3F));
            }
            else
            {
                bytes[index++] = (byte)(0xC0 | ((c >> 6) & 0x1F));
                bytes[index++] = (byte)(0x80 | (c & 0x3F));
            }
        }

        output.Write(bytes, 0, bytes.Length);
    }

    internal static string ReadUtf(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);

        int utfLength = ReadUnsignedInt16(input);
        byte[] bytes = new byte[utfLength];
        input.ReadExactly(bytes);

        char[] chars = new char[utfLength];
        int count = 0;
        int charCount = 0;

        while (count < utfLength)
        {
            int c = bytes[count] & 0xFF;
            if (c > 0x7F)
            {
                break;
            }

            count++;
            chars[charCount++] = (char)c;
        }

        while (count < utfLength)
        {
            int c = bytes[count] & 0xFF;
            switch (c >> 4)
            {
                case 0:
                case 1:
                case 2:
                case 3:
                case 4:
                case 5:
                case 6:
                case 7:
                    count++;
                    chars[charCount++] = (char)c;
                    break;

                case 12:
                case 13:
                    count += 2;
                    if (count > utfLength)
                    {
                        throw new IOException("malformed input: partial character at end");
                    }

                    int char2 = bytes[count - 1];
                    if ((char2 & 0xC0) != 0x80)
                    {
                        throw new IOException(FormattableString.Invariant(
                            $"malformed input around byte {count}"));
                    }

                    chars[charCount++] = (char)(((c & 0x1F) << 6) | (char2 & 0x3F));
                    break;

                case 14:
                    count += 3;
                    if (count > utfLength)
                    {
                        throw new IOException("malformed input: partial character at end");
                    }

                    int char2Triple = bytes[count - 2];
                    int char3 = bytes[count - 1];
                    if ((char2Triple & 0xC0) != 0x80 || (char3 & 0xC0) != 0x80)
                    {
                        throw new IOException(FormattableString.Invariant(
                            $"malformed input around byte {count - 1}"));
                    }

                    chars[charCount++] = (char)(((c & 0x0F) << 12)
                        | ((char2Triple & 0x3F) << 6)
                        | (char3 & 0x3F));
                    break;

                default:
                    throw new IOException(FormattableString.Invariant(
                        $"malformed input around byte {count}"));
            }
        }

        return new string(chars, 0, charCount);
    }

    private static int ReadUnsignedInt16(Stream input)
    {
        Span<byte> buffer = stackalloc byte[2];
        input.ReadExactly(buffer);
        return BinaryPrimitives.ReadUInt16BigEndian(buffer);
    }

    private static string TooLongMessage(string value, int utfLength)
    {
        int length = value.Length;
        string head = value[..8];
        string tail = value[^8..];
        long actualLength = (long)length + (uint)(utfLength - length);
        return FormattableString.Invariant(
            $"encoded string ({head}...{tail}) too long: {actualLength} bytes");
    }

    private static int GetModifiedUtf8Length(string value)
    {
        int length = 0;
        foreach (char c in value)
        {
            if (c >= 0x0001 && c <= 0x007F)
            {
                length += 1;
            }
            else if (c > 0x07FF)
            {
                length += 3;
            }
            else
            {
                length += 2;
            }
        }

        return length;
    }
}
