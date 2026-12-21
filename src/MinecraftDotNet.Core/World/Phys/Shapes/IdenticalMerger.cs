namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Port of the Java 26.3 <c>IdenticalMerger</c>.
/// </summary>
public sealed class IdenticalMerger : IndexMerger
{
    private readonly DoubleList _coords;

    public IdenticalMerger(DoubleList coords)
    {
        ArgumentNullException.ThrowIfNull(coords);
        _coords = coords;
    }

    public bool ForMergedIndexes(IndexMerger.IndexConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        int size = _coords.Size - 1;
        for (int i = 0; i < size; i++)
        {
            if (!consumer(i, i, i))
            {
                return false;
            }
        }

        return true;
    }

    public int Size => _coords.Size;

    public DoubleList GetList() => _coords;
}
