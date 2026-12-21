using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Material;

namespace MinecraftDotNet.World.Level;

/// <summary>
/// A block getter with no world contents.
/// Partial port of the Java 26.3 <c>net.minecraft.world.level.EmptyBlockGetter</c>.
/// </summary>
/// <remarks>
/// Ported: the singleton and empty fluid lookup. Block-state lookup
/// (<c>getBlockState</c>) needs <c>Blocks.AIR</c> and is deferred until block
/// bootstrap is ported.
/// </remarks>
public sealed class EmptyBlockGetter : BlockGetter
{
    public static readonly EmptyBlockGetter Instance = new();

    private EmptyBlockGetter()
    {
    }

    public FluidState GetFluidState(BlockPos pos) => Fluids.EMPTY.DefaultFluidState();

    public int GetMinY() => 0;

    public int GetHeight() => 0;
}
