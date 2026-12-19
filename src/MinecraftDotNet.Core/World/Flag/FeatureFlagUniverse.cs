namespace MinecraftDotNet.World.Flag;

/// <summary>Java <c>net.minecraft.world.flag.FeatureFlagUniverse</c>.</summary>
public class FeatureFlagUniverse
{
    private readonly string _id;

    public FeatureFlagUniverse(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        _id = id;
    }

    public override string ToString() => _id;
}
