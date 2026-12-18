namespace MinecraftDotNet.Serialization;

/// <summary>
/// Codec for maps whose keys select the value codec for each entry.
/// Port of the DataFixerUpper <c>DispatchedMapCodec</c>.
/// </summary>
internal sealed class DispatchedMapCodec<K, V> : Codec<Dictionary<K, V>>
    where K : notnull
{
    private readonly Codec<K> _keyCodec;
    private readonly Func<K, Codec<V>> _valueCodec;

    public DispatchedMapCodec(Codec<K> keyCodec, Func<K, Codec<V>> valueCodec)
    {
        _keyCodec = keyCodec;
        _valueCodec = valueCodec;
    }

    public override DataResult<Pair<Dictionary<K, V>, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetMapValues(input).FlatMap(entries =>
        {
            var values = new Dictionary<K, V>();
            var failed = new List<Pair<TOps, TOps>>();
            var errors = new List<string>();

            foreach (Pair<TOps, TOps> entry in entries)
            {
                DataResult<K> keyResult = _keyCodec.Parse(ops, entry.First);
                if (!keyResult.IsSuccess)
                {
                    errors.Add(keyResult.ErrorMessage ?? "Failed to decode map key");
                    failed.Add(entry);
                    continue;
                }

                K key = keyResult.Result()!;
                DataResult<V> valueResult = _valueCodec(key).Parse(ops, entry.Second);
                if (!valueResult.IsSuccess)
                {
                    errors.Add(valueResult.ErrorMessage ?? "Failed to decode map value");
                    failed.Add(entry);
                    continue;
                }

                if (values.ContainsKey(key))
                {
                    errors.Add("Duplicate entry for key: '" + key + "'");
                    failed.Add(entry);
                    continue;
                }

                values.Add(key, valueResult.Result()!);
            }

            if (errors.Count == 0)
            {
                return DataResult<Pair<Dictionary<K, V>, TOps>>.Success(
                    Pair<Dictionary<K, V>, TOps>.Of(values, input));
            }

            TOps missed = ops.CreateMap(failed);
            string message = string.Join("; ", errors) +
                (failed.Count == 0 ? string.Empty : " missed input: " + missed);
            return DataResult<Pair<Dictionary<K, V>, TOps>>.Error(
                message,
                Pair<Dictionary<K, V>, TOps>.Of(values, input));
        });

    public override DataResult<TOps> Encode<TOps>(Dictionary<K, V> input, DynamicOps<TOps> ops, TOps prefix)
    {
        RecordBuilder<TOps> builder = ops.MapBuilder();
        foreach (KeyValuePair<K, V> entry in input)
        {
            DataResult<TOps> key = _keyCodec.EncodeStart(ops, entry.Key);
            DataResult<TOps> value = _valueCodec(entry.Key).EncodeStart(ops, entry.Value);
            builder = builder.Add(key, value);
        }

        return builder.Build(prefix);
    }
}

internal sealed class LazyInitializedCodec<T> : Codec<T>
{
    private readonly Lazy<Codec<T>> _delegate;

    public LazyInitializedCodec(Func<Codec<T>> supplier)
    {
        _delegate = new Lazy<Codec<T>>(supplier);
    }

    public override DataResult<Pair<T, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _delegate.Value.Decode(ops, input);

    public override DataResult<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, TOps prefix) =>
        _delegate.Value.Encode(input, ops, prefix);
}
