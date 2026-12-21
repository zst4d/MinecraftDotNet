using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Tags;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Flag;
using MinecraftDotNet.World.Item;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Level.Material;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;
using MapColorType = MinecraftDotNet.World.Level.Material.MapColor;
using PushReactionType = MinecraftDotNet.World.Level.Material.PushReaction;

namespace MinecraftDotNet.World.Level.Block.State;

/// <summary>
/// Base behavior for blocks. Partial port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.BlockBehaviour</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: the pure state-caching parts of
/// <see cref="BlockStateBase"/> (including collision/occlusion/solid/light
/// caches), the minimal <see cref="Properties"/> subset that supplies their
/// cached values, the pure tuning fields copied from properties (collision
/// flag, explosion resistance, friction, speed/jump factors, bounce
/// restitution, fall-distance reduction and forced solidity), the shape, fluid
/// and light hooks, feature-flag requirements (<see cref="FeatureElement"/>),
/// the default rotate/mirror hooks, and the default destroy time and offset
/// helpers.
/// </para>
/// <para>
/// This slice does not port block behavior, world-dependent collision/redstone
/// predicates, note block instrument, lighting-engine consumers, or behavior
/// dispatch. <see cref="BlockStateBase.InitCache"/> must still be called
/// explicitly until the <c>Blocks</c> bootstrap ports that lifecycle.
/// </para>
/// </remarks>
public abstract class BlockBehaviour : FeatureElement
{
    protected internal readonly Properties properties;
    protected readonly bool hasCollision;
    protected readonly float explosionResistance;
    protected readonly bool isRandomlyTicking;
    protected readonly float friction;
    protected readonly float speedFactor;
    protected readonly float jumpFactor;
    protected readonly float bounceRestitution;
    protected readonly float fallDistanceReduction;
    protected readonly bool dynamicShape;
    protected readonly FeatureFlagSet requiredFeatures;

    protected BlockBehaviour(Properties properties)
    {
        ArgumentNullException.ThrowIfNull(properties);
        this.properties = properties;
        hasCollision = properties.hasCollision;
        explosionResistance = properties.explosionResistance;
        isRandomlyTicking = properties.isRandomlyTicking;
        friction = properties.friction;
        speedFactor = properties.speedFactor;
        jumpFactor = properties.jumpFactor;
        bounceRestitution = properties.bounceRestitution;
        fallDistanceReduction = properties.fallDistanceReduction;
        dynamicShape = properties.dynamicShape;
        requiredFeatures = properties.requiredFeatures;
    }

    /// <summary>
    /// The block's properties. C# name for Java <c>properties()</c>, because a
    /// method cannot share the name of the nested <see cref="Properties"/>
    /// type.
    /// </summary>
    public Properties GetProperties() => properties;

    public float DefaultDestroyTime() => properties.destroyTime;

    public FeatureFlagSet RequiredFeatures() => requiredFeatures;

    protected internal virtual bool UseShapeForLightOcclusion(BlockState state) => false;

    protected internal virtual FluidState GetFluidState(BlockState state) => Fluids.EMPTY.DefaultFluidState();

    protected internal virtual bool IsRandomlyTicking(BlockState state) => isRandomlyTicking;

    protected internal virtual VoxelShape GetOcclusionShape(BlockState state) =>
        state.GetShape(EmptyBlockGetter.Instance, BlockPos.ZERO);

