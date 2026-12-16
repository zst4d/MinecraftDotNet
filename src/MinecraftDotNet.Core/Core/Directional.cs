namespace MinecraftDotNet.Core;

/// <summary>
/// Something with a unit step along each axis.
/// Port of the Java 26.3 <c>net.minecraft.core.Directional</c>.
/// </summary>
public interface Directional
{
    int GetStepX();

    int GetStepY();

    int GetStepZ();

    Vec3i GetStep();
}
