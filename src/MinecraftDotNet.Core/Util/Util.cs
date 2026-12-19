namespace MinecraftDotNet.Util;

/// <summary>
/// Shared collection helpers.
/// Partial port of the Java 26.3 <c>net.minecraft.util.Util</c>: only the
/// random-pick and shuffle helpers (<c>getRandom</c>, <c>shuffledCopy</c>,
/// <c>shuffle</c>) used by the ported types so far.
/// </summary>
public static class Util
{
    public static T GetRandom<T>(T[] array, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(array);
        ArgumentNullException.ThrowIfNull(random);
        return array[random.NextInt(array.Length)];
    }

    public static T GetRandom<T>(IReadOnlyList<T> list, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(random);
        return list[random.NextInt(list.Count)];
    }

    /// <summary>Java <c>Util.getRandomSafe</c>: returns <c>null</c> for an empty list.</summary>
    public static T? GetRandomSafe<T>(IReadOnlyList<T> list, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(random);
        return list.Count == 0 ? default : GetRandom(list, random);
    }

    public static List<T> ShuffledCopy<T>(T[] array, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(array);
        var copy = new List<T>(array);
        Shuffle(copy, random);
        return copy;
    }

    public static void Shuffle<T>(List<T> list, RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(random);
        for (int i = list.Count; i > 1; i--)
        {
            int swapTo = random.NextInt(i);
            (list[i - 1], list[swapTo]) = (list[swapTo], list[i - 1]);
        }
    }

    /// <summary>
    /// Java <c>Util.createIndexLookup</c>: returns the index of a value in the list,
    /// or -1 when it is not in the list. Lists shorter than 8 use a linear search
    /// and return the first match. Larger lists use a dictionary, so a duplicate
    /// value resolves to its last index.
    /// </summary>
    public static Func<T, int> CreateIndexLookup<T>(IReadOnlyList<T> values)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(values);
        int size = values.Count;
        if (size < 8)
        {
            return value =>
            {
                var comparer = EqualityComparer<T>.Default;
                for (int i = 0; i < size; i++)
                {
                    if (comparer.Equals(values[i], value))
                    {
                        return i;
                    }
                }

                return -1;
            };
        }

        var lookup = new Dictionary<T, int>(size);
        for (int i = 0; i < size; i++)
        {
            lookup[values[i]] = i;
        }

        return value => lookup.TryGetValue(value, out int index) ? index : -1;
    }
}
