using System.Linq;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Nbt;

/// <summary>
/// NBT implementation of <see cref="DynamicOps{T}"/>.
/// Port of the Java 26.3 <c>net.minecraft.nbt.NbtOps</c>.
/// </summary>
public sealed class NbtOps : DynamicOps<Tag>
{
    public static readonly NbtOps Instance = new();

    private NbtOps()
    {
    }

    public override Tag Empty() => EndTag.Instance;

    public override Tag EmptyList() => new ListTag();

    public override Tag EmptyMap() => new CompoundTag();

    public override U ConvertTo<U>(DynamicOps<U> outOps, Tag input)
    {
        return input switch
        {
            EndTag => outOps.Empty(),
            ByteTag byteTag => outOps.CreateByte(byteTag.ByteValue()),
            ShortTag shortTag => outOps.CreateShort(shortTag.ShortValue()),
            IntTag intTag => outOps.CreateInt(intTag.IntValue()),
            LongTag longTag => outOps.CreateLong(longTag.LongValue()),
            FloatTag floatTag => outOps.CreateFloat(floatTag.FloatValue()),
            DoubleTag doubleTag => outOps.CreateDouble(doubleTag.DoubleValue()),
            ByteArrayTag byteArrayTag => outOps.CreateByteList(byteArrayTag.GetAsByteArray()),
            StringTag stringTag => outOps.CreateString(stringTag.Value),
            ListTag listTag => ConvertList<U>(outOps, listTag),
            CompoundTag compoundTag => ConvertMap<U>(outOps, compoundTag),
            IntArrayTag intArrayTag => outOps.CreateIntList(intArrayTag.GetAsIntArray()),
            LongArrayTag longArrayTag => outOps.CreateLongList(longArrayTag.GetAsLongArray()),
            _ => throw new InvalidOperationException($"Unknown tag type: {input.GetType().Name}"),
        };
    }

    public override DataResult<object> GetNumberValue(Tag input) =>
        input.AsNumber() is { } number
            ? DataResult<object>.Success(number)
            : DataResult<object>.Error(() => "Not a number");

    public override Tag CreateNumeric(object value) =>
        DoubleTag.ValueOf(Tag.ToDouble(value));

    public override Tag CreateByte(sbyte value) => ByteTag.ValueOf(value);

    public override Tag CreateShort(short value) => ShortTag.ValueOf(value);

    public override Tag CreateInt(int value) => IntTag.ValueOf(value);

    public override Tag CreateLong(long value) => LongTag.ValueOf(value);

    public override Tag CreateFloat(float value) => FloatTag.ValueOf(value);

    public override Tag CreateDouble(double value) => DoubleTag.ValueOf(value);

    public override DataResult<bool> GetBooleanValue(Tag input) =>
        GetNumberValue(input).Map(value => Tag.ToDouble(value) != 0.0);

    public override Tag CreateBoolean(bool value) => ByteTag.ValueOf(value);

    public override DataResult<string> GetStringValue(Tag input) =>
        input is StringTag stringTag
            ? DataResult<string>.Success(stringTag.Value)
            : DataResult<string>.Error(() => "Not a string");

    public override Tag CreateString(string value) => StringTag.ValueOf(value);

    public override DataResult<Tag> MergeToList(Tag list, Tag value)
    {
        IListCollector? collector = CreateCollector(list);
        if (collector is null)
        {
            return DataResult<Tag>.Error(() => $"mergeToList called with not a list: {list}", list);
        }

        return DataResult<Tag>.Success(collector.Accept(value).Result());
    }

    public override DataResult<Tag> MergeToList(Tag list, IEnumerable<Tag> values)
    {
        IListCollector? collector = CreateCollector(list);
        if (collector is null)
        {
            return DataResult<Tag>.Error(() => $"mergeToList called with not a list: {list}", list);
        }

        return DataResult<Tag>.Success(collector.AcceptAll(values).Result());
    }

    public override DataResult<Tag> MergeToMap(Tag map, Tag key, Tag value)
    {
        if (map is not CompoundTag && map is not EndTag)
        {
            return DataResult<Tag>.Error(() => $"mergeToMap called with not a map: {map}", map);
        }

        if (key is StringTag stringKey)
        {
            CompoundTag output = map is CompoundTag compound ? compound.ShallowCopy() : new CompoundTag();
            output.Put(stringKey.Value, value);
            return DataResult<Tag>.Success(output);
        }

        return DataResult<Tag>.Error(() => $"key is not a string: {key}", map);
    }

