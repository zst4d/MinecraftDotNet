using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.World.Level.Block.State;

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

    public Holder<Block>.Reference BuiltInRegistryHolder() => _builtInRegistryHolder;

    void IRegistryHolderAware<Block>.BindRegistryHolder(Holder<Block>.Reference holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        _builtInRegistryHolder = holder;
    }

    public override string ToString() => "Block{" + _id.Identifier + "}";
}
