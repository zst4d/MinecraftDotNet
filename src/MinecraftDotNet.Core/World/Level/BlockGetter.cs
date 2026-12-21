using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level.Material;

namespace MinecraftDotNet.World.Level;

/// <summary>
/// Minimal read boundary for world lookups used by block and shape hooks.
/// Partial port of the Java 26.3 <c>net.minecraft.world.level.BlockGetter</c>.
/// </summary>
/// <remarks>
/// Ported: <see cref="GetFluidState"/>. Block-state, block-entity, light and
/// clip/raycast lookups depend on world/entity/item systems that are not ported
/// yet and remain deferred.
/// </remarks>
public interface BlockGetter
{
    FluidState GetFluidState(BlockPos pos);
}
