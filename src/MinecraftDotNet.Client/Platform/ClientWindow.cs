using SDL3;

namespace MinecraftDotNet.Client.Platform;

/// <summary>
/// Thin SDL3 window shell. Recreation of the windowed-mode slice of the
/// Java 26.3 <c>com.mojang.blaze3d.platform.Window</c>: it owns the native
/// window, tracks windowed size/position, framebuffer size, focus and
/// iconified state, and pumps SDL events. Fullscreen modes, monitor
/// handling, icons and cursor selection are not part of this slice.
/// All calls must happen on the thread that created the window.
/// </summary>
public sealed class ClientWindow : IDisposable
{
    private readonly WindowEventHandler _eventHandler;
    private readonly IntPtr _handle;
    private readonly uint _windowId;
    private readonly bool _usesWindowSurface;
    private bool _disposed;

    private ClientWindow(WindowEventHandler eventHandler, IntPtr handle, uint windowId, bool usesWindowSurface)
    {
        _eventHandler = eventHandler;
        _handle = handle;
        _windowId = windowId;
        _usesWindowSurface = usesWindowSurface;
    }

    /// <summary>
    /// Windowed (non-fullscreen) position, as Java tracks it.
    /// </summary>
    public int WindowedX { get; private set; }

    public int WindowedY { get; private set; }

    /// <summary>
    /// Current window position. In this slice the window is never in
    /// fullscreen, so this always equals the windowed position.
    /// </summary>
    public int X => WindowedX;

    public int Y => WindowedY;

    /// <summary>
    /// Windowed size, never below the Java minimum size.
    /// </summary>
    public int WindowedWidth { get; private set; }

    public int WindowedHeight { get; private set; }

    /// <summary>
    /// Current window size in screen coordinates (not pixels).
    /// </summary>
    public int ScreenWidth { get; private set; }

    public int ScreenHeight { get; private set; }

    /// <summary>
    /// Framebuffer size in pixels. Java <c>getWidth()</c>/<c>getHeight()</c>
    /// return these values.
    /// </summary>
    public int FramebufferWidth { get; private set; }

    public int FramebufferHeight { get; private set; }

    public int GuiScale { get; private set; } = 1;

    public int GuiScaledWidth { get; private set; }

    public int GuiScaledHeight { get; private set; }

    public bool IsIconified { get; private set; }

    public bool IsFocused { get; private set; } = true;

    public bool ShouldClose { get; private set; }

    /// <summary>SDL error section, as on the Java window ("Startup" first).</summary>
    public string ErrorSection { get; set; } = "Startup";

    /// <summary>Native SDL window handle, for the later OpenGL surface.</summary>
    public IntPtr Handle => _handle;

    public uint WindowId => _windowId;

    /// <summary>
    /// Start SDL video and create the window. Size is clamped to the Java
    /// minimum, the window is centered on the primary display, and made
    /// resizable. The OpenGL flag is set only when
    /// <paramref name="requestOpenGl"/> is true; the rendering slice will
    /// request it. The headless dummy video driver rejects that flag, so
    /// the shell must not require it just to open a window.
    /// </summary>
    public static ClientWindow Create(WindowEventHandler eventHandler, int width, int height, string title, bool requestOpenGl = false)
    {
        ArgumentNullException.ThrowIfNull(eventHandler);
        ArgumentException.ThrowIfNullOrEmpty(title);

        if (!SDL.Init(SDL.InitFlags.Video))
        {
            throw new InvalidOperationException($"Failed to initialize SDL video: {SDL.GetError()}");
        }

        try
        {
            int windowedWidth = WindowSizeRules.AllowedWindowMinSize(width, WindowSizeRules.MinWindowWidth);
            int windowedHeight = WindowSizeRules.AllowedWindowMinSize(height, WindowSizeRules.MinWindowHeight);

            SDL.WindowFlags flags = SDL.WindowFlags.Resizable;
            if (requestOpenGl)
            {
                flags |= SDL.WindowFlags.OpenGL;
            }

            IntPtr handle = SDL.CreateWindow(title, windowedWidth, windowedHeight, flags);
            if (handle == IntPtr.Zero)
            {
                throw new InvalidOperationException($"Failed to create window: {SDL.GetError()}");
            }

            try
            {
                SDL.SetWindowMinimumSize(handle, WindowSizeRules.MinWindowWidth, WindowSizeRules.MinWindowHeight);

                uint windowId = SDL.GetWindowID(handle);

                var window = new ClientWindow(eventHandler, handle, windowId, usesWindowSurface: !requestOpenGl)
                {
                    WindowedWidth = windowedWidth,
                    WindowedHeight = windowedHeight,
                    ScreenWidth = windowedWidth,
                    ScreenHeight = windowedHeight,
                };

                // Read back where SDL placed the window (centered by
                // default), like the Java window does.
                if (SDL.GetWindowPosition(handle, out int x, out int y))
                {
                    window.WindowedX = x;
                    window.WindowedY = y;
                }

                window.RefreshFramebufferSize();
                window.UpdateGuiScale(1);
                window.PresentBlankFrame();
                return window;
            }
            catch
            {
                SDL.DestroyWindow(handle);
                throw;
            }
        }
        catch
        {
            SDL.Quit();
            throw;
        }
    }

