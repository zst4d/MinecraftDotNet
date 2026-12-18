using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Registry patch building, cloning and intrusive holder behavior, checked
/// against the Java 26.3 <c>RegistrySetBuilder</c>, <c>Cloner</c>,
/// <c>PatchedRegistry</c>, <c>Holder</c> and <c>MappedRegistry</c> sources.
/// </summary>
public class RegistryPatchTests
{
    private static readonly ResourceKey<Registry<string>> PatchKey =
        ResourceKey.CreateRegistryKey<string>(Identifier.Parse("patch_main"));

    private static readonly ResourceKey<Registry<string>> BaseOnlyKey =
        ResourceKey.CreateRegistryKey<string>(Identifier.Parse("patch_base_only"));

    private static ResourceKey<string> Key(ResourceKey<Registry<string>> registry, string path) =>
        ResourceKey.Create(registry, Identifier.WithDefaultNamespace(path));

    private static HolderLookup.Provider EmptyProvider() =>
        HolderLookup.CreateProvider(Array.Empty<HolderLookup.IRegistryLookup>());

    // ---- Cloner ----

    [Fact]
    public void Cloner_clones_values_and_reports_encode_and_decode_errors()
    {
        ResourceKey<Registry<string>> key =
            ResourceKey.CreateRegistryKey<string>(Identifier.Parse("clone_strings"));
        ResourceKey<Registry<List<string>>> listKey =
            ResourceKey.CreateRegistryKey<List<string>>(Identifier.Parse("clone_lists"));
        ResourceKey<Registry<string>> badKey =
            ResourceKey.CreateRegistryKey<string>(Identifier.Parse("clone_bad"));
        ResourceKey<Registry<string>> missingKey =
            ResourceKey.CreateRegistryKey<string>(Identifier.Parse("clone_missing"));
        var factory = new Cloner.Factory()
            .AddCodec(key, Codec.String)
            .AddCodec(listKey, Codec.String.ListOf());
        var provider = EmptyProvider();

        Assert.Equal("alpha", factory.GetCloner(key)!.Clone("alpha", provider, provider));
        Assert.Equal(
            new List<string> { "alpha", "beta" },
            factory.GetCloner(listKey)!.Clone(new List<string> { "alpha", "beta" }, provider, provider));
        Assert.Null(factory.GetCloner(missingKey));

        var decodeFail = new Cloner.Factory().AddCodec(
            badKey,
            Codec.String.ComapFlatMap(
                _ => DataResult<string>.Error("bad decode"),
                value => value));
        Assert.Equal(
            "Failed to decode: bad decode",
            Assert.Throws<InvalidOperationException>(
                () => decodeFail.GetCloner(badKey)!.Clone("alpha", provider, provider)).Message);

        var encodeFail = new Cloner.Factory().AddCodec(
            badKey,
            Codec.String.FlatComapMap(
                value => value,
                _ => DataResult<string>.Error("bad encode")));
        Assert.Equal(
            "Failed to encode: bad encode",
            Assert.Throws<InvalidOperationException>(
                () => encodeFail.GetCloner(badKey)!.Clone("alpha", provider, provider)).Message);
    }

    [Fact]
    public void JavaOps_conversion_and_error_messages_match_java()
    {
        Assert.Equal((byte)7, JavaOps.Instance.ConvertTo(JavaOps.Instance, (byte)7));
        Assert.Equal(
            "Don't know how to convert System.Object",
            Assert.Throws<InvalidOperationException>(
                () => JavaOps.Instance.ConvertTo(NbtOps.Instance, new object())).Message);
        Assert.Equal("Not a number: x", JavaOps.Instance.GetNumberValue("x").ErrorMessage);
        Assert.Equal("Not a boolean: x", JavaOps.Instance.GetBooleanValue("x").ErrorMessage);
        Assert.Equal("Not a string: 7", JavaOps.Instance.GetStringValue(7).ErrorMessage);
        Assert.Equal("Not a list: x", JavaOps.Instance.MergeToList("x", 1).ErrorMessage);
        Assert.Equal(
            "Not a list: x",
            JavaOps.Instance.MergeToList("x", new object[] { 1 }).ErrorMessage);
        Assert.Equal(
            "Not an list: x",
            JavaOps.Instance.GetStream("x").ErrorMessage);
        Assert.Equal(
            "Not a map: x",
            JavaOps.Instance.MergeToMap("x", "key", 1).ErrorMessage);
        Assert.Equal(
            "Not a map: x",
            JavaOps.Instance.MergeToMap("x", MapLike<object>.ForMap(
                Array.Empty<Pair<object, object>>(), JavaOps.Instance)).ErrorMessage);
        var existing = new Dictionary<string, object?> { ["alpha"] = 1 };
        Assert.Same(
            existing,
            JavaOps.Instance.MergeToMap(existing, MapLike<object>.ForMap(
                Array.Empty<Pair<object, object>>(), JavaOps.Instance)).Result());
    }

