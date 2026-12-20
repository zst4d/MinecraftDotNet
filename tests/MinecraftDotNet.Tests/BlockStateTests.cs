using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Tags;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;
using MirrorType = MinecraftDotNet.World.Level.Block.Mirror;

namespace MinecraftDotNet.Tests;

public class BlockStateTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    private static readonly BooleanProperty Lit = BooleanProperty.Create("lit");
    private static readonly IntegerProperty Level = IntegerProperty.Create("level", 1, 2);

    private static readonly ResourceKey<Block> RichKey = BlockKey("test:rich_block");
    private static readonly ResourceKey<Block> LitOnlyKey = BlockKey("test:lit_only");
    private static readonly ResourceKey<Block> EmptyKey = BlockKey("test:empty");
    private static readonly ResourceKey<Block> OverrideKey = BlockKey("test:override");

    private static readonly TagKey<Block> LitTag =
        TagKey.Create(Registries.Block, Identifier.Parse("test:lit_blocks"));
    private static readonly TagKey<Block> EmptyTag =
        TagKey.Create(Registries.Block, Identifier.Parse("test:empty_blocks"));

    private static ResourceKey<Block> BlockKey(string location) =>
        ResourceKey.Create(Registries.Block, Identifier.Parse(location));

    private static MappedRegistry<Block> CreateRegistry(params (ResourceKey<Block> Key, Block Value)[] entries)
    {
        var registry = new MappedRegistry<Block>(Registries.Block, Lifecycle.Stable);
        foreach ((ResourceKey<Block> key, Block value) in entries)
        {
            registry.Register(key, value);
        }

        return (MappedRegistry<Block>)registry.Freeze();
    }

    private sealed class RichBlock : Block
    {
        public RichBlock(ResourceKey<Block> id) : base(id)
        {
        }

        // Added out of name order to check the definition sort: level, lit.
        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit, Level);
    }

    private sealed class LitOnlyBlock : Block
    {
        public LitOnlyBlock(ResourceKey<Block> id) : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit);
    }

    private sealed class EmptyBlock : Block
    {
        public EmptyBlock(ResourceKey<Block> id) : base(id)
        {
        }
    }

    private sealed class OverrideBlock : Block
    {
        public OverrideBlock(ResourceKey<Block> id) : base(id)
        {
            RegisterDefaultState(DefaultBlockState().SetValue(Lit, false));
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit, Level);
    }

    private sealed class RotatingBlock : Block
    {
        public RotatingBlock(ResourceKey<Block> id) : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit, Level);

        protected override BlockState Rotate(BlockState state, Rotation rotation) =>
            rotation == Rotation.Clockwise90 ? state.SetValue(Lit, !state.GetValue(Lit)) : state;

        protected override BlockState Mirror(BlockState state, Mirror mirror) =>
            mirror == MirrorType.LeftRight ? state.SetValue(Level, 2) : state;
    }

    private sealed class SignalingBlock : Block
    {
        public SignalingBlock(ResourceKey<Block> id) : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit);

        protected override bool IsSignalSource(BlockState state) => state.GetValue(Lit);

        protected override bool HasAnalogOutputSignal(BlockState state) => !state.GetValue(Lit);
    }

    private sealed class HiddenWhenUnlitBlock : Block
    {
        public HiddenWhenUnlitBlock(ResourceKey<Block> id) : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(Lit);

        protected override RenderShape GetRenderShape(BlockState state) =>
            state.GetValue(Lit) ? RenderShape.Model : RenderShape.Invisible;
    }

    [Fact]
    public void Block_builds_state_definition_and_default_state()
    {
        var block = new RichBlock(RichKey);
        StateDefinition<Block, BlockState> definition = block.GetStateDefinition();
        BlockState defaultState = block.DefaultBlockState();

        Assert.Same(block, definition.GetOwner());
        Assert.Equal(
            new[] { "level", "lit" },
            definition.GetProperties().Select(property => property.GetName()).ToArray());
        Assert.Equal(4, definition.GetPossibleStates().Count);
        Assert.Same(definition.Any(), defaultState);
        Assert.Same(block, defaultState.GetBlock());
        Assert.True(defaultState.Is(block));
        Assert.False(defaultState.Is(new EmptyBlock(EmptyKey)));
        Assert.Equal("Block{test:rich_block}[level=1,lit=true]", defaultState.ToString());
        Assert.Equal(1, defaultState.GetValue(Level));
        Assert.True(defaultState.GetValue(Lit));

        BlockState other = defaultState.SetValue(Level, 2);
        Assert.True(defaultState.Equals(defaultState));
        Assert.False(defaultState.Equals(other));
        Assert.NotEqual(defaultState, other);

        var singleton = new EmptyBlock(EmptyKey);
        Assert.True(singleton.GetStateDefinition().IsSingletonState());
        Assert.True(singleton.DefaultBlockState().IsSingletonState());
        Assert.Equal("Block{test:empty}", singleton.DefaultBlockState().ToString());
    }

    [Fact]
    public void Block_can_override_default_state_after_definition_creation()
    {
        var block = new OverrideBlock(OverrideKey);
        Assert.Equal("Block{test:override}[level=1,lit=false]", block.DefaultBlockState().ToString());

        MappedRegistry<Block> registry = CreateRegistry((OverrideKey, block));
        Serialization.Codec<BlockState> codec = BlockState.CodecFor(registry);

        Assert.Equal(
            StringTag.ValueOf("test:override"),
            codec.EncodeStart(Ops, block.DefaultBlockState()).GetOrThrow());
        Assert.Same(
            block.DefaultBlockState(),
            codec.Parse(Ops, StringTag.ValueOf("test:override")).GetOrThrow());
    }

    [Fact]
    public void BlockState_codec_encodes_default_as_block_name_and_non_default_as_map()
    {
        var block = new RichBlock(RichKey);
        MappedRegistry<Block> registry = CreateRegistry((RichKey, block));
        Serialization.Codec<BlockState> codec = BlockState.CodecFor(registry);
        BlockState defaultState = block.DefaultBlockState();
        BlockState state = defaultState.SetValue(Level, 2).SetValue(Lit, false);

        Tag defaultEncoded = codec.EncodeStart(Ops, defaultState).GetOrThrow();
        Assert.Equal(StringTag.ValueOf("test:rich_block"), defaultEncoded);
        Assert.Same(defaultState, codec.Parse(Ops, defaultEncoded).GetOrThrow());

        Tag encoded = codec.EncodeStart(Ops, state).GetOrThrow();
        var expected = new CompoundTag();
        expected.PutString("id", "test:rich_block");
        var expectedProperties = new CompoundTag();
        expectedProperties.PutString("level", "2");
        expectedProperties.PutString("lit", "false");
        expected.Put("properties", expectedProperties);
        Assert.Equal(expected, encoded);

        var encodedCompound = Assert.IsType<CompoundTag>(encoded);
        Assert.Equal(
            new[] { "properties", "id" },
            encodedCompound.EntrySet().Select(entry => entry.Key).ToArray());
        Assert.Equal(
            new[] { "lit", "level" },
            encodedCompound.GetCompoundOrEmpty("properties").EntrySet().Select(entry => entry.Key).ToArray());

        Assert.Same(state, codec.Parse(Ops, encoded).GetOrThrow());

        var mapDefault = new CompoundTag();
        mapDefault.PutString("id", "test:rich_block");
        mapDefault.Put("properties", new CompoundTag());
        Assert.Same(defaultState, codec.Parse(Ops, mapDefault).GetOrThrow());

        var missingProperties = new CompoundTag();
        missingProperties.PutString("id", "test:rich_block");
        Assert.Same(defaultState, codec.Parse(Ops, missingProperties).GetOrThrow());
    }

    [Fact]
    public void BlockState_full_codec_encodes_properties_and_is_stable()
    {
        var block = new RichBlock(RichKey);
        var singleton = new EmptyBlock(EmptyKey);
        MappedRegistry<Block> registry = CreateRegistry((RichKey, block), (EmptyKey, singleton));
        Serialization.Codec<BlockState> fullCodec = BlockState.FullCodecFor(registry);
        BlockState defaultState = block.DefaultBlockState();
        BlockState state = defaultState.SetValue(Level, 2).SetValue(Lit, false);

        Tag encoded = fullCodec.EncodeStart(Ops, state).GetOrThrow();
        var expected = new CompoundTag();
        expected.PutString("id", "test:rich_block");
        var expectedProperties = new CompoundTag();
        expectedProperties.PutString("level", "2");
        expectedProperties.PutString("lit", "false");
        expected.Put("properties", expectedProperties);
        Assert.Equal(expected, encoded);

        DataResult<BlockState> parsed = fullCodec.Parse(Ops, encoded);
        Assert.Same(state, parsed.GetOrThrow());
        Assert.Same(Lifecycle.Stable, parsed.Lifecycle);
        Assert.Same(Lifecycle.Stable, fullCodec.EncodeStart(Ops, state).Lifecycle);

        Tag encodedDefault = fullCodec.EncodeStart(Ops, defaultState).GetOrThrow();
        var expectedDefault = new CompoundTag();
        expectedDefault.PutString("id", "test:rich_block");
        var expectedDefaultProperties = new CompoundTag();
        expectedDefaultProperties.PutString("level", "1");
        expectedDefaultProperties.PutString("lit", "true");
        expectedDefault.Put("properties", expectedDefaultProperties);
        Assert.Equal(expectedDefault, encodedDefault);

        Tag encodedSingleton = fullCodec.EncodeStart(Ops, singleton.DefaultBlockState()).GetOrThrow();
        var expectedSingleton = new CompoundTag();
        expectedSingleton.PutString("id", "test:empty");
        Assert.Equal(expectedSingleton, encodedSingleton);
        Assert.Same(
            singleton.DefaultBlockState(),
            fullCodec.Parse(Ops, encodedSingleton).GetOrThrow());
    }

    [Fact]
    public void BlockState_default_rotate_and_mirror_return_same_state()
    {
        var block = new EmptyBlock(EmptyKey);
        BlockState state = block.DefaultBlockState();

        Assert.Same(state, state.Rotate(Rotation.Clockwise90));
        Assert.Same(state, state.Rotate(Rotation.CounterClockwise90));
        Assert.Same(state, state.Mirror(Mirror.LeftRight));
        Assert.Same(state, state.Mirror(Mirror.FrontBack));
    }

    [Fact]
    public void BlockState_rotate_and_mirror_delegate_to_block_hooks()
    {
        var block = new RotatingBlock(BlockKey("test:rotating_block"));
        BlockState state = block.DefaultBlockState();

        BlockState rotated = state.Rotate(Rotation.Clockwise90);
        Assert.NotSame(state, rotated);
        Assert.False(rotated.GetValue(Lit));
        Assert.Equal(1, rotated.GetValue(Level));
        Assert.Same(state, state.Rotate(Rotation.Clockwise180));

        BlockState mirrored = state.Mirror(Mirror.LeftRight);
        Assert.NotSame(state, mirrored);
        Assert.True(mirrored.GetValue(Lit));
        Assert.Equal(2, mirrored.GetValue(Level));
        Assert.Same(state, state.Mirror(Mirror.FrontBack));
    }

    [Fact]
    public void BlockState_signal_hooks_default_to_false()
    {
        var block = new EmptyBlock(EmptyKey);
        BlockState state = block.DefaultBlockState();

        Assert.False(state.IsSignalSource());
        Assert.False(state.HasAnalogOutputSignal());
    }

    [Fact]
    public void BlockState_signal_hooks_delegate_to_block_overrides()
    {
        var block = new SignalingBlock(BlockKey("test:signaling_block"));
        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        Assert.True(litState.IsSignalSource());
        Assert.False(unlitState.IsSignalSource());
        Assert.False(litState.HasAnalogOutputSignal());
        Assert.True(unlitState.HasAnalogOutputSignal());
    }

    [Fact]
    public void BlockState_render_shape_defaults_to_model()
    {
        var block = new EmptyBlock(EmptyKey);
        BlockState state = block.DefaultBlockState();

        Assert.Equal(RenderShape.Model, state.GetRenderShape());
        Assert.Equal(
            new[] { RenderShape.Invisible, RenderShape.Model },
            Enum.GetValues<RenderShape>());
    }

    [Fact]
    public void BlockState_render_shape_delegates_to_block_override()
    {
        var block = new HiddenWhenUnlitBlock(BlockKey("test:hidden_when_unlit_block"));
        BlockState litState = block.DefaultBlockState();
        BlockState unlitState = litState.SetValue(Lit, false);

        Assert.Equal(RenderShape.Model, litState.GetRenderShape());
        Assert.Equal(RenderShape.Invisible, unlitState.GetRenderShape());
    }

    [Fact]
    public void BlockState_typed_predicates_use_registered_holder_and_bound_tags()
    {
        var block = new RichBlock(RichKey);
        var other = new EmptyBlock(EmptyKey);
        var registry = new MappedRegistry<Block>(Registries.Block, Lifecycle.Stable);
        Holder<Block>.Reference holder = registry.Register(RichKey, block);
        Holder<Block>.Reference otherHolder = registry.Register(EmptyKey, other);
        registry.BindTags(new Dictionary<TagKey<Block>, List<Holder<Block>>>
        {
            [LitTag] = [holder],
            [EmptyTag] = [otherHolder],
        });
        registry.Freeze();

        BlockState state = block.DefaultBlockState();

        Assert.Same(holder, block.BuiltInRegistryHolder());
        Assert.Same(holder, state.TypeHolder());
        Assert.Equal(new[] { LitTag }, holder.Tags());
        Assert.True(state.Is(block));
        Assert.False(state.Is(other));
        Assert.True(state.Is(holder));
        Assert.False(state.Is(otherHolder));
        Assert.False(state.Is(Holder.Direct<Block>(block)));
        Assert.True(state.Is(RichKey));
        Assert.False(state.Is(EmptyKey));
        Assert.True(state.Is(LitTag));
        Assert.False(state.Is(EmptyTag));
        Assert.True(state.Is(HolderSet.Direct(holder)));
        Assert.False(state.Is(HolderSet.Direct(otherHolder)));
        Assert.True(state.Is(Assert.IsType<HolderSet<Block>.Named>(registry.Get(LitTag))));
        Assert.False(state.Is(Assert.IsType<HolderSet<Block>.Named>(registry.Get(EmptyTag))));
    }

    [Fact]
    public void BlockState_typed_predicates_use_stand_in_holder_until_registration()
    {
        var block = new RichBlock(RichKey);
        BlockState state = block.DefaultBlockState();
        Holder<Block>.Reference standIn = block.BuiltInRegistryHolder();

        Assert.Same(standIn, state.TypeHolder());
        Assert.Same(block, standIn.Value());
        Assert.Same(RichKey, standIn.Key());
        Assert.True(state.Is(block));
        Assert.True(state.Is(standIn));
        Assert.False(state.Is(Holder.Direct<Block>(block)));
        Assert.True(state.Is(RichKey));
        Assert.False(state.Is(EmptyKey));
        Assert.True(state.Is(HolderSet.Direct(standIn)));
        Assert.Equal(
            "Tags not bound",
            Assert.Throws<InvalidOperationException>(() => state.Is(LitTag)).Message);

        var registry = new MappedRegistry<Block>(Registries.Block, Lifecycle.Stable);
        Holder<Block>.Reference registered = registry.Register(RichKey, block);
        Assert.Same(registered, state.TypeHolder());
        Assert.True(registered.IsBound());
        Assert.Same(block, registered.Value());
        Assert.True(state.Is(block));
        Assert.True(state.Is(registered));
        Assert.True(state.Is(RichKey));
        registry.BindTags(new Dictionary<TagKey<Block>, List<Holder<Block>>>
        {
            [LitTag] = [registered],
        });
        Assert.Equal(
            "Tags not bound",
            Assert.Throws<InvalidOperationException>(() => state.Is(LitTag)).Message);
        registry.Freeze();
        Assert.True(state.Is(LitTag));
        Assert.False(state.Is(EmptyTag));
    }

    [Fact]
    public void BlockState_withPropertiesOf_copies_only_shared_properties()
    {
        var rich = new RichBlock(RichKey);
        var litOnly = new LitOnlyBlock(LitOnlyKey);
        BlockState richState = rich.DefaultBlockState().SetValue(Level, 2).SetValue(Lit, false);
        BlockState copied = litOnly.DefaultBlockState().WithPropertiesOf(richState);

        Assert.Same(litOnly, copied.GetBlock());
        Assert.False(copied.GetValue(Lit));
        Assert.False(copied.HasProperty(Level));
        Assert.Same(litOnly.DefaultBlockState().SetValue(Lit, false), copied);

        Assert.Same(
            litOnly.DefaultBlockState(),
            litOnly.DefaultBlockState().WithPropertiesOf(rich.DefaultBlockState()));
        Assert.Same(copied, litOnly.WithPropertiesOf(richState));

        Assert.Same(copied, BlockState.CopyProperty(richState, litOnly.DefaultBlockState(), Lit));

        BooleanProperty equalLit = BooleanProperty.Create("lit");
        Assert.Equal(Lit, equalLit);
        Assert.Throws<ArgumentException>(
            () => BlockState.CopyProperty(richState, litOnly.DefaultBlockState(), equalLit));
    }

    [Fact]
    public void BlockState_codec_reports_unknown_block_names()
    {
        var block = new RichBlock(RichKey);
        MappedRegistry<Block> registry = CreateRegistry((RichKey, block));

        Assert.NotNull(BlockState.Codec);
        Assert.NotNull(BlockState.FullCodec);

        DataResult<BlockState> unknown = BlockState.CodecFor(registry)
            .Parse(Ops, StringTag.ValueOf("test:missing"));
        Assert.False(unknown.IsSuccess);
        Assert.Equal(
            "Unknown registry key in ResourceKey[minecraft:root / minecraft:block]: test:missing; "
            + "Not a map: \"test:missing\"",
            unknown.ErrorMessage);

        DataResult<BlockState> notAMap = BlockState.FullCodecFor(registry)
            .Parse(Ops, StringTag.ValueOf("test:rich_block"));
        Assert.False(notAMap.IsSuccess);
        Assert.Equal("Not a map: \"test:rich_block\"", notAMap.ErrorMessage);
    }
}
