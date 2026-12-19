using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected behavior comes from the Java 26.3 <c>ResourceKey</c>,
/// <c>RegistrationInfo</c> and <c>MappedRegistry</c> sources: interned keys,
/// insertion-order ids, identity-based duplicate value checks, duplicate
/// location checks, lifecycle folding and freeze validation.
/// </summary>
public class RegistryCoreTests
{
    private static readonly ResourceKey<Registry<TestValue>> TestRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("test"));

    // ---- ResourceKey ----

    [Fact]
    public void CreateRegistryKey_uses_root_registry_name()
    {
        Assert.Equal("minecraft:root", Registries.RootRegistryName.ToString());
        Assert.Equal("minecraft:test", TestRegistryKey.Identifier.ToString());
        Assert.Equal("minecraft:root", TestRegistryKey.Registry.ToString());
        Assert.Equal("ResourceKey[minecraft:root / minecraft:test]", TestRegistryKey.ToString());
    }

    [Fact]
    public void Create_interns_keys_with_the_same_registry_and_identifier()
    {
        ResourceKey<TestValue> first = ResourceKey.Create(TestRegistryKey, Identifier.Parse("alpha"));
        ResourceKey<TestValue> second = ResourceKey.Create(TestRegistryKey, Identifier.Parse("minecraft:alpha"));
        ResourceKey<TestValue> other = ResourceKey.Create(TestRegistryKey, Identifier.Parse("beta"));

        Assert.Same(first, second);
        Assert.NotSame(first, other);
    }

    [Fact]
    public void RegistryKey_returns_interned_key_for_registry()
    {
        ResourceKey<TestValue> key = ResourceKey.Create(TestRegistryKey, Identifier.Parse("alpha"));
        ResourceKey<Registry<TestValue>> registryKey = key.RegistryKey();

        Assert.Same(TestRegistryKey, registryKey);
        Assert.Equal("minecraft:root", registryKey.Registry.ToString());
        Assert.Equal("minecraft:test", registryKey.Identifier.ToString());
    }

    [Fact]
    public void ResourceKey_factories_reject_null_arguments()
    {
        Identifier id = Identifier.Parse("alpha");
        Assert.Throws<ArgumentNullException>(() => ResourceKey.Create<TestValue>(null!, id));
        Assert.Throws<ArgumentNullException>(() => ResourceKey.Create(TestRegistryKey, null!));
        Assert.Throws<ArgumentNullException>(() => ResourceKey.CreateRegistryKey<TestValue>(null!));
    }

    // ---- KnownPack / RegistrationInfo ----

    [Fact]
    public void KnownPack_metadata_matches_java()
    {
        KnownPack vanilla = KnownPack.Vanilla("core");

        Assert.Equal("minecraft", KnownPack.VanillaNamespace);
        Assert.Equal("minecraft", vanilla.Namespace);
        Assert.Equal("core", vanilla.Id);
        Assert.Equal(GameVersion.Minecraft, vanilla.Version);
        Assert.True(vanilla.IsVanilla());
        Assert.Equal("minecraft:core:" + GameVersion.Minecraft, vanilla.ToString());
        Assert.Equal(new KnownPack("minecraft", "core", GameVersion.Minecraft), vanilla);

        var custom = new KnownPack("test", "pack", "1.0");
        Assert.False(custom.IsVanilla());
        Assert.Equal("test:pack:1.0", custom.ToString());
    }

    [Fact]
    public void RegistrationInfo_built_in_is_stable()
    {
        Assert.Same(Lifecycle.Stable, RegistrationInfo.BuiltIn.Lifecycle);
        Assert.Null(RegistrationInfo.BuiltIn.KnownPackInfo);
        Assert.Equal(RegistrationInfo.BuiltIn, new RegistrationInfo(Lifecycle.Stable));
        Assert.Equal(RegistrationInfo.BuiltIn, new RegistrationInfo(null, Lifecycle.Stable));
    }

    [Fact]
    public void RegistrationInfo_stores_known_pack_metadata()
    {
        KnownPack knownPack = KnownPack.Vanilla("core");
        var info = new RegistrationInfo(knownPack, Lifecycle.Stable);

        Assert.Same(knownPack, info.KnownPackInfo);
        Assert.Same(Lifecycle.Stable, info.Lifecycle);
    }

    // ---- MappedRegistry basics ----

    [Fact]
    public void New_registry_is_empty()
    {
        var registry = NewRegistry();

        Assert.Same(TestRegistryKey, registry.Key());
        Assert.Equal(0, registry.Size());
        Assert.True(registry.IsEmpty());
        Assert.Equal(-1, registry.GetId(null));
        Assert.Equal(-1, registry.GetId(new TestValue("alpha")));
        Assert.Null(registry.ById(0));
        Assert.Null(registry.ById(-1));
        Assert.Null(registry.GetValue((ResourceKey<TestValue>?)null));
        Assert.Null(registry.GetValue((Identifier?)null));
        Assert.Null(registry.GetValue(Identifier.Parse("alpha")));
        Assert.Null(registry.GetRegistrationInfo(ResourceKey.Create(TestRegistryKey, Identifier.Parse("alpha"))));
        Assert.Empty(registry);
        Assert.Empty(registry.KeySet());
        Assert.Empty(registry.RegistryKeySet());
        Assert.Empty(registry.EntrySet());
        Assert.Equal("Registry[ResourceKey[minecraft:root / minecraft:test] (Stable)]", registry.ToString());
    }

    [Fact]
    public void Register_assigns_ids_in_insertion_order_and_supports_lookups()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        ResourceKey<TestValue> betaKey = Key("beta");

        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        Holder<TestValue>.Reference betaHolder = registry.Register(betaKey, beta);
        Assert.Same(alphaKey, alphaHolder.Key());
        Assert.Same(betaKey, betaHolder.Key());
        Assert.False(alphaHolder.IsBound());

        Assert.Equal(2, registry.Size());
        Assert.False(registry.IsEmpty());
        Assert.Equal(0, registry.GetId(alpha));
        Assert.Equal(1, registry.GetId(beta));
        Assert.Equal(-1, registry.GetId(null));

        // Java 26.3 binds holder values when the registry freezes.
        registry.Freeze();
        Assert.True(alphaHolder.IsBound());
        Assert.Same(alpha, alphaHolder.Value());
        Assert.Same(alpha, registry.ById(0));
        Assert.Same(beta, registry.ById(1));
        Assert.Null(registry.ById(2));
        Assert.Null(registry.ById(-1));

        Assert.Same(alpha, registry.GetValue(alphaKey));
        Assert.Same(beta, registry.GetValue(Identifier.Parse("beta")));
        Assert.Null(registry.GetValue(Key("missing")));
        Assert.Same(alpha, registry.GetValueOrThrow(alphaKey));
        Assert.Equal(Identifier.Parse("alpha"), registry.GetKey(alpha));
        Assert.Same(alphaKey, registry.GetResourceKey(alpha));
        Assert.Null(registry.GetResourceKey(new TestValue("alpha")));
        Assert.Null(registry.GetKey(new TestValue("alpha")));

        Assert.True(registry.ContainsKey(Identifier.Parse("alpha")));
        Assert.False(registry.ContainsKey(Identifier.Parse("missing")));
        Assert.True(registry.ContainsKey(alphaKey));
        Assert.False(registry.ContainsKey(Key("missing")));

        Assert.Equal(new[] { alpha, beta }, registry.ToArray());
        Assert.Equal(new[] { "minecraft:alpha", "minecraft:beta" }, registry.KeySet().Select(id => id.ToString()).Order().ToArray());
        Assert.Equal(new[] { alphaKey, betaKey }, registry.RegistryKeySet().OrderBy(k => k.Identifier.ToString(), StringComparer.Ordinal).ToArray());
        Assert.Equal(
            new[] { alphaKey, betaKey },
            registry.EntrySet().Select(pair => pair.Key).OrderBy(k => k.Identifier.ToString(), StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void Resource_key_lookups_use_key_identity()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        registry.Register(Key("alpha"), alpha, new RegistrationInfo(Lifecycle.Experimental));

        ResourceKey<TestValue> foreignKey = ForeignKey("other_registry", "alpha");
        Assert.NotSame(Key("alpha"), foreignKey);
        Assert.Equal(Key("alpha").Identifier, foreignKey.Identifier);

        Assert.Null(registry.GetValue(foreignKey));
        Assert.False(registry.ContainsKey(foreignKey));
        Assert.Null(registry.GetRegistrationInfo(foreignKey));
    }

    [Fact]
    public void Register_detects_duplicate_keys_by_identifier()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        registry.Register(Key("alpha"), alpha);

        ResourceKey<TestValue> duplicateIdentifierKey = ForeignKey("other_registry", "alpha");
        Assert.NotSame(Key("alpha"), duplicateIdentifierKey);

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => registry.Register(duplicateIdentifierKey, beta));
        Assert.Equal(
            "Adding duplicate key 'ResourceKey[minecraft:other_registry / minecraft:alpha]' to registry",
            ex.Message);
        Assert.Equal(1, registry.Size());
        Assert.Equal(-1, registry.GetId(beta));
        registry.Freeze();
        Assert.Same(alpha, registry.GetValue(Key("alpha")));
    }

    [Fact]
    public void Register_detects_duplicate_values_by_reference_identity()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        registry.Register(Key("alpha"), alpha);

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => registry.Register(Key("beta"), alpha));
        Assert.Equal("Adding duplicate value 'alpha' to registry", ex.Message);
        Assert.Equal(1, registry.Size());
        Assert.False(registry.ContainsKey(Identifier.Parse("beta")));
    }

    [Fact]
    public void Register_allows_distinct_objects_that_compare_equal()
    {
        var registry = NewRegistry();
        var first = new TestValue("same");
        var second = new TestValue("same");
        Assert.Equal(first, second);
        Assert.NotSame(first, second);

        registry.Register(Key("first"), first);
        registry.Register(Key("second"), second);

        Assert.Equal(2, registry.Size());
        Assert.Equal(0, registry.GetId(first));
        Assert.Equal(1, registry.GetId(second));
        registry.Freeze();
        Assert.Same(first, registry.GetValue(Key("first")));
        Assert.Same(second, registry.GetValue(Key("second")));
    }

    [Fact]
    public void Register_rejects_null_arguments()
    {
        var registry = NewRegistry();
        var value = new TestValue("alpha");
        Assert.Throws<ArgumentNullException>(() => registry.Register(null!, value));
        Assert.Throws<ArgumentNullException>(() => registry.Register(Key("alpha"), null!));
        Assert.Throws<ArgumentNullException>(() => registry.Register(Key("alpha"), value, null!));
        Assert.Equal(0, registry.Size());
    }

    [Fact]
    public void GetValueOrThrow_reports_missing_key()
    {
        var registry = NewRegistry();
        ResourceKey<TestValue> missing = Key("missing");

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => registry.GetValueOrThrow(missing));
        Assert.Equal(
            "Missing key in ResourceKey[minecraft:root / minecraft:test]: ResourceKey[minecraft:test / minecraft:missing]",
            ex.Message);
    }

    // ---- Lifecycle and registration info ----

    [Fact]
    public void Register_folds_registration_lifecycle_and_stores_info()
    {
        Lifecycle initialLifecycle = Lifecycle.Deprecated(1);
        var registry = NewRegistry(initialLifecycle);
        ResourceKey<TestValue> stableKey = Key("stable");
        ResourceKey<TestValue> experimentalKey = Key("experimental");
        var stableInfo = RegistrationInfo.BuiltIn;
        var experimentalInfo = new RegistrationInfo(Lifecycle.Experimental);

        registry.Register(stableKey, new TestValue("stable"), stableInfo);
        Assert.Same(initialLifecycle, registry.RegistryLifecycle());
        Assert.Same(stableInfo, registry.GetRegistrationInfo(stableKey));

        registry.Register(experimentalKey, new TestValue("experimental"), experimentalInfo);
        Assert.Same(Lifecycle.Experimental, registry.RegistryLifecycle());
        Assert.Same(experimentalInfo, registry.GetRegistrationInfo(experimentalKey));

        registry.Register(Key("stable_again"), new TestValue("stable_again"));
        Assert.Same(Lifecycle.Experimental, registry.RegistryLifecycle());
        Assert.Same(RegistrationInfo.BuiltIn, registry.GetRegistrationInfo(Key("stable_again")));
        Assert.Contains("Experimental", registry.ToString());
    }

    // ---- Freeze ----

    [Fact]
    public void Freeze_blocks_registration_and_keeps_reads()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        registry.Register(alphaKey, alpha);

        Assert.Same(registry, registry.Freeze());
        Assert.Same(registry, registry.Freeze());
        Assert.Equal(1, registry.Size());
        Assert.Same(alpha, registry.GetValue(alphaKey));
        Assert.Equal(0, registry.GetId(alpha));
        Assert.True(registry.KeySet().Contains(Identifier.Parse("alpha")));

        ResourceKey<TestValue> betaKey = Key("beta");
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(
            () => registry.Register(betaKey, new TestValue("beta")));
        Assert.Equal(
            "Registry is already frozen (trying to add key ResourceKey[minecraft:test / minecraft:beta])",
            ex.Message);
        Assert.Equal(1, registry.Size());
    }

    [Fact]
    public void Null_checks_throw_argument_null_exception()
    {
        var registry = NewRegistry();
        Assert.Throws<ArgumentNullException>(() => new MappedRegistry<TestValue>(null!, Lifecycle.Stable));
        Assert.Throws<ArgumentNullException>(() => new MappedRegistry<TestValue>(TestRegistryKey, null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetKey(null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetResourceKey(null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetValueOrThrow(null!));
        Assert.Throws<ArgumentNullException>(() => registry.ContainsKey((Identifier)null!));
        Assert.Throws<ArgumentNullException>(() => registry.ContainsKey((ResourceKey<TestValue>)null!));
        Assert.Throws<ArgumentNullException>(() => registry.GetRegistrationInfo(null!));
    }

    private static MappedRegistry<TestValue> NewRegistry(Lifecycle? lifecycle = null) =>
        new(TestRegistryKey, lifecycle ?? Lifecycle.Stable);

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static ResourceKey<TestValue> ForeignKey(string registryPath, string path)
    {
        ResourceKey<Registry<TestValue>> registryKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.WithDefaultNamespace(registryPath));
        return ResourceKey.Create(registryKey, Identifier.WithDefaultNamespace(path));
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }
}