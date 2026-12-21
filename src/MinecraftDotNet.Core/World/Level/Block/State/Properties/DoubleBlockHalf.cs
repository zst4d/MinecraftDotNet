using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block.State.Properties;

/// <summary>
/// Half of a two-block structure. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.properties.DoubleBlockHalf</c> enum.
/// </summary>
public sealed class DoubleBlockHalf : StringRepresentable
{
    public static readonly DoubleBlockHalf Upper = new("UPPER", "upper", Direction.Down);
    public static readonly DoubleBlockHalf Lower = new("LOWER", "lower", Direction.Up);

    private static readonly DoubleBlockHalf[] AllValues = [Upper, Lower];

    private readonly string _name;
    private readonly string _id;
    private readonly Direction _directionToOther;

    private DoubleBlockHalf(string name, string id, Direction directionToOther)
    {
        _name = name;
        _id = id;
        _directionToOther = directionToOther;
    }

    public static DoubleBlockHalf[] Values => (DoubleBlockHalf[])AllValues.Clone();

    public static DoubleBlockHalf? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static DoubleBlockHalf ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (DoubleBlockHalf value in AllValues)
        {
            if (value._name == name)
            {
                return value;
            }
        }

        throw new ArgumentException("No enum constant DoubleBlockHalf." + name, nameof(name));
    }

    public Direction GetDirectionToOther() => _directionToOther;

    public DoubleBlockHalf GetOtherHalf() => ReferenceEquals(this, Upper) ? Lower : Upper;

    public string GetSerializedName() => _id;

    public override string ToString() => _id;
}
