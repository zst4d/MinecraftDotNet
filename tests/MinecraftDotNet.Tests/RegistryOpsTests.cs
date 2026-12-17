using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Behavior checked against the Java 26.3 <c>RegistryOps</c>,
/// <c>DelegatingOps</c> and <c>HolderLookup.Provider</c> sources.
/// </summary>
public class RegistryOpsTests
{
    private static readonly ResourceKey<Registry<TestValue>> TestRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("registry_ops_test"));

    private static readonly ResourceKey<Registry<TestValue>> MissingRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("registry_ops_missing"));

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static (HolderLookup.Provider Provider, MappedRegistry<TestValue> Registry, Holder<TestValue>.Reference Holder, TestValue Value) CreateProvider()
    {
        var registry = new MappedRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        var value = new TestValue("alpha");
        Holder<TestValue>.Reference holder = registry.Register(Key("alpha"), value);
        registry.Freeze();
        HolderLookup.Provider provider =
            HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { registry });
        return (provider, registry, holder, value);
    }

    [Fact]
    public void Provider_create_serialization_context_exposes_registry_lookups()
    {
        var (provider, registry, holder, value) = CreateProvider();

        RegistryOps<Tag> ops = provider.CreateSerializationContext(NbtOps.Instance);
        RegistryOps<Tag> extensionOps =
            HolderLookupExtensions.CreateSerializationContext(provider, NbtOps.Instance);

        Assert.Equal(ops, extensionOps);
        Assert.Equal(IntTag.ValueOf(5), ops.CreateInt(5));
        HolderGetter<TestValue>? getter = ops.Getter(TestRegistryKey);
        Assert.NotNull(getter);
        Assert.Same(holder, getter!.GetOrThrow(Key("alpha")));
        Assert.Same(value, getter.GetOrThrow(Key("alpha")).Value());
        Assert.Same(registry, getter);
        Assert.Null(ops.Getter(MissingRegistryKey));
    }

    [Fact]
    public void Registry_ops_uses_custom_registry_info_lookup()
    {
        var (_, registry, holder, _) = CreateProvider();
        var lookup = new FixedRegistryInfoLookup<TestValue>(TestRegistryKey, registry);

        RegistryOps<Tag> ops = RegistryOps.Create(NbtOps.Instance, lookup);

        Assert.Same(holder, ops.Getter(TestRegistryKey)!.GetOrThrow(Key("alpha")));
        Assert.Null(ops.Getter(MissingRegistryKey));
    }

    [Fact]
    public void Registry_ops_delegates_dynamic_ops_and_builders()
    {
        var (provider, _, _, _) = CreateProvider();
        RegistryOps<Tag> ops = RegistryOps.Create(NbtOps.Instance, provider);

        Assert.Same(NbtOps.Instance.Empty(), ops.Empty());
        Assert.Equal(IntTag.ValueOf(7), ops.CreateInt(7));
        Assert.Equal("hello", ops.GetStringValue(ops.CreateString("hello")).GetOrThrow());
        Assert.Equal(NbtOps.Instance.CompressMaps(), ops.CompressMaps());

        Tag merged = ops.MergeToMap(
            ops.EmptyMap(),
            ops.CreateString("value"),
            ops.CreateInt(7)).GetOrThrow();
        Assert.Equal(IntTag.ValueOf(7), Assert.IsType<CompoundTag>(merged).Get("value"));

        RecordBuilder<Tag> mapBuilder = ops.MapBuilder();
        Assert.Same(ops, mapBuilder.Ops);
        Tag builtMap = mapBuilder
            .Add("value", ops.CreateInt(9))
            .Build(ops.Empty())
            .GetOrThrow();
        Assert.Equal(IntTag.ValueOf(9), Assert.IsType<CompoundTag>(builtMap).Get("value"));

        ListBuilder<Tag> listBuilder = ops.ListBuilder();
        Tag builtList = listBuilder
            .Add(DataResult<Tag>.Success(ops.CreateString("entry")))
            .Build(ops.Empty())
            .GetOrThrow();
        Assert.Equal(new[] { StringTag.ValueOf("entry") }, Assert.IsType<ListTag>(builtList).ToArray());
    }

    [Fact]
    public void Registry_ops_with_parent_reuses_same_delegate_and_rebuilds_other_parent()
    {
        var (provider, _, holder, _) = CreateProvider();
        RegistryOps<Tag> ops = RegistryOps.Create(NbtOps.Instance, provider);
        RegistryOps<Tag> wrappedOps = RegistryOps.Create(new WrappedNbtOps(), provider);

        Assert.Same(ops, ops.WithParent(NbtOps.Instance));

        RegistryOps<Tag> parented = wrappedOps.WithParent(NbtOps.Instance);
        Assert.NotSame(wrappedOps, parented);
        Assert.Equal(RegistryOps.Create(NbtOps.Instance, provider), parented);
        Assert.Equal(RegistryOps.Create(NbtOps.Instance, provider).GetHashCode(), parented.GetHashCode());
        Assert.Same(holder, parented.Getter(TestRegistryKey)!.GetOrThrow(Key("alpha")));
        Assert.Null(parented.Getter(MissingRegistryKey));
    }

    [Fact]
    public void Registry_ops_equality_uses_delegate_and_lookup_provider()
    {
        var (provider, registry, _, _) = CreateProvider();
        var sameProvider = provider;
        var otherProvider = HolderLookup.CreateProvider(
            new HolderLookup.IRegistryLookup[] { registry });
        RegistryOps<Tag> first = RegistryOps.Create(NbtOps.Instance, sameProvider);
        RegistryOps<Tag> same = RegistryOps.Create(NbtOps.Instance, sameProvider);
        RegistryOps<Tag> differentProvider = RegistryOps.Create(NbtOps.Instance, otherProvider);
        RegistryOps<Tag> differentParent = RegistryOps.Create(new WrappedNbtOps(), sameProvider);

        Assert.Equal(first, same);
        Assert.Equal(first.GetHashCode(), same.GetHashCode());
        Assert.NotEqual(first, differentProvider);
        Assert.NotEqual(first, differentParent);
        Assert.False(first.Equals(null));
        Assert.False(first.Equals("not ops"));
    }

    [Fact]
    public void Registry_ops_adapter_caches_provider_lookups()
    {
        var (_, registry, holder, _) = CreateProvider();
        var provider = new CountingProvider(registry);
        RegistryOps<Tag> ops = RegistryOps.Create(NbtOps.Instance, provider);

        Assert.Same(holder, ops.Getter(TestRegistryKey)!.GetOrThrow(Key("alpha")));
        Assert.Same(holder, ops.Getter(TestRegistryKey)!.GetOrThrow(Key("alpha")));
        Assert.Null(ops.Getter(MissingRegistryKey));
        Assert.Null(ops.Getter(MissingRegistryKey));
        Assert.Equal(2, provider.LookupCalls);
    }

    [Fact]
    public void Inject_registry_context_replaces_ops_and_keeps_value()
    {
        var (provider, _, holder, _) = CreateProvider();
        var value = StringTag.ValueOf("payload");
        var dynamicValue = new Dynamic<Tag>(NbtOps.Instance, value);

        Dynamic<Tag> injected = RegistryOps.InjectRegistryContext(dynamicValue, provider);

        RegistryOps<Tag> ops = Assert.IsType<RegistryOps<Tag>>(injected.Ops);
        Assert.Same(value, injected.Value);
        Assert.Same(holder, ops.Getter(TestRegistryKey)!.GetOrThrow(Key("alpha")));
        Assert.Equal(IntTag.ValueOf(3), injected.Ops.CreateInt(3));
    }

    private sealed class WrappedNbtOps : DelegatingOps<Tag>
    {
        public WrappedNbtOps() : base(NbtOps.Instance)
        {
        }
    }

    private sealed class FixedRegistryInfoLookup<T>(
        ResourceKey<Registry<T>> key,
        HolderGetter<T> lookup) : RegistryOps.RegistryInfoLookup
        where T : class
    {
        public HolderGetter<E>? Lookup<E>(ResourceKey<Registry<E>> registryKey)
            where E : class => typeof(E) == typeof(T) && registryKey.Identifier.Equals(key.Identifier)
            ? (HolderGetter<E>)(object)lookup
            : null;
    }

    private sealed class CountingProvider(HolderLookup.IRegistryLookup lookup) : HolderLookup.Provider
    {
        public int LookupCalls { get; private set; }

        public IEnumerable<IResourceKey> ListRegistryKeys() => new[] { lookup.RegistryKey };

        public HolderLookup.IRegistryLookup? LookupRegistry(IResourceKey key)
        {
            LookupCalls++;
            return key.Identifier.Equals(lookup.RegistryKey.Identifier) ? lookup : null;
        }
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }
}
