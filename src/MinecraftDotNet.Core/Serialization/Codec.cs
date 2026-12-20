using MinecraftDotNet.Nbt;

namespace MinecraftDotNet.Serialization;

/// <summary>A codec that can decode and encode values.</summary>
public abstract class Codec<T>
{
    public abstract DataResult<Pair<T, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input);

    public abstract DataResult<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, TOps prefix);

    public DataResult<TOps> EncodeStart<TOps>(DynamicOps<TOps> ops, T input) =>
        Encode(input, ops, ops.Empty());

    public DataResult<T> Parse<TOps>(DynamicOps<TOps> ops, TOps input) =>
        Decode(ops, input).Map(pair => pair.First);

    public virtual MapCodec<T> FieldOf(string name) => new FieldCodec<T>(name, this);

    /// <summary>
    /// Java DFU <c>Codec.dispatch</c>: selects a map codec by a type field
    /// (named <paramref name="typeKey"/> in the encoded map).
    /// </summary>
    public virtual Codec<E> Dispatch<E>(string typeKey, Func<E, T> type, Func<T, MapCodec<E>> codec)
    {
        ArgumentNullException.ThrowIfNull(typeKey);
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(codec);
        return FieldOf(typeKey).Dispatch(type, codec);
    }

    public virtual Codec<S> Xmap<S>(Func<T, S> to, Func<S, T> from)
    {
        ArgumentNullException.ThrowIfNull(to);
        ArgumentNullException.ThrowIfNull(from);
        return FlatXmap(value => DataResult<S>.Success(to(value)), value => DataResult<T>.Success(from(value)));
    }

    public virtual Codec<T> MapResult(IResultFunction<T> function)
    {
        ArgumentNullException.ThrowIfNull(function);
        return new MapResultCodec<T>(this, function);
    }

    /// <summary>Java DFU <c>Codec.stable()</c>: marks both decode and encode results stable.</summary>
    public virtual Codec<T> Stable() => MapResult(StableResultFunction<T>.Instance);

    public virtual Codec<S> ComapFlatMap<S>(Func<T, DataResult<S>> to, Func<S, T> from) =>
        new ComapFlatMapCodec<T, S>(this, to, from);

    public virtual Codec<S> FlatComapMap<S>(Func<T, S> to, Func<S, DataResult<T>> from) =>
        new FlatComapMapCodec<T, S>(this, to, from);

    public virtual Codec<S> FlatXmap<S>(Func<T, DataResult<S>> to, Func<S, DataResult<T>> from) =>
        new FlatXmapCodec<T, S>(this, to, from);

    public virtual Codec<T> Validate(Func<T, DataResult<T>> checker) =>
        FlatXmap(checker, checker);

    public virtual Codec<List<T>> ListOf() => Codec.List(this);

    public virtual MapCodec<Optional<T>> OptionalFieldOf(string name) =>
        Codec.OptionalField(name, this, false);

    public virtual MapCodec<T> OptionalFieldOf(string name, T defaultValue) =>
        OptionalFieldOf(name, defaultValue, false);

    public virtual MapCodec<Optional<T>> LenientOptionalFieldOf(string name) =>
        Codec.OptionalField(name, this, true);

    public virtual MapCodec<T> LenientOptionalFieldOf(string name, T defaultValue) =>
        OptionalFieldOf(name, defaultValue, true);

    private MapCodec<T> OptionalFieldOf(string name, T defaultValue, bool lenient) =>
        Codec.OptionalField(name, this, lenient).Xmap(
            optional => optional.OrElse(defaultValue),
            value => EqualityComparer<T>.Default.Equals(value, defaultValue)
                ? Optional<T>.Empty
                : Optional<T>.Of(value));
}

/// <summary>
/// Transforms a codec's encode and decode results.
/// Port of the DataFixerUpper <c>Codec.ResultFunction</c>.
/// </summary>
public interface IResultFunction<T>
{
    DataResult<Pair<T, TOps>> Apply<TOps>(DynamicOps<TOps> ops, TOps input, DataResult<Pair<T, TOps>> result);

    DataResult<TOps> CoApply<TOps>(DynamicOps<TOps> ops, T input, DataResult<TOps> result);
}

internal sealed class MapResultCodec<T> : Codec<T>
{
    private readonly Codec<T> _inner;
    private readonly IResultFunction<T> _function;

    public MapResultCodec(Codec<T> inner, IResultFunction<T> function)
    {
        _inner = inner;
        _function = function;
    }

    public override DataResult<Pair<T, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _function.Apply(ops, input, _inner.Decode(ops, input));

    public override DataResult<TOps> Encode<TOps>(T input, DynamicOps<TOps> ops, TOps prefix) =>
        _function.CoApply(ops, input, _inner.Encode(input, ops, prefix));
}

