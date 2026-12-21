using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;

namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// The empty fluid. Port of the Java 26.3
/// <c>net.minecraft.world.level.material.EmptyFluid</c>.
/// </summary>
public class EmptyFluid : Fluid
{
    protected internal override bool CanBeReplacedWith(
        FluidState state,
        BlockGetter level,
        BlockPos pos,
        Fluid other,
        Direction direction) => true;

    protected internal override Vec3 GetFlow(BlockGetter level, BlockPos pos, FluidState fluidState) => Vec3.Zero;

    protected internal override bool IsEmpty() => true;

    protected internal override float GetExplosionResistance() => 0.0f;

    public override float GetHeight(FluidState fluidState, BlockGetter level, BlockPos pos) => 0.0f;

    public override float GetOwnHeight(FluidState fluidState) => 0.0f;

    public override bool IsSource(FluidState fluidState) => false;

    public override int GetAmount(FluidState fluidState) => 0;

    public override VoxelShape GetShape(FluidState state, BlockGetter level, BlockPos pos) => Shapes.Empty();
}