    // ---- Patch building ----

    [Fact]
    public void BuildPatch_clones_patch_and_base_elements_and_hides_tags()
    {
        ResourceKey<string> alphaKey = Key(PatchKey, "alpha");
        ResourceKey<string> betaKey = Key(PatchKey, "beta");
        ResourceKey<string> gammaKey = Key(PatchKey, "gamma");
        ResourceKey<string> otherKey = Key(BaseOnlyKey, "other");
        var baseRegistry = new MappedRegistry<string>(PatchKey, Lifecycle.Experimental);
        baseRegistry.Register(alphaKey, "base-alpha");
        baseRegistry.Register(gammaKey, "base-gamma");
        baseRegistry.Freeze();
        var baseOnlyRegistry = new MappedRegistry<string>(BaseOnlyKey, Lifecycle.Stable);
        baseOnlyRegistry.Register(otherKey, "base-only");
        baseOnlyRegistry.Freeze();
        HolderLookup.Provider fallback = HolderLookup.CreateProvider(
            new HolderLookup.IRegistryLookup[] { baseRegistry, baseOnlyRegistry });
        var builder = new RegistrySetBuilder().Add(PatchKey, context =>
        {
            context.Register(alphaKey, "patch-alpha");
            context.Register(betaKey, "patch-beta");
        });
        var factory = new Cloner.Factory()
            .AddCodec(PatchKey, Codec.String)
            .AddCodec(BaseOnlyKey, Codec.String);

        RegistrySetBuilder.PatchedRegistries patched =
            builder.BuildPatch(EmptyProvider(), fallback, factory);

        HolderLookup.RegistryLookup<string> patches =
            patched.Patches.LookupOrThrow(PatchKey);
        Assert.Equal("patch-alpha", patches.GetOrThrow(alphaKey).Value());
        Assert.Equal("patch-beta", patches.GetOrThrow(betaKey).Value());
        Assert.Null(patches.Get(gammaKey));
        Assert.Empty(patched.Patches.LookupOrThrow(BaseOnlyKey).ListElements());

        HolderLookup.RegistryLookup<string> full =
            patched.Full.LookupOrThrow(PatchKey);
        Holder<string>.Reference alpha = full.GetOrThrow(alphaKey);
        Assert.False(alpha.IsBound());
        Assert.Equal("patch-alpha", alpha.Value());
        Assert.True(alpha.IsBound());
        Assert.Equal("base-gamma", full.GetOrThrow(gammaKey).Value());
        Assert.Equal(
            "base-only",
            patched.Full.LookupOrThrow(BaseOnlyKey).GetOrThrow(otherKey).Value());
        Assert.Null(full.Get(Key(PatchKey, "missing")));
        Assert.Same(Lifecycle.Experimental, full.RegistryLifecycle());

        TagKey<string> tag = TagKey.Create(PatchKey, Identifier.WithDefaultNamespace("tag"));
        HolderSet<string>.Named named = full.GetOrThrow(tag);
        Assert.False(named.IsBound());
        Assert.Equal(
            "Tag " + tag + " can't be dereferenced during construction",
            Assert.Throws<NotSupportedException>(() => named.Size()).Message);
        Assert.Equal(
            "Tags are not available in datagen",
            Assert.Throws<NotSupportedException>(() => full.ListTags()).Message);
    }

