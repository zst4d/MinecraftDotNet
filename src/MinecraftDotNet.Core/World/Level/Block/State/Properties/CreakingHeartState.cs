using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Creaking heart state. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.CreakingHeartState</c> enum.
/// </summary>
public sealed class CreakingHeartState : StringRepresentable
{
    public static readonly CreakingHeartState Uprooted = new("UPROOTED", "uprooted");
    public static readonly CreakingHeartState Dormant = new("DORMANT", "dormant");
    public static readonly CreakingHeartState Awake = new("AWAKE", "awake");

    private static readonly CreakingHeartState[] AllValues = [Uprooted, Dormant, Awake];

    private readonly string _name;
    private readonly string _id;

    private CreakingHeartState(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static CreakingHeartState[] Values => (CreakingHeartState[])AllValues.Clone();

    public static CreakingHeartState? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static CreakingHeartState ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (CreakingHeartState value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant CreakingHeartState." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