    /// <summary>
    /// Wait up to <paramref name="timeoutMs"/> for one event and handle it.
    /// Returns false only after a close was requested. A negative timeout
    /// waits forever for the next event.
    /// </summary>
    public bool PumpEvent(int timeoutMs = -1)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (ShouldClose)
        {
            return false;
        }

        bool haveEvent = timeoutMs < 0
            ? SDL.WaitEvent(out SDL.Event sdlEvent)
            : SDL.WaitEventTimeout(out sdlEvent, timeoutMs);

        if (!haveEvent)
        {
            return !ShouldClose;
        }

        HandleEvent(sdlEvent);
        return !ShouldClose;
    }

    /// <summary>
    /// Drain all queued events without blocking.
    /// </summary>
    public void PumpAllEvents()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        while (SDL.PollEvent(out SDL.Event sdlEvent))
        {
            HandleEvent(sdlEvent);
        }
    }

    private void HandleEvent(in SDL.Event sdlEvent)
    {
        switch ((SDL.EventType)sdlEvent.Type)
        {
            case SDL.EventType.Quit:
                RequestClose();
                break;
            case SDL.EventType.WindowCloseRequested:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    RequestClose();
                }

                break;
            case SDL.EventType.WindowMoved:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnMove(sdlEvent.Window.Data1, sdlEvent.Window.Data2);
                }

                break;
            case SDL.EventType.WindowResized:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnResize(sdlEvent.Window.Data1, sdlEvent.Window.Data2);
                }

                break;
            case SDL.EventType.WindowPixelSizeChanged:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnFramebufferResize(sdlEvent.Window.Data1, sdlEvent.Window.Data2);
                }

                break;
            case SDL.EventType.WindowMinimized:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnIconified(true);
                }

                break;
            case SDL.EventType.WindowRestored:
            case SDL.EventType.WindowMaximized:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnIconified(false);
                }

                break;
            case SDL.EventType.WindowMouseEnter:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    _eventHandler.CursorEntered();
                }

                break;
            case SDL.EventType.WindowFocusGained:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnFocus(true);
                }

                break;
            case SDL.EventType.WindowFocusLost:
                if (sdlEvent.Window.WindowID == _windowId)
                {
                    OnFocus(false);
                }

                break;
        }
    }

    private void OnMove(int x, int y)
    {
        WindowedX = x;
        WindowedY = y;
    }

    private void OnResize(int newWidth, int newHeight)
    {
        ScreenWidth = newWidth;
        ScreenHeight = newHeight;
        WindowedWidth = WindowSizeRules.AllowedWindowMinSize(newWidth, WindowSizeRules.MinWindowWidth);
        WindowedHeight = WindowSizeRules.AllowedWindowMinSize(newHeight, WindowSizeRules.MinWindowHeight);

        if (newWidth > 0 && newHeight > 0)
        {
            UpdateGuiScale(GuiScale);
            PresentBlankFrame();
        }
    }

    private void OnFramebufferResize(int newWidth, int newHeight)
    {
        // Java ignores a zero framebuffer size (for example when minimized),
        // then refreshes the GUI scale for the new pixel size.
        if (newWidth <= 0 || newHeight <= 0)
        {
            return;
        }

        FramebufferWidth = newWidth;
        FramebufferHeight = newHeight;
        UpdateGuiScale(GuiScale);
        PresentBlankFrame();
        _eventHandler.FramebufferSizeChanged();
    }

    /// <summary>
    /// Present one blank frame so the window is mapped. Wayland compositors do
    /// not display a surface until it has a buffer, and the shell has no
    /// renderer yet. Remove this window-surface path once the OpenGL renderer
    /// presents real frames.
    /// </summary>
    private void PresentBlankFrame()
    {
        if (!_usesWindowSurface)
        {
            return;
        }

        IntPtr surface = SDL.GetWindowSurface(_handle);
        if (surface == IntPtr.Zero)
        {
            throw new InvalidOperationException($"Failed to get window surface: {SDL.GetError()}");
        }

        if (!SDL.ClearSurface(surface, 0f, 0f, 0f, 1f))
        {
            throw new InvalidOperationException($"Failed to clear window surface: {SDL.GetError()}");
        }

        if (!SDL.UpdateWindowSurface(_handle))
        {
            throw new InvalidOperationException($"Failed to present window surface: {SDL.GetError()}");
        }
    }

    private void OnFocus(bool focused) => IsFocused = focused;

    private void OnIconified(bool iconified) => IsIconified = iconified;

    private void RequestClose() => ShouldClose = true;

    /// <summary>
    /// Java <c>setGuiScale</c>: recompute the scaled size from the
    /// framebuffer size.
    /// </summary>
    public void SetGuiScale(int guiScale)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(guiScale, 1);
        UpdateGuiScale(guiScale);
    }

    private void UpdateGuiScale(int guiScale)
    {
        GuiScale = guiScale;
        GuiScaledWidth = WindowSizeRules.GuiScaledSize(FramebufferWidth, guiScale);
        GuiScaledHeight = WindowSizeRules.GuiScaledSize(FramebufferHeight, guiScale);
    }

    /// <summary>
    /// Re-read the pixel size from SDL, as Java does after creation.
    /// </summary>
    private void RefreshFramebufferSize()
    {
        if (!SDL.GetWindowSizeInPixels(_handle, out int width, out int height))
        {
            throw new InvalidOperationException($"Failed to query window size in pixels: {SDL.GetError()}");
        }

        FramebufferWidth = Math.Max(width, 1);
        FramebufferHeight = Math.Max(height, 1);
    }

    public void SetTitle(string title)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(title);

        if (!SDL.SetWindowTitle(_handle, title))
        {
            throw new InvalidOperationException($"Failed to set window title: {SDL.GetError()}");
        }
    }

    /// <summary>
    /// Pixel density of the display the window is on. Java falls back to 1
    /// when SDL reports no positive density.
    /// </summary>
    public float GetPixelDensity()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        float density = SDL.GetWindowPixelDensity(_handle);
        return density > 0 ? density : 1.0f;
    }

    /// <summary>
    /// Java <c>calculateScale</c> for the current framebuffer size.
    /// </summary>
    public int CalculateScale(int maxScale, bool enforceUnicode) =>
        WindowSizeRules.CalculateScale(FramebufferWidth, FramebufferHeight, maxScale, enforceUnicode);

    /// <summary>
    /// Current video driver name, for startup logging like Java.
    /// </summary>
    public static string? GetCurrentVideoDriver() => SDL.GetCurrentVideoDriver();

    /// <summary>
    /// Platform name from SDL, for startup logging like Java.
    /// </summary>
    public static string GetPlatform() => SDL.GetPlatform() ?? "unknown platform";

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        SDL.DestroyWindow(_handle);
        SDL.Quit();
    }
}
