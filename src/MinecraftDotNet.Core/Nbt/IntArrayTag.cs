namespace MinecraftDotNet.Nbt;

/// <summary>The int array tag, id 11. Mutable, as in Java.</summary>
/// <remarks>
/// Port of the Java 26.3 <c>net.minecraft.nbt.IntArrayTag</c>. The constructor takes
/// ownership of the array reference, and <see cref="GetAsIntArray"/> returns it
/// directly, exactly as Java does.
/// </remarks>
public sealed class IntArrayTag : CollectionTag, IEquatable<IntArrayTag>
{
    public static readonly TagType Type = new(Tag.TagIntArray, "INT[]", "TAG_Int_Array", Load, Parse, Skip);

    private int[] _data;

    public IntArrayTag(int[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        _data = data;
    }

    public sbyte GetId() => Tag.TagIntArray;

    public new TagType GetType() => Type;

    public Tag Copy() => new IntArrayTag((int[])_data.Clone());

    public int SizeInBytes() => 24 + 4 * _data.Length;

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        NbtBinary.WriteInt32(output, _data.Length);
        foreach (int value in _data)
        {
            NbtBinary.WriteInt32(output, value);
        }
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitIntArray(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        return visitor.Visit(_data);
    }

    /// <summary>The backing array. Java returns the live reference, not a copy.</summary>
    public int[] GetAsIntArray() => _data;

    int[]? Tag.AsIntArray() => _data;

    public int Size() => _data.Length;

    public IntTag Get(int index) => IntTag.ValueOf(_data[index]);

    Tag CollectionTag.Get(int index) => Get(index);

    public bool SetTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data[index] = numeric.IntValue();
            return true;
        }

        return false;
    }

    public bool AddTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        if (tag is NumericTag numeric)
        {
            _data = Insert(_data, index, numeric.IntValue());
            return true;
        }

        return false;
    }

    public IntTag Remove(int index)
    {
        int prev = _data[index];
        _data = RemoveAt(_data, index);
        return IntTag.ValueOf(prev);
    }

    Tag CollectionTag.Remove(int index) => Remove(index);

    public void Clear() => _data = [];

    public bool Equals(IntArrayTag? other) =>
        other is not null && _data.AsSpan().SequenceEqual(other._data);

    public override bool Equals(object? obj) => Equals(obj as IntArrayTag);

    public override int GetHashCode()
    {
        // Java Arrays.hashCode(int[]): result = 1; result = 31*result + element.
        unchecked
        {
            int hash = 1;
            foreach (int v in _data)
            {
                hash = 31 * hash + v;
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
        accounter.AccountBytes(4L, length);
        int[] data = new int[length];
        for (int i = 0; i < length; i++)
        {
            data[i] = NbtBinary.ReadInt32(input);
        }

        return output.Visit(data);
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
        int length = NbtBinary.ReadInt32(input);
        NbtBinary.SkipBytes(input, unchecked(length * 4));
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(24L);
        int length = NbtBinary.ReadInt32(input);
        accounter.AccountBytes(4L, length);
        int[] data = new int[length];
        for (int i = 0; i < length; i++)
        {
            data[i] = NbtBinary.ReadInt32(input);
        }

        return new IntArrayTag(data);
    }

    private static int[] Insert(int[] data, int index, int value)
    {
        var result = new int[data.Length + 1];
        Array.Copy(data, 0, result, 0, index);
        result[index] = value;
        Array.Copy(data, index, result, index + 1, data.Length - index);
        return result;
    }

    private static int[] RemoveAt(int[] data, int index)
    {
        var result = new int[data.Length - 1];
        Array.Copy(data, 0, result, 0, index);
        Array.Copy(data, index + 1, result, index, data.Length - index - 1);
        return result;
    }
}
