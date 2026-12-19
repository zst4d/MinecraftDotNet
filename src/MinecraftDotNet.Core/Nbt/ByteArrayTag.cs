namespace MinecraftDotNet.Nbt;

/// <summary>The byte array tag, id 7. Mutable, as in Java.</summary>
/// <remarks>
/// Port of the Java 26.3 <c>net.minecraft.nbt.ByteArrayTag</c>. The constructor takes
/// ownership of the array reference, and <see cref="GetAsByteArray"/> returns it
/// directly, exactly as Java does.
/// </remarks>
public sealed class ByteArrayTag : CollectionTag, IEquatable<ByteArrayTag>
{
    public static readonly TagType Type = new(Tag.TagByteArray, "BYTE[]", "TAG_Byte_Array", Load, Parse, Skip);

    private byte[] _data;

    public ByteArrayTag(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
    }

    public sbyte GetId() => Tag.TagByteArray;

    public new TagType GetType() => Type;

    public Tag Copy() => new ByteArrayTag((byte[])_data.Clone());

    public int SizeInBytes() => 24 + _data.Length;

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt32(output, _data.Length);
        output.Write(_data, 0, _data.Length);
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitByteArray(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(_data);
    }

    /// <summary>The backing array. Java returns the live reference, not a copy.</summary>
    public byte[] GetAsByteArray() => _data;

    byte[]? Tag.AsByteArray() => _data;

    public int Size() => _data.Length;

    public ByteTag Get(int index) => ByteTag.ValueOf(unchecked((sbyte)_data[index]));

    Tag CollectionTag.Get(int index) => Get(index);

    public bool SetTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data[index] = unchecked((byte)numeric.ByteValue());
            return true;
        }

        return false;
    }

    public bool AddTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data = Insert(_data, index, unchecked((byte)numeric.ByteValue()));
            return true;
        }

        return false;
    }

    public ByteTag Remove(int index)
    {
        byte prev = _data[index];
        _data = RemoveAt(_data, index);
        return ByteTag.ValueOf(unchecked((sbyte)prev));
    }

    Tag CollectionTag.Remove(int index) => Remove(index);

    public void Clear() => _data = [];

    public bool Equals(ByteArrayTag? other) =>
        other is not null && _data.AsSpan().SequenceEqual(other._data);

    public override bool Equals(object? obj) => Equals(obj as ByteArrayTag);

    public override int GetHashCode()
    {
        // Java Arrays.hashCode(byte[]): result = 1; result = 31*result + element.
        unchecked
        {
            int hash = 1;
            foreach (byte b in _data)
            {
                // Java byte elements are signed: Arrays.hashCode uses the signed value.
                hash = 31 * hash + unchecked((sbyte)b);
            }

            return hash;
        }
    }

    public override string ToString() => SnbtPrinter.Print(this);

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(24L);
        int length = NbtBinary.ReadInt32(input);
        accounter.AccountBytes(1L, length);
        byte[] data = new byte[length];
        input.ReadExactly(data);
        return output.Visit(data);
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
        int length = NbtBinary.ReadInt32(input);
        NbtBinary.SkipBytes(input, length);
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(24L);
        int length = NbtBinary.ReadInt32(input);
        accounter.AccountBytes(1L, length);
        byte[] data = new byte[length];
        input.ReadExactly(data);
        return new ByteArrayTag(data);
    }

    private static byte[] Insert(byte[] data, int index, byte value)
    {
        var result = new byte[data.Length + 1];
        Array.Copy(data, 0, result, 0, index);
        result[index] = value;
        Array.Copy(data, index, result, index + 1, data.Length - index);
        return result;
    }

    private static byte[] RemoveAt(byte[] data, int index)
    {
        var result = new byte[data.Length - 1];
        Array.Copy(data, 0, result, 0, index);
        Array.Copy(data, index + 1, result, index, data.Length - index - 1);
        return result;
    }
}
