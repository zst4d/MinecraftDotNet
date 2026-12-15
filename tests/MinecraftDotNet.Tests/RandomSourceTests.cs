using System.Text;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level.LevelGen;
using Xunit;

namespace MinecraftDotNet.Tests;

public class RandomSourceTests
{
    [Fact]
    public void Legacy_seed_zero_matches_java_sequence()
    {
        RandomSource random = RandomSource.Create(0);
        Assert.Equal(-1155484576, random.NextInt());
        Assert.Equal(-723955400, random.NextInt());
        Assert.Equal(1033096058, random.NextInt());
        Assert.Equal(-1690734402, random.NextInt());

        RandomSource bounded = RandomSource.Create(0);
        int[] expected = [0, 8, 9, 7, 5, 3];
        foreach (int value in expected)
        {
            Assert.Equal(value, bounded.NextInt(10));
        }

        RandomSource longs = RandomSource.Create(0);
        Assert.Equal(-4962768465676381896L, longs.NextLong());

        RandomSource doubles = RandomSource.Create(0);
        Assert.Equal(0.730967787376657, doubles.NextDouble());
        Assert.Equal(0.7309677600860596, RandomSource.Create(0).NextFloat(), 14);

        RandomSource gaussian = RandomSource.Create(0);
        Assert.Equal(0.8025330637390305, gaussian.NextGaussian(), 12);
        Assert.Equal(-0.9015460884175122, gaussian.NextGaussian(), 12);
    }

    [Fact]
    public void Legacy_seed_12345_matches_java_sequence()
    {
        RandomSource random = RandomSource.Create(12345);
        Assert.Equal(1553932502, random.NextInt());
        Assert.Equal(-2090749135, random.NextInt());
        Assert.Equal(-287790814, random.NextInt());
        Assert.Equal(-355989640, random.NextInt());

        RandomSource longs = RandomSource.Create(12345);
        Assert.Equal(6674089274190705457L, longs.NextLong());
        Assert.Equal(0.3618031071604718, RandomSource.Create(12345).NextDouble(), 15);
    }

    [Fact]
    public void Bounded_int_handles_power_of_two_non_power_of_two_and_rejects_non_positive()
    {
        RandomSource random = RandomSource.Create(0);
        Assert.Equal(0, random.NextInt(10));
        Assert.Equal(0, random.NextInt(1));
        Assert.Throws<ArgumentException>(() => random.NextInt(0));
        Assert.Throws<ArgumentException>(() => random.NextInt(-1));
        Assert.Equal(5, RandomSource.Create(0).NextIntBetweenInclusive(5, 14));
        Assert.Throws<ArgumentException>(() => RandomSource.Create(0).NextInt(5, 5));
    }

    [Fact]
    public void Fork_and_positional_factory_match_java_derivation()
    {
        RandomSource source = RandomSource.Create(42);
        RandomSource forked = source.Fork();
        Assert.Equal(-5025562857975149833L, RandomSource.Create(42).NextLong());
        Assert.Equal(RandomSource.Create(-5025562857975149833L).NextInt(), forked.NextInt());

        PositionalRandomFactory factory = new LegacyRandomSource.LegacyPositionalRandomFactory(42);
        RandomSource fromSeed = factory.FromSeed(0);
        Assert.Equal(RandomSource.Create(0).NextInt(), fromSeed.NextInt());

        RandomSource fromPosition = factory.At(1, 2, 3);
        RandomSource expectedPosition = RandomSource.Create(Mth.GetSeed(1, 2, 3) ^ 42L);
        Assert.Equal(expectedPosition.NextInt(), fromPosition.NextInt());

        RandomSource fromHash = factory.FromHashOf("abc");
        RandomSource expectedHash = RandomSource.Create(96354 ^ 42L);
        Assert.Equal(expectedHash.NextInt(), fromHash.NextInt());

        StringBuilder builder = new();
        factory.ParityConfigString(builder);
        Assert.Equal("LegacyPositionalRandomFactory{42}", builder.ToString());
    }

    [Fact]
    public void ForkPositional_uses_the_next_long_seed()
    {
        RandomSource source = RandomSource.Create(42);
        PositionalRandomFactory factory = source.ForkPositional();
        RandomSource expected = new LegacyRandomSource.LegacyPositionalRandomFactory(-5025562857975149833L).FromSeed(7);
        Assert.Equal(expected.NextInt(), factory.FromSeed(7).NextInt());
    }

    [Fact]
    public void Single_threaded_and_thread_safe_sources_match_legacy_sequence()
    {
        RandomSource single = RandomSource.CreateThreadLocalInstance(0);
        RandomSource legacy = RandomSource.Create(0);
        RandomSource threadSafe = new ThreadSafeLegacyRandomSource(0);
        for (int i = 0; i < 8; i++)
        {
            int expected = legacy.NextInt();
            Assert.Equal(expected, single.NextInt());
            Assert.Equal(expected, threadSafe.NextInt());
        }
    }

    [Fact]
    public void SetSeed_resets_gaussian_cache()
    {
        RandomSource random = RandomSource.Create(0);
        double first = random.NextGaussian();
        random.SetSeed(0);
        Assert.Equal(first, random.NextGaussian(), 12);
    }

    [Fact]
    public void Triangle_consume_count_and_origin_bound_helpers()
    {
        RandomSource triangular = RandomSource.Create(7);
        double value = triangular.Triangle(2.0, 4.0);
        Assert.InRange(value, 2.0 - 8.0, 2.0 + 8.0);

        RandomSource consumed = RandomSource.Create(0);
        consumed.ConsumeCount(4);
        RandomSource expected = RandomSource.Create(0);
        expected.NextInt();
        expected.NextInt();
        expected.NextInt();
        expected.NextInt();
        Assert.Equal(expected.NextInt(), consumed.NextInt());

        RandomSource bounded = RandomSource.Create(0);
        int originResult = bounded.NextInt(-5, 5);
        Assert.InRange(originResult, -5, 4);
    }
}
