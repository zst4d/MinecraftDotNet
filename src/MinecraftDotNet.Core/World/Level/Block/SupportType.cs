using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Phys.Shapes;

namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// How strongly a block face supports another block.
/// Port of the Java 26.3 <c>net.minecraft.world.level.block.SupportType</c>.
/// </summary>
public enum SupportType
{
    Full,
    Center,
    Rigid,
}

/// <summary>
/// Java <c>SupportType.isSupporting</c> behavior.
/// </summary>
public static class SupportTypeExtensions
{
    private static readonly VoxelShape CenterSupportShape = Block.Column(2.0, 0.0, 10.0);
    private static readonly VoxelShape RigidSupportShape =
        Shapes.Join(Shapes.Block(), Block.Column(12.0, 0.0, 16.0), BooleanOp.OnlyFirst);

    public static bool IsSupporting(
        this SupportType supportType,
        BlockState state,
        BlockGetter level,
        BlockPos pos,
        Direction direction)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(pos);
        ArgumentNullException.ThrowIfNull(direction);
        return supportType switch
        {
            SupportType.Full => Block.IsFaceFull(state.GetBlockSupportShape(level, pos), direction),
            SupportType.Center => !Shapes.JoinIsNotEmpty(
                state.GetBlockSupportShape(level, pos).GetFaceShape(direction),
                CenterSupportShape,
                BooleanOp.OnlySecond),
            SupportType.Rigid => !Shapes.JoinIsNotEmpty(
                state.GetBlockSupportShape(level, pos).GetFaceShape(direction),
                RigidSupportShape,
                BooleanOp.OnlySecond),
            _ => throw new ArgumentOutOfRangeException(nameof(supportType), supportType, null),
        };
    }
}
