using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level;

/// <summary>
/// An immutable chunk column coordinate.
/// Port of the Java 26.3 <c>net.minecraft.world.level.ChunkPos</c>.
/// </summary>
public readonly struct ChunkPos : IEquatable<ChunkPos>
{
    public static readonly long InvalidChunkPos = Pack(1875066, 1875066);
    public static readonly ChunkPos Zero = new(0, 0);

    public const int RegionSize = 32;
    public const int RegionMaxIndex = 31;

    // Java: SectionPos.blockToSectionCoord(BlockPos.MAX_HORIZONTAL_COORDINATE) - 90,
    // with 90 = (32 + 12 accumulated status dependencies + 1) * 2.
    public const int MaxChunkCoordinateValue = 1048485;

    private const long CoordMask = 4294967295L;
    private const int RegionMask = 31;
    private const int HashA = 1664525;
    private const int HashC = 1013904223;
    private const int HashZXor = -559038737;

    public ChunkPos(int x, int z)
    {
        X = x;
        Z = z;
    }

    public int X { get; }

    public int Z { get; }

    public static ChunkPos Containing(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new ChunkPos(
            SectionPos.BlockToSectionCoord(pos.X),
            SectionPos.BlockToSectionCoord(pos.Z));
    }

    public static ChunkPos Unpack(long key) => new((int)key, (int)(key >> 32));

    public static ChunkPos MinFromRegion(int regionX, int regionZ) =>
        new(regionX << 5, regionZ << 5);

    public static ChunkPos MaxFromRegion(int regionX, int regionZ) =>
        new((regionX << 5) + 31, (regionZ << 5) + 31);

    public bool IsValid() => IsValid(X, Z);

    public static bool IsValid(int x, int z) => Mth.AbsMax(x, z) <= MaxChunkCoordinateValue;

    public long Pack() => Pack(X, Z);

    public static long Pack(int x, int z) =>
        (x & CoordMask) | ((z & CoordMask) << 32);

    public static long FromSectionNode(long sectionNode) =>
        Pack(SectionPos.GetX(sectionNode), SectionPos.GetZ(sectionNode));

    public static long Pack(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return Pack(
            SectionPos.BlockToSectionCoord(pos.X),
            SectionPos.BlockToSectionCoord(pos.Z));
    }

    public static int GetX(long pos) => (int)(pos & CoordMask);

    public static int GetZ(long pos) => (int)((pos >>> 32) & CoordMask);

    public static int Hash(int x, int z)
    {
        int xTransform = unchecked(HashA * x + HashC);
        int zTransform = unchecked(HashA * (z ^ HashZXor) + HashC);
        return xTransform ^ zTransform;
    }

    public int GetMiddleBlockX() => GetBlockX(8);

    public int GetMiddleBlockZ() => GetBlockZ(8);

    public int GetMinBlockX() => SectionPos.SectionToBlockCoord(X);

    public int GetMinBlockZ() => SectionPos.SectionToBlockCoord(Z);

    public int GetMaxBlockX() => GetBlockX(15);

    public int GetMaxBlockZ() => GetBlockZ(15);

    public int GetRegionX() => X >> 5;

    public int GetRegionZ() => Z >> 5;

    public static int GetRegionX(long pos) => GetX(pos) >> 5;

    public static int GetRegionZ(long pos) => GetZ(pos) >> 5;

    public int GetRegionLocalX() => X & RegionMask;

    public int GetRegionLocalZ() => Z & RegionMask;

    public BlockPos GetBlockAt(int x, int y, int z) => new(GetBlockX(x), y, GetBlockZ(z));

    public int GetBlockX(int offset) => SectionPos.SectionToBlockCoord(X, offset);

    public int GetBlockZ(int offset) => SectionPos.SectionToBlockCoord(Z, offset);

    public BlockPos GetMiddleBlockPosition(int y) => new(GetMiddleBlockX(), y, GetMiddleBlockZ());

    public bool Contains(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return pos.X >= GetMinBlockX() && pos.Z >= GetMinBlockZ()
            && pos.X <= GetMaxBlockX() && pos.Z <= GetMaxBlockZ();
    }

    public BlockPos GetWorldPosition() => new(GetMinBlockX(), 0, GetMinBlockZ());

    public int GetChessboardDistance(ChunkPos pos) => GetChessboardDistance(pos.X, pos.Z);

    public int GetChessboardDistance(int x, int z) => Mth.ChessboardDistance(x, z, X, Z);

    public int DistanceSquared(ChunkPos pos) => DistanceSquared(pos.X, pos.Z);

    public int DistanceSquared(long pos) => DistanceSquared(GetX(pos), GetZ(pos));

    private int DistanceSquared(int x, int z)
    {
        int deltaX = x - X;
        int deltaZ = z - Z;
        return unchecked(deltaX * deltaX + deltaZ * deltaZ);
    }

    public static IEnumerable<ChunkPos> RangeClosed(ChunkPos center, int radius) =>
        RangeClosed(new ChunkPos(center.X - radius, center.Z - radius), new ChunkPos(center.X + radius, center.Z + radius));

    public static IEnumerable<ChunkPos> RangeClosed(ChunkPos from, ChunkPos to)
    {
        int xDiff = from.X < to.X ? 1 : -1;
        int zDiff = from.Z < to.Z ? 1 : -1;
        ChunkPos current = from;
        while (true)
        {
            yield return current;
            if (current.X == to.X)
            {
                if (current.Z == to.Z)
                {
                    yield break;
                }

                current = new ChunkPos(from.X, unchecked(current.Z + zDiff));
            }
            else
            {
                current = new ChunkPos(unchecked(current.X + xDiff), current.Z);
            }
        }
    }

    public bool Equals(ChunkPos other) => X == other.X && Z == other.Z;

    public override bool Equals(object? obj) => obj is ChunkPos other && Equals(other);

    public override int GetHashCode() => Hash(X, Z);

    public override string ToString() => $"[{X}, {Z}]";
}
