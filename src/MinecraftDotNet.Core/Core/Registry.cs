using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>
/// A named collection of values with numeric ids and resource keys.
/// Partial port of the Java 26.3 <c>net.minecraft.core.Registry</c> and
/// <c>IdMap</c>: registration lookups, ids, keys, size, lifecycle and freezing.
/// </summary>
/// <remarks>
/// Java <c>Optional</c> results are mapped to nullable results.
/// Not ported yet: holders, tags, codecs, random lookup, intrusive holders,
/// component lookup, tag reload, registration lookups and synchronization.
/// See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public interface Registry<T> : IEnumerable<T>
    where T : class
{
    /// <summary>Java <c>key()</c>: the key that names this registry.</summary>
    ResourceKey<Registry<T>> Key();

    /// <summary>Java <c>getId(T)</c>: returns -1 when the value is not registered.</summary>
    int GetId(T? thing);

    /// <summary>Java <c>byId(int)</c>: returns <c>null</c> when the id is out of range.</summary>
    T? ById(int id);

    /// <summary>Java <c>getValue(ResourceKey)</c>.</summary>
    T? GetValue(ResourceKey<T>? key);

    /// <summary>Java <c>getValue(Identifier)</c>.</summary>
    T? GetValue(Identifier? key);

    /// <summary>Java <c>getKey(T)</c>: the value's identifier, or <c>null</c>.</summary>
    Identifier? GetKey(T thing);

    /// <summary>Java <c>getResourceKey(T)</c>.</summary>
    ResourceKey<T>? GetResourceKey(T thing);

    /// <summary>Java <c>getValueOrThrow(ResourceKey)</c>.</summary>
    T GetValueOrThrow(ResourceKey<T> key);

    /// <summary>Java <c>size()</c>.</summary>
    int Size();

    /// <summary>Java <c>isEmpty()</c>.</summary>
    bool IsEmpty();

    /// <summary>Java <c>containsKey(Identifier)</c>.</summary>
    bool ContainsKey(Identifier key);

    /// <summary>Java <c>containsKey(ResourceKey)</c>.</summary>
    bool ContainsKey(ResourceKey<T> key);

    /// <summary>Java <c>keySet()</c>: a read-only live view of value identifiers.</summary>
    IReadOnlySet<Identifier> KeySet();

    /// <summary>Java <c>registryKeySet()</c>: a read-only live view of resource keys.</summary>
    IReadOnlySet<ResourceKey<T>> RegistryKeySet();

    /// <summary>Java <c>entrySet()</c>: live resource key to value pairs.</summary>
    IEnumerable<KeyValuePair<ResourceKey<T>, T>> EntrySet();

    /// <summary>Java <c>registrationInfo(ResourceKey)</c>.</summary>
    RegistrationInfo? GetRegistrationInfo(ResourceKey<T> element);

    /// <summary>Java <c>registryLifecycle()</c>.</summary>
    Lifecycle RegistryLifecycle();

    /// <summary>Java <c>freeze()</c>: makes the registry read-only and returns it.</summary>
    Registry<T> Freeze();
}