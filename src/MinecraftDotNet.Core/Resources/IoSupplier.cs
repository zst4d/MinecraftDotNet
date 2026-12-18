namespace MinecraftDotNet.Resources;

/// <summary>
/// Supplies a value, usually a resource stream. Port of the Java
/// <c>net.minecraft.server.packs.resources.IoSupplier</c>.
/// </summary>
public delegate T IoSupplier<out T>();
