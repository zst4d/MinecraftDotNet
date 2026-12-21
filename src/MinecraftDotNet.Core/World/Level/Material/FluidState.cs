using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;

namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// A fluid state holding its fluid and property values. Partial port of the
/// Java 26.3 <c>net.minecraft.world.level.material.FluidState</c>.
/// </summary>
/// <remarks>
/// Ported: type/source/sorcery checks, height, amount, full/source flags, flow,
/// shape, AABB, explosion resistance and replacement delegation. Codecs, level
/// ticking/rendering, entities and legacy block creation remain deferred.
/// </remarks>
public sealed class FluidState : StateHolder<Fluid, FluidState>
{
    public const int AMOUNT_MAX = 9;
    public const int AMOUNT_FULL = 8;

    public FluidState(Fluid owner, Property[] propertyKeys, object[] propertyValues)
        : base(owner, propertyKeys, propertyValues)
    {
    }

    public new Fluid GetType() => Owner;

    public bool IsSource() => GetType().IsSource(this);

    public bool IsSourceOfType(Fluid fluidType) =>
        ReferenceEquals(Owner, fluidType) && Owner.IsSource(this);

    public bool IsEmpty() => GetType().IsEmpty();

    public float GetHeight(BlockGetter level, BlockPos pos) => GetType().GetHeight(this, level, pos);

    public float GetOwnHeight() => GetType().GetOwnHeight(this);

    public bool IsFull() => GetAmount() == 8;

    public int GetAmount() => GetType().GetAmount(this);

    public bool IsRandomlyTicking() => GetType().IsRandomlyTicking();

    public Vec3 GetFlow(BlockGetter level, BlockPos pos) => GetType().GetFlow(level, pos, this);

    public float GetExplosionResistance() => GetType().GetExplosionResistance();

    public bool CanBeReplacedWith(
        BlockGetter level,
        BlockPos pos,
        Fluid other,
        Direction direction) =>
        GetType().CanBeReplacedWith(this, level, pos, other, direction);

    public VoxelShape GetShape(BlockGetter level, BlockPos pos) => GetType().GetShape(this, level, pos);

    public AABB? GetAABB(BlockGetter level, BlockPos pos) => GetType().GetAABB(this, level, pos);
}
