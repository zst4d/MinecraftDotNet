namespace MinecraftDotNet.World.Flag;

/// <summary>Java <c>net.minecraft.world.flag.FeatureFlag</c>.</summary>
public class FeatureFlag
{
    internal FeatureFlag(FeatureFlagUniverse universe, int bit)
    {
        Universe = universe;
        Mask = 1L << bit;
    }

    internal FeatureFlagUniverse Universe { get; }

    internal long Mask { get; }
}
