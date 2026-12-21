namespace MinecraftDotNet.Util;

/// <summary>
/// Small helpers matching Java <c>Float</c> semantics that .NET does not share.
/// </summary>
internal static class JavaFloat
{
    private const int CanonicalNaNBits = 0x7FC00000;

    public static int FloatToIntBits(float value) =>
        float.IsNaN(value) ? CanonicalNaNBits : BitConverter.SingleToInt32Bits(value);

    public static int HashCode(float value) => FloatToIntBits(value);

    /// <summary>
    /// Java <c>Math.round(float)</c>: nearest int with ties rounding toward
    /// positive infinity; NaN maps to 0 and values outside the int range clamp.
    /// </summary>
    public static int Round(float value)
    {
        if (float.IsNaN(value))
        {
            return 0;
        }

        if (value >= 2147483648.0F)
        {
            return int.MaxValue;
        }

        if (value <= -2147483648.0F)
        {
            return int.MinValue;
        }

        // Use double arithmetic so a float just below 0.5 (for example
        // 0.49999997F) does not round up to 1.0 when 0.5F is added in float.
        return (int)Math.Floor((double)value + 0.5);
    }
}
