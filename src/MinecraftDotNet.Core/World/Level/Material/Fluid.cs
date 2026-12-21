using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;

namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// Base type for fluids. Partial port of the Java 26.3
/// <c>net.minecraft.world.level.material.Fluid</c>.
/// </summary>
/// <remarks>
/// Ported: state-definition creation, default state, shape/height/flow/amount
/// and replacement hooks, and the empty AABB helper. Item buckets, legacy block
/// creation, tick delays, level/entity callbacks, registry integration, water
/// and lava remain deferred.
/// </remarks>
public abstract class Fluid
{
    protected readonly StateDefinition<Fluid, FluidState> stateDefinition;
    private FluidState _defaultFluidState = null!;

    protected Fluid()
    {
        var builder = new StateDefinition<Fluid, FluidState>.Builder(this);
        CreateFluidStateDefinition(builder);
        stateDefinition = builder.Create(
            static fluid => fluid.DefaultFluidState(),
            static (owner, propertyKeys, propertyValues) => new FluidState(owner, propertyKeys, propertyValues));
        RegisterDefaultState(stateDefinition.Any());
    }

    protected internal virtual void CreateFluidStateDefinition(
        StateDefinition<Fluid, FluidState>.Builder builder)
    {
    }

    public StateDefinition<Fluid, FluidState> GetStateDefinition() => stateDefinition;

    protected void RegisterDefaultState(FluidState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _defaultFluidState = state;
    }

    public FluidState DefaultFluidState() => _defaultFluidState;

    protected internal abstract bool CanBeReplacedWith(
        FluidState state,
        BlockGetter level,
        BlockPos pos,
        Fluid other,
        Direction direction);

    protected internal abstract Vec3 GetFlow(BlockGetter level, BlockPos pos, FluidState fluidState);

    protected internal virtual bool IsRandomlyTicking() => false;

    protected internal virtual bool IsEmpty() => false;

    protected internal abstract float GetExplosionResistance();

    public abstract float GetHeight(FluidState fluidState, BlockGetter level, BlockPos pos);

    public abstract float GetOwnHeight(FluidState fluidState);

    public abstract bool IsSource(FluidState fluidState);

    public abstract int GetAmount(FluidState fluidState);

    public virtual bool IsSame(Fluid other) => ReferenceEquals(other, this);

    public abstract VoxelShape GetShape(FluidState state, BlockGetter level, BlockPos pos);

    public virtual AABB? GetAABB(FluidState state, BlockGetter level, BlockPos pos)
    {
        if (IsEmpty())
        {
            return null;
        }

        float height = state.GetHeight(level, pos);
        return new AABB(pos.X, pos.Y, pos.Z, pos.X + 1.0, pos.Y + height, pos.Z + 1.0);
    }
}
