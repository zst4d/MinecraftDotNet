using System.Linq;

namespace MinecraftDotNet.Serialization;

/// <summary>
/// Operations used by codecs to read and write values in a target format.
/// </summary>
public abstract class DynamicOps<T>
{
    public abstract T Empty();

    public virtual T EmptyMap() => CreateMap(Array.Empty<Pair<T, T>>());

    public virtual T EmptyList() => CreateList(Array.Empty<T>());

    public abstract U ConvertTo<U>(DynamicOps<U> outOps, T input);

    public abstract DataResult<object> GetNumberValue(T input);

    public virtual object? GetNumberValue(T input, object defaultValue) =>
        GetNumberValue(input).Result() ?? defaultValue;

    public abstract T CreateNumeric(object value);

    public virtual T CreateByte(sbyte value) => CreateNumeric(value);

    public virtual T CreateShort(short value) => CreateNumeric(value);

    public virtual T CreateInt(int value) => CreateNumeric(value);

    public virtual T CreateLong(long value) => CreateNumeric(value);

    public virtual T CreateFloat(float value) => CreateNumeric(value);

    public virtual T CreateDouble(double value) => CreateNumeric(value);

    public abstract DataResult<bool> GetBooleanValue(T input);

    public abstract T CreateBoolean(bool value);

    public abstract DataResult<string> GetStringValue(T input);

    public abstract T CreateString(string value);

    public abstract DataResult<T> MergeToList(T list, T value);

    public virtual DataResult<T> MergeToList(T list, IEnumerable<T> values)
    {
        DataResult<T> result = DataResult<T>.Success(list);
        foreach (T value in values)
        {
            result = result.FlatMap(current => MergeToList(current, value));
        }

        return result;
    }

    public abstract DataResult<T> MergeToMap(T map, T key, T value);

    public virtual DataResult<T> MergeToMap(T map, MapLike<T> values)
    {
        DataResult<T> result = DataResult<T>.Success(map);
        foreach (Pair<T, T> entry in values.Entries())
        {
            result = result.FlatMap(current => MergeToMap(current, entry.First, entry.Second));
        }

        return result;
    }

    public virtual DataResult<T> MergeToMap(T map, IEnumerable<Pair<T, T>> values) =>
        MergeToMap(map, MapLike<T>.ForMap(values, this));

    public virtual DataResult<T> MergeToPrimitive(T prefix, T value) =>
        Equals(prefix, Empty())
            ? DataResult<T>.Success(value)
            : DataResult<T>.Error(() => $"Do not know how to append a primitive value {value} to {prefix}", value);

    public abstract DataResult<IEnumerable<Pair<T, T>>> GetMapValues(T input);

    public virtual DataResult<MapLike<T>> GetMap(T input) =>
        GetMapValues(input).FlatMap(entries =>
        {
            List<Pair<T, T>> list = entries.ToList();
            var seen = new HashSet<T>();
            foreach (Pair<T, T> entry in list)
            {
                if (seen.Add(entry.First))
                {
                    continue;
                }

                T? previous = default;
                foreach (Pair<T, T> earlier in list)
                {
                    if (EqualityComparer<T>.Default.Equals(earlier.First, entry.First))
                    {
                        previous = earlier.Second;
                        break;
                    }
                }

                return DataResult<MapLike<T>>.Error(() =>
                    $"Error while building map: Duplicate key {entry.First} (attempted merging values {previous} and {entry.Second})");
            }

            return DataResult<MapLike<T>>.Success(MapLike<T>.ForMap(list, this));
        });

    public virtual DataResult<Action<Action<T, T>>> GetMapEntries(T input) =>
        GetMapValues(input).Map(entries => (Action<Action<T, T>>)(consumer =>
        {
            foreach (Pair<T, T> entry in entries)
            {
                consumer(entry.First, entry.Second);
            }
        }));

    public abstract T CreateMap(IEnumerable<Pair<T, T>> map);

    public abstract DataResult<IEnumerable<T>> GetStream(T input);

    public virtual DataResult<Action<Action<T>>> GetList(T input) =>
        GetStream(input).Map(stream => (Action<Action<T>>)(consumer =>
        {
            foreach (T value in stream)
            {
                consumer(value);
            }
        }));

    public abstract T CreateList(IEnumerable<T> input);

    public virtual DataResult<byte[]> GetByteBuffer(T input) =>
        GetStream(input).FlatMap(stream =>
        {
            List<T> values = stream.ToList();
            if (!values.All(value => GetNumberValue(value).IsSuccess))
            {
                return DataResult<byte[]>.Error(() => $"Some elements are not bytes: {input}");
            }

            byte[] bytes = new byte[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                bytes[i] = (byte)Numeric.ToSByte(GetNumberValue(values[i]).Result()!);
            }

            return DataResult<byte[]>.Success(bytes);
        });

    public virtual T CreateByteList(byte[] input) =>
        CreateList(input.Select(value => CreateByte(unchecked((sbyte)value))));

    public virtual DataResult<int[]> GetIntStream(T input) =>
        GetStream(input).FlatMap(stream =>
        {
            List<T> values = stream.ToList();
            if (!values.All(value => GetNumberValue(value).IsSuccess))
            {
                return DataResult<int[]>.Error(() => $"Some elements are not ints: {input}");
            }

            int[] result = new int[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                result[i] = Numeric.ToInt32(GetNumberValue(values[i]).Result()!);
            }

            return DataResult<int[]>.Success(result);
        });

