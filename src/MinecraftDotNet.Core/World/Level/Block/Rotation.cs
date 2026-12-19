using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// A quarter-turn rotation around the Y axis.
/// Partial port of the Java 26.3 <c>net.minecraft.world.level.block.Rotation</c>.
/// </summary>
/// <remarks>
/// Ported: the four values, serialized ids, composition (<see cref="GetRotated"/>),
/// direction rotation and rotation-index rotation, <see cref="RotationGroup"/>
/// (Java <c>rotation()</c>), <see cref="ById"/> (Java <c>BY_ID</c> with WRAP),
/// <see cref="GetRandom(RandomSource)"/> and <see cref="GetShuffled(RandomSource)"/>.
/// Enum arrays: the public <c>Values</c> property is a clone of Java <c>values()</c>,
/// as Java returns a fresh array per call. Use <see cref="ValueOf"/> for the Java
/// enum constant name (for example <c>"NONE"</c>); <see cref="ByName(string?)"/>
/// looks up the serialized name instead.
/// Ported: <see cref="Codec"/> and <see cref="LegacyCodec"/>.
/// Not yet ported: <c>STREAM_CODEC</c>.
/// Null arguments throw <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>. See <c>docs/COMPATIBILITY.md</c>.
/// </remarks>
public sealed class Rotation : StringRepresentable
{
    public static readonly Rotation None = new(0, "NONE", "none", OctahedralGroup.Identity);
    public static readonly Rotation Clockwise90 = new(1, "CLOCKWISE_90", "clockwise_90", OctahedralGroup.Rot90YNeg);
    public static readonly Rotation Clockwise180 = new(2, "CLOCKWISE_180", "180", OctahedralGroup.Rot180FaceXZ);
    public static readonly Rotation CounterClockwise90 = new(3, "COUNTERCLOCKWISE_90", "counterclockwise_90", OctahedralGroup.Rot90YPos);

    // NONE = 0, CLOCKWISE_90 = 1, CLOCKWISE_180 = 2, COUNTERCLOCKWISE_90 = 3.
    private static readonly Rotation[] AllValues = [None, Clockwise90, Clockwise180, CounterClockwise90];

    /// <summary>Java <c>Rotation.CODEC</c>.</summary>
    public static readonly StringRepresentable.EnumCodec<Rotation> Codec =
        StringRepresentable.FromEnum(() => AllValues);

    /// <summary>Java <c>Rotation.LEGACY_CODEC</c> (deprecated): decodes enum constant names.</summary>
    public static readonly MinecraftDotNet.Serialization.Codec<Rotation> LegacyCodec =
        ExtraCodecs.LegacyEnum<Rotation>(ValueOf);

    /// <summary>Java <c>values()</c>. Returns a fresh array on each call.</summary>
    public static Rotation[] Values => (Rotation[])AllValues.Clone();

    private readonly int _index;
    private readonly string _name;
    private readonly string _id;
    private readonly OctahedralGroup _rotation;

    private Rotation(int index, string name, string id, OctahedralGroup rotation)
    {
        _index = index;
        _name = name;
        _id = id;
        _rotation = rotation;
    }

    private int GetIndex() => _index;

    /// <summary>Java <c>BY_ID</c>: index with WRAP out-of-bounds strategy.</summary>
    public static Rotation ById(int id) => AllValues[((id % AllValues.Length) + AllValues.Length) % AllValues.Length];

    public static Rotation ValueOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (Rotation r in AllValues)
        {
            if (r._name == name) return r;
        }
        throw new ArgumentException("No enum constant Rotation." + name, nameof(name));
    }

    public static Rotation? ByName(string? name) => StringRepresentable.ByName(AllValues, name);

    public OctahedralGroup RotationGroup => _rotation;

    public static Rotation GetRandom(RandomSource random) => MinecraftDotNet.Util.Util.GetRandom(AllValues, random);

    public static List<Rotation> GetShuffled(RandomSource random) => MinecraftDotNet.Util.Util.ShuffledCopy(AllValues, random);

    /// <summary>
    /// Applies <paramref name="rot"/> after this rotation. Rotation indices add
    /// modulo 4, matching the Java table (for example CLOCKWISE_90 after
    /// CLOCKWISE_180 is COUNTERCLOCKWISE_90).
    /// </summary>
    public Rotation GetRotated(Rotation rot)
    {
        ArgumentNullException.ThrowIfNull(rot);
        return AllValues[(_index + rot._index) % AllValues.Length];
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
