namespace MinecraftDotNet.Serialization;

/// <summary>A codec that encodes and decodes a map-like value.</summary>
public abstract class MapCodec<T>
{
    public abstract DataResult<T> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input);

    public abstract RecordBuilder<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix);

    public DataResult<TOps> EncodeStart<TOps>(DynamicOps<TOps> ops, T input) =>
        Encode(input, ops, ops.MapBuilder()).Build(ops.Empty());

    public virtual MapCodec<S> ComapFlatMap<S>(Func<T, DataResult<S>> to, Func<S, T> from) =>
        new ComapFlatMapMapCodec<T, S>(this, to, from);
}

internal sealed class FieldCodec<T> : MapCodec<T>
{
    private readonly string _name;
    private readonly Codec<T> _codec;

    public FieldCodec(string name, Codec<T> codec)
    {
        _name = name;
        _codec = codec;
    }

    public override DataResult<T> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
    {
        TOps? value = input.Get(_name);
        if (value is null)
        {
            return DataResult<T>.Error(() => $"No key {_name} in {input}");
        }

        return _codec.Parse(ops, value);
    }

    public override RecordBuilder<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix)
    {
        DataResult<TOps> encoded = _codec.EncodeStart(ops, input);
        return prefix.Add(_name, encoded);
    }
}

internal sealed class ComapFlatMapMapCodec<A, S> : MapCodec<S>
{
    private readonly MapCodec<A> _inner;
    private readonly Func<A, DataResult<S>> _to;
    private readonly Func<S, A> _from;

    public ComapFlatMapMapCodec(MapCodec<A> inner, Func<A, DataResult<S>> to, Func<S, A> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<S> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        _inner.Decode(ops, input).FlatMap(_to);

    public override RecordBuilder<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix) =>
        _inner.Encode(_from(input), ops, prefix);
}
