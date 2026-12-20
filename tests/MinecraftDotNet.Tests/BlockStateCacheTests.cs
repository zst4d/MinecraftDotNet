using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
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
        Assert.Equal(PushReaction.PushPull, state.GetPistonPushReaction());
        Assert.False(state.HasOffsetFunction());

        state.InitCache();
        Assert.False(state.IsRandomlyTicking());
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
}
