using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// A named map of tags, id 10. Mutable, as in Java.
/// Port of the Java 26.3 <c>net.minecraft.nbt.CompoundTag</c>.
/// </summary>
/// <remarks>
/// <para>
/// Java accessors that return <c>Optional</c> return <c>null</c> here when the key is
/// missing or the value has the wrong kind. Typed getters convert through the same
/// numeric rules as Java.
/// </para>
/// <para>
/// Codec methods (<c>Store</c> / <c>Read</c>) and <see cref="Codec"/> are ported.
/// </para>
/// </remarks>
public sealed class CompoundTag : Tag, IEquatable<CompoundTag>
{
    public static readonly TagType Type = new(Tag.TagCompound, "COMPOUND", "TAG_Compound", Load, Parse, Skip);

    public static readonly Codec<CompoundTag> Codec = global::MinecraftDotNet.Serialization.Codec.Passthrough.ComapFlatMap(
        dynamic =>
        {
            Tag tag = dynamic.Convert(NbtOps.Instance).Value;
            if (tag is CompoundTag compound)
            {
                return ReferenceEquals(compound, dynamic.Value)
                    ? DataResult<CompoundTag>.Success(compound.Copy())
                    : DataResult<CompoundTag>.Success(compound);
            }

            return DataResult<CompoundTag>.Error(() => $"Not a compound tag: {tag}");
        },
        compound => new Dynamic<Tag>(NbtOps.Instance, compound.Copy()));

    private const int SelfSizeInBytes = 48;
    private const int MapEntrySizeInBytes = 36;

    private readonly Dictionary<string, Tag> _tags = new(StringComparer.Ordinal);

    public CompoundTag()
    {
    }

    internal CompoundTag(Dictionary<string, Tag> tags) => _tags = tags;

    public sbyte GetId() => Tag.TagCompound;

    public new TagType GetType() => Type;

    public CompoundTag Copy()
    {
        var newTags = new Dictionary<string, Tag>(_tags.Count, StringComparer.Ordinal);
        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            newTags[entry.Key] = entry.Value.Copy();
        }

