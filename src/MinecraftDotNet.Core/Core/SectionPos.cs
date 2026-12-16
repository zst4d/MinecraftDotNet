using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level;

namespace MinecraftDotNet.Core;

/// <summary>
/// Coordinates of a 16×16×16 chunk section.
/// Partial port of the Java 26.3 <c>net.minecraft.core.SectionPos</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: constants, factories for integer coordinates, <see cref="BlockPos"/>,
/// <see cref="Position"/> and packed long nodes; block/section conversions;
/// section-relative packing; 22/20/22-bit long packing and unpacking; section offsets;
/// origin and center; stream helpers (<see cref="BlocksInside"/>, <see cref="Cube"/>,
/// <see cref="BetweenClosedStream"/>) using <see cref="IEnumerable{T}"/> in place of
/// Java <c>Stream</c>; and <see cref="AroundAndAtBlockPos(int, int, int, Action{long})"/>
/// using <see cref="Action{T}"/> in place of fastutil <c>LongConsumer</c>.
/// </para>
/// <para>
/// Java instance accessors <c>x()</c>, <c>y()</c>, <c>z()</c> are the inherited
/// <see cref="Vec3i.X"/>, <see cref="Vec3i.Y"/>, <see cref="Vec3i.Z"/> properties.
/// Java static <c>x(long)</c>, <c>y(long)</c>, <c>z(long)</c> are
/// <see cref="GetX(long)"/>, <see cref="GetY(long)"/>, <see cref="GetZ(long)"/>,
/// matching <see cref="BlockPos"/>. Null arguments throw
/// <see cref="ArgumentNullException"/> where Java throws
/// <see cref="NullReferenceException"/>.
/// </para>
/// <para>
/// Ported additionally: <see cref="Of(ChunkPos, int)"/>, <see cref="Chunk()"/>,
/// <see cref="SectionToChunk(long)"/> and <see cref="AroundChunk(ChunkPos, int, int, int)"/>.
/// Not ported: <c>STREAM_CODEC</c> and its Netty/ByteBuf codec; chunk-access and
/// entity overloads (<c>BottomOf(ChunkAccess)</c>, <c>Of(EntityAccess)</c>).
/// See <c>docs/COMPATIBILITY.md</c>.
/// </para>
/// </remarks>
public class SectionPos : Vec3i
{
    public const int SectionBits = 4;
    public const int SectionSize = 16;
    public const int SectionBlockCount = 4096;
    public const int SectionMask = 15;
    public const int SectionHalfSize = 8;
    public const int SectionMaxIndex = 15;

    private const int PackedXLength = 22;
    private const int PackedYLength = 20;
    private const int PackedZLength = 22;
    private const long PackedXMask = (1L << PackedXLength) - 1L;
    private const long PackedYMask = (1L << PackedYLength) - 1L;
    private const long PackedZMask = (1L << PackedZLength) - 1L;
    private const int YOffset = 0;
    private const int ZOffset = PackedYLength;
    private const int XOffset = PackedYLength + PackedZLength;
    private const int RelativeXShift = 8;
    private const int RelativeYShift = 0;
    private const int RelativeZShift = 4;

    private SectionPos(int x, int y, int z)
        : base(x, y, z)
    {
    }

    public static SectionPos Of(int x, int y, int z) => new(x, y, z);

    public static SectionPos Of(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new SectionPos(
            BlockToSectionCoord(pos.X),
            BlockToSectionCoord(pos.Y),
            BlockToSectionCoord(pos.Z));
    }

    public static SectionPos Of(Position pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return new SectionPos(
            BlockToSectionCoord(pos.X),
            BlockToSectionCoord(pos.Y),
            BlockToSectionCoord(pos.Z));
    }

    public static SectionPos Of(long sectionNode) =>
        new(GetX(sectionNode), GetY(sectionNode), GetZ(sectionNode));

    public static SectionPos Of(ChunkPos pos, int sectionY) => new(pos.X, sectionY, pos.Z);

    public ChunkPos Chunk() => new(X, Z);

    public static long SectionToChunk(long sectionNode) =>
        ChunkPos.Pack(GetX(sectionNode), GetZ(sectionNode));

