using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Potent sulfur state. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.PotentSulfurState</c> enum.
/// </summary>
public sealed class PotentSulfurState : StringRepresentable
{
    public static readonly PotentSulfurState Dry = new("DRY", "dry");
    public static readonly PotentSulfurState Wet = new("WET", "wet");
    public static readonly PotentSulfurState Dormant = new("DORMANT", "dormant");
    public static readonly PotentSulfurState Erupting = new("ERUPTING", "erupting");
    public static readonly PotentSulfurState Continuous = new("CONTINUOUS", "continuous");

    private static readonly PotentSulfurState[] AllValues = [Dry, Wet, Dormant, Erupting, Continuous];

    private readonly string _name;
    private readonly string _id;

    private PotentSulfurState(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static PotentSulfurState[] Values => (PotentSulfurState[])AllValues.Clone();

    public static PotentSulfurState? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static PotentSulfurState ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (PotentSulfurState value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant PotentSulfurState." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
