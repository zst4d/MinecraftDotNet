namespace MinecraftDotNet.Core;

/// <summary>
/// Conversion between block coordinates and quart (4-block) coordinates.
/// Port of the Java 26.3 <c>net.minecraft.core.QuartPos</c>.
/// </summary>
public static class QuartPos
{
    public const int Bits = 2;
    public const int Size = 4;
    public const int Mask = 3;

    public static int FromBlock(int blockCoord) => blockCoord >> 2;

    public static int QuartLocal(int blockCoord) => blockCoord & 3;

    public static int ToBlock(int quart) => quart << 2;

    public static int FromSection(int section) => section << 2;

    public static int ToSection(int quart) => quart >> 2;
}
