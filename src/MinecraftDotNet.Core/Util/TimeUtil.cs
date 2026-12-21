using MinecraftDotNet.Util.ValueProviders;

namespace MinecraftDotNet.Util;

/// <summary>
/// Time constants and helpers. Port of the Java 26.3
/// <c>net.minecraft.util.TimeUtil</c>.
/// </summary>
public static class TimeUtil
{
    public const long NanosecondsPerSecond = 1_000_000_000L;
    public const long NanosecondsPerMillisecond = 1_000_000L;
    public const long MillisecondsPerSecond = 1_000L;
    public const long SecondsPerHour = 3_600L;
    public const int SecondsPerMinute = 60;

    public static UniformInt RangeOfSeconds(int minInclusive, int maxInclusive) =>
        UniformInt.Of(unchecked(minInclusive * 20), unchecked(maxInclusive * 20));
}
