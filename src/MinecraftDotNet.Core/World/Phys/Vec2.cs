using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Phys;

/// <summary>
/// An immutable single-precision 2D vector. Port of the Java 26.3
/// <c>net.minecraft.world.phys.Vec2</c>.
/// </summary>
/// <remarks>
/// <see cref="Min"/> uses <see cref="float.Epsilon"/> because Java
/// <c>Float.MIN_VALUE</c> is the smallest positive subnormal value, not the most
/// negative finite float. Equality follows Java's field-wise <c>==</c>, and the
/// hash code follows Java <c>Objects.hash</c> with <c>Float.hashCode</c>.
/// </remarks>
public readonly struct Vec2 : IEquatable<Vec2>
{
    public static readonly Vec2 Zero = new(0.0F, 0.0F);
    public static readonly Vec2 One = new(1.0F, 1.0F);
    public static readonly Vec2 UnitX = new(1.0F, 0.0F);
    public static readonly Vec2 NegUnitX = new(-1.0F, 0.0F);
    public static readonly Vec2 UnitY = new(0.0F, 1.0F);
    public static readonly Vec2 NegUnitY = new(0.0F, -1.0F);
    public static readonly Vec2 Max = new(float.MaxValue, float.MaxValue);
    public static readonly Vec2 Min = new(float.Epsilon, float.Epsilon);

    /// <summary>Java <c>Vec2.CODEC</c>.</summary>
    public static readonly Codec<Vec2> Codec = Serialization.Codec.Float
        .ListOf()
        .ComapFlatMap(
            input => MinecraftDotNet.Util.Util.FixedSize(input, 2)
                .Map(static floats => new Vec2(floats[0], floats[1])),
            static vec => new List<float> { vec.X, vec.Y });

    public Vec2(float x, float y)
    {
        X = x;
        Y = y;
    }

    public float X { get; }

    public float Y { get; }

    public Vec2 Scale(float scale) => new(X * scale, Y * scale);

    public float Dot(Vec2 vec) => X * vec.X + Y * vec.Y;

    public Vec2 Add(Vec2 rhs) => new(X + rhs.X, Y + rhs.Y);

    public Vec2 Add(float value) => new(X + value, Y + value);

    public Vec2 Normalized()
    {
        float dist = Mth.Sqrt(X * X + Y * Y);
        return dist < 1.0E-4F ? Zero : new Vec2(X / dist, Y / dist);
    }

    public float Length() => Mth.Sqrt(X * X + Y * Y);

    public float LengthSquared() => X * X + Y * Y;

    public float DistanceToSqr(Vec2 point)
    {
        float xd = point.X - X;
        float yd = point.Y - Y;
        return xd * xd + yd * yd;
    }

    public Vec2 Negated() => new(-X, -Y);

    public Vec2 Rotate(double angleRadians)
    {
        float cosine = Mth.Cos(angleRadians);
        float sine = Mth.Sin(angleRadians);
        return new Vec2(X * cosine - Y * sine, Y * cosine + X * sine);
    }

    public bool Equals(Vec2 other) => X == other.X && Y == other.Y;

    public override bool Equals(object? obj) => obj is Vec2 other && Equals(other);

    public override int GetHashCode() => unchecked(31 * (31 * 1 + JavaFloat.HashCode(X)) + JavaFloat.HashCode(Y));
}
