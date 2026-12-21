using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys;

/// <summary>
/// A block ray-trace hit. Partial port of the Java 26.3
/// <c>net.minecraft.world.phys.BlockHitResult</c>.
/// </summary>
/// <remarks>
/// Not yet ported: <c>STREAM_CODEC</c>, which needs the network layer
/// (<c>StreamCodec</c> and Netty buffers).
/// </remarks>
public sealed class BlockHitResult : HitResult
{
    private readonly Direction _direction;
    private readonly BlockPos _blockPos;
    private readonly bool _miss;
    private readonly bool _inside;
    private readonly bool _worldBorderHit;

    private BlockHitResult(
        bool miss,
        Vec3 location,
        Direction direction,
        BlockPos blockPos,
        bool inside,
        bool worldBorderHit)
        : base(location)
    {
        _miss = miss;
        _direction = direction;
        _blockPos = blockPos;
        _inside = inside;
        _worldBorderHit = worldBorderHit;
    }

    public static BlockHitResult Miss(Vec3 location, Direction direction, BlockPos pos) =>
        new(true, location, direction, pos, false, false);

    public BlockHitResult(Vec3 location, Direction direction, BlockPos pos, bool inside)
        : this(false, location, direction, pos, inside, false)
    {
    }

    public BlockHitResult(Vec3 location, Direction direction, BlockPos pos, bool inside, bool worldBorderHit)
        : this(false, location, direction, pos, inside, worldBorderHit)
    {
    }

    public BlockHitResult WithDirection(Direction direction) =>
        new(_miss, Location, direction, _blockPos, _inside, _worldBorderHit);

    public BlockHitResult WithPosition(BlockPos blockPos) =>
        new(_miss, Location, _direction, blockPos, _inside, _worldBorderHit);

    public BlockHitResult HitBorder() =>
        new(_miss, Location, _direction, _blockPos, _inside, true);

    public BlockPos GetBlockPos() => _blockPos;

    public Direction GetDirection() => _direction;

    /// <summary>Java <c>getType()</c>.</summary>
    public override Type GetType() => _miss ? Type.Miss : Type.Block;

    public bool IsInside() => _inside;

    public bool IsWorldBorderHit() => _worldBorderHit;
}