    public static IEnumerable<SectionPos> AroundChunk(ChunkPos center, int radius, int minSection, int maxSection) =>
        BetweenClosedStream(
            unchecked(center.X - radius), minSection, unchecked(center.Z - radius),
            unchecked(center.X + radius), maxSection, unchecked(center.Z + radius));

    public static long Offset(long sectionNode, Direction offset)
    {
        ArgumentNullException.ThrowIfNull(offset);
        return Offset(sectionNode, offset.GetStepX(), offset.GetStepY(), offset.GetStepZ());
    }

    public static long Offset(long sectionNode, int stepX, int stepY, int stepZ) =>
        AsLong(
            unchecked(GetX(sectionNode) + stepX),
            unchecked(GetY(sectionNode) + stepY),
            unchecked(GetZ(sectionNode) + stepZ));

    public static int PosToSectionCoord(double pos) => BlockToSectionCoord(Mth.Floor(pos));

    public static int BlockToSectionCoord(int blockCoord) => blockCoord >> SectionBits;

    public static int BlockToSectionCoord(double coord) => Mth.Floor(coord) >> SectionBits;

    public static int SectionRelative(int blockCoord) => blockCoord & SectionMask;

    public static short SectionRelativePos(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        int x = SectionRelative(pos.X);
        int y = SectionRelative(pos.Y);
        int z = SectionRelative(pos.Z);
        return (short)((x << RelativeXShift) | (z << RelativeZShift) | (y << RelativeYShift));
    }

    public static int SectionRelativeX(short relative) =>
        ((int)relative >>> RelativeXShift) & SectionMask;

    public static int SectionRelativeY(short relative) =>
        ((int)relative >>> RelativeYShift) & SectionMask;

    public static int SectionRelativeZ(short relative) =>
        ((int)relative >>> RelativeZShift) & SectionMask;

    public int RelativeToBlockX(short relative) => MinBlockX() + SectionRelativeX(relative);

    public int RelativeToBlockY(short relative) => MinBlockY() + SectionRelativeY(relative);

    public int RelativeToBlockZ(short relative) => MinBlockZ() + SectionRelativeZ(relative);

    public BlockPos RelativeToBlockPos(short relative) =>
        new(RelativeToBlockX(relative), RelativeToBlockY(relative), RelativeToBlockZ(relative));

    public static int SectionToBlockCoord(int sectionCoord) =>
        unchecked(sectionCoord << SectionBits);

    public static int SectionToBlockCoord(int sectionCoord, int offset) =>
        unchecked(SectionToBlockCoord(sectionCoord) + offset);

    public static int GetX(long sectionNode) =>
        unchecked((int)(sectionNode << (64 - XOffset - PackedXLength) >> (64 - PackedXLength)));

    public static int GetY(long sectionNode) =>
        unchecked((int)(sectionNode << (64 - PackedYLength) >> (64 - PackedYLength)));

    public static int GetZ(long sectionNode) =>
        unchecked((int)(sectionNode << (64 - ZOffset - PackedZLength) >> (64 - PackedZLength)));

    public int MinBlockX() => SectionToBlockCoord(X);

    public int MinBlockY() => SectionToBlockCoord(Y);

    public int MinBlockZ() => SectionToBlockCoord(Z);

    public int MaxBlockX() => SectionToBlockCoord(X, SectionMask);

    public int MaxBlockY() => SectionToBlockCoord(Y, SectionMask);

    public int MaxBlockZ() => SectionToBlockCoord(Z, SectionMask);

    public static long BlockToSection(long blockNode) =>
        AsLong(
            BlockToSectionCoord(BlockPos.GetX(blockNode)),
            BlockToSectionCoord(BlockPos.GetY(blockNode)),
            BlockToSectionCoord(BlockPos.GetZ(blockNode)));

    public static long GetZeroNode(int x, int z) => GetZeroNode(AsLong(x, 0, z));

    // Clears the 20 Y bits, keeping the X and Z section coordinates.
    public static long GetZeroNode(long sectionNode) => sectionNode & -1048576L;

    public BlockPos Origin() =>
        new(SectionToBlockCoord(X), SectionToBlockCoord(Y), SectionToBlockCoord(Z));

