using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Sculk sensor phase. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.SculkSensorPhase</c> enum.
/// </summary>
public sealed class SculkSensorPhase : StringRepresentable
{
    public static readonly SculkSensorPhase Inactive = new("INACTIVE", "inactive");
    public static readonly SculkSensorPhase Active = new("ACTIVE", "active");
    public static readonly SculkSensorPhase Cooldown = new("COOLDOWN", "cooldown");

    private static readonly SculkSensorPhase[] AllValues = [Inactive, Active, Cooldown];

    private readonly string _name;
    private readonly string _id;

    private SculkSensorPhase(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static SculkSensorPhase[] Values => (SculkSensorPhase[])AllValues.Clone();

    public static SculkSensorPhase? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static SculkSensorPhase ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (SculkSensorPhase value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant SculkSensorPhase." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
