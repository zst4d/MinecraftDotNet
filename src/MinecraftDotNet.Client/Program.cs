using MinecraftDotNet;
using MinecraftDotNet.Client.Platform;

int exitCode = RunClientShell();
return exitCode;

static int RunClientShell()
{
    // Java defaults: 854x480 windowed (Main width/height options).
    const int defaultWidth = 854;
    const int defaultHeight = 480;

    ClientWindow window;
    try
    {
        window = ClientWindow.Create(new ShellWindowEventHandler(), defaultWidth, defaultHeight,
            $"MinecraftDotNet — Minecraft {GameVersion.Minecraft}");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Failed to create window: {ex.Message}");
        return 1;
    }

    using (window)
    {
        Console.WriteLine($"Created window using SDL video driver: {ClientWindow.GetCurrentVideoDriver()}");
        Console.WriteLine($"Platform: {ClientWindow.GetPlatform()}");
        Console.WriteLine($"Window: {window.ScreenWidth}x{window.ScreenHeight}, framebuffer {window.FramebufferWidth}x{window.FramebufferHeight}");

        // Event loop: wait for events until the window asks to close.
        // Later slices add a frame tick here; this shell only pumps events.
        while (window.PumpEvent())
        {
        }
    }

    return 0;
}

/// <summary>
/// Shell event sink: logs framebuffer changes, ignores the rest for now.
/// </summary>
internal sealed class ShellWindowEventHandler : WindowEventHandler
{
    public void FramebufferSizeChanged() => Console.WriteLine("Window framebuffer size changed.");

    public void CursorEntered()
    {
    }

    public void FullscreenStateChanged(bool fullscreen)
    {
    }
}
