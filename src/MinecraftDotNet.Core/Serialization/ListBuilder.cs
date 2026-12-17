namespace MinecraftDotNet.Serialization;

/// <summary>
/// Builds a list value while encoding elements.
/// Subset of the Java <c>com.mojang.serialization.ListBuilder</c> used by
/// <see cref="DynamicOps{T}.ListBuilder"/> and <see cref="ListCodec{E}"/>.
/// </summary>
public abstract class ListBuilder<T>
{
    public abstract DataResult<T> Build(T prefix);

    public abstract ListBuilder<T> Add(DataResult<T> value);

    public sealed class Builder : ListBuilder<T>
    {
        private readonly DynamicOps<T> _ops;
        private DataResult<List<T>> _builder = DataResult<List<T>>.Success(new List<T>(), Lifecycle.Stable);

        public Builder(DynamicOps<T> ops) => _ops = ops;

        public override ListBuilder<T> Add(DataResult<T> value)
        {
            _builder = _builder.FlatMap(list =>
                value.Map(item =>
                {
                    list.Add(item);
                    return list;
                }));
            return this;
        }

        public override DataResult<T> Build(T prefix)
        {
            DataResult<T> result = _builder.FlatMap(list => _ops.MergeToList(prefix, list));
            _builder = DataResult<List<T>>.Success(new List<T>(), Lifecycle.Stable);
            return result;
        }
    }
}
