namespace MinecraftDotNet.World.Phys;

/// <summary>
/// The result of a ray trace. Partial port of the Java 26.3
/// <c>net.minecraft.world.phys.HitResult</c>.
/// </summary>
/// <remarks>
/// Not yet ported: <c>distanceTo(Entity)</c>, which needs
/// <c>net.minecraft.world.entity.Entity</c>.
/// </remarks>
public abstract class HitResult
{
    protected readonly Vec3 Location;

    protected HitResult(Vec3 location)
    {
        Location = location;
    }

    /// <summary>Java <c>getType()</c>.</summary>
    public new abstract Type GetType();

    /// <summary>Java <c>getLocation()</c>.</summary>
    public Vec3 GetLocation() => Location;

    public enum Type
    {
        Miss,
        Block,
        Entity,
    }
}