    public BlockPos Center() => Origin().Offset(SectionHalfSize, SectionHalfSize, SectionHalfSize);

    public static long AsLong(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return AsLong(BlockToSectionCoord(pos.X), BlockToSectionCoord(pos.Y), BlockToSectionCoord(pos.Z));
    }

    public static long AsLong(int x, int y, int z)
    {
        long node = 0L;
        node |= ((long)x & PackedXMask) << XOffset;
        node |= ((long)y & PackedYMask) << YOffset;
        return node | (((long)z & PackedZMask) << ZOffset);
    }

    public long AsLong() => AsLong(X, Y, Z);

    public override SectionPos Offset(int x, int y, int z) =>
        x == 0 && y == 0 && z == 0
            ? this
            : new SectionPos(unchecked(X + x), unchecked(Y + y), unchecked(Z + z));

    public IEnumerable<BlockPos> BlocksInside() =>
        BlockPos.BetweenClosedStream(
            MinBlockX(),
            MinBlockY(),
            MinBlockZ(),
            MaxBlockX(),
            MaxBlockY(),
            MaxBlockZ());

    public static IEnumerable<SectionPos> Cube(SectionPos center, int radius)
    {
        ArgumentNullException.ThrowIfNull(center);
        int x = center.X;
        int y = center.Y;
        int z = center.Z;
        return BetweenClosedStream(
            unchecked(x - radius),
            unchecked(y - radius),
            unchecked(z - radius),
            unchecked(x + radius),
            unchecked(y + radius),
            unchecked(z + radius));
    }

    public static IEnumerable<SectionPos> BetweenClosedStream(
        int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
    {
        return IterateBetweenClosed(minX, minY, minZ, maxX, maxY, maxZ);

        static IEnumerable<SectionPos> IterateBetweenClosed(
            int minX, int minY, int minZ, int maxX, int maxY, int maxZ)
        {
            var cursor = new Cursor3D(minX, minY, minZ, maxX, maxY, maxZ);
            while (cursor.Advance())
            {
                yield return new SectionPos(cursor.NextX(), cursor.NextY(), cursor.NextZ());
            }
        }
    }

    public static void AroundAndAtBlockPos(BlockPos blockPos, Action<long> sectionConsumer)
    {
        ArgumentNullException.ThrowIfNull(blockPos);
        ArgumentNullException.ThrowIfNull(sectionConsumer);
        AroundAndAtBlockPos(blockPos.X, blockPos.Y, blockPos.Z, sectionConsumer);
    }

    public static void AroundAndAtBlockPos(long blockPos, Action<long> sectionConsumer)
    {
        ArgumentNullException.ThrowIfNull(sectionConsumer);
        AroundAndAtBlockPos(
            BlockPos.GetX(blockPos),
            BlockPos.GetY(blockPos),
            BlockPos.GetZ(blockPos),
            sectionConsumer);
    }

    public static void AroundAndAtBlockPos(int blockX, int blockY, int blockZ, Action<long> sectionConsumer)
    {
        ArgumentNullException.ThrowIfNull(sectionConsumer);
        int minSectionX = BlockToSectionCoord(unchecked(blockX - 1));
        int maxSectionX = BlockToSectionCoord(unchecked(blockX + 1));
        int minSectionY = BlockToSectionCoord(unchecked(blockY - 1));
        int maxSectionY = BlockToSectionCoord(unchecked(blockY + 1));
        int minSectionZ = BlockToSectionCoord(unchecked(blockZ - 1));
        int maxSectionZ = BlockToSectionCoord(unchecked(blockZ + 1));
        if (minSectionX == maxSectionX && minSectionY == maxSectionY && minSectionZ == maxSectionZ)
        {
            sectionConsumer(AsLong(minSectionX, minSectionY, minSectionZ));
        }
        else
        {
            for (int sectionX = minSectionX; sectionX <= maxSectionX; sectionX++)
            {
                for (int sectionY = minSectionY; sectionY <= maxSectionY; sectionY++)
                {
                    for (int sectionZ = minSectionZ; sectionZ <= maxSectionZ; sectionZ++)
                    {
                        sectionConsumer(AsLong(sectionX, sectionY, sectionZ));
                    }
                }
            }
        }
    }
}
