using System.Text;
using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Util;

namespace MinecraftDotNet.World.Level.LevelGen;

/// <summary>
/// Creates seeded random sources from positions or names.
/// Port of the Java 26.3 <c>net.minecraft.world.level.levelgen.PositionalRandomFactory</c>.
/// </summary>
public interface PositionalRandomFactory
{
    RandomSource At(BlockPos pos)
    {
        ArgumentNullException.ThrowIfNull(pos);
        return At(pos.X, pos.Y, pos.Z);
    }

    RandomSource FromHashOf(Identifier name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return FromHashOf(name.ToString());
    }

    RandomSource FromHashOf(string name);

    RandomSource FromSeed(long seed);

    RandomSource At(int x, int y, int z);

    void ParityConfigString(StringBuilder sb);
}
