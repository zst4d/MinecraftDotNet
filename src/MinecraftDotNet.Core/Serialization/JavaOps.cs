using System.Linq;

namespace MinecraftDotNet.Serialization;

/// <summary>
/// Dynamic operations for plain Java-style values: null, booleans, numbers,
/// strings, lists and string-keyed maps. Port of the DataFixerUpper
/// <c>JavaOps</c>.
/// </summary>
public sealed class JavaOps : DynamicOps<object>
{
    public static readonly JavaOps Instance = new();

    private JavaOps()
    {
    }

    public override object Empty() => null!;

    public override object EmptyMap() => new Dictionary<string, object?>();

    public override object EmptyList() => new List<object?>();

    public override U ConvertTo<U>(DynamicOps<U> outOps, object input)
    {
        ArgumentNullException.ThrowIfNull(outOps);
        return input switch
        {
            null => outOps.Empty(),
            bool value => outOps.CreateBoolean(value),
            sbyte value => outOps.CreateByte(value),
            short value => outOps.CreateShort(value),
            int value => outOps.CreateInt(value),
            long value => outOps.CreateLong(value),
            float value => outOps.CreateFloat(value),
            double value => outOps.CreateDouble(value),
            byte or ushort or uint or ulong => outOps.CreateNumeric(input),
            string value => outOps.CreateString(value),
            Dictionary<string, object?> map => outOps.CreateMap(map.Select(
                pair => Pair<U, U>.Of(outOps.CreateString(pair.Key), ConvertTo(outOps, pair.Value!)))),
            List<object?> list => outOps.CreateList(list.Select(value => ConvertTo(outOps, value!))),
            _ => throw new InvalidOperationException("Don't know how to convert " + input),
        };
    }

    public override DataResult<object> GetNumberValue(object input) =>
        input is sbyte or byte or short or ushort or int or uint or long or ulong or float or double
            ? DataResult<object>.Success(input)
            : DataResult<object>.Error(() => "Not a number: " + input);

    public override object CreateNumeric(object value) => value;

    public override object CreateByte(sbyte value) => value;

    public override object CreateShort(short value) => value;

    public override object CreateInt(int value) => value;

    public override object CreateLong(long value) => value;

    public override object CreateFloat(float value) => value;

    public override object CreateDouble(double value) => value;

    public override DataResult<bool> GetBooleanValue(object input) =>
        input is bool value
            ? DataResult<bool>.Success(value)
            : DataResult<bool>.Error(() => "Not a boolean: " + input);

    public override object CreateBoolean(bool value) => value;

    public override DataResult<string> GetStringValue(object input) =>
        input is string value
            ? DataResult<string>.Success(value)
            : DataResult<string>.Error(() => "Not a string: " + input);

    public override object CreateString(string value) => value;

    public override DataResult<object> MergeToList(object list, object value)
    {
        if (list is null)
        {
            return DataResult<object>.Success(new List<object?> { value });
        }

        if (list is List<object?> values)
        {
            var copy = new List<object?>(values) { value };
            return DataResult<object>.Success(copy);
        }

        return DataResult<object>.Error(() => "Not a list: " + list);
    }

    public override DataResult<object> MergeToList(object list, IEnumerable<object> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        List<object?> additions = values.Cast<object?>().ToList();
        if (list is null)
        {
            return DataResult<object>.Success(additions);
        }

        if (list is List<object?> existing)
        {
            if (additions.Count == 0)
            {
                return DataResult<object>.Success(existing);
            }

            var copy = new List<object?>(existing);
            copy.AddRange(additions);
            return DataResult<object>.Success(copy);
        }

        return DataResult<object>.Error(() => "Not a list: " + list);
    }

