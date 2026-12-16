using MinecraftDotNet.Client.Platform;
using Xunit;

namespace MinecraftDotNet.Client.Tests;

/// <summary>
/// Expected values come from the Java 26.3 rules in
/// <c>com.mojang.blaze3d.platform.Window</c>:
/// <c>allowedWindowMinSize</c>, <c>calculateScale</c>, <c>setGuiScale</c>,
/// and <c>getAppropriateLineWidth</c>. They were computed by hand from
/// those rules, not from the C# code under test.
/// </summary>
public class WindowSizeRulesTests
{
    // ---- Minimum size (Java MIN_WINDOW_WIDTH / MIN_WINDOW_HEIGHT) ----

    [Theory]
    [InlineData(100, WindowSizeRules.MinWindowWidth)]
    [InlineData(319, WindowSizeRules.MinWindowWidth)]
    [InlineData(320, WindowSizeRules.MinWindowWidth)]
    [InlineData(321, 321)]
    [InlineData(854, 854)]
    public void AllowedWindowMinSize_Width_NeverBelow320(int requested, int expected)
    {
        Assert.Equal(WindowSizeRules.MinWindowWidth, 320);
        Assert.Equal(expected, WindowSizeRules.AllowedWindowMinSize(requested, WindowSizeRules.MinWindowWidth));
    }

    [Theory]
    [InlineData(100, WindowSizeRules.MinWindowHeight)]
    [InlineData(239, WindowSizeRules.MinWindowHeight)]
    [InlineData(240, WindowSizeRules.MinWindowHeight)]
    [InlineData(241, 241)]
    [InlineData(480, 480)]
    public void AllowedWindowMinSize_Height_NeverBelow240(int requested, int expected)
    {
        Assert.Equal(WindowSizeRules.MinWindowHeight, 240);
        Assert.Equal(expected, WindowSizeRules.AllowedWindowMinSize(requested, WindowSizeRules.MinWindowHeight));
    }

    // ---- GUI scale choice (Java calculateScale) ----

    // Java default window 854x480: scale 2 fits (427x240), unicode keeps 2.
    [Theory]
    [InlineData(854, 480, 4, false, 2)]
    [InlineData(854, 480, 4, true, 2)]
    [InlineData(1920, 1080, 4, false, 4)]
    [InlineData(1920, 1080, 4, true, 4)]
    [InlineData(3840, 2160, 4, false, 4)]
    [InlineData(320, 240, 4, false, 1)] // minimum size: only scale 1 fits
    [InlineData(800, 600, 3, false, 2)]
    [InlineData(640, 480, 4, false, 2)]
    [InlineData(1280, 720, 3, false, 3)]
    [InlineData(1280, 720, 2, false, 2)]
    [InlineData(3840, 2160, 1, false, 1)] // maxScale caps the scale
    [InlineData(2560, 1440, 10, false, 6)]
    public void CalculateScale_MatchesJava(int framebufferWidth, int framebufferHeight, int maxScale, bool enforceUnicode, int expected)
    {
        Assert.Equal(expected,
            WindowSizeRules.CalculateScale(framebufferWidth, framebufferHeight, maxScale, enforceUnicode));
    }

    // Unicode (enforceUnicode) bumps an odd scale up by one in Java.
    [Theory]
    [InlineData(2560, 1440, 5, true, 6)] // capped at 5 (odd) -> bumped to 6
    [InlineData(2560, 1440, 5, false, 5)]
    public void CalculateScale_UnicodeBumpsOddScale(int framebufferWidth, int framebufferHeight, int maxScale, bool enforceUnicode, int expected)
    {
        Assert.Equal(expected,
            WindowSizeRules.CalculateScale(framebufferWidth, framebufferHeight, maxScale, enforceUnicode));
    }

    // ---- Scaled (GUI) size (Java setGuiScale: ceil(framebuffer / scale)) ----

    [Theory]
    [InlineData(854, 2, 427)]
    [InlineData(885, 2, 443)] // 442.5 rounds up
    [InlineData(480, 2, 240)]
    [InlineData(1920, 4, 480)]
    [InlineData(320, 1, 320)]
    [InlineData(0, 1, 0)]
    public void GuiScaledSize_RoundsUp(int framebufferSize, int guiScale, int expected)
    {
        Assert.Equal(expected, WindowSizeRules.GuiScaledSize(framebufferSize, guiScale));
    }

    [Fact]
    public void GuiScaledSize_RejectsZeroScale()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowSizeRules.GuiScaledSize(854, 0));
    }

    [Fact]
    public void GuiScaledSize_RejectsNegativeFramebufferSize()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => WindowSizeRules.GuiScaledSize(-1, 2));
    }

    // Default Java window end to end: 854x480 -> scale 2 -> GUI 427x240.
    [Fact]
    public void DefaultWindow_854x480_GivesScale2AndGui427x240()
    {
        int scale = WindowSizeRules.CalculateScale(854, 480, 4, false);

        Assert.Equal(2, scale);
        Assert.Equal(427, WindowSizeRules.GuiScaledSize(854, scale));
        Assert.Equal(240, WindowSizeRules.GuiScaledSize(480, scale));
    }

    // ---- Line width (Java getAppropriateLineWidth: max(2.5, w/1920*2.5)) ----

    [Theory]
    [InlineData(0, 2.5f)]
    [InlineData(854, 2.5f)]
    [InlineData(960, 2.5f)]
    [InlineData(1920, 2.5f)]
    [InlineData(3840, 5.0f)]
    public void AppropriateLineWidth_FloorsAt2Point5(int framebufferWidth, float expected)
    {
        Assert.Equal(expected, WindowSizeRules.AppropriateLineWidth(framebufferWidth), precision: 4);
    }
}
