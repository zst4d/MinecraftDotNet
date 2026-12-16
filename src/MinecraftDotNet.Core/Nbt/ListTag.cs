namespace MinecraftDotNet.Nbt;

/// <summary>A list of tags, id 9. Mutable, as in Java.</summary>
/// <remarks>
/// Port of the Java 26.3 <c>net.minecraft.nbt.ListTag</c>, including the 26.3
/// mixed-type rule: when the elements are not all the same kind, each plain element
/// is wrapped as <c>{ "": value }</c> for binary output and for streaming. The
/// wrapper is removed when a list is read back (<see cref="AddAndUnwrap"/>). This
/// in-memory list never holds the wrappers.
/// </remarks>
public sealed class ListTag : CollectionTag, IEquatable<ListTag>
{
    public static readonly TagType Type = new(Tag.TagList, "LIST", "TAG_List", Load, Parse, Skip);

    private const string WrapperMarker = "";
    private const int SelfSizeInBytes = 36;

    private readonly List<Tag> _list;

    public ListTag() => _list = [];

    internal ListTag(List<Tag> list)
    {
        ArgumentNullException.ThrowIfNull(list);
        _list = list;
    }

    public sbyte GetId() => Tag.TagList;

    public new TagType GetType() => Type;

    public ListTag Copy()
    {
        var copy = new List<Tag>(_list.Count);
        foreach (Tag tag in _list)
        {
            copy.Add(tag.Copy());
        }

        return new ListTag(copy);
    }

    Tag Tag.Copy() => Copy();

    public int SizeInBytes()
    {
        int size = SelfSizeInBytes + 4 * _list.Count;
        foreach (Tag child in _list)
        {
            size += child.SizeInBytes();
        }

        return size;
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        sbyte elementType = IdentifyRawElementType();
        NbtBinary.WriteByte(output, elementType);
        NbtBinary.WriteInt32(output, _list.Count);
        foreach (Tag element in _list)
        {
            WrapIfNeeded(elementType, element).Write(output);
        }
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitList(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        sbyte elementType = IdentifyRawElementType();
        switch (visitor.VisitList(TagTypes.GetType(elementType), _list.Count))
        {
            case StreamTagVisitor.ValueResult.Halt:
                return StreamTagVisitor.ValueResult.Halt;
            case StreamTagVisitor.ValueResult.Break:
                return visitor.VisitContainerEnd();
            default:
                int i = 0;
                while (i < _list.Count)
                {
                    Tag tag = WrapIfNeeded(elementType, _list[i]);
                    switch (visitor.VisitElement(tag.GetType(), i))
                    {
                        case StreamTagVisitor.EntryResult.Halt:
                            return StreamTagVisitor.ValueResult.Halt;
                        case StreamTagVisitor.EntryResult.Break:
                            return visitor.VisitContainerEnd();
                        default:
                            switch (tag.Accept(visitor))
                            {
                                case StreamTagVisitor.ValueResult.Halt:
                                    return StreamTagVisitor.ValueResult.Halt;
                                case StreamTagVisitor.ValueResult.Break:
                                    return visitor.VisitContainerEnd();
                                default:
                                    break;
                            }

                            i++;
                            break;
                        case StreamTagVisitor.EntryResult.Skip:
                            i++;
                            break;
                    }
                }

                return visitor.VisitContainerEnd();
        }
    }

    ListTag? Tag.AsList() => this;

    public void Clear() => _list.Clear();

    public bool IsEmpty() => _list.Count == 0;

    public int Size() => _list.Count;

    public Tag Get(int index) => _list[index];

    public Tag Set(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        Tag old = _list[index];
        _list[index] = tag;
        return old;
    }

    public bool SetTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _list[index] = tag;
        return true;
    }

    public void Add(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _list.Insert(index, tag);
    }

    public bool AddTag(int index, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _list.Insert(index, tag);
        return true;
    }

    public void Add(Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        _list.Add(tag);
    }

