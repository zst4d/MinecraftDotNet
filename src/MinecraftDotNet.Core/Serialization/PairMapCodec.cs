namespace MinecraftDotNet.Serialization;

/// <summary>
/// Map codec that decodes two map codecs from the same input.
/// Port of the Java <c>com.mojang.serialization.codecs.PairMapCodec</c>.
/// </summary>
internal sealed class PairMapCodec<F, S> : MapCodec<Pair<F, S>>
{
    private readonly MapCodec<F> _first;
    private readonly MapCodec<S> _second;

    public PairMapCodec(MapCodec<F> first, MapCodec<S> second)
    {
        _first = first;
        _second = second;
    }

    public override DataResult<Pair<F, S>> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
        _first.Decode(ops, input).FlatMap(p1 =>
            _second.Decode(ops, input).Map(p2 => Pair<F, S>.Of(p1, p2)));

    public override RecordBuilder<TOps> Encode<TOps>(Pair<F, S> input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix) =>
        _first.Encode(input.First, ops, _second.Encode(input.Second, ops, prefix));

    public override string ToString() => "PairMapCodec[" + _first + ", " + _second + "]";
}
