using System.Collections.Concurrent;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Tags;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// A holder getter that caches element and tag results behind a shared lock.
/// Port of the Java 26.3 <c>net.minecraft.core.registries.ConcurrentHolderGetter</c>.
/// Missing lookups are cached as <c>null</c>, matching Java's cached empty
/// <c>Optional</c>.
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
        return _elementCache
            .GetOrAdd(
                elementId,
                id => new Lazy<Holder<T>.Reference?>(() =>
                {
                    lock (_lock)
                    {
                        return _original.Get(id);
                    }
                }))
            .Value;
    }

    public HolderSet<T>.Named? Get(TagKey<T> tagId)
    {
        ArgumentNullException.ThrowIfNull(tagId);
        return _tagCache
            .GetOrAdd(
                tagId,
                id => new Lazy<HolderSet<T>.Named?>(() =>
                {
                    lock (_lock)
                    {
                        return _original.Get(id);
                    }
                }))
            .Value;
    }

    public bool CanSerialize(HolderOwner<T> owner)
    {
        ArgumentNullException.ThrowIfNull(owner);
        return HolderOwnerExtensions.CanSerialize(_original, owner);
    }
}
