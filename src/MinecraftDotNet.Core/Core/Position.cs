namespace MinecraftDotNet.Core;

/// <summary>
/// A position in double coordinates.
/// Port of the Java 26.3 <c>net.minecraft.core.Position</c>.
/// Java accessors <c>x()</c>, <c>y()</c>, <c>z()</c> are C# properties.
/// </summary>
public interface Position
{
    double X { get; }

    double Y { get; }

    double Z { get; }
}
