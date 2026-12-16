using System.Threading;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// Legacy random source that retries updates instead of rejecting concurrent access.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.ThreadSafeLegacyRandomSource</c>.
/// </summary>
public sealed class ThreadSafeLegacyRandomSource : BitRandomSource
{
    private const long ModulusMask = 281474976710655L;
    private const long Multiplier = 25214903917L;
    private const long Increment = 11L;

    private long _seed;
    private readonly MarsagliaPolarGaussian _gaussianSource;

    public ThreadSafeLegacyRandomSource(long seed)
    {
        _gaussianSource = new MarsagliaPolarGaussian(this);
        SetSeed(seed);
    }

    public RandomSource Fork() => new ThreadSafeLegacyRandomSource(((RandomSource)this).NextLong());

    public PositionalRandomFactory ForkPositional() =>
        new LegacyRandomSource.LegacyPositionalRandomFactory(((RandomSource)this).NextLong());

    public void SetSeed(long seed)
    {
        Volatile.Write(ref _seed, (seed ^ Multiplier) & ModulusMask);
    }

    public int Next(int bits)
    {
        long oldSeed;
        long nextSeed;
        do
        {
            oldSeed = Volatile.Read(ref _seed);
            nextSeed = unchecked(oldSeed * Multiplier + Increment) & ModulusMask;
        }
        while (Interlocked.CompareExchange(ref _seed, nextSeed, oldSeed) != oldSeed);

        return (int)(nextSeed >>> (48 - bits));
    }

    public double NextGaussian() => _gaussianSource.NextGaussian();
}
