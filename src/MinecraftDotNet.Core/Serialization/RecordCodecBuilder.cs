namespace MinecraftDotNet.Serialization;

/// <summary>
/// Builds record codecs from named fields. Minimal C# port of the
/// DataFixerUpper <c>RecordCodecBuilder</c> with arities 1 to 4.
/// </summary>
public static class RecordCodecBuilder
{
    public static Codec<TOwner> Create<TOwner>(Func<Instance<TOwner>, MapCodec<TOwner>> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder(new Instance<TOwner>()).Codec();
    }

    /// <summary>Java <c>RecordCodecBuilder.mapCodec</c>: returns the map codec directly.</summary>
    public static MapCodec<TOwner> MapCodec<TOwner>(Func<Instance<TOwner>, MapCodec<TOwner>> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder(new Instance<TOwner>());
    }

    public sealed class Instance<TOwner>
    {
        public RecordField<TOwner, TValue> Field<TValue>(
            string name,
            Codec<TValue> codec,
            Func<TOwner, TValue> getter)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(codec);
            ArgumentNullException.ThrowIfNull(getter);
            return new RecordField<TOwner, TValue>(codec.FieldOf(name), getter);
        }

        public RecordField<TOwner, TValue> Field<TValue>(
            MapCodec<TValue> codec,
            Func<TOwner, TValue> getter)
        {
            ArgumentNullException.ThrowIfNull(codec);
            ArgumentNullException.ThrowIfNull(getter);
            return new RecordField<TOwner, TValue>(codec, getter);
        }