internal sealed class StableResultFunction<T> : IResultFunction<T>
{
    public static readonly StableResultFunction<T> Instance = new();

    public DataResult<Pair<T, TOps>> Apply<TOps>(DynamicOps<TOps> ops, TOps input, DataResult<Pair<T, TOps>> result) =>
        result.SetLifecycle(Lifecycle.Stable);

    public DataResult<TOps> CoApply<TOps>(DynamicOps<TOps> ops, T input, DataResult<TOps> result) =>
        result.SetLifecycle(Lifecycle.Stable);
}

/// <summary>Static codec helpers and common codecs.</summary>
public static class Codec
{
    public static readonly Codec<Dynamic<Tag>> Passthrough = new PassthroughCodec();

    public static readonly Codec<bool> Bool = new BoolCodec();

    public static readonly Codec<sbyte> Byte = new SByteCodec();

    public static readonly Codec<short> Short = new ShortCodec();

    public static readonly Codec<int> Int = new IntCodec();

    public static readonly Codec<long> Long = new LongCodec();

    public static readonly Codec<float> Float = new FloatCodec();

    public static readonly Codec<double> Double = new DoubleCodec();

    public static readonly Codec<string> String = new StringCodec();

    /// <summary>
    /// Java DFU <c>Codec.lazyInitialized</c>: defers creating the delegate codec
    /// until first use and caches it.
    /// </summary>
    public static Codec<T> LazyInitialized<T>(Func<Codec<T>> supplier)
    {
        ArgumentNullException.ThrowIfNull(supplier);
        return new LazyInitializedCodec<T>(supplier);
    }

    /// <summary>
    /// Java DFU <c>Codec.dispatchedMap</c>: a map whose keys select the value
    /// codec for each entry.
    /// </summary>
    public static Codec<Dictionary<K, V>> DispatchedMap<K, V>(Codec<K> keyCodec, Func<K, Codec<V>> valueCodec)
        where K : notnull
    {
        ArgumentNullException.ThrowIfNull(keyCodec);
        ArgumentNullException.ThrowIfNull(valueCodec);
        return new DispatchedMapCodec<K, V>(keyCodec, valueCodec);
    }

    public static Codec<List<T>> List<T>(Codec<T> elementCodec) =>
        new ListCodec<T>(elementCodec, 0, int.MaxValue);

    public static Codec<List<T>> List<T>(Codec<T> elementCodec, int minSize, int maxSize) =>
        new ListCodec<T>(elementCodec, minSize, maxSize);

    public static MapCodec<Optional<T>> OptionalField<T>(string name, Codec<T> elementCodec, bool lenient) =>
        new OptionalFieldCodec<T>(name, elementCodec, lenient);

    /// <summary>
    /// Java DFU <c>Codec.mapPair</c>: decodes two map codecs from the same map,
    /// then combines them; encoding writes the second codec before the first.
    /// </summary>
    public static MapCodec<Pair<F, S>> MapPair<F, S>(MapCodec<F> first, MapCodec<S> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return new PairMapCodec<F, S>(first, second);
    }

    /// <summary>
    /// Java DFU <c>Codec.either</c>: decode with the left codec, then the right
    /// codec; encode according to the value branch.
    /// </summary>
    public static Codec<Either<L, R>> Either<L, R>(Codec<L> left, Codec<R> right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);
        return new EitherCodec<L, R>(left, right);
    }

    /// <summary>
    /// Codec for a value named by a string, using the two directions of a string
    /// mapping. Port of the DataFixerUpper <c>Codec.stringResolver</c>.
    /// </summary>
    public static Codec<E> StringResolver<E>(Func<E, string?> toString, Func<string, E?> fromString)
        where E : class
    {
        ArgumentNullException.ThrowIfNull(toString);
        ArgumentNullException.ThrowIfNull(fromString);
        return String.FlatXmap(
            name => fromString(name) is { } value
                ? DataResult<E>.Success(value)
                : DataResult<E>.Error(() => "Unknown element name: " + name),
            value => toString(value) is { } name
                ? DataResult<string>.Success(name)
                : DataResult<string>.Error(() => "Element with unknown name: " + value));
    }
}

internal sealed class PassthroughCodec : Codec<Dynamic<Tag>>
{
    public override DataResult<Pair<Dynamic<Tag>, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
    {
        Dynamic<Tag> value = new Dynamic<Tag>(NbtOps.Instance, ops.ConvertTo(NbtOps.Instance, input));
        return DataResult<Pair<Dynamic<Tag>, TOps>>.Success(Pair<Dynamic<Tag>, TOps>.Of(value, ops.Empty()));
    }

