using System.Runtime.CompilerServices;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Component;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using Xunit;

namespace MinecraftDotNet.Tests;

public class DataComponentTests
{
    private static readonly ResourceKey<Registry<TestValue>> TestRegistryKey =
        ResourceKey.CreateRegistryKey<TestValue>(Identifier.Parse("test"));

    private static readonly NbtOps Ops = NbtOps.Instance;

    private static ResourceKey<TestValue> Key(string path) =>
        ResourceKey.Create(TestRegistryKey, Identifier.WithDefaultNamespace(path));

    private static DataComponentType<string> NewStringType() =>
        DataComponentType.CreateBuilder<string>().Persistent(Codec.String).Build();

    private static DataComponentType<int> NewIntType() =>
        DataComponentType.CreateBuilder<int>().Persistent(Codec.Int).Build();

    // ---- DataComponentType ----

    [Fact]
    public void Component_type_builder_tracks_codec_and_flags()
    {
        DataComponentType<string> persistent = DataComponentType.CreateBuilder<string>()
            .Persistent(Codec.String)
            .IgnoreSwapAnimation()
            .Build();
        Assert.Same(Codec.String, persistent.Codec());
        Assert.False(persistent.IsTransient());
        Assert.True(persistent.IgnoreSwapAnimation());
        Assert.Equal("[unregistered]", persistent.ToString());
        Assert.Equal("hello", persistent.CodecOrThrow().Parse(Ops, StringTag.ValueOf("hello")).GetOrThrow());

        DataComponentType<int> transient = new DataComponentType.Builder<int>().Build();
        Assert.Null(transient.Codec());
        Assert.True(transient.IsTransient());
        Assert.False(transient.IgnoreSwapAnimation());
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => transient.CodecOrThrow());
        Assert.Equal("[unregistered] is not a persistent component", error.Message);

