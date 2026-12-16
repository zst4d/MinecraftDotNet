using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// A single-threaded 48-bit linear congruential random source.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.SingleThreadedRandomSource</c>.
/// </summary>
public sealed class SingleThreadedRandomSource : BitRandomSource
{
    private const long ModulusMask = 281474976710655L;
    private const long Multiplier = 25214903917L;
    private const long Increment = 11L;

    private long _seed;
    private MarsagliaPolarGaussian? _gaussianSource;

    public SingleThreadedRandomSource(long seed)
    {
        SetSeed(seed);
    }

    public RandomSource Fork() => new SingleThreadedRandomSource(((RandomSource)this).NextLong());

    public PositionalRandomFactory ForkPositional() =>
        new LegacyRandomSource.LegacyPositionalRandomFactory(((RandomSource)this).NextLong());

    public void SetSeed(long seed)
    {
        _seed = (seed ^ Multiplier) & ModulusMask;
        _gaussianSource?.Reset();
    }

    public int Next(int bits)
    {
        long newSeed = unchecked(_seed * Multiplier + Increment) & ModulusMask;
        _seed = newSeed;
        return (int)(newSeed >> (48 - bits));
    }

    public double NextGaussian()
    {
        _gaussianSource ??= new MarsagliaPolarGaussian(this);
        return _gaussianSource.NextGaussian();
    }
}
