namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Port of the Java 26.3 <c>NonOverlappingMerger</c>.
/// </summary>
public sealed class NonOverlappingMerger : DoubleList, IndexMerger
{
    private readonly DoubleList _lower;
    private readonly DoubleList _upper;
    private readonly bool _swap;

    internal NonOverlappingMerger(DoubleList lower, DoubleList upper, bool swap)
    {
        ArgumentNullException.ThrowIfNull(lower);
        ArgumentNullException.ThrowIfNull(upper);
        _lower = lower;
        _upper = upper;
        _swap = swap;
    }

    public override int Size => _lower.Size + _upper.Size;

    public bool ForMergedIndexes(IndexMerger.IndexConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        return _swap
            ? ForNonSwappedIndexes((firstIndex, secondIndex, resultIndex) =>
                consumer(secondIndex, firstIndex, resultIndex))
            : ForNonSwappedIndexes(consumer);
    }

    private bool ForNonSwappedIndexes(IndexMerger.IndexConsumer consumer)
    {
        int lowerSize = _lower.Size;
        for (int i = 0; i < lowerSize; i++)
        {
            if (!consumer(i, -1, i))
            {
                return false;
            }
        }

        int upperSize = _upper.Size - 1;
        for (int i = 0; i < upperSize; i++)
        {
            if (!consumer(lowerSize - 1, i, lowerSize + i))
            {
                return false;
            }
        }

        return true;
    }

    public override double GetDouble(int index) =>
        index < _lower.Size
            ? _lower.GetDouble(index)
            : _upper.GetDouble(index - _lower.Size);

    public DoubleList GetList() => this;
}
