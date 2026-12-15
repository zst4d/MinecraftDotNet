namespace MinecraftDotNet.Client.Platform;

/// <summary>
/// Pure window-size rules kept apart from SDL so they can be tested
/// without a display. Values mirror the Java 26.3
/// <c>com.mojang.blaze3d.platform.Window</c> rules.
/// </summary>
public static class WindowSizeRules
{
    public const int MinWindowWidth = 320;
    public const int MinWindowHeight = 240;

    /// <summary>
    /// The Java window never lets a requested size fall below the minimum.
    /// </summary>
    public static int AllowedWindowMinSize(int size, int minSize) => Math.Max(size, minSize);

    /// <summary>
    /// Pick the GUI scale: the largest scale up to <paramref name="maxScale"/>
    /// that still leaves at least the base size on screen.
    /// </summary>
    public static int CalculateScale(int framebufferWidth, int framebufferHeight, int maxScale, bool enforceUnicode)
    {
        int scale = 1;

        while (scale != maxScale
               && scale < framebufferWidth
               && scale < framebufferHeight
               && framebufferWidth / (scale + 1) >= MinWindowWidth
               && framebufferHeight / (scale + 1) >= MinWindowHeight)
        {
            scale++;
        }

        if (enforceUnicode && scale % 2 != 0)
        {
            scale++;
        }

        return scale;
    }

    /// <summary>
    /// Scaled (GUI) size for one axis: framebuffer size divided by the GUI
    /// scale, rounded up, as in Java <c>setGuiScale</c>.
    /// </summary>
    public static int GuiScaledSize(int framebufferSize, int guiScale)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(guiScale, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(framebufferSize, 0);

        return (int)Math.Ceiling(framebufferSize / (double)guiScale);
    }

    /// <summary>
    /// Line width for GUI drawing, from the Java window rule.
    /// </summary>
    public static float AppropriateLineWidth(int framebufferWidth) =>
        Math.Max(2.5f, framebufferWidth / 1920.0f * 2.5f);
}
