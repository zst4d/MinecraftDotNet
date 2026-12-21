using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Flag;
using MinecraftDotNet.World.Item;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Level.Material;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;
using Xunit;

namespace MinecraftDotNet.Tests;

public class BlockStateCacheTests
{
    private static readonly BooleanProperty Lit = BooleanProperty.Create("lit");

    private static ResourceKey<Block> BlockKey(string location) =>
        ResourceKey.Create(Registries.Block, Identifier.Parse(location));

    private sealed class CachedBlock : Block
    {
        public CachedBlock(ResourceKey<Block> id, BlockBehaviour.Properties properties)
            : base(id, properties)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit);

        protected override bool UseShapeForLightOcclusion(BlockState state) => state.GetValue(Lit);
    }

    private sealed class SelectiveTickingBlock : Block
    {
        public SelectiveTickingBlock(ResourceKey<Block> id)
            : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit);

        protected override bool IsRandomlyTicking(BlockState state) => state.GetValue(Lit);
    }

    private sealed class OffsetBlock : Block
    {
        public OffsetBlock(ResourceKey<Block> id, BlockBehaviour.Properties properties)
            : base(id, properties)
        {
        }

        protected override float GetMaxHorizontalOffset() => 0.1f;

        protected override float GetMaxVerticalOffset() => 0.05f;
    }

    private sealed class TuningProbeBlock : Block
    {
        public TuningProbeBlock(ResourceKey<Block> id, BlockBehaviour.Properties properties)
            : base(id, properties)
        {
        }

        public bool HasCollision => hasCollision;
    }

    private sealed class ShapeProbeBlock : Block
    {
        public ShapeProbeBlock(
            ResourceKey<Block> id,
            VoxelShape shape,
            BlockBehaviour.Properties? properties = null)
            : base(id, properties ?? BlockBehaviour.Properties.Of())
        {
            Shape = shape;
        }

        public VoxelShape Shape { get; set; }

        protected override VoxelShape GetShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context) => Shape;
    }

    private sealed class HookProbeBlock : Block
    {
        public HookProbeBlock(ResourceKey<Block> id, BlockBehaviour.Properties properties)
            : base(id, properties)
        {
        }

        public VoxelShape Shape { get; set; } = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5);
        public VoxelShape CollisionShape { get; set; } = Shapes.Box(0, 0, 0, 0.25, 1, 1);
        public VoxelShape BlockSupportShape { get; set; } = Shapes.Box(0, 0, 0, 0.75, 0.5, 0.5);
        public VoxelShape VisualShape { get; set; } = Shapes.Box(0, 0, 0, 1, 0.5, 0.5);
        public VoxelShape InteractionShape { get; set; } = Shapes.Box(0, 0, 0, 0.125, 0.125, 0.125);
        public VoxelShape OcclusionShape { get; set; } = Shapes.Box(0, 0, 0, 0.5, 1, 0.5);
        public int Dampening { get; set; } = 6;
        public float ShadeBrightness { get; set; } = 0.35f;
        public bool RandomTicking { get; set; } = true;
        public BlockState? LastState { get; private set; }
        public BlockGetter? LastLevel { get; private set; }
        public BlockPos? LastPos { get; private set; }
        public CollisionContext? LastShapeContext { get; private set; }
        public CollisionContext? LastCollisionContext { get; private set; }
        public int ShapeCalls { get; private set; }
        public CollisionContext? LastVisualContext { get; private set; }
        public int DampeningCalls { get; private set; }
        public int ShadeCalls { get; private set; }

        private void Capture(BlockState state, BlockGetter level, BlockPos pos)
        {
            LastState = state;
            LastLevel = level;
            LastPos = pos;
        }

        protected override VoxelShape GetShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context)
        {
            Capture(state, level, pos);
            LastShapeContext = context;
            ShapeCalls++;
            return Shape;
        }

        protected override VoxelShape GetCollisionShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context)
        {
            Capture(state, level, pos);
            LastCollisionContext = context;
            return CollisionShape;
        }

        protected override VoxelShape GetBlockSupportShape(BlockState state, BlockGetter level, BlockPos pos)
        {
            Capture(state, level, pos);
            return BlockSupportShape;
        }

        protected override VoxelShape GetVisualShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context)
        {
            Capture(state, level, pos);
            LastVisualContext = context;
            return VisualShape;
        }

        protected override VoxelShape GetInteractionShape(BlockState state, BlockGetter level, BlockPos pos)
        {
            Capture(state, level, pos);
            return InteractionShape;
        }

        protected override VoxelShape GetOcclusionShape(BlockState state)
        {
            LastState = state;
            return OcclusionShape;
        }

        protected override int GetLightDampening(BlockState state)
        {
            DampeningCalls++;
            return Dampening;
        }

        protected override float GetShadeBrightness(BlockState state, BlockGetter level, BlockPos pos)
        {
            Capture(state, level, pos);
            ShadeCalls++;
            return ShadeBrightness;
        }

        protected override bool IsRandomlyTicking(BlockState state) => RandomTicking;
    }

    private sealed class DampeningBlock : Block
    {
        public DampeningBlock(ResourceKey<Block> id)
            : base(id)
        {
        }

        public VoxelShape Shape { get; set; } = Shapes.Block();
        public int Dampening { get; set; } = 4;
        public float ShadeBrightness { get; set; } = 0.35f;
        public bool Propagates { get; set; }
        public bool OverrideDampening { get; set; } = true;
        public bool OverrideShade { get; set; } = true;
        public bool OverridePropagates { get; set; } = true;

        protected override VoxelShape GetShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context) => Shape;

        protected override int GetLightDampening(BlockState state) =>
            OverrideDampening ? Dampening : base.GetLightDampening(state);

        protected override float GetShadeBrightness(BlockState state, BlockGetter level, BlockPos pos) =>
            OverrideShade ? ShadeBrightness : base.GetShadeBrightness(state, level, pos);

        protected override bool PropagatesSkylightDown(BlockState state) =>
            OverridePropagates ? Propagates : base.PropagatesSkylightDown(state);
    }

    private sealed class FluidProbeBlock : Block
    {
        public FluidProbeBlock(ResourceKey<Block> id, VoxelShape shape)
            : base(id)
        {
            Shape = shape;
        }

        public VoxelShape Shape { get; set; }
        public FluidState? FluidState { get; set; }
        public int FluidCalls { get; private set; }
        public BlockState? LastFluidStateArgument { get; private set; }

        protected override VoxelShape GetShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context) => Shape;

        protected override FluidState GetFluidState(BlockState state)
        {
            FluidCalls++;
            LastFluidStateArgument = state;
            return FluidState ?? Fluids.EMPTY.DefaultFluidState();
        }
    }

    private sealed class TestFluid : Fluid
    {
        public Vec3 Flow { get; set; } = new(0.25, 0.0, -0.5);
        public float Height { get; set; } = 0.75f;
        public float OwnHeight { get; set; } = 0.5f;
        public bool Source { get; set; } = true;
        public int Amount { get; set; } = FluidState.AMOUNT_FULL;
        public bool Empty { get; set; }
        public bool CanReplace { get; set; } = true;
        public bool RandomTicking { get; set; } = true;
        public float ExplosionResistance { get; set; } = 3.5f;
        public VoxelShape Shape { get; set; } = Shapes.Box(0, 0, 0, 1, 0.75, 1);
        public int HeightCalls { get; private set; }
        public int OwnHeightCalls { get; private set; }
        public int SourceCalls { get; private set; }
        public int AmountCalls { get; private set; }
        public int ShapeCalls { get; private set; }
        public int FlowCalls { get; private set; }
        public int CanReplaceCalls { get; private set; }
        public int RandomTickingCalls { get; private set; }
        public BlockGetter? LastLevel { get; private set; }
        public BlockPos? LastPos { get; private set; }
        public FluidState? LastState { get; private set; }
        public Fluid? LastOther { get; private set; }
        public Direction? LastDirection { get; private set; }

        protected override bool CanBeReplacedWith(
            FluidState state,
            BlockGetter level,
            BlockPos pos,
            Fluid other,
            Direction direction)
        {
            CanReplaceCalls++;
            LastState = state;
            LastLevel = level;
            LastPos = pos;
            LastOther = other;
            LastDirection = direction;
            return CanReplace;
        }

        protected override Vec3 GetFlow(BlockGetter level, BlockPos pos, FluidState fluidState)
        {
            FlowCalls++;
            LastState = fluidState;
            LastLevel = level;
            LastPos = pos;
            return Flow;
        }

        protected override bool IsRandomlyTicking()
        {
            RandomTickingCalls++;
            return RandomTicking;
        }

        protected override bool IsEmpty() => Empty;

        protected override float GetExplosionResistance() => ExplosionResistance;

        public override float GetHeight(FluidState fluidState, BlockGetter level, BlockPos pos)
        {
            HeightCalls++;
            LastState = fluidState;
            LastLevel = level;
            LastPos = pos;
            return Height;
        }

        public override float GetOwnHeight(FluidState fluidState)
        {
            OwnHeightCalls++;
            LastState = fluidState;
            return OwnHeight;
        }

        public override bool IsSource(FluidState fluidState)
        {
            SourceCalls++;
            LastState = fluidState;
            return Source;
        }

        public override int GetAmount(FluidState fluidState)
        {
            AmountCalls++;
            LastState = fluidState;
            return Amount;
        }

        public override VoxelShape GetShape(FluidState state, BlockGetter level, BlockPos pos)
        {
            ShapeCalls++;
            LastState = state;
            LastLevel = level;
            LastPos = pos;
            return Shape;
        }
    }

    private static readonly Direction[] AllDirections =
    [
        Direction.Down, Direction.Up, Direction.North,
        Direction.South, Direction.West, Direction.East,
    ];

    [Fact]
    public void BlockState_caches_pure_property_values_per_state()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of()
            .LightLevel(state => state.GetValue(Lit) ? 7 : 3)
            .DestroyTime(2.5f)
            .RequiresCorrectToolForDrops()
            .NoOcclusion()
            .Air()
            .IgnitedByLava()
            .Liquid()
            .NoTerrainParticles()
            .Replaceable()
            .EmissiveRendering(state => state.GetValue(Lit))
            .RandomTicks();
        var block = new CachedBlock(BlockKey("test:cached_block"), properties);

        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        Assert.IsAssignableFrom<BlockBehaviour.BlockStateBase>(litState);
        Assert.True(litState.UseShapeForLightOcclusion());
        Assert.False(unlitState.UseShapeForLightOcclusion());
        Assert.Equal(7, litState.GetLightEmission());
        Assert.Equal(3, unlitState.GetLightEmission());
        Assert.True(litState.IsAir());
        Assert.True(litState.IgnitedByLava());
        Assert.True(litState.Liquid());
        Assert.Equal(2.5f, litState.GetDestroySpeed());
        Assert.True(litState.RequiresCorrectToolForDrops());
        Assert.False(litState.CanOcclude());
        Assert.False(litState.ShouldSpawnTerrainParticles());
        Assert.True(litState.CanBeReplaced());
        Assert.True(litState.EmissiveRendering());
        Assert.False(unlitState.EmissiveRendering());

        Assert.False(litState.IsRandomlyTicking());
        Assert.False(unlitState.IsRandomlyTicking());
        litState.InitCache();
        unlitState.InitCache();
        Assert.True(litState.IsRandomlyTicking());
        Assert.True(unlitState.IsRandomlyTicking());
    }

    [Fact]
    public void BlockState_initCache_uses_block_random_ticking_hook()
    {
        var block = new SelectiveTickingBlock(BlockKey("test:selective_block"));
        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        Assert.False(litState.IsRandomlyTicking());
        Assert.False(unlitState.IsRandomlyTicking());

        litState.InitCache();
        unlitState.InitCache();

        Assert.True(litState.IsRandomlyTicking());
        Assert.False(unlitState.IsRandomlyTicking());
    }

    [Fact]
    public void BlockState_uses_vanilla_property_defaults()
    {
        var block = new Block(BlockKey("test:plain_block"));
        BlockState state = block.DefaultBlockState();

        Assert.False(state.UseShapeForLightOcclusion());
        Assert.Equal(0, state.GetLightEmission());
        Assert.False(state.IsAir());
        Assert.False(state.IgnitedByLava());
        Assert.False(state.Liquid());
        Assert.Equal(0f, state.GetDestroySpeed());
        Assert.False(state.RequiresCorrectToolForDrops());
        Assert.True(state.CanOcclude());
        Assert.False(state.CanBeReplaced());
        Assert.True(state.ShouldSpawnTerrainParticles());
        Assert.False(state.EmissiveRendering());
        Assert.Same(MapColor.None, state.GetMapColor());
        Assert.Equal(PushReaction.PushPull, state.GetPistonPushReaction());
        Assert.False(state.HasOffsetFunction());

        state.InitCache();
        Assert.False(state.IsRandomlyTicking());
    }

    [Fact]
    public void BlockState_caches_map_color_from_property()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of()
            .MapColor(state => state.GetValue(Lit) ? MapColor.Grass : MapColor.Dirt);
        var block = new CachedBlock(BlockKey("test:map_color_block"), properties);
        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        Assert.Same(MapColor.Grass, litState.GetMapColor());
        Assert.Same(MapColor.Dirt, unlitState.GetMapColor());

        var constant = new Block(
            BlockKey("test:constant_map_color_block"),
            BlockBehaviour.Properties.Of().MapColor(MapColor.Stone));
        Assert.Same(MapColor.Stone, constant.DefaultBlockState().GetMapColor());

        Assert.Throws<ArgumentNullException>(() => BlockBehaviour.Properties.Of().MapColor((MapColor)null!));
        Assert.Throws<ArgumentNullException>(() => BlockBehaviour.Properties.Of().MapColor((Func<BlockState, MapColor>)null!));
    }

    [Fact]
    public void BlockState_caches_map_color_from_dye_color_property()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of();
        Assert.Same(properties, properties.MapColor(DyeColor.LightBlue));

        var block = new CachedBlock(BlockKey("test:dye_map_color_block"), properties);
        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        // Java's dyeColor overload ignores the state and returns the dye's map color.
        Assert.Same(MapColor.ColorLightBlue, litState.GetMapColor());
        Assert.Same(MapColor.ColorLightBlue, unlitState.GetMapColor());

        var black = new Block(
            BlockKey("test:dye_map_color_black"),
            BlockBehaviour.Properties.Of().MapColor(DyeColor.Black));
        Assert.Same(MapColor.ColorBlack, black.DefaultBlockState().GetMapColor());

        var overwritten = new Block(
            BlockKey("test:dye_map_color_overwritten"),
            BlockBehaviour.Properties.Of().MapColor(DyeColor.Red).MapColor(MapColor.Stone));
        Assert.Same(MapColor.Stone, overwritten.DefaultBlockState().GetMapColor());

        Assert.Throws<ArgumentNullException>(
            () => BlockBehaviour.Properties.Of().MapColor((DyeColor)null!));
    }

    [Fact]
    public void MapColor_palette_packs_ids_and_scales_brightness()
    {
        Assert.Equal(11, MapColor.Stone.Id);
        Assert.Equal(7368816, MapColor.Stone.Col);
        Assert.Equal(61, MapColor.GlowLichen.Id);
        Assert.Equal(8365974, MapColor.GlowLichen.Col);
        Assert.Same(MapColor.None, MapColor.ById(0));
        Assert.Same(MapColor.GlowLichen, MapColor.ById(61));
        Assert.Same(MapColor.None, MapColor.ById(62));
        Assert.Same(MapColor.None, MapColor.ById(63));
        Assert.Throws<ArgumentOutOfRangeException>(() => MapColor.ById(64));
        Assert.Throws<ArgumentOutOfRangeException>(() => MapColor.ById(-1));

        Assert.Equal(0, MapColor.None.CalculateARGBColor(MapColor.Brightness.High));
        Assert.Equal(0, MapColor.None.CalculateARGBColor(null!));
        Assert.Equal(
            unchecked((int)0xFFFF0000u),
            MapColor.Fire.CalculateARGBColor(MapColor.Brightness.High));
        Assert.Equal(
            unchecked((int)0xFFDC0000u),
            MapColor.Fire.CalculateARGBColor(MapColor.Brightness.Normal));
        Assert.Equal(
            unchecked((int)0xFF606060u),
            MapColor.Stone.CalculateARGBColor(MapColor.Brightness.Normal));
        Assert.Equal(
            unchecked((int)0xFF3B3B3Bu),
            MapColor.Stone.CalculateARGBColor(MapColor.Brightness.Lowest));

        Assert.Equal(44, MapColor.Stone.GetPackedId(MapColor.Brightness.Low));
        Assert.Equal(45, MapColor.Stone.GetPackedId(MapColor.Brightness.Normal));
        Assert.Equal(46, MapColor.Stone.GetPackedId(MapColor.Brightness.High));
        Assert.Equal(47, MapColor.Stone.GetPackedId(MapColor.Brightness.Lowest));
        Assert.Equal(
            MapColor.Stone.CalculateARGBColor(MapColor.Brightness.Normal),
            MapColor.GetColorFromPackedId(45));
        Assert.Equal(0, MapColor.GetColorFromPackedId(MapColor.None.GetPackedId(MapColor.Brightness.High)));

        Assert.Equal(0, MapColor.Brightness.Low.Id);
        Assert.Equal(180, MapColor.Brightness.Low.Modifier);
        Assert.Equal(220, MapColor.Brightness.Normal.Modifier);
        Assert.Equal(255, MapColor.Brightness.High.Modifier);
        Assert.Equal(135, MapColor.Brightness.Lowest.Modifier);
        Assert.Same(MapColor.Brightness.Low, MapColor.Brightness.ById(0));
        Assert.Same(MapColor.Brightness.Lowest, MapColor.Brightness.ById(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => MapColor.Brightness.ById(4));
        Assert.NotSame(MapColor.Brightness.Values, MapColor.Brightness.Values);

        Assert.Equal(
            unchecked((int)0x80FF0000u),
            ARGB.ScaleRgb(unchecked((int)0x80FF0000u), 255));
        Assert.Equal(
            unchecked((int)0x80100000u),
            ARGB.ScaleRgb(unchecked((int)0x80FF0000u), 16));
    }

    [Fact]
    public void BlockState_caches_push_reaction_and_offset_function()
    {
        var pos = new BlockPos(10, 64, -5);
        var plain = new Block(BlockKey("test:plain_offset_block"));
        BlockState plainState = plain.DefaultBlockState();
        Assert.Equal(PushReaction.PushPull, plainState.GetPistonPushReaction());
        Assert.False(plainState.HasOffsetFunction());
        Assert.Equal(Vec3.Zero, plainState.GetOffset(pos));

        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of()
            .PushReaction(PushReaction.Popped)
            .OffsetType(BlockBehaviour.OffsetType.Xz);
        var block = new Block(BlockKey("test:offset_block"), properties);
        BlockState state = block.DefaultBlockState();

        Assert.Equal(PushReaction.Popped, state.GetPistonPushReaction());
        Assert.True(state.HasOffsetFunction());
        Assert.Equal(
            new Vec3(-0.0833333283662796, 0.0, -0.25),
            state.GetOffset(pos));
        Assert.Equal(new Vec3(-0.25, 0.0, -0.25), state.GetOffset(new BlockPos(0, 0, 0)));
    }

    [Fact]
    public void BlockState_offset_type_uses_block_offset_limits()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of()
            .OffsetType(BlockBehaviour.OffsetType.Xyz);
        var block = new OffsetBlock(BlockKey("test:offset_override"), properties);

        Assert.Equal(
            new Vec3(-0.0833333283662796, -0.009999999552965155, -0.10000000149011612),
            block.DefaultBlockState().GetOffset(new BlockPos(10, 64, -5)));

        BlockBehaviour.Properties noOffset = BlockBehaviour.Properties.Of()
            .OffsetType(BlockBehaviour.OffsetType.Xyz)
            .OffsetType(BlockBehaviour.OffsetType.None);
        Assert.False(new Block(BlockKey("test:no_offset"), noOffset).DefaultBlockState().HasOffsetFunction());
    }

    [Fact]
    public void Block_exposes_dynamic_shape_and_default_destroy_time()
    {
        var plain = new Block(BlockKey("test:plain_shape"));
        Assert.False(plain.HasDynamicShape());
        Assert.Equal(0f, plain.DefaultDestroyTime());

        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of()
            .DestroyTime(1.75f)
            .DynamicShape();
        var shaped = new Block(BlockKey("test:dynamic_shape"), properties);
        Assert.True(shaped.HasDynamicShape());
        Assert.Equal(1.75f, shaped.DefaultDestroyTime());
        Assert.Equal(1.75f, shaped.DefaultBlockState().GetDestroySpeed());
    }

    [Fact]
    public void Block_tuning_defaults_match_vanilla()
    {
        var block = new TuningProbeBlock(BlockKey("test:tuning_defaults"), BlockBehaviour.Properties.Of());

        Assert.Equal(0f, block.GetExplosionResistance());
        Assert.Equal(0.6f, block.GetFriction());
        Assert.Equal(1.0f, block.GetSpeedFactor());
        Assert.Equal(1.0f, block.GetJumpFactor());
        Assert.Equal(0f, block.GetBounceRestitution());
        Assert.Equal(0f, block.GetFallDistanceReduction());
        Assert.True(block.HasCollision);
        Assert.True(block.DefaultBlockState().CanOcclude());
        Assert.Equal(0f, block.DefaultDestroyTime());
    }

    [Fact]
    public void Block_tuning_properties_set_values_and_return_the_properties()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of();
        Assert.Same(properties, properties.Friction(0.8f));
        Assert.Same(properties, properties.SpeedFactor(1.25f));
        Assert.Same(properties, properties.JumpFactor(0.9f));
        Assert.Same(properties, properties.BounceRestitution(0.35f));
        Assert.Same(properties, properties.FallDistanceReduction(0.4f));
        Assert.Same(properties, properties.Strength(2.5f, 7.5f));
        Assert.Same(properties, properties.Instabreak());
        Assert.Same(properties, properties.Strength(2.5f));
        Assert.Same(properties, properties.ExplosionResistance(7.5f));
        Assert.Same(properties, properties.NoCollision());
        Assert.Same(properties, properties.NoOcclusion());

        var block = new TuningProbeBlock(
            BlockKey("test:tuning_values"),
            BlockBehaviour.Properties.Of()
                .Strength(2.5f, 7.5f)
                .Friction(0.8f)
                .SpeedFactor(1.25f)
                .JumpFactor(0.9f)
                .BounceRestitution(0.35f)
                .FallDistanceReduction(0.4f));
        BlockState state = block.DefaultBlockState();

        Assert.Equal(2.5f, block.DefaultDestroyTime());
        Assert.Equal(2.5f, state.GetDestroySpeed());
        Assert.Equal(7.5f, block.GetExplosionResistance());
        Assert.Equal(0.8f, block.GetFriction());
        Assert.Equal(1.25f, block.GetSpeedFactor());
        Assert.Equal(0.9f, block.GetJumpFactor());
        Assert.Equal(0.35f, block.GetBounceRestitution());
        Assert.Equal(0.4f, block.GetFallDistanceReduction());
        Assert.True(block.HasCollision);
        Assert.True(state.CanOcclude());
    }

    [Fact]
    public void Block_strength_explosion_resistance_and_no_collision_follow_java()
    {
        var singleStrength = new TuningProbeBlock(
            BlockKey("test:single_strength"),
            BlockBehaviour.Properties.Of().Strength(3.5f));
        Assert.Equal(3.5f, singleStrength.DefaultDestroyTime());
        Assert.Equal(3.5f, singleStrength.DefaultBlockState().GetDestroySpeed());
        Assert.Equal(3.5f, singleStrength.GetExplosionResistance());

        var instant = new TuningProbeBlock(
            BlockKey("test:instant_break"),
            BlockBehaviour.Properties.Of().Strength(4.0f).Instabreak());
        Assert.Equal(0f, instant.DefaultDestroyTime());
        Assert.Equal(0f, instant.DefaultBlockState().GetDestroySpeed());
        Assert.Equal(0f, instant.GetExplosionResistance());

        var clamped = new TuningProbeBlock(
            BlockKey("test:clamped_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(-2.0f));
        Assert.Equal(0, BitConverter.SingleToInt32Bits(clamped.GetExplosionResistance()));

        var negativeZero = new TuningProbeBlock(
            BlockKey("test:negative_zero_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(-0.0f));
        Assert.Equal(0, BitConverter.SingleToInt32Bits(negativeZero.GetExplosionResistance()));

        var nan = new TuningProbeBlock(
            BlockKey("test:nan_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(float.NaN));
        Assert.True(float.IsNaN(nan.GetExplosionResistance()));

        var noCollision = new TuningProbeBlock(
            BlockKey("test:no_collision"),
            BlockBehaviour.Properties.Of().NoCollision());
        Assert.False(noCollision.HasCollision);
        Assert.False(noCollision.DefaultBlockState().CanOcclude());

        var noOcclusion = new TuningProbeBlock(
            BlockKey("test:no_occlusion"),
            BlockBehaviour.Properties.Of().NoOcclusion());
        Assert.True(noOcclusion.HasCollision);
        Assert.False(noOcclusion.DefaultBlockState().CanOcclude());

        var occlusionThenCollision = new TuningProbeBlock(
            BlockKey("test:occlusion_then_collision"),
            BlockBehaviour.Properties.Of().NoOcclusion().NoCollision());
        Assert.False(occlusionThenCollision.HasCollision);
        Assert.False(occlusionThenCollision.DefaultBlockState().CanOcclude());
    }

    [Fact]
    public void Block_tuning_handles_numeric_and_post_construction_mutation_edges()
    {
        var negativeStrength = new TuningProbeBlock(
            BlockKey("test:negative_strength"),
            BlockBehaviour.Properties.Of().Strength(-1.5f));
        Assert.Equal(-1.5f, negativeStrength.DefaultDestroyTime());
        Assert.Equal(-1.5f, negativeStrength.DefaultBlockState().GetDestroySpeed());
        Assert.Equal(0, BitConverter.SingleToInt32Bits(negativeStrength.GetExplosionResistance()));

        var nanStrength = new TuningProbeBlock(
            BlockKey("test:nan_strength"),
            BlockBehaviour.Properties.Of().Strength(float.NaN));
        Assert.True(float.IsNaN(nanStrength.DefaultDestroyTime()));
        Assert.True(float.IsNaN(nanStrength.GetExplosionResistance()));

        var positiveInfinity = new TuningProbeBlock(
            BlockKey("test:positive_infinity_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(float.PositiveInfinity));
        Assert.True(float.IsPositiveInfinity(positiveInfinity.GetExplosionResistance()));

        var negativeInfinity = new TuningProbeBlock(
            BlockKey("test:negative_infinity_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(float.NegativeInfinity));
        Assert.Equal(0, BitConverter.SingleToInt32Bits(negativeInfinity.GetExplosionResistance()));

        var subnormal = new TuningProbeBlock(
            BlockKey("test:subnormal_resistance"),
            BlockBehaviour.Properties.Of().ExplosionResistance(float.Epsilon));
        Assert.Equal(float.Epsilon, subnormal.GetExplosionResistance());

        BlockBehaviour.Properties mutable = BlockBehaviour.Properties.Of()
            .Friction(0.8f)
            .Strength(2.0f, 4.0f);
        var block = new TuningProbeBlock(BlockKey("test:tuning_snapshot"), mutable);
        BlockState state = block.DefaultBlockState();
        Assert.Equal(0.8f, block.GetFriction());
        Assert.Equal(4.0f, block.GetExplosionResistance());
        Assert.True(state.CanOcclude());

        mutable.Friction(0.1f).ExplosionResistance(9.0f).DestroyTime(0.5f).NoCollision();
        Assert.Equal(0.8f, block.GetFriction());
        Assert.Equal(4.0f, block.GetExplosionResistance());
        Assert.Equal(2.0f, state.GetDestroySpeed());
        Assert.True(state.CanOcclude());
        // Java defaultDestroyTime() reads properties, while the state cache is a snapshot.
        Assert.Equal(0.5f, block.DefaultDestroyTime());
    }

    [Fact]
    public void Block_required_features_default_to_vanilla_and_check_enabled_flags()
    {
        var block = new Block(BlockKey("test:feature_defaults"));

        Assert.IsAssignableFrom<FeatureElement>(block);
        Assert.Same(FeatureFlags.VANILLA_SET, block.RequiredFeatures());
        Assert.True(block.IsEnabled(FeatureFlags.VANILLA_SET));
        Assert.True(FeatureElementExtensions.IsEnabled(block, FeatureFlags.VANILLA_SET));
        Assert.False(block.IsEnabled(FeatureFlagSet.Of()));
        Assert.False(block.IsEnabled(FeatureFlagSet.Of(FeatureFlags.TRADE_REBALANCE)));

        FeatureElement element = block;
        Assert.True(element.IsEnabled(FeatureFlags.VANILLA_SET));
        Assert.False(element.IsEnabled(FeatureFlagSet.Of()));
    }

    [Fact]
    public void Block_required_features_property_and_edges_match_java()
    {
        BlockBehaviour.Properties properties = BlockBehaviour.Properties.Of();
        Assert.Same(properties, properties.RequiredFeatures(FeatureFlags.TRADE_REBALANCE));
        var block = new Block(BlockKey("test:feature_property"), properties);

        FeatureFlagSet trade = block.RequiredFeatures();
        Assert.True(trade.Contains(FeatureFlags.TRADE_REBALANCE));
        Assert.False(trade.Contains(FeatureFlags.VANILLA));
        Assert.True(block.IsEnabled(FeatureFlagSet.Of(FeatureFlags.VANILLA, FeatureFlags.TRADE_REBALANCE)));
        Assert.False(block.IsEnabled(FeatureFlags.VANILLA_SET));
        Assert.False(block.IsEnabled(FeatureFlagSet.Of()));

        var duplicated = new Block(
            BlockKey("test:feature_duplicates"),
            BlockBehaviour.Properties.Of()
                .RequiredFeatures(FeatureFlags.TRADE_REBALANCE, FeatureFlags.TRADE_REBALANCE));
        Assert.Equal(trade, duplicated.RequiredFeatures());

        var empty = new Block(
            BlockKey("test:feature_empty"),
            BlockBehaviour.Properties.Of().RequiredFeatures());
        Assert.Same(FeatureFlagSet.Of(), empty.RequiredFeatures());
        Assert.True(empty.IsEnabled(FeatureFlagSet.Of()));
        Assert.True(empty.IsEnabled(FeatureFlags.VANILLA_SET));

        BlockBehaviour.Properties mutable = BlockBehaviour.Properties.Of();
        var snapshot = new Block(BlockKey("test:feature_snapshot"), mutable);
        mutable.RequiredFeatures(FeatureFlags.TRADE_REBALANCE);
        Assert.Same(FeatureFlags.VANILLA_SET, snapshot.RequiredFeatures());

        Assert.Throws<ArgumentNullException>(
            () => BlockBehaviour.Properties.Of().RequiredFeatures(null!));
        Assert.Throws<ArgumentNullException>(
            () => BlockBehaviour.Properties.Of().RequiredFeatures(new FeatureFlag[] { null! }));
        var foreignBuilder = new FeatureFlagRegistry.Builder("foreign");
        FeatureFlag foreign = foreignBuilder.CreateVanilla("foreign");
        foreignBuilder.Build();
        InvalidOperationException mismatched = Assert.Throws<InvalidOperationException>(
            () => BlockBehaviour.Properties.Of().RequiredFeatures(foreign));
        Assert.Contains("Mismatched feature universe", mismatched.Message);
    }

    [Fact]
    public void Block_registry_feature_filtering_uses_block_required_features()
    {
        var vanillaKey = BlockKey("test:filter_vanilla");
        var tradeKey = BlockKey("test:filter_trade");
        var vanillaBlock = new Block(vanillaKey);
        var tradeBlock = new Block(
            tradeKey,
            BlockBehaviour.Properties.Of().RequiredFeatures(FeatureFlags.TRADE_REBALANCE));
        var registry = new MappedRegistry<Block>(Registries.Block, Lifecycle.Stable);
        registry.Register(vanillaKey, vanillaBlock);
        registry.Register(tradeKey, tradeBlock);
        registry.Freeze();

        HolderLookup.RegistryLookup<Block> filtered = registry.FilterFeatures(FeatureFlags.VANILLA_SET);

        Assert.NotNull(filtered.Get(vanillaKey));
        Assert.Null(filtered.Get(tradeKey));
        Assert.Equal(new[] { vanillaKey }, filtered.ListElementIds().ToArray());
        Assert.NotNull(registry.FilterFeatures(
            FeatureFlagSet.Of(FeatureFlags.VANILLA, FeatureFlags.TRADE_REBALANCE)).Get(tradeKey));
    }

    [Fact]
    public void BlockState_cache_full_and_slab_shapes_match_vanilla()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = BlockPos.ZERO;

        var fullBlock = new Block(BlockKey("test:cache_full"));
        BlockState full = fullBlock.DefaultBlockState();
        full.InitCache();

        Assert.Same(Shapes.Block(), full.GetOcclusionShape());
        Assert.Same(Shapes.Block(), full.GetCollisionShape(level, pos));
        Assert.Same(Shapes.Block(), full.GetCollisionShape(level, pos, CollisionContext.Empty()));
        Assert.Same(Shapes.Block(), full.GetShape(level, pos));
        Assert.True(full.IsSolid());
        Assert.True(full.IsSolidRender());
        Assert.True(full.IsCollisionShapeFullBlock(level, pos));
        Assert.False(full.HasLargeCollisionShape());
        Assert.False(full.PropagatesSkylightDown());
        Assert.Equal(15, full.GetLightDampening());
        Assert.False(full.IsLightPermeable());
        Assert.Equal(0.2f, full.GetShadeBrightness(level, pos));
        Assert.Same(Fluids.EMPTY.DefaultFluidState(), full.GetFluidState());
        foreach (Direction direction in AllDirections)
        {
            Assert.Same(Shapes.Block(), full.GetFaceOcclusionShape(direction));
            foreach (SupportType supportType in Enum.GetValues<SupportType>())
            {
                Assert.True(full.IsFaceSturdy(level, pos, direction, supportType));
            }
        }

        VoxelShape slabShape = Shapes.Box(0, 0, 0, 1, 0.5, 1);
        var slabBlock = new ShapeProbeBlock(BlockKey("test:cache_slab"), slabShape);
        BlockState slab = slabBlock.DefaultBlockState();
        slab.InitCache();

        Assert.Same(slabShape, slab.GetOcclusionShape());
        Assert.Same(slabShape, slab.GetCollisionShape(level, pos));
        Assert.True(slab.IsSolid());
        Assert.False(slab.IsSolidRender());
        Assert.False(slab.IsCollisionShapeFullBlock(level, pos));
        Assert.False(slab.HasLargeCollisionShape());
        Assert.True(slab.PropagatesSkylightDown());
        Assert.Equal(0, slab.GetLightDampening());
        Assert.True(slab.IsLightPermeable());
        Assert.Equal(1.0f, slab.GetShadeBrightness(level, pos));
        Assert.Same(Shapes.Block(), slab.GetFaceOcclusionShape(Direction.Down));
        Assert.Same(Shapes.Empty(), slab.GetFaceOcclusionShape(Direction.Up));
        foreach (Direction direction in AllDirections)
        {
            foreach (SupportType supportType in Enum.GetValues<SupportType>())
            {
                Assert.Equal(
                    direction == Direction.Down,
                    slab.IsFaceSturdy(level, pos, direction, supportType));
            }
        }

        Assert.True(slab.IsFaceSturdy(level, pos, Direction.Down));
        Assert.False(slab.IsFaceSturdy(level, pos, Direction.Up));
    }

    [Fact]
    public void BlockState_no_collision_and_no_occlusion_caches_differ()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = BlockPos.ZERO;

        var noCollisionBlock = new ShapeProbeBlock(
            BlockKey("test:cache_no_collision"),
            Shapes.Block(),
            BlockBehaviour.Properties.Of().NoCollision());
        BlockState noCollision = noCollisionBlock.DefaultBlockState();
        noCollision.InitCache();

        Assert.False(noCollision.CanOcclude());
        Assert.Same(Shapes.Empty(), noCollision.GetCollisionShape(level, pos));
        Assert.Same(Shapes.Empty(), noCollision.GetOcclusionShape());
        Assert.False(noCollision.IsSolid());
        Assert.False(noCollision.IsSolidRender());
        Assert.False(noCollision.IsCollisionShapeFullBlock(level, pos));
        Assert.False(noCollision.HasLargeCollisionShape());
        Assert.False(noCollision.PropagatesSkylightDown());
        Assert.Equal(1, noCollision.GetLightDampening());
        Assert.True(noCollision.IsLightPermeable());
        Assert.Equal(1.0f, noCollision.GetShadeBrightness(level, pos));
        foreach (Direction direction in AllDirections)
        {
            Assert.Same(Shapes.Empty(), noCollision.GetFaceOcclusionShape(direction));
            foreach (SupportType supportType in Enum.GetValues<SupportType>())
            {
                Assert.False(noCollision.IsFaceSturdy(level, pos, direction, supportType));
            }
        }

        var noOcclusionBlock = new ShapeProbeBlock(
            BlockKey("test:cache_no_occlusion"),
            Shapes.Block(),
            BlockBehaviour.Properties.Of().NoOcclusion());
        BlockState noOcclusion = noOcclusionBlock.DefaultBlockState();
        noOcclusion.InitCache();

        Assert.False(noOcclusion.CanOcclude());
        Assert.Same(Shapes.Block(), noOcclusion.GetCollisionShape(level, pos));
        Assert.Same(Shapes.Empty(), noOcclusion.GetOcclusionShape());
        Assert.True(noOcclusion.IsSolid());
        Assert.False(noOcclusion.IsSolidRender());
        Assert.True(noOcclusion.IsCollisionShapeFullBlock(level, pos));
        Assert.False(noOcclusion.HasLargeCollisionShape());
        Assert.False(noOcclusion.PropagatesSkylightDown());
        Assert.Equal(1, noOcclusion.GetLightDampening());
        Assert.True(noOcclusion.IsLightPermeable());
        Assert.Equal(0.2f, noOcclusion.GetShadeBrightness(level, pos));
        foreach (Direction direction in AllDirections)
        {
            Assert.Same(Shapes.Empty(), noOcclusion.GetFaceOcclusionShape(direction));
            foreach (SupportType supportType in Enum.GetValues<SupportType>())
            {
                Assert.True(noOcclusion.IsFaceSturdy(level, pos, direction, supportType));
            }
        }
    }

    [Fact]
    public void BlockState_calculate_solid_covers_threshold_flags_and_dynamic_paths()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = BlockPos.ZERO;
        const double threshold = 0.7291666666666666;

        BlockState StateFor(Block block)
        {
            BlockState state = block.DefaultBlockState();
            state.InitCache();
            return state;
        }

        Assert.False(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_small"),
            Shapes.Box(0, 0, 0, 0.1, 0.1, 0.1))).IsSolid());
        Assert.True(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_threshold"),
            Shapes.Box(0, 0, 0, threshold, threshold, threshold))).IsSolid());
        Assert.False(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_below_threshold"),
            Shapes.Box(
                0,
                0,
                0,
                Math.BitDecrement(threshold),
                Math.BitDecrement(threshold),
                Math.BitDecrement(threshold)))).IsSolid());
        Assert.True(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_tall_thin"),
            Shapes.Box(0, 0, 0, 0.1, 1.0, 0.1))).IsSolid());

        Assert.True(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_force_on"),
            Shapes.Empty(),
            BlockBehaviour.Properties.Of().ForceSolidOn())).IsSolid());
        Assert.False(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_force_off"),
            Shapes.Block(),
            BlockBehaviour.Properties.Of().ForceSolidOff())).IsSolid());
        Assert.True(StateFor(new ShapeProbeBlock(
            BlockKey("test:solid_force_both"),
            Shapes.Empty(),
            BlockBehaviour.Properties.Of().ForceSolidOn().ForceSolidOff())).IsSolid());

        var dynamicBlock = new ShapeProbeBlock(
            BlockKey("test:solid_dynamic"),
            Shapes.Block(),
            BlockBehaviour.Properties.Of().DynamicShape());
        BlockState dynamicState = dynamicBlock.DefaultBlockState();
        dynamicState.InitCache();
        Assert.False(dynamicState.IsSolid());
        Assert.True(dynamicState.HasLargeCollisionShape());
        Assert.Same(Shapes.Block(), dynamicState.GetCollisionShape(level, pos));
        Assert.True(dynamicState.IsCollisionShapeFullBlock(level, pos));
        Assert.True(dynamicState.IsFaceSturdy(level, pos, Direction.Up));

        dynamicBlock.Shape = Shapes.Box(0, 0, 0, 0.25, 0.5, 0.25);
        Assert.Same(dynamicBlock.Shape, dynamicState.GetShape(level, pos));
        Assert.Same(dynamicBlock.Shape, dynamicState.GetCollisionShape(level, pos));
        Assert.Same(dynamicBlock.Shape, dynamicState.GetCollisionShape(level, pos, CollisionContext.Empty()));
        Assert.False(dynamicState.IsCollisionShapeFullBlock(level, pos));
        Assert.False(dynamicState.IsFaceSturdy(level, pos, Direction.Up));

        var dynamicForcedBlock = new ShapeProbeBlock(
            BlockKey("test:solid_dynamic_forced"),
            Shapes.Block(),
            BlockBehaviour.Properties.Of().DynamicShape().ForceSolidOn());
        Assert.True(StateFor(dynamicForcedBlock).IsSolid());

        var cachedBlock = new ShapeProbeBlock(BlockKey("test:solid_cached_snapshot"), Shapes.Block());
        BlockState cachedState = cachedBlock.DefaultBlockState();
        cachedState.InitCache();
        Assert.True(cachedState.IsSolid());
        cachedBlock.Shape = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5);
        Assert.Same(cachedBlock.Shape, cachedState.GetShape(level, pos));
        Assert.Same(Shapes.Block(), cachedState.GetCollisionShape(level, pos));
        Assert.Same(cachedBlock.Shape, cachedState.GetCollisionShape(level, pos, CollisionContext.Empty()));
        Assert.True(cachedState.IsCollisionShapeFullBlock(level, pos));
        Assert.True(cachedState.IsFaceSturdy(level, pos, Direction.Up));
    }

    [Fact]
    public void BlockState_offset_collision_cache_validation_matches_java()
    {
        var block = new Block(
            BlockKey("test:offset_cache_collision"),
            BlockBehaviour.Properties.Of().OffsetType(BlockBehaviour.OffsetType.Xz));
        BlockState state = block.DefaultBlockState();

        InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => state.InitCache());
        Assert.Equal(
            "test:offset_cache_collision has a collision shape and an offset type, but is not marked as dynamicShape in its properties.",
            error.Message);

        var empty = new ShapeProbeBlock(
            BlockKey("test:offset_cache_empty"),
            Shapes.Empty(),
            BlockBehaviour.Properties.Of().OffsetType(BlockBehaviour.OffsetType.Xz));
        BlockState emptyState = empty.DefaultBlockState();
        emptyState.InitCache();
        Assert.True(emptyState.HasOffsetFunction());
        Assert.False(emptyState.IsSolid());

        var dynamicBlock = new Block(
            BlockKey("test:offset_cache_dynamic"),
            BlockBehaviour.Properties.Of()
                .OffsetType(BlockBehaviour.OffsetType.Xyz)
                .DynamicShape());
        BlockState dynamicState = dynamicBlock.DefaultBlockState();
        dynamicState.InitCache();
        Assert.True(dynamicState.HasOffsetFunction());
        Assert.False(dynamicState.IsSolid());
        Assert.True(dynamicState.HasLargeCollisionShape());
        Assert.Same(Shapes.Block(), dynamicState.GetCollisionShape(EmptyBlockGetter.Instance, BlockPos.ZERO));
        Assert.True(dynamicState.IsCollisionShapeFullBlock(EmptyBlockGetter.Instance, BlockPos.ZERO));
    }

    [Fact]
    public void Block_hooks_delegate_with_vanilla_defaults()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = new(3, 4, 5);
        CollisionContext context = CollisionContext.EmptyWithFluidCollisions();

        var probe = new HookProbeBlock(BlockKey("test:hook_probe"), BlockBehaviour.Properties.Of());
        BlockState state = probe.DefaultBlockState();
        state.InitCache();

        Assert.True(probe.DampeningCalls > 0);
        Assert.Equal(6, state.GetLightDampening());
        Assert.True(state.IsLightPermeable());
        Assert.True(state.IsRandomlyTicking());
        Assert.Same(probe.OcclusionShape, state.GetOcclusionShape());

        Assert.Same(probe.Shape, state.GetShape(level, pos, context));
        Assert.Same(state, probe.LastState);
        Assert.Same(level, probe.LastLevel);
        Assert.Equal(pos, probe.LastPos);
        Assert.Same(context, probe.LastShapeContext);

        Assert.Same(probe.Shape, state.GetShape(level, pos));
        Assert.NotNull(probe.LastShapeContext);
        Assert.NotSame(context, probe.LastShapeContext);
        Assert.False(probe.LastShapeContext!.AlwaysCollideWithFluid());
        Assert.False(probe.LastShapeContext.IsPlacement());
        Assert.False(probe.LastShapeContext.IsDescending());

        Assert.Same(probe.CollisionShape, state.GetCollisionShape(level, pos, context));
        Assert.Same(context, probe.LastCollisionContext);
        Assert.Same(probe.CollisionShape, state.GetCollisionShape(level, pos));
        Assert.False(state.IsCollisionShapeFullBlock(level, pos));

        Assert.Same(probe.BlockSupportShape, state.GetBlockSupportShape(level, pos));
        Assert.Same(probe.VisualShape, state.GetVisualShape(level, pos, context));
        Assert.Same(context, probe.LastVisualContext);
        Assert.Same(probe.InteractionShape, state.GetInteractionShape(level, pos));
        Assert.Same(state, probe.LastState);
        Assert.Same(level, probe.LastLevel);
        Assert.Equal(pos, probe.LastPos);

        Assert.Equal(0.35f, state.GetShadeBrightness(level, pos));
        Assert.True(probe.ShadeCalls > 0);
        Assert.Same(state, probe.LastState);
        Assert.Same(level, probe.LastLevel);
        Assert.Equal(pos, probe.LastPos);

        var plain = new Block(BlockKey("test:hook_plain"));
        BlockState plainState = plain.DefaultBlockState();
        Assert.Same(Shapes.Block(), plainState.GetShape(level, pos));
        Assert.Same(Shapes.Block(), plainState.GetShape(level, pos, context));
        Assert.Same(Shapes.Block(), plainState.GetCollisionShape(level, pos));
        Assert.Same(Shapes.Block(), plainState.GetCollisionShape(level, pos, context));
        Assert.Same(Shapes.Block(), plainState.GetBlockSupportShape(level, pos));
        Assert.Same(Shapes.Block(), plainState.GetVisualShape(level, pos, context));
        Assert.Same(Shapes.Empty(), plainState.GetInteractionShape(level, pos));

        Assert.True(plainState.IsFaceSturdy(level, pos, Direction.Up));
        Assert.True(plainState.IsFaceSturdy(level, pos, Direction.Up, SupportType.Center));
        Assert.True(plainState.IsCollisionShapeFullBlock(level, pos));
        Assert.Equal(0.2f, plainState.GetShadeBrightness(level, pos));

        var empty = new ShapeProbeBlock(BlockKey("test:hook_empty"), Shapes.Empty());
        BlockState emptyState = empty.DefaultBlockState();
        Assert.False(emptyState.IsFaceSturdy(level, pos, Direction.Up));
        Assert.False(emptyState.IsFaceSturdy(level, pos, Direction.Up, SupportType.Rigid));
        Assert.False(emptyState.IsCollisionShapeFullBlock(level, pos));
        Assert.Equal(1.0f, emptyState.GetShadeBrightness(level, pos));
        emptyState.InitCache();
        Assert.False(emptyState.IsSolid());
        Assert.Equal(1.0f, emptyState.GetShadeBrightness(level, pos));
    }

    [Fact]
    public void Block_light_dampening_and_shade_overrides_delegate()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = BlockPos.ZERO;

        var block = new DampeningBlock(BlockKey("test:dampening_override"))
        {
            Shape = Shapes.Block(),
            Dampening = 4,
            ShadeBrightness = 0.35f,
            Propagates = false,
        };
        BlockState state = block.DefaultBlockState();
        state.InitCache();
        Assert.True(state.IsSolidRender());
        Assert.Equal(4, state.GetLightDampening());
        Assert.False(state.IsLightPermeable());
        Assert.Equal(0.35f, state.GetShadeBrightness(level, pos));

        block.Shape = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5);
        BlockState partial = block.DefaultBlockState();
        partial.InitCache();
        Assert.False(partial.IsSolidRender());
        Assert.Equal(4, partial.GetLightDampening());
        Assert.True(partial.IsLightPermeable());

        var fallback = new DampeningBlock(BlockKey("test:dampening_fallback"))
        {
            Shape = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5),
            Propagates = false,
            OverrideDampening = false,
            OverrideShade = false,
            OverridePropagates = true,
        };
        BlockState fallbackState = fallback.DefaultBlockState();
        fallbackState.InitCache();
        Assert.False(fallbackState.IsSolidRender());
        Assert.False(fallbackState.PropagatesSkylightDown());
        Assert.Equal(1, fallbackState.GetLightDampening());
        Assert.True(fallbackState.IsLightPermeable());
        Assert.Equal(1.0f, fallbackState.GetShadeBrightness(level, pos));
    }

    [Fact]
    public void Fluid_boundary_empty_and_custom_state_delegate()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = new(2, 3, 4);
        Fluid empty = Fluids.EMPTY;
        FluidState emptyState = empty.DefaultFluidState();
        var custom = new TestFluid();

        Assert.Same(empty, Fluids.EMPTY);
        Assert.Same(empty, emptyState.GetType());
        Assert.Same(emptyState, empty.DefaultFluidState());
        Assert.True(empty.IsSame(empty));
        Assert.False(empty.IsSame(custom));
        Assert.False(custom.IsSame(empty));
        Assert.True(custom.IsSame(custom));
        Assert.True(emptyState.IsEmpty());
        Assert.False(emptyState.IsSource());
        Assert.False(emptyState.IsSourceOfType(empty));
        Assert.False(emptyState.IsFull());
        Assert.Equal(0, emptyState.GetAmount());
        Assert.Equal(0.0f, emptyState.GetHeight(level, pos));
        Assert.Equal(0.0f, emptyState.GetOwnHeight());
        Assert.False(emptyState.IsRandomlyTicking());
        Assert.Equal(Vec3.Zero, emptyState.GetFlow(level, pos));
        Assert.Equal(0.0f, emptyState.GetExplosionResistance());
        Assert.Same(Shapes.Empty(), emptyState.GetShape(level, pos));
        Assert.Null(emptyState.GetAABB(level, pos));
        Assert.True(emptyState.CanBeReplacedWith(level, pos, custom, Direction.Up));

        Assert.Equal(9, FluidState.AMOUNT_MAX);
        Assert.Equal(8, FluidState.AMOUNT_FULL);
        FluidState state = custom.DefaultFluidState();
        Assert.Same(custom, state.GetType());
        Assert.False(state.IsEmpty());
        Assert.True(state.IsSource());
        Assert.True(state.IsSourceOfType(custom));
        Assert.False(state.IsSourceOfType(empty));
        Assert.True(state.IsFull());
        Assert.Equal(8, state.GetAmount());
        Assert.False(state.IsSourceOfType(new TestFluid()));
        Assert.Equal(0.75f, state.GetHeight(level, pos));
        Assert.Same(state, custom.LastState);
        Assert.Same(level, custom.LastLevel);
        Assert.Equal(pos, custom.LastPos);
        Assert.Equal(0.5f, state.GetOwnHeight());
        Assert.Equal(custom.Flow, state.GetFlow(level, pos));
        Assert.Equal(3.5f, state.GetExplosionResistance());
        Assert.True(state.IsRandomlyTicking());
        Assert.Same(custom.Shape, state.GetShape(level, pos));
        Assert.True(state.CanBeReplacedWith(level, pos, empty, Direction.North));
        Assert.Same(state, custom.LastState);
        Assert.Same(level, custom.LastLevel);
        Assert.Equal(pos, custom.LastPos);
        Assert.Same(empty, custom.LastOther);
        Assert.Equal(Direction.North, custom.LastDirection);
        Assert.Equal(
            new AABB(2, 3, 4, 3, 3.75, 5),
            state.GetAABB(level, pos));
        Assert.True(custom.HeightCalls > 0);
        Assert.True(custom.OwnHeightCalls > 0);
        Assert.True(custom.SourceCalls > 0);
        Assert.True(custom.AmountCalls > 0);
        Assert.True(custom.ShapeCalls > 0);
        Assert.True(custom.FlowCalls > 0);
        Assert.True(custom.CanReplaceCalls > 0);
        Assert.True(custom.RandomTickingCalls > 0);

        custom.Amount = 7;
        Assert.False(state.IsFull());
        custom.Empty = true;
        Assert.True(state.IsEmpty());
        Assert.Null(state.GetAABB(level, pos));
        custom.Source = false;
        Assert.False(state.IsSource());
        Assert.False(state.IsSourceOfType(custom));
        custom.CanReplace = false;
        Assert.False(state.CanBeReplacedWith(level, pos, empty, Direction.North));
    }

    [Fact]
    public void Block_fluid_state_cache_and_skylight_behavior()
    {
        BlockGetter level = EmptyBlockGetter.Instance;
        BlockPos pos = BlockPos.ZERO;
        var fluid = new TestFluid
        {
            Empty = false,
            Height = 0.75f,
            Amount = FluidState.AMOUNT_FULL,
            Source = true,
            Shape = Shapes.Box(0, 0, 0, 1, 0.75, 1),
        };
        FluidState fluidState = fluid.DefaultFluidState();
        VoxelShape partialShape = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5);

        var partialBlock = new FluidProbeBlock(BlockKey("test:fluid_partial"), partialShape)
        {
            FluidState = fluidState,
        };
        BlockState partial = partialBlock.DefaultBlockState();
        Assert.Same(Fluids.EMPTY.DefaultFluidState(), partial.GetFluidState());
        Assert.Equal(0, partialBlock.FluidCalls);
        partial.InitCache();
        Assert.Equal(1, partialBlock.FluidCalls);
        Assert.Same(partial, partialBlock.LastFluidStateArgument);
        Assert.Same(fluidState, partial.GetFluidState());
        Assert.False(partial.IsSolid());
        Assert.False(partial.IsSolidRender());
        Assert.False(partial.PropagatesSkylightDown());
        Assert.Equal(1, partial.GetLightDampening());
        Assert.True(partial.IsLightPermeable());

        Assert.NotNull(partialBlock.GetStateDefinition());
        Assert.Same(partialBlock, partial.GetBlock());

        var fullBlock = new FluidProbeBlock(BlockKey("test:fluid_full_empty"), Shapes.Block());
        BlockState full = fullBlock.DefaultBlockState();
        full.InitCache();
        Assert.Same(Fluids.EMPTY.DefaultFluidState(), full.GetFluidState());
        Assert.True(full.IsSolidRender());
        Assert.False(full.PropagatesSkylightDown());
        Assert.Equal(15, full.GetLightDampening());
        Assert.False(full.IsLightPermeable());

        var partialEmptyBlock = new FluidProbeBlock(BlockKey("test:fluid_partial_empty"), partialShape);
        BlockState partialEmpty = partialEmptyBlock.DefaultBlockState();
        partialEmpty.InitCache();
        Assert.True(partialEmpty.PropagatesSkylightDown());
        Assert.False(partialEmpty.IsSolidRender());
        Assert.Equal(0, partialEmpty.GetLightDampening());
        Assert.True(partialEmpty.IsLightPermeable());

        var fullFluidBlock = new FluidProbeBlock(BlockKey("test:fluid_full_custom"), Shapes.Block())
        {
            FluidState = fluidState,
        };
        BlockState fullFluid = fullFluidBlock.DefaultBlockState();
        fullFluid.InitCache();
        Assert.True(fullFluid.IsSolidRender());
        Assert.False(fullFluid.PropagatesSkylightDown());
        Assert.Equal(15, fullFluid.GetLightDampening());
        Assert.False(fullFluid.IsLightPermeable());
        Assert.Same(fluidState, fullFluid.GetFluidState());
    }

    [Fact]
    public void EmptyBlockGetter_and_CollisionContext_defaults_match_vanilla()
    {
        BlockGetter empty = EmptyBlockGetter.Instance;
        Assert.Same(empty, EmptyBlockGetter.Instance);
        Assert.Equal(0, EmptyBlockGetter.Instance.GetMinY());
        Assert.Equal(0, EmptyBlockGetter.Instance.GetHeight());
        Assert.Same(
            Fluids.EMPTY.DefaultFluidState(),
            empty.GetFluidState(BlockPos.ZERO));
        Assert.Same(
            Fluids.EMPTY.DefaultFluidState(),
            empty.GetFluidState(new BlockPos(12, -4, 7)));

        CollisionContext noFluid = CollisionContext.Empty();
        CollisionContext withFluid = CollisionContext.EmptyWithFluidCollisions();
        Assert.Same(noFluid, CollisionContext.Empty());
        Assert.Same(withFluid, CollisionContext.EmptyWithFluidCollisions());
        Assert.NotSame(noFluid, withFluid);
        foreach (CollisionContext context in new[] { noFluid, withFluid })
        {
            Assert.False(context.IsDescending());
            Assert.False(context.IsPlacement());
            Assert.True(context.IsAbove(Shapes.Block(), BlockPos.ZERO, true));
            Assert.False(context.IsAbove(Shapes.Block(), BlockPos.ZERO, false));
        }

        Assert.False(noFluid.AlwaysCollideWithFluid());
        Assert.True(withFluid.AlwaysCollideWithFluid());
    }
}
