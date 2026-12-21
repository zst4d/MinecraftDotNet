using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Tilt state of an amethyst cluster or budding block. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.Tilt</c> enum.
/// </summary>
public sealed class Tilt : StringRepresentable
{
    public static readonly Tilt None = new("NONE", "none", true);
    public static readonly Tilt Unstable = new("UNSTABLE", "unstable", false);
    public static readonly Tilt Partial = new("PARTIAL", "partial", true);
    public static readonly Tilt Full = new("FULL", "full", true);

    private static readonly Tilt[] AllValues = [None, Unstable, Partial, Full];

    private readonly string _name;
    private readonly string _id;
    private readonly bool _causesVibration;

    private Tilt(string name, string id, bool causesVibration)
    {
        _name = name;
        _id = id;
        _causesVibration = causesVibration;
    }

    public static Tilt[] Values => (Tilt[])AllValues.Clone();

    public static Tilt? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static Tilt ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (Tilt value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant Tilt." + name, nameof(name));
    }

    public bool CausesVibration() => _causesVibration;

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
