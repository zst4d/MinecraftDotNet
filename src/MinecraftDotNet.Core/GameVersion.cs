namespace MinecraftDotNet;

/// <summary>
/// Identifies the Minecraft version this port targets.
/// Keep version-specific behavior explicit rather than silently mixing versions.
/// </summary>
public static class GameVersion
{
    public const string Minecraft = "26.3";
    public const string Runtime = ".NET 10";
}