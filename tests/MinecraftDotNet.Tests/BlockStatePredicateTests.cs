using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Level.Block.State.Predicate;
using MinecraftDotNet.World.Level.Block.State.Properties;
using Xunit;

namespace MinecraftDotNet.Tests;

public class BlockStatePredicateTests
{
    private static ResourceKey<Block> BlockKey(string location) =>
        ResourceKey.Create(Registries.Block, Identifier.Parse(location));

    private sealed class PredicateBlock : Block
    {
        public PredicateBlock(ResourceKey<Block> id) : base(id)
        {
        }

        protected override void CreateBlockStateDefinition(StateDefinition<Block, BlockState>.Builder builder) =>
            builder.Add(BlockStateProperties.LIT, BlockStateProperties.FACING);
    }

    [Fact]
    public void ForBlock_checks_non_null_block_identity_and_empty_properties()
    {
        var block = new PredicateBlock(BlockKey("test:predicate_block"));
        var other = new PredicateBlock(BlockKey("test:other_predicate_block"));

        Assert.True(BlockStatePredicate.ANY(null));
        Assert.True(BlockStatePredicate.ANY(block.DefaultBlockState()));

        BlockStatePredicate predicate = BlockStatePredicate.ForBlock(block);
        Assert.False(predicate.Test(null));
        Assert.True(predicate.Test(block.DefaultBlockState()));
        Assert.False(predicate.Test(other.DefaultBlockState()));

        BlockState lit = block.DefaultBlockState().SetValue(BlockStateProperties.LIT, true);
        Assert.True(predicate.Test(lit));
    }

    [Fact]
    public void Where_filters_properties_and_combines_multiple_conditions()
    {
        var block = new PredicateBlock(BlockKey("test:predicate_where"));
        BlockState baseState = block.DefaultBlockState();

        BlockStatePredicate predicate = BlockStatePredicate.ForBlock(block);
        Assert.Same(predicate, predicate.Where(BlockStateProperties.LIT, static value => (bool)value));

        Assert.True(predicate.Test(baseState.SetValue(BlockStateProperties.LIT, true)));
        Assert.False(predicate.Test(baseState.SetValue(BlockStateProperties.LIT, false)));

        predicate.Where(BlockStateProperties.FACING, static value => ReferenceEquals(value, Direction.North));
        Assert.True(predicate.Test(baseState
            .SetValue(BlockStateProperties.LIT, true)
            .SetValue(BlockStateProperties.FACING, Direction.North)));
        Assert.False(predicate.Test(baseState
            .SetValue(BlockStateProperties.LIT, true)
            .SetValue(BlockStateProperties.FACING, Direction.South)));
        Assert.False(predicate.Test(baseState
            .SetValue(BlockStateProperties.LIT, false)
            .SetValue(BlockStateProperties.FACING, Direction.North)));

        // Property equality is class + name, so an equal property is accepted (as Java List.contains).
        Assert.Same(
            predicate,
            predicate.Where(BooleanProperty.Create("lit"), static value => (bool)value));
    }

    [Fact]
    public void Where_rejects_property_not_supported_by_block()
    {
        var block = new PredicateBlock(BlockKey("test:predicate_reject"));
        BooleanProperty unsupported = BooleanProperty.Create("unsupported");
        BlockStatePredicate predicate = BlockStatePredicate.ForBlock(block);

        ArgumentException error = Assert.Throws<ArgumentException>(
            () => predicate.Where(unsupported, static _ => true));
        Assert.Equal(
            block.GetStateDefinition() + " cannot support property " + unsupported,
            error.Message);

        IntegerProperty sameNameDifferentType = IntegerProperty.Create("lit", 0, 1);
        Assert.Throws<ArgumentException>(
            () => predicate.Where(sameNameDifferentType, static _ => true));
    }
}
