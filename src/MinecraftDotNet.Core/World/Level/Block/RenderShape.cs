namespace MinecraftDotNet.World.Level.Block;

/// <summary>
/// How a block is drawn. Port of the Java 26.3
/// <c>net.minecraft.world.level.block.RenderShape</c> enum.
/// </summary>
/// <remarks>
/// Java 26.3 has only <c>INVISIBLE</c> and <c>MODEL</c>. Java's older
/// <c>ENTITYBLOCK_ANIMATED</c> value does not exist in this version.
/// </remarks>
public enum RenderShape
{
    Invisible,
    Model,
}
