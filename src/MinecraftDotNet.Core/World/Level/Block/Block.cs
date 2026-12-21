using System.Runtime.CompilerServices;
using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Phys.Shapes;

namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// Base type for blocks. Partial port of the Java 26.3
/// <c>net.minecraft.world.level.block.Block</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: state definition creation through
/// <see cref="CreateBlockStateDefinition"/>, the default state
/// (<see cref="DefaultBlockState"/> and <see cref="RegisterDefaultState"/>),
/// <see cref="GetStateDefinition"/>, <see cref="WithPropertiesOf"/>,
/// <see cref="HasDynamicShape"/>, the minimal <see cref="BlockBehaviour.Properties"/>
/// state-cache and tuning subset through <see cref="BlockBehaviour"/> with the
/// pure tuning getters (<see cref="GetExplosionResistance"/>,
/// <see cref="GetBounceRestitution"/>, <see cref="GetFallDistanceReduction"/>,
/// <see cref="GetFriction"/>, <see cref="GetSpeedFactor"/>,
/// <see cref="GetJumpFactor"/>), <see cref="BuiltInRegistryHolder"/> and
/// <see cref="ToString"/>.
/// </para>
/// <para>
/// This slice does not port block behavior. The constructor takes the block's
/// resource key (with an optional minimal <see cref="BlockBehaviour.Properties"/>)
/// instead of only Java's properties argument, and <see cref="ToString"/> formats
/// that key because the built-in block registry lookup used by Java is not
/// available yet. The constructor creates a key-based stand-in holder; registering
/// the block in a registry replaces it with that registry's holder. Intrusive
/// holder creation in <c>BuiltInRegistries.Block</c> is deferred until block
/// bootstrap is ported.
/// </para>
/// </remarks>
public class Block : BlockBehaviour, IRegistryHolderAware<Block>
{
    private static readonly ConditionalWeakTable<VoxelShape, StrongBox<bool>> ShapeFullBlockCache = new();

    protected readonly StateDefinition<Block, BlockState> stateDefinition;
    private readonly ResourceKey<Block> _id;
    private Holder<Block>.Reference _builtInRegistryHolder;
    private BlockState _defaultBlockState = null!;

    public Block(ResourceKey<Block> id)
        : this(id, BlockBehaviour.Properties.Of())
    {
    }

    public Block(ResourceKey<Block> id, BlockBehaviour.Properties properties)
        : base(properties)
    {
        ArgumentNullException.ThrowIfNull(id);
        _id = id;
        _builtInRegistryHolder = Holder<Block>.Reference.CreateStandAlone(BuiltInRegistries.Block, id);
        _builtInRegistryHolder.BindValue(this);
        var builder = new StateDefinition<Block, BlockState>.Builder(this);
        CreateBlockStateDefinition(builder);
        stateDefinition = builder.Create(
            static block => block.DefaultBlockState(),
            static (owner, propertyKeys, propertyValues) => new BlockState(owner, propertyKeys, propertyValues));
        RegisterDefaultState(stateDefinition.Any());
    }

    protected virtual void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder)
    {
    }

    public StateDefinition<Block, BlockState> GetStateDefinition() => stateDefinition;

    protected void RegisterDefaultState(BlockState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _defaultBlockState = state;
    }

    public BlockState DefaultBlockState() => _defaultBlockState;

    public BlockState WithPropertiesOf(BlockState source) =>
        DefaultBlockState().WithPropertiesOf(source);

    public bool HasDynamicShape() => dynamicShape;

    public float GetExplosionResistance() => explosionResistance;

    public float GetBounceRestitution() => bounceRestitution;

    public float GetFallDistanceReduction() => fallDistanceReduction;

    public float GetFriction() => friction;

    public float GetSpeedFactor() => speedFactor;

    public float GetJumpFactor() => jumpFactor;

    public static VoxelShape Box(
        double minX,
        double minY,
        double minZ,
        double maxX,
        double maxY,
        double maxZ) =>
        Shapes.Box(
            minX / 16.0,
            minY / 16.0,
            minZ / 16.0,
            maxX / 16.0,
            maxY / 16.0,
            maxZ / 16.0);

    public static VoxelShape[] Boxes(int endInclusive, Func<int, VoxelShape> voxelShapeFactory)
    {
        ArgumentNullException.ThrowIfNull(voxelShapeFactory);
        if (endInclusive < 0)
        {
            return [];
        }

        var shapes = new VoxelShape[endInclusive + 1];
        for (int i = 0; i <= endInclusive; i++)
        {
            shapes[i] = voxelShapeFactory(i);
        }

        return shapes;
    }

    public static VoxelShape Cube(double size) => Cube(size, size, size);

    public static VoxelShape Cube(double sizeX, double sizeY, double sizeZ)
    {
        double halfY = sizeY / 2.0;
        return Column(sizeX, sizeZ, 8.0 - halfY, 8.0 + halfY);
    }

    public static VoxelShape Column(double sizeXZ, double minY, double maxY) =>
        Column(sizeXZ, sizeXZ, minY, maxY);

    public static VoxelShape Column(double sizeX, double sizeZ, double minY, double maxY)
    {
        double halfX = sizeX / 2.0;
        double halfZ = sizeZ / 2.0;
        return Box(8.0 - halfX, minY, 8.0 - halfZ, 8.0 + halfX, maxY, 8.0 + halfZ);
    }

    public static VoxelShape BoxZ(double sizeXY, double minZ, double maxZ) =>
        BoxZ(sizeXY, sizeXY, minZ, maxZ);

    public static VoxelShape BoxZ(double sizeX, double sizeY, double minZ, double maxZ)
    {
        double halfY = sizeY / 2.0;
        return BoxZ(sizeX, 8.0 - halfY, 8.0 + halfY, minZ, maxZ);
    }

    public static VoxelShape BoxZ(
        double sizeX,
        double minY,
        double maxY,
        double minZ,
        double maxZ)
    {
        double halfX = sizeX / 2.0;
        return Box(8.0 - halfX, minY, minZ, 8.0 + halfX, maxY, maxZ);
    }

    public static bool IsFaceFull(VoxelShape shape, Direction direction)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(direction);
        VoxelShape faceShape = shape.GetFaceShape(direction);
        return IsShapeFullBlock(faceShape);
    }

    public static bool IsShapeFullBlock(VoxelShape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        return ShapeFullBlockCache.GetValue(
            shape,
            static candidate => new StrongBox<bool>(
                !Shapes.JoinIsNotEmpty(Shapes.Block(), candidate, BooleanOp.NotSame))).Value;
    }

    public Holder<Block>.Reference BuiltInRegistryHolder() => _builtInRegistryHolder;

    void IRegistryHolderAware<Block>.BindRegistryHolder(Holder<Block>.Reference holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        _builtInRegistryHolder = holder;
    }

    public override string ToString() => "Block{" + _id.Identifier + "}";
}
