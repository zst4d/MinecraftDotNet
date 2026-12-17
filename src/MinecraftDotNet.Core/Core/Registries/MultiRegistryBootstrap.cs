using System.Collections;
using MinecraftDotNet.Core;
using MinecraftDotNet.Data.WorldGen;
using MinecraftDotNet.Resources;

namespace MinecraftDotNet.Core.Registries;

/// <summary>
/// Registration callback for several registries at once. Port of the Java 26.3
/// <c>net.minecraft.core.registries.MultiRegistryBootstrap</c>.
/// </summary>
public interface MultiRegistryBootstrap
{
    RegistryKeySet RequestedRegistries();

    void Run(MultiRegistryBootstrap.BootstrapGetter registries);

    /// <summary>Java <c>MultiRegistryBootstrap.BootstrapGetter</c>.</summary>
    public interface BootstrapGetter
    {
        BootstrapContext<T> Get<T>(ResourceKey<Registry<T>> key)
            where T : class;
    }
}

/// <summary>
/// Ordered set of requested registry keys. C# adapter for Java's wildcard
/// <c>Set&lt;ResourceKey&lt;? extends Registry&lt;?&gt;&gt;&gt;</c>; it keeps the
/// typed factory each registry key needs to create its bootstrap state.
/// </summary>
public sealed class RegistryKeySet : IReadOnlySet<IResourceKey>
{
    private readonly List<IRegistryKeyEntry> _entries = new();
    private readonly Dictionary<Identifier, IRegistryKeyEntry> _byIdentifier = new();

    public RegistryKeySet Add<T>(ResourceKey<Registry<T>> key)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(key);
        if (!_byIdentifier.ContainsKey(key.Identifier))
        {
            var entry = new Entry<T>(key);
            _entries.Add(entry);
            _byIdentifier.Add(key.Identifier, entry);
        }

        return this;
    }

    public int Count => _entries.Count;

    internal IReadOnlyList<IRegistryKeyEntry> Entries => _entries;

    public bool Contains(IResourceKey item) =>
        item is not null && _byIdentifier.ContainsKey(item.Identifier);

    public IEnumerator<IResourceKey> GetEnumerator() =>
        _entries.Select(static entry => entry.Key).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    public bool IsProperSubsetOf(IEnumerable<IResourceKey> other) => AsSet().IsProperSubsetOf(other);

    public bool IsProperSupersetOf(IEnumerable<IResourceKey> other) => AsSet().IsProperSupersetOf(other);

    public bool IsSubsetOf(IEnumerable<IResourceKey> other) => AsSet().IsSubsetOf(other);

    public bool IsSupersetOf(IEnumerable<IResourceKey> other) => AsSet().IsSupersetOf(other);

    public bool Overlaps(IEnumerable<IResourceKey> other) => AsSet().Overlaps(other);

    public bool SetEquals(IEnumerable<IResourceKey> other) => AsSet().SetEquals(other);

    private HashSet<IResourceKey> AsSet() =>
        new(_entries.Select(static entry => entry.Key));

    private sealed class Entry<T>(ResourceKey<Registry<T>> key) : IRegistryKeyEntry
        where T : class
    {
        public IResourceKey Key => key;

        public RegistrySetBuilder.IBootstrappedRegistryState CreateState() =>
            RegistrySetBuilder.CreateBootstrappedRegistryState(key);
    }
}

internal interface IRegistryKeyEntry
{
    IResourceKey Key { get; }

    RegistrySetBuilder.IBootstrappedRegistryState CreateState();
}
