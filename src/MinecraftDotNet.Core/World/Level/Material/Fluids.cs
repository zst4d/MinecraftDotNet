namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// Built-in fluids. Partial port of the Java 26.3
/// <c>net.minecraft.world.level.material.Fluids</c>.
/// </summary>
/// <remarks>
/// Ported: <see cref="EMPTY"/>. Water and lava need the fluid registry and
/// flowing-fluid implementation, which are deferred.
/// </remarks>
public static class Fluids
{
    public static readonly Fluid EMPTY = new EmptyFluid();
}
