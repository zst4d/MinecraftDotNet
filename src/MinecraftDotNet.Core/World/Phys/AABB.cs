using MinecraftDotNet.Core;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.LevelGen.Structure;

namespace MinecraftDotNet.World.Phys;

/// <summary>
/// An axis-aligned bounding box in double coordinates.
/// Port of the Java 26.3 <c>net.minecraft.world.phys.AABB</c>.
/// </summary>
public readonly struct AABB : IEquatable<AABB>
{
    private const double Epsilon = 1.0E-7;

    public AABB(double minX, double minY, double minZ, double maxX, double maxY, double maxZ)
    {
        MinX = Math.Min(minX, maxX);
        MinY = Math.Min(minY, maxY);
        MinZ = Math.Min(minZ, maxZ);
        MaxX = Math.Max(minX, maxX);
        MaxY = Math.Max(minY, maxY);
        MaxZ = Math.Max(minZ, maxZ);
    }

    public AABB(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        double x = pos.X;
        double y = pos.Y;
        double z = pos.Z;
        MinX = x;
        MinY = y;
        MinZ = z;
        MaxX = x + 1.0;
        MaxY = y + 1.0;
        MaxZ = z + 1.0;
    }

    public AABB(Vec3 begin, Vec3 end)
        : this(begin.X, begin.Y, begin.Z, end.X, end.Y, end.Z)
    {
    }

    public double MinX { get; }

    public double MinY { get; }

    public double MinZ { get; }

    public double MaxX { get; }

    public double MaxY { get; }

    public double MaxZ { get; }

    public static AABB Of(BoundingBox box) =>
        new(box.MinX, box.MinY, box.MinZ, box.MaxX + 1, box.MaxY + 1, box.MaxZ + 1);

    public static AABB UnitCubeFromLowerCorner(Vec3 pos) =>
        new(pos.X, pos.Y, pos.Z, pos.X + 1.0, pos.Y + 1.0, pos.Z + 1.0);

    public static AABB EncapsulatingFullBlocks(BlockPos pos0, BlockPos pos1)
    {
        ArgumentNullException.ThrowIfNull(pos0);
        ArgumentNullException.ThrowIfNull(pos1);
        return new AABB(
            Math.Min(pos0.X, pos1.X),
            Math.Min(pos0.Y, pos1.Y),
            Math.Min(pos0.Z, pos1.Z),
            Math.Max(pos0.X, pos1.X) + 1,
            Math.Max(pos0.Y, pos1.Y) + 1,
            Math.Max(pos0.Z, pos1.Z) + 1);
    }

    public AABB SetMinX(double minX) => new(minX, MinY, MinZ, MaxX, MaxY, MaxZ);

    public AABB SetMinY(double minY) => new(MinX, minY, MinZ, MaxX, MaxY, MaxZ);

    public AABB SetMinZ(double minZ) => new(MinX, MinY, minZ, MaxX, MaxY, MaxZ);

    public AABB SetMaxX(double maxX) => new(MinX, MinY, MinZ, maxX, MaxY, MaxZ);

    public AABB SetMaxY(double maxY) => new(MinX, MinY, MinZ, MaxX, maxY, MaxZ);

    public AABB SetMaxZ(double maxZ) => new(MinX, MinY, MinZ, MaxX, MaxY, maxZ);

    public double Min(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(MinX, MinY, MinZ);
    }

    public double Max(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return axis.Choose(MaxX, MaxY, MaxZ);
    }

    public AABB Contract(double xa, double ya, double za)
    {
        double minX = MinX;
        double minY = MinY;
        double minZ = MinZ;
        double maxX = MaxX;
        double maxY = MaxY;
        double maxZ = MaxZ;
        if (xa < 0.0)
        {
            minX -= xa;
        }
        else if (xa > 0.0)
        {
            maxX -= xa;
        }

        if (ya < 0.0)
        {
            minY -= ya;
        }
        else if (ya > 0.0)
        {
            maxY -= ya;
        }

        if (za < 0.0)
        {
            minZ -= za;
        }
        else if (za > 0.0)
        {
            maxZ -= za;
        }

        return new AABB(minX, minY, minZ, maxX, maxY, maxZ);
    }

    public AABB ExpandTowards(Vec3 delta) => ExpandTowards(delta.X, delta.Y, delta.Z);

    public AABB ExpandTowards(double xa, double ya, double za)
    {
        double minX = MinX;
        double minY = MinY;
        double minZ = MinZ;
        double maxX = MaxX;
        double maxY = MaxY;
        double maxZ = MaxZ;
        if (xa < 0.0)
        {
            minX += xa;
        }
        else if (xa > 0.0)
        {
            maxX += xa;
        }

        if (ya < 0.0)
        {
            minY += ya;
        }
        else if (ya > 0.0)
        {
            maxY += ya;
        }

        if (za < 0.0)
        {
            minZ += za;
        }
        else if (za > 0.0)
        {
            maxZ += za;
        }

        return new AABB(minX, minY, minZ, maxX, maxY, maxZ);
    }

    public AABB Inflate(double xAdd, double yAdd, double zAdd) =>
        new(MinX - xAdd, MinY - yAdd, MinZ - zAdd, MaxX + xAdd, MaxY + yAdd, MaxZ + zAdd);

    public AABB Inflate(double amountToAddInAllDirections) =>
        Inflate(amountToAddInAllDirections, amountToAddInAllDirections, amountToAddInAllDirections);

    public AABB Intersect(AABB other) =>
        new(
            Math.Max(MinX, other.MinX),
            Math.Max(MinY, other.MinY),
            Math.Max(MinZ, other.MinZ),
            Math.Min(MaxX, other.MaxX),
            Math.Min(MaxY, other.MaxY),
            Math.Min(MaxZ, other.MaxZ));

    public AABB Minmax(AABB other) =>
        new(
            Math.Min(MinX, other.MinX),
            Math.Min(MinY, other.MinY),
            Math.Min(MinZ, other.MinZ),
            Math.Max(MaxX, other.MaxX),
            Math.Max(MaxY, other.MaxY),
            Math.Max(MaxZ, other.MaxZ));

    public AABB Move(double xa, double ya, double za) =>
        new(MinX + xa, MinY + ya, MinZ + za, MaxX + xa, MaxY + ya, MaxZ + za);

    public AABB Move(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new AABB(
            MinX + pos.X, MinY + pos.Y, MinZ + pos.Z,
            MaxX + pos.X, MaxY + pos.Y, MaxZ + pos.Z);
    }

    public AABB Move(Vec3 pos) => Move(pos.X, pos.Y, pos.Z);

    public bool Intersects(AABB aabb) =>
        Intersects(aabb.MinX, aabb.MinY, aabb.MinZ, aabb.MaxX, aabb.MaxY, aabb.MaxZ);

    public bool Intersects(double minX, double minY, double minZ, double maxX, double maxY, double maxZ) =>
        MinX < maxX && MaxX > minX && MinY < maxY && MaxY > minY && MinZ < maxZ && MaxZ > minZ;

    public bool Intersects(Vec3 min, Vec3 max) =>
        Intersects(
            Math.Min(min.X, max.X), Math.Min(min.Y, max.Y), Math.Min(min.Z, max.Z),
            Math.Max(min.X, max.X), Math.Max(min.Y, max.Y), Math.Max(min.Z, max.Z));

    public bool Intersects(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return Intersects(pos.X, pos.Y, pos.Z, pos.X + 1, pos.Y + 1, pos.Z + 1);
    }

    public bool Contains(Vec3 vec) => Contains(vec.X, vec.Y, vec.Z);

    public bool Contains(double x, double y, double z) =>
        x >= MinX && x < MaxX && y >= MinY && y < MaxY && z >= MinZ && z < MaxZ;

    public double GetSize()
    {
        double xs = GetXSize();
        double ys = GetYSize();
        double zs = GetZSize();
        return (xs + ys + zs) / 3.0;
    }

    public double GetXSize() => MaxX - MinX;

    public double GetYSize() => MaxY - MinY;

    public double GetZSize() => MaxZ - MinZ;

    public AABB Deflate(double xSubtract, double ySubtract, double zSubtract) =>
        Inflate(-xSubtract, -ySubtract, -zSubtract);

    public AABB Deflate(double amount) => Inflate(-amount);

    public Vec3? Clip(Vec3 from, Vec3 to) =>
        Clip(MinX, MinY, MinZ, MaxX, MaxY, MaxZ, from, to);

    public static Vec3? Clip(
        double minX, double minY, double minZ,
        double maxX, double maxY, double maxZ,
        Vec3 from, Vec3 to)
    {
        double scale = 1.0;
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double dz = to.Z - from.Z;
        Direction? direction = GetDirection(
            minX, minY, minZ, maxX, maxY, maxZ, from, ref scale, null, dx, dy, dz);
        if (direction is null)
        {
            return null;
        }

        return from.Add(scale * dx, scale * dy, scale * dz);
    }

    public static BlockHitResult? Clip(IEnumerable<AABB> aabBs, Vec3 from, Vec3 to, BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(aabBs);
        ArgumentNullException.ThrowIfNull(pos);
        double scale = 1.0;
        Direction? direction = null;
        double dx = to.X - from.X;
        double dy = to.Y - from.Y;
        double dz = to.Z - from.Z;
        foreach (AABB aabb in aabBs)
        {
            AABB moved = aabb.Move(pos);
            direction = GetDirection(
                moved.MinX, moved.MinY, moved.MinZ,
                moved.MaxX, moved.MaxY, moved.MaxZ,
                from, ref scale, direction, dx, dy, dz);
        }

        if (direction is null)
        {
            return null;
        }

        return new BlockHitResult(
            from.Add(scale * dx, scale * dy, scale * dz),
            direction,
            pos,
            false);
    }

    private static Direction? GetDirection(
        double minX, double minY, double minZ,
        double maxX, double maxY, double maxZ,
        Vec3 from, ref double scale, Direction? direction,
        double dx, double dy, double dz)
    {
        if (dx > Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dx, dy, dz, minX, minY, maxY, minZ, maxZ, Direction.West, from.X, from.Y, from.Z);
        }
        else if (dx < -Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dx, dy, dz, maxX, minY, maxY, minZ, maxZ, Direction.East, from.X, from.Y, from.Z);
        }

        if (dy > Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dy, dz, dx, minY, minZ, maxZ, minX, maxX, Direction.Down, from.Y, from.Z, from.X);
        }
        else if (dy < -Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dy, dz, dx, maxY, minZ, maxZ, minX, maxX, Direction.Up, from.Y, from.Z, from.X);
        }

        if (dz > Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dz, dx, dy, minZ, minX, maxX, minY, maxY, Direction.North, from.Z, from.X, from.Y);
        }
        else if (dz < -Epsilon)
        {
            direction = ClipPoint(ref scale, direction, dz, dx, dy, maxZ, minX, maxX, minY, maxY, Direction.South, from.Z, from.X, from.Y);
        }

        return direction;
    }

    private static Direction? ClipPoint(
        ref double scale, Direction? direction,
        double da, double db, double dc,
        double point, double minB, double maxB, double minC, double maxC,
        Direction newDirection,
        double fromA, double fromB, double fromC)
    {
        double s = (point - fromA) / da;
        double pb = fromB + s * db;
        double pc = fromC + s * dc;
        if (0.0 < s && s < scale
            && minB - Epsilon < pb && pb < maxB + Epsilon
            && minC - Epsilon < pc && pc < maxC + Epsilon)
        {
            scale = s;
            return newDirection;
        }

        return direction;
    }

    public bool CollidedAlongVector(Vec3 vector, IReadOnlyList<AABB> aabbs)
    {
        ArgumentNullException.ThrowIfNull(aabbs);
        Vec3 from = GetCenter();
        Vec3 to = from.Add(vector);
        double inflateX = GetXSize() * 0.5 - Epsilon;
        double inflateY = GetYSize() * 0.5 - Epsilon;
        double inflateZ = GetZSize() * 0.5 - Epsilon;
        for (int i = 0; i < aabbs.Count; i++)
        {
            AABB inflated = aabbs[i].Inflate(inflateX, inflateY, inflateZ);
            if (inflated.Contains(to) || inflated.Contains(from))
            {
                return true;
            }

            if (inflated.Clip(from, to).HasValue)
            {
                return true;
            }
        }

        return false;
    }

    public double DistanceToSqr(Vec3 point)
    {
        double dx = Math.Max(Math.Max(MinX - point.X, point.X - MaxX), 0.0);
        double dy = Math.Max(Math.Max(MinY - point.Y, point.Y - MaxY), 0.0);
        double dz = Math.Max(Math.Max(MinZ - point.Z, point.Z - MaxZ), 0.0);
        return Mth.LengthSquared(dx, dy, dz);
    }

    public double DistanceToSqr(AABB boundingBox)
    {
        double dx = Math.Max(Math.Max(MinX - boundingBox.MaxX, boundingBox.MinX - MaxX), 0.0);
        double dy = Math.Max(Math.Max(MinY - boundingBox.MaxY, boundingBox.MinY - MaxY), 0.0);
        double dz = Math.Max(Math.Max(MinZ - boundingBox.MaxZ, boundingBox.MinZ - MaxZ), 0.0);
        return Mth.LengthSquared(dx, dy, dz);
    }

    public bool HasNaN() =>
        double.IsNaN(MinX) || double.IsNaN(MinY) || double.IsNaN(MinZ)
        || double.IsNaN(MaxX) || double.IsNaN(MaxY) || double.IsNaN(MaxZ);

    public Vec3 GetCenter() =>
        new(Mth.Lerp(0.5, MinX, MaxX), Mth.Lerp(0.5, MinY, MaxY), Mth.Lerp(0.5, MinZ, MaxZ));

    public Vec3 GetBottomCenter() =>
        new(Mth.Lerp(0.5, MinX, MaxX), MinY, Mth.Lerp(0.5, MinZ, MaxZ));

    public Vec3 GetMinPosition() => new(MinX, MinY, MinZ);

    public Vec3 GetMaxPosition() => new(MaxX, MaxY, MaxZ);

    public static AABB OfSize(Vec3 center, double sizeX, double sizeY, double sizeZ) =>
        new(
            center.X - sizeX / 2.0, center.Y - sizeY / 2.0, center.Z - sizeZ / 2.0,
            center.X + sizeX / 2.0, center.Y + sizeY / 2.0, center.Z + sizeZ / 2.0);

    public AABB NextDeflated() =>
        new(
            JavaDouble.NextUp(MinX), JavaDouble.NextUp(MinY), JavaDouble.NextUp(MinZ),
            JavaDouble.NextDown(MaxX), JavaDouble.NextDown(MaxY), JavaDouble.NextDown(MaxZ));

    public bool Equals(AABB other) =>
        JavaDouble.Compare(other.MinX, MinX) == 0
        && JavaDouble.Compare(other.MinY, MinY) == 0
        && JavaDouble.Compare(other.MinZ, MinZ) == 0
        && JavaDouble.Compare(other.MaxX, MaxX) == 0
        && JavaDouble.Compare(other.MaxY, MaxY) == 0
        && JavaDouble.Compare(other.MaxZ, MaxZ) == 0;

    public override bool Equals(object? obj) => obj is AABB other && Equals(other);

    public override int GetHashCode()
    {
        int result = JavaDouble.HashCode(MinX);
        result = unchecked(31 * result + JavaDouble.HashCode(MinY));
        result = unchecked(31 * result + JavaDouble.HashCode(MinZ));
        result = unchecked(31 * result + JavaDouble.HashCode(MaxX));
        result = unchecked(31 * result + JavaDouble.HashCode(MaxY));
        return unchecked(31 * result + JavaDouble.HashCode(MaxZ));
    }

    public override string ToString() =>
        $"AABB[{JavaDouble.ToString(MinX)}, {JavaDouble.ToString(MinY)}, {JavaDouble.ToString(MinZ)}] -> "
        + $"[{JavaDouble.ToString(MaxX)}, {JavaDouble.ToString(MaxY)}, {JavaDouble.ToString(MaxZ)}]";
}
