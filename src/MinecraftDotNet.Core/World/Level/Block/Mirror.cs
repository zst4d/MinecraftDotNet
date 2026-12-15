using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// A mirror along the X or Z axis.
/// Partial port of the Java 26.3 <c>net.minecraft.world.level.block.Mirror</c>.
/// </summary>
/// <remarks>
/// Ported: the three values, serialized ids, mirroring of a rotation index,
/// mirroring of a direction, and the rotation a mirror needs for an axis.
/// The Java methods <c>mirror(int, int)</c> and <c>mirror(Direction)</c> are
/// named <see cref="MirrorRotation"/> and <see cref="MirrorDirection"/> here
/// because C# does not allow a member with the same name as its class.
/// Not yet ported: codecs, <c>rotation()</c> (needs <c>OctahedralGroup</c>),
/// and <c>symbol()</c> (needs <c>Component</c>). Null arguments throw
/// <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Mirror : StringRepresentable
{
    public static readonly Mirror None = new("NONE", "none");
    public static readonly Mirror LeftRight = new("LEFT_RIGHT", "left_right");
    public static readonly Mirror FrontBack = new("FRONT_BACK", "front_back");

    private readonly string _name;
    private readonly string _id;

    private Mirror(string name, string id)
    {
        _name = name;
        _id = id;
    }

    public int MirrorRotation(int rotation, int steps)
    {
        int halfSteps = steps / 2;
        int correctedRotation = rotation > halfSteps ? rotation - steps : rotation;

        if (ReferenceEquals(this, LeftRight))
        {
            return (halfSteps - correctedRotation + steps) % steps;
        }

        if (ReferenceEquals(this, FrontBack))
        {
            return (steps - correctedRotation) % steps;
        }

        return rotation;
    }

    public Rotation GetRotation(Direction value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Direction.Axis axis = value.GetAxis();
        return (!ReferenceEquals(this, LeftRight) || !ReferenceEquals(axis, Direction.Axis.Z))
            && (!ReferenceEquals(this, FrontBack) || !ReferenceEquals(axis, Direction.Axis.X))
            ? Rotation.None
            : Rotation.Clockwise180;
    }

    public Direction MirrorDirection(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (ReferenceEquals(this, FrontBack) && ReferenceEquals(direction.GetAxis(), Direction.Axis.X))
        {
            return direction.GetOpposite();
        }

        return ReferenceEquals(this, LeftRight) && ReferenceEquals(direction.GetAxis(), Direction.Axis.Z)
            ? direction.GetOpposite()
            : direction;
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
