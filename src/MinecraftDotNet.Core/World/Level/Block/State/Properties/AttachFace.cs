using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// The face a block is attached to. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.AttachFace</c> enum.
/// </summary>
public sealed class AttachFace : StringRepresentable
{
    public static readonly AttachFace Floor = new("FLOOR", "floor");
    public static readonly AttachFace Wall = new("WALL", "wall");
    public static readonly AttachFace Ceiling = new("CEILING", "ceiling");

    private static readonly AttachFace[] AllValues = [Floor, Wall, Ceiling];

    private readonly string _name;
    private readonly string _id;

    private AttachFace(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public static AttachFace[] Values => (AttachFace[])AllValues.Clone();

    public static AttachFace? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static AttachFace ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (AttachFace value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant AttachFace." + name, nameof(name));
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
