using System.Text;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

public class RegistryDataLoaderTests
{
    [Fact]
    public async Task RegistryDataLoader_loads_custom_stat_registry_from_resources()
    {
        var manager = new InMemoryResourceManager(
            new ResourceEntry("test", Identifier.Parse("test:custom_stat/foo.json"), "\"minecraft:foo\""));

        var data = new RegistryData<Identifier>(Registries.CustomStat, Identifier.Codec);
        RegistryAccess.Frozen access = await RegistryDataLoader.Load(
            manager,
            Array.Empty<HolderLookup.IRegistryLookup>(),
            new[] { data });

        Registry<Identifier> registry = access.LookupOrThrow(Registries.CustomStat);
        Assert.Equal(1, registry.Size());

        KeyValuePair<ResourceKey<Identifier>, Identifier> entry = registry.EntrySet().Single();
        Assert.Equal(Identifier.Parse("test:foo"), entry.Key.Identifier);
        Assert.Equal(Identifier.Parse("minecraft:foo"), entry.Value);
    }

    private sealed record ResourceEntry(string PackId, Identifier Location, string Content);

    private sealed class InMemoryResourceManager : ResourceManager
    {
        private readonly List<ResourceEntry> _entries;
        private readonly Dictionary<Identifier, List<ResourceEntry>> _byLocation = new();

        public InMemoryResourceManager(params ResourceEntry[] entries)
        {
            _entries = entries.ToList();
            foreach (ResourceEntry entry in _entries)
            {
                if (!_byLocation.TryGetValue(entry.Location, out List<ResourceEntry>? list))
                {
                    list = new List<ResourceEntry>();
                    _byLocation.Add(entry.Location, list);
                }

                list.Add(entry);
            }
        }

        public IReadOnlySet<string> GetNamespaces() =>
            _entries.Select(entry => entry.Location.Namespace).ToHashSet();

        public Resource? GetResource(Identifier location)
        {
            ArgumentNullException.ThrowIfNull(location);
            return _byLocation.TryGetValue(location, out List<ResourceEntry>? stack) && stack.Count > 0
                ? ToResource(stack[^1])
                : null;
        }

        public IReadOnlyList<Resource> GetResourceStack(Identifier location)
        {
            ArgumentNullException.ThrowIfNull(location);
            return _byLocation.TryGetValue(location, out List<ResourceEntry>? stack)
                ? stack.Select(ToResource).ToList()
                : Array.Empty<Resource>();
        }

        public IReadOnlyDictionary<Identifier, Resource> ListResources(
            string directory,
            ResourceManager.Selector selector)
        {
            ArgumentNullException.ThrowIfNull(directory);
            ArgumentNullException.ThrowIfNull(selector);
            var result = new Dictionary<Identifier, Resource>();
            foreach (KeyValuePair<Identifier, List<ResourceEntry>> pair in _byLocation)
            {
                if (InDirectory(pair.Key, directory) && selector(pair.Key) && pair.Value.Count > 0)
                {
                    result.Add(pair.Key, ToResource(pair.Value[^1]));
                }
            }

            return result;
        }

        public IReadOnlyDictionary<Identifier, IReadOnlyList<Resource>> ListResourceStacks(
            string directory,
            ResourceManager.Selector selector)
        {
            ArgumentNullException.ThrowIfNull(directory);
            ArgumentNullException.ThrowIfNull(selector);
            var result = new Dictionary<Identifier, IReadOnlyList<Resource>>();
            foreach (KeyValuePair<Identifier, List<ResourceEntry>> pair in _byLocation)
            {
                if (InDirectory(pair.Key, directory) && selector(pair.Key))
                {
                    result.Add(pair.Key, pair.Value.Select(ToResource).ToList());
                }
            }

            return result;
        }

        private static bool InDirectory(Identifier location, string directory) =>
            location.Path.StartsWith(directory + "/", StringComparison.Ordinal);

        private static Resource ToResource(ResourceEntry entry) =>
            new(entry.PackId, () => new MemoryStream(Encoding.UTF8.GetBytes(entry.Content)));
    }
}