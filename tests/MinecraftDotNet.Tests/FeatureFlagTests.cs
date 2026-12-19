using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Flag;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Feature flag sets, registries and registry lookup filtering, checked against
/// the Java 26.3 <c>FeatureFlagSet</c>, <c>FeatureFlagRegistry</c>,
/// <c>FeatureFlags</c>, <c>FeatureElement</c> and <c>HolderLookup</c> sources.
/// </summary>
public class FeatureFlagTests
{
    [Fact]
    public void FeatureFlagSet_operations_and_registry_codec_match_java()
    {
        var builder = new FeatureFlagRegistry.Builder("main");
        FeatureFlag vanilla = builder.CreateVanilla("vanilla");
        FeatureFlag trade = builder.CreateVanilla("trade_rebalance");
        FeatureFlagRegistry registry = builder.Build();
        FeatureFlagSet empty = FeatureFlagSet.Of();
        FeatureFlagSet vanillaSet = FeatureFlagSet.Of(vanilla);
        FeatureFlagSet tradeSet = FeatureFlagSet.Of(trade);
        FeatureFlagSet both = FeatureFlagSet.Of(vanilla, trade);

        Assert.True(empty.IsEmpty());
        Assert.False(vanillaSet.IsEmpty());
        Assert.True(both.Contains(vanilla));
        Assert.True(both.Contains(trade));
        Assert.False(vanillaSet.Contains(trade));
        Assert.True(empty.IsSubsetOf(both));
        Assert.True(vanillaSet.IsSubsetOf(both));
        Assert.False(both.IsSubsetOf(vanillaSet));
        Assert.True(vanillaSet.Intersects(both));
        Assert.False(both.Intersects(empty));
        Assert.Equal(both, vanillaSet.Join(tradeSet));
        Assert.Equal(tradeSet, both.Subtract(vanillaSet));
        Assert.Same(empty, vanillaSet.Subtract(vanillaSet));
        Assert.Equal(empty, vanillaSet.Subtract(vanillaSet).Join(empty));
        Assert.Same(both, empty.Join(both));
        Assert.Same(both, both.Join(empty));
        Assert.Equal(0, empty.GetHashCode());
        Assert.Equal(-1731926831, vanillaSet.GetHashCode());
        Assert.Equal(-900350358, both.GetHashCode());
        Assert.True(registry.IsSubset(both));
        Assert.Equal(registry.AllFlags(), registry.FromNames(
            new[] { Identifier.Parse("minecraft:vanilla"), Identifier.Parse("minecraft:trade_rebalance") }));
        var unknown = new List<Identifier>();
        Assert.Equal(empty, registry.FromNames(
            new[] { Identifier.Parse("minecraft:unknown") },
            unknown.Add));
        Assert.Equal(new[] { Identifier.Parse("minecraft:unknown") }, unknown);
        Assert.Equal(
            new HashSet<Identifier> { Identifier.Parse("minecraft:vanilla") },
            registry.ToNames(vanillaSet));

        Codec<FeatureFlagSet> codec = registry.Codec();
        Tag encoded = codec.EncodeStart(NbtOps.Instance, both).GetOrThrow();
        Assert.Equal(both, codec.Parse(NbtOps.Instance, encoded).GetOrThrow());
        DataResult<FeatureFlagSet> unknownResult = codec.Parse(
            NbtOps.Instance,
            new ListTag
            {
                StringTag.ValueOf("minecraft:unknown"),
                StringTag.ValueOf("minecraft:unknown"),
            });
        Assert.False(unknownResult.IsSuccess);
        Assert.Equal("Unknown feature ids: [minecraft:unknown]", unknownResult.ErrorMessage);

        var duplicateBuilder = new FeatureFlagRegistry.Builder("duplicate");
        FeatureFlag first = duplicateBuilder.CreateVanilla("flag");
        Assert.Throws<InvalidOperationException>(() => duplicateBuilder.CreateVanilla("flag"));
        FeatureFlagRegistry duplicateRegistry = duplicateBuilder.Build();
        Assert.False(duplicateRegistry.AllFlags().Contains(first));
    }

    [Fact]
    public void FeatureFlags_vanilla_constants_match_java()
    {
        Assert.False(FeatureFlags.IsExperimental(FeatureFlags.DEFAULT_FLAGS));
        Assert.True(FeatureFlags.IsExperimental(
            FeatureFlagSet.Of(FeatureFlags.REDSTONE_EXPERIMENTS)));
        Assert.Equal(
            "minecraft:redstone_experiments",
            FeatureFlags.PrintMissingFlags(
                FeatureFlags.VANILLA_SET,
                FeatureFlagSet.Of(FeatureFlags.REDSTONE_EXPERIMENTS)));
        Assert.Equal(
            FeatureFlags.VANILLA_SET,
            FeatureFlags.CODEC.Parse(
                NbtOps.Instance,
                new ListTag { StringTag.ValueOf("minecraft:vanilla") }).GetOrThrow());
    }

    [Fact]
    public void RegistryLookup_FilterFeatures_filters_only_matching_registries()
    {
        ResourceKey<Registry<FeatureValue>> itemKey =
            ResourceKey.CreateRegistryKey<FeatureValue>(Identifier.Parse("item"));
        ResourceKey<Registry<FeatureValue>> normalKey =
            ResourceKey.CreateRegistryKey<FeatureValue>(Identifier.Parse("flag_options"));
        ResourceKey<FeatureValue> alphaKey =
            ResourceKey.Create(itemKey, Identifier.WithDefaultNamespace("alpha"));
        ResourceKey<FeatureValue> betaKey =
            ResourceKey.Create(itemKey, Identifier.WithDefaultNamespace("beta"));
        var vanillaSet = FeatureFlagSet.Of(FeatureFlags.VANILLA);
        var tradeSet = FeatureFlagSet.Of(FeatureFlags.TRADE_REBALANCE);
        var alpha = new FeatureValue("alpha", vanillaSet);
        var beta = new FeatureValue("beta", tradeSet);
        var itemRegistry = new MappedRegistry<FeatureValue>(itemKey, Lifecycle.Stable);
        itemRegistry.Register(alphaKey, alpha);
        itemRegistry.Register(betaKey, beta);
        itemRegistry.Freeze();
        var normalRegistry = new MappedRegistry<FeatureValue>(normalKey, Lifecycle.Stable);
        ResourceKey<FeatureValue> gammaKey =
            ResourceKey.Create(normalKey, Identifier.WithDefaultNamespace("gamma"));
        normalRegistry.Register(gammaKey, beta);
        normalRegistry.Freeze();

        HolderLookup.RegistryLookup<FeatureValue> filtered =
            itemRegistry.FilterFeatures(vanillaSet);

        Assert.NotSame(itemRegistry, filtered);
        Assert.Same(alphaKey, filtered.GetOrThrow(alphaKey).Key());
        Assert.Null(filtered.Get(betaKey));
        Assert.Equal(new[] { alphaKey }, filtered.ListElementIds().ToArray());
        Assert.Same(normalRegistry, normalRegistry.FilterFeatures(vanillaSet));
    }

    private sealed record FeatureValue(string Name, FeatureFlagSet Required)
        : FeatureElement
    {
        public FeatureFlagSet RequiredFeatures() => Required;
    }
}
