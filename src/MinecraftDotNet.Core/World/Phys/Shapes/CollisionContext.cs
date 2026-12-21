using MinecraftDotNet.Core;

namespace MinecraftDotNet.World.Phys.Shapes;

/// <summary>
/// Collision context used when querying block shapes.
/// Partial port of the Java 26.3 <c>net.minecraft.world.phys.shapes.CollisionContext</c>.
/// </summary>
/// <remarks>
/// Ported: the empty contexts (with and without fluid collisions), descending,
/// placement, above checks and the always-collide-with-fluid flag. Entity, item
/// and collision-getter overloads are deferred until those systems are ported.
/// </remarks>
public interface CollisionContext
{
    static CollisionContext Empty() => EmptyCollisionContext.WithoutFluidCollisions;

    static CollisionContext EmptyWithFluidCollisions() => EmptyCollisionContext.WithFluidCollisions;

    bool IsDescending();

    bool IsAbove(VoxelShape shape, BlockPos pos, bool defaultValue);

    bool AlwaysCollideWithFluid();

    bool IsPlacement() => false;

    private sealed class EmptyCollisionContext : CollisionContext
    {
        public static readonly EmptyCollisionContext WithoutFluidCollisions = new(false);
        public static readonly EmptyCollisionContext WithFluidCollisions = new(true);

        private readonly bool _alwaysCollideWithFluid;

        private EmptyCollisionContext(bool alwaysCollideWithFluid)
        {
            _alwaysCollideWithFluid = alwaysCollideWithFluid;
        }

        public bool IsDescending() => false;

        public bool IsAbove(VoxelShape shape, BlockPos pos, bool defaultValue) => defaultValue;

        public bool AlwaysCollideWithFluid() => _alwaysCollideWithFluid;

        public bool IsPlacement() => false;
    }
}
