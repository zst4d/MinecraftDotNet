using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// A quarter-turn rotation around the Y axis.
/// Partial port of the Java 26.3 <c>net.minecraft.world.level.block.Rotation</c>.
/// </summary>
/// <remarks>
/// Ported: the four values, serialized ids, composition (<see cref="GetRotated"/>),
/// direction rotation and rotation-index rotation.
/// Not yet ported: codecs, <c>BY_ID</c>, <c>rotation()</c> (needs
/// <c>OctahedralGroup</c>), and random/shuffled helpers (need <c>RandomSource</c>).
/// Null arguments throw <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Rotation : StringRepresentable
{
    public static readonly Rotation None = new(0, "NONE", "none");
    public static readonly Rotation Clockwise90 = new(1, "CLOCKWISE_90", "clockwise_90");
    public static readonly Rotation Clockwise180 = new(2, "CLOCKWISE_180", "180");
    public static readonly Rotation CounterClockwise90 = new(3, "COUNTERCLOCKWISE_90", "counterclockwise_90");

    // Enum order and index: NONE = 0, CLOCKWISE_90 = 1, CLOCKWISE_180 = 2, COUNTERCLOCKWISE_90 = 3.
    private static readonly Rotation[] Values = [None, Clockwise90, Clockwise180, CounterClockwise90];

    private readonly int _index;
    private readonly string _name;
    private readonly string _id;

    private Rotation(int index, string name, string id)
    {
        _index = index;
        _name = name;
        _id = id;
    }

    /// <summary>
    /// Applies <paramref name="rot"/> after this rotation. Rotation indices add
    /// modulo 4, matching the Java table (for example CLOCKWISE_90 after
    /// CLOCKWISE_180 is COUNTERCLOCKWISE_90).
    /// </summary>
    public Rotation GetRotated(Rotation rot)
    {
        ArgumentNullException.ThrowIfNull(rot);
        return Values[(_index + rot._index) % Values.Length];
    }

    public Direction Rotate(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (ReferenceEquals(direction.GetAxis(), Direction.Axis.Y))
        {
            return direction;
        }

        if (ReferenceEquals(this, Clockwise90))
        {
            return direction.GetClockWise();
        }

        if (ReferenceEquals(this, Clockwise180))
        {
            return direction.GetOpposite();
        }

        if (ReferenceEquals(this, CounterClockwise90))
        {
            return direction.GetCounterClockWise();
        }

        return direction;
    }

    public int Rotate(int rotation, int steps)
    {
        if (ReferenceEquals(this, Clockwise90))
        {
            return (rotation + steps / 4) % steps;
        }

        if (ReferenceEquals(this, Clockwise180))
        {
            return (rotation + steps / 2) % steps;
        }

        if (ReferenceEquals(this, CounterClockwise90))
        {
            return (rotation + steps * 3 / 4) % steps;
        }

        return rotation;
    }

    public string GetSerializedName() => _id;

    public override string ToString() => _name;
}
