namespace MinecraftDotNet.Serialization;

/// <summary>
/// Codec for a list with element count bounds.
/// Port of the Java <c>com.mojang.serialization.codecs.ListCodec</c>.
/// </summary>
public sealed class ListCodec<E> : Codec<List<E>>
{
    private readonly Codec<E> _elementCodec;
    private readonly int _minSize;
    private readonly int _maxSize;

    public ListCodec(Codec<E> elementCodec, int minSize, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(elementCodec);
        _elementCodec = elementCodec;
        _minSize = minSize;
        _maxSize = maxSize;
    }

    private DataResult<R> CreateTooShortError<R>(int size) =>
        DataResult<R>.Error(() => $"List is too short: {size}, expected range [{_minSize}-{_maxSize}]");

    private DataResult<R> CreateTooLongError<R>(int size) =>
        DataResult<R>.Error(() => $"List is too long: {size}, expected range [{_minSize}-{_maxSize}]");

    public override DataResult<TOps> Encode<TOps>(List<E> input, DynamicOps<TOps> ops, TOps prefix)
    {
        if (input.Count < _minSize)
        {
            return CreateTooShortError<TOps>(input.Count);
        }

        if (input.Count > _maxSize)
        {
            return CreateTooLongError<TOps>(input.Count);
        }

        ListBuilder<TOps> builder = ops.ListBuilder();
        foreach (E element in input)
        {
            builder.Add(_elementCodec.EncodeStart(ops, element));
        }

        return builder.Build(prefix);
    }

    public override DataResult<Pair<List<E>, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
    {
        return ops.GetList(input).SetLifecycle(Lifecycle.Stable).FlatMap(consumer =>
        {
            var decoder = new DecoderState<TOps>(this, ops);
            consumer(decoder.Accept);
            return decoder.Build();
        });
    }

    private sealed class DecoderState<TOps>
    {
        private readonly ListCodec<E> _codec;
        private readonly DynamicOps<TOps> _ops;
        private readonly List<E> _elements = new();
        private readonly List<TOps> _failed = new();
        private DataResult<bool> _result = DataResult<bool>.Success(true, Lifecycle.Stable);
        private int _totalCount;

        public DecoderState(ListCodec<E> codec, DynamicOps<TOps> ops)
        {
            _codec = codec;
            _ops = ops;
        }

        public void Accept(TOps value)
        {
            _totalCount++;
            if (_elements.Count >= _codec._maxSize)
            {
                _failed.Add(value);
                return;
            }

            DataResult<Pair<E, TOps>> elementResult = _codec._elementCodec.Decode(_ops, value);
            if (!elementResult.IsSuccess)
            {
                _failed.Add(value);
            }

            if (elementResult.HasResultOrPartial)
            {
                _elements.Add(elementResult.ResultOrPartial()!.First);
            }

            _result = _result.Apply2stable((accumulated, _) => accumulated, elementResult);
        }

        public DataResult<Pair<List<E>, TOps>> Build()
        {
            if (_elements.Count < _codec._minSize)
            {
                return _codec.CreateTooShortError<Pair<List<E>, TOps>>(_elements.Count);
            }

            TOps errors = _ops.CreateList(_failed);
            var pair = Pair<List<E>, TOps>.Of(new List<E>(_elements), errors);
            if (_totalCount > _codec._maxSize)
            {
                _result = _codec.CreateTooLongError<bool>(_totalCount);
            }

            return _result.Map(_ => pair).SetPartial(pair);
        }
    }
}
