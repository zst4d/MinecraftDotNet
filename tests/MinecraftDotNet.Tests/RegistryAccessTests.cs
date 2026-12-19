using System.Threading;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Registry access, layered registry access and concurrent holder lookup
/// behavior, checked against the Java 26.3 <c>RegistryAccess</c>,
/// <c>LayeredRegistryAccess</c> and <c>ConcurrentHolderGetter</c> sources.
/// </summary>
public class RegistryAccessTests
{
    private static readonly ResourceKey<Registry<TestValue>> FirstRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("access_first"));

    private static readonly ResourceKey<Registry<TestValue>> SecondRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("access_second"));

    private static readonly ResourceKey<Registry<OtherValue>> OtherRegistryKey =
        ResourceKey.CreateRegistryKey<OtherValue>(Identifier.Parse("access_other"));

    private static ResourceKey<TestValue> Key(ResourceKey<Registry<TestValue>> registry, string path) =>
        ResourceKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static TagKey<TestValue> Tag(ResourceKey<Registry<TestValue>> registry, string path) =>
        TagKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static MappedRegistry<TestValue> NewRegistry(
        ResourceKey<Registry<TestValue>> key,
        Lifecycle? lifecycle = null)
    {
        var registry = new MappedRegistry<TestValue>(key, lifecycle ?? Lifecycle.Stable);
        return registry;
    }

    // ---- ConcurrentHolderGetter ----

    [Fact]
    public void ConcurrentHolderGetter_caches_elements_and_tags()
    {
        var registry = NewRegistry(FirstRegistryKey);
        ResourceKey<TestValue> alphaKey = Key(FirstRegistryKey, "alpha");
        Holder<TestValue>.Reference alpha =
            registry.Register(alphaKey, new TestValue("alpha"));
        var counting = new CountingGetter();
        counting.Set(alphaKey, alpha);
        var getter = new ConcurrentHolderGetter<TestValue>(new object(), counting);

        Assert.Same(alpha, getter.Get(alphaKey));
        Assert.Same(alpha, getter.Get(alphaKey));
        Assert.Equal(1, counting.ElementCalls);

        Assert.Null(getter.Get(Key(FirstRegistryKey, "missing")));
        Assert.Null(getter.Get(Key(FirstRegistryKey, "missing")));
        Assert.Equal(2, counting.ElementCalls);

        TagKey<TestValue> tag = Tag(FirstRegistryKey, "my_tag");
        HolderSet<TestValue>.Named named = registry.CreateRegistrationLookup().GetOrThrow(tag);
        counting.Set(tag, named);
        Assert.Same(named, getter.Get(tag));
        Assert.Equal(1, counting.TagCalls);

        TagKey<TestValue> missingTag = Tag(FirstRegistryKey, "missing_tag");
        Assert.Null(getter.Get(missingTag));
        Assert.Null(getter.Get(missingTag));
        Assert.Equal(2, counting.TagCalls);

        counting.CanSerializeHandler = owner => owner is MappedRegistry<TestValue>;
        Assert.True(getter.CanSerialize(registry));
        Assert.Same(registry, counting.LastCanSerializeOwner);
    }

    [Fact]
    public void ConcurrentHolderGetter_caches_under_concurrent_access()
    {
        var registry = NewRegistry(FirstRegistryKey);
        ResourceKey<TestValue> alphaKey = Key(FirstRegistryKey, "alpha");
        Holder<TestValue>.Reference alpha =
            registry.Register(alphaKey, new TestValue("alpha"));
        var counting = new CountingGetter();
        counting.Set(alphaKey, alpha);
        var getter = new ConcurrentHolderGetter<TestValue>(new object(), counting);
        var results = new Holder<TestValue>.Reference?[64];

        Parallel.For(0, results.Length, i => results[i] = getter.Get(alphaKey));

        Assert.All(results, result => Assert.Same(alpha, result));
        Assert.Equal(1, counting.ElementCalls);
    }

    [Fact]
    public void ConcurrentHolderGetter_does_not_cache_failed_lookups()
    {
        var registry = NewRegistry(FirstRegistryKey);
        ResourceKey<TestValue> alphaKey = Key(FirstRegistryKey, "alpha");
        Holder<TestValue>.Reference alpha =
            registry.Register(alphaKey, new TestValue("alpha"));
        TagKey<TestValue> tag = Tag(FirstRegistryKey, "retry_tag");
        HolderSet<TestValue>.Named named = registry.CreateRegistrationLookup().GetOrThrow(tag);
        var counting = new CountingGetter();
        counting.Set(alphaKey, alpha);
        counting.Set(tag, named);
        counting.ElementFailuresRemaining = 1;
        counting.TagFailuresRemaining = 1;
        var getter = new ConcurrentHolderGetter<TestValue>(new object(), counting);

        Assert.Equal(
            "lookup failed",
            Assert.Throws<InvalidOperationException>(() => getter.Get(alphaKey)).Message);
        Assert.Same(alpha, getter.Get(alphaKey));
        Assert.Same(alpha, getter.Get(alphaKey));
        Assert.Equal(2, counting.ElementCalls);

        Assert.Equal(
            "lookup failed",
            Assert.Throws<InvalidOperationException>(() => getter.Get(tag)).Message);
        Assert.Same(named, getter.Get(tag));
        Assert.Same(named, getter.Get(tag));
        Assert.Equal(2, counting.TagCalls);
    }

    [Fact]
    public void ConcurrentHolderGetter_rejects_null_arguments()
    {
        var registry = NewRegistry(FirstRegistryKey);
        HolderGetter<TestValue> original = registry.CreateRegistrationLookup();

        Assert.Throws<ArgumentNullException>(
            () => new ConcurrentHolderGetter<TestValue>(null!, original));
        Assert.Throws<ArgumentNullException>(
            () => new ConcurrentHolderGetter<TestValue>(new object(), null!));

        var getter = new ConcurrentHolderGetter<TestValue>(new object(), original);
        Assert.Throws<ArgumentNullException>(
            () => getter.Get((ResourceKey<TestValue>)null!));
        Assert.Throws<ArgumentNullException>(
            () => getter.Get((TagKey<TestValue>)null!));
        Assert.Throws<ArgumentNullException>(() => getter.CanSerialize(null!));
    }

    // ---- RegistryAccess ----

    [Fact]
    public void RegistryAccess_empty_is_an_empty_frozen_access()
    {
        RegistryAccess.Frozen empty = RegistryAccess.Empty;

        Assert.Same(empty, RegistryAccess.Empty);
        Assert.Empty(empty.Registries());
        Assert.Empty(empty.ListRegistryKeys());
        Assert.Null(empty.Lookup(FirstRegistryKey));
        Assert.Equal(
            "Missing registry: " + FirstRegistryKey,
            Assert.Throws<InvalidOperationException>(() => empty.LookupOrThrow(FirstRegistryKey)).Message);
        Assert.Same(Lifecycle.Stable, empty.AllRegistriesLifecycle());
    }

    [Fact]
    public void RegistryAccess_immutable_access_looks_up_registries_and_provider_views()
    {
        var registry = NewRegistry(FirstRegistryKey, Lifecycle.Experimental);
        ResourceKey<TestValue> alphaKey = Key(FirstRegistryKey, "alpha");
        var alpha = new TestValue("alpha");
        registry.Register(alphaKey, alpha);
        registry.Freeze();
        RegistryAccess access = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { registry });

        Assert.Same(registry, access.Lookup(FirstRegistryKey));
        Assert.Same(registry, access.LookupOrThrow(FirstRegistryKey));
        Assert.Null(access.Lookup(SecondRegistryKey));
        Assert.Equal(
            "Missing registry: " + SecondRegistryKey,
            Assert.Throws<InvalidOperationException>(
                () => access.LookupOrThrow(SecondRegistryKey)).Message);
        Assert.Equal(new[] { FirstRegistryKey }, access.ListRegistryKeys());
        RegistryAccess.RegistryEntry entry = Assert.Single(access.Registries());
        Assert.Same(FirstRegistryKey, entry.Key);
        Assert.Same(registry, entry.Value);
        Assert.Same(registry, ((HolderLookup.Provider)access).LookupRegistry(FirstRegistryKey));
        Assert.Null(((HolderLookup.Provider)access).LookupRegistry(SecondRegistryKey));
        Assert.Same(registry, ((HolderLookup.Provider)access).Lookup(FirstRegistryKey));
        Assert.Same(registry, ((HolderLookup.Provider)access).LookupOrThrow(FirstRegistryKey));
        Assert.Same(alpha, access.GetOrThrow(alphaKey).Value());
        Assert.Same(Lifecycle.Experimental, access.AllRegistriesLifecycle());

        RegistryOps<Tag> ops = access.CreateSerializationContext(NbtOps.Instance);
        Assert.Same(registry, ops.Getter(FirstRegistryKey));
    }

    [Fact]
    public void RegistryAccess_immutable_access_freezes_registries()
    {
        var registry = NewRegistry(FirstRegistryKey);
        ResourceKey<TestValue> alphaKey = Key(FirstRegistryKey, "alpha");
        var alpha = new TestValue("alpha");
        registry.Register(alphaKey, alpha);
        RegistryAccess access = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { registry });
        Assert.False(registry.Get(alphaKey)!.IsBound());

        RegistryAccess.Frozen frozen = access.Freeze();

        Assert.IsAssignableFrom<RegistryAccess.Frozen>(frozen);
        Assert.True(registry.Get(alphaKey)!.IsBound());
        Assert.Same(alpha, registry.GetValue(alphaKey));
        Assert.Same(registry, frozen.Lookup(FirstRegistryKey));
        Assert.Same(alpha, frozen.GetOrThrow(alphaKey).Value());
    }

    [Fact]
    public void RegistryAccess_immutable_access_rejects_duplicate_registry_keys()
    {
        var first = NewRegistry(FirstRegistryKey);
        var second = NewRegistry(FirstRegistryKey);

        InvalidOperationException listError = Assert.Throws<InvalidOperationException>(
            () => new RegistryAccess.ImmutableRegistryAccess(
                new IRegistry[] { first, second }));
        Assert.StartsWith(
            "Duplicate key " + FirstRegistryKey + " (attempted merging values ",
            listError.Message);

        var entry = new RegistryAccess.RegistryEntry(FirstRegistryKey, first);
        var duplicateEntry = new RegistryAccess.RegistryEntry(FirstRegistryKey, second);
        ArgumentException entryError = Assert.Throws<ArgumentException>(
            () => new RegistryAccess.ImmutableRegistryAccess(
                new[] { entry, duplicateEntry }));
        Assert.StartsWith("Multiple entries with same key: " + FirstRegistryKey + "=", entryError.Message);

        var map = new Dictionary<IResourceKey, IRegistry>
        {
            [FirstRegistryKey] = first,
            [ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("access_first_dup"))] = second,
        };
        RegistryAccess mapAccess = new RegistryAccess.ImmutableRegistryAccess(map);
        Assert.Same(first, mapAccess.Lookup(FirstRegistryKey));
    }

    [Fact]
    public void RegistryAccess_from_registry_of_registries_delegates_to_root_registry()
    {
        var rootKey = ResourceKey.CreateRegistryKey<IRegistry>(Identifier.Parse("access_root"));
        var root = new MappedRegistry<IRegistry>(rootKey, Lifecycle.Stable);
        var child = NewRegistry(FirstRegistryKey);
        var other = new MappedRegistry<OtherValue>(OtherRegistryKey, Lifecycle.Stable);
        root.Register(
            ResourceKey.Create(rootKey, FirstRegistryKey.Identifier),
            child);
        root.Register(
            ResourceKey.Create(rootKey, OtherRegistryKey.Identifier),
            other);
        root.Freeze();
        child.Freeze();
        other.Freeze();

        RegistryAccess.Frozen access = RegistryAccess.FromRegistryOfRegistries(root);

        Assert.Same(child, access.Lookup(FirstRegistryKey));
        Assert.Same(other, access.Lookup(OtherRegistryKey));
        Assert.Null(access.Lookup(SecondRegistryKey));
        Assert.Equal(
            new[] { FirstRegistryKey.Identifier, OtherRegistryKey.Identifier }.Order().ToArray(),
            access.Registries().Select(static entry => entry.Key.Identifier).Order().ToArray());
        Assert.Same(access, access.Freeze());
        Assert.Equal(2, access.ListRegistryKeys().Count());
    }

    [Fact]
    public void RegistryAccess_immutable_access_rejects_null_arguments()
    {
        var registry = NewRegistry(FirstRegistryKey);
        RegistryAccess access = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { registry });

        Assert.Throws<ArgumentNullException>(
            () => new RegistryAccess.ImmutableRegistryAccess((IEnumerable<IRegistry>)null!));
        Assert.Throws<ArgumentNullException>(
            () => new RegistryAccess.ImmutableRegistryAccess((IEnumerable<RegistryAccess.RegistryEntry>)null!));
        Assert.Throws<ArgumentNullException>(
            () => new RegistryAccess.ImmutableRegistryAccess((IReadOnlyDictionary<IResourceKey, IRegistry>)null!));
        Assert.Throws<ArgumentNullException>(
            () => new RegistryAccess.ImmutableRegistryAccess(new IRegistry[] { null! }));
        Assert.Throws<ArgumentNullException>(
            () => new RegistryAccess.ImmutableRegistryAccess(
                new RegistryAccess.RegistryEntry[] { null! }));
        Assert.Throws<ArgumentNullException>(
            () => access.Lookup<TestValue>(null!));
        Assert.Throws<ArgumentNullException>(
            () => access.LookupOrThrow<TestValue>(null!));
        Assert.Throws<ArgumentNullException>(
            () => ((HolderLookup.Provider)access).LookupRegistry(null!));
        Assert.Throws<ArgumentNullException>(
            () => RegistryAccess.FromRegistryOfRegistries<IRegistry>(null!));
    }

    // ---- LayeredRegistryAccess ----

    [Fact]
    public void Layered_registry_access_starts_with_empty_layers()
    {
        var layered = new LayeredRegistryAccess<TestLayer>(
            new[] { TestLayer.Static, TestLayer.World, TestLayer.Dimensions });

        Assert.Same(RegistryAccess.Empty, layered.GetLayer(TestLayer.Static));
        Assert.Same(RegistryAccess.Empty, layered.GetLayer(TestLayer.World));
        Assert.Same(RegistryAccess.Empty, layered.GetLayer(TestLayer.Dimensions));
        Assert.Empty(layered.CompositeAccess().Registries());
        Assert.Empty(layered.GetAccessForLoading(TestLayer.Static).Registries());
        Assert.Empty(layered.GetAccessFrom(TestLayer.Static).Registries());
        Assert.Equal(
            "Can't find Reloadable inside [Static, World, Dimensions]",
            Assert.Throws<InvalidOperationException>(
                () => layered.GetLayer(TestLayer.Reloadable)).Message);
    }

    [Fact]
    public void Layered_registry_access_composes_and_slices_layers()
    {
        var staticRegistry = NewRegistry(FirstRegistryKey);
        staticRegistry.Freeze();
        var worldRegistry = NewRegistry(SecondRegistryKey);
        worldRegistry.Freeze();
        var staticAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { staticRegistry }).Freeze();
        var worldAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { worldRegistry }).Freeze();
        var layered = new LayeredRegistryAccess<TestLayer>(
                new[] { TestLayer.Static, TestLayer.World, TestLayer.Dimensions })
            .ReplaceFrom(TestLayer.Static, staticAccess)
            .ReplaceFrom(TestLayer.World, worldAccess);

        Assert.Same(staticAccess, layered.GetLayer(TestLayer.Static));
        Assert.Same(worldAccess, layered.GetLayer(TestLayer.World));
        Assert.Same(RegistryAccess.Empty, layered.GetLayer(TestLayer.Dimensions));
        Assert.Same(staticRegistry, layered.CompositeAccess().Lookup(FirstRegistryKey));
        Assert.Same(worldRegistry, layered.CompositeAccess().Lookup(SecondRegistryKey));

        RegistryAccess.Frozen loadingWorld = layered.GetAccessForLoading(TestLayer.World);
        Assert.Same(staticRegistry, loadingWorld.Lookup(FirstRegistryKey));
        Assert.Null(loadingWorld.Lookup(SecondRegistryKey));
        RegistryAccess.Frozen loadingDimensions =
            layered.GetAccessForLoading(TestLayer.Dimensions);
        Assert.Same(staticRegistry, loadingDimensions.Lookup(FirstRegistryKey));
        Assert.Same(worldRegistry, loadingDimensions.Lookup(SecondRegistryKey));

        RegistryAccess.Frozen fromWorld = layered.GetAccessFrom(TestLayer.World);
        Assert.Null(fromWorld.Lookup(FirstRegistryKey));
        Assert.Same(worldRegistry, fromWorld.Lookup(SecondRegistryKey));
        Assert.Empty(layered.GetAccessFrom(TestLayer.Dimensions).Registries());
    }

    [Fact]
    public void Layered_registry_access_replaces_layers_and_pads_empty_values()
    {
        var staticRegistry = NewRegistry(FirstRegistryKey);
        staticRegistry.Freeze();
        var worldRegistry = NewRegistry(SecondRegistryKey);
        worldRegistry.Freeze();
        var staticAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { staticRegistry }).Freeze();
        var worldAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { worldRegistry }).Freeze();
        var layered = new LayeredRegistryAccess<TestLayer>(
                new[] { TestLayer.Static, TestLayer.World, TestLayer.Dimensions })
            .ReplaceFrom(TestLayer.Static, staticAccess)
            .ReplaceFrom(TestLayer.World, new[] { worldAccess });

        var cleared = layered.ReplaceFrom(
            TestLayer.World,
            Array.Empty<RegistryAccess.Frozen>());

        Assert.Same(staticAccess, cleared.GetLayer(TestLayer.Static));
        Assert.Same(RegistryAccess.Empty, cleared.GetLayer(TestLayer.World));
        Assert.Same(RegistryAccess.Empty, cleared.GetLayer(TestLayer.Dimensions));
        Assert.Same(staticRegistry, cleared.CompositeAccess().Lookup(FirstRegistryKey));
        Assert.Null(cleared.CompositeAccess().Lookup(SecondRegistryKey));
    }

    [Fact]
    public void Layered_registry_access_rejects_duplicate_registries_and_invalid_replacement()
    {
        var first = NewRegistry(FirstRegistryKey);
        first.Freeze();
        var second = NewRegistry(FirstRegistryKey);
        second.Freeze();
        var firstAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { first }).Freeze();
        var secondAccess = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { second }).Freeze();
        var layered = new LayeredRegistryAccess<TestLayer>(
            new[] { TestLayer.Static, TestLayer.World });

        InvalidOperationException duplicate = Assert.Throws<InvalidOperationException>(
            () => layered.ReplaceFrom(TestLayer.Static, firstAccess, secondAccess));
        Assert.Equal("Duplicated registry " + FirstRegistryKey, duplicate.Message);

        InvalidOperationException tooMany = Assert.Throws<InvalidOperationException>(
            () => layered.ReplaceFrom(TestLayer.World, firstAccess, secondAccess));
        Assert.Equal("Too many values to replace", tooMany.Message);

        Assert.Throws<ArgumentNullException>(
            () => new LayeredRegistryAccess<TestLayer>(null!));
        Assert.Throws<ArgumentNullException>(
            () => layered.ReplaceFrom(TestLayer.World, (IReadOnlyList<RegistryAccess.Frozen>)null!));
    }

    private enum TestLayer
    {
        Static,
        World,
        Dimensions,
        Reloadable,
    }

    private sealed record TestValue(string Name);

    private sealed record OtherValue(string Name);

    private sealed class CountingGetter : HolderGetter<TestValue>
    {
        private readonly Dictionary<ResourceKey<TestValue>, Holder<TestValue>.Reference?> _elements = new();
        private readonly Dictionary<TagKey<TestValue>, HolderSet<TestValue>.Named?> _tags = new();

        public int ElementCalls;
        public int TagCalls;
        public int ElementFailuresRemaining;
        public int TagFailuresRemaining;
        public Func<HolderOwner<TestValue>, bool> CanSerializeHandler = _ => false;
        public HolderOwner<TestValue>? LastCanSerializeOwner { get; private set; }

        public void Set(ResourceKey<TestValue> key, Holder<TestValue>.Reference? holder) =>
            _elements[key] = holder;

        public void Set(TagKey<TestValue> key, HolderSet<TestValue>.Named? named) =>
            _tags[key] = named;

        public Holder<TestValue>.Reference? Get(ResourceKey<TestValue> id)
        {
            Interlocked.Increment(ref ElementCalls);
            if (Interlocked.Decrement(ref ElementFailuresRemaining) >= 0)
            {
                throw new InvalidOperationException("lookup failed");
            }

            return _elements.GetValueOrDefault(id);
        }

        public HolderSet<TestValue>.Named? Get(TagKey<TestValue> id)
        {
            Interlocked.Increment(ref TagCalls);
            if (Interlocked.Decrement(ref TagFailuresRemaining) >= 0)
            {
                throw new InvalidOperationException("lookup failed");
            }

            return _tags.GetValueOrDefault(id);
        }

        public bool CanSerialize(HolderOwner<TestValue> owner)
        {
            LastCanSerializeOwner = owner;
            return CanSerializeHandler(owner);
        }
    }
}
