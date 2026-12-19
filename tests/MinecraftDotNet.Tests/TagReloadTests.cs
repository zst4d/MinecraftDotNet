using System.Text;
using System.Text.Json.Nodes;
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
/// Focused tests for Either, RecordCodecBuilder, JsonOps, strict JSON parsing,
/// minimal resource abstractions, FileToIdConverter, DependencySorter,
/// TagLoader, PendingTags and MappedRegistry.PrepareTagReload.
/// </summary>
public class TagReloadTests
{
    private static readonly ResourceKey<Registry<TestValue>> RegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("test"));

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(RegistryKey, Identifier.WithDefaultNamespace(path));

    private static TagKey<TestValue> Tag(string path) =>
        TagKey.Create(RegistryKey, Identifier.Parse("test:" + path));

    private static JsonNode Parse(string json) =>
        StrictJsonParser.Parse(json) ?? throw new InvalidOperationException("JSON was null");

    // ---- Either, RecordCodecBuilder, JsonOps, StrictJsonParser ----

    [Fact]
    public void Either_codec_decodes_and_encodes_each_branch()
    {
        Codec<Either<int, string>> codec = Codec.Either(Codec.Int, Codec.String);

        Either<int, string> left = codec.Parse(JsonOps.Instance, JsonOps.Instance.CreateInt(7)).GetOrThrow();
        Either<int, string> right = codec.Parse(JsonOps.Instance, JsonOps.Instance.CreateString("seven")).GetOrThrow();

        Assert.True(left.IsLeft);
        Assert.Equal(7, left.LeftValue());
        Assert.Equal(Either<int, string>.Left(7), left);
        Assert.True(right.IsRight);
        Assert.Equal("seven", right.RightValue());
        Assert.Equal(Either<int, string>.Right("seven"), right);

        Assert.Equal(7, JsonOps.Instance.GetNumberValue(codec.EncodeStart(JsonOps.Instance, left).GetOrThrow()).GetOrThrow());
        Assert.Equal("seven", JsonOps.Instance.GetStringValue(codec.EncodeStart(JsonOps.Instance, right).GetOrThrow()).GetOrThrow());
    }

    [Fact]
    public void JsonOps_converts_to_and_from_nbt_ops()
    {
        JsonNode json = Parse("{\"name\":\"demo\",\"count\":3,\"enabled\":true}");
        Tag nbt = JsonOps.Instance.ConvertTo(NbtOps.Instance, json);
        var compound = Assert.IsType<CompoundTag>(nbt);
        Assert.Equal(3, compound.Size());

        JsonNode back = NbtOps.Instance.ConvertTo(JsonOps.Instance, nbt);
        MapLike<JsonNode> map = JsonOps.Instance.GetMap(back).GetOrThrow();

        Assert.Equal("demo", JsonOps.Instance.GetStringValue(map.Get("name")!).GetOrThrow());
        Assert.Equal(3, JsonOps.Instance.GetNumberValue(map.Get("count")!).GetOrThrow());
        // NBT has no boolean tag: a JSON boolean converts to a byte 1 and back to number 1.
        Assert.Equal((sbyte)1, JsonOps.Instance.GetNumberValue(map.Get("enabled")!).GetOrThrow());
        Assert.True(JsonOps.Instance.GetBooleanValue(JsonOps.Instance.CreateBoolean(true)).GetOrThrow());
    }

    [Fact]
    public void JsonOps_reports_type_errors_and_merges_collections()
    {
        DataResult<MapLike<JsonNode>> mapError = JsonOps.Instance.GetMap(JsonOps.Instance.CreateInt(1));
        Assert.False(mapError.IsSuccess);
        Assert.Equal("Not a JSON object: 1", mapError.ErrorMessage);

        DataResult<JsonNode> list = JsonOps.Instance.MergeToList(
            JsonOps.Instance.Empty(),
            JsonOps.Instance.CreateString("a"));
        Assert.Equal("[\"a\"]", list.GetOrThrow().ToJsonString());

        DataResult<JsonNode> map = JsonOps.Instance.MergeToMap(
            JsonOps.Instance.Empty(),
            JsonOps.Instance.CreateString("key"),
            JsonOps.Instance.CreateInt(2));
        Assert.Equal("{\"key\":2}", map.GetOrThrow().ToJsonString());

        DataResult<JsonNode> wrongList = JsonOps.Instance.MergeToList(
            JsonOps.Instance.CreateString("not a list"),
            JsonOps.Instance.CreateInt(1));
        Assert.False(wrongList.IsSuccess);
        Assert.Equal("mergeToList called with not a list: \"not a list\"", wrongList.ErrorMessage);
    }

    [Fact]
    public void Strict_json_parser_rejects_comments_trailing_commas_and_trailing_content()
    {
        Assert.Equal("{\"a\":1}", Parse("{\"a\":1}").ToJsonString());
        Assert.Throws<InvalidOperationException>(() => StrictJsonParser.Parse("{\"a\":1,}"));
        Assert.Throws<InvalidOperationException>(() => StrictJsonParser.Parse("// comment\n{\"a\":1}"));
        Assert.Throws<InvalidOperationException>(() => StrictJsonParser.Parse("{\"a\":1} {\"b\":2}"));
        Assert.Null(StrictJsonParser.Parse("null"));
    }

    [Fact]
    public void RecordCodecBuilder_decodes_group_fields_and_omits_default_optional_fields()
    {
        Codec<Point> codec = RecordCodecBuilder.Create<Point>(instance =>
            instance.Group(
                    instance.Field("x", Codec.Int, point => point.X),
                    instance.Field("y", Codec.Int, point => point.Y),
                    instance.OptionalField("label", Codec.String, "default", point => point.Label))
                .Apply((x, y, label) => new Point(x, y, label)));

        Point decoded = codec.Parse(JsonOps.Instance, Parse("{\"x\":1,\"y\":2}")).GetOrThrow();
        Assert.Equal(new Point(1, 2, "default"), decoded);

        JsonNode defaultEncoded = codec.EncodeStart(JsonOps.Instance, new Point(3, 4, "default")).GetOrThrow();
        MapLike<JsonNode> defaultMap = JsonOps.Instance.GetMap(defaultEncoded).GetOrThrow();
        Assert.Null(defaultMap.Get("label"));
        Assert.Equal(new Point(3, 4, "default"), codec.Parse(JsonOps.Instance, defaultEncoded).GetOrThrow());

        JsonNode labeledEncoded = codec.EncodeStart(JsonOps.Instance, new Point(3, 4, "named")).GetOrThrow();
        Assert.Equal(new Point(3, 4, "named"), codec.Parse(JsonOps.Instance, labeledEncoded).GetOrThrow());
    }

    [Fact]
    public void Tag_entry_and_tag_file_codecs_round_trip()
    {
        TagFile file = TagFile.Codec.Parse(
            JsonOps.Instance,
            Parse("{\"values\":[\"minecraft:stone\",{\"id\":\"minecraft:stone\",\"required\":false}," +
                  "\"#minecraft:logs\",{\"id\":\"#minecraft:planks\",\"required\":false}],\"replace\":true}"))
            .GetOrThrow();

        Assert.True(file.Replace);
        Assert.Equal(4, file.Entries.Count);
        Assert.Equal("minecraft:stone", file.Entries[0].Id.ToString());
        Assert.False(file.Entries[0].IsTag);
        Assert.True(file.Entries[0].Required);
        Assert.Equal("minecraft:stone", file.Entries[1].Id.ToString());
        Assert.False(file.Entries[1].Required);
        Assert.Equal("minecraft:logs", file.Entries[2].Id.ToString());
        Assert.True(file.Entries[2].IsTag);
        Assert.Equal("minecraft:planks", file.Entries[3].Id.ToString());
        Assert.True(file.Entries[3].IsTag);
        Assert.False(file.Entries[3].Required);
        Assert.Equal("#minecraft:logs", file.Entries[2].ToString());

        JsonNode encoded = TagFile.Codec.EncodeStart(JsonOps.Instance, file).GetOrThrow();
        TagFile roundTrip = TagFile.Codec.Parse(JsonOps.Instance, encoded).GetOrThrow();
        Assert.Equal(file.Replace, roundTrip.Replace);
        Assert.Equal(
            file.Entries.Select(entry => entry.ToString()),
            roundTrip.Entries.Select(entry => entry.ToString()));

        TagFile defaults = TagFile.Codec.Parse(JsonOps.Instance, Parse("{\"values\":[]}")).GetOrThrow();
        Assert.False(defaults.Replace);
        JsonNode defaultEncoded = TagFile.Codec.EncodeStart(JsonOps.Instance, defaults).GetOrThrow();
        Assert.False(Assert.IsType<JsonObject>(defaultEncoded).ContainsKey("replace"));
    }

    [Fact]
    public void Tag_entry_helpers_report_optional_and_dependency_semantics()
    {
        Identifier alpha = Identifier.Parse("minecraft:alpha");
        TagEntry optionalTag = TagEntry.OptionalTag(alpha);
        TagEntry requiredElement = TagEntry.Element(alpha);
        Identifier tagId = Identifier.Parse("minecraft:my_tag");

        Assert.Equal("#minecraft:alpha?", optionalTag.ToString());
        Assert.Equal("minecraft:alpha", requiredElement.ToString());
        Assert.True(optionalTag.VerifyIfPresent(_ => false, _ => false));
        Assert.False(requiredElement.VerifyIfPresent(id => id.Equals(Key("beta").Identifier), _ => false));
        Assert.True(requiredElement.VerifyIfPresent(id => id.Equals(alpha), _ => false));

        var required = new List<Identifier>();
        var optional = new List<Identifier>();
        optionalTag.VisitRequiredDependencies(required.Add);
        optionalTag.VisitOptionalDependencies(optional.Add);
        var tagRequired = new List<Identifier>();
        TagEntry.Tag(tagId).VisitRequiredDependencies(tagRequired.Add);

        Assert.Empty(required);
        Assert.Equal(new[] { alpha }, optional);
        Assert.Equal(new[] { tagId }, tagRequired);
    }

    // ---- FileToIdConverter, resource stacks, DependencySorter ----

    [Fact]
    public void FileToIdConverter_maps_ids_and_files_inside_the_prefix()
    {
        FileToIdConverter converter = FileToIdConverter.Json("tags/test");
        Identifier id = Identifier.Parse("minecraft:my_tag");
        Identifier file = converter.IdToFile(id);

        Assert.Equal("minecraft:tags/test/my_tag.json", file.ToString());
        Assert.Equal(id, converter.FileToId(file));
        Assert.True(converter.Matches(file));
        Assert.True(converter.ExtensionMatches(file));
        Assert.False(converter.ExtensionMatches(Identifier.Parse("minecraft:tags/test/my_tag.txt")));
        Assert.False(converter.PrefixMatches(Identifier.Parse("minecraft:other/my_tag.json")));

        ResourceManager empty = ResourceManager.Empty;
        Assert.Empty(empty.GetNamespaces());
        Assert.Null(empty.GetResource(file));
        Assert.Empty(empty.GetResourceStack(file));
        Assert.Empty(converter.ListMatchingResources(empty));
        Assert.Empty(converter.ListMatchingResourceStacks(empty));
        Assert.Throws<FileNotFoundException>(() => empty.GetResourceOrThrow(file));
    }

    [Fact]
    public void Resource_provider_from_map_reads_resources()
    {
        Identifier location = Identifier.Parse("test:file.txt");
        var resource = new Resource("pack", () => new MemoryStream(Encoding.UTF8.GetBytes("hello")));
        ResourceProvider provider = ResourceProvider.FromMap(new Dictionary<Identifier, Resource> { [location] = resource });

        Assert.Same(resource, provider.GetResource(location));
        Assert.Equal("hello", resource.ReadAllAsString());
        Assert.Equal("pack", resource.SourcePackId());
        Assert.Equal("hello", provider.OpenAsReader(location).ReadToEnd());
        Assert.Null(provider.GetResource(Identifier.Parse("test:missing.txt")));
        Assert.Null(ResourceProvider.Empty.GetResource(location));
    }

    [Fact]
    public void Resource_reader_keeps_utf8_bom_as_text()
    {
        byte[] bytes = [0xEF, 0xBB, 0xBF, (byte)'h', (byte)'i'];
        var resource = new Resource("pack", () => new MemoryStream(bytes));

        Assert.Equal("\uFEFFhi", resource.ReadAllAsString());
    }

    [Fact]
    public void DependencySorter_orders_required_and_optional_dependencies_before_dependents()
    {
        var sorter = new DependencySorter<string, TestDependencyEntry>();
        sorter.AddEntry("dependent", new TestDependencyEntry(required: ["base"], optional: ["preferred"]));
        sorter.AddEntry("base", new TestDependencyEntry());
        sorter.AddEntry("preferred", new TestDependencyEntry());

        var order = new List<string>();
        sorter.OrderByDependencies((id, _) => order.Add(id));

        Assert.Equal(3, order.Count);
        Assert.True(order.IndexOf("base") < order.IndexOf("dependent"));
        Assert.True(order.IndexOf("preferred") < order.IndexOf("dependent"));

        var cyclic = new DependencySorter<string, TestDependencyEntry>();
        cyclic.AddEntry("a", new TestDependencyEntry(required: ["b"]));
        cyclic.AddEntry("b", new TestDependencyEntry(required: ["a"]));
        var cyclicOrder = new List<string>();
        cyclic.OrderByDependencies((id, _) => cyclicOrder.Add(id));
        Assert.Equal(2, cyclicOrder.Count);
    }

    // ---- TagLoader ----

    [Fact]
    public void TagLoader_loads_overrides_replace_flags_sources_and_skips_bad_files()
    {
        var manager = new InMemoryResourceManager(
            Resource("pack_low", "tags/test/override.json", "{\"values\":[\"minecraft:alpha\"]}"),
            Resource("pack_high", "tags/test/override.json", "{\"replace\":true,\"values\":[\"minecraft:beta\"]}"),
            Resource("pack_low", "tags/test/broken.json", "{\"values\":[}"),
            Resource("pack_low", "tags/test/valid.json", "{\"values\":[\"minecraft:alpha\"]}"));

        var loader = new TagLoader<string>(new FixedLookup(new Dictionary<Identifier, string>
        {
            [Identifier.Parse("minecraft:alpha")] = "alpha",
            [Identifier.Parse("minecraft:beta")] = "beta",
        }), "tags/test");

        IReadOnlyDictionary<Identifier, List<TagLoader.EntryWithSource>> loaded = loader.Load(manager);

        Assert.False(loaded.ContainsKey(Identifier.Parse("test:broken")));
        List<TagLoader.EntryWithSource> overrideEntries = loaded[Identifier.Parse("test:override")];
        Assert.Single(overrideEntries);
        Assert.Equal("minecraft:beta", overrideEntries[0].Entry.Id.ToString());
        Assert.Equal("pack_high", overrideEntries[0].Source);
        Assert.Equal("minecraft:beta (from pack_high)", overrideEntries[0].ToString());
    }

    [Fact]
    public void TagLoader_keeps_empty_builder_for_valid_json_with_invalid_tag_structure()
    {
        // Java creates the builder after JSON parsing and before TagFile codec parsing.
        var manager = new InMemoryResourceManager(
            Resource("pack", "tags/test/malformed_tag.json", "{\"values\":42}"));
        var loader = new TagLoader<string>(new FixedLookup(new Dictionary<Identifier, string>()), "tags/test");

        IReadOnlyDictionary<Identifier, List<TagLoader.EntryWithSource>> loaded = loader.Load(manager);
        Assert.True(loaded.ContainsKey(Identifier.Parse("test:malformed_tag")));
        Assert.Empty(loaded[Identifier.Parse("test:malformed_tag")]);

        IReadOnlyDictionary<Identifier, List<string>> built = loader.Build(loaded);
        Assert.True(built.ContainsKey(Identifier.Parse("test:malformed_tag")));
        Assert.Empty(built[Identifier.Parse("test:malformed_tag")]);
    }

    [Fact]
    public void TagLoader_builds_dependencies_optional_entries_and_drops_missing_required_entries()
    {
        var manager = new InMemoryResourceManager(
            Resource("pack", "tags/test/base.json", "{\"values\":[\"minecraft:alpha\"]}"),
            Resource("pack", "tags/test/derived.json", "{\"values\":[\"#test:base\",\"minecraft:beta\"]}"),
            Resource("pack", "tags/test/optional.json",
                "{\"values\":[{\"id\":\"minecraft:missing\",\"required\":false}," +
                "{\"id\":\"#test:base\",\"required\":false}," +
                "{\"id\":\"#test:missing_tag\",\"required\":false}]}"),
            Resource("pack", "tags/test/missing_required.json", "{\"values\":[\"minecraft:missing\"]}"),
            Resource("pack", "tags/test/broken.json", "{\"values\":[}"));

        var loader = new TagLoader<Holder<TestValue>>(
            new FixedHolderLookup(new Dictionary<Identifier, Holder<TestValue>>
            {
                [Identifier.Parse("minecraft:alpha")] = Holder.Direct(new TestValue("alpha")),
                [Identifier.Parse("minecraft:beta")] = Holder.Direct(new TestValue("beta")),
            }),
            "tags/test");

        IReadOnlyDictionary<Identifier, List<Holder<TestValue>>> built = loader.Build(loader.Load(manager));

        Assert.False(built.ContainsKey(Identifier.Parse("test:missing_required")));
        Assert.False(built.ContainsKey(Identifier.Parse("test:broken")));
        Assert.Equal(
            new[] { "alpha", "beta" },
            built[Identifier.Parse("test:derived")].Select(holder => holder.Value().Name));
        Assert.Equal(
            new[] { "alpha" },
            built[Identifier.Parse("test:optional")].Select(holder => holder.Value().Name));
        Assert.Equal(
            new[] { "alpha" },
            built[Identifier.Parse("test:base")].Select(holder => holder.Value().Name));
    }

    [Fact]
    public void TagLoader_load_tags_for_writable_registry_binds_before_freeze()
    {
        var manager = new InMemoryResourceManager(
            Resource("pack", "tags/test/my_tag.json", "{\"values\":[\"minecraft:alpha\",\"minecraft:beta\"]}"));
        var registry = new MappedRegistry<TestValue>(RegistryKey, Lifecycle.Stable);
        registry.Register(Key("alpha"), new TestValue("alpha"));
        registry.Register(Key("beta"), new TestValue("beta"));

        IReadOnlyDictionary<TagKey<TestValue>, List<Holder<TestValue>>> loaded =
            TagLoader.LoadTagsForRegistry(manager, registry);
        registry.BindTags(loaded);
        registry.Freeze();

        HolderSet<TestValue>.Named named = registry.Get(Tag("my_tag"))!;
        Assert.Equal(2, named.Size());
        Assert.Equal(
            new[] { "alpha", "beta" },
            named.Select(holder => holder.Value().Name));
        Assert.True(registry.Get(Key("alpha"))!.Is(Tag("my_tag")));
        Assert.True(registry.Get(Key("beta"))!.Is(Tag("my_tag")));
    }

    // ---- PendingTags and PrepareTagReload ----

    [Fact]
    public void Prepare_tag_reload_requires_a_frozen_registry()
    {
        var registry = new MappedRegistry<TestValue>(RegistryKey, Lifecycle.Stable);
        var empty = new TagLoader.LoadResult<TestValue>(
            RegistryKey,
            new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>());

        InvalidOperationException error =
            Assert.Throws<InvalidOperationException>(() => registry.PrepareTagReload(empty));
        Assert.Equal("Invalid method used for tag loading", error.Message);
    }

    [Fact]
    public void Prepare_tag_reload_exposes_pending_lookup_and_apply_updates_active_tags_and_holders()
    {
        var registry = new MappedRegistry<TestValue>(RegistryKey, Lifecycle.Stable);
        Holder<TestValue>.Reference alpha = registry.Register(Key("alpha"), new TestValue("alpha"));
        Holder<TestValue>.Reference beta = registry.Register(Key("beta"), new TestValue("beta"));
        TagKey<TestValue> oldTag = Tag("old_tag");
        TagKey<TestValue> newTag = Tag("new_tag");
        registry.BindTags(new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [oldTag] = [alpha],
        });
        registry.Freeze();
        HolderSet<TestValue>.Named initialNamed = registry.Get(oldTag)!;
        Assert.True(alpha.Is(oldTag));

        var reloadData = new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [newTag] = [beta],
        };
        Registry.PendingTags<TestValue> pending = registry.PrepareTagReload(
            new TagLoader.LoadResult<TestValue>(RegistryKey, reloadData));

        Assert.Same(RegistryKey, pending.Key());
        Assert.Equal(1, pending.Size());

        HolderLookup.RegistryLookup<TestValue> lookup = pending.Lookup();
        Assert.Null(lookup.Get(oldTag));
        HolderSet<TestValue>.Named pendingNamed = lookup.Get(newTag)!;
        Assert.False(pendingNamed.IsBound());
        Assert.Same(pendingNamed, Assert.Single(lookup.ListTags()));
        Assert.Same(registry, ((HolderLookup.RegistryLookupDelegate<TestValue>)lookup).Parent());

        // Before Apply, the active tags stay unchanged.
        Assert.Same(initialNamed, registry.Get(oldTag));
        Assert.True(alpha.Is(oldTag));
        Assert.Null(registry.Get(newTag));

        pending.Apply();

        Assert.Null(registry.Get(oldTag));
        Assert.Same(pendingNamed, registry.Get(newTag));
        Assert.True(pendingNamed.IsBound());
        Assert.Equal(new Holder<TestValue>[] { beta }, pendingNamed.ToArray());
        Assert.Same(pendingNamed, Assert.Single(registry.ListTags()));
        Assert.True(beta.Is(newTag));
        Assert.Equal(new[] { newTag }, beta.Tags().ToArray());
        Assert.False(alpha.Is(oldTag));
        Assert.Empty(alpha.Tags());

        // A second reload reuses tags that existed at freeze, and creates a fresh
        // pending tag for a tag that was first introduced by a reload.
        var secondData = new Dictionary<TagKey<TestValue>, List<Holder<TestValue>>>
        {
            [oldTag] = [alpha, beta],
            [newTag] = [alpha],
        };
        Registry.PendingTags<TestValue> second = registry.PrepareTagReload(
            new TagLoader.LoadResult<TestValue>(RegistryKey, secondData));
        Assert.Same(initialNamed, second.Lookup().Get(oldTag));
        HolderSet<TestValue>.Named secondNewNamed = second.Lookup().Get(newTag)!;
        Assert.NotSame(pendingNamed, secondNewNamed);
        Assert.False(secondNewNamed.IsBound());
        Assert.Same(pendingNamed, registry.Get(newTag));
        second.Apply();

        Assert.Same(initialNamed, registry.Get(oldTag));
        Assert.Same(secondNewNamed, registry.Get(newTag));
        Assert.Equal(2, registry.ListTags().Count());
        Assert.True(alpha.Is(oldTag));
        Assert.True(beta.Is(oldTag));
        Assert.True(alpha.Is(newTag));
        Assert.False(beta.Is(newTag));
        Assert.Equal(2, second.Size());
    }

    [Fact]
    public void Pending_tag_reload_integrates_with_tag_loader_for_frozen_registry()
    {
        var registry = new MappedRegistry<TestValue>(RegistryKey, Lifecycle.Stable);
        registry.Register(Key("alpha"), new TestValue("alpha"));
        registry.Register(Key("beta"), new TestValue("beta"));
        registry.Freeze();

        var manager = new InMemoryResourceManager(
            Resource("pack", "tags/test/first.json", "{\"values\":[\"minecraft:alpha\"]}"),
            Resource("pack", "tags/test/second.json", "{\"values\":[\"#test:first\",\"minecraft:beta\"]}"));
        var loader = new TagLoader<Holder<TestValue>>(TagLoader.FromFrozenRegistry(registry), "tags/test");
        IReadOnlyDictionary<Identifier, List<TagLoader.EntryWithSource>> loaded = loader.Load(manager);
        IReadOnlyDictionary<Identifier, List<Holder<TestValue>>> built = loader.Build(loaded);
        var tags = built.ToDictionary(
            pair => TagKey.Create(RegistryKey, pair.Key),
            pair => pair.Value);

        Registry.PendingTags<TestValue> pending = registry.PrepareTagReload(
            new TagLoader.LoadResult<TestValue>(RegistryKey, tags));
        Assert.Equal(2, pending.Size());
        pending.Apply();

        Assert.Equal(1, registry.Get(Tag("first"))!.Size());
        Assert.Equal(2, registry.Get(Tag("second"))!.Size());
        Assert.Equal(
            new[] { "alpha", "beta" },
            registry.Get(Tag("second"))!.Select(holder => holder.Value().Name));
    }

    [Fact]
    public void Load_tags_for_existing_registries_and_build_updated_lookups_match_java()
    {
        var firstRegistry = new MappedRegistry<TestValue>(RegistryKey, Lifecycle.Stable);
        Holder<TestValue>.Reference alpha = firstRegistry.Register(Key("alpha"), new TestValue("alpha"));
        Holder<TestValue>.Reference beta = firstRegistry.Register(Key("beta"), new TestValue("beta"));
        ResourceKey<Registry<TestValue>> otherKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("other"));
        var otherRegistry = new MappedRegistry<TestValue>(otherKey, Lifecycle.Stable);
        Holder<TestValue>.Reference gamma = otherRegistry.Register(
            ResourceKey.Create(otherKey, Identifier.WithDefaultNamespace("gamma")),
            new TestValue("gamma"));
        ResourceKey<Registry<TestValue>> emptyKey =
            ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("empty"));
        var emptyRegistry = new MappedRegistry<TestValue>(emptyKey, Lifecycle.Stable);
        emptyRegistry.Register(ResourceKey.Create(emptyKey, Identifier.Parse("empty:delta")), new TestValue("delta"));

        RegistryAccess.Frozen access = new RegistryAccess.ImmutableRegistryAccess(
            new IRegistry[] { firstRegistry, otherRegistry, emptyRegistry }).Freeze();
        var manager = new InMemoryResourceManager(
            Resource("pack", "tags/test/my_tag.json", "{\"values\":[\"minecraft:alpha\",\"minecraft:beta\"]}"),
            Resource("pack", "tags/other/other_tag.json", "{\"values\":[\"minecraft:gamma\"]}"));

        IReadOnlyList<Registry.IPendingTags> pending =
            TagLoader.LoadTagsForExistingRegistries(manager, access);

        Assert.Equal(2, pending.Count);
        Assert.Equal(Identifier.Parse("test"), pending[0].Key().Identifier);
        Assert.Equal(Identifier.Parse("other"), pending[1].Key().Identifier);
        Assert.Equal(1, pending[0].Size());
        Assert.Equal(1, pending[1].Size());

        var firstPending = Assert.IsAssignableFrom<Registry.PendingTags<TestValue>>(pending[0]);
        var otherPending = Assert.IsAssignableFrom<Registry.PendingTags<TestValue>>(pending[1]);
        Assert.Same(firstPending.Lookup(), pending[0].Lookup());
        HolderSet<TestValue>.Named pendingTag = firstPending.Lookup().Get(Tag("my_tag"))!;
        Assert.False(pendingTag.IsBound());
        Assert.Null(firstRegistry.Get(Tag("my_tag")));

        IReadOnlyList<HolderLookup.IRegistryLookup> updated =
            TagLoader.BuildUpdatedLookups(access, pending);

        Assert.Equal(3, updated.Count);
        Assert.Same(firstPending.Lookup(), updated[0]);
        Assert.Same(otherPending.Lookup(), updated[1]);
        Assert.Same(emptyRegistry, updated[2]);
        Assert.Same(firstRegistry, access.Lookup(RegistryKey));

        pending[0].Apply();
        pending[1].Apply();
        HolderSet<TestValue>.Named? loadedFirst = firstRegistry.Get(Tag("my_tag"));
        Assert.NotNull(loadedFirst);
        Assert.Same(pendingTag, loadedFirst);
        Assert.Equal(new Holder<TestValue>[] { alpha, beta }, loadedFirst!.ToArray());
        HolderSet<TestValue>.Named? loadedOther = otherRegistry.Get(
            TagKey.Create(otherKey, Identifier.Parse("test:other_tag")));
        Assert.NotNull(loadedOther);
        Assert.Equal(new Holder<TestValue>[] { gamma }, loadedOther!.ToArray());
    }

    // ---- Helpers ----

    private static ResourceEntry Resource(string packId, string location, string content) =>
        new(packId, Identifier.Parse("test:" + location), content);

    private sealed record Point(int X, int Y, string Label);

    private sealed class TestDependencyEntry : IDependencyEntry<string>
    {
        public TestDependencyEntry(string[]? required = null, string[]? optional = null)
        {
            Required = required ?? Array.Empty<string>();
            Optional = optional ?? Array.Empty<string>();
        }

        private string[] Required { get; }

        private string[] Optional { get; }

        public void VisitRequiredDependencies(Action<string> output)
        {
            foreach (string id in Required)
            {
                output(id);
            }
        }

        public void VisitOptionalDependencies(Action<string> output)
        {
            foreach (string id in Optional)
            {
                output(id);
            }
        }
    }

    private sealed class FixedLookup(IReadOnlyDictionary<Identifier, string> values)
        : TagLoader<string>.ElementLookup
    {
        public string? Get(Identifier id, bool required) =>
            values.TryGetValue(id, out string? value) ? value : null;
    }

    private sealed class FixedHolderLookup(IReadOnlyDictionary<Identifier, Holder<TestValue>> values)
        : TagLoader<Holder<TestValue>>.ElementLookup
    {
        public Holder<TestValue>? Get(Identifier id, bool required) =>
            values.TryGetValue(id, out Holder<TestValue>? value) ? value : null;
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

    private sealed record TestValue(string Name)
    {
        public override string ToString() => Name;
    }
}
