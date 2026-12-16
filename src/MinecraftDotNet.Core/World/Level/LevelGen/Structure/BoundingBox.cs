using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level;

namespace MinecraftDotNet.World.Level.LevelGen.Structure;

/// <summary>
/// An immutable integer bounding box.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.structure.BoundingBox</c>.
/// Java's mutating <c>encapsulate</c>/<c>move</c> methods return new values here.
/// </summary>
public readonly struct BoundingBox : IEquatable<BoundingBox>
{
    public BoundingBox(BlockPos content)
    {
        ArgumentNullException.ThrowIfNull(content);
        MinX = content.X;
        MinY = content.Y;
        MinZ = content.Z;
        MaxX = content.X;
        MaxY = content.Y;
        MaxZ = content.Z;
    }

    public BoundingBox(int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
    {
        int loX = minX;
        int loY = minY;
        int loZ = minZ;
        int hiX = maxX;
        int hiY = maxY;
        int hiZ = maxZ;
        if (maxX < minX || maxY < minY || maxZ < minZ)
        {
            loX = Math.Min(minX, maxX);
            loY = Math.Min(minY, maxY);
            loZ = Math.Min(minZ, maxZ);
            hiX = Math.Max(minX, maxX);
            hiY = Math.Max(minY, maxY);
            hiZ = Math.Max(minZ, maxZ);
        }

        MinX = loX;
        MinY = loY;
        MinZ = loZ;
        MaxX = hiX;
        MaxY = hiY;
        MaxZ = hiZ;
    }

    public int MinX { get; }

    public int MinY { get; }

    public int MinZ { get; }

    public int MaxX { get; }

    public int MaxY { get; }

    public int MaxZ { get; }

    public static BoundingBox FromCorners(Vec3i pos0, Vec3i pos1)
    {
        ArgumentNullException.ThrowIfNull(pos0);
        ArgumentNullException.ThrowIfNull(pos1);
        return new BoundingBox(
            Math.Min(pos0.X, pos1.X),
            Math.Min(pos0.Y, pos1.Y),
            Math.Min(pos0.Z, pos1.Z),
            Math.Max(pos0.X, pos1.X),
            Math.Max(pos0.Y, pos1.Y),
            Math.Max(pos0.Z, pos1.Z));
    }

    public static BoundingBox Infinite() =>
        new(int.MinValue, int.MinValue, int.MinValue, int.MaxValue, int.MaxValue, int.MaxValue);

    public static BoundingBox OrientBox(
        int footX, int footY, int footZ,
        int offX, int offY, int offZ,
        int width, int height, int depth,
        Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (ReferenceEquals(direction, Direction.North))
        {
            return new BoundingBox(
                footX + offX, footY + offY, footZ - depth + 1 + offZ,
                footX + width - 1 + offX, footY + height - 1 + offY, footZ + offZ);
        }

        if (ReferenceEquals(direction, Direction.West))
        {
            return new BoundingBox(
                footX - depth + 1 + offZ, footY + offY, footZ + offX,
                footX + offZ, footY + height - 1 + offY, footZ + width - 1 + offX);
        }

        if (ReferenceEquals(direction, Direction.East))
        {
            return new BoundingBox(
                footX + offZ, footY + offY, footZ + offX,
                footX + depth - 1 + offZ, footY + height - 1 + offY, footZ + width - 1 + offX);
        }

        return new BoundingBox(
            footX + offX, footY + offY, footZ + offZ,
            footX + width - 1 + offX, footY + height - 1 + offY, footZ + depth - 1 + offZ);
    }

    public IEnumerable<ChunkPos> IntersectingChunks()
    {
        int minChunkX = SectionPos.BlockToSectionCoord(MinX);
        int minChunkZ = SectionPos.BlockToSectionCoord(MinZ);
        int maxChunkX = SectionPos.BlockToSectionCoord(MaxX);
        int maxChunkZ = SectionPos.BlockToSectionCoord(MaxZ);
        return ChunkPos.RangeClosed(
            new ChunkPos(minChunkX, minChunkZ),
            new ChunkPos(maxChunkX, maxChunkZ));
    }

    public bool Intersects(BoundingBox other) =>
        Intersects(other.MinX, other.MinY, other.MinZ, other.MaxX, other.MaxY, other.MaxZ);

    public bool Intersects(int minX, int minY, int minZ, int maxX, int maxY, int maxZ) =>
        MaxX >= minX && MinX <= maxX && MaxZ >= minZ && MinZ <= maxZ && MaxY >= minY && MinY <= maxY;

    public bool Intersects(int minX, int minZ, int maxX, int maxZ) =>
        MaxX >= minX && MinX <= maxX && MaxZ >= minZ && MinZ <= maxZ;

    public static BoundingBox? EncapsulatingPositions(IEnumerable<BlockPos> iterable)
    {
        ArgumentNullException.ThrowIfNull(iterable);
        using IEnumerator<BlockPos> iterator = iterable.GetEnumerator();
        if (!iterator.MoveNext())
        {
            return null;
        }

        BoundingBox result = new(iterator.Current);
        while (iterator.MoveNext())
        {
            result = result.Encapsulate(iterator.Current);
        }

        return result;
    }

    public static BoundingBox? EncapsulatingBoxes(IEnumerable<BoundingBox> iterable)
    {
        ArgumentNullException.ThrowIfNull(iterable);
        using IEnumerator<BoundingBox> iterator = iterable.GetEnumerator();
        if (!iterator.MoveNext())
        {
            return null;
        }

        BoundingBox result = iterator.Current;
        while (iterator.MoveNext())
        {
            result = result.Encapsulate(iterator.Current);
        }

        return result;
    }

    public BoundingBox Encapsulate(BoundingBox other) =>
        new(
            Math.Min(MinX, other.MinX),
            Math.Min(MinY, other.MinY),
            Math.Min(MinZ, other.MinZ),
            Math.Max(MaxX, other.MaxX),
            Math.Max(MaxY, other.MaxY),
            Math.Max(MaxZ, other.MaxZ));

    public static BoundingBox Encapsulating(BoundingBox a, BoundingBox b) => a.Encapsulate(b);

    public BoundingBox Encapsulate(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new BoundingBox(
            Math.Min(MinX, pos.X),
            Math.Min(MinY, pos.Y),
            Math.Min(MinZ, pos.Z),
            Math.Max(MaxX, pos.X),
            Math.Max(MaxY, pos.Y),
            Math.Max(MaxZ, pos.Z));
    }

    public BoundingBox Move(int dx, int dy, int dz) =>
        new(MinX + dx, MinY + dy, MinZ + dz, MaxX + dx, MaxY + dy, MaxZ + dz);

    public BoundingBox Move(Vec3i amount)
    {
        ArgumentNullException.ThrowIfNull(amount);
        return Move(amount.X, amount.Y, amount.Z);
    }

    public BoundingBox Moved(int dx, int dy, int dz) => Move(dx, dy, dz);

    public BoundingBox InflatedBy(int amountToAddAllDirections) =>
        InflatedBy(amountToAddAllDirections, amountToAddAllDirections, amountToAddAllDirections);

    public BoundingBox InflatedBy(int inflateX, int inflateY, int inflateZ) =>
        new(MinX - inflateX, MinY - inflateY, MinZ - inflateZ, MaxX + inflateX, MaxY + inflateY, MaxZ + inflateZ);

    public bool IsInside(Vec3i pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return IsInside(pos.X, pos.Y, pos.Z);
    }

    public bool IsInside(int x, int y, int z) =>
        x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ && y >= MinY && y <= MaxY;

    public Vec3i GetLength() => new(MaxX - MinX, MaxY - MinY, MaxZ - MinZ);

    public int GetXSpan() => MaxX - MinX + 1;

    public int GetYSpan() => MaxY - MinY + 1;

    public int GetZSpan() => MaxZ - MinZ + 1;

    public BlockPos GetCenter() =>
        new(
            MinX + (MaxX - MinX + 1) / 2,
            MinY + (MaxY - MinY + 1) / 2,
            MinZ + (MaxZ - MinZ + 1) / 2);

    public void ForAllCorners(Action<BlockPos> consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        BlockPos.MutableBlockPos pos = new();
        consumer(pos.Set(MaxX, MaxY, MaxZ));
        consumer(pos.Set(MinX, MaxY, MaxZ));
        consumer(pos.Set(MaxX, MinY, MaxZ));
        consumer(pos.Set(MinX, MinY, MaxZ));
        consumer(pos.Set(MaxX, MaxY, MinZ));
        consumer(pos.Set(MinX, MaxY, MinZ));
        consumer(pos.Set(MaxX, MinY, MinZ));
        consumer(pos.Set(MinX, MinY, MinZ));
    }

    public bool Equals(BoundingBox other) =>
        MinX == other.MinX && MinY == other.MinY && MinZ == other.MinZ
        && MaxX == other.MaxX && MaxY == other.MaxY && MaxZ == other.MaxZ;

    public override bool Equals(object? obj) => obj is BoundingBox other && Equals(other);

    public override int GetHashCode()
    {
        int result = 1;
        result = unchecked(31 * result + MinX);
        result = unchecked(31 * result + MinY);
        result = unchecked(31 * result + MinZ);
        result = unchecked(31 * result + MaxX);
        result = unchecked(31 * result + MaxY);
        result = unchecked(31 * result + MaxZ);
        return result;
    }

    public override string ToString() =>
        $"BoundingBox{{minX={MinX}, minY={MinY}, minZ={MinZ}, maxX={MaxX}, maxY={MaxY}, maxZ={MaxZ}}}";
}