        return new CompoundTag(newTags);
    }

    Tag Tag.Copy() => Copy();

    public int SizeInBytes()
    {
        int size = SelfSizeInBytes;
        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            // Java: 28 + 2*keyLength (the name) plus 36 for the entry itself.
            size += Tag.StringSize + 2 * entry.Key.Length + MapEntrySizeInBytes;
            size += entry.Value.SizeInBytes();
        }

        return size;
    }

    public void Write(Stream output)
    {
        ArgumentNullException.ThrowIfNull(output);
        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            sbyte id = entry.Value.GetId();
            NbtBinary.WriteByte(output, id);
            if (id != Tag.TagEnd)
            {
                NbtBinary.WriteUtf(output, entry.Key);
                entry.Value.Write(output);
            }
        }

        NbtBinary.WriteByte(output, Tag.TagEnd);
    }

    public void Accept(TagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        visitor.VisitCompound(this);
    }

    public StreamTagVisitor.ValueResult Accept(StreamTagVisitor visitor)
    {
        ArgumentNullException.ThrowIfNull(visitor);
        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            Tag value = entry.Value;
            TagType type = value.GetType();
            switch (visitor.VisitEntry(type))
            {
                case StreamTagVisitor.EntryResult.Halt:
                    return StreamTagVisitor.ValueResult.Halt;
                case StreamTagVisitor.EntryResult.Break:
                    return visitor.VisitContainerEnd();
                case StreamTagVisitor.EntryResult.Skip:
                    break;
                default:
                    switch (visitor.VisitEntry(type, entry.Key))
                    {
                        case StreamTagVisitor.EntryResult.Halt:
                            return StreamTagVisitor.ValueResult.Halt;
                        case StreamTagVisitor.EntryResult.Break:
                            return visitor.VisitContainerEnd();
                        case StreamTagVisitor.EntryResult.Skip:
                            break;
                        default:
                            switch (value.Accept(visitor))
                            {
                                case StreamTagVisitor.ValueResult.Halt:
                                    return StreamTagVisitor.ValueResult.Halt;
                                case StreamTagVisitor.ValueResult.Break:
                                    return visitor.VisitContainerEnd();
                                default:
                                    break;
                            }

                            break;
                    }

                    break;
            }
        }

        return visitor.VisitContainerEnd();
    }

    CompoundTag? Tag.AsCompound() => this;

    public int Size() => _tags.Count;

    public bool IsEmpty() => _tags.Count == 0;

    public HashSet<string> KeySet() => new(_tags.Keys, StringComparer.Ordinal);

    public IEnumerable<KeyValuePair<string, Tag>> EntrySet() => _tags;

    public IEnumerable<Tag> Values() => _tags.Values;

    public void ForEach(Action<string, Tag> consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            consumer(entry.Key, entry.Value);
        }
    }

    public Tag? Put(string name, Tag tag)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(tag);
        _tags.TryGetValue(name, out Tag? old);
        _tags[name] = tag;
        return old;
    }

    public Tag? PutByte(string name, sbyte value) => Put(name, ByteTag.ValueOf(value));

    public Tag? PutShort(string name, short value) => Put(name, ShortTag.ValueOf(value));

    public Tag? PutInt(string name, int value) => Put(name, IntTag.ValueOf(value));

    public Tag? PutLong(string name, long value) => Put(name, LongTag.ValueOf(value));

    public Tag? PutFloat(string name, float value) => Put(name, FloatTag.ValueOf(value));

    public Tag? PutDouble(string name, double value) => Put(name, DoubleTag.ValueOf(value));

    public Tag? PutString(string name, string value) => Put(name, StringTag.ValueOf(value));

    public Tag? PutByteArray(string name, byte[] value) => Put(name, new ByteArrayTag(value));

    public Tag? PutIntArray(string name, int[] value) => Put(name, new IntArrayTag(value));

    public Tag? PutLongArray(string name, long[] value) => Put(name, new LongArrayTag(value));

    public Tag? PutBoolean(string name, bool value) => Put(name, ByteTag.ValueOf(value));

    public Tag? Get(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _tags.TryGetValue(name, out Tag? tag) ? tag : null;
    }

    public bool Contains(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _tags.ContainsKey(name);
    }

    private Tag? GetOptional(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _tags.TryGetValue(name, out Tag? tag) ? tag : null;
    }

    public sbyte? GetByte(string name) => GetOptional(name)?.AsByte();

    public sbyte GetByteOr(string name, sbyte defaultValue) =>
        Get(name) is NumericTag tag ? tag.ByteValue() : defaultValue;

    public short? GetShort(string name) => GetOptional(name)?.AsShort();

    public short GetShortOr(string name, short defaultValue) =>
        Get(name) is NumericTag tag ? tag.ShortValue() : defaultValue;

    public int? GetInt(string name) => GetOptional(name)?.AsInt();

    public int GetIntOr(string name, int defaultValue) =>
        Get(name) is NumericTag tag ? tag.IntValue() : defaultValue;

    public long? GetLong(string name) => GetOptional(name)?.AsLong();

    public long GetLongOr(string name, long defaultValue) =>
        Get(name) is NumericTag tag ? tag.LongValue() : defaultValue;

    public float? GetFloat(string name) => GetOptional(name)?.AsFloat();

    public float GetFloatOr(string name, float defaultValue) =>
        Get(name) is NumericTag tag ? tag.FloatValue() : defaultValue;

    public double? GetDouble(string name) => GetOptional(name)?.AsDouble();

    public double GetDoubleOr(string name, double defaultValue) =>
        Get(name) is NumericTag tag ? tag.DoubleValue() : defaultValue;

    public string? GetString(string name) => GetOptional(name)?.AsString();

    public string GetStringOr(string name, string defaultValue)
    {
        ArgumentNullException.ThrowIfNull(defaultValue);
        return Get(name) is StringTag tag ? tag.Value : defaultValue;
    }

    public byte[]? GetByteArray(string name) =>
        Get(name) is ByteArrayTag tag ? tag.GetAsByteArray() : null;

    public int[]? GetIntArray(string name) =>
        Get(name) is IntArrayTag tag ? tag.GetAsIntArray() : null;

    public long[]? GetLongArray(string name) =>
        Get(name) is LongArrayTag tag ? tag.GetAsLongArray() : null;

    public CompoundTag? GetCompound(string name) =>
        Get(name) is CompoundTag tag ? tag : null;

    public CompoundTag GetCompoundOrEmpty(string name) =>
        GetCompound(name) ?? new CompoundTag();

    public ListTag? GetList(string name) =>
        Get(name) is ListTag tag ? tag : null;

    public ListTag GetListOrEmpty(string name) =>
        GetList(name) ?? new ListTag();

    public bool? GetBoolean(string name) => GetOptional(name)?.AsBoolean();

    public bool GetBooleanOr(string name, bool defaultValue) =>
        GetByteOr(name, (sbyte)(defaultValue ? 1 : 0)) != 0;

    public Tag? Remove(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _tags.Remove(name, out Tag? tag) ? tag : null;
    }

    internal CompoundTag ShallowCopy() =>
        new(new Dictionary<string, Tag>(_tags, StringComparer.Ordinal));

    public void Store<T>(string name, Codec<T> codec, T value) =>
        Store(name, codec, NbtOps.Instance, value);

    public void StoreNullable<T>(string name, Codec<T> codec, T? value)
    {
        if (value is not null)
        {
            Store(name, codec, value);
        }
    }

    public void Store<T>(string name, Codec<T> codec, DynamicOps<Tag> ops, T value) =>
        Put(name, codec.EncodeStart(ops, value).GetOrThrow());

    public void StoreNullable<T>(string name, Codec<T> codec, DynamicOps<Tag> ops, T? value)
    {
        if (value is not null)
        {
            Store(name, codec, ops, value);
        }
    }

    public void Store<T>(MapCodec<T> codec, T value) =>
        Store(codec, NbtOps.Instance, value);

    public void Store<T>(MapCodec<T> codec, DynamicOps<Tag> ops, T value) =>
        Merge((CompoundTag)codec.EncodeStart(ops, value).GetOrThrow());

    public T? Read<T>(string name, Codec<T> codec) =>
        Read(name, codec, NbtOps.Instance);

    public T? Read<T>(string name, Codec<T> codec, DynamicOps<Tag> ops)
    {
        Tag? tag = Get(name);
        if (tag is null)
        {
            return default;
        }

        return codec.Parse(ops, tag).ResultOrPartial();
    }

    public T? Read<T>(MapCodec<T> codec) =>
        Read(codec, NbtOps.Instance);

    public T? Read<T>(MapCodec<T> codec, DynamicOps<Tag> ops) =>
        codec.Decode(ops, ops.GetMap(this).GetOrThrow()).ResultOrPartial();

    /// <summary>
    /// Merges another compound into this one. Nested compounds merge recursively;
    /// every other value is copied.
    /// </summary>
    public CompoundTag Merge(CompoundTag other)
    {
        ArgumentNullException.ThrowIfNull(other);
        foreach (KeyValuePair<string, Tag> entry in other._tags)
        {
            if (entry.Value is CompoundTag otherCompound
                && _tags.TryGetValue(entry.Key, out Tag? existing)
                && existing is CompoundTag selfCompound)
            {
                selfCompound.Merge(otherCompound);
            }
            else
            {
                Put(entry.Key, entry.Value.Copy());
            }
        }

        return this;
    }

    public bool Equals(CompoundTag? other)
    {
        if (other is null || _tags.Count != other._tags.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, Tag> entry in _tags)
        {
            if (!other._tags.TryGetValue(entry.Key, out Tag? otherTag) || !entry.Value.Equals(otherTag))
            {
                return false;
            }
        }

        return true;
    }

    public override bool Equals(object? obj) => Equals(obj as CompoundTag);

    public override int GetHashCode()
    {
        // Java HashMap.hashCode: sum over entries of keyHash ^ valueHash.
        unchecked
        {
            int hash = 0;
            foreach (KeyValuePair<string, Tag> entry in _tags)
            {
                hash += StringTag.JavaStringHash(entry.Key) ^ entry.Value.GetHashCode();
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
        accounter.PushDepth();
        try
        {
            return ParseCompound(input, output, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private static StreamTagVisitor.ValueResult ParseCompound(
        Stream input,
        StreamTagVisitor output,
        NbtAccounter accounter)
    {
        accounter.AccountBytes(48L);
        sbyte tagTypeId;
        while ((tagTypeId = NbtBinary.ReadByte(input)) != Tag.TagEnd)
        {
            TagType tagType = TagTypes.GetType(tagTypeId);
            switch (output.VisitEntry(tagType))
            {
                case StreamTagVisitor.EntryResult.Halt:
                    return StreamTagVisitor.ValueResult.Halt;
                case StreamTagVisitor.EntryResult.Break:
                    NbtBinary.SkipString(input);
                    tagType.Skip(input, accounter);
                    SkipRemainingEntries(input, accounter);
                    return output.VisitContainerEnd();
                case StreamTagVisitor.EntryResult.Skip:
                    NbtBinary.SkipString(input);
                    tagType.Skip(input, accounter);
                    continue;
                default:
                    string key = ReadString(input, accounter);
                    switch (output.VisitEntry(tagType, key))
                    {
                        case StreamTagVisitor.EntryResult.Halt:
                            return StreamTagVisitor.ValueResult.Halt;
                        case StreamTagVisitor.EntryResult.Break:
                            tagType.Skip(input, accounter);
                            SkipRemainingEntries(input, accounter);
                            return output.VisitContainerEnd();
                        case StreamTagVisitor.EntryResult.Skip:
                            tagType.Skip(input, accounter);
                            continue;
                        default:
                            accounter.AccountBytes(36L);
                            switch (tagType.Parse(input, output, accounter))
                            {
                                case StreamTagVisitor.ValueResult.Halt:
                                    return StreamTagVisitor.ValueResult.Halt;
                                case StreamTagVisitor.ValueResult.Break:
                                default:
                                    break;
                            }

                            break;
                    }

                    break;
            }
        }

        return output.VisitContainerEnd();
    }

    private static void SkipRemainingEntries(Stream input, NbtAccounter accounter)
    {
        sbyte tagTypeId;
        while ((tagTypeId = NbtBinary.ReadByte(input)) != Tag.TagEnd)
        {
            NbtBinary.SkipString(input);
            TagTypes.GetType(tagTypeId).Skip(input, accounter);
        }
    }

    private static void Skip(Stream input, NbtAccounter accounter)
    {
        accounter.PushDepth();
        try
        {
            SkipRemainingEntries(input, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private static Tag Load(Stream input, NbtAccounter accounter)
    {
        accounter.PushDepth();
        try
        {
            return LoadCompound(input, accounter);
        }
        finally
        {
            accounter.PopDepth();
        }
    }

    private static CompoundTag LoadCompound(Stream input, NbtAccounter accounter)
    {
        accounter.AccountBytes(48L);
        var values = new Dictionary<string, Tag>(StringComparer.Ordinal);
        sbyte tagType;
        while ((tagType = NbtBinary.ReadByte(input)) != Tag.TagEnd)
        {
            string key = ReadString(input, accounter);
            Tag tag = TagTypes.GetType(tagType).Load(input, accounter);
            if (!values.ContainsKey(key))
            {
                accounter.AccountBytes(36L);
            }

            values[key] = tag;
        }

        return new CompoundTag(values);
    }

    private static string ReadString(Stream input, NbtAccounter accounter)
    {
        string key = NbtBinary.ReadUtf(input);
        accounter.AccountBytes(28L);
        accounter.AccountBytes(2L, key.Length);
        return key;
    }
}
