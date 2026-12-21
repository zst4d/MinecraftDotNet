namespace MinecraftDotNet.Util;

/// <summary>
/// Helpers for packed ARGB colors. Partial port of the Java 26.3
/// <c>net.minecraft.util.ARGB</c>.
/// </summary>
/// <remarks>
/// Ported: <see cref="Opaque"/> and the integer-scale <see cref="ScaleRgb"/>,
/// which <see cref="MinecraftDotNet.World.Level.Material.MapColor"/> uses for
/// map colors. Other color helpers wait until their callers are ported.
/// </remarks>
public static class ARGB
{
    /// <summary>Java <c>opaque(int)</c>: sets the alpha channel to 255.</summary>
    public static int Opaque(int color) => unchecked(color | -16777216);

    /// <summary>
    /// Java <c>scaleRGB(int, int)</c>: keeps alpha and scales the red, green and
    /// blue channels by <paramref name="scale"/> / 255 with integer truncation and
    /// clamps them to 0..255.
    /// </summary>
    public static int ScaleRgb(int color, int scale)
    {
        int alpha = color >> 24 & 0xFF;
        int red = color >> 16 & 0xFF;
        int green = color >> 8 & 0xFF;
        int blue = color & 0xFF;
        return unchecked(
            alpha << 24
            | ClampChannel((long)red * scale / 255L) << 16
            | ClampChannel((long)green * scale / 255L) << 8
            | ClampChannel((long)blue * scale / 255L));
    }

    private static int ClampChannel(long value) => (int)Math.Clamp(value, 0L, 255L);
}
