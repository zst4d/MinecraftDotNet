using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MinecraftDotNet.Serialization;

/// <summary>
/// Serialization operations over <see cref="JsonNode"/> values. Port of the
/// DataFixerUpper <c>JsonOps</c>. A JSON null value is represented by a C#
/// null node, matching the null representation used by the other C# ops.
/// </summary>
public sealed class JsonOps : DynamicOps<JsonNode>
{
    public static readonly JsonOps Instance = new(false);

    public static readonly JsonOps Compressed = new(true);

    private readonly bool _compressed;

    private JsonOps(bool compressed)
    {
        _compressed = compressed;
    }

    public override JsonNode Empty() => null!;

    public override JsonNode EmptyMap() => new JsonObject();

    public override JsonNode EmptyList() => new JsonArray();

    public override U ConvertTo<U>(DynamicOps<U> outOps, JsonNode input)
    {
        ArgumentNullException.ThrowIfNull(outOps);
        if (input is null)
        {
            return outOps.Empty();
        }

        if (input is JsonObject)
        {
            return ConvertMap(outOps, input);
        }

        if (input is JsonArray)
        {
            return ConvertList(outOps, input);
        }

        if (TryGetString(input, out string text))
        {
            return outOps.CreateString(text);
        }

        if (TryGetBoolean(input, out bool boolean))
        {
            return outOps.CreateBoolean(boolean);
        }

        if (TryGetNumber(input, out object number))
        {
            switch (number)
            {
                case sbyte value:
                    return outOps.CreateByte(value);
                case byte value:
                    return outOps.CreateByte(unchecked((sbyte)value));
                case short value:
                    return outOps.CreateShort(value);
                case ushort value:
                    return outOps.CreateShort(unchecked((short)value));
                case int value:
                    return outOps.CreateInt(value);
                case uint value:
                    return outOps.CreateInt(unchecked((int)value));
                case long value:
                    return outOps.CreateLong(value);
                case ulong value:
                    return outOps.CreateLong(unchecked((long)value));
                case float value:
                    return outOps.CreateFloat(value);
                case double value:
                    return (float)value == (double)value
                        ? outOps.CreateFloat((float)value)
                        : outOps.CreateDouble(value);
                case decimal value:
                    double converted = (double)value;
                    return (float)converted == (double)converted
                        ? outOps.CreateFloat((float)converted)
                        : outOps.CreateDouble(converted);
                default:
                    double fallback = Convert.ToDouble(number, CultureInfo.InvariantCulture);
                    return outOps.CreateDouble(fallback);
            }
        }

        throw new InvalidOperationException("Don't know how to convert " + Format(input));
    }

    public override DataResult<object> GetNumberValue(JsonNode input)
    {
        if (TryGetNumber(input, out object number))
        {
            return DataResult<object>.Success(number);
        }

        if (_compressed && TryGetString(input, out string text) &&
            int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int compressed))
        {
            return DataResult<object>.Success(compressed);
        }

