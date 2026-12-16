using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// Marsaglia polar normal distribution sampler.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.MarsagliaPolarGaussian</c>.
/// </summary>
internal sealed class MarsagliaPolarGaussian
{
    private readonly RandomSource _randomSource;
    private double _nextNextGaussian;
    private bool _haveNextNextGaussian;

    public MarsagliaPolarGaussian(RandomSource randomSource)
    {
        _randomSource = randomSource;
    }

    public void Reset() => _haveNextNextGaussian = false;

    public double NextGaussian()
    {
        if (_haveNextNextGaussian)
        {
            _haveNextNextGaussian = false;
            return _nextNextGaussian;
        }

        double x;
        double y;
        double radiusSquared;
        do
        {
            x = 2.0 * _randomSource.NextDouble() - 1.0;
            y = 2.0 * _randomSource.NextDouble() - 1.0;
            radiusSquared = Mth.Square(x) + Mth.Square(y);
        }
        while (radiusSquared >= 1.0 || radiusSquared == 0.0);

        double multiplier = Math.Sqrt(-2.0 * Math.Log(radiusSquared) / radiusSquared);
        _nextNextGaussian = y * multiplier;
        _haveNextNextGaussian = true;
        return x * multiplier;
    }
}
