using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Behavior checked against the Java 26.3 <c>BootstrapRegistry</c>,
/// <c>HolderLookup.Provider</c> and <c>Registries</c> sources.
/// </summary>
public class BootstrapRegistryTests
{
    private static readonly ResourceKey<Registry<TestValue>> TestRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("bootstrap_test"));

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static TagKey<TestValue> Tag(string path) =>
        TagKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static Holder<TestValue>.Reference RequireHolder(Holder<TestValue>.Reference? holder)
    {
        Assert.NotNull(holder);
        return holder!;
    }

    private static HolderSet<TestValue>.Named RequireTag(HolderSet<TestValue>.Named? tag)
    {
        Assert.NotNull(tag);
        return tag!;
    }

    [Fact]
    public void Bootstrap_registry_creates_holders_and_empty_tags_before_freeze()
    {
        var registry = new BootstrapRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        ResourceKey<TestValue> alphaKey = Key("alpha");
        ResourceKey<TestValue> betaKey = Key("beta");
        TagKey<TestValue> tag = Tag("my_tag");

        Assert.Same(TestRegistryKey, registry.Key());
        Assert.Same(Lifecycle.Stable, registry.RegistryLifecycle());

        Holder<TestValue>.Reference alpha = RequireHolder(registry.Get(alphaKey));
        Holder<TestValue>.Reference alphaAgain = RequireHolder(registry.Get(alphaKey));
        Holder<TestValue>.Reference beta = RequireHolder(registry.Get(betaKey));
        Assert.Same(alpha, alphaAgain);
        Assert.NotSame(alpha, beta);
        Assert.Same(alphaKey, alpha.Key());
        Assert.False(alpha.IsBound());
        Assert.True(alpha.CanSerializeIn(registry));
        Assert.False(alpha.CanSerializeIn(new BootstrapRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable)));

        HolderSet<TestValue>.Named named = RequireTag(registry.Get(tag));
        Assert.Same(named, registry.Get(tag));
        Assert.False(named.IsBound());
        Assert.Same(tag, named.Key());
        Assert.Equal("NamedSet(" + tag + ")[null]", named.ToString());
        NotSupportedException tagError = Assert.Throws<NotSupportedException>(() => named.Size());
        Assert.Equal("Tag " + tag + " can't be dereferenced during construction", tagError.Message);
        NotSupportedException sameTagError = Assert.Throws<NotSupportedException>(() => named.Get(0));
        Assert.Equal(tagError.Message, sameTagError.Message);

        Assert.Equal(
            "List is not available during bootstrap",
            Assert.Throws<NotSupportedException>(() => registry.ListElements()).Message);
        Assert.Equal(
            "List is not available during bootstrap",
            Assert.Throws<NotSupportedException>(() => registry.ListTags()).Message);
    }

    [Fact]
    public void Bootstrap_registry_freeze_snapshots_elements_and_tags()
    {
        var registry = new BootstrapRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        ResourceKey<TestValue> alphaKey = Key("alpha");
        ResourceKey<TestValue> betaKey = Key("beta");
        TagKey<TestValue> tag = Tag("my_tag");
        Holder<TestValue>.Reference alpha = RequireHolder(registry.Get(alphaKey));
        Holder<TestValue>.Reference beta = RequireHolder(registry.Get(betaKey));
        HolderSet<TestValue>.Named named = RequireTag(registry.Get(tag));

        registry.Freeze();
        registry.Freeze();

        Assert.Same(alpha, registry.Get(alphaKey));
        Assert.Same(beta, registry.Get(betaKey));
        Assert.Null(registry.Get(Key("missing")));
        Assert.Same(named, registry.Get(tag));
        Assert.Null(registry.Get(Tag("missing_tag")));
        Assert.False(named.IsBound());

        Holder<TestValue>.Reference[] elements = registry.ListElements().ToArray();
        Assert.Equal(2, elements.Length);
        Assert.Contains(alpha, elements);
        Assert.Contains(beta, elements);
        Assert.Same(named, Assert.Single(registry.ListTags()));

        Assert.Equal(
            "Registry is already frozen",
            Assert.Throws<NotSupportedException>(() => registry.RemoveIf(_ => true)).Message);
    }

    [Fact]
    public void Bootstrap_registry_remove_if_removes_only_holders_before_freeze()
    {
        var registry = new BootstrapRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        ResourceKey<TestValue> alphaKey = Key("alpha");
        ResourceKey<TestValue> betaKey = Key("beta");
        TagKey<TestValue> tag = Tag("my_tag");
        Assert.Throws<ArgumentNullException>(() => registry.RemoveIf(null!));

        Holder<TestValue>.Reference alpha = RequireHolder(registry.Get(alphaKey));
        Holder<TestValue>.Reference beta = RequireHolder(registry.Get(betaKey));
        HolderSet<TestValue>.Named named = RequireTag(registry.Get(tag));

        registry.RemoveIf(holder => ReferenceEquals(holder, alpha));
        registry.Freeze();

        Assert.Null(registry.Get(alphaKey));
        Assert.Same(beta, registry.Get(betaKey));
        Assert.Same(named, registry.Get(tag));
        Assert.Equal(new[] { beta }, registry.ListElements().ToArray());
        Assert.Same(named, Assert.Single(registry.ListTags()));
    }

    [Fact]
    public void Provider_lists_registries_and_folds_lifecycles()
    {
        ResourceKey<Registry<TestValue>> stableKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("stable"));
        ResourceKey<Registry<TestValue>> experimentalKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("experimental"));
        ResourceKey<Registry<TestValue>> missingKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("missing"));
        var stable = new MappedRegistry<TestValue>(stableKey, Lifecycle.Stable);
        var experimental = new BootstrapRegistry<TestValue>(experimentalKey, Lifecycle.Experimental);

        HolderLookup.Provider provider = HolderLookup.CreateProvider(
            new HolderLookup.IRegistryLookup[] { stable, experimental });

        Assert.Equal(
            new[] { "minecraft:stable", "minecraft:experimental" },
            provider.ListRegistryKeys().Select(static key => key.Identifier.ToString()).ToArray());
        Assert.Same(stable, provider.Lookup(stableKey));
        Assert.Same(experimental, provider.Lookup(experimentalKey));
        Assert.Same(stable, provider.LookupRegistry(stableKey));
        Assert.Null(provider.Lookup(missingKey));
        Assert.Null(provider.LookupRegistry(missingKey));

        HolderLookup.IRegistryLookup[] lookups = provider.ListRegistries().ToArray();
        Assert.Equal(2, lookups.Length);
        Assert.Same(stableKey, lookups[0].RegistryKey);
        Assert.Same(Lifecycle.Stable, lookups[0].RegistryLifecycle());
        Assert.Same(experimentalKey, lookups[1].RegistryKey);
        Assert.Same(Lifecycle.Experimental, lookups[1].RegistryLifecycle());

        Assert.Same(Lifecycle.Experimental, provider.AllRegistriesLifecycle());
        Assert.Equal(
            "Registry minecraft:missing not found",
            Assert.Throws<InvalidOperationException>(() => provider.LookupOrThrow(missingKey)).Message);

        HolderLookup.Provider empty =
            HolderLookup.CreateProvider(Array.Empty<HolderLookup.IRegistryLookup>());
        Assert.Empty(empty.ListRegistryKeys());
        Assert.Empty(empty.ListRegistries());
        Assert.Same(Lifecycle.Stable, empty.AllRegistriesLifecycle());

        var duplicate = new BootstrapRegistry<TestValue>(stableKey, Lifecycle.Stable);
        InvalidOperationException duplicateError = Assert.Throws<InvalidOperationException>(
            () => HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { stable, duplicate }));
        Assert.StartsWith(
            "Duplicate key " + stableKey + " (attempted merging values " + stable +
            " and " + duplicate + ")",
            duplicateError.Message);
        Assert.Throws<ArgumentNullException>(
            () => HolderLookup.CreateProvider(new HolderLookup.IRegistryLookup[] { null! }));
        Assert.Throws<ArgumentNullException>(() => HolderLookup.CreateProvider(null!));
    }

    [Fact]
    public void Registries_exposes_custom_stat_and_directory_helpers()
    {
        Assert.Equal(Identifier.WithDefaultNamespace("custom_stat"), Registries.CustomStat.Identifier);
        Assert.Equal(Registries.RootRegistryName, Registries.CustomStat.Registry);
        Assert.Same(
            ResourceKey.CreateRegistryKey<Identifier>(Identifier.Parse("custom_stat")),
            Registries.CustomStat);
        Assert.Equal("custom_stat", Registries.ElementsDirPath(Registries.CustomStat));
        Assert.Equal("tags/custom_stat", Registries.TagsDirPath(Registries.CustomStat));
        Assert.Equal("components/custom_stat", Registries.ComponentsDirPath(Registries.CustomStat));

        ResourceKey<Registry<TestValue>> nested =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("worldgen/test"));
        Assert.Equal("tags/worldgen/test", Registries.TagsDirPath(nested));
        Assert.Throws<ArgumentNullException>(() => Registries.ElementsDirPath(null!));
        Assert.Throws<ArgumentNullException>(() => Registries.TagsDirPath(null!));
        Assert.Throws<ArgumentNullException>(() => Registries.ComponentsDirPath(null!));
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }
}
