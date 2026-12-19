using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.World.Flag;

/// <summary>Java <c>net.minecraft.world.flag.FeatureFlags</c>.</summary>
public static class FeatureFlags
{
    public static readonly FeatureFlag VANILLA;
    public static readonly FeatureFlag TRADE_REBALANCE;
    public static readonly FeatureFlag REDSTONE_EXPERIMENTS;
    public static readonly FeatureFlag MINECART_IMPROVEMENTS;
    public static readonly FeatureFlagRegistry REGISTRY;
    public static readonly Codec<FeatureFlagSet> CODEC;
    public static readonly FeatureFlagSet VANILLA_SET;
    public static readonly FeatureFlagSet DEFAULT_FLAGS;

    static FeatureFlags()
    {
        var builder = new FeatureFlagRegistry.Builder("main");
        VANILLA = builder.CreateVanilla("vanilla");
        TRADE_REBALANCE = builder.CreateVanilla("trade_rebalance");
        REDSTONE_EXPERIMENTS = builder.CreateVanilla("redstone_experiments");
        MINECART_IMPROVEMENTS = builder.CreateVanilla("minecart_improvements");
        REGISTRY = builder.Build();
        CODEC = REGISTRY.Codec();
        VANILLA_SET = FeatureFlagSet.Of(VANILLA);
        DEFAULT_FLAGS = VANILLA_SET;
    }

    public static string PrintMissingFlags(
        FeatureFlagSet allowedFlags,
        FeatureFlagSet requestedFlags) =>
        PrintMissingFlags(REGISTRY, allowedFlags, requestedFlags);

    public static string PrintMissingFlags(
        FeatureFlagRegistry registry,
        FeatureFlagSet allowedFlags,
        FeatureFlagSet requestedFlags)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(allowedFlags);
        ArgumentNullException.ThrowIfNull(requestedFlags);
        HashSet<Identifier> requestedIds = registry.ToNames(requestedFlags);
        HashSet<Identifier> allowedIds = registry.ToNames(allowedFlags);
        return string.Join(
            ", ",
            requestedIds
                .Where(id => !allowedIds.Contains(id))
                .Select(static id => id.ToString()));
    }

    public static bool IsExperimental(FeatureFlagSet features)
    {
        ArgumentNullException.ThrowIfNull(features);
        return !features.IsSubsetOf(VANILLA_SET);
    }
}
