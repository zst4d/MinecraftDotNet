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

    [Fact]
    public async Task RegistryDataLoader_uses_known_pack_metadata_for_stable_registration_info()
    {
        KnownPack knownPack = KnownPack.Vanilla("core");
        KnownPack equalKnownPack = new("minecraft", "core", GameVersion.Minecraft);
        var manager = new InMemoryResourceManager(
            new ResourceEntry("vanilla", Identifier.Parse("test:custom_stat/foo.json"), "\"minecraft:foo\"", knownPack),
            new ResourceEntry("vanilla", Identifier.Parse("test:custom_stat/bar.json"), "\"minecraft:bar\"", equalKnownPack));
        var data = new RegistryData<Identifier>(Registries.CustomStat, Identifier.Codec);

        RegistryAccess.Frozen access = await RegistryDataLoader.Load(
            manager,
            Array.Empty<HolderLookup.IRegistryLookup>(),
            new[] { data });

        Registry<Identifier> registry = access.LookupOrThrow(Registries.CustomStat);
        Assert.Same(Lifecycle.Stable, registry.RegistryLifecycle());

        RegistrationInfo fooInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:foo")))!;
        RegistrationInfo barInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:bar")))!;

        Assert.Equal(knownPack, fooInfo.KnownPackInfo);
        Assert.Same(Lifecycle.Stable, fooInfo.Lifecycle);
        Assert.Same(fooInfo, barInfo);
    }

    [Fact]
    public async Task RegistryDataLoader_caches_registration_info_by_full_known_pack_metadata()
    {
        KnownPack core = KnownPack.Vanilla("core");
        KnownPack olderCore = new("minecraft", "core", "26.2");
        KnownPack customCore = new("test", "core", GameVersion.Minecraft);
        var manager = new InMemoryResourceManager(
            new ResourceEntry("vanilla", Identifier.Parse("test:custom_stat/foo.json"), "\"minecraft:foo\"", core),
            new ResourceEntry("vanilla", Identifier.Parse("test:custom_stat/bar.json"), "\"minecraft:bar\"", olderCore),
            new ResourceEntry("custom", Identifier.Parse("test:custom_stat/baz.json"), "\"minecraft:baz\"", customCore));
        var data = new RegistryData<Identifier>(Registries.CustomStat, Identifier.Codec);

        RegistryAccess.Frozen access = await RegistryDataLoader.Load(
            manager,
            Array.Empty<HolderLookup.IRegistryLookup>(),
            new[] { data });

        Registry<Identifier> registry = access.LookupOrThrow(Registries.CustomStat);
        RegistrationInfo fooInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:foo")))!;
        RegistrationInfo barInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:bar")))!;
        RegistrationInfo bazInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:baz")))!;

        Assert.NotSame(fooInfo, barInfo);
        Assert.NotSame(fooInfo, bazInfo);
        Assert.NotSame(barInfo, bazInfo);
        Assert.Same(core, fooInfo.KnownPackInfo);
        Assert.Same(olderCore, barInfo.KnownPackInfo);
        Assert.Same(customCore, bazInfo.KnownPackInfo);
        Assert.All(
            new[] { fooInfo, barInfo, bazInfo },
            info => Assert.Same(Lifecycle.Stable, info.Lifecycle));
        Assert.Same(Lifecycle.Stable, registry.RegistryLifecycle());
    }

    [Fact]
    public async Task RegistryDataLoader_uses_experimental_registration_info_without_known_pack()
    {
        var manager = new InMemoryResourceManager(
            new ResourceEntry("test", Identifier.Parse("test:custom_stat/foo.json"), "\"minecraft:foo\""),
            new ResourceEntry("test", Identifier.Parse("test:custom_stat/bar.json"), "\"minecraft:bar\""));
        var data = new RegistryData<Identifier>(Registries.CustomStat, Identifier.Codec);

        RegistryAccess.Frozen access = await RegistryDataLoader.Load(
            manager,
            Array.Empty<HolderLookup.IRegistryLookup>(),
            new[] { data });

        Registry<Identifier> registry = access.LookupOrThrow(Registries.CustomStat);
        Assert.Same(Lifecycle.Experimental, registry.RegistryLifecycle());

        RegistrationInfo fooInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:foo")))!;
        RegistrationInfo barInfo = registry.GetRegistrationInfo(
            ResourceKey.Create(Registries.CustomStat, Identifier.Parse("test:bar")))!;

        Assert.Null(fooInfo.KnownPackInfo);
        Assert.Same(Lifecycle.Experimental, fooInfo.Lifecycle);
        Assert.NotEqual(RegistrationInfo.BuiltIn, fooInfo);
        Assert.Same(fooInfo, barInfo);
    }

    [Fact]
    public void Resource_stores_known_pack_metadata()
    {
        KnownPack knownPack = KnownPack.Vanilla("core");
        var resource = new Resource(
            "vanilla",
            knownPack,
            () => new MemoryStream(Encoding.UTF8.GetBytes("{}")));
        var plain = new Resource("test", () => new MemoryStream(Encoding.UTF8.GetBytes("{}")));

        Assert.Equal("vanilla", resource.SourcePackId());
        Assert.Same(knownPack, resource.KnownPackInfo());
        Assert.Equal("test", plain.SourcePackId());
        Assert.Null(plain.KnownPackInfo());
    }

    [Fact]
    public async Task RegistryDataLoader_reports_loading_errors_in_java_crash_category()
    {
        var manager = new InMemoryResourceManager(
            new ResourceEntry("test", Identifier.Parse("test:custom_stat/foo.json"), "{bad"));
        var data = new RegistryData<Identifier>(Registries.CustomStat, Identifier.Codec);

        ReportedException error = await Assert.ThrowsAsync<ReportedException>(() =>
            RegistryDataLoader.Load(
                manager,
                Array.Empty<HolderLookup.IRegistryLookup>(),
                new[] { data }));

        Assert.Equal("Registry Loading", error.Report.Title);
        Assert.Equal("Registry Loading", error.Message);
        Assert.Equal("Failed to load registries due to errors", error.Report.Exception.Message);
        Assert.Same(error.Report.Exception, error.InnerException);
        string details = error.Report.GetDetails();
        Assert.Equal(
            "-- Loading info --\nDetails:\n\tErrors: \n\t\tminecraft:custom_stat/test:foo: Failed to parse test:foo from pack test\n\n",
            details);
    }

    [Fact]
    public async Task RegistryDataLoader_non_empty_validator_reports_java_error_for_empty_registry()
    {
        var manager = new InMemoryResourceManager();
        var data = new RegistryData<Identifier>(
            Registries.CustomStat,
            Identifier.Codec,
            RegistryValidator<Identifier>.NonEmpty());

        ReportedException error = await Assert.ThrowsAsync<ReportedException>(() =>
            RegistryDataLoader.Load(
                manager,
                Array.Empty<HolderLookup.IRegistryLookup>(),
                new[] { data }));

        Assert.Equal(
            "-- Loading info --\nDetails:\n\tErrors: \n\t\tminecraft:root/minecraft:custom_stat: Registry must be non-empty: minecraft:custom_stat\n\n",
            error.Report.GetDetails());
    }

    [Fact]
    public async Task RegistryDataLoader_non_empty_validator_accepts_non_empty_registry()
    {
        var manager = new InMemoryResourceManager(
            new ResourceEntry("test", Identifier.Parse("test:custom_stat/foo.json"), "\"minecraft:foo\""));
        var data = new RegistryData<Identifier>(
            Registries.CustomStat,
            Identifier.Codec,
            RegistryValidator<Identifier>.NonEmpty());

        RegistryAccess.Frozen access = await RegistryDataLoader.Load(
            manager,
            Array.Empty<HolderLookup.IRegistryLookup>(),
            new[] { data });

        Registry<Identifier> registry = access.LookupOrThrow(Registries.CustomStat);
        Assert.Equal(1, registry.Size());
        Assert.Equal(Identifier.Parse("minecraft:foo"), registry.GetValue(Identifier.Parse("test:foo")));
    }

    [Fact]
    public void Registry_validator_factories_return_shared_instances()
    {
        Assert.Same(RegistryValidator<Identifier>.None(), RegistryValidator<Identifier>.None());
        Assert.Same(RegistryValidator<Identifier>.NonEmpty(), RegistryValidator<Identifier>.NonEmpty());
    }

    [Fact]
    public void Crash_report_category_formats_java_details_and_snapshots_callbacks()
    {
        var report = new CrashReport("Test", new InvalidOperationException("boom"));
        CrashReportCategory category = report.AddCategory("Loading info");
        string state = "first";
        category.SetDetail("State", () => state);
        state = "second";
        category.SetDetail("Plain", "hello");
        category.SetDetail("Null", (string?)null);
        category.SetDetail("Error", new ArgumentException("bad"));
        category.SetDetailError("Thrown", new IOException("io"));
        category.SetDetail("Callback error", () => throw new InvalidOperationException("callback failed"));

        Assert.Equal(
            "-- Loading info --\nDetails:"
            + "\n\tState: first"
            + "\n\tPlain: hello"
            + "\n\tNull: ~~NULL~~"
            + "\n\tError: ~~ERROR~~ ArgumentException: bad"
            + "\n\tThrown: ~~ERROR~~ IOException: io"
            + "\n\tCallback error: ~~ERROR~~ InvalidOperationException: callback failed"
            + "\n\n",
            report.GetDetails());
    }

    private sealed record ResourceEntry(
        string PackId,
        Identifier Location,
        string Content,
        KnownPack? KnownPackInfo = null);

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
            new(entry.PackId, entry.KnownPackInfo, () => new MemoryStream(Encoding.UTF8.GetBytes(entry.Content)));
    }
}