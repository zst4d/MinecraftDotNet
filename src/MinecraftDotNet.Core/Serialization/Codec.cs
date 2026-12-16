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

    public virtual Codec<S> ComapFlatMap<S>(Func<T, DataResult<S>> to, Func<S, T> from) =>
        new ComapFlatMapCodec<T, S>(this, to, from);

    public virtual Codec<S> Xmap<S>(Func<T, S> to, Func<S, T> from) =>
        new XmapCodec<T, S>(this, to, from);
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

internal sealed class XmapCodec<A, S> : Codec<S>
{
    private readonly Codec<A> _inner;
    private readonly Func<A, S> _to;
    private readonly Func<S, A> _from;

    public XmapCodec(Codec<A> inner, Func<A, S> to, Func<S, A> from)
    {
        _inner = inner;
        _to = to;
        _from = from;
    }

    public override DataResult<Pair<S, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        _inner.Decode(ops, input).Map(pair => pair.MapFirst(_to));

    public override DataResult<TOps> Encode<TOps>(S input, DynamicOps<TOps> ops, TOps prefix) =>
        _inner.Encode(_from(input), ops, prefix);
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
        ops.GetNumberValue(input).Map(value => Pair<float, TOps>.Of((float)Convert.ToDouble(value), input));

    public override DataResult<TOps> Encode<TOps>(float input, DynamicOps<TOps> ops, TOps prefix) =>
        DataResult<TOps>.Success(ops.CreateFloat(input));
}

internal sealed class DoubleCodec : Codec<double>
{
    public override DataResult<Pair<double, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input) =>
        ops.GetNumberValue(input).Map(value => Pair<double, TOps>.Of(Convert.ToDouble(value), input));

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
