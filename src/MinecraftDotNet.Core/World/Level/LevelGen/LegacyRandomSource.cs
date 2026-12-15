using System.Text;
using System.Threading;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// Java's 48-bit linear congruential random source.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.LegacyRandomSource</c>.
/// </summary>
public sealed class LegacyRandomSource : BitRandomSource
{
    private const long ModulusMask = 281474976710655L;
    private const long Multiplier = 25214903917L;
    private const long Increment = 11L;

    private long _seed;
    private readonly MarsagliaPolarGaussian _gaussianSource;

    public LegacyRandomSource(long seed)
    {
        _gaussianSource = new MarsagliaPolarGaussian(this);
        SetSeed(seed);
    }

    public RandomSource Fork() => new LegacyRandomSource(((RandomSource)this).NextLong());

    public PositionalRandomFactory ForkPositional() =>
        new LegacyPositionalRandomFactory(((RandomSource)this).NextLong());

    public void SetSeed(long seed)
    {
        long current = Volatile.Read(ref _seed);
        long next = (seed ^ Multiplier) & ModulusMask;
        if (Interlocked.CompareExchange(ref _seed, next, current) != current)
        {
            throw new InvalidOperationException("LegacyRandomSource accessed from multiple threads");
        }

        _gaussianSource.Reset();
    }

    public int Next(int bits)
    {
        long oldSeed = Volatile.Read(ref _seed);
        long newSeed = unchecked(oldSeed * Multiplier + Increment) & ModulusMask;
        if (Interlocked.CompareExchange(ref _seed, newSeed, oldSeed) != oldSeed)
        {
            throw new InvalidOperationException("LegacyRandomSource accessed from multiple threads");
        }

        return (int)(newSeed >> (48 - bits));
    }

    public double NextGaussian() => _gaussianSource.NextGaussian();

    public sealed class LegacyPositionalRandomFactory : PositionalRandomFactory
    {
        private readonly long _seed;

        public LegacyPositionalRandomFactory(long seed)
        {
            _seed = seed;
        }

        public RandomSource At(int x, int y, int z)
        {
            long positionalSeed = Mth.GetSeed(x, y, z);
            return new LegacyRandomSource(positionalSeed ^ _seed);
        }

        public RandomSource FromHashOf(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            int hashCode = 0;
            foreach (char character in name)
            {
                hashCode = unchecked(hashCode * 31 + character);
            }

            return new LegacyRandomSource(hashCode ^ _seed);
        }

        public RandomSource FromSeed(long seed) => new LegacyRandomSource(seed);

        public void ParityConfigString(StringBuilder sb)
        {
            ArgumentNullException.ThrowIfNull(sb);
            sb.Append("LegacyPositionalRandomFactory{").Append(_seed).Append('}');
        }
    }
}