    public override DataResult<object> MergeToMap(object map, object key, object value)
    {
        if (key is not string stringKey)
        {
            return DataResult<object>.Error(() => "key is not a string: " + key);
        }

        if (map is null)
        {
            return DataResult<object>.Success(new Dictionary<string, object?> { [stringKey] = value });
        }

        if (map is Dictionary<string, object?> existing)
        {
            var copy = new Dictionary<string, object?>(existing) { [stringKey] = value };
            return DataResult<object>.Success(copy);
        }

        return DataResult<object>.Error(() => "Not a map: " + map);
    }

    public override DataResult<object> MergeToMap(object map, MapLike<object> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (map is not null and not Dictionary<string, object?>)
        {
            return DataResult<object>.Error(() => "Not a map: " + map);
        }

        List<Pair<object, object>> entries = values.Entries().ToList();
        if (map is Dictionary<string, object?> existingMap && entries.Count == 0)
        {
            return DataResult<object>.Success(existingMap);
        }

        var output = map is Dictionary<string, object?> dictionary
            ? new Dictionary<string, object?>(dictionary)
            : new Dictionary<string, object?>();
        var missed = new List<object>();
        foreach (Pair<object, object> entry in entries)
        {
            if (entry.First is string stringKey)
            {
                output[stringKey] = entry.Second;
            }
            else
            {
                missed.Add(entry.First);
            }
        }

        if (missed.Count > 0)
        {
            return DataResult<object>.Error(
                () => "some keys are not strings: [" + string.Join(", ", missed) + "]",
                output);
        }

        return DataResult<object>.Success(output);
    }

    public override DataResult<IEnumerable<Pair<object, object>>> GetMapValues(object input)
    {
        if (input is Dictionary<string, object?> map)
        {
            return DataResult<IEnumerable<Pair<object, object>>>.Success(
                map.Select(static pair => Pair<object, object>.Of(pair.Key, pair.Value!)).ToList());
        }

        return DataResult<IEnumerable<Pair<object, object>>>.Error(() => "Not a map: " + input);
    }

    public override DataResult<MapLike<object>> GetMap(object input)
    {
        if (input is Dictionary<string, object?> map)
        {
            return DataResult<MapLike<object>>.Success(new JavaMapLike(map));
        }

        return DataResult<MapLike<object>>.Error(() => "Not a map: " + input);
    }

    public override object CreateMap(IEnumerable<Pair<object, object>> map)
    {
        var result = new Dictionary<string, object?>();
        foreach (Pair<object, object> entry in map)
        {
            if (entry.First is not string key)
            {
                throw new InvalidOperationException("Cannot create map with non-string key: " + entry.First);
            }

            if (!result.TryAdd(key, entry.Second))
            {
                throw new InvalidOperationException("Duplicate key " + key);
            }
        }

        return result;
    }

    public override DataResult<IEnumerable<object>> GetStream(object input)
    {
        if (input is List<object?> list)
        {
            return DataResult<IEnumerable<object>>.Success(list.Select(static value => value!));
        }

        return DataResult<IEnumerable<object>>.Error(() => "Not an list: " + input);
    }

    public override object CreateList(IEnumerable<object> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        return input.Cast<object?>().ToList();
    }

    public override object Remove(object input, string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (input is Dictionary<string, object?> map)
        {
            var copy = new Dictionary<string, object?>(map);
            copy.Remove(key);
            return copy;
        }

        return input;
    }

    public override string ToString() => "Java";

    private sealed class JavaMapLike : MapLike<object>
    {
        private readonly Dictionary<string, object?> _map;

        public JavaMapLike(Dictionary<string, object?> map) => _map = map;

        public override object? Get(object key) =>
            key is string stringKey && _map.TryGetValue(stringKey, out object? value) ? value : null;

        public override object? Get(string key) =>
            _map.TryGetValue(key, out object? value) ? value : null;

        public override IEnumerable<Pair<object, object>> Entries() =>
            _map.Select(static pair => Pair<object, object>.Of(pair.Key, pair.Value!));

        public override string ToString() => "MapLike[" + _map + "]";
    }
}
