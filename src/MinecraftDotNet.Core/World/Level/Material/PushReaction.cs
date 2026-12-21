namespace MinecraftDotNet.World.Level.Material;

/// <summary>
/// Piston reaction of a block. Port of the Java 26.3
/// <c>net.minecraft.world.level.material.PushReaction</c> enum.
/// </summary>
/// <remarks>
/// C# member names map to Java constants as follows:
/// <see cref="PushPull"/> = <c>PUSH_PULL</c>, <see cref="Push"/> = <c>PUSH</c>,
/// <see cref="Popped"/> = <c>POPPED</c>, <see cref="Immoveable"/> = <c>IMMOVEABLE</c>,
/// and <see cref="IgnoreEntity"/> = <c>IGNORE_ENTITY</c>.
/// </remarks>
public enum PushReaction
{
    PushPull,
    Push,
    Popped,
    Immoveable,
    IgnoreEntity,
}
