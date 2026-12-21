namespace MinecraftDotNet.Util;

/// <summary>
/// Integer-id lookup helpers. Partial port of the Java 26.3
/// <c>net.minecraft.util.ByIdMap</c>.
/// </summary>
/// <remarks>
/// Ported: <see cref="Continuous{T}(Func{T, int}, T[], OutOfBoundsStrategy)"/>
/// and <see cref="OutOfBoundsStrategy"/>. <c>sparse</c> is deferred until a
/// caller needs it.
/// </remarks>
public static class ByIdMap
{
    /// <summary>Java <c>ByIdMap.OutOfBoundsStrategy</c>.</summary>
    public enum OutOfBoundsStrategy
    {
        Zero,
        Wrap,
        Clamp,
    }

    /// <summary>
    /// Java <c>ByIdMap.continuous</c>: ids must form a complete contiguous range
    /// starting at 0. Out-of-bounds lookups follow <paramref name="strategy"/>.
    /// </summary>
    public static Func<int, T> Continuous<T>(
        Func<T, int> idGetter,
        T[] values,
        OutOfBoundsStrategy strategy)
    {
        ArgumentNullException.ThrowIfNull(idGetter);
        ArgumentNullException.ThrowIfNull(values);
        T[] sortedValues = CreateSortedArray(idGetter, values);
        int length = sortedValues.Length;

        return strategy switch
        {
            OutOfBoundsStrategy.Zero => CreateZeroLookup(sortedValues),
            OutOfBoundsStrategy.Wrap => id =>
            {
                int index = id % length;
                if (index < 0)
                {
                    index += length;
                }

                return sortedValues[index];
            },
            OutOfBoundsStrategy.Clamp => id =>
                sortedValues[id < 0 ? 0 : id >= length ? length - 1 : id],
            _ => throw new ArgumentOutOfRangeException(nameof(strategy), strategy, null),
        };
    }

    private static Func<int, T> CreateZeroLookup<T>(T[] sortedValues)
    {
        T zeroValue = sortedValues[0];
        int length = sortedValues.Length;
        return id => id >= 0 && id < length ? sortedValues[id] : zeroValue;
    }

    private static T[] CreateSortedArray<T>(Func<T, int> idGetter, T[] values)
    {
        int length = values.Length;
        if (length == 0)
        {
            throw new ArgumentException("Empty value list");
        }

        T[] result = new T[length];
        bool[] assigned = new bool[length];

        foreach (T value in values)
        {
            int id = idGetter(value);
            if (id < 0 || id >= length)
            {
                throw new ArgumentException(
                    "Values are not continous, found index " + id + " for value " + value);
            }

            if (assigned[id])
            {
                throw new ArgumentException(
                    "Duplicate entry on id " + id + ": current=" + value + ", previous=" + result[id]);
            }

            result[id] = value;
            assigned[id] = true;
        }

        for (int i = 0; i < length; i++)
        {
            if (!assigned[i])
            {
                throw new ArgumentException("Missing value at index: " + i);
            }
        }

        return result;
    }
}
