using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Phys;

/// <summary>
/// An immutable double-precision position or vector.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.Vec3</c>.
/// </summary>
public readonly struct Vec3 : Position, IEquatable<Vec3>
{
    public static readonly Vec3 Zero = new(0.0, 0.0, 0.0);
    public static readonly Vec3 XAxis = new(1.0, 0.0, 0.0);
    public static readonly Vec3 YAxis = new(0.0, 1.0, 0.0);
    public static readonly Vec3 ZAxis = new(0.0, 0.0, 1.0);

    public Vec3(double x, double y, double z)
    {
        X = x;
        Y = y;
        Z = z;
    }

    public Vec3(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        X = vec.X;
        Y = vec.Y;
        Z = vec.Z;
    }

    public double X { get; }

    public double Y { get; }

    public double Z { get; }

    public static Vec3 AtLowerCornerOf(Vec3i pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new Vec3(pos.X, pos.Y, pos.Z);
    }

    public static Vec3 AtLowerCornerWithOffset(Vec3i pos, double x, double y, double z)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new Vec3(pos.X + x, pos.Y + y, pos.Z + z);
    }

    public static Vec3 AtCenterOf(Vec3i pos) => AtLowerCornerWithOffset(pos, 0.5, 0.5, 0.5);

    public static Vec3 AtCenterOfWithY(Vec3i pos, double y)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new Vec3(pos.X + 0.5, y, pos.Z + 0.5);
    }

    public static Vec3 AtBottomCenterOf(Vec3i pos) => AtLowerCornerWithOffset(pos, 0.5, 0.0, 0.5);

    public static Vec3 UpFromBottomCenterOf(Vec3i pos, double yOffset) =>
        AtLowerCornerWithOffset(pos, 0.5, yOffset, 0.5);

    public Vec3 VectorTo(Vec3 vec) => new(vec.X - X, vec.Y - Y, vec.Z - Z);

    public Vec3 Normalize()
    {
        double distance = Math.Sqrt(X * X + Y * Y + Z * Z);
        return distance < 1.0E-5F ? Zero : new Vec3(X / distance, Y / distance, Z / distance);
    }

    public double Dot(Vec3 vec) => X * vec.X + Y * vec.Y + Z * vec.Z;

    public Vec3 Cross(Vec3 vec) =>
        new(Y * vec.Z - Z * vec.Y, Z * vec.X - X * vec.Z, X * vec.Y - Y * vec.X);

    public Vec3 Subtract(Vec3 vec) => Subtract(vec.X, vec.Y, vec.Z);

    public Vec3 Subtract(double value) => Subtract(value, value, value);

    public Vec3 Subtract(double x, double y, double z) => Add(-x, -y, -z);

    public Vec3 Add(double value) => Add(value, value, value);

    public Vec3 Add(Vec3 vec) => Add(vec.X, vec.Y, vec.Z);

    public Vec3 Add(double x, double y, double z) => new(X + x, Y + y, Z + z);

    public bool CloserThan(Position pos, double distance)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return DistanceToSqr(pos.X, pos.Y, pos.Z) < distance * distance;
    }

    public bool CloserThan(Vec3 vec, double distanceXZ, double distanceY)
    {
        double dx = vec.X - X;
        double dy = vec.Y - Y;
        double dz = vec.Z - Z;
        return Mth.LengthSquared(dx, dz) < Mth.Square(distanceXZ) && Math.Abs(dy) < distanceY;
    }

    public double DistanceTo(Vec3 vec)
    {
        double xd = vec.X - X;
        double yd = vec.Y - Y;
        double zd = vec.Z - Z;
        return Math.Sqrt(xd * xd + yd * yd + zd * zd);
    }

    public double DistanceToSqr(Vec3 vec)
    {
        double xd = vec.X - X;
        double yd = vec.Y - Y;
        double zd = vec.Z - Z;
        return xd * xd + yd * yd + zd * zd;
    }

    public double DistanceToSqr(double x, double y, double z)
    {
        double xd = x - X;
        double yd = y - Y;
        double zd = z - Z;
        return xd * xd + yd * yd + zd * zd;
    }

    public Vec3 Scale(double scale) => Multiply(scale, scale, scale);

    public Vec3 Reverse() => Scale(-1.0);

    public Vec3 Multiply(Vec3 scale) => Multiply(scale.X, scale.Y, scale.Z);

    public Vec3 Multiply(double xScale, double yScale, double zScale) =>
        new(X * xScale, Y * yScale, Z * zScale);

    public Vec3 Horizontal() => new(X, 0.0, Z);

    public Vec3 OffsetRandom(RandomSource random, float offset)
    {
        ArgumentNullException.ThrowIfNull(random);
        return Add(
            (random.NextFloat() - 0.5F) * offset,
            (random.NextFloat() - 0.5F) * offset,
            (random.NextFloat() - 0.5F) * offset);
    }

    public Vec3 OffsetRandomXZ(RandomSource random, float offset)
    {
        ArgumentNullException.ThrowIfNull(random);
        return Add((random.NextFloat() - 0.5F) * offset, 0.0, (random.NextFloat() - 0.5F) * offset);
    }

    public double Length() => Math.Sqrt(X * X + Y * Y + Z * Z);

    public double LengthSqr() => X * X + Y * Y + Z * Z;

    public double HorizontalDistance() => Math.Sqrt(X * X + Z * Z);

    public double HorizontalDistanceSqr() => X * X + Z * Z;

    public Vec3 Lerp(Vec3 vec, double alpha) =>
        new(Mth.Lerp(alpha, X, vec.X), Mth.Lerp(alpha, Y, vec.Y), Mth.Lerp(alpha, Z, vec.Z));

    public Vec3 XRot(float radians)
    {
        float cos = Mth.Cos(radians);
        float sin = Mth.Sin(radians);
        double xx = X;
        double yy = Y * cos + Z * sin;
        double zz = Z * cos - Y * sin;
        return new Vec3(xx, yy, zz);
    }

    public Vec3 YRot(float radians)
    {
        float cos = Mth.Cos(radians);
        float sin = Mth.Sin(radians);
        double xx = X * cos + Z * sin;
        double yy = Y;
        double zz = Z * cos - X * sin;
        return new Vec3(xx, yy, zz);
    }

    public Vec3 ZRot(float radians)
    {
        float cos = Mth.Cos(radians);
        float sin = Mth.Sin(radians);
        double xx = X * cos + Y * sin;
        double yy = Y * cos - X * sin;
        double zz = Z;
        return new Vec3(xx, yy, zz);
    }

    public Vec3 RotateClockwise90() => new(-Z, Y, X);

    public static Vec3 DirectionFromRotation(float rotX, float rotY)
    {
        float degreesToRadians = (float)(Math.PI / 180.0);
        float yCos = Mth.Cos(-rotY * degreesToRadians - (float)Math.PI);
        float ySin = Mth.Sin(-rotY * degreesToRadians - (float)Math.PI);
        float xCos = -Mth.Cos(-rotX * degreesToRadians);
        float xSin = Mth.Sin(-rotX * degreesToRadians);
        return new Vec3(ySin * xCos, xSin, yCos * xCos);
    }

    public double Get(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(X, Y, Z);
    }

    public Vec3 With(Direction.Axis axis, double value)
    {
        ArgumentNullException.ThrowIfNull(axis);
        double x = ReferenceEquals(axis, Direction.Axis.X) ? value : X;
        double y = ReferenceEquals(axis, Direction.Axis.Y) ? value : Y;
        double z = ReferenceEquals(axis, Direction.Axis.Z) ? value : Z;
        return new Vec3(x, y, z);
    }

    public Vec3 Relative(Direction direction, double distance)
    {
        ArgumentNullException.ThrowIfNull(direction);
        Vec3i normal = direction.GetUnitVec3i();
        return new Vec3(X + distance * normal.X, Y + distance * normal.Y, Z + distance * normal.Z);
    }

    public Vec3 ProjectedOn(Vec3 onto)
    {
        double lengthSqr = onto.LengthSqr();
        return lengthSqr == 0.0 ? onto : onto.Scale(Dot(onto)).Scale(1.0 / lengthSqr);
    }

    public bool IsFinite() => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z);

    public bool Equals(Vec3 other) =>
        JavaDouble.Compare(other.X, X) == 0
        && JavaDouble.Compare(other.Y, Y) == 0
        && JavaDouble.Compare(other.Z, Z) == 0;

    public override bool Equals(object? obj) => obj is Vec3 other && Equals(other);

    public override int GetHashCode()
    {
        int result = JavaDouble.HashCode(X);
        result = unchecked(31 * result + JavaDouble.HashCode(Y));
        return unchecked(31 * result + JavaDouble.HashCode(Z));
    }

    public override string ToString() =>
        $"({JavaDouble.ToString(X)}, {JavaDouble.ToString(Y)}, {JavaDouble.ToString(Z)})";
}
