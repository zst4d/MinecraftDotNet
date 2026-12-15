namespace MinecraftDotNet.Client.Platform;

/// <summary>
/// Narrow callbacks the window raises back into the client.
/// Mirrors the slice of the Java 26.3 <c>WindowEventHandler</c> that the
/// thin shell needs; fullscreen and cursor callbacks come later.
/// </summary>
public interface WindowEventHandler
{
    void FramebufferSizeChanged();

    void CursorEntered();

    void FullscreenStateChanged(bool fullscreen);
}