    public Tag Remove(int index)
    {
        Tag tag = _list[index];
        _list.RemoveAt(index);
        return tag;
    }

    /// <summary>
    /// Adds a tag read from binary input. A single-entry compound with the empty key
    /// is unwrapped to its value, as Java does for the 26.3 mixed-type list format.
    /// </summary>
    public void AddAndUnwrap(Tag tag)
    {
        ArgumentNullException.ThrowIfNull(tag);
        Add(tag is CompoundTag compound ? TryUnwrap(compound) : tag);
    }

    private static Tag TryUnwrap(CompoundTag tag) =>
        tag.Size() == 1 && tag.Get(WrapperMarker) is { } value ? value : tag;

    private static bool IsWrapper(CompoundTag tag) =>
        tag.Size() == 1 && tag.Contains(WrapperMarker);

    private static Tag WrapIfNeeded(sbyte elementType, Tag tag)
    {
        if (elementType != Tag.TagCompound)
        {
            return tag;
        }

        return tag is CompoundTag compound && !IsWrapper(compound) ? compound : WrapElement(tag);
    }

    private static CompoundTag WrapElement(Tag tag)
    {
        var wrapper = new CompoundTag();
        wrapper.Put(WrapperMarker, tag);
        return wrapper;
    }

    /// <summary>
    /// The element type id for binary output: the shared element id, or compound (10)
    /// when the elements have mixed kinds. An empty list reports 0.
    /// </summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "CA1822:Mark members as static",
        Justification = "Java has this as an instance method; the port mirrors it.")]
    internal sbyte IdentifyRawElementType()
    {
        sbyte homogeneousType = 0;
        foreach (Tag element in _list)
        {
            sbyte elementType = element.GetId();
            if (homogeneousType == 0)
            {
                homogeneousType = elementType;
            }
            else if (homogeneousType != elementType)
            {
                return Tag.TagCompound;
            }
        }

        return homogeneousType;
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.PushDepth();
        try
        {
            return LoadList(input, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private static ListTag LoadList(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(36L);
        sbyte typeId = NbtBinary.ReadByte(input);
        int count = ReadListCount(input);
        if (typeId == Tag.TagEnd && count > 0)
        {
            throw new NbtFormatException("Missing type on ListTag");
        }

        accounter.AccountBytes(4L, count);
        TagType type = TagTypes.GetType(typeId);
        var list = new ListTag(new List<Tag>(count));
        for (int i = 0; i < count; i++)
        {
            list.AddAndUnwrap(type.Load(input, accounter));
        }

        return list;
    }

    private static StreamTagVisitor.ValueResult Parse(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.PushDepth();
        try
        {
            return ParseList(input, output, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private static StreamTagVisitor.ValueResult ParseList(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(36L);
        TagType elementType = TagTypes.GetType(NbtBinary.ReadByte(input));
        int count = ReadListCount(input);
        switch (output.VisitList(elementType, count))
        {
            case StreamTagVisitor.ValueResult.Halt:
                return StreamTagVisitor.ValueResult.Halt;
            case StreamTagVisitor.ValueResult.Break:
                elementType.Skip(input, count, accounter);
                return output.VisitContainerEnd();
            default:
                accounter.AccountBytes(4L, count);
                int i = 0;
                while (true)
                {
                    bool finish = i >= count;
                    if (!finish)
                    {
                        switch (output.VisitElement(elementType, i))
                        {
                            case StreamTagVisitor.EntryResult.Halt:
                                return StreamTagVisitor.ValueResult.Halt;
                            case StreamTagVisitor.EntryResult.Break:
                                elementType.Skip(input, accounter);
                                finish = true;
                                break;
                            case StreamTagVisitor.EntryResult.Skip:
                                elementType.Skip(input, accounter);
                                break;
                            default:
                                switch (elementType.Parse(input, output, accounter))
                                {
                                    case StreamTagVisitor.ValueResult.Halt:
                                        return StreamTagVisitor.ValueResult.Halt;
                                    case StreamTagVisitor.ValueResult.Break:
                                        finish = true;
                                        break;
                                    default:
                                        break;
                                }

                                break;
                        }
                    }

                    if (finish)
                    {
                        int amountToSkip = count - 1 - i;
                        if (amountToSkip > 0)
                        {
                            elementType.Skip(input, amountToSkip, accounter);
                        }

                        return output.VisitContainerEnd();
                    }

                    i++;
                }
        }
    }

    private static int ReadListCount(Stream input)
    {
        int count = NbtBinary.ReadInt32(input);
        if (count < 0)
        {
            throw new NbtFormatException(FormattableString.Invariant(
                $"ListTag length cannot be negative: {count}"));
        }

        return count;
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
        accounter.PushDepth();
        try
        {
            TagType type = TagTypes.GetType(NbtBinary.ReadByte(input));
            int count = NbtBinary.ReadInt32(input);
            type.Skip(input, count, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private Tag? GetNullable(int index) =>
        index >= 0 && index < _list.Count ? _list[index] : null;

    public CompoundTag? GetCompound(int index) =>
        GetNullable(index) is CompoundTag tag ? tag : null;

    public CompoundTag GetCompoundOrEmpty(int index) =>
        GetCompound(index) ?? new CompoundTag();

    public ListTag? GetList(int index) =>
        GetNullable(index) is ListTag tag ? tag : null;

    public ListTag GetListOrEmpty(int index) =>
        GetList(index) ?? new ListTag();

    public short? GetShort(int index) => GetNullable(index)?.AsShort();

    public short GetShortOr(int index, short defaultValue) =>
        GetNullable(index) is NumericTag tag ? tag.ShortValue() : defaultValue;

    public int? GetInt(int index) => GetNullable(index)?.AsInt();

    public int GetIntOr(int index, int defaultValue) =>
        GetNullable(index) is NumericTag tag ? tag.IntValue() : defaultValue;

    public int[]? GetIntArray(int index) =>
        GetNullable(index) is IntArrayTag tag ? tag.GetAsIntArray() : null;

    public long[]? GetLongArray(int index) =>
        GetNullable(index) is LongArrayTag tag ? tag.GetAsLongArray() : null;

    public double? GetDouble(int index) => GetNullable(index)?.AsDouble();

    public double GetDoubleOr(int index, double defaultValue) =>
        GetNullable(index) is NumericTag tag ? tag.DoubleValue() : defaultValue;

    public float? GetFloat(int index) => GetNullable(index)?.AsFloat();

    public float GetFloatOr(int index, float defaultValue) =>
        GetNullable(index) is NumericTag tag ? tag.FloatValue() : defaultValue;

    public string? GetString(int index) => GetNullable(index)?.AsString();

    public string GetStringOr(int index, string defaultValue)
    {
        ArgumentNullException.ThrowIfNull(defaultValue);
        return GetNullable(index) is StringTag tag ? tag.Value : defaultValue;
    }

    /// <summary>The compound elements only, in order. Java: <c>compoundStream()</c>.</summary>
    public IEnumerable<CompoundTag> CompoundStream()
    {
        foreach (Tag tag in _list)
        {
            if (tag is CompoundTag compound)
            {
                yield return compound;
            }
        }
    }

    public IEnumerator<Tag> GetEnumerator() => _list.GetEnumerator();

    System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

    public bool Equals(ListTag? other)
    {
        if (other is null || _list.Count != other._list.Count)
        {
            return false;
        }

        for (int i = 0; i < _list.Count; i++)
        {
            if (!_list[i].Equals(other._list[i]))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => Equals(obj as ListTag);

    public override int GetHashCode()
    {
        // Java AbstractList.hashCode: result = 1; result = 31*result + elementHash.
        unchecked
        {
            int hash = 1;
            foreach (Tag tag in _list)
            {
                hash = 31 * hash + tag.GetHashCode();
            }

            return hash;
        }
    }

    public override string ToString() => SnbtPrinter.Print(this);
}
