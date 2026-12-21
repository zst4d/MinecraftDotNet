namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Port of the Java 26.3 <c>IndirectMerger</c>.
/// </summary>
public sealed class IndirectMerger : IndexMerger
{
    private static readonly DoubleList Empty = new DoubleArrayList(new[] { 0.0 });
    private readonly double[] _result;
    private readonly int[] _firstIndices;
    private readonly int[] _secondIndices;
    private readonly int _resultLength;

    public IndirectMerger(DoubleList first, DoubleList second, bool firstOnlyMatters, bool secondOnlyMatters)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        double lastValue = double.NaN;
        int firstSize = first.Size;
        int secondSize = second.Size;
        int capacity = firstSize + secondSize;
        _result = new double[capacity];
        _firstIndices = new int[capacity];
        _secondIndices = new int[capacity];
        bool canSkipFirst = !firstOnlyMatters;
        bool canSkipSecond = !secondOnlyMatters;
        int resultIndex = 0;
        int firstIndex = 0;
        int secondIndex = 0;

        while (true)
        {
            bool ranOutOfFirst = firstIndex >= firstSize;
            bool ranOutOfSecond = secondIndex >= secondSize;
            if (ranOutOfFirst && ranOutOfSecond)
            {
                _resultLength = Math.Max(1, resultIndex);
                return;
            }

            bool choseFirst = !ranOutOfFirst
                && (ranOutOfSecond || first.GetDouble(firstIndex) < second.GetDouble(secondIndex) + 1.0E-7);
            if (choseFirst)
            {
                firstIndex++;
                if (canSkipFirst && (secondIndex == 0 || ranOutOfSecond))
                {
                    continue;
                }
            }
            else
            {
                secondIndex++;
                if (canSkipSecond && (firstIndex == 0 || ranOutOfFirst))
                {
                    continue;
                }
            }

            int currentFirstIndex = firstIndex - 1;
            int currentSecondIndex = secondIndex - 1;
            double nextValue = choseFirst
                ? first.GetDouble(currentFirstIndex)
                : second.GetDouble(currentSecondIndex);
            if (!(lastValue >= nextValue - 1.0E-7))
            {
                _firstIndices[resultIndex] = currentFirstIndex;
                _secondIndices[resultIndex] = currentSecondIndex;
                _result[resultIndex] = nextValue;
                resultIndex++;
                lastValue = nextValue;
            }
            else
            {
                _firstIndices[resultIndex - 1] = currentFirstIndex;
                _secondIndices[resultIndex - 1] = currentSecondIndex;
            }
        }
    }

    public bool ForMergedIndexes(IndexMerger.IndexConsumer consumer)
    {
        ArgumentNullException.ThrowIfNull(consumer);
        int length = _resultLength - 1;
        for (int i = 0; i < length; i++)
        {
            if (!consumer(_firstIndices[i], _secondIndices[i], i))
            {
                return false;
            }
        }

        return true;
    }

    public int Size => _resultLength;

    public DoubleList GetList() =>
        _resultLength <= 1 ? Empty : DoubleArrayList.Wrap(_result, _resultLength);
}