        return DataResult<object>.Error(() => "Not a number: " + Format(input));
    }

    public override JsonNode CreateNumeric(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return value switch
        {
            sbyte v => JsonValue.Create(v)!,
            byte v => JsonValue.Create(v)!,
            short v => JsonValue.Create(v)!,
            ushort v => JsonValue.Create(v)!,
            int v => JsonValue.Create(v)!,
            uint v => JsonValue.Create(v)!,
            long v => JsonValue.Create(v)!,
            ulong v => JsonValue.Create(v)!,
            float v => JsonValue.Create(v)!,
            double v => JsonValue.Create(v)!,
            decimal v => JsonValue.Create(v)!,
            _ => JsonValue.Create(Convert.ToDouble(value, CultureInfo.InvariantCulture))!,
        };
    }

    public override DataResult<bool> GetBooleanValue(JsonNode input) =>
        TryGetBoolean(input, out bool value)
            ? DataResult<bool>.Success(value)
            : DataResult<bool>.Error(() => "Not a boolean: " + Format(input));

    public override JsonNode CreateBoolean(bool value) => JsonValue.Create(value)!;

    public override DataResult<string> GetStringValue(JsonNode input)
    {
        if (TryGetString(input, out string value))
        {
            return DataResult<string>.Success(value);
        }

        if (_compressed && TryGetNumber(input, out object number))
        {
            return DataResult<string>.Success(
                Convert.ToString(number, CultureInfo.InvariantCulture) ?? string.Empty);
        }

        return DataResult<string>.Error(() => "Not a string: " + Format(input));
    }

    public override JsonNode CreateString(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return JsonValue.Create(value)!;
    }

    public override DataResult<JsonNode> MergeToList(JsonNode list, JsonNode value)
    {
        if (list is not null && list is not JsonArray)
        {
            return DataResult<JsonNode>.Error(
                () => "mergeToList called with not a list: " + Format(list),
                list);
        }

        var result = new JsonArray();
        if (list is JsonArray existing)
        {
            foreach (JsonNode? entry in existing)
            {
                result.Add(CloneNode(entry));
            }
        }

        result.Add(CloneNode(value));
        return DataResult<JsonNode>.Success(result);
    }

    public override DataResult<JsonNode> MergeToList(JsonNode list, IEnumerable<JsonNode> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (list is not null && list is not JsonArray)
        {
            return DataResult<JsonNode>.Error(
                () => "mergeToList called with not a list: " + Format(list),
                list);
        }

        List<JsonNode> items = values.ToList();
        if (items.Count == 0)
        {
            return list is null
                ? DataResult<JsonNode>.Success(EmptyList())
                : DataResult<JsonNode>.Success(list);
        }

        var result = new JsonArray();
        if (list is JsonArray existing)
        {
            foreach (JsonNode? entry in existing)
            {
                result.Add(CloneNode(entry));
            }
        }

        foreach (JsonNode value in items)
        {
            result.Add(CloneNode(value));
        }

        return DataResult<JsonNode>.Success(result);
    }

    public override DataResult<JsonNode> MergeToMap(JsonNode map, JsonNode key, JsonNode value)
    {
        if (map is not null && map is not JsonObject)
        {
            return DataResult<JsonNode>.Error(
                () => "mergeToMap called with not a map: " + Format(map),
                map);
        }

        if (!TryGetKeyString(key, out string? keyString))
        {
            return DataResult<JsonNode>.Error(
                () => "key is not a string: " + Format(key),
                map!);
        }

        var output = new JsonObject();
        if (map is JsonObject existing)
        {
            foreach (KeyValuePair<string, JsonNode?> property in existing)
            {
                output[property.Key] = CloneNode(property.Value);
            }
        }

        output[keyString!] = CloneNode(value);
        return DataResult<JsonNode>.Success(output);
    }

    public override DataResult<JsonNode> MergeToMap(JsonNode map, MapLike<JsonNode> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (map is not null && map is not JsonObject)
        {
            return DataResult<JsonNode>.Error(
                () => "mergeToMap called with not a map: " + Format(map),
                map);
        }

        using IEnumerator<Pair<JsonNode, JsonNode>> iterator = values.Entries().GetEnumerator();
        if (!iterator.MoveNext())
        {
            return map is null
                ? DataResult<JsonNode>.Success(EmptyMap())
                : DataResult<JsonNode>.Success(map);
        }

        var output = new JsonObject();
        if (map is JsonObject existing)
        {
            foreach (KeyValuePair<string, JsonNode?> property in existing)
            {
                output[property.Key] = CloneNode(property.Value);
            }
        }

        var missed = new List<JsonNode>();
        do
        {
            Pair<JsonNode, JsonNode> entry = iterator.Current;
            if (!TryGetKeyString(entry.First, out string? keyString))
            {
                missed.Add(entry.First);
                continue;
            }

            output[keyString!] = CloneNode(entry.Second);
        }
        while (iterator.MoveNext());

        if (missed.Count > 0)
        {
            return DataResult<JsonNode>.Error(
                () => "some keys are not strings: [" +
                    string.Join(", ", missed.Select(Format)) + "]",
                output);
        }

        return DataResult<JsonNode>.Success(output);
    }

    public override DataResult<IEnumerable<Pair<JsonNode, JsonNode>>> GetMapValues(JsonNode input)
    {
        if (input is not JsonObject jsonObject)
        {
            return DataResult<IEnumerable<Pair<JsonNode, JsonNode>>>.Error(
                () => "Not a JSON object: " + Format(input));
        }

        return DataResult<IEnumerable<Pair<JsonNode, JsonNode>>>.Success(
            jsonObject.Select(property => Pair<JsonNode, JsonNode>.Of(
                CreateString(property.Key),
                property.Value ?? null!)));
    }

    public override DataResult<Action<Action<JsonNode, JsonNode>>> GetMapEntries(JsonNode input)
    {
        if (input is not JsonObject jsonObject)
        {
            return DataResult<Action<Action<JsonNode, JsonNode>>>.Error(
                () => "Not a JSON object: " + Format(input));
        }

        return DataResult<Action<Action<JsonNode, JsonNode>>>.Success(consumer =>
        {
            foreach (KeyValuePair<string, JsonNode?> property in jsonObject)
            {
                consumer(CreateString(property.Key), property.Value ?? null!);
            }
        });
    }

    public override DataResult<MapLike<JsonNode>> GetMap(JsonNode input) =>
        input is JsonObject jsonObject
            ? DataResult<MapLike<JsonNode>>.Success(new JsonMapLike(this, jsonObject))
            : DataResult<MapLike<JsonNode>>.Error(() => "Not a JSON object: " + Format(input));

    public override JsonNode CreateMap(IEnumerable<Pair<JsonNode, JsonNode>> map)
    {
        ArgumentNullException.ThrowIfNull(map);
        var result = new JsonObject();
        foreach (Pair<JsonNode, JsonNode> entry in map)
        {
            result[GetKeyString(entry.First)] = CloneNode(entry.Second);
        }

        return result;
    }

    public override DataResult<IEnumerable<JsonNode>> GetStream(JsonNode input)
    {
        if (input is not JsonArray array)
        {
            return DataResult<IEnumerable<JsonNode>>.Error(
                () => "Not a json array: " + Format(input));
        }

        return DataResult<IEnumerable<JsonNode>>.Success(
            array.Select(item => item ?? null!));
    }

    public override JsonNode CreateList(IEnumerable<JsonNode> input)
    {
        ArgumentNullException.ThrowIfNull(input);
        var result = new JsonArray();
        foreach (JsonNode value in input)
        {
            result.Add(CloneNode(value));
        }

        return result;
    }

    public override JsonNode Remove(JsonNode input, string key)
    {
        if (input is not JsonObject jsonObject)
        {
            return input;
        }

        var result = new JsonObject();
        foreach (KeyValuePair<string, JsonNode?> property in jsonObject)
        {
            if (!string.Equals(property.Key, key, StringComparison.Ordinal))
            {
                result[property.Key] = CloneNode(property.Value);
            }
        }

        return result;
    }

    public override bool CompressMaps() => _compressed;

    public override string ToString() => "JSON";

    private static bool TryGetString(JsonNode? input, out string value)
    {
        value = string.Empty;
        if (input is not JsonValue jsonValue)
        {
            return false;
        }

        if (jsonValue.TryGetValue<string>(out string? text))
        {
            value = text!;
            return true;
        }

        if (jsonValue.TryGetValue<JsonElement>(out JsonElement element) &&
            element.ValueKind == JsonValueKind.String)
        {
            value = element.GetString()!;
            return true;
        }

        return false;
    }

    private static bool TryGetBoolean(JsonNode? input, out bool value)
    {
        value = false;
        if (input is not JsonValue jsonValue)
        {
            return false;
        }

        if (jsonValue.TryGetValue<bool>(out value))
        {
            return true;
        }

        if (jsonValue.TryGetValue<JsonElement>(out JsonElement element))
        {
            if (element.ValueKind == JsonValueKind.True)
            {
                value = true;
                return true;
            }

            if (element.ValueKind == JsonValueKind.False)
            {
                value = false;
                return true;
            }
        }

        return false;
    }

    private static bool TryGetNumber(JsonNode? input, out object value)
    {
        value = null!;
        if (input is not JsonValue jsonValue)
        {
            return false;
        }

        if (jsonValue.TryGetValue<JsonElement>(out JsonElement element))
        {
            if (element.ValueKind != JsonValueKind.Number)
            {
                return false;
            }

            if (element.TryGetInt32(out int intValue))
            {
                value = intValue;
                return true;
            }

            if (element.TryGetInt64(out long longValue))
            {
                value = longValue;
                return true;
            }

            value = element.GetDouble();
            return true;
        }

        if (jsonValue.TryGetValue<int>(out int onInt))
        {
            value = onInt;
            return true;
        }

        if (jsonValue.TryGetValue<long>(out long onLong))
        {
            value = onLong;
            return true;
        }

        if (jsonValue.TryGetValue<short>(out short onShort))
        {
            value = onShort;
            return true;
        }

        if (jsonValue.TryGetValue<sbyte>(out sbyte onSByte))
        {
            value = onSByte;
            return true;
        }

        if (jsonValue.TryGetValue<byte>(out byte onByte))
        {
            value = onByte;
            return true;
        }

        if (jsonValue.TryGetValue<ushort>(out ushort onUShort))
        {
            value = onUShort;
            return true;
        }

        if (jsonValue.TryGetValue<uint>(out uint onUInt))
        {
            value = onUInt;
            return true;
        }

        if (jsonValue.TryGetValue<ulong>(out ulong onULong))
        {
            value = onULong;
            return true;
        }

        if (jsonValue.TryGetValue<float>(out float onFloat))
        {
            value = onFloat;
            return true;
        }

        if (jsonValue.TryGetValue<double>(out double onDouble))
        {
            value = onDouble;
            return true;
        }

        if (jsonValue.TryGetValue<decimal>(out decimal onDecimal))
        {
            value = onDecimal;
            return true;
        }

        return false;
    }

    private bool TryGetKeyString(JsonNode? key, out string? value)
    {
        if (TryGetString(key, out string text))
        {
            value = text;
            return true;
        }

        if (_compressed && TryGetNumber(key, out object number))
        {
            value = Convert.ToString(number, CultureInfo.InvariantCulture);
            return value is not null;
        }

        value = null;
        return false;
    }

    private static string GetKeyString(JsonNode key)
    {
        if (TryGetString(key, out string text))
        {
            return text;
        }

        if (TryGetBoolean(key, out bool boolean))
        {
            return boolean ? "true" : "false";
        }

        if (TryGetNumber(key, out object number))
        {
            return Convert.ToString(number, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        return Format(key);
    }

    // JsonNode instances can have only one parent. DynamicOps operations build new
    // containers, so detach values by cloning rather than reparenting caller-owned nodes.
    private static JsonNode? CloneNode(JsonNode? node) => node?.DeepClone();

    private static string Format(JsonNode? input) => input?.ToJsonString() ?? "null";

    private sealed class JsonMapLike : MapLike<JsonNode>
    {
        private readonly JsonOps _ops;
        private readonly JsonObject _object;

        public JsonMapLike(JsonOps ops, JsonObject jsonObject)
        {
            _ops = ops;
            _object = jsonObject;
        }

        public override JsonNode? Get(JsonNode key)
        {
            if (!_ops.TryGetKeyString(key, out string? keyString))
            {
                return null;
            }

            return _object.TryGetPropertyValue(keyString!, out JsonNode? value) ? value : null;
        }

        public override JsonNode? Get(string key) =>
            _object.TryGetPropertyValue(key, out JsonNode? value) ? value : null;

        public override IEnumerable<Pair<JsonNode, JsonNode>> Entries() =>
            _object.Select(property => Pair<JsonNode, JsonNode>.Of(
                _ops.CreateString(property.Key),
                property.Value ?? null!));

        public override string ToString() => "MapLike[" + _object.ToJsonString() + "]";
    }
}
