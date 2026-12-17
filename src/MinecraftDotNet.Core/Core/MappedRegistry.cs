using System.Collections;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core;

/// <summary>
/// Default writable registry with ordered numeric ids.
/// Partial port of the Java 26.3 <c>net.minecraft.core.MappedRegistry</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: registration by resource key with duplicate key and duplicate value
/// checks, registration ids in insertion order, lookup by id, identifier,
/// resource key and value identity, value identity maps, key and entry views,
/// per-entry registration info, registry lifecycle folding, and freeze checks.
/// </para>
/// <para>
/// As in Java, duplicate values are detected by reference identity, not by
/// <c>Equals</c>. Keys and values must be non-null.
/// Not yet ported: holders, intrusive holders, tags, component lookup, codecs,
/// random lookup and tag reload. Java's <c>register</c> returns a holder; this
/// partial port returns the registered value. See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public sealed class MappedRegistry<T> : Registry<T>
    where T : class
{
    private readonly ResourceKey<Registry<T>> _key;
    private readonly List<Entry> _byId = new(256);
    private readonly Dictionary<T, int> _toId = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<Identifier, Entry> _byLocation = new();
    private readonly Dictionary<ResourceKey<T>, Entry> _byKey = new();
    private readonly Dictionary<T, Entry> _byValue = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<ResourceKey<T>, RegistrationInfo> _registrationInfos = new();
    private Lifecycle _registryLifecycle;
    private bool _frozen;

    public MappedRegistry(ResourceKey<Registry<T>> key, Lifecycle lifecycle)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(lifecycle);
        _key = key;
        _registryLifecycle = lifecycle;
    }

    public ResourceKey<Registry<T>> Key() => _key;

    public override string ToString() => "Registry[" + _key + " (" + _registryLifecycle + ")]";

    private void ValidateWrite(ResourceKey<T>? key)
    {
        if (_frozen)
        {
            throw new InvalidOperationException(
                "Registry is already frozen (trying to add key " + (key?.ToString() ?? "null") + ")");
        }
    }

    /// <summary>
    /// Java <c>register(ResourceKey, T, RegistrationInfo)</c>. Returns the value
    /// instead of a holder until holders are ported.
    /// </summary>
    public T Register(ResourceKey<T> key, T value, RegistrationInfo registrationInfo)
    {
        ValidateWrite(key);
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(value);
        ArgumentNullException.ThrowIfNull(registrationInfo);

        if (_byLocation.ContainsKey(key.Identifier))
        {
            throw new InvalidOperationException("Adding duplicate key '" + key + "' to registry");
        }

        if (_byValue.ContainsKey(value))
        {
            throw new InvalidOperationException("Adding duplicate value '" + value + "' to registry");
        }

        var entry = new Entry(key, value);
        _byKey.Add(key, entry);
        _byLocation.Add(key.Identifier, entry);
        _byValue.Add(value, entry);
        int newId = _byId.Count;
        _byId.Add(entry);
        _toId.Add(value, newId);
        _registrationInfos.Add(key, registrationInfo);
        _registryLifecycle = _registryLifecycle.Add(registrationInfo.Lifecycle);
        return value;
    }

    /// <summary>Convenience overload using <see cref="RegistrationInfo.BuiltIn"/>.</summary>
    public T Register(ResourceKey<T> key, T value) => Register(key, value, RegistrationInfo.BuiltIn);

    public Identifier? GetKey(T thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return _byValue.TryGetValue(thing, out Entry? entry) ? entry.Key.Identifier : null;
    }

    public ResourceKey<T>? GetResourceKey(T thing)
    {
        ArgumentNullException.ThrowIfNull(thing);
        return _byValue.TryGetValue(thing, out Entry? entry) ? entry.Key : null;
    }

    public int GetId(T? thing)
    {
        if (thing is null)
        {
            return -1;
        }

        return _toId.TryGetValue(thing, out int id) ? id : -1;
    }

    public T? GetValue(ResourceKey<T>? key)
    {
        if (key is null)
        {
            return null;
        }

        return _byKey.TryGetValue(key, out Entry? entry) ? entry.Value : null;
    }

    public T? GetValue(Identifier? key)
    {
        if (key is null)
        {
            return null;
        }

        return _byLocation.TryGetValue(key, out Entry? entry) ? entry.Value : null;
    }

    public T GetValueOrThrow(ResourceKey<T> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        T? value = GetValue(key);
        if (value is null)
        {
            throw new InvalidOperationException("Missing key in " + _key + ": " + key);
        }

        return value;
    }

    public T? ById(int id) => id >= 0 && id < _byId.Count ? _byId[id].Value : null;

    public int Size() => _byKey.Count;

    public bool IsEmpty() => _byKey.Count == 0;

    public bool ContainsKey(Identifier key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byLocation.ContainsKey(key);
    }

    public bool ContainsKey(ResourceKey<T> key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return _byKey.ContainsKey(key);
    }

    public IReadOnlySet<Identifier> KeySet() => new ReadOnlySetView<Identifier>(_byLocation.Keys);

    public IReadOnlySet<ResourceKey<T>> RegistryKeySet() => new ReadOnlySetView<ResourceKey<T>>(_byKey.Keys);

    public IEnumerable<KeyValuePair<ResourceKey<T>, T>> EntrySet()
    {
        foreach (KeyValuePair<ResourceKey<T>, Entry> pair in _byKey)
        {
            yield return new KeyValuePair<ResourceKey<T>, T>(pair.Key, pair.Value.Value);
        }
    }

    public RegistrationInfo? GetRegistrationInfo(ResourceKey<T> element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return _registrationInfos.TryGetValue(element, out RegistrationInfo? info) ? info : null;
    }

    public Lifecycle RegistryLifecycle() => _registryLifecycle;

    public Registry<T> Freeze()
    {
        if (_frozen)
        {
            return this;
        }

        _frozen = true;
        return this;
    }

    public IEnumerator<T> GetEnumerator() =>
        _byId.Select(static entry => entry.Value).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private sealed class Entry(ResourceKey<T> key, T value)
    {
        public ResourceKey<T> Key { get; } = key;

        public T Value { get; } = value;
    }
}

/// <summary>Read-only live set view over a dictionary key collection.</summary>
internal sealed class ReadOnlySetView<T> : IReadOnlySet<T>
    where T : notnull
{
    private readonly ICollection<T> _source;

    public ReadOnlySetView(ICollection<T> source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
    }

    public int Count => _source.Count;

    public bool Contains(T item) => _source.Contains(item);

    public IEnumerator<T> GetEnumerator() => _source.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool IsProperSubsetOf(IEnumerable<T> other) => AsSet().IsProperSubsetOf(other);

    public bool IsProperSupersetOf(IEnumerable<T> other) => AsSet().IsProperSupersetOf(other);

    public bool IsSubsetOf(IEnumerable<T> other) => AsSet().IsSubsetOf(other);

    public bool IsSupersetOf(IEnumerable<T> other) => AsSet().IsSupersetOf(other);

    public bool Overlaps(IEnumerable<T> other) => AsSet().Overlaps(other);

    public bool SetEquals(IEnumerable<T> other) => AsSet().SetEquals(other);

    private HashSet<T> AsSet() => new(_source);
}