    public virtual T CreateIntList(IEnumerable<int> input) =>
        CreateList(input.Select(CreateInt));

    public virtual DataResult<long[]> GetLongStream(T input) =>
        GetStream(input).FlatMap(stream =>
        {
            List<T> values = stream.ToList();
            if (!values.All(value => GetNumberValue(value).IsSuccess))
            {
                return DataResult<long[]>.Error(() => $"Some elements are not longs: {input}");
            }

            long[] result = new long[values.Count];
            for (int i = 0; i < values.Count; i++)
            {
                result[i] = Numeric.ToInt64(GetNumberValue(values[i]).Result()!);
            }

            return DataResult<long[]>.Success(result);
        });

    public virtual T CreateLongList(IEnumerable<long> input) =>
        CreateList(input.Select(CreateLong));

    public abstract T Remove(T input, string key);

    public virtual bool CompressMaps() => false;

    public virtual DataResult<T> Get(T input, string key) =>
        GetGeneric(input, CreateString(key));

    public virtual DataResult<T> GetGeneric(T input, T key) =>
        GetMap(input).FlatMap(map =>
            map.Get(key) is { } value
                ? DataResult<T>.Success(value)
                : DataResult<T>.Error(() => $"No element {key} in the map {input}"));

    public virtual T Set(T input, string key, T value) =>
        MergeToMap(input, CreateString(key), value).Result() ?? input;

    public virtual T Update(T input, string key, Func<T, T> function) =>
        Get(input, key).Map(value => Set(input, key, function(value))).Result() ?? input;

    public virtual T UpdateGeneric(T input, T key, Func<T, T> function) =>
        GetGeneric(input, key).FlatMap(value => MergeToMap(input, key, function(value))).Result() ?? input;

    public virtual RecordBuilder<T> MapBuilder() => new MapRecordBuilder<T>(this);

    public virtual ListBuilder<T> ListBuilder() => new ListBuilder<T>.Builder(this);

    public virtual U ConvertList<U>(DynamicOps<U> outOps, T input)
    {
        DataResult<IEnumerable<T>> stream = GetStream(input);
        if (!stream.IsSuccess)
        {
            return outOps.EmptyList();
        }

        return outOps.CreateList(stream.Result()!.Select(value => ConvertTo<U>(outOps, value)));
    }

    public virtual U ConvertMap<U>(DynamicOps<U> outOps, T input)
    {
        DataResult<IEnumerable<Pair<T, T>>> values = GetMapValues(input);
        if (!values.IsSuccess)
        {
            return outOps.EmptyMap();
        }

        return outOps.CreateMap(values.Result()!.Select(pair =>
            Pair<U, U>.Of(ConvertTo<U>(outOps, pair.First), ConvertTo<U>(outOps, pair.Second))));
    }
}

// Java Number conversions used by DataFixerUpper ops and codecs. Unlike NBT
// NumericTag byteValue/shortValue/intValue, Number.intValue/longValue truncate
// floating-point values toward zero and saturate out-of-range values.
internal static class Numeric
{
    private static int JavaInt(double value) => MinecraftDotNet.Util.Mth.DoubleToInt(value);

    private static long JavaLong(double value) => MinecraftDotNet.Util.Mth.DoubleToLong(value);

    public static sbyte ToSByte(object value) => value switch
    {
        sbyte v => v,
        byte v => unchecked((sbyte)v),
        short v => unchecked((sbyte)v),
        ushort v => unchecked((sbyte)v),
        int v => unchecked((sbyte)v),
        uint v => unchecked((sbyte)v),
        long v => unchecked((sbyte)v),
        ulong v => unchecked((sbyte)v),
        float v => unchecked((sbyte)JavaInt(v)),
        double v => unchecked((sbyte)JavaInt(v)),
        _ => unchecked((sbyte)Convert.ToInt32(value)),
    };

    public static int ToInt32(object value) => value switch
    {
        sbyte v => v,
        byte v => v,
        short v => v,
        ushort v => v,
        int v => v,
        uint v => unchecked((int)v),
        long v => unchecked((int)v),
        ulong v => unchecked((int)v),
        float v => JavaInt(v),
        double v => JavaInt(v),
        _ => Convert.ToInt32(value),
    };

    public static long ToInt64(object value) => value switch
    {
        sbyte v => v,
        byte v => v,
        short v => v,
        ushort v => v,
        int v => v,
        uint v => v,
        long v => v,
        ulong v => unchecked((long)v),
        float v => JavaLong(v),
        double v => JavaLong(v),
        _ => Convert.ToInt64(value),
    };

    public static float ToSingle(object value) => value switch
    {
        sbyte v => v,
        byte v => v,
        short v => v,
        ushort v => v,
        int v => v,
        uint v => v,
        long v => (float)v,
        ulong v => (float)v,
        float v => v,
        double v => (float)v,
        decimal v => (float)v,
        _ => Convert.ToSingle(value),
    };

    public static double ToDouble(object value) => value switch
    {
        sbyte v => v,
        byte v => v,
        short v => v,
        ushort v => v,
        int v => v,
        uint v => v,
        long v => v,
        ulong v => v,
        float v => v,
        double v => v,
        decimal v => (double)v,
        _ => Convert.ToDouble(value),
    };
}