    public override DataResult<TOps> Encode<TOps>(Dynamic<Tag> input, DynamicOps<TOps> ops, TOps prefix)
    {
        if (ReferenceEquals(input.Value, input.Ops.Empty()))
        {
            return DataResult<TOps>.Success(prefix);
        }

        TOps casted = Dynamic<Tag>.Convert(input.Ops, ops, input.Value);
        if (Equals(prefix, ops.Empty()))
        {
            return DataResult<TOps>.Success(casted);
        }

        DataResult<TOps> toMap = ops.GetMap(casted).FlatMap(map => ops.MergeToMap(prefix, map));
        if (toMap.Result() is { } mapResult)
        {
            return DataResult<TOps>.Success(mapResult);
        }

        DataResult<TOps> toList = ops.GetStream(casted).FlatMap(stream => ops.MergeToList(prefix, stream.ToList()));
        if (toList.Result() is { } listResult)
        {
            return DataResult<TOps>.Success(listResult);
        }

        return DataResult<TOps>.Error(() => $"Don't know how to merge {prefix} and {casted}", prefix);
    }
}

internal sealed class ComapFlatMapCodec<A, S> : Codec<S>
{
    private readonly Codec<A> _inner;
    private readonly Func<A, DataResult<S>> _to;
    private readonly Func<S, A> _from;

    public ComapFlatMapCodec(Codec<A> inner, Func<A, DataResult<S>> to, Func<S, A> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<Pair<S, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _inner.Decode(ops, input).FlatMap(pair =>
            _to(pair.First).Map(value => Pair<S, TOps>.Of(value, pair.Second)));

    public override DataResult<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, TOps prefix) =>
        _inner.Encode(_from(input), ops, prefix);
}

internal sealed class FlatComapMapCodec<A, S> : Codec<S>
{
    private readonly Codec<A> _inner;
    private readonly Func<A, S> _to;
    private readonly Func<S, DataResult<A>> _from;

    public FlatComapMapCodec(Codec<A> inner, Func<A, S> to, Func<S, DataResult<A>> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<Pair<S, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _inner.Decode(ops, input).Map(pair => Pair<S, TOps>.Of(_to(pair.First), pair.Second));

    public override DataResult<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, TOps prefix) =>
        _from(input).FlatMap(value => _inner.Encode(value, ops, prefix));
}

internal sealed class FlatXmapCodec<A, S> : Codec<S>
{
    private readonly Codec<A> _inner;
    private readonly Func<A, DataResult<S>> _to;
    private readonly Func<S, DataResult<A>> _from;

    public FlatXmapCodec(Codec<A> inner, Func<A, DataResult<S>> to, Func<S, DataResult<A>> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<Pair<S, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _inner.Decode(ops, input).FlatMap(pair =>
            _to(pair.First).Map(value => Pair<S, TOps>.Of(value, pair.Second)));

    public override DataResult<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, TOps prefix) =>
        _from(input).FlatMap(value => _inner.Encode(value, ops, prefix));
}

internal sealed class BoolCodec : Codec<bool>
{
    public override DataResult<Pair<bool, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetBooleanValue(input).Map(value => Pair<bool, TOps>.Of(value, input));

    public override DataResult<TOps> Encode<TOps>(bool input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateBoolean(input));
}

internal sealed class SByteCodec : Codec<sbyte>
{
    public override DataResult<Pair<sbyte, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<sbyte, TOps>.Of(Numeric.ToSByte(value), input));

    public override DataResult<TOps> Encode<TOps>(sbyte input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateByte(input));
}

internal sealed class ShortCodec : Codec<short>
{
    public override DataResult<Pair<short, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<short, TOps>.Of((short)Numeric.ToInt32(value), input));

    public override DataResult<TOps> Encode<TOps>(short input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateShort(input));
}

internal sealed class IntCodec : Codec<int>
{
    public override DataResult<Pair<int, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<int, TOps>.Of(Numeric.ToInt32(value), input));

    public override DataResult<TOps> Encode<TOps>(int input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateInt(input));
}

internal sealed class LongCodec : Codec<long>
{
    public override DataResult<Pair<long, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<long, TOps>.Of(Numeric.ToInt64(value), input));

    public override DataResult<TOps> Encode<TOps>(long input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateLong(input));
}

internal sealed class FloatCodec : Codec<float>
{
    public override DataResult<Pair<float, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<float, TOps>.Of(Numeric.ToSingle(value), input));

    public override DataResult<TOps> Encode<TOps>(float input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateFloat(input));
}

internal sealed class DoubleCodec : Codec<double>
{
    public override DataResult<Pair<double, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<double, TOps>.Of(Numeric.ToDouble(value), input));

    public override DataResult<TOps> Encode<TOps>(double input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateDouble(input));
}

internal sealed class StringCodec : Codec<string>
{
    public override DataResult<Pair<string, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetStringValue(input).Map(value => Pair<string, TOps>.Of(value, input));

    public override DataResult<TOps> Encode<TOps>(string input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateString(input));
}
