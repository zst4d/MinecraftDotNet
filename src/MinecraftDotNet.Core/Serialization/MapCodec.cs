namespace MinecraftDotNet.Serialization;

/// <summary>Static helpers for <see cref="MapCodec{T}"/>.</summary>
public static class MapCodec
{
    /// <summary>Java DFU <c>MapCodec.unit(Supplier)</c>.</summary>
    public static MapCodec<T> Unit<T>(Func<T> value) => MapCodec<T>.Unit(value);

    /// <summary>Java DFU <c>MapCodec.unit(Object)</c>.</summary>
    public static MapCodec<T> Unit<T>(T value) => MapCodec<T>.Unit(value);

    /// <summary>Java DFU <c>MapCodec.unitCodec(Supplier)</c>.</summary>
    public static Codec<T> UnitCodec<T>(Func<T> value) => MapCodec<T>.UnitCodec(value);

    /// <summary>Java DFU <c>MapCodec.unitCodec(Object)</c>.</summary>
    public static Codec<T> UnitCodec<T>(T value) => MapCodec<T>.UnitCodec(value);
}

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
    /// Java DFU <c>MapCodec.orElseGet(Consumer, Supplier)</c>: decodes the fallback
    /// value when this codec fails, and maps encode errors through
    /// <paramref name="onError"/>.
    /// </summary>
    public virtual MapCodec<T> OrElseGet(Action<string> onError, Func<T> value)
    {
        ArgumentNullException.ThrowIfNull(onError);
        ArgumentNullException.ThrowIfNull(value);
        return OrElseGet(error =>
        {
            onError(error);
            return error;
        }, value);
    }

    /// <summary>Java DFU <c>MapCodec.orElseGet(UnaryOperator, Supplier)</c>.</summary>
    public virtual MapCodec<T> OrElseGet(Func<string, string> onError, Func<T> value)
    {
        ArgumentNullException.ThrowIfNull(onError);
        ArgumentNullException.ThrowIfNull(value);
        return new OrElseGetMapCodec<T>(this, onError, value);
    }

    /// <summary>Java DFU <c>MapCodec.orElseGet(Supplier)</c>.</summary>
    public virtual MapCodec<T> OrElseGet(Func<T> value) =>
        OrElseGet(static _ => { }, value);

    /// <summary>
    /// Java DFU <c>MapCodec.dispatch</c>: selects a map codec by type.
    /// Compressed-map dispatch is not implemented; this always uses normal map layout.
    /// </summary>
    public virtual Codec<E> Dispatch<E>(Func<E, T> type, Func<T, MapCodec<E>> codec)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(codec);
        return new KeyDispatchCodec<T, E>(this, type, codec).Codec();
    }

    /// <summary>Java DFU <c>MapCodec.unit(Supplier)</c>: decodes to a supplied value and encodes no fields.</summary>
    public static MapCodec<T> Unit(Func<T> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new UnitMapCodec<T>(value);
    }

    /// <summary>Java DFU <c>MapCodec.unit(Object)</c>: decodes to a constant value and encodes no fields.</summary>
    public static MapCodec<T> Unit(T value) => Unit(() => value);

    /// <summary>
    /// Java DFU <c>MapCodec.unitCodec</c>: a codec that decodes an empty map
    /// (or list for ops that compress maps) to a constant value and encodes
    /// the constant as an empty map.
    /// </summary>
    public static Codec<T> UnitCodec(T value) => UnitCodec(() => value);

    /// <summary>Java DFU <c>MapCodec.unitCodec(Supplier)</c>.</summary>
    public static Codec<T> UnitCodec(Func<T> value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new UnitCodecImpl<T>(value);
    }
}

internal sealed class UnitMapCodec<T> : MapCodec<T>
{
    private readonly Func<T> _value;

    public UnitMapCodec(Func<T> value) => _value = value;

    public override DataResult<T> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        DataResult<T>.Success(_value());

    public override RecordBuilder<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix) =>
        prefix;

    public override Codec<T> Codec() => new UnitCodecImpl<T>(_value);

    public override string ToString() => "Unit[" + _value() + "]";
}

internal sealed class UnitCodecImpl<T> : Codec<T>
{
    private readonly Func<T> _value;

    public UnitCodecImpl(Func<T> value) => _value = value;

    public override DataResult<Pair<T, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
    {
        DataResult<TOps> checkedInput = ops.CompressMaps()
            ? ops.GetList(input).Map(_ => input)
            : ops.GetMap(input).Map(_ => input);
        return checkedInput.Map(validInput => Pair<T, TOps>.Of(_value(), validInput));
    }

    public override DataResult<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, TOps prefix) =>
        ops.MergeToMap(prefix, MapLike<TOps>.Empty());

    public override string ToString() => "Unit[" + _value() + "]";
}

internal sealed class OrElseGetMapCodec<T> : MapCodec<T>
{
    private readonly MapCodec<T> _inner;
    private readonly Func<string, string> _onError;
    private readonly Func<T> _value;

    public OrElseGetMapCodec(MapCodec<T> inner, Func<string, string> onError, Func<T> value)
    {
        _inner = inner;
        _onError = onError;
        _value = value;
    }

    public override DataResult<T> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
    {
        DataResult<T> result = _inner.Decode(ops, input);
        return DataResult<T>.Success(result.IsSuccess ? result.Result()! : _value());
    }

    public override RecordBuilder<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix) =>
        _inner.Encode(input, ops, prefix).MapError(_onError);
}

/// <remarks>
/// Compressed-map dispatch is deferred because the codec layer has no DFU key compressor.
/// This codec uses normal map layout even when <c>DynamicOps.CompressMaps()</c> is true.
/// </remarks>
internal sealed class KeyDispatchCodec<K, V> : MapCodec<V>
{
    private readonly MapCodec<K> _keyCodec;
    private readonly Func<V, K> _type;
    private readonly Func<K, MapCodec<V>> _codec;

    public KeyDispatchCodec(MapCodec<K> keyCodec, Func<V, K> type, Func<K, MapCodec<V>> codec)
    {
        _keyCodec = keyCodec;
        _type = type;
        _codec = codec;
    }

    public override DataResult<V> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        _keyCodec.Decode(ops, input)
            .FlatMap(type => _codec(type).Decode(ops, input));

    public override RecordBuilder<TOps> Encode<TOps>(V input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix)
    {
        K type = _type(input);
        MapCodec<V> elementEncoder = _codec(type);
        RecordBuilder<TOps> encodedContents = elementEncoder.Encode(input, ops, prefix);
        return _keyCodec.Encode(type, ops, encodedContents);
    }

    public override string ToString() =>
        "KeyDispatchCodec[" + _keyCodec + " " + _type + " " + _codec + "]";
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
            .SetLifecycle(Lifecycle.Stable)
            .FlatMap(map => _codec.Decode(ops, map))
            .Map(value => Pair<A, TOps>.Of(value, input));

    public override DataResult<TOps> Encode<TOps>(A input, DynamicOps<TOps> ops, TOps prefix) =>
        _codec.Encode(input, ops, ops.MapBuilder()).Build(prefix);
}
