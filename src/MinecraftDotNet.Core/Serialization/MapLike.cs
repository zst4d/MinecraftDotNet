namespace MinecraftDotNet.Serialization;

/// <summary>A read-only view of a map used by codecs.</summary>
public abstract class MapLike<T>
{
    public abstract T? Get(T key);

    public abstract T? Get(string key);

    public abstract IEnumerable<Pair<T, T>> Entries();

    public static MapLike<T> Empty() => new EmptyMapLike<T>();

    public static MapLike<T> ForMap(IEnumerable<Pair<T, T>> entries, DynamicOps<T> ops) =>
        new ListMapLike<T>(entries.ToList(), ops);

    private sealed class EmptyMapLike<TValue> : MapLike<TValue>
    {
        public override TValue? Get(TValue key) => default;

        public override TValue? Get(string key) => default;

        public override IEnumerable<Pair<TValue, TValue>> Entries() => Array.Empty<Pair<TValue, TValue>>();
    }

    private sealed class ListMapLike<TValue> : MapLike<TValue>
    {
        private readonly List<Pair<TValue, TValue>> _entries;
        private readonly DynamicOps<TValue> _ops;

        public ListMapLike(List<Pair<TValue, TValue>> entries, DynamicOps<TValue> ops)
        {
            _entries = entries;
            _ops = ops;
        }

        public override TValue? Get(TValue key)
        {
            foreach (Pair<TValue, TValue> entry in _entries)
            {
                if (EqualityComparer<TValue>.Default.Equals(entry.First, key))
                {
                    return entry.Second;
                }
            }

            return default;
        }

        public override TValue? Get(string key) => Get(_ops.CreateString(key));

        public override IEnumerable<Pair<TValue, TValue>> Entries() => _entries;
    }
}
