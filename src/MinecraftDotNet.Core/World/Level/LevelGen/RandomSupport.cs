using System.Threading;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// Internal seed support used by <see cref="MinecraftDotNet.Util.RandomSource"/> factories.
/// </summary>
internal static class RandomSupport
{
    private static long _seedUniquifier = 8682522807148012L;

    public static long GenerateUniqueSeed()
    {
        long current = Volatile.Read(ref _seedUniquifier);
        long next;
        while (true)
        {
            next = unchecked(current * 1181783497276652981L);
            if (Interlocked.CompareExchange(ref _seedUniquifier, next, current) == current)
            {
                break;
            }

            current = Volatile.Read(ref _seedUniquifier);
        }

        return next ^ DateTime.UtcNow.Ticks;
    }
}
