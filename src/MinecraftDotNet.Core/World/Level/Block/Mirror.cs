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
/// Ported additionally: <see cref="RotationGroup"/> (Java <c>rotation()</c>),
/// <see cref="ByName(string?)"/> and <see cref="ValueOf(string)"/>.
/// Enum arrays: the public <c>Values</c> property is a clone of Java <c>values()</c>,
/// as Java returns a fresh array per call. Use <see cref="ValueOf"/> for the Java
/// enum constant name (for example <c>"NONE"</c>); <see cref="ByName(string?)"/>
/// looks up the serialized name instead.
/// Ported: <see cref="Codec"/> and <see cref="LegacyCodec"/>. Not yet ported:
/// <c>symbol()</c> (needs <c>Component</c>). Null arguments throw
/// <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Mirror : StringRepresentable
{
    public static readonly Mirror None = new("NONE", "none", OctahedralGroup.Identity);
    public static readonly Mirror LeftRight = new("LEFT_RIGHT", "left_right", OctahedralGroup.InvertZ);
    public static readonly Mirror FrontBack = new("FRONT_BACK", "front_back", OctahedralGroup.InvertX);

    private static readonly Mirror[] AllValues = [None, LeftRight, FrontBack];

    /// <summary>Java <c>Mirror.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<Mirror> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    /// <summary>Java <c>Mirror.LEGACY_CODEC</c> (deprecated): decodes enum constant names.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Mirror> LegacyCodec =
        ExtraCodecs.LegacyEnum<Mirror>(ValueOf);

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static Mirror[] Values => (Mirror[])AllValues.Clone();

    private readonly string _name;
    private readonly string _id;
    private readonly OctahedralGroup _rotation;

    private Mirror(string name, string id, OctahedralGroup rotation)
    {
        _name = name;
        _id = id;
        _rotation = rotation;
    }

    public OctahedralGroup RotationGroup => _rotation;

    public static Mirror? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public static Mirror ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (Mirror m in AllValues)
        {
            if (m._name == name) return m;
        }
        throw new ArgumentException("No enum constant Mirror." + name, nameof(name));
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
