namespace MinecraftDotNet.Serialization;

/// <summary>A codec that encodes and decodes a map-like value.</summary>
public abstract class MapCodec<T>
{
    public abstract DataResult<T> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input);

    public abstract RecordBuilder<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix);

    public DataResult<TOps> EncodeStart<TOps>(DynamicOps<TOps> ops, T input) =>
        Encode(input, ops, ops.MapBuilder()).Build(ops.Empty());

    public virtual MapCodec<S> Xmap<S>(Func<T, S> to, Func<S, T> from) =>
        new XmapMapCodec<T, S>(this, to, from);

    public virtual MapCodec<S> FlatXmap<S>(Func<T, DataResult<S>> to, Func<S, DataResult<T>> from) =>
        new FlatXmapMapCodec<T, S>(this, to, from);

    public virtual MapCodec<T> Validate(Func<T, DataResult<T>> checker) =>
        FlatXmap(checker, checker);

    /// <summary>Wraps this map codec as a codec that reads and writes a whole map (compound).</summary>
    public virtual Codec<T> Codec() => new MapCodecCodec<T>(this);

    /// <summary>
    /// Java DFU <c>MapCodec.unitCodec</c>: a codec that decodes an empty map
    /// (or list for ops that compress maps) to a constant value and encodes
    /// the constant as an empty map.
    /// </summary>
    public static Codec<T> UnitCodec(T value) => new UnitMapCodec<T>(value);
}

internal sealed class UnitMapCodec<T> : Codec<T>
{
    private readonly T _value;

    public UnitMapCodec(T value) => _value = value;

    public override DataResult<Pair<T, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
    {
        DataResult<TOps> checkedInput = ops.CompressMaps()
            ? ops.GetList(input).Map(_ => input)
            : ops.GetMap(input).Map(_ => input);
        return checkedInput.Map(validInput => Pair<T, TOps>.Of(_value, validInput));
    }

    public override DataResult<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, TOps prefix) =>
        ops.MergeToMap(prefix, MapLike<TOps>.Empty());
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

internal sealed class XmapMapCodec<A, S> : MapCodec<S>
{
    private readonly MapCodec<A> _inner;
    private readonly Func<A, S> _to;
    private readonly Func<S, A> _from;

    public XmapMapCodec(MapCodec<A> inner, Func<A, S> to, Func<S, A> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<S> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        _inner.Decode(ops, input).Map(_to);

    public override RecordBuilder<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix) =>
        _inner.Encode(_from(input), ops, prefix);
}

internal sealed class FlatXmapMapCodec<A, S> : MapCodec<S>
{
    private readonly MapCodec<A> _inner;
    private readonly Func<A, DataResult<S>> _to;
    private readonly Func<S, DataResult<A>> _from;

    public FlatXmapMapCodec(MapCodec<A> inner, Func<A, DataResult<S>> to, Func<S, DataResult<A>> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<S> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        _inner.Decode(ops, input).FlatMap(_to);

    public override RecordBuilder<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix)
    {
        DataResult<A> fromResult = _from(input);
        RecordBuilder<TOps> builder = prefix.WithErrorsFrom(fromResult);
        return fromResult.IsSuccess
            ? _inner.Encode(fromResult.Result()!, ops, builder)
            : builder;
    }
}

internal sealed class MapCodecCodec<A> : Codec<A>
{
    private readonly MapCodec<A> _codec;

    public MapCodecCodec(MapCodec<A> codec) => _codec = codec;

    public override DataResult<Pair<A, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetMap(input)
            .FlatMap(map => _codec.Decode(ops, map))
            .Map(value => Pair<A, TOps>.Of(value, input));

    public override DataResult<TOps> Encode<TOps>(A input, DynamicOps<TOps> ops, TOps prefix) =>
        _codec.Encode(input, ops, ops.MapBuilder()).Build(prefix);
}