    public override DataResult<Tag> MergeToMap(Tag map, MapLike<Tag> values)
    {
        if (map is not CompoundTag && map is not EndTag)
        {
            return DataResult<Tag>.Error(() => $"mergeToMap called with not a map: {map}", map);
        }

        IEnumerator<Pair<Tag, Tag>> valuesIterator = values.Entries().GetEnumerator();
        if (!valuesIterator.MoveNext())
        {
            return ReferenceEquals(map, Empty())
                ? DataResult<Tag>.Success(EmptyMap())
                : DataResult<Tag>.Success(map);
        }

        CompoundTag output = map is CompoundTag compound ? compound.ShallowCopy() : new CompoundTag();
        List<Tag> missed = new();
        do
        {
            Pair<Tag, Tag> entry = valuesIterator.Current;
            Tag entryKey = entry.First;
            if (entryKey is StringTag stringKey)
            {
                output.Put(stringKey.Value, entry.Second);
            }
            else
            {
                missed.Add(entryKey);
            }
        }
        while (valuesIterator.MoveNext());

        if (missed.Count > 0)
        {
            return DataResult<Tag>.Error(() => $"some keys are not strings: [{string.Join(", ", missed)}]", output);
        }

        return DataResult<Tag>.Success(output);
    }

    public override DataResult<Tag> MergeToMap(Tag map, IEnumerable<Pair<Tag, Tag>> values) =>
        MergeToMap(map, MapLike<Tag>.ForMap(values, this));

    public override DataResult<IEnumerable<Pair<Tag, Tag>>> GetMapValues(Tag input)
    {
        if (input is CompoundTag compound)
        {
            return DataResult<IEnumerable<Pair<Tag, Tag>>>.Success(
                compound.EntrySet().Select(entry => Pair<Tag, Tag>.Of(CreateString(entry.Key), entry.Value)));
        }

        return DataResult<IEnumerable<Pair<Tag, Tag>>>.Error(() => $"Not a map: {input}");
    }

    public override DataResult<MapLike<Tag>> GetMap(Tag input)
    {
        if (input is CompoundTag compound)
        {
            return DataResult<MapLike<Tag>>.Success(new NbtMapLike(compound));
        }

        return DataResult<MapLike<Tag>>.Error(() => $"Not a map: {input}");
    }

    public override DataResult<Action<Action<Tag, Tag>>> GetMapEntries(Tag input)
    {
        if (input is CompoundTag compound)
        {
            return DataResult<Action<Action<Tag, Tag>>>.Success(consumer =>
            {
                foreach (KeyValuePair<string, Tag> entry in compound.EntrySet())
                {
                    consumer(CreateString(entry.Key), entry.Value);
                }
            });
        }

        return DataResult<Action<Action<Tag, Tag>>>.Error(() => $"Not a map: {input}");
    }

    public override Tag CreateMap(IEnumerable<Pair<Tag, Tag>> map)
    {
        CompoundTag tag = new CompoundTag();
        foreach (Pair<Tag, Tag> entry in map)
        {
            if (entry.First is StringTag stringKey)
            {
                tag.Put(stringKey.Value, entry.Second);
            }
            else
            {
                throw new InvalidOperationException($"Cannot create map with non-string key: {entry.First}");
            }
        }

        return tag;
    }

    public override DataResult<IEnumerable<Tag>> GetStream(Tag input)
    {
        if (input is CollectionTag collection)
        {
            return DataResult<IEnumerable<Tag>>.Success(collection);
        }

        return DataResult<IEnumerable<Tag>>.Error(() => "Not a list");
    }

    public override DataResult<Action<Action<Tag>>> GetList(Tag input)
    {
        if (input is CollectionTag collection)
        {
            return DataResult<Action<Action<Tag>>>.Success(consumer =>
            {
                foreach (Tag value in collection)
                {
                    consumer(value);
                }
            });
        }

        return DataResult<Action<Action<Tag>>>.Error(() => $"Not a list: {input}");
    }

    public override Tag CreateList(IEnumerable<Tag> input) => new ListTag(input.ToList());

    public override DataResult<byte[]> GetByteBuffer(Tag input)
    {
        if (input is ByteArrayTag byteArray)
        {
            return DataResult<byte[]>.Success(byteArray.GetAsByteArray());
        }

        return base.GetByteBuffer(input);
    }

    public override Tag CreateByteList(byte[] input) => new ByteArrayTag((byte[])input.Clone());

    public override DataResult<int[]> GetIntStream(Tag input)
    {
        if (input is IntArrayTag intArray)
        {
            return DataResult<int[]>.Success(intArray.GetAsIntArray());
        }

        return base.GetIntStream(input);
    }

    public override Tag CreateIntList(IEnumerable<int> input) => new IntArrayTag(input.ToArray());

    public override DataResult<long[]> GetLongStream(Tag input)
    {
        if (input is LongArrayTag longArray)
        {
            return DataResult<long[]>.Success(longArray.GetAsLongArray());
        }

        return base.GetLongStream(input);
    }

    public override Tag CreateLongList(IEnumerable<long> input) => new LongArrayTag(input.ToArray());

    public override Tag Remove(Tag input, string key)
    {
        if (input is CompoundTag compound)
        {
            CompoundTag result = compound.ShallowCopy();
            result.Remove(key);
            return result;
        }

        return input;
    }

    public override RecordBuilder<Tag> MapBuilder() => new NbtRecordBuilder();

    public override string ToString() => "NBT";

