using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// A <see cref="RandomSource"/> built from a bit source.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.BitRandomSource</c>.
/// </summary>
public interface BitRandomSource : RandomSource
{
    public const float FloatMultiplier = 5.9604645E-8F;

    // Java: DOUBLE_MULTIPLIER = 1.110223E-16F, a float literal widened to double.
    public const double DoubleMultiplier = (double)1.110223E-16F;

    int Next(int bits);

    int RandomSource.NextInt() => Next(32);

    int RandomSource.NextInt(int bound)
    {
        if (bound <= 0)
        {
            throw new ArgumentException("Bound must be positive", nameof(bound));
        }

        if ((bound & (bound - 1)) == 0)
        {
            return (int)(((long)bound * Next(31)) >> 31);
        }

        int sample;
        int modulo;
        do
        {
            sample = Next(31);
            modulo = sample % bound;
        }
        while (unchecked(sample - modulo + (bound - 1)) < 0);

        return modulo;
    }

    long RandomSource.NextLong()
    {
        int upper = Next(32);
        int lower = Next(32);
        long shifted = (long)upper << 32;
        return shifted + lower;
    }

    bool RandomSource.NextBoolean() => Next(1) != 0;

    float RandomSource.NextFloat() => Next(24) * FloatMultiplier;

    double RandomSource.NextDouble()
    {
        int upper = Next(26);
        int lower = Next(27);
        long combined = ((long)upper << 27) + lower;
        return combined * DoubleMultiplier;
    }
}
