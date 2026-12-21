using MinecraftDotNet.World.Level.Block.State.Properties;

namespace MinecraftDotNet.World.Level.Block.State.Predicate;

/// <summary>
/// Tests a <see cref="BlockState"/> against a block and optional property values.
/// Port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.predicate.BlockStatePredicate</c>.
/// </summary>
public class BlockStatePredicate
{
    public static readonly Func<BlockState?, bool> ANY = static _ => true;

    private readonly StateDefinition<Block, BlockState> _definition;
    private readonly Dictionary<Property, Func<BlockState, bool>> _properties = new();

    private BlockStatePredicate(StateDefinition<Block, BlockState> definition)
    {
        _definition = definition;
    }

    public static BlockStatePredicate ForBlock(Block block)
    {
        ArgumentNullException.ThrowIfNull(block);
        return new BlockStatePredicate(block.GetStateDefinition());
    }

    public bool Test(BlockState? input)
    {
        if (input is not null && input.GetBlock().Equals(_definition.GetOwner()))
        {
            if (_properties.Count == 0)
            {
                return true;
            }

            foreach (KeyValuePair<Property, Func<BlockState, bool>> entry in _properties)
            {
                if (!entry.Value(input))
                {
                    return false;
                }
            }

            return true;
        }

        return false;
    }

    protected virtual bool Applies<T>(BlockState input, Property<T> key, Func<object, bool> predicate)
        where T : notnull
    {
        T value = input.GetValue(key);
        return predicate(value);
    }

    public BlockStatePredicate Where<V>(Property<V> property, Func<object, bool> predicate)
        where V : notnull
    {
        ArgumentNullException.ThrowIfNull(property);
        ArgumentNullException.ThrowIfNull(predicate);
        if (!_definition.GetProperties().Contains(property))
        {
            throw new ArgumentException(_definition + " cannot support property " + property);
        }

        _properties[property] = input => Applies(input, property, predicate);
        return this;
    }
}