        public RecordField<TOwner, TValue> OptionalField<TValue>(
            string name,
            Codec<TValue> codec,
            TValue defaultValue,
            Func<TOwner, TValue> getter)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(codec);
            ArgumentNullException.ThrowIfNull(getter);
            return new RecordField<TOwner, TValue>(
                codec.OptionalFieldOf(name, defaultValue),
                getter);
        }

        public RecordField<TOwner, TValue> OptionalField<TValue>(
            MapCodec<TValue> codec,
            Func<TOwner, TValue> getter)
        {
            ArgumentNullException.ThrowIfNull(codec);
            ArgumentNullException.ThrowIfNull(getter);
            return new RecordField<TOwner, TValue>(codec, getter);
        }

        public Group1<TOwner, T1> Group<T1>(RecordField<TOwner, T1> field1) =>
            new(field1);

        public Group2<TOwner, T1, T2> Group<T1, T2>(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2) =>
            new(field1, field2);

        public Group3<TOwner, T1, T2, T3> Group<T1, T2, T3>(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3) =>
            new(field1, field2, field3);

        public Group4<TOwner, T1, T2, T3, T4> Group<T1, T2, T3, T4>(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3,
            RecordField<TOwner, T4> field4) =>
            new(field1, field2, field3, field4);
    }

    public sealed class RecordField<TOwner, TValue>
    {
        internal RecordField(MapCodec<TValue> mapCodec, Func<TOwner, TValue> getter)
        {
            MapCodec = mapCodec;
            Getter = getter;
        }

        public MapCodec<TValue> MapCodec { get; }

        public Func<TOwner, TValue> Getter { get; }
    }

    public sealed class Group1<TOwner, T1>
    {
        private readonly RecordField<TOwner, T1> _field1;

        internal Group1(RecordField<TOwner, T1> field1) => _field1 = field1;

        public MapCodec<TOwner> Apply(Func<T1, TOwner> constructor) =>
            new RecordMapCodec1<TOwner, T1>(_field1, constructor);
    }

    public sealed class Group2<TOwner, T1, T2>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;

        internal Group2(RecordField<TOwner, T1> field1, RecordField<TOwner, T2> field2)
        {
            _field1 = field1;
            _field2 = field2;
        }

        public MapCodec<TOwner> Apply(Func<T1, T2, TOwner> constructor) =>
            new RecordMapCodec2<TOwner, T1, T2>(_field1, _field2, constructor);
    }

    public sealed class Group3<TOwner, T1, T2, T3>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;
        private readonly RecordField<TOwner, T3> _field3;

        internal Group3(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3)
        {
            _field1 = field1;
            _field2 = field2;
            _field3 = field3;
        }

        public MapCodec<TOwner> Apply(Func<T1, T2, T3, TOwner> constructor) =>
            new RecordMapCodec3<TOwner, T1, T2, T3>(_field1, _field2, _field3, constructor);
    }

    public sealed class Group4<TOwner, T1, T2, T3, T4>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;
        private readonly RecordField<TOwner, T3> _field3;
        private readonly RecordField<TOwner, T4> _field4;

        internal Group4(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3,
            RecordField<TOwner, T4> field4)
        {
            _field1 = field1;
            _field2 = field2;
            _field3 = field3;
            _field4 = field4;
        }

        public MapCodec<TOwner> Apply(Func<T1, T2, T3, T4, TOwner> constructor) =>
            new RecordMapCodec4<TOwner, T1, T2, T3, T4>(
                _field1,
                _field2,
                _field3,
                _field4,
                constructor);
    }

    private sealed class RecordMapCodec1<TOwner, T1> : MapCodec<TOwner>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly Func<T1, TOwner> _constructor;

        public RecordMapCodec1(RecordField<TOwner, T1> field1, Func<T1, TOwner> constructor)
        {
            _field1 = field1;
            _constructor = constructor;
        }

        public override DataResult<TOwner> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input) =>
            _field1.MapCodec.Decode(ops, input).Map(_constructor);

        public override RecordBuilder<TOps> Encode<TOps>(
            TOwner input,
            DynamicOps<TOps> ops,
            RecordBuilder<TOps> prefix) =>
            _field1.MapCodec.Encode(_field1.Getter(input), ops, prefix);
    }

    private sealed class RecordMapCodec2<TOwner, T1, T2> : MapCodec<TOwner>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;
        private readonly Func<T1, T2, TOwner> _constructor;

        public RecordMapCodec2(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            Func<T1, T2, TOwner> constructor)
        {
            _field1 = field1;
            _field2 = field2;
            _constructor = constructor;
        }

        public override DataResult<TOwner> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
        {
            DataResult<T1> first = _field1.MapCodec.Decode(ops, input);
            DataResult<T2> second = _field2.MapCodec.Decode(ops, input);
            return first.Apply2stable((v1, v2) => _constructor(v1, v2), second);
        }

        public override RecordBuilder<TOps> Encode<TOps>(
            TOwner input,
            DynamicOps<TOps> ops,
            RecordBuilder<TOps> prefix) =>
            _field2.MapCodec.Encode(
                _field2.Getter(input),
                ops,
                _field1.MapCodec.Encode(_field1.Getter(input), ops, prefix));
    }

    private sealed class RecordMapCodec3<TOwner, T1, T2, T3> : MapCodec<TOwner>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;
        private readonly RecordField<TOwner, T3> _field3;
        private readonly Func<T1, T2, T3, TOwner> _constructor;

        public RecordMapCodec3(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3,
            Func<T1, T2, T3, TOwner> constructor)
        {
            _field1 = field1;
            _field2 = field2;
            _field3 = field3;
            _constructor = constructor;
        }

        public override DataResult<TOwner> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
        {
            DataResult<T1> first = _field1.MapCodec.Decode(ops, input);
            DataResult<T2> second = _field2.MapCodec.Decode(ops, input);
            DataResult<T3> third = _field3.MapCodec.Decode(ops, input);
            return first
                .Apply2stable((v1, v2) => (v1, v2), second)
                .Apply2stable((pair, v3) => _constructor(pair.Item1, pair.Item2, v3), third);
        }

        public override RecordBuilder<TOps> Encode<TOps>(
            TOwner input,
            DynamicOps<TOps> ops,
            RecordBuilder<TOps> prefix) =>
            _field3.MapCodec.Encode(
                _field3.Getter(input),
                ops,
                _field2.MapCodec.Encode(
                    _field2.Getter(input),
                    ops,
                    _field1.MapCodec.Encode(_field1.Getter(input), ops, prefix)));
    }

    private sealed class RecordMapCodec4<TOwner, T1, T2, T3, T4> : MapCodec<TOwner>
    {
        private readonly RecordField<TOwner, T1> _field1;
        private readonly RecordField<TOwner, T2> _field2;
        private readonly RecordField<TOwner, T3> _field3;
        private readonly RecordField<TOwner, T4> _field4;
        private readonly Func<T1, T2, T3, T4, TOwner> _constructor;

        public RecordMapCodec4(
            RecordField<TOwner, T1> field1,
            RecordField<TOwner, T2> field2,
            RecordField<TOwner, T3> field3,
            RecordField<TOwner, T4> field4,
            Func<T1, T2, T3, T4, TOwner> constructor)
        {
            _field1 = field1;
            _field2 = field2;
            _field3 = field3;
            _field4 = field4;
            _constructor = constructor;
        }

        public override DataResult<TOwner> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
        {
            DataResult<T1> first = _field1.MapCodec.Decode(ops, input);
            DataResult<T2> second = _field2.MapCodec.Decode(ops, input);
            DataResult<T3> third = _field3.MapCodec.Decode(ops, input);
            DataResult<T4> fourth = _field4.MapCodec.Decode(ops, input);
            return first
                .Apply2stable((v1, v2) => (v1, v2), second)
                .Apply2stable((pair, v3) => (pair.Item1, pair.Item2, v3), third)
                .Apply2stable(
                    (triple, v4) => _constructor(triple.Item1, triple.Item2, triple.Item3, v4),
                    fourth);
        }

        public override RecordBuilder<TOps> Encode<TOps>(
            TOwner input,
            DynamicOps<TOps> ops,
            RecordBuilder<TOps> prefix) =>
            _field4.MapCodec.Encode(
                _field4.Getter(input),
                ops,
                _field3.MapCodec.Encode(
                    _field3.Getter(input),
                    ops,
                    _field2.MapCodec.Encode(
                        _field2.Getter(input),
                        ops,
                        _field1.MapCodec.Encode(_field1.Getter(input), ops, prefix))));
    }
}
