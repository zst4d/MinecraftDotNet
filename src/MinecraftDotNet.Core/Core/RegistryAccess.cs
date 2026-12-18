using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Core;

/// <summary>
/// A provider of complete registries. Partial port of the Java 26.3
/// <c>net.minecraft.core.RegistryAccess</c>.
/// </summary>
/// <remarks>
/// Ported: lookup by typed registry key, registry listings, immutable access,
/// freezing, empty access and the registry-of-registries view. C# cannot
/// express Java's wildcard <c>ResourceKey&lt;? extends Registry&lt;? extends E&gt;&gt;</c>,
/// so lookups use typed keys and match registries by identifier. Patch and
/// synchronization code are not ported.
/// </remarks>
public interface RegistryAccess : HolderLookup.Provider
{
    public static Frozen Empty { get; } =
        new ImmutableRegistryAccess(Array.Empty<RegistryEntry>()).Freeze();

    new Registry<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey)
        where T : class;

    new Registry<T> LookupOrThrow<T>(ResourceKey<Registry<T>> registryKey)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(registryKey);
        return Lookup(registryKey)
            ?? throw new InvalidOperationException("Missing registry: " + registryKey);
    }

    HolderLookup.RegistryLookup<T>? HolderLookup.Provider.Lookup<T>(
        ResourceKey<Registry<T>> registryKey) =>
        Lookup(registryKey);

    HolderLookup.RegistryLookup<T> HolderLookup.Provider.LookupOrThrow<T>(
        ResourceKey<Registry<T>> registryKey) =>
        LookupOrThrow(registryKey);

    HolderLookup.IRegistryLookup? HolderLookup.Provider.LookupRegistry(IResourceKey key)
    {
        ArgumentNullException.ThrowIfNull(key);
        foreach (RegistryEntry entry in Registries())
        {
            if (entry.Key.Identifier.Equals(key.Identifier))
            {
                return entry.Value;
            }
        }

        return null;
    }

    IEnumerable<RegistryEntry> Registries();

    new IEnumerable<IResourceKey> ListRegistryKeys() =>
        Registries().Select(static entry => entry.Key);

    IEnumerable<IResourceKey> HolderLookup.Provider.ListRegistryKeys() =>
        ListRegistryKeys();

    Frozen Freeze();

    /// <summary>
    /// Java <c>RegistryAccess.fromRegistryOfRegistries(Registry)</c>. The
    /// wildcard registry-of-registries value is represented by
    /// <see cref="IRegistry"/>.
    /// </summary>
    public static Frozen FromRegistryOfRegistries<TRegistry>(Registry<TRegistry> registries)
        where TRegistry : class, IRegistry
    {
        ArgumentNullException.ThrowIfNull(registries);
        return new RegistryOfRegistriesAccess<TRegistry>(registries);
    }

    /// <summary>Java <c>RegistryAccess.Frozen</c>.</summary>
    public interface Frozen : RegistryAccess
    {
    }

    /// <summary>
    /// Java <c>RegistryAccess.RegistryEntry</c>. The wildcard registry value is
    /// represented by <see cref="IRegistry"/>.
    /// </summary>
    public sealed record RegistryEntry(IResourceKey Key, IRegistry Value);

    /// <summary>
    /// Immutable registry access. Port of the Java 26.3
    /// <c>RegistryAccess.ImmutableRegistryAccess</c>.
    /// </summary>
    public class ImmutableRegistryAccess : RegistryAccess
    {
        private readonly Dictionary<Identifier, RegistryEntry> _entries;

        internal ImmutableRegistryAccess(Dictionary<Identifier, RegistryEntry> entries)
        {
            ArgumentNullException.ThrowIfNull(entries);
            _entries = entries;
        }

        public ImmutableRegistryAccess(IEnumerable<IRegistry> registries)
        {
            ArgumentNullException.ThrowIfNull(registries);
            var entries = new Dictionary<Identifier, RegistryEntry>();
            foreach (IRegistry registry in registries)
            {
                ArgumentNullException.ThrowIfNull(registry);
                IResourceKey key = registry.RegistryKey;
                ArgumentNullException.ThrowIfNull(key);
                var entry = new RegistryEntry(key, registry);
                if (!entries.TryAdd(key.Identifier, entry))
                {
                    throw new InvalidOperationException(
                        "Duplicate key " + key + " (attempted merging values " +
                        entries[key.Identifier].Value + " and " + registry + ")");
                }
            }

            _entries = entries;
        }

        public ImmutableRegistryAccess(IEnumerable<RegistryEntry> entries)
        {
            ArgumentNullException.ThrowIfNull(entries);
            var map = new Dictionary<Identifier, RegistryEntry>();
            foreach (RegistryEntry entry in entries)
            {
                ArgumentNullException.ThrowIfNull(entry);
                ArgumentNullException.ThrowIfNull(entry.Key);
                ArgumentNullException.ThrowIfNull(entry.Value);
                if (!map.TryAdd(entry.Key.Identifier, entry))
                {
                    RegistryEntry existing = map[entry.Key.Identifier];
                    throw new ArgumentException(
                        "Multiple entries with same key: " + entry.Key + "=" + entry.Value +
                        " and " + existing.Key + "=" + existing.Value);
                }
            }

            _entries = map;
        }

        public ImmutableRegistryAccess(IReadOnlyDictionary<IResourceKey, IRegistry> registries)
            : this(registries is null
                ? throw new ArgumentNullException(nameof(registries))
                : registries.Select(static pair => new RegistryEntry(pair.Key, pair.Value)))
        {
        }

        public Registry<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(registryKey);
            return _entries.TryGetValue(registryKey.Identifier, out RegistryEntry? entry)
                ? entry.Value as Registry<T>
                : null;
        }

        public HolderLookup.IRegistryLookup? LookupRegistry(IResourceKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            return _entries.TryGetValue(key.Identifier, out RegistryEntry? entry)
                ? entry.Value
                : null;
        }

        public IEnumerable<RegistryEntry> Registries() => _entries.Values;

        public IEnumerable<IResourceKey> ListRegistryKeys() =>
            _entries.Values.Select(static entry => entry.Key);

        public RegistryAccess.Frozen Freeze()
        {
            var frozenEntries = new Dictionary<Identifier, RegistryEntry>(_entries.Count);
            foreach (RegistryEntry entry in _entries.Values)
            {
                frozenEntries.Add(
                    entry.Key.Identifier,
                    new RegistryEntry(entry.Key, entry.Value.Freeze()));
            }

            return new FrozenAccess(frozenEntries);
        }

        private sealed class FrozenAccess(Dictionary<Identifier, RegistryEntry> entries)
            : ImmutableRegistryAccess(entries), RegistryAccess.Frozen;
    }

    private sealed class RegistryOfRegistriesAccess<TRegistry>(Registry<TRegistry> registries)
        : Frozen
        where TRegistry : class, IRegistry
    {
        public IEnumerable<RegistryEntry> Registries()
        {
            foreach (KeyValuePair<ResourceKey<TRegistry>, TRegistry> pair in registries.EntrySet())
            {
                yield return new RegistryEntry(pair.Key, pair.Value);
            }
        }

        public Registry<T>? Lookup<T>(ResourceKey<Registry<T>> registryKey)
            where T : class
        {
            ArgumentNullException.ThrowIfNull(registryKey);
            TRegistry? value = registries.GetOptional(registryKey.Identifier);
            return value as Registry<T>;
        }

        public RegistryAccess.Frozen Freeze() => this;
    }
}

/// <summary>
/// Adapters for Java's <see cref="RegistryAccess"/> default methods.
/// </summary>
public static class RegistryAccessExtensions
{
    public static Registry<T> LookupOrThrow<T>(
        this RegistryAccess access,
        ResourceKey<Registry<T>> registryKey)
        where T : class =>
        ((RegistryAccess)access).LookupOrThrow(registryKey);
}
