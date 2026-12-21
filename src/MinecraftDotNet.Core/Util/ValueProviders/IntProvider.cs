using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Util.ValueProviders;

/// <summary>
/// A provider of integer values. Port of the Java 26.3
/// <c>net.minecraft.util.valueproviders.IntProvider</c>.
/// </summary>
public interface IntProvider
{
    int Sample(RandomSource random);

    int MinInclusive();

    int MaxInclusive();

    MapCodec<IntProvider> Codec();
}
