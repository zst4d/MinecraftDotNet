using MinecraftDotNet.World.Level.LevelGen;

namespace MinecraftDotNet.Util;

/// <summary>
/// A source of pseudorandom values.
/// Port of the Java 26.3 <c>net.minecraft.util.RandomSource</c>.
/// </summary>
public interface RandomSource
{
    public const double GaussianSpreadFactor = 2.297;

    public static RandomSource Create() => Create(RandomSupport.GenerateUniqueSeed());

    public static RandomSource CreateThreadSafe() =>
        new ThreadSafeLegacyRandomSource(RandomSupport.GenerateUniqueSeed());

    public static RandomSource Create(long seed) => new LegacyRandomSource(seed);

    public static RandomSource CreateThreadLocalInstance() =>
        new SingleThreadedRandomSource(Random.Shared.NextInt64());

    public static RandomSource CreateThreadLocalInstance(long seed) =>
        new SingleThreadedRandomSource(seed);

    RandomSource Fork();

    PositionalRandomFactory ForkPositional();

    void SetSeed(long seed);

    int NextInt();

    int NextInt(int bound);

    int NextIntBetweenInclusive(int min, int maxInclusive) =>
        NextInt(maxInclusive - min + 1) + min;

    long NextLong();

    bool NextBoolean();

    float NextFloat();

    double NextDouble();

    double NextGaussian();

    double Triangle(double mean, double spread) =>
        mean + spread * (NextDouble() - NextDouble());

    float Triangle(float mean, float spread) =>
        mean + spread * (NextFloat() - NextFloat());

    void ConsumeCount(int rounds)
    {
        for (int i = 0; i < rounds; i++)
        {
            NextInt();
        }
    }

    int NextInt(int origin, int bound)
    {
        if (origin >= bound)
        {
            throw new ArgumentException("bound - origin is non positive", nameof(bound));
        }

        return origin + NextInt(bound - origin);
    }
}
