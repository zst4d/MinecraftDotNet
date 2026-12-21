using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Flag;
using MinecraftDotNet.World.Item;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using MinecraftDotNet.World.Level.Material;
using MinecraftDotNet.World.Phys;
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
}
