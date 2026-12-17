using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Resources;

/// <summary>
/// Dynamic operations that forward every operation to a delegate.
/// Port of the Java 26.3 <c>net.minecraft.resources.DelegatingOps</c> for the
/// C# codec operations.
/// </summary>
public abstract class DelegatingOps<T> : DynamicOps<T>
{
    protected readonly DynamicOps<T> DelegateOps;

    protected DelegatingOps(DynamicOps<T> delegateOps)
    {
        ArgumentNullException.ThrowIfNull(delegateOps);
        DelegateOps = delegateOps;
    }

    public override T Empty() => DelegateOps.Empty();

    public override T EmptyMap() => DelegateOps.EmptyMap();

    public override T EmptyList() => DelegateOps.EmptyList();

    public override U ConvertTo<U>(DynamicOps<U> outOps, T input) =>
        object.Equals(outOps, DelegateOps)
            ? (U)(object)input!
            : DelegateOps.ConvertTo(outOps, input);

    public override DataResult<object> GetNumberValue(T input) =>
        DelegateOps.GetNumberValue(input);

    public override T CreateNumeric(object value) => DelegateOps.CreateNumeric(value);

    public override T CreateByte(sbyte value) => DelegateOps.CreateByte(value);

    public override T CreateShort(short value) => DelegateOps.CreateShort(value);

    public override T CreateInt(int value) => DelegateOps.CreateInt(value);

    public override T CreateLong(long value) => DelegateOps.CreateLong(value);

    public override T CreateFloat(float value) => DelegateOps.CreateFloat(value);

    public override T CreateDouble(double value) => DelegateOps.CreateDouble(value);

    public override DataResult<bool> GetBooleanValue(T input) =>
        DelegateOps.GetBooleanValue(input);

    public override T CreateBoolean(bool value) => DelegateOps.CreateBoolean(value);

    public override DataResult<string> GetStringValue(T input) =>
        DelegateOps.GetStringValue(input);

    public override T CreateString(string value) => DelegateOps.CreateString(value);

    public override DataResult<T> MergeToList(T list, T value) =>
        DelegateOps.MergeToList(list, value);

    public override DataResult<T> MergeToList(T list, IEnumerable<T> values) =>
        DelegateOps.MergeToList(list, values);

    public override DataResult<T> MergeToMap(T map, T key, T value) =>
        DelegateOps.MergeToMap(map, key, value);

    public override DataResult<T> MergeToMap(T map, MapLike<T> values) =>
        DelegateOps.MergeToMap(map, values);

    public override DataResult<T> MergeToMap(T map, IEnumerable<Pair<T, T>> values) =>
        DelegateOps.MergeToMap(map, values);

    public override DataResult<T> MergeToPrimitive(T prefix, T value) =>
        DelegateOps.MergeToPrimitive(prefix, value);

    public override DataResult<IEnumerable<Pair<T, T>>> GetMapValues(T input) =>
        DelegateOps.GetMapValues(input);

    public override DataResult<MapLike<T>> GetMap(T input) => DelegateOps.GetMap(input);

    public override DataResult<Action<Action<T, T>>> GetMapEntries(T input) =>
        DelegateOps.GetMapEntries(input);

    public override T CreateMap(IEnumerable<Pair<T, T>> map) => DelegateOps.CreateMap(map);

    public override DataResult<IEnumerable<T>> GetStream(T input) =>
        DelegateOps.GetStream(input);

    public override DataResult<Action<Action<T>>> GetList(T input) =>
        DelegateOps.GetList(input);

    public override T CreateList(IEnumerable<T> input) => DelegateOps.CreateList(input);

    public override DataResult<byte[]> GetByteBuffer(T input) =>
        DelegateOps.GetByteBuffer(input);

    public override T CreateByteList(byte[] input) => DelegateOps.CreateByteList(input);

    public override DataResult<int[]> GetIntStream(T input) =>
        DelegateOps.GetIntStream(input);

    public override T CreateIntList(IEnumerable<int> input) =>
        DelegateOps.CreateIntList(input);

    public override DataResult<long[]> GetLongStream(T input) =>
        DelegateOps.GetLongStream(input);

    public override T CreateLongList(IEnumerable<long> input) =>
        DelegateOps.CreateLongList(input);

    public override T Remove(T input, string key) => DelegateOps.Remove(input, key);

    public override bool CompressMaps() => DelegateOps.CompressMaps();

    public override ListBuilder<T> ListBuilder() =>
        new DelegateListBuilder(DelegateOps.ListBuilder());

    public override RecordBuilder<T> MapBuilder() =>
        new DelegateRecordBuilder(this, DelegateOps.MapBuilder());

    private sealed class DelegateListBuilder(ListBuilder<T> original) : ListBuilder<T>
    {
        public override ListBuilder<T> Add(DataResult<T> value)
        {
            original.Add(value);
            return this;
        }

        public override DataResult<T> Build(T prefix) => original.Build(prefix);
    }

    private sealed class DelegateRecordBuilder(
        DelegatingOps<T> owner,
        RecordBuilder<T> original) : RecordBuilder<T>
    {
        public override DynamicOps<T> Ops => owner;

        public override RecordBuilder<T> Add(T key, T value)
        {
            original.Add(key, value);
            return this;
        }

        public override RecordBuilder<T> Add(T key, DataResult<T> value)
        {
            original.Add(key, value);
            return this;
        }

        public override RecordBuilder<T> Add(DataResult<T> key, DataResult<T> value)
        {
            original.Add(key, value);
            return this;
        }

        public override RecordBuilder<T> WithErrorsFrom<TValue>(DataResult<TValue> result)
        {
            original.WithErrorsFrom(result);
            return this;
        }

        public override RecordBuilder<T> Add(string key, T value)
        {
            original.Add(key, value);
            return this;
        }

        public override RecordBuilder<T> Add(string key, DataResult<T> value)
        {
            original.Add(key, value);
            return this;
        }

        public override RecordBuilder<T> SetLifecycle(Lifecycle lifecycle)
        {
            original.SetLifecycle(lifecycle);
            return this;
        }

        public override RecordBuilder<T> MapError(Func<string, string> onError)
        {
            original.MapError(onError);
            return this;
        }

        public override DataResult<T> Build(T prefix) => original.Build(prefix);

        public override DataResult<T> Build(DataResult<T> prefix) => original.Build(prefix);
    }
}