    private static IListCollector? CreateCollector(Tag tag)
    {
        if (tag is EndTag)
        {
            return new GenericListCollector();
        }

        if (tag is CollectionTag collection)
        {
            if (collection.IsEmpty)
            {
                return new GenericListCollector();
            }

            return collection switch
            {
                ListTag list => new GenericListCollector(list),
                ByteArrayTag array => new ByteListCollector(array.GetAsByteArray()),
                IntArrayTag array => new IntListCollector(array.GetAsIntArray()),
                LongArrayTag array => new LongListCollector(array.GetAsLongArray()),
                _ => throw new InvalidOperationException("Unknown collection tag"),
            };
        }

        return null;
    }

    private sealed class NbtMapLike : MapLike<Tag>
    {
        private readonly CompoundTag _tag;

        public NbtMapLike(CompoundTag tag) => _tag = tag;

        public override Tag? Get(Tag key)
        {
            if (key is StringTag stringKey)
            {
                return _tag.Get(stringKey.Value);
            }

            throw new NotSupportedException($"Cannot get map entry with non-string key: {key}");
        }

        public override Tag? Get(string key) => _tag.Get(key);

        public override IEnumerable<Pair<Tag, Tag>> Entries() =>
            _tag.EntrySet().Select(entry => Pair<Tag, Tag>.Of(NbtOps.Instance.CreateString(entry.Key), entry.Value));

        public override string ToString() => $"MapLike[{_tag}]";
    }

    private interface IListCollector
    {
        IListCollector Accept(Tag tag);

        IListCollector AcceptAll(IEnumerable<Tag> tags)
        {
            IListCollector collector = this;
            foreach (Tag tag in tags)
            {
                collector = collector.Accept(tag);
            }

            return collector;
        }

        Tag Result();
    }

    private sealed class GenericListCollector : IListCollector
    {
        private readonly ListTag _result = new();

        public GenericListCollector()
        {
        }

        public GenericListCollector(ListTag initial)
        {
            foreach (Tag tag in initial)
            {
                _result.Add(tag);
            }
        }

        public GenericListCollector(byte[] initials)
        {
            foreach (byte value in initials)
            {
                _result.Add(ByteTag.ValueOf(unchecked((sbyte)value)));
            }
        }

        public GenericListCollector(int[] initials)
        {
            foreach (int value in initials)
            {
                _result.Add(IntTag.ValueOf(value));
            }
        }

        public GenericListCollector(long[] initials)
        {
            foreach (long value in initials)
            {
                _result.Add(LongTag.ValueOf(value));
            }
        }

        public IListCollector Accept(Tag tag)
        {
            _result.Add(tag);
            return this;
        }

        public Tag Result() => _result;
    }

    private sealed class ByteListCollector : IListCollector
    {
        private readonly List<byte> _values = new();

        public ByteListCollector(byte[] initialValues) => _values.AddRange(initialValues);

        public IListCollector Accept(Tag tag)
        {
            if (tag is ByteTag byteTag)
            {
                _values.Add(unchecked((byte)byteTag.ByteValue()));
                return this;
            }

            return new GenericListCollector(_values.ToArray()).Accept(tag);
        }

        public Tag Result() => new ByteArrayTag(_values.ToArray());
    }

    private sealed class IntListCollector : IListCollector
    {
        private readonly List<int> _values = new();

        public IntListCollector(int[] initialValues) => _values.AddRange(initialValues);

        public IListCollector Accept(Tag tag)
        {
            if (tag is IntTag intTag)
            {
                _values.Add(intTag.IntValue());
                return this;
            }

            return new GenericListCollector(_values.ToArray()).Accept(tag);
        }

        public Tag Result() => new IntArrayTag(_values.ToArray());
    }

    private sealed class LongListCollector : IListCollector
    {
        private readonly List<long> _values = new();

        public LongListCollector(long[] initialValues) => _values.AddRange(initialValues);

        public Tag Result() => new LongArrayTag(_values.ToArray());

        public IListCollector Accept(Tag tag)
        {
            if (tag is LongTag longTag)
            {
                _values.Add(longTag.LongValue());
                return this;
            }

            return new GenericListCollector(_values.ToArray()).Accept(tag);
        }
    }

    private sealed class NbtRecordBuilder : RecordBuilder<Tag>.AbstractStringBuilder<CompoundTag>
    {
        public NbtRecordBuilder() : base(NbtOps.Instance)
        {
        }

        protected override CompoundTag InitBuilder() => new CompoundTag();

        protected override CompoundTag Append(string key, Tag value, CompoundTag builder)
        {
            builder.Put(key, value);
            return builder;
        }

        protected override DataResult<Tag> Build(CompoundTag builder, Tag prefix)
        {
            if (prefix is null || prefix is EndTag)
            {
                return DataResult<Tag>.Success(builder);
            }

            if (prefix is not CompoundTag compound)
            {
                return DataResult<Tag>.Error(() => $"mergeToMap called with not a map: {prefix}", prefix);
            }

            CompoundTag result = compound.ShallowCopy();
            foreach (KeyValuePair<string, Tag> entry in builder.EntrySet())
            {
                result.Put(entry.Key, entry.Value);
            }

            return DataResult<Tag>.Success(result);
        }
    }
}
