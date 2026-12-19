using System.Collections.Concurrent;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// A holder getter that caches element and tag results behind a shared lock.
/// Port of the Java 26.3 <c>net.minecraft.core.registries.ConcurrentHolderGetter</c>.
/// Missing lookups are cached as <c>null</c>, matching Java's cached empty
/// <c>Optional</c>. A lookup that throws is not cached and is retried on the
/// next call, matching Java <c>ConcurrentHashMap.computeIfAbsent</c>.
/// </summary>
public class ConcurrentHolderGetter<T> : HolderGetter<T>
    where T : class
{
    private readonly object _lock;
    private readonly HolderGetter<T> _original;
    private readonly ConcurrentDictionary<ResourceKey<T>, Lazy<Holder<T>.Reference?>> _elementCache = new();
    private readonly ConcurrentDictionary<TagKey<T>, Lazy<HolderSet<T>.Named?>> _tagCache = new();

    public ConcurrentHolderGetter(object @lock, HolderGetter<T> original)
    {
        ArgumentNullException.ThrowIfNull(@lock);
        ArgumentNullException.ThrowIfNull(original);
        _lock = @lock;
        _original = original;
    }

    public Holder<T>.Reference? Get(ResourceKey<T> elementId)
    {
        ArgumentNullException.ThrowIfNull(elementId);
        return GetCached(_elementCache, elementId, id => _original.Get(id));
    }

    public HolderSet<T>.Named? Get(TagKey<T> tagId)
    {
        ArgumentNullException.ThrowIfNull(tagId);
        return GetCached(_tagCache, tagId, id => _original.Get(id));
    }

    private TValue? GetCached<TKey, TValue>(
        ConcurrentDictionary<TKey, Lazy<TValue?>> cache,
        TKey key,
        Func<TKey, TValue?> loader)
        where TKey : notnull
        where TValue : class
    {
        Lazy<TValue?> lazy = cache.GetOrAdd(
            key,
            id => new Lazy<TValue?>(() =>
            {
                lock (_lock)
                {
                    return loader(id);
                }
            }));
        try
        {
            return lazy.Value;
        }
        catch
        {
            ((ICollection<KeyValuePair<TKey, Lazy<TValue?>>>)cache)
                .Remove(new KeyValuePair<TKey, Lazy<TValue?>>(key, lazy));
            throw;
        }
    }

    public bool CanSerialize(HolderOwner<T> owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return HolderOwnerExtensions.CanSerialize(_original, owner);
    }
}
