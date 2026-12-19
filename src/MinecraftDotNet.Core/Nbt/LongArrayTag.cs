namespace MinecraftDotNet.Nbt;

/// <summary>The long array tag, id 12. Mutable, as in Java.</summary>
/// <remarks>
/// Port of the Java 26.3 <c>net.minecraft.nbt.LongArrayTag</c>. The constructor takes
/// ownership of the array reference, and <see cref="GetAsLongArray"/> returns it
/// directly, exactly as Java does.
/// </remarks>
public sealed class LongArrayTag : CollectionTag, IEquatable<LongArrayTag>
{
    public static readonly TagType Type = new(Tag.TagLongArray, "LONG[]", "TAG_Long_Array", Load, Parse, Skip);

    private long[] _data;

    public LongArrayTag(long[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
    }

    public sbyte GetId() => Tag.TagLongArray;

    public new TagType GetType() => Type;

    public Tag Copy() => new LongArrayTag((long[])_data.Clone());

    public int SizeInBytes() => 24 + 8 * _data.Length;

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt32(output, _data.Length);
        foreach (long value in _data)
        {
            NbtBinary.WriteInt64(output, value);
        }
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitLongArray(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(_data);
    }

    /// <summary>The backing array. Java returns the live reference, not a copy.</summary>
    public long[] GetAsLongArray() => _data;

    long[]? Tag.AsLongArray() => _data;

    public int Size() => _data.Length;

    public LongTag Get(int index) => LongTag.ValueOf(_data[index]);

    Tag CollectionTag.Get(int index) => Get(index);

    public bool SetTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data[index] = numeric.LongValue();
            return true;
        }

        return false;
    }

    public bool AddTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data = Insert(_data, index, numeric.LongValue());
            return true;
        }

        return false;
    }

    public LongTag Remove(int index)
    {
        long prev = _data[index];
        _data = RemoveAt(_data, index);
        return LongTag.ValueOf(prev);
    }

    Tag CollectionTag.Remove(int index) => Remove(index);

    public void Clear() => _data = [];

    public bool Equals(LongArrayTag? other) =>
        other is not null && _data.AsSpan().SequenceEqual(other._data);

    public override bool Equals(object? obj) => Equals(obj as LongArrayTag);

    public override int GetHashCode()
    {
        // Java Arrays.hashCode(long[]): result = 1; result = 31*result + (int)(v ^ (v >>> 32)).
        unchecked
        {
            int hash = 1;
            foreach (long v in _data)
            {
                hash = 31 * hash + (int)(v ^ (v >>> 32));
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
        accounter.AccountBytes(8L, length);
        long[] data = new long[length];
        for (int i = 0; i < length; i++)
        {
            data[i] = NbtBinary.ReadInt64(input);
        }

        return output.Visit(data);
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
        int length = NbtBinary.ReadInt32(input);
        NbtBinary.SkipBytes(input, unchecked(length * 8));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(24L);
        int length = NbtBinary.ReadInt32(input);
        accounter.AccountBytes(8L, length);
        long[] data = new long[length];
        for (int i = 0; i < length; i++)
        {
            data[i] = NbtBinary.ReadInt64(input);
        }

        return new LongArrayTag(data);
    }

    private static long[] Insert(long[] data, int index, long value)
    {
        var result = new long[data.Length + 1];
        Array.Copy(data, 0, result, 0, index);
        result[index] = value;
        Array.Copy(data, index, result, index + 1, data.Length - index);
        return result;
    }

    private static long[] RemoveAt(long[] data, int index)
    {
        var result = new long[data.Length - 1];
        Array.Copy(data, 0, result, 0, index);
        Array.Copy(data, index + 1, result, index, data.Length - index - 1);
        return result;
    }
}
