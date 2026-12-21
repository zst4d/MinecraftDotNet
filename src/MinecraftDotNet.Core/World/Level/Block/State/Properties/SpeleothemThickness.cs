using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Thickness of a speleothem. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.SpeleothemThickness</c> enum.
/// </summary>
public sealed class SpeleothemThickness : StringRepresentable
{
    public static readonly SpeleothemThickness TipMerge = new("TIP_MERGE", "tip_merge");
    public static readonly SpeleothemThickness Tip = new("TIP", "tip");
    public static readonly SpeleothemThickness Frustum = new("FRUSTUM", "frustum");
    public static readonly SpeleothemThickness Middle = new("MIDDLE", "middle");
    public static readonly SpeleothemThickness Base = new("BASE", "base");

    private static readonly SpeleothemThickness[] AllValues = [TipMerge, Tip, Frustum, Middle, Base];

    private readonly string _name;
    private readonly string _id;

    private SpeleothemThickness(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static SpeleothemThickness[] Values => (SpeleothemThickness[])AllValues.Clone();

    public static SpeleothemThickness? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static SpeleothemThickness ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (SpeleothemThickness value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant SpeleothemThickness." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