    [Fact]
    public void BuildPatch_reports_missing_cloner()
    {
        ResourceKey<string> alphaKey = Key(PatchKey, "alpha");
        var baseRegistry = new MappedRegistry<string>(PatchKey, Lifecycle.Stable);
        baseRegistry.Freeze();
        HolderLookup.Provider fallback = HolderLookup.CreateProvider(
            new HolderLookup.IRegistryLookup[] { baseRegistry });
        var builder = new RegistrySetBuilder().Add(
            PatchKey,
            context => context.Register(alphaKey, "alpha"));

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => builder.BuildPatch(EmptyProvider(), fallback, new Cloner.Factory()));
        Assert.Equal("No cloner for " + PatchKey.Identifier, error.Message);
    }

    [Fact]
    public void BuildPatch_reports_unbound_patch_reference_missing_from_base()
    {
        ResourceKey<string> missingKey = Key(PatchKey, "missing");
        var baseRegistry = new MappedRegistry<string>(PatchKey, Lifecycle.Stable);
        baseRegistry.Freeze();
        HolderLookup.Provider fallback = HolderLookup.CreateProvider(
            new HolderLookup.IRegistryLookup[] { baseRegistry });
        var builder = new RegistrySetBuilder().Add(PatchKey, context =>
            context.Lookup<string>(PatchKey).GetOrThrow(missingKey));
        var factory = new Cloner.Factory().AddCodec(PatchKey, Codec.String);

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => builder.BuildPatch(EmptyProvider(), fallback, factory));
        Assert.Equal("Errors during registry creation", error.Message);
        AggregateException inner = Assert.IsType<AggregateException>(error.InnerException);
        Assert.Equal(
            "Value " + missingKey.Identifier + " referenced by patched element is not present in base",
            Assert.Single(inner.InnerExceptions).Message);
    }

    // ---- Intrusive holders ----

    [Fact]
    public void Intrusive_holders_bind_on_register_and_freeze()
    {
        ResourceKey<Registry<TestValue>> key =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("intrusive_bind"));
        var registry = new MappedRegistry<TestValue>(key, Lifecycle.Stable, intrusiveHolders: true);
        var alpha = new TestValue("alpha");
        Holder<TestValue>.Reference holder = registry.CreateIntrusiveHolder(alpha);

        Assert.Same(holder, registry.CreateIntrusiveHolder(alpha));
        Assert.False(holder.IsBound());
        Assert.Equal("Reference{null=alpha}", holder.ToString());
        Assert.Equal(
            "Trying to access unbound value 'alpha' from registry " + registry,
            Assert.Throws<InvalidOperationException>(() => holder.Key()).Message);

        ResourceKey<TestValue> alphaKey = ResourceKey.Create(key, Identifier.Parse("alpha"));
        Holder<TestValue>.Reference registered = registry.Register(alphaKey, alpha);

        Assert.Same(holder, registered);
        Assert.Same(alphaKey, holder.Key());
        Assert.True(holder.IsBound());
        Assert.Same(alpha, holder.Value());
        registry.Freeze();
        Assert.Same(alpha, registry.GetValue(alphaKey));
    }

    [Fact]
    public void Intrusive_holders_require_registration_and_block_new_holders()
    {
        ResourceKey<Registry<TestValue>> key =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("intrusive_errors"));
        var registry = new MappedRegistry<TestValue>(key, Lifecycle.Stable, intrusiveHolders: true);
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        ResourceKey<TestValue> alphaKey = ResourceKey.Create(key, Identifier.Parse("alpha"));
        ResourceKey<TestValue> betaKey = ResourceKey.Create(key, Identifier.Parse("beta"));
        Holder<TestValue>.Reference holder = registry.CreateIntrusiveHolder(alpha);
        HolderGetter<TestValue> registrationLookup = registry.CreateRegistrationLookup();

        InvalidOperationException missingHolder = Assert.Throws<InvalidOperationException>(
            () => registry.Register(betaKey, beta));
        Assert.Equal("Missing intrusive holder for " + betaKey + ":" + beta, missingHolder.Message);
        Assert.Equal(
            "This registry can't create new holders without value",
            Assert.Throws<InvalidOperationException>(
                () => registry.CreateRegistrationLookup().Get(betaKey)).Message);
        InvalidOperationException unregistered = Assert.Throws<InvalidOperationException>(
            () => registry.Freeze());
        Assert.StartsWith("Some intrusive holders were not registered: ", unregistered.Message);
        Assert.False(holder.IsBound());
        Assert.Equal(
            "This registry can't create new holders without value",
            Assert.Throws<InvalidOperationException>(
                () => registrationLookup.Get(betaKey)).Message);
        Assert.False(Holder<TestValue>.Reference.CreateIntrusive(registry, null).IsBound());

        var normal = new MappedRegistry<TestValue>(key, Lifecycle.Stable);
        Assert.Equal(
            "This registry can't create intrusive holders",
            Assert.Throws<InvalidOperationException>(
                () => normal.CreateIntrusiveHolder(alpha)).Message);
        Assert.Equal(
            "This registry can't create intrusive holders",
            Assert.Throws<InvalidOperationException>(
                () => normal.CreateIntrusiveHolder(null!)).Message);

        var completed = new MappedRegistry<TestValue>(key, Lifecycle.Stable, intrusiveHolders: true);
        Holder<TestValue>.Reference completedHolder = completed.CreateIntrusiveHolder(alpha);
        completed.Register(alphaKey, alpha);
        completed.Freeze();
        Assert.Same(alpha, completedHolder.Value());
        Assert.Equal(
            "This registry can't create intrusive holders",
            Assert.Throws<InvalidOperationException>(
                () => completed.CreateIntrusiveHolder(beta)).Message);
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }
}
