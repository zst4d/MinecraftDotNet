namespace MinecraftDotNet.Serialization;

/// <summary>Builds a map value while encoding a codec.</summary>
public abstract class RecordBuilder<T>
{
    public abstract DynamicOps<T> Ops { get; }

    public abstract RecordBuilder<T> Add(T key, T value);

    public abstract RecordBuilder<T> Add(T key, DataResult<T> value);

    public abstract RecordBuilder<T> Add(DataResult<T> key, DataResult<T> value);

    public abstract RecordBuilder<T> WithErrorsFrom<TValue>(DataResult<TValue> result);

    public abstract DataResult<T> Build(T prefix);

    public virtual DataResult<T> Build(DataResult<T> prefix) => prefix.FlatMap(Build);

    public virtual RecordBuilder<T> Add(string key, T value) => Add(Ops.CreateString(key), value);

    public virtual RecordBuilder<T> Add(string key, DataResult<T> value) => Add(Ops.CreateString(key), value);

    public virtual RecordBuilder<T> SetLifecycle(Lifecycle lifecycle) => this;

    public virtual RecordBuilder<T> MapError(Func<string, string> onError) => this;

    public abstract class AbstractBuilder<R> : RecordBuilder<T>
    {
        protected readonly DynamicOps<T> OpsValue;
        protected DataResult<R> Builder;

        protected AbstractBuilder(DynamicOps<T> ops)
        {
            OpsValue = ops;
            Builder = DataResult<R>.Success(InitBuilder());
        }

        public override DynamicOps<T> Ops => OpsValue;

        protected abstract R InitBuilder();

        protected abstract DataResult<T> Build(R builder, T prefix);

        public override DataResult<T> Build(T prefix)
        {
            DataResult<T> result = Builder.FlatMap(builder => Build(builder, prefix));
            Builder = DataResult<R>.Success(InitBuilder());
            return result;
        }

        public override RecordBuilder<T> WithErrorsFrom<TValue>(DataResult<TValue> result)
        {
            Builder = Builder.FlatMap(value => result.Map(_ => value));
            return this;
        }

        public override RecordBuilder<T> SetLifecycle(Lifecycle lifecycle)
        {
            Builder = Builder.SetLifecycle(lifecycle);
            return this;
        }

        public override RecordBuilder<T> MapError(Func<string, string> onError)
        {
            Builder = Builder.MapError(onError);
            return this;
        }
    }

    public abstract class AbstractStringBuilder<R> : AbstractBuilder<R>
    {
        protected AbstractStringBuilder(DynamicOps<T> ops) : base(ops)
        {
        }

        protected abstract R Append(string key, T value, R builder);

        public override RecordBuilder<T> Add(string key, T value)
        {
            Builder = Builder.Map(builder => Append(key, value, builder));
            return this;
        }

        public override RecordBuilder<T> Add(string key, DataResult<T> value)
        {
            Builder = Builder.FlatMap(builder =>
                value.Map(item => Append(key, item, builder)));
            return this;
        }

        public override RecordBuilder<T> Add(T key, T value)
        {
            Builder = Ops.GetStringValue(key).FlatMap(text =>
            {
                Add(text, value);
                return Builder;
            });
            return this;
        }

        public override RecordBuilder<T> Add(T key, DataResult<T> value)
        {
            Builder = Ops.GetStringValue(key).FlatMap(text =>
            {
                Add(text, value);
                return Builder;
            });
            return this;
        }

        public override RecordBuilder<T> Add(DataResult<T> key, DataResult<T> value)
        {
            Builder = key.FlatMap(textKey =>
                Ops.GetStringValue(textKey).FlatMap(text =>
                {
                    Add(text, value);
                    return Builder;
                }));
            return this;
        }
    }

    public abstract class AbstractUniversalBuilder<R> : AbstractBuilder<R>
    {
        protected AbstractUniversalBuilder(DynamicOps<T> ops) : base(ops)
        {
        }

        protected abstract R Append(T key, T value, R builder);

        public override RecordBuilder<T> Add(T key, T value)
        {
            Builder = Builder.Map(builder => Append(key, value, builder));
            return this;
        }

        public override RecordBuilder<T> Add(T key, DataResult<T> value)
        {
            Builder = Builder.FlatMap(builder =>
                value.Map(item => Append(key, item, builder)));
            return this;
        }

        public override RecordBuilder<T> Add(DataResult<T> key, DataResult<T> value)
        {
            Builder = Builder.FlatMap(builder =>
                key.FlatMap(keyValue =>
                    value.Map(valueValue => Append(keyValue, valueValue, builder))));
            return this;
        }
    }
}

public sealed class MapRecordBuilder<T> : RecordBuilder<T>.AbstractUniversalBuilder<List<Pair<T, T>>>
{
    public MapRecordBuilder(DynamicOps<T> ops) : base(ops)
    {
    }

    protected override List<Pair<T, T>> InitBuilder() => new();

    protected override List<Pair<T, T>> Append(T key, T value, List<Pair<T, T>> builder)
    {
        builder.Add(Pair<T, T>.Of(key, value));
        return builder;
    }

    protected override DataResult<T> Build(List<Pair<T, T>> builder, T prefix) =>
        Ops.MergeToMap(prefix, builder);
}
