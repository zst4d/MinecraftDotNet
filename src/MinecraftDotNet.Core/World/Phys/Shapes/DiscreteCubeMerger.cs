namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Port of the Java 26.3 <c>DiscreteCubeMerger</c>.
/// </summary>
public sealed class DiscreteCubeMerger : IndexMerger
{
    private readonly CubePointRange _result;
    private readonly int _firstDiv;
    private readonly int _secondDiv;

    internal DiscreteCubeMerger(int firstSize, int secondSize)
    {
        _result = new CubePointRange(unchecked((int)Shapes.Lcm(firstSize, secondSize)));
        int gcd = Shapes.Gcd(firstSize, secondSize);
        _firstDiv = firstSize / gcd;
        _secondDiv = secondSize / gcd;
    }

    public bool ForMergedIndexes(IndexMerger.IndexConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        int size = _result.Size - 1;
        for (int i = 0; i < size; i++)
        {
            if (!consumer(i / _secondDiv, i / _firstDiv, i))
            {
                return false;
            }
        }

        return true;
    }

    public int Size => _result.Size;

    public DoubleList GetList() => _result;
}
