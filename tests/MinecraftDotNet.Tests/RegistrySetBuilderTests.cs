using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Data.WorldGen;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Behavior checked against the Java 26.3 <c>RegistrySetBuilder</c>,
/// <c>EmptyTagLookupWrapper</c> and <c>HolderLookup.RegistryLookup</c> sources.
/// </summary>
public class RegistrySetBuilderTests
{
    private static ResourceKey<Registry<TestValue>> RegistryKey(string path) =>
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse(path));

    private static ResourceKey<Registry<T>> RegistryKey<T>(string path)
        where T : class =>
        ResourceKey.CreateRegistryKey<T>(Identifier.Parse(path));

    private static ResourceKey<TestValue> Key(ResourceKey<Registry<TestValue>> registry, string path) =>
        ResourceKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static ResourceKey<T> Key<T>(ResourceKey<Registry<T>> registry, string path)
        where T : class =>
        ResourceKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static TagKey<TestValue> Tag(ResourceKey<Registry<TestValue>> registry, string path) =>
        TagKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static HolderLookup.Provider EmptyProvider() =>
        HolderLookup.CreateProvider(Array.Empty<HolderLookup.IRegistryLookup>());

    [Fact]
    public void Build_registers_single_registry_and_wraps_tags()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("builder_test");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        var alpha = new TestValue("alpha");
        var builder = new RegistrySetBuilder().Add(registryKey, context => context.Register(alphaKey, alpha));

        HolderLookup.Provider result = builder.Build(EmptyProvider());
        HolderLookup.RegistryLookup<TestValue> lookup = result.LookupOrThrow(registryKey);

        Assert.Same(registryKey, lookup.Key());
        Assert.Same(Lifecycle.Stable, lookup.RegistryLifecycle());
        Holder<TestValue>.Reference holder = lookup.GetOrThrow(alphaKey);
        Assert.True(holder.IsBound());
        Assert.Same(alpha, holder.Value());
        Assert.Equal(new[] { alphaKey }, lookup.ListElementIds().ToArray());

        TagKey<TestValue> tag = Tag(registryKey, "my_tag");
        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);
        Assert.False(named.IsBound());
        Assert.Equal(
            "Tag " + tag + " can't be dereferenced during construction",
            Assert.Throws<NotSupportedException>(() => named.Size()).Message);
        Assert.Equal(
            "Tags are not available in datagen",
            Assert.Throws<NotSupportedException>(() => lookup.ListTags()).Message);
    }

    [Fact]
    public void Build_exposes_context_lookups_and_elements_during_bootstrap()
    {
        ResourceKey<Registry<TestValue>> contextKey = RegistryKey("builder_context");
        ResourceKey<Registry<TestValue>> newKey = RegistryKey("builder_new");
        ResourceKey<TestValue> betaKey = Key(contextKey, "beta");
        ResourceKey<TestValue> alphaKey = Key(newKey, "alpha");
        var beta = new TestValue("beta");
        var alpha = new TestValue("alpha");
        var contextRegistry = new MappedRegistry<TestValue>(contextKey, Lifecycle.Stable);
        Holder<TestValue>.Reference betaHolder = contextRegistry.Register(betaKey, beta);
        contextRegistry.Freeze();
        HolderLookup.Provider contextProvider =
            HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { contextRegistry });
        Holder<TestValue>.Reference? preview = null;
        Holder<TestValue>.Reference? registered = null;

        var builder = new RegistrySetBuilder().Add(newKey, context =>
        {
            HolderGetter<TestValue> contextLookup = context.Lookup<TestValue>(contextKey);
            Assert.Same(betaHolder, contextLookup.GetOrThrow(betaKey));
            Assert.Same(betaHolder, Assert.Single(context.ListContextElements<TestValue>(contextKey)));

            HolderGetter<TestValue> newLookup = context.Lookup<TestValue>(newKey);
            preview = newLookup.GetOrThrow(alphaKey);
            Assert.False(preview.IsBound());
            registered = context.Register(alphaKey, alpha);
            Assert.Same(preview, registered);
        });

        HolderLookup.Provider result = builder.Build(contextProvider);

        Assert.NotNull(preview);
        Assert.NotNull(registered);
        Assert.Same(preview, registered);
        Assert.True(preview!.IsBound());
        Assert.Same(alpha, preview.Value());
        Assert.Same(betaHolder, result.LookupOrThrow(contextKey).GetOrThrow(betaKey));
        Assert.Same(preview, result.LookupOrThrow(newKey).GetOrThrow(alphaKey));
        Assert.Equal(
            new[] { "minecraft:builder_context", "minecraft:builder_new" },
            result.ListRegistryKeys().Select(static key => key.Identifier.ToString()).Order().ToArray());
    }

    [Fact]
    public void Build_runs_multi_registry_bootstrap_across_registry_types()
    {
        ResourceKey<Registry<TestValue>> firstKey = RegistryKey("multi_first");
        ResourceKey<Registry<OtherValue>> secondKey = RegistryKey<OtherValue>("multi_second");
        ResourceKey<TestValue> alphaKey = Key(firstKey, "alpha");
        ResourceKey<OtherValue> betaKey = Key(secondKey, "beta");
        var alpha = new TestValue("alpha");
        var beta = new OtherValue("beta");
        Holder<TestValue>.Reference? alphaPreview = null;
        Holder<TestValue>.Reference? alphaRegistered = null;
        var bootstrap = new TestMultiRegistryBootstrap(
            new RegistrySetBuilder.RegistryKeySet().Add(firstKey).Add(secondKey),
            registries =>
            {
                BootstrapContext<TestValue> first = registries.Get(firstKey);
                BootstrapContext<OtherValue> second = registries.Get(secondKey);
                alphaPreview = first.Lookup<TestValue>(firstKey).GetOrThrow(alphaKey);
                alphaRegistered = first.Register(alphaKey, alpha);
                Assert.Same(alphaPreview, alphaRegistered);
                Assert.Same(alphaPreview, second.Lookup<TestValue>(firstKey).GetOrThrow(alphaKey));
                second.Register(betaKey, beta);
            });
        var builder = new RegistrySetBuilder().Add(bootstrap);

        HolderLookup.Provider result = builder.Build(EmptyProvider());

        Assert.Same(alphaPreview, alphaRegistered);
        Assert.True(alphaPreview!.IsBound());
        Assert.Same(alpha, alphaPreview.Value());
        Assert.Same(alphaPreview, result.LookupOrThrow(firstKey).GetOrThrow(alphaKey));
        Assert.Same(beta, result.LookupOrThrow(secondKey).GetOrThrow(betaKey).Value());
        Assert.Equal(
            new[] { "minecraft:multi_first", "minecraft:multi_second" },
            result.ListRegistryKeys().Select(static key => key.Identifier.ToString()).Order().ToArray());
    }

    [Fact]
    public void Build_merges_multi_registry_bootstrap_with_single_entries()
    {
        ResourceKey<Registry<TestValue>> sharedKey = RegistryKey("multi_shared");
        ResourceKey<Registry<OtherValue>> otherKey = RegistryKey<OtherValue>("multi_other");
        ResourceKey<TestValue> alphaKey = Key(sharedKey, "alpha");
        ResourceKey<TestValue> betaKey = Key(sharedKey, "beta");
        ResourceKey<OtherValue> gammaKey = Key(otherKey, "gamma");
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        var gamma = new OtherValue("gamma");
        var bootstrap = new TestMultiRegistryBootstrap(
            new RegistrySetBuilder.RegistryKeySet().Add(sharedKey).Add(otherKey),
            registries =>
            {
                registries.Get(sharedKey).Register(betaKey, beta);
                registries.Get(otherKey).Register(gammaKey, gamma);
            });
        var builder = new RegistrySetBuilder()
            .Add(sharedKey, context => context.Register(alphaKey, alpha))
            .Add(bootstrap);

        HolderLookup.Provider result = builder.Build(EmptyProvider());
        HolderLookup.RegistryLookup<TestValue> shared = result.LookupOrThrow(sharedKey);

        Assert.Same(alpha, shared.GetOrThrow(alphaKey).Value());
        Assert.Same(beta, shared.GetOrThrow(betaKey).Value());
        Assert.Same(gamma, result.LookupOrThrow(otherKey).GetOrThrow(gammaKey).Value());
    }

    [Fact]
    public void Build_reports_unknown_registry_requested_from_multi_bootstrap()
    {
        ResourceKey<Registry<TestValue>> requestedKey = RegistryKey("multi_requested");
        ResourceKey<Registry<OtherValue>> missingKey = RegistryKey<OtherValue>("multi_missing");
        var bootstrap = new TestMultiRegistryBootstrap(
            new RegistrySetBuilder.RegistryKeySet().Add(requestedKey),
            registries => registries.Get(missingKey));
        var builder = new RegistrySetBuilder().Add(bootstrap);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => builder.Build(EmptyProvider()));
        Assert.Equal("No registry named minecraft:multi_missing", error.Message);
    }

    [Fact]
    public void Build_merges_entries_for_the_same_registry_key()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("builder_merged");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        ResourceKey<TestValue> betaKey = Key(registryKey, "beta");
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        var builder = new RegistrySetBuilder()
            .Add(registryKey, context => context.Register(alphaKey, alpha))
            .Add(registryKey, context => context.Register(betaKey, beta));

        HolderLookup.Provider result = builder.Build(EmptyProvider());
        HolderLookup.RegistryLookup<TestValue> lookup = result.LookupOrThrow(registryKey);

        Assert.Same(alpha, lookup.GetOrThrow(alphaKey).Value());
        Assert.Same(beta, lookup.GetOrThrow(betaKey).Value());
        Assert.Equal(
            new[] { alphaKey, betaKey },
            lookup.ListElementIds().ToArray());
    }

    [Fact]
    public void Build_rejects_registry_key_already_present_in_context()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("builder_conflict");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        var contextRegistry = new MappedRegistry<TestValue>(registryKey, Lifecycle.Stable);
        contextRegistry.Register(alphaKey, new TestValue("alpha"));
        contextRegistry.Freeze();
        HolderLookup.Provider contextProvider =
            HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { contextRegistry });
        var builder = new RegistrySetBuilder().Add(
            registryKey,
            context => context.Register(alphaKey, new TestValue("replacement")));

        ArgumentException error = Assert.Throws<ArgumentException>(() => builder.Build(contextProvider));
        Assert.StartsWith("Multiple entries with same key: " + registryKey + "=", error.Message);
        Assert.Contains(
            " and " + registryKey + "=EmptyTagLookupWrapper[parent=" + contextRegistry + "]",
            error.Message);
    }

    [Fact]
    public void Build_reports_duplicate_registration_errors()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("builder_duplicate");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        var builder = new RegistrySetBuilder().Add(registryKey, context =>
        {
            context.Register(alphaKey, new TestValue("first"));
            context.Register(alphaKey, new TestValue("second"));
        });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => builder.Build(EmptyProvider()));
        Assert.Equal("Errors during registry creation", error.Message);
        AggregateException inner = Assert.IsType<AggregateException>(error.InnerException);
        Assert.Equal(
            "Duplicate registration for " + alphaKey + ", new=second, old=first",
            Assert.Single(inner.InnerExceptions).Message);
    }

    [Fact]
    public void Build_reports_holders_created_but_not_registered()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("builder_missing");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        ResourceKey<TestValue> missingKey = Key(registryKey, "missing");
        var builder = new RegistrySetBuilder().Add(registryKey, context =>
        {
            context.Register(alphaKey, new TestValue("alpha"));
            context.Lookup<TestValue>(registryKey).GetOrThrow(missingKey);
        });

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => builder.Build(EmptyProvider()));
        Assert.Equal("Errors during registry creation", error.Message);
        AggregateException inner = Assert.IsType<AggregateException>(error.InnerException);
        Assert.Equal(
            "No value registered for key minecraft:missing",
            Assert.Single(inner.InnerExceptions).Message);
    }

    [Fact]
    public void Filter_elements_filters_get_and_list_but_keeps_tags()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("filter_test");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        ResourceKey<TestValue> betaKey = Key(registryKey, "beta");
        TagKey<TestValue> tag = Tag(registryKey, "my_tag");
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        var registry = new MappedRegistry<TestValue>(registryKey, Lifecycle.Stable);
        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        Holder<TestValue>.Reference betaHolder = registry.Register(betaKey, beta);
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [alphaHolder, betaHolder],
        });
        registry.Freeze();

        HolderLookup.RegistryLookup<TestValue> filtered = registry.FilterElements(value => value.Name == "alpha");

        Assert.Same(registryKey, filtered.Key());
        Assert.Same(Lifecycle.Stable, filtered.RegistryLifecycle());
        Assert.Same(alphaHolder, filtered.Get(alphaKey));
        Assert.Null(filtered.Get(betaKey));
        Assert.Equal(new[] { alphaHolder }, filtered.ListElements().ToArray());
        Assert.Equal(new[] { alphaKey }, filtered.ListElementIds().ToArray());
        Assert.Same(registry.Get(tag), filtered.Get(tag));
        Assert.Equal(new[] { registry.Get(tag)! }, filtered.ListTags().ToArray());
        Assert.True(filtered.CanSerialize(registry));
        Assert.Throws<ArgumentNullException>(() => registry.FilterElements(null!));
    }

    [Fact]
    public void Empty_tag_wrapper_matches_java()
    {
        ResourceKey<Registry<TestValue>> registryKey = RegistryKey("empty_tag_test");
        ResourceKey<TestValue> alphaKey = Key(registryKey, "alpha");
        TagKey<TestValue> tag = Tag(registryKey, "my_tag");
        var alpha = new TestValue("alpha");
        var registry = new MappedRegistry<TestValue>(registryKey, Lifecycle.Stable);
        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        registry.Freeze();

        HolderLookup.RegistryLookup<TestValue> wrapped =
            EmptyTagLookupWrapper.Wrap<TestValue>(registry);
        Assert.Same(wrapped, EmptyTagLookupWrapper.Wrap<TestValue>(wrapped));
        Assert.Equal(wrapped, EmptyTagLookupWrapper.Wrap<TestValue>(registry));
        Assert.NotSame(registry, wrapped);
        HolderLookup.IRegistryLookup untypedWrapped = EmptyTagLookupWrapper.Wrap((HolderLookup.IRegistryLookup)registry);
        Assert.IsType<EmptyTagLookupWrapper<TestValue>>(untypedWrapped);
        Assert.Equal(wrapped, untypedWrapped);
        Assert.Same(untypedWrapped, EmptyTagLookupWrapper.Wrap(untypedWrapped));
        Assert.Same(untypedWrapped, untypedWrapped.Typed<TestValue>());
        Assert.Null(untypedWrapped.Typed<OtherValue>());
        Assert.Same(registryKey, wrapped.Key());
        Assert.Same(Lifecycle.Stable, wrapped.RegistryLifecycle());
        Assert.Same(alphaHolder, wrapped.GetOrThrow(alphaKey));
        Assert.Equal(new[] { alphaKey }, wrapped.ListElementIds().ToArray());
        Assert.True(wrapped.CanSerialize(registry));
        Assert.False(wrapped.CanSerialize(wrapped));

        HolderSet<TestValue>.Named named = wrapped.GetOrThrow(tag);
        Assert.False(named.IsBound());
        Assert.Equal(
            "Tag " + tag + " can't be dereferenced during construction",
            Assert.Throws<NotSupportedException>(() => named.Size()).Message);
        Assert.NotNull(wrapped.Get(tag));
        Assert.Equal(
            "Tags are not available in datagen",
            Assert.Throws<NotSupportedException>(() => wrapped.ListTags()).Message);

        HolderLookup.Provider provider =
            HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { registry });
        HolderLookup.Provider wrappedProvider = EmptyTagLookupWrapper.Wrap(provider);
        HolderLookup.RegistryLookup<TestValue> wrappedLookup = wrappedProvider.LookupOrThrow(registryKey);
        Assert.IsType<EmptyTagLookupWrapper<TestValue>>(wrappedLookup);
        Assert.Same(wrappedLookup, wrappedProvider.LookupOrThrow(registryKey));
        Assert.Same(alphaHolder, wrappedLookup.GetOrThrow(alphaKey));
        Assert.Equal(
            "Tags are not available in datagen",
            Assert.Throws<NotSupportedException>(() => wrappedLookup.ListTags()).Message);
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record OtherValue(string Name);

    private sealed class TestMultiRegistryBootstrap(
        RegistrySetBuilder.RegistryKeySet requestedRegistries,
        Action<MultiRegistryBootstrap.BootstrapGetter> run) : MultiRegistryBootstrap
    {
        public RegistrySetBuilder.RegistryKeySet RequestedRegistries() => requestedRegistries;

        public void Run(MultiRegistryBootstrap.BootstrapGetter registries) => run(registries);
    }
}