    protected internal virtual VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos) =>
        GetCollisionShape(state, level, pos, CollisionContext.Empty());

    protected internal virtual VoxelShape GetInteractionShape(BlockState state, BlockGetter level, BlockPos pos) =>
        Shapes.Empty();

    protected internal virtual int GetLightDampening(BlockState state)
    {
        if (state.IsSolidRender())
        {
            return 15;
        }

        return state.PropagatesSkylightDown() ? 0 : 1;
    }

    protected internal virtual float GetShadeBrightness(BlockState state, BlockGetter level, BlockPos pos) =>
        state.IsCollisionShapeFullBlock(level, pos) ? 0.2f : 1.0f;

    protected internal virtual VoxelShape GetShape(
        BlockState state,
        BlockGetter level,
        BlockPos pos,
        CollisionContext context) => Shapes.Block();

    protected internal virtual VoxelShape GetCollisionShape(
        BlockState state,
        BlockGetter level,
        BlockPos pos,
        CollisionContext context) => hasCollision ? state.GetShape(level, pos) : Shapes.Empty();

    protected internal virtual bool IsCollisionShapeFullBlock(BlockState state, BlockGetter level, BlockPos pos) =>
        Block.IsShapeFullBlock(state.GetCollisionShape(level, pos));

    protected internal virtual VoxelShape GetVisualShape(
        BlockState state,
        BlockGetter level,
        BlockPos pos,
        CollisionContext context) => GetCollisionShape(state, level, pos, context);

    protected internal virtual bool PropagatesSkylightDown(BlockState state) =>
        !Block.IsShapeFullBlock(state.GetShape(EmptyBlockGetter.Instance, BlockPos.ZERO))
        && state.GetFluidState().IsEmpty();

    protected internal virtual float GetMaxHorizontalOffset() => 0.25f;

    protected internal virtual float GetMaxVerticalOffset() => 0.2f;

    protected internal virtual BlockState Rotate(BlockState state, Rotation rotation) => state;

    protected internal virtual BlockState Mirror(BlockState state, Mirror mirror) => state;

    protected internal virtual bool IsSignalSource(BlockState state) => false;

    protected internal virtual bool HasAnalogOutputSignal(BlockState state) => false;

    protected internal virtual RenderShape GetRenderShape(BlockState state) => RenderShape.Model;

    /// <summary>Java <c>BlockBehaviour.OffsetFunction</c>.</summary>
    public delegate Vec3 OffsetFunction(BlockState state, BlockPos pos);

    /// <summary>Java <c>BlockBehaviour.OffsetType</c>.</summary>
    public enum OffsetType
    {
        None,
        Xz,
        Xyz,
    }

    /// <summary>
    /// Partial port of Java <c>BlockBehaviour.Properties</c>. Holds the pure
    /// state fields cached by <see cref="BlockStateBase"/> plus the pure
    /// tuning fields copied to <see cref="BlockBehaviour"/> (collision flag,
    /// explosion resistance, friction, speed/jump factors, bounce restitution
    /// and fall-distance reduction).
    /// </summary>
    public class Properties
    {
        internal Func<BlockState, int> lightEmission = static state => 0;
        internal bool hasCollision = true;
        internal float explosionResistance;
        internal float destroyTime;
        internal float friction = 0.6f;
        internal float speedFactor = 1.0f;
        internal float jumpFactor = 1.0f;
        internal float bounceRestitution;
        internal float fallDistanceReduction;
        internal bool requiresCorrectToolForDrops;
        internal bool isRandomlyTicking;
        internal bool canOcclude = true;
        internal bool isAir;
        internal bool ignitedByLava;
        internal bool liquid;
        internal bool forceSolidOff;
        internal bool forceSolidOn;
        internal bool spawnTerrainParticles = true;
        internal bool replaceable;
        internal Func<BlockState, bool> emissiveRendering = static state => false;
        internal PushReactionType pushReaction = PushReactionType.PushPull;
        internal Func<BlockState, MapColorType> mapColor = static state => MapColorType.None;
        internal bool dynamicShape;
        internal FeatureFlagSet requiredFeatures = FeatureFlags.VANILLA_SET;
        internal OffsetFunction? offsetFunction;

        private Properties()
        {
        }

        public static Properties Of() => new();

        public Properties LightLevel(Func<BlockState, int> lightEmission)
        {
            ArgumentNullException.ThrowIfNull(lightEmission);
            this.lightEmission = lightEmission;
            return this;
        }

        public Properties MapColor(MapColor mapColor)
        {
            ArgumentNullException.ThrowIfNull(mapColor);
            this.mapColor = state => mapColor;
            return this;
        }

        public Properties MapColor(DyeColor dyeColor)
        {
            ArgumentNullException.ThrowIfNull(dyeColor);
            this.mapColor = state => dyeColor.GetMapColor();
            return this;
        }

        public Properties MapColor(Func<BlockState, MapColor> mapColor)
        {
            ArgumentNullException.ThrowIfNull(mapColor);
            this.mapColor = mapColor;
            return this;
        }

        public Properties DestroyTime(float destroyTime)
        {
            this.destroyTime = destroyTime;
            return this;
        }

        public Properties RequiresCorrectToolForDrops()
        {
            requiresCorrectToolForDrops = true;
            return this;
        }

        public Properties RandomTicks()
        {
            isRandomlyTicking = true;
            return this;
        }

        public Properties DynamicShape()
        {
            dynamicShape = true;
            return this;
        }

        public Properties NoCollision()
        {
            hasCollision = false;
            canOcclude = false;
            return this;
        }

        public Properties NoOcclusion()
        {
            canOcclude = false;
            return this;
        }

        public Properties Friction(float friction)
        {
            this.friction = friction;
            return this;
        }

        public Properties SpeedFactor(float speedFactor)
        {
            this.speedFactor = speedFactor;
            return this;
        }

        public Properties JumpFactor(float jumpFactor)
        {
            this.jumpFactor = jumpFactor;
            return this;
        }

        public Properties BounceRestitution(float bounceRestitution)
        {
            this.bounceRestitution = bounceRestitution;
            return this;
        }

        public Properties FallDistanceReduction(float fallDistanceReduction)
        {
            this.fallDistanceReduction = fallDistanceReduction;
            return this;
        }

        public Properties Strength(float destroyTime, float explosionResistance) =>
            DestroyTime(destroyTime).ExplosionResistance(explosionResistance);

        public Properties Instabreak() => Strength(0.0f);

        public Properties Strength(float destroyTime) =>
            Strength(destroyTime, destroyTime);

        public Properties ExplosionResistance(float explosionResistance)
        {
            // Java Math.max(0.0F, value): negative values become +0.0F, NaN stays NaN.
            this.explosionResistance = float.IsNaN(explosionResistance) || explosionResistance > 0.0f
                ? explosionResistance
                : 0.0f;
            return this;
        }

        public Properties Air()
        {
            isAir = true;
            return this;
        }

        public Properties IgnitedByLava()
        {
            ignitedByLava = true;
            return this;
        }

        public Properties Liquid()
        {
            liquid = true;
            return this;
        }

        public Properties ForceSolidOn()
        {
            forceSolidOn = true;
            return this;
        }

        public Properties ForceSolidOff()
        {
            forceSolidOff = true;
            return this;
        }

        public Properties PushReaction(PushReactionType pushReaction)
        {
            this.pushReaction = pushReaction;
            return this;
        }

        public Properties OffsetType(BlockBehaviour.OffsetType offsetType)
        {
            switch (offsetType)
            {
                case BlockBehaviour.OffsetType.None:
                    offsetFunction = null;
                    break;
                case BlockBehaviour.OffsetType.Xz:
                    offsetFunction = static (state, pos) =>
                    {
                        long seed = Mth.GetSeed(pos.X, 0, pos.Z);
                        Block block = state.GetBlock();
                        float maxHorizontalOffset = block.GetMaxHorizontalOffset();
                        double x = Mth.Clamp(
                            ((float)(seed & 15L) / 15.0f - 0.5) * 0.5,
                            -maxHorizontalOffset,
                            maxHorizontalOffset);
                        double z = Mth.Clamp(
                            ((float)(seed >> 8 & 15L) / 15.0f - 0.5) * 0.5,
                            -maxHorizontalOffset,
                            maxHorizontalOffset);
                        return new Vec3(x, 0.0, z);
                    };
                    break;
                case BlockBehaviour.OffsetType.Xyz:
                    offsetFunction = static (state, pos) =>
                    {
                        long seed = Mth.GetSeed(pos.X, 0, pos.Z);
                        Block block = state.GetBlock();
                        double y = ((float)(seed >> 4 & 15L) / 15.0f - 1.0) * block.GetMaxVerticalOffset();
                        float maxHorizontalOffset = block.GetMaxHorizontalOffset();
                        double x = Mth.Clamp(
                            ((float)(seed & 15L) / 15.0f - 0.5) * 0.5,
                            -maxHorizontalOffset,
                            maxHorizontalOffset);
                        double z = Mth.Clamp(
                            ((float)(seed >> 8 & 15L) / 15.0f - 0.5) * 0.5,
                            -maxHorizontalOffset,
                            maxHorizontalOffset);
                        return new Vec3(x, y, z);
                    };
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(offsetType), offsetType, null);
            }

            return this;
        }

        public Properties NoTerrainParticles()
        {
            spawnTerrainParticles = false;
            return this;
        }

        public Properties RequiredFeatures(params FeatureFlag[] flags)
        {
            requiredFeatures = FeatureFlags.REGISTRY.Subset(flags);
            return this;
        }

        public Properties Replaceable()
        {
            replaceable = true;
            return this;
        }

        public Properties EmissiveRendering(Func<BlockState, bool> emissiveRendering)
        {
            ArgumentNullException.ThrowIfNull(emissiveRendering);
            this.emissiveRendering = emissiveRendering;
            return this;
        }
    }

    /// <summary>
    /// Base of <see cref="BlockState"/>. Partial port of Java
    /// <c>BlockBehaviour.BlockStateBase</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Ported: state identity and property helpers, rotate/mirror delegation,
    /// signal source, analog output and render shape delegation, the
    /// property-derived cached fields (light emission, shape use for light
    /// occlusion, air, lava ignition, liquid, push reaction, map color, destroy
    /// speed, tool requirement, occlusion flag, emissive rendering, offset
    /// function, terrain particles and replaceability), the fluid, collision,
    /// occlusion, solid-render, skylight and light-dampening caches initialized
    /// by <see cref="InitCache"/>, and the pure shape support/visual/interaction
    /// and face-sturdiness dispatch.
    /// </para>
    /// <para>
    /// Deferred until their types are ported: redstone/suffocation/view-blocking/
    /// post-process predicates, entity collision contexts, note block instrument
    /// and behavior dispatch. <see cref="InitCache"/> must be called explicitly
    /// until the <c>Blocks</c> bootstrap calls it as Java does.
    /// </para>
    /// </remarks>
    public abstract class BlockStateBase : StateHolder<Block, BlockState>
    {
        private static readonly VoxelShape[] EmptyOcclusionShapes = CreateFilledOcclusionShapes(Shapes.Empty());
        private static readonly VoxelShape[] FullBlockOcclusionShapes = CreateFilledOcclusionShapes(Shapes.Block());

        private readonly int _lightEmission;
        private bool _legacySolid;
        private Cache? _cache;
        private FluidState _fluidState = Fluids.EMPTY.DefaultFluidState();
        private bool _solidRender;
        private VoxelShape _occlusionShape = null!;
        private VoxelShape[] _occlusionShapesByFace = null!;
        private bool _propagatesSkylightDown;
        private int _lightDampening;
        private readonly bool _useShapeForLightOcclusion;
        private readonly bool _isAir;
        private readonly bool _ignitedByLava;
        private readonly bool _liquid;
        private readonly PushReaction _pushReaction;
        private readonly MapColor _mapColor;
        private readonly float _destroySpeed;
        private readonly bool _requiresCorrectToolForDrops;
        private readonly bool _canOcclude;
        private readonly Func<BlockState, bool> _emissiveRendering;
        private readonly OffsetFunction? _offsetFunction;
        private readonly bool _spawnTerrainParticles;
        private readonly bool _replaceable;
        private bool _isRandomlyTicking;

        protected BlockStateBase(Block owner, Property[] propertyKeys, object[] propertyValues)
            : base(owner, propertyKeys, propertyValues)
        {
            Properties properties = owner.properties;
            _lightEmission = properties.lightEmission(AsState());
            _useShapeForLightOcclusion = owner.UseShapeForLightOcclusion(AsState());
            _isAir = properties.isAir;
            _ignitedByLava = properties.ignitedByLava;
            _liquid = properties.liquid;
            _pushReaction = properties.pushReaction;
            _mapColor = properties.mapColor(AsState());
            _destroySpeed = properties.destroyTime;
            _requiresCorrectToolForDrops = properties.requiresCorrectToolForDrops;
            _canOcclude = properties.canOcclude;
            _emissiveRendering = properties.emissiveRendering;
            _offsetFunction = properties.offsetFunction;
            _spawnTerrainParticles = properties.spawnTerrainParticles;
            _replaceable = properties.replaceable;
        }

        private static VoxelShape[] CreateFilledOcclusionShapes(VoxelShape shape)
        {
            var shapes = new VoxelShape[Direction.Values.Length];
            Array.Fill(shapes, shape);
            return shapes;
        }

        private bool CalculateSolid()
        {
            if (Owner.properties.forceSolidOn)
            {
                return true;
            }

            if (Owner.properties.forceSolidOff)
            {
                return false;
            }

            if (_cache is null)
            {
                return false;
            }

            VoxelShape shape = _cache.CollisionShape;
            if (shape.IsEmpty())
            {
                return false;
            }

            AABB bounds = shape.Bounds();
            if (bounds.GetSize() >= 0.7291666666666666)
            {
                return true;
            }

            return bounds.GetYSize() >= 1.0;
        }

        public void InitCache()
        {
            _fluidState = GetBlock().GetFluidState(AsState());
            _isRandomlyTicking = GetBlock().IsRandomlyTicking(AsState());
            if (!GetBlock().HasDynamicShape())
            {
                _cache = new Cache(AsState());
            }

            _legacySolid = CalculateSolid();
            _occlusionShape = _canOcclude ? GetBlock().GetOcclusionShape(AsState()) : Shapes.Empty();
            _solidRender = Block.IsShapeFullBlock(_occlusionShape);
            if (_occlusionShape.IsEmpty())
            {
                _occlusionShapesByFace = EmptyOcclusionShapes;
            }
            else if (_solidRender)
            {
                _occlusionShapesByFace = FullBlockOcclusionShapes;
            }
            else
            {
                _occlusionShapesByFace = new VoxelShape[Direction.Values.Length];
                foreach (Direction direction in Direction.Values)
                {
                    _occlusionShapesByFace[direction.Ordinal] = _occlusionShape.GetFaceShape(direction);
                }
            }

            _propagatesSkylightDown = GetBlock().PropagatesSkylightDown(AsState());
            _lightDampening = GetBlock().GetLightDampening(AsState());
        }

        public Block GetBlock() => Owner;

        public Holder<Block> TypeHolder() => GetBlock().BuiltInRegistryHolder();

        public bool Is(Block block) => ReferenceEquals(TypeHolder().Value(), block);

        public bool Is(Holder<Block> holder) => ReferenceEquals(TypeHolder(), holder);

        public bool Is(ResourceKey<Block> key) => TypeHolder().Is(key);

        public bool Is(TagKey<Block> tag) => TypeHolder().Is(tag);

        public bool Is(HolderSet<Block> set) => set.Contains(TypeHolder());

        public bool UseShapeForLightOcclusion() => _useShapeForLightOcclusion;

        public int GetLightEmission() => _lightEmission;

        public bool IsSolid() => _legacySolid;

        public bool PropagatesSkylightDown() => _propagatesSkylightDown;

        public int GetLightDampening() => _lightDampening;

        public VoxelShape GetFaceOcclusionShape(Direction direction) =>
            _occlusionShapesByFace[direction.Ordinal];

        public VoxelShape GetOcclusionShape() => _occlusionShape;

        public bool HasLargeCollisionShape() => _cache is null || _cache.LargeCollisionShape;

        public bool IsAir() => _isAir;

        public bool IgnitedByLava() => _ignitedByLava;

        public bool Liquid() => _liquid;

        public PushReaction GetPistonPushReaction() => _pushReaction;

        /// <summary>
        /// Cached map color. Temporary parameterless boundary for Java
        /// <c>getMapColor(BlockGetter, BlockPos)</c>, which ignores both
        /// arguments.
        /// </summary>
        public MapColor GetMapColor() => _mapColor;

        /// <summary>
        /// Cached destroy speed. Temporary parameterless boundary for Java
        /// <c>getDestroySpeed(BlockGetter, BlockPos)</c>, which ignores both
        /// arguments.
        /// </summary>
        public float GetDestroySpeed() => _destroySpeed;

        public bool RequiresCorrectToolForDrops() => _requiresCorrectToolForDrops;

        public bool CanOcclude() => _canOcclude;

        public bool EmissiveRendering() => _emissiveRendering(AsState());

        public bool ShouldSpawnTerrainParticles() => _spawnTerrainParticles;

        public bool CanBeReplaced() => _replaceable;

        public bool IsRandomlyTicking() => _isRandomlyTicking;

        public FluidState GetFluidState() => _fluidState;

        public bool IsSolidRender() => _solidRender;

        public bool IsLightPermeable() => !_solidRender || GetLightDampening() == 0;

        public float GetShadeBrightness(BlockGetter level, BlockPos pos) =>
            GetBlock().GetShadeBrightness(AsState(), level, pos);

        public VoxelShape GetShape(BlockGetter level, BlockPos pos) =>
            GetShape(level, pos, CollisionContext.Empty());

        public VoxelShape GetShape(BlockGetter level, BlockPos pos, CollisionContext context) =>
            GetBlock().GetShape(AsState(), level, pos, context);

        public VoxelShape GetCollisionShape(BlockGetter level, BlockPos pos) =>
            _cache is not null
                ? _cache.CollisionShape
                : GetCollisionShape(level, pos, CollisionContext.Empty());

        public VoxelShape GetCollisionShape(BlockGetter level, BlockPos pos, CollisionContext context) =>
            GetBlock().GetCollisionShape(AsState(), level, pos, context);

        public VoxelShape GetBlockSupportShape(BlockGetter level, BlockPos pos) =>
            GetBlock().GetBlockSupportShape(AsState(), level, pos);

        public VoxelShape GetVisualShape(BlockGetter level, BlockPos pos, CollisionContext context) =>
            GetBlock().GetVisualShape(AsState(), level, pos, context);

        public VoxelShape GetInteractionShape(BlockGetter level, BlockPos pos) =>
            GetBlock().GetInteractionShape(AsState(), level, pos);

        public bool IsFaceSturdy(BlockGetter level, BlockPos pos, Direction direction) =>
            IsFaceSturdy(level, pos, direction, SupportType.Full);

        public bool IsFaceSturdy(
            BlockGetter level,
            BlockPos pos,
            Direction direction,
            SupportType supportType) =>
            _cache is not null
                ? _cache.IsFaceSturdy(direction, supportType)
                : supportType.IsSupporting(AsState(), level, pos, direction);

        public bool IsCollisionShapeFullBlock(BlockGetter level, BlockPos pos) =>
            _cache is not null
                ? _cache.IsCollisionShapeFullBlock
                : GetBlock().IsCollisionShapeFullBlock(AsState(), level, pos);

        public Vec3 GetOffset(BlockPos pos) =>
            _offsetFunction is not null ? _offsetFunction(AsState(), pos) : Vec3.Zero;

        public bool HasOffsetFunction() => _offsetFunction is not null;

        public BlockState Rotate(Rotation rotation) => GetBlock().Rotate(AsState(), rotation);

        public BlockState Mirror(Mirror mirror) => GetBlock().Mirror(AsState(), mirror);

        public bool IsSignalSource() => GetBlock().IsSignalSource(AsState());

        public bool HasAnalogOutputSignal() => GetBlock().HasAnalogOutputSignal(AsState());

        public RenderShape GetRenderShape() => GetBlock().GetRenderShape(AsState());

        public BlockState WithPropertiesOf(BlockState source)
        {
            ArgumentNullException.ThrowIfNull(source);
            BlockState result = AsState();
            foreach (Property property in source.GetBlock().GetStateDefinition().GetProperties())
            {
                result = property.CopyValueToState(source, result);
            }

            return result;
        }

        public static BlockState CopyProperty<T>(BlockState from, BlockState to, Property<T> property)
            where T : notnull
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);
            ArgumentNullException.ThrowIfNull(property);
            return to.TrySetValue(property, from.GetValue(property));
        }

        protected abstract BlockState AsState();

        private sealed class Cache
        {
            private static readonly int SupportTypeCount = Enum.GetValues<SupportType>().Length;

            public readonly VoxelShape CollisionShape;
            public readonly bool LargeCollisionShape;
            private readonly bool[] _faceSturdy;
            public readonly bool IsCollisionShapeFullBlock;

            public Cache(BlockState state)
            {
                Block block = state.GetBlock();
                CollisionShape = block.GetCollisionShape(
                    state,
                    EmptyBlockGetter.Instance,
                    BlockPos.ZERO,
                    CollisionContext.Empty());
                if (!CollisionShape.IsEmpty() && state.HasOffsetFunction())
                {
                    throw new InvalidOperationException(
                        $"{block.BuiltInRegistryHolder().Key().Identifier} has a collision shape and an offset type, but is not marked as dynamicShape in its properties.");
                }

                bool large = false;
                foreach (Direction.Axis axis in Direction.Axis.Values)
                {
                    if (CollisionShape.Min(axis) < 0.0 || CollisionShape.Max(axis) > 1.0)
                    {
                        large = true;
                        break;
                    }
                }

                LargeCollisionShape = large;
                _faceSturdy = new bool[Direction.Values.Length * SupportTypeCount];

                foreach (Direction direction in Direction.Values)
                {
                    foreach (SupportType type in Enum.GetValues<SupportType>())
                    {
                        _faceSturdy[GetFaceSupportIndex(direction, type)] =
                            type.IsSupporting(state, EmptyBlockGetter.Instance, BlockPos.ZERO, direction);
                    }
                }

                IsCollisionShapeFullBlock = Block.IsShapeFullBlock(
                    state.GetCollisionShape(EmptyBlockGetter.Instance, BlockPos.ZERO));
            }

            public bool IsFaceSturdy(Direction direction, SupportType supportType) =>
                _faceSturdy[GetFaceSupportIndex(direction, supportType)];

            private static int GetFaceSupportIndex(Direction direction, SupportType supportType) =>
                direction.Ordinal * SupportTypeCount + (int)supportType;
        }
    }
}
