using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Holder, HolderSet, IdMap/IdMapper, DefaultedMappedRegistry and tag binding
/// behavior, checked against the Java 26.3 core registry sources.
/// </summary>
public class RegistryHolderTests
{
    private static readonly ResourceKey<Registry<TestValue>> TestRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("test"));

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static TagKey<TestValue> Tag(ResourceKey<Registry<TestValue>> registry, string path) =>
        TagKey.Create(registry, Identifier.Parse(path));

    private static MappedRegistry<TestValue> NewRegistry(Lifecycle? lifecycle = null) =>
        new(TestRegistryKey, lifecycle ?? Lifecycle.Stable);

    // ---- Holder.Reference ----

    [Fact]
    public void Reference_holder_is_unbound_until_registry_freezes()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        Holder<TestValue>.Reference holder = registry.Register(alphaKey, alpha);

        Assert.Same(alphaKey, holder.Key());
        Assert.Same(holder, registry.Get(alphaKey));
        Assert.Same(holder, registry.Get(Identifier.Parse("alpha")));
        Assert.Same(holder, registry.Get(0));
        Assert.False(holder.IsBound());

        InvalidOperationException valueError = Assert.Throws<InvalidOperationException>(() => holder.Value());
        Assert.Equal(
            "Trying to access unbound value 'ResourceKey[minecraft:test / minecraft:alpha]' " +
            "from registry Registry[ResourceKey[minecraft:root / minecraft:test] (Stable)]",
            valueError.Message);
        Assert.Throws<InvalidOperationException>(() => registry.GetValue(alphaKey));
        Assert.Throws<InvalidOperationException>(() => registry.GetValue(Identifier.Parse("alpha")));
        Assert.Throws<InvalidOperationException>(() => registry.ById(0));
        Assert.Throws<InvalidOperationException>(() => registry.ToArray());

        registry.Freeze();

        Assert.True(holder.IsBound());
        Assert.Same(alpha, holder.Value());
        Assert.Same(alpha, registry.GetValue(alphaKey));
        Assert.Same(alpha, registry.ById(0));
        Assert.Equal(new[] { alpha }, registry.ToArray());
    }

    [Fact]
    public void Direct_holder_matches_java_value_semantics()
    {
        var alpha = new TestValue("alpha");
        Holder<TestValue> direct = Holder.Direct(alpha);
        Holder<TestValue> equalDirect = Holder.Direct(new TestValue("alpha"));
        Holder<TestValue> otherDirect = Holder.Direct(new TestValue("beta"));

        Assert.Same(alpha, direct.Value());
        Assert.True(direct.IsBound());
        Assert.Equal(HolderKind.Direct, direct.Kind());
        Assert.Null(direct.UnwrapKey());
        Assert.Empty(direct.Tags());
        Assert.Equal("[unregistered]", direct.GetRegisteredName());
        Assert.Null(direct.GetRegisteredNameIfPresent());
        Assert.Equal("Direct{alpha}", direct.ToString());
        Assert.True(direct.CanSerializeIn(NewRegistry()));

        Assert.False(direct.Is(Identifier.Parse("alpha")));
        Assert.False(direct.Is(Key("alpha")));
        Assert.False(direct.Is(_ => true));
        Assert.False(direct.Is(Tag(TestRegistryKey, "alpha")));
        Assert.True(direct.Is(equalDirect));
        Assert.False(direct.Is(otherDirect));

        Assert.Equal(direct, equalDirect);
        Assert.Equal(direct.GetHashCode(), equalDirect.GetHashCode());
        Assert.Equal(
            unchecked(31 * alpha.GetHashCode() + direct.Components().GetHashCode()),
            direct.GetHashCode());
        Assert.NotEqual(direct, otherDirect);
    }

    [Fact]
    public void Reference_holder_answers_key_identity_and_registry_checks()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var alphaKey = Key("alpha");
        Holder<TestValue>.Reference holder = registry.Register(alphaKey, alpha);
        registry.Freeze();

        Assert.Equal(HolderKind.Reference, holder.Kind());
        Assert.Same(alphaKey, holder.UnwrapKey());
        Assert.Equal("minecraft:alpha", holder.GetRegisteredName());
        Assert.Equal("Reference{ResourceKey[minecraft:test / minecraft:alpha]=alpha}", holder.ToString());

        Assert.True(holder.Is(alphaKey));
        Assert.False(holder.Is(Key("beta")));
        Assert.True(holder.Is(Identifier.Parse("alpha")));
        Assert.False(holder.Is(Identifier.Parse("beta")));
        Assert.True(holder.Is(key => ReferenceEquals(key, alphaKey)));
        Assert.False(holder.Is(key => ReferenceEquals(key, Key("beta"))));
        Assert.True(holder.Is(holder));
        Assert.False(holder.Is(Holder.Direct(alpha)));

        Assert.True(holder.CanSerializeIn(registry));
        var otherRegistry = NewRegistry();
        Assert.False(holder.CanSerializeIn(otherRegistry));
    }

    [Fact]
    public void Registry_getters_wrap_random_and_any_match_java()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        Holder<TestValue>.Reference alphaHolder = registry.Register(Key("alpha"), alpha);
        registry.Freeze();

        Assert.Same(alphaHolder, registry.GetAny());
        Assert.Same(alphaHolder, registry.WrapAsHolder(alpha));
        Holder<TestValue> direct = registry.WrapAsHolder(new TestValue("alpha"));
        Assert.IsType<Holder<TestValue>.Direct>(direct);
        Assert.Equal(alpha, direct.Value());
        Assert.Null(registry.Get(1));
        Assert.Null(registry.Get(Identifier.Parse("missing")));
        Assert.Null(registry.Get(Key("missing")));

        RandomSource random = RandomSource.Create(1234L);
        Holder<TestValue>.Reference? picked = registry.GetRandom(random);
        Assert.Same(alphaHolder, picked);

        var empty = NewRegistry();
        Assert.Null(empty.GetAny());
        Assert.Null(empty.GetRandom(random));
        Assert.Throws<ArgumentNullException>(() => registry.GetRandom(null!));
        Assert.Throws<ArgumentNullException>(() => registry.Get((Identifier)null!));
        Assert.Throws<ArgumentNullException>(() => registry.Get((ResourceKey<TestValue>)null!));
    }

    [Fact]
    public void Registry_random_picks_registered_holders()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        Holder<TestValue>.Reference alphaHolder = registry.Register(Key("alpha"), alpha);
        Holder<TestValue>.Reference betaHolder = registry.Register(Key("beta"), beta);
        registry.Freeze();

        RandomSource random = RandomSource.Create(42L);
        for (int i = 0; i < 20; i++)
        {
            Holder<TestValue>.Reference? picked = registry.GetRandom(random);
            Assert.True(ReferenceEquals(picked, alphaHolder) || ReferenceEquals(picked, betaHolder));
        }
    }

    // ---- Registration lookup and tags ----

    [Fact]
    public void Registration_lookup_creates_unbound_holders_and_tags()
    {
        var registry = NewRegistry();
        HolderGetter<TestValue> lookup = registry.CreateRegistrationLookup();
        ResourceKey<TestValue> missingKey = Key("missing");
        TagKey<TestValue> tag = Tag(TestRegistryKey, "tag");

        Holder<TestValue>.Reference holder = lookup.GetOrThrow(missingKey);
        Assert.Same(missingKey, holder.Key());
        Assert.False(holder.IsBound());
        Assert.Same(holder, lookup.Get(missingKey));

        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);
        Assert.False(named.IsBound());
        Assert.Same(named, lookup.Get(tag));

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => registry.Freeze());
        Assert.Equal(
            "Unbound values in registry ResourceKey[minecraft:root / minecraft:test]: [minecraft:missing]",
            ex.Message);
    }

    [Fact]
    public void Registration_lookup_holder_is_reused_by_register_and_tags()
    {
        var registry = NewRegistry();
        HolderGetter<TestValue> lookup = registry.CreateRegistrationLookup();
        ResourceKey<TestValue> alphaKey = Key("alpha");
        Holder<TestValue>.Reference placeholder = lookup.GetOrThrow(alphaKey);
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [placeholder],
        });

        var alpha = new TestValue("alpha");
        Holder<TestValue>.Reference registered = registry.Register(alphaKey, alpha);

        Assert.Same(placeholder, registered);
        registry.Freeze();
        Assert.Same(alpha, placeholder.Value());
        Assert.True(placeholder.Is(tag));
        Assert.Same(named, registry.Get(tag));
    }

    [Fact]
    public void Freeze_rejects_unbound_tags()
    {
        var registry = NewRegistry();
        HolderGetter<TestValue> lookup = registry.CreateRegistrationLookup();
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);
        registry.Register(Key("alpha"), new TestValue("alpha"));

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => registry.Freeze());
        Assert.Equal(
            "Unbound tags in registry ResourceKey[minecraft:root / minecraft:test]: [minecraft:my_tag]",
            ex.Message);
        Assert.False(named.IsBound());
    }

    [Fact]
    public void Bind_tags_sets_membership_and_holder_tags_on_freeze()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        Holder<TestValue>.Reference alphaHolder = registry.Register(Key("alpha"), alpha);
        Holder<TestValue>.Reference betaHolder = registry.Register(Key("beta"), beta);
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [alphaHolder, betaHolder],
        });

        InvalidOperationException tagAccess = Assert.Throws<InvalidOperationException>(() => registry.Get(tag));
        Assert.Equal("Tags not bound, trying to access TagKey[minecraft:test / minecraft:my_tag]", tagAccess.Message);
        Assert.Equal("Tags not bound", Assert.Throws<InvalidOperationException>(() => registry.ListTags()).Message);
        Assert.Equal("Tags not bound", Assert.Throws<InvalidOperationException>(() => alphaHolder.Is(tag)).Message);
        Assert.Equal("Tags not bound", Assert.Throws<InvalidOperationException>(() => alphaHolder.Tags()).Message);

        registry.Freeze();

        HolderSet<TestValue>.Named named = Assert.IsType<HolderSet<TestValue>.Named>(registry.Get(tag));
        Assert.True(named.IsBound());
        Assert.Same(tag, named.Key());
        Assert.Same(tag, named.UnwrapKey());
        Assert.Equal(2, named.Size());
        Assert.Same(alphaHolder, named.Get(0));
        Assert.Same(betaHolder, named.Get(1));
        Assert.True(named.Contains(alphaHolder));
        Assert.True(named.Contains(betaHolder));
        Assert.Equal(new Holder<TestValue>[] { alphaHolder, betaHolder }, named.ToArray());
        Assert.Equal("NamedSet(TagKey[minecraft:test / minecraft:my_tag])[[Reference{" +
            "ResourceKey[minecraft:test / minecraft:alpha]=alpha}, Reference{" +
            "ResourceKey[minecraft:test / minecraft:beta]=beta}]]", named.ToString());

        Assert.True(alphaHolder.Is(tag));
        Assert.True(betaHolder.Is(tag));
        Assert.Equal(new[] { tag }, alphaHolder.Tags());
        Assert.Same(named, registry.Get(tag));
        Assert.Equal(new[] { named }, registry.ListTags());
        Assert.Same(named, registry.GetOrThrow(tag));
        Assert.True(named.CanSerializeIn(registry));
        Assert.False(named.CanSerializeIn(NewRegistry()));
    }

    [Fact]
    public void Freeze_rejects_direct_and_foreign_tag_elements()
    {
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");

        var directRegistry = NewRegistry();
        directRegistry.Register(Key("alpha"), new TestValue("alpha"));
        directRegistry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [Holder.Direct(new TestValue("alpha"))],
        });
        InvalidOperationException directError =
            Assert.Throws<InvalidOperationException>(() => directRegistry.Freeze());
        Assert.Equal(
            "Found direct holder Direct{alpha} value in tag TagKey[minecraft:test / minecraft:my_tag]",
            directError.Message);

        var registry = NewRegistry();
        registry.Register(Key("alpha"), new TestValue("alpha"));
        var foreignRegistry = NewRegistry();
        Holder<TestValue>.Reference foreignHolder =
            foreignRegistry.Register(Key("alpha"), new TestValue("alpha"));
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [foreignHolder],
        });
        InvalidOperationException foreignError =
            Assert.Throws<InvalidOperationException>(() => registry.Freeze());
        Assert.Equal(
            "Can't create named set TagKey[minecraft:test / minecraft:my_tag] containing value " +
            "Reference{ResourceKey[minecraft:test / minecraft:alpha]=null} from outside registry " +
            "Registry[ResourceKey[minecraft:root / minecraft:test] (Stable)]",
            foreignError.Message);
    }

    [Fact]
    public void Bind_all_tags_to_empty_binds_created_tags()
    {
        var registry = NewRegistry();
        registry.Register(Key("alpha"), new TestValue("alpha"));
        HolderGetter<TestValue> lookup = registry.CreateRegistrationLookup();
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);

        registry.BindAllTagsToEmpty();
        registry.Freeze();

        Assert.True(named.IsBound());
        Assert.Equal(0, named.Size());
        Assert.False(named.Contains(Holder.Direct(new TestValue("alpha"))));
        Assert.Equal("NamedSet(TagKey[minecraft:test / minecraft:my_tag])[[]]", named.ToString());
    }

    // ---- HolderSet ----

    [Fact]
    public void HolderSet_direct_and_empty_match_java()
    {
        Holder<TestValue> alpha = Holder.Direct(new TestValue("alpha"));
        Holder<TestValue> beta = Holder.Direct(new TestValue("beta"));
        HolderSet<TestValue> empty = HolderSet.Empty<TestValue>();
        HolderSet<TestValue>.Direct first = HolderSet.Direct(alpha, beta);
        HolderSet<TestValue>.Direct second =
            HolderSet.Direct<TestValue>((IEnumerable<Holder<TestValue>>)new[] { alpha, beta });
        HolderSet<TestValue>.Direct reversed =
            HolderSet.Direct<TestValue>((IEnumerable<Holder<TestValue>>)new[] { beta, alpha });

        Assert.True(empty.IsBound());
        Assert.Equal(0, empty.Size());
        Assert.Empty(empty);
        Assert.Null(empty.GetRandomElement(RandomSource.Create(0L)));
        Assert.False(empty.Contains(alpha));
        Assert.Null(empty.UnwrapKey());
        Assert.Equal("DirectSet[[]]", empty.ToString());
        Assert.Same(empty, HolderSet.Empty<TestValue>());
        Assert.Equal(1, empty.GetHashCode());
        Assert.Equal(empty, HolderSet.Direct<TestValue>());
        Assert.NotSame(empty, HolderSet.Direct<TestValue>());
        Assert.Equal(1, HolderSet.Direct<TestValue>().GetHashCode());

        Assert.Equal(2, first.Size());
        Assert.Same(alpha, first.Get(0));
        Assert.Same(beta, first.Get(1));
        Assert.True(first.Contains(alpha));
        Assert.False(first.Contains(Holder.Direct(new TestValue("gamma"))));
        Assert.Equal(new[] { alpha, beta }, first.ToArray());
        Assert.Equal(first, second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(
            unchecked(31 * (31 + alpha.GetHashCode()) + beta.GetHashCode()),
            first.GetHashCode());
        Assert.NotEqual(first, reversed);
        Assert.Equal("DirectSet[[Direct{alpha}, Direct{beta}]]", first.ToString());
        Assert.True(first.CanSerializeIn(NewRegistry()));

        Holder<TestValue>? picked = first.GetRandomElement(RandomSource.Create(7L));
        Assert.True(ReferenceEquals(picked, alpha) || ReferenceEquals(picked, beta));

        E[] elements = [new("alpha"), new("beta")];
        var factory = HolderSet.Direct<TestValue, E>(element => element.Name switch
        {
            "alpha" => alpha,
            _ => beta,
        }, elements);
        Assert.Same(alpha, factory.Get(0));
        Assert.Same(beta, factory.Get(1));
        Assert.Throws<ArgumentOutOfRangeException>(() => first.Get(2));
    }

    [Fact]
    public void HolderSet_named_unbound_access_and_binding_match_java()
    {
        var registry = NewRegistry();
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        HolderGetter<TestValue> lookup = registry.CreateRegistrationLookup();
        HolderSet<TestValue>.Named named = lookup.GetOrThrow(tag);
        Holder<TestValue> alpha = Holder.Direct(new TestValue("alpha"));

        Assert.False(named.IsBound());
        Assert.Same(tag, named.UnwrapKey());
        Assert.False(named.Contains(alpha));
        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => named.Size());
        Assert.Equal(
            "Trying to access unbound tag 'TagKey[minecraft:test / minecraft:my_tag]' from registry " +
            "Registry[ResourceKey[minecraft:root / minecraft:test] (Stable)]",
            ex.Message);
        Assert.Equal("NamedSet(TagKey[minecraft:test / minecraft:my_tag])[null]", named.ToString());

        // Bind the tag through BindTags, then freeze.
        registry.Register(Key("alpha"), new TestValue("alpha"));
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [],
        });
        registry.Freeze();
        Assert.True(named.IsBound());
        Assert.Equal(0, named.Size());
        Assert.Equal("NamedSet(TagKey[minecraft:test / minecraft:my_tag])[[]]", named.ToString());
    }

    [Fact]
    public void Concrete_adapters_expose_interface_defaults()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [alphaHolder],
        });
        registry.Freeze();

        Assert.Same(alphaHolder, registry.GetOrThrow(alphaKey));
        Assert.Equal(
            "Missing element " + Key("missing"),
            Assert.Throws<InvalidOperationException>(() => registry.GetOrThrow(Key("missing"))).Message);
        Assert.Equal(new[] { alpha }, registry.Stream().ToArray());
        Assert.Equal(new[] { alphaKey }, registry.ListElementIds().ToArray());
        Assert.Equal(new[] { tag }, registry.ListTagIds().ToArray());
        Assert.Same(alphaHolder, registry.GetRandomElementOf(tag, RandomSource.Create(1L)));
    }

    [Fact]
    public void HolderLookup_provider_adapters_delegate_to_lookup()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        TagKey<TestValue> tag = Tag(TestRegistryKey, "my_tag");
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [tag] = [alphaHolder],
        });
        registry.Freeze();
        var provider = new TestProvider(registry);

        Assert.Same(registry, provider.LookupOrThrow(TestRegistryKey));
        Assert.Same(registry, provider.Lookup(TestRegistryKey));
        Assert.Same(alphaHolder, provider.Get(alphaKey));
        Assert.Same(alphaHolder, provider.GetOrThrow(alphaKey));
        Assert.Same(registry.Get(tag), provider.Get(tag));
        Assert.Same(registry.Get(tag), provider.GetOrThrow(tag));
        Assert.Null(provider.Get(Tag(TestRegistryKey, "missing")));
        Assert.Equal(
            "Missing element " + Key("missing"),
            Assert.Throws<InvalidOperationException>(() => provider.GetOrThrow(Key("missing"))).Message);
        Assert.Equal(
            "Missing tag " + Tag(TestRegistryKey, "missing"),
            Assert.Throws<InvalidOperationException>(
                () => provider.GetOrThrow(Tag(TestRegistryKey, "missing"))).Message);

        ResourceKey<Registry<TestValue>> otherRegistry =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("other"));
        Assert.Null(provider.Lookup(otherRegistry));
        Assert.Equal(
            "Registry minecraft:other not found",
            Assert.Throws<InvalidOperationException>(() => provider.LookupOrThrow(otherRegistry)).Message);
    }

    // ---- IdMap / IdMapper ----

    [Fact]
    public void IdMapper_assigns_strings_and_filters_gaps()
    {
        var mapper = new IdMapper<TestValue>();
        var first = new TestValue("first");
        var second = new TestValue("second");
        var third = new TestValue("third");

        Assert.Equal(IdMap<TestValue>.Default, mapper.GetId(null));
        Assert.Equal(-1, mapper.GetId(first));
        mapper.Add(first);
        mapper.AddMapping(second, 5);
        mapper.Add(third);

        Assert.Equal(0, mapper.GetId(first));
        Assert.Equal(5, mapper.GetId(second));
        Assert.Equal(6, mapper.GetId(third));
        Assert.Equal(-1, mapper.GetId(new TestValue("unknown")));
        Assert.Same(first, mapper.ById(0));
        Assert.Null(mapper.ById(1));
        Assert.Same(second, mapper.ById(5));
        Assert.Same(third, mapper.ById(6));
        Assert.Null(mapper.ById(-1));
        Assert.Null(mapper.ById(7));
        Assert.True(mapper.Contains(5));
        Assert.False(mapper.Contains(1));
        Assert.Equal(3, mapper.Size());
        Assert.Equal(new[] { first, second, third }, mapper.ToArray());
        Assert.Same(second, mapper.ByIdOrThrow(5));
        Assert.Equal("No value with id 9", Assert.Throws<ArgumentException>(() => mapper.ByIdOrThrow(9)).Message);
        ArgumentException idError = Assert.Throws<ArgumentException>(
            () => mapper.GetIdOrThrow(new TestValue("unknown")));
        Assert.StartsWith("Can't find id for 'unknown' in map ", idError.Message);
    }

    [Fact]
    public void IdMap_throws_via_mapped_registry()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        registry.Register(Key("alpha"), alpha);
        registry.Freeze();

        Assert.Same(alpha, registry.ByIdOrThrow(0));
        Assert.Equal(0, registry.GetIdOrThrow(alpha));
        Assert.Equal("No value with id 3", Assert.Throws<ArgumentException>(() => registry.ByIdOrThrow(3)).Message);
        ArgumentException ex = Assert.Throws<ArgumentException>(
            () => registry.GetIdOrThrow(new TestValue("gamma")));
        Assert.Equal(
            "Can't find id for 'gamma' in map Registry[ResourceKey[minecraft:root / minecraft:test] (Stable)]",
            ex.Message);
    }

    // ---- DefaultedMappedRegistry ----

    [Fact]
    public void Defaulted_registry_falls_back_to_default_value()
    {
        var registry = new DefaultedMappedRegistry<TestValue>("default", TestRegistryKey, Lifecycle.Stable);
        var other = new TestValue("other");
        var defaulted = new TestValue("default");
        Holder<TestValue>.Reference otherHolder = registry.Register(Key("other"), other);
        Holder<TestValue>.Reference defaultHolder = registry.Register(Key("default"), defaulted);

        Assert.Equal(Identifier.Parse("minecraft:default"), registry.GetDefaultKey());
        Assert.Same(defaultHolder, registry.GetAny());
        Assert.Equal(Identifier.Parse("minecraft:other"), registry.GetKey(other));
        Assert.Equal(Identifier.Parse("minecraft:default"), registry.GetKey(new TestValue("unknown")));

        registry.Freeze();

        Assert.Same(other, registry.ById(0));
        Assert.Same(defaulted, registry.ById(99));
        Assert.Same(defaulted, registry.ById(-1));
        Assert.Equal(0, registry.GetId(other));
        Assert.Equal(1, registry.GetId(new TestValue("unknown")));
        Assert.Same(otherHolder, registry.Get(0));
        Assert.Same(other, registry.GetValue(Identifier.Parse("minecraft:other")));
        Assert.Same(defaulted, registry.GetValue(Identifier.Parse("missing")));
        Assert.Same(defaulted, registry.GetValue((Identifier?)null));
        Assert.Null(registry.GetOptional(Identifier.Parse("missing")));
        Assert.Same(other, registry.GetOptional(Identifier.Parse("other")));
        Registry<TestValue> asRegistry = registry;
        MappedRegistry<TestValue> asMapped = registry;
        Assert.Null(asRegistry.GetOptional(Identifier.Parse("missing")));
        Assert.Same(other, asRegistry.GetOptional(Identifier.Parse("other")));
        Assert.Null(asMapped.GetOptional(Identifier.Parse("missing")));
        Assert.Same(other, asMapped.GetOptional(Identifier.Parse("other")));
        Assert.Null(registry.GetValue(Key("missing")));
        Assert.Null(registry.Get(Key("missing")));
        Assert.Same(defaultHolder, registry.GetAny());
        Assert.Same(defaultHolder, registry.WrapAsHolder(defaulted));
        Assert.Same(defaultHolder, registry.GetRandom(RandomSource.Create(1L)));
        Assert.NotNull(registry.GetRandom(RandomSource.Create(1L)));
    }

    // ---- Codecs ----

    [Fact]
    public void Registry_name_codecs_round_trip_and_report_errors()
    {
        var registry = NewRegistry();
        var alpha = new TestValue("alpha");
        var beta = new TestValue("beta");
        ResourceKey<TestValue> alphaKey = Key("alpha");
        ResourceKey<TestValue> betaKey = Key("beta");
        Holder<TestValue>.Reference alphaHolder = registry.Register(alphaKey, alpha);
        Holder<TestValue>.Reference betaHolder =
            registry.Register(betaKey, beta, new RegistrationInfo(Lifecycle.Experimental));
        registry.Freeze();
        var ops = NbtOps.Instance;

        Codec<TestValue> byName = registry.ByNameCodec();
        DataResult<TestValue> decoded = byName.Parse(ops, StringTag.ValueOf("minecraft:alpha"));
        Assert.Same(alpha, decoded.GetOrThrow());
        Assert.Same(Lifecycle.Stable, decoded.Lifecycle);
        Assert.Same(beta, byName.Parse(ops, StringTag.ValueOf("minecraft:beta")).GetOrThrow());
        Assert.Same(Lifecycle.Experimental, byName.Parse(ops, StringTag.ValueOf("minecraft:beta")).Lifecycle);
        Assert.Equal(StringTag.ValueOf("minecraft:alpha"), byName.EncodeStart(ops, alpha).GetOrThrow());
        Assert.Same(Lifecycle.Experimental, byName.EncodeStart(ops, beta).Lifecycle);

        DataResult<TestValue> unknown = byName.Parse(ops, StringTag.ValueOf("minecraft:missing"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal(
            "Unknown registry key in ResourceKey[minecraft:root / minecraft:test]: minecraft:missing",
            unknown.ErrorMessage);
        DataResult<Tag> unregistered = byName.EncodeStart(ops, new TestValue("gamma"));
        Assert.False(unregistered.IsSuccess);
        Assert.Equal(
            "Unregistered holder in ResourceKey[minecraft:root / minecraft:test]: Direct{gamma}",
            unregistered.ErrorMessage);

        Codec<Holder<TestValue>> holderCodec = registry.HolderByNameCodec();
        Holder<TestValue> decodedHolder = holderCodec.Parse(ops, StringTag.ValueOf("minecraft:alpha")).GetOrThrow();
        Assert.Same(alphaHolder, decodedHolder);
        Assert.Equal(
            StringTag.ValueOf("minecraft:beta"),
            holderCodec.EncodeStart(ops, betaHolder).GetOrThrow());
        DataResult<Tag> directEncode = holderCodec.EncodeStart(ops, Holder.Direct(alpha));
        Assert.False(directEncode.IsSuccess);
        Assert.Equal(
            "Unregistered holder in ResourceKey[minecraft:root / minecraft:test]: Direct{alpha}",
            directEncode.ErrorMessage);

        Keyable keyable = registry;
        Assert.Equal(
            new[] { StringTag.ValueOf("minecraft:alpha"), StringTag.ValueOf("minecraft:beta") },
            keyable.Keys(ops).OrderBy(tag => tag.ToString(), StringComparer.Ordinal).ToArray());
    }

    [Fact]
    public void ResourceKey_helpers_match_java()
    {
        ResourceKey<Registry<TestValue>> otherRegistryKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("other"));
        ResourceKey<TestValue> alphaKey = Key("alpha");

        Assert.True(alphaKey.IsFor(TestRegistryKey));
        Assert.False(alphaKey.IsFor(otherRegistryKey));
        Assert.Same(alphaKey, alphaKey.Cast(TestRegistryKey));
        Assert.Null(alphaKey.Cast(otherRegistryKey));

        ResourceKey<TestValue> suffixed = alphaKey.Dependent(otherRegistryKey, "_x");
        Assert.Equal(Identifier.Parse("minecraft:alpha_x"), suffixed.Identifier);
        Assert.Equal(Identifier.Parse("minecraft:other"), suffixed.Registry);
        Assert.Same(suffixed, ResourceKey.Create(otherRegistryKey, Identifier.Parse("alpha_x")));

        ResourceKey<TestValue> decorated = alphaKey.Dependent(otherRegistryKey, path => "pre/" + path);
        Assert.Equal(Identifier.Parse("minecraft:pre/alpha"), decorated.Identifier);
        Assert.Equal(Identifier.Parse("minecraft:other"), decorated.Registry);

        Assert.Throws<ArgumentNullException>(() => alphaKey.IsFor<Registry<TestValue>>(null!));
        Assert.Throws<ArgumentNullException>(() => alphaKey.Cast<TestValue>(null!));
        Assert.Throws<ArgumentNullException>(() => alphaKey.Dependent(otherRegistryKey, (string)null!));
        Assert.Throws<ArgumentNullException>(() => alphaKey.Dependent(otherRegistryKey, (Func<string, string>)null!));

        Codec<ResourceKey<TestValue>> codec = ResourceKey.Codec(TestRegistryKey);
        var ops = NbtOps.Instance;
        Assert.Equal(StringTag.ValueOf("minecraft:alpha"), codec.EncodeStart(ops, alphaKey).GetOrThrow());
        Assert.Same(alphaKey, codec.Parse(ops, StringTag.ValueOf("minecraft:alpha")).GetOrThrow());
        Assert.False(codec.Parse(ops, StringTag.ValueOf("Bad Space")).IsSuccess);
    }

    [Fact]
    public void TagKey_helpers_and_codecs_match_java()
    {
        ResourceKey<Registry<TestValue>> otherRegistryKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("other"));
        TagKey<TestValue> tag = Tag(TestRegistryKey, "alpha");

        Assert.Same(tag, Tag(TestRegistryKey, "minecraft:alpha"));
        Assert.Same(TestRegistryKey, tag.Registry);
        Assert.Equal(Identifier.Parse("minecraft:alpha"), tag.Location);
        Assert.Equal("TagKey[minecraft:test / minecraft:alpha]", tag.ToString());
        Assert.True(tag.IsFor(TestRegistryKey));
        Assert.False(tag.IsFor(otherRegistryKey));
        Assert.Same(tag, tag.Cast(TestRegistryKey));
        Assert.Null(tag.Cast(otherRegistryKey));
        Assert.Throws<ArgumentNullException>(() => TagKey.Create<TestValue>(null!, Identifier.Parse("alpha")));
        Assert.Throws<ArgumentNullException>(() => TagKey.Create<TestValue>(TestRegistryKey, null!));

        var ops = NbtOps.Instance;
        Codec<TagKey<TestValue>> codec = TagKey.Codec(TestRegistryKey);
        Assert.Equal(StringTag.ValueOf("minecraft:alpha"), codec.EncodeStart(ops, tag).GetOrThrow());
        Assert.Same(tag, codec.Parse(ops, StringTag.ValueOf("minecraft:alpha")).GetOrThrow());

        Codec<TagKey<TestValue>> hashed = TagKey.HashedCodec(TestRegistryKey);
        Assert.Equal(StringTag.ValueOf("#minecraft:alpha"), hashed.EncodeStart(ops, tag).GetOrThrow());
        Assert.Same(tag, hashed.Parse(ops, StringTag.ValueOf("#minecraft:alpha")).GetOrThrow());
        DataResult<TagKey<TestValue>> notTag = hashed.Parse(ops, StringTag.ValueOf("minecraft:alpha"));
        Assert.False(notTag.IsSuccess);
        Assert.Equal("Not a tag id", notTag.ErrorMessage);
        DataResult<TagKey<TestValue>> invalid = hashed.Parse(ops, StringTag.ValueOf("#Bad Space"));
        Assert.False(invalid.IsSuccess);
        Assert.StartsWith("Not a valid resource location: Bad Space ", invalid.ErrorMessage);
    }

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record E(string Name);

    private sealed class TestProvider(params object[] registries) : HolderLookup.Provider
    {
        public IEnumerable<IResourceKey> ListRegistryKeys()
        {
            foreach (object registry in registries)
            {
                if (registry is HolderLookup.IRegistryLookup lookup)
                {
                    yield return lookup.RegistryKey;
                }
            }
        }

        public HolderLookup.IRegistryLookup? LookupRegistry(IResourceKey key)
        {
            ArgumentNullException.ThrowIfNull(key);
            foreach (object registry in registries)
            {
                if (registry is HolderLookup.IRegistryLookup lookup &&
                    lookup.RegistryKey.Identifier.Equals(key.Identifier))
                {
                    return lookup;
                }
            }

            return null;
        }
    }
}