        Assert.Equal("minecraft:data_component_type", Registries.DataComponentType.Identifier.ToString());
        Assert.Empty(BuiltInRegistries.DataComponentType.Stream());
    }

    // ---- DataComponentMap ----

    [Fact]
    public void Component_map_builder_reads_writes_and_removes()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        var builder = new DataComponentMap.Builder();
        builder.Set(name, "alpha").Set(count, 7);
        DataComponentMap map = builder.Build();

        Assert.False(map.IsEmpty());
        Assert.Equal(2, map.Size());
        Assert.Equal(new DataComponentType[] { name, count }, map.KeySet().ToArray());
        Assert.True(map.Has(name));
        Assert.False(map.Has(NewStringType()));
        Assert.Equal("alpha", map.Get(name).Value);
        Assert.Equal(7, map.Get(count).Value);
        Assert.False(map.Get(NewStringType()).IsPresent);
        Assert.Equal("fallback", map.GetOrDefault(NewStringType(), "fallback"));
        TypedDataComponent<string> typed = Assert.IsType<TypedDataComponent<string>>(map.GetTyped(name));
        Assert.Same(name, typed.Type);
        Assert.Equal("alpha", typed.Value);

        List<ITypedDataComponent> entries = map.ToList();
        Assert.Equal(2, entries.Count);
        Assert.Equal(name, entries[0].Type);
        Assert.Equal("alpha", entries[0].Value);
        Assert.Equal(count, entries[1].Type);
        Assert.Equal(7, entries[1].Value);

        Assert.Contains("alpha", map.ToString());

        DataComponentMap.Builder removalBuilder = new DataComponentMap.Builder();
        removalBuilder.Set(name, "alpha").Set(count, 7);
        removalBuilder.Set<string>(name, null!);
        Assert.False(removalBuilder.Build().Has(name));
        removalBuilder.Remove(count);
        Assert.Same(DataComponentMap.EMPTY, removalBuilder.Build());

        DataComponentMap copied = new DataComponentMap.Builder().AddAll(map).Build();
        Assert.Equal(map, copied);
        Assert.Equal(map.GetHashCode(), copied.GetHashCode());

        bool validatorRan = false;
        InvalidOperationException validatorError = Assert.Throws<InvalidOperationException>(() =>
            new DataComponentMap.Builder()
                .Set(name, "bad")
                .AddValidator(validated =>
                {
                    validatorRan = true;
                    Assert.Equal("bad", validated.Get(name).Value);
                    throw new InvalidOperationException("invalid components");
                })
                .Build());
        Assert.True(validatorRan);
        Assert.Equal("invalid components", validatorError.Message);
    }

    [Fact]
    public void Empty_component_map_has_no_entries()
    {
        DataComponentMap empty = DataComponentMap.EMPTY;
        Assert.True(empty.IsEmpty());
        Assert.Equal(0, empty.Size());
        Assert.Empty(empty.KeySet());
        Assert.Empty(empty.ToList());
        Assert.False(empty.Has(NewStringType()));
        Assert.False(empty.Get(NewStringType()).IsPresent);
        Assert.Same(empty, new DataComponentMap.Builder().Build());
    }

    [Fact]
    public void Component_map_composite_and_filter_overlay_values()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        DataComponentType<bool> flag = DataComponentType.CreateBuilder<bool>().Persistent(Codec.Bool).Build();

        DataComponentMap prototype = new DataComponentMap.Builder()
            .Set(name, "prototype")
            .Set(count, 1)
            .Build();
        DataComponentMap overrides = new DataComponentMap.Builder()
            .Set(name, "override")
            .Set(flag, true)
            .Build();

        DataComponentMap composite = DataComponentMap.Composite(prototype, overrides);
        Assert.Equal(3, composite.Size());
        Assert.Equal("override", composite.Get(name).Value);
        Assert.Equal(1, composite.Get(count).Value);
        Assert.True(composite.Get(flag).Value);
        Assert.Equal(3, composite.KeySet().Count);
        Assert.Contains(name, composite.KeySet());
        Assert.Contains(count, composite.KeySet());
        Assert.Contains(flag, composite.KeySet());

        DataComponentMap filtered = composite.Filter(type => type == name);
        Assert.Equal(1, filtered.Size());
        Assert.True(filtered.Has(name));
        Assert.False(filtered.Has(count));
        Assert.Equal("override", filtered.Get(name).Value);
        Assert.False(filtered.Get(count).IsPresent);
        Assert.Equal(new[] { name }, filtered.KeySet().ToArray());
        List<ITypedDataComponent> filteredEntries = filtered.ToList();
        Assert.Single(filteredEntries);
        Assert.Equal("override", filteredEntries[0].Value);

        DataComponentMap none = composite.Filter(static _ => false);
        Assert.True(none.IsEmpty());
        Assert.Empty(none.ToList());
    }

    // ---- DataComponentPatch ----

    [Fact]
    public void Component_patch_combines_additions_removals_and_split()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        DataComponentMap prototype = new DataComponentMap.Builder()
            .Set(name, "base")
            .Set(count, 1)
            .Build();

        DataComponentPatch patch = DataComponentPatch.CreateBuilder()
            .Set(name, "patched")
            .Remove(count)
            .Build();

        Assert.False(patch.IsEmpty());
        Assert.Equal(2, patch.Size());
        Assert.Equal("patched", patch.Get(prototype, name).Value);
        Assert.False(patch.Get(prototype, count).IsPresent);
        Assert.False(patch.Get(prototype, NewIntType()).IsPresent);

        DataComponentPatch.SplitResult split = patch.Split();
        Assert.Equal(1, split.Added.Size());
        Assert.Equal("patched", split.Added.Get(name).Value);
        Assert.Contains(count, split.Removed);

        DataComponentPatch withoutName = patch.Forget(type => type == name);
        Assert.Equal(1, withoutName.Size());
        Assert.Equal("base", withoutName.Get(prototype, name).Value);
        Assert.False(withoutName.Get(prototype, count).IsPresent);
        Assert.False(withoutName.Get(prototype, NewIntType()).IsPresent);
        Assert.Same(DataComponentPatch.EMPTY, patch.Forget(static _ => true));

        DataComponentPatch equalPatch = DataComponentPatch.CreateBuilder()
            .Set(name, "patched")
            .Remove(count)
            .Build();
        Assert.Equal(patch, equalPatch);
        Assert.Equal(patch.GetHashCode(), equalPatch.GetHashCode());
        Assert.NotEqual(patch, DataComponentPatch.EMPTY);
        string text = patch.ToString();
        Assert.Contains("=>patched", text);
        Assert.Contains("!", text);

        TypedDataComponent<string> typed = new(name, "typed");
        DataComponentPatch fromComponent = DataComponentPatch.CreateBuilder().Set(typed).Build();
        Assert.Equal("typed", fromComponent.Get(prototype, name).Value);

        DataComponentPatch fromComponents = DataComponentPatch.CreateBuilder()
            .Set(prototype.ToList())
            .Build();
        Assert.Equal("base", fromComponents.Get(prototype, name).Value);
        Assert.Equal(1, fromComponents.Get(prototype, count).Value);

        Assert.Same(DataComponentPatch.EMPTY, DataComponentPatch.CreateBuilder().Build());
        DataComponentPatch.SplitResult emptySplit = DataComponentPatch.EMPTY.Split();
        Assert.Same(DataComponentPatch.SplitResult.EMPTY, emptySplit);
        Assert.Same(DataComponentMap.EMPTY, emptySplit.Added);
        Assert.Empty(emptySplit.Removed);
    }

    [Fact]
    public void Component_maps_use_java_map_and_record_hash_formulas()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        DataComponentMap map = new DataComponentMap.Builder()
            .Set(name, "alpha")
            .Set(count, 7)
            .Build();
        int mapHash = unchecked(
            (RuntimeHelpers.GetHashCode(name) ^ "alpha".GetHashCode()) +
            (RuntimeHelpers.GetHashCode(count) ^ 7.GetHashCode()));
        Assert.Equal(mapHash, map.GetHashCode());

        DataComponentPatch patch = DataComponentPatch.CreateBuilder()
            .Set(name, "alpha")
            .Build();
        Assert.Equal(
            RuntimeHelpers.GetHashCode(name) ^ "alpha".GetHashCode(),
            patch.GetHashCode());
        Assert.Equal(0, DataComponentPatch.EMPTY.GetHashCode());

        var patched = new PatchedDataComponentMap(map);
        Assert.Equal(map.GetHashCode(), patched.GetHashCode());
        patched.Set(count, 9);
        Assert.Equal(
            unchecked(map.GetHashCode() +
                (RuntimeHelpers.GetHashCode(count) ^ 9.GetHashCode()) * 31),
            patched.GetHashCode());
    }

    // ---- PatchedDataComponentMap ----

    [Fact]
    public void Patched_component_map_tracks_defaults_and_restores_patches()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        DataComponentMap prototype = new DataComponentMap.Builder()
            .Set(name, "base")
            .Set(count, 1)
            .Build();

        var patched = new PatchedDataComponentMap(prototype);
        Assert.False(patched.HasNonDefault(name));
        Assert.Equal("base", patched.Get(name).Value);
        Assert.Equal(1, patched.Get(count).Value);
        Assert.Equal(2, patched.Size());
        Assert.Same(DataComponentPatch.EMPTY, patched.AsPatch());
        Assert.Same(prototype, patched.ToImmutableMap());

        Assert.Equal("base", patched.Set(name, "changed").Value);
        Assert.True(patched.HasNonDefault(name));
        Assert.Equal("changed", patched.Get(name).Value);
        Assert.Equal("changed", patched.Set(name, "base").Value);
        Assert.False(patched.HasNonDefault(name));
        Assert.Equal("base", patched.Get(name).Value);

        Assert.Equal("base", patched.Remove(name).Value);
        Assert.False(patched.Has(name));
        Assert.False(patched.Get(name).IsPresent);
        Assert.Equal(new[] { count }, patched.KeySet().ToArray());
        Assert.Equal(1, patched.Size());
        List<ITypedDataComponent> entries = patched.ToList();
        Assert.Single(entries);
        Assert.Equal(count, entries[0].Type);
        DataComponentPatch removalPatch = patched.AsPatch();
        Assert.Equal(1, removalPatch.Size());
        Assert.Contains(name, removalPatch.Split().Removed);
        Assert.Contains("=>1", patched.ToString());

        patched.RestorePatch(DataComponentPatch.CreateBuilder().Set(name, "restored").Build());
        Assert.Equal("restored", patched.Get(name).Value);
        Assert.Equal(1, patched.Get(count).Value);
        Assert.False(patched.HasNonDefault(count));
        Assert.Equal(2, patched.Size());

        patched.ClearPatch();
        Assert.Same(DataComponentPatch.EMPTY, patched.AsPatch());
        Assert.Equal("base", patched.Get(name).Value);

        DataComponentMap replacement = new DataComponentMap.Builder()
            .Set(name, "all")
            .Set(count, 9)
            .Build();
        patched.SetAll(replacement);
        Assert.Equal("all", patched.Get(name).Value);
        Assert.Equal(9, patched.Get(count).Value);
        Assert.Equal("all", patched.Set(new TypedDataComponent<string>(name, "typed")).Value);
        Assert.Equal("typed", patched.Get(name).Value);

        DataComponentMap immutable = patched.ToImmutableMap();
        Assert.Equal("typed", immutable.Get(name).Value);
        patched.ClearPatch();
        Assert.Equal("base", patched.Get(name).Value);
        Assert.Equal("typed", immutable.Get(name).Value);

        patched.ApplyPatch(removalPatch);
        Assert.False(patched.Has(name));
        Assert.Equal(1, patched.Get(count).Value);
        Assert.Equal(1, patched.Size());
    }

    [Fact]
    public void Patched_component_map_from_patch_sanitizes_and_copies_on_write()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        DataComponentType<bool> absent = DataComponentType.CreateBuilder<bool>().Persistent(Codec.Bool).Build();
        DataComponentMap prototype = new DataComponentMap.Builder()
            .Set(name, "base")
            .Set(count, 1)
            .Build();

        DataComponentPatch sanitized = DataComponentPatch.CreateBuilder()
            .Set(name, "changed")
            .Remove(count)
            .Build();
        PatchedDataComponentMap fromPatch = PatchedDataComponentMap.FromPatch(prototype, sanitized);
        Assert.Equal("changed", fromPatch.Get(name).Value);
        Assert.False(fromPatch.Get(count).IsPresent);
        Assert.Equal(1, fromPatch.Size());

        fromPatch.Set(name, "mutated");
        Assert.Equal("changed", sanitized.Get(prototype, name).Value);
        Assert.Equal("mutated", fromPatch.Get(name).Value);

        DataComponentPatch unsanitized = DataComponentPatch.CreateBuilder()
            .Set(name, "base")
            .Remove(absent)
            .Build();
        PatchedDataComponentMap clean = PatchedDataComponentMap.FromPatch(prototype, unsanitized);
        Assert.False(clean.HasNonDefault(name));
        Assert.False(clean.HasNonDefault(absent));
        Assert.Same(DataComponentPatch.EMPTY, clean.AsPatch());
        Assert.Equal("base", clean.Get(name).Value);

        var original = new PatchedDataComponentMap(prototype);
        original.Set(name, "one");
        PatchedDataComponentMap copy = original.Copy();
        DataComponentPatch snapshot = original.AsPatch();
        original.Set(name, "two");
        Assert.Equal("two", original.Get(name).Value);
        Assert.Equal("one", copy.Get(name).Value);
        Assert.Equal("one", snapshot.Get(prototype, name).Value);
        Assert.Equal("one", PatchedDataComponentMap.FromPatch(prototype, snapshot).Get(name).Value);
    }

    // ---- DataComponentLookup ----

    [Fact]
    public void Component_lookup_indexes_bound_holders_and_caches_values()
    {
        var registry = new MappedRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        DataComponentType<string> group = NewStringType();
        DataComponentType<int> rank = NewIntType();
        TestValue alpha = new("alpha");
        TestValue beta = new("beta");
        TestValue gamma = new("gamma");
        Holder<TestValue>.Reference alphaHolder = registry.Register(Key("alpha"), alpha);
        Holder<TestValue>.Reference betaHolder = registry.Register(Key("beta"), beta);
        Holder<TestValue>.Reference gammaHolder = registry.Register(Key("gamma"), gamma);

        alphaHolder.BindComponents(new DataComponentMap.Builder().Set(group, "red").Set(rank, 1).Build());
        betaHolder.BindComponents(new DataComponentMap.Builder().Set(group, "blue").Set(rank, 1).Build());
        gammaHolder.BindComponents(new DataComponentMap.Builder().Set(rank, 2).Build());

        InvalidOperationException preFreeze = Assert.Throws<InvalidOperationException>(() => registry.ComponentLookup());
        Assert.Equal("Registry not frozen yet", preFreeze.Message);

        registry.Freeze();
        DataComponentLookup<TestValue> lookup = registry.ComponentLookup();
        Assert.Same(lookup, registry.ComponentLookup());
        Registry<TestValue> registryInterface = registry;
        Assert.Same(lookup, registryInterface.ComponentLookup());

        IReadOnlyList<Holder<TestValue>> withGroup = lookup.FindAll(group);
        Assert.Equal(new Holder<TestValue>[] { alphaHolder, betaHolder }, withGroup);
        Assert.Same(withGroup, lookup.FindAll(group));
        IReadOnlyList<Holder<TestValue>> red = lookup.FindAll(group, "red");
        Assert.Equal(new Holder<TestValue>[] { alphaHolder }, red);
        Assert.Empty(lookup.FindAll(group, "missing"));
        Assert.Equal(new Holder<TestValue>[] { betaHolder }, lookup.FindMatching(group, static value => value == "blue"));
        Assert.Empty(lookup.FindMatching(group, static _ => false));
        Assert.Equal(new Holder<TestValue>[] { alphaHolder, betaHolder, gammaHolder }, lookup.FindAll(rank));

        var direct = Holder.Direct(new TestValue("direct"), new DataComponentMap.Builder().Set(group, "green").Build());
        var directLookup = new DataComponentLookup<TestValue>(new[] { direct });
        Assert.Equal(new[] { direct }, directLookup.FindAll(group, "green"));
    }

    [Fact]
    public void Component_lookup_scans_holders_with_unbound_components_lazily()
    {
        var registry = new MappedRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        Holder<TestValue>.Reference holder = registry.Register(Key("alpha"), new TestValue("alpha"));
        registry.Freeze();

        DataComponentLookup<TestValue> lookup = registry.ComponentLookup();
        InvalidOperationException error = Assert.Throws<InvalidOperationException>(
            () => lookup.FindAll(NewStringType()));
        Assert.Equal("Components not bound yet", error.Message);
        Assert.False(holder.AreComponentsBound());
    }

    // ---- Holder wiring ----

    [Fact]
    public void Holder_direct_and_reference_expose_components_and_unwrap()
    {
        DataComponentType<string> name = NewStringType();
        DataComponentType<int> count = NewIntType();
        var alpha = new TestValue("alpha");

        Holder<TestValue> plain = Holder.Direct(alpha);
        Assert.True(plain.AreComponentsBound());
        Assert.Same(DataComponentMap.EMPTY, plain.Components());
        Assert.True(plain.Unwrap().IsRight);
        Assert.Same(alpha, plain.Unwrap().RightValue());
        Assert.False(plain.Has(name));

        DataComponentMap components = new DataComponentMap.Builder()
            .Set(name, "component")
            .Set(count, 5)
            .Build();
        Holder<TestValue> direct = Holder.Direct(alpha, components);
        Assert.Same(components, direct.Components());
        Assert.Equal("component", direct.Get(name).Value);
        Assert.Equal("component", direct.GetOrDefault(name, "fallback"));
        Assert.Equal("fallback", direct.GetOrDefault(NewStringType(), "fallback"));
        Assert.True(direct.Has(name));
        Assert.Equal(new[] { "component" }, direct.GetAllOfType<string>());
        Assert.Equal(new[] { 5 }, direct.GetAllOfType<int>());
        Assert.Equal(new TypedDataComponent<string>(name, "component"), direct.GetTyped(name));

        Holder<TestValue> equalDirect = Holder.Direct(new TestValue("alpha"), components);
        Assert.Equal(direct, equalDirect);
        Assert.Equal(direct.GetHashCode(), equalDirect.GetHashCode());
        Assert.NotEqual(direct, plain);
        Assert.NotEqual(plain, Holder.Direct(new TestValue("beta")));

        var registry = new MappedRegistry<TestValue>(TestRegistryKey, Lifecycle.Stable);
        ResourceKey<TestValue> alphaKey = Key("alpha");
        Holder<TestValue>.Reference reference = registry.Register(alphaKey, alpha);
        registry.Freeze();
        Assert.False(reference.AreComponentsBound());
        InvalidOperationException unbound = Assert.Throws<InvalidOperationException>(() => reference.Components());
        Assert.Equal("Components not bound yet", unbound.Message);
        Assert.True(reference.Unwrap().IsLeft);
        Assert.Same(alphaKey, reference.Unwrap().LeftValue());

        reference.BindComponents(components);
        Assert.True(reference.AreComponentsBound());
        Assert.Same(components, reference.Components());
        Assert.Equal("component", reference.Get(name).Value);
        Assert.True(reference.Has(count));
        Assert.Equal("component", reference.GetAllOfType<string>().Single());
    }

    // ---- Codecs ----

    [Fact]
    public void Component_map_codecs_round_trip_and_filter_transient_types()
    {
        DataComponentType<string> name = TypeHolder.Name();
        DataComponentType<int> count = TypeHolder.Count();
        DataComponentType<int> transient = TypeHolder.Transient();

        Codec<DataComponentType> typeCodec = Codec.String.FlatXmap<DataComponentType>(
            static id => id switch
            {
                "name" => DataResult<DataComponentType>.Success(TypeHolder.Name()),
                "count" => DataResult<DataComponentType>.Success(TypeHolder.Count()),
                "transient" => DataResult<DataComponentType>.Success(TypeHolder.Transient()),
                _ => DataResult<DataComponentType>.Error(() => "Unknown component type: " + id),
            },
            static type => type == TypeHolder.Name()
                ? DataResult<string>.Success("name")
                : type == TypeHolder.Count()
                    ? DataResult<string>.Success("count")
                    : type == TypeHolder.Transient()
                        ? DataResult<string>.Success("transient")
                        : DataResult<string>.Error(() => "Unknown component type: " + type));

        Codec<DataComponentMap> codec = DataComponentMap.MakeCodec(typeCodec);
        DataComponentMap map = new DataComponentMap.Builder()
            .Set(name, "hello")
            .Set(count, 42)
            .Build();
        Tag encoded = codec.EncodeStart(Ops, map).GetOrThrow();
        CompoundTag compound = Assert.IsType<CompoundTag>(encoded);
        Assert.Equal(StringTag.ValueOf("hello"), compound.Get("name"));
        Assert.Equal(IntTag.ValueOf(42), compound.Get("count"));
        DataComponentMap decoded = codec.Parse(Ops, encoded).GetOrThrow();
        Assert.Equal(map, decoded);
        Assert.Equal("hello", decoded.Get(name).Value);
        Assert.Equal(42, decoded.Get(count).Value);

        DataComponentMap withTransient = new DataComponentMap.Builder()
            .Set(name, "kept")
            .Set(transient, 9)
            .Build();
        Tag filtered = codec.EncodeStart(Ops, withTransient).GetOrThrow();
        CompoundTag filteredCompound = Assert.IsType<CompoundTag>(filtered);
        Assert.Equal(1, filteredCompound.Size());
        Assert.True(filteredCompound.Contains("name"));
        DataComponentMap filteredDecoded = codec.Parse(Ops, filtered).GetOrThrow();
        Assert.Equal(1, filteredDecoded.Size());
        Assert.Equal("kept", filteredDecoded.Get(name).Value);

        DataComponentMap empty = DataComponentMap.EMPTY;
        Tag encodedEmpty = DataComponentMap.Codec.EncodeStart(Ops, empty).GetOrThrow();
        Assert.Equal(new CompoundTag(), encodedEmpty);
        Assert.Same(empty, DataComponentMap.Codec.Parse(Ops, encodedEmpty).GetOrThrow());

        TypedDataComponent<string> typed = new(name, "encoded");
        Assert.Equal(StringTag.ValueOf("encoded"), typed.EncodeValue(Ops).GetOrThrow());
        TypedDataComponent<int> transientComponent = new(transient, 3);
        DataResult<Tag> notEncodable = transientComponent.EncodeValue(Ops);
        Assert.False(notEncodable.IsSuccess);
        Assert.Equal("Component of type [unregistered] is not encodable", notEncodable.ErrorMessage);
    }

    [Fact]
    public void Patch_codec_handles_empty_transient_and_registry_errors()
    {
        DataComponentType<int> transient = DataComponentType.CreateBuilder<int>().Build();
        DataComponentType<string> unregistered = NewStringType();

        Tag encodedEmpty = DataComponentPatch.Codec.EncodeStart(Ops, DataComponentPatch.EMPTY).GetOrThrow();
        Assert.Equal(new CompoundTag(), encodedEmpty);
        Assert.Same(DataComponentPatch.EMPTY, DataComponentPatch.Codec.Parse(Ops, encodedEmpty).GetOrThrow());

        DataComponentPatch transientPatch = DataComponentPatch.CreateBuilder().Set(transient, 5).Build();
        Tag encodedTransient = DataComponentPatch.Codec.EncodeStart(Ops, transientPatch).GetOrThrow();
        Assert.Equal(new CompoundTag(), encodedTransient);
        Assert.Same(DataComponentPatch.EMPTY, DataComponentPatch.Codec.Parse(Ops, encodedTransient).GetOrThrow());

        DataResult<Tag> unregisteredEncode = DataComponentPatch.Codec.EncodeStart(
            Ops,
            DataComponentPatch.CreateBuilder().Set(unregistered, "value").Build());
        Assert.False(unregisteredEncode.IsSuccess);
        Assert.Contains("Unregistered component: [unregistered]", unregisteredEncode.ErrorMessage);

        var unknownInput = new CompoundTag();
        unknownInput.PutInt("minecraft:missing", 1);
        DataResult<DataComponentPatch> unknownDecode = DataComponentPatch.Codec.Parse(Ops, unknownInput);
        Assert.False(unknownDecode.IsSuccess);
        Assert.StartsWith("No component with type: 'minecraft:missing'", unknownDecode.ErrorMessage);
        Assert.Contains("missed input:", unknownDecode.ErrorMessage);
        Assert.Throws<InvalidOperationException>(() => DataComponentPatch.Codec.Parse(Ops, unknownInput).GetOrThrow());
    }

    private static class TypeHolder
    {
        public static readonly DataComponentType<string> NameType = NewStringType();
        public static readonly DataComponentType<int> CountType = NewIntType();
        public static readonly DataComponentType<int> TransientType = DataComponentType.CreateBuilder<int>().Build();

        public static DataComponentType<string> Name() => NameType;

        public static DataComponentType<int> Count() => CountType;

        public static DataComponentType<int> Transient() => TransientType;
    }

    private sealed record TestValue(string Name);
}
