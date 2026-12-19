using MinecraftDotNet.Core;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Phys;
using Xunit;

namespace MinecraftDotNet.Tests;

public class Vec3iBlockPosHelpersTests
{
    [Fact]
    public void Vec3i_distances_match_java()
    {
        var a = new Vec3i(0, 0, 0);
        var b = new Vec3i(3, 4, 0);
        Assert.Equal(25.0, a.DistSqr(b));
        Assert.Equal(7, a.DistManhattan(b));
        Assert.Equal(4, a.DistChessboard(b));
        Assert.True(a.DiffersHorizontally(b));
        Assert.False(a.DiffersHorizontally(new Vec3i(0, 9, 0)));
        Assert.True(a.CloserThan(b, 6.0));
        Assert.False(a.CloserThan(b, 5.0)); // distSqr == square, strict <
        // center: (0.5,0.5,0.5) to (0.5,0.5,0.5) = 0
        Assert.Equal(0.0, a.DistToCenterSqr(0.5, 0.5, 0.5));
        Assert.Equal(0.75, a.DistToCenterSqr(0.0, 0.0, 0.0));
        Assert.True(a.CloserToCenterThan(new Vec3(0.5, 0.5, 0.5), 0.1));
    }

    [Fact]
    public void Vec3i_cross_and_toMutable()
    {
        Assert.Equal(new Vec3i(0, 0, 1), new Vec3i(1, 0, 0).Cross(new Vec3i(0, 1, 0)));
        Assert.Equal(new BlockPos(0, 0, 1), new BlockPos(1, 0, 0).Cross(new Vec3i(0, 1, 0)));
        var m = new Vec3i(1, 2, 3).ToMutable();
        Assert.Equal(1, m.X);
        m.SetX(9);
        Assert.Equal(9, m.X);
    }

    [Fact]
    public void BlockPos_clampLocationWithin()
    {
        var p = new BlockPos(10, 64, -5);
        Vec3 c = p.ClampLocationWithin(new Vec3(0.0, 100.0, -4.5));
        Assert.Equal((double)(10 + 1.0E-5F), c.X, 9);
        Assert.Equal((double)(64 + 1.0 - 1.0E-5F), c.Y, 9);
        Assert.Equal(-4.5, c.Z);
    }

    [Fact]
    public void BlockPos_betweenClosed_aabb_and_boundingBox()
    {
        var box = new AABB(0.5, 0.5, 0.5, 1.5, 1.5, 1.5);
        var list = BlockPos.BetweenClosed(box).Select(p => p.Immutable()).ToList();
        Assert.Equal(8, list.Count);
        Assert.Contains(new BlockPos(0, 0, 0), list);
        Assert.Contains(new BlockPos(1, 1, 1), list);

        var bb = new MinecraftDotNet.World.Level.LevelGen.Structure.BoundingBox(0, 0, 0, 1, 0, 0);
        var list2 = BlockPos.BetweenClosedStream(bb).Select(p => p.Immutable()).ToList();
        Assert.Equal(2, list2.Count);
    }

    [Fact]
    public void BlockPos_betweenCornersInDirection_covers_box()
    {
        var list = BlockPos.BetweenCornersInDirection(new BlockPos(0, 0, 0), new BlockPos(1, 1, 1), new Vec3(1, 0, 0))
            .Select(p => p.Immutable()).ToList();
        Assert.Equal(8, list.Count);
        Assert.Equal(8, list.Distinct().Count());
        Assert.Equal(new BlockPos(0, 0, 0), list[0]);
    }

    [Fact]
    public void BlockPos_randomBetweenClosed_respects_limit_and_range()
    {
        var rand = RandomSource.Create(42);
        var list = BlockPos.RandomBetweenClosed(rand, 5, 0, 0, 0, 1, 1, 1)
            .Select(p => p.Immutable()).ToList();
        Assert.Equal(5, list.Count);
        Assert.All(list, p => Assert.True(p.X is 0 or 1));
        var cube = BlockPos.RandomInCube(RandomSource.Create(1), 3, new BlockPos(0, 0, 0), 2).ToList();
        Assert.Equal(3, cube.Count);
        Assert.All(cube, p => Assert.True(Math.Abs(p.X) <= 2));
    }

    [Fact]
    public void Mth_batch2_helpers()
    {
        Assert.Equal(0.5, Mth.InvSqrt(4.0));
        Assert.Equal(0.5f, Mth.InvSqrt(4.0f), 6);
        var r = RandomSource.Create(0);
        Assert.Equal(5, Mth.NextInt(r, 5, 5));
        Assert.Equal(5.0f, Mth.NextFloat(r, 5f, 5f));
        Assert.Equal(5.0, Mth.NextDouble(r, 5.0, 5.0));
        Assert.InRange(Mth.RandomBetweenInclusive(RandomSource.Create(0), 0, 10), 0, 10);
        Assert.Equal(new Vec3(2.0, 0.0, 0.0), Mth.Lerp(0.5, new Vec3(0.0, 0.0, 0.0), new Vec3(4.0, 0.0, 0.0)));
        Assert.True(Mth.RayIntersectsAabb(new Vec3(0.5, 0.5, 0.5), new Vec3(1, 0, 0), new AABB(0, 0, 0, 1, 1, 1)));
        Assert.False(Mth.RayIntersectsAabb(new Vec3(5.5, 0.5, 0.5), new Vec3(1, 0, 0), new AABB(0, 0, 0, 1, 1, 1)));
        Assert.Equal(7, Mth.GetInt("7", 9));
        Assert.Equal(9, Mth.GetInt("abc", 9));
        Assert.Equal(9, Mth.GetInt(null, 9));
        // NumberUtils.toInt uses Integer.parseInt only: no trimming, float, or hex.
        Assert.Equal(9, Mth.GetInt(" 7", 9));
        Assert.Equal(9, Mth.GetInt("7 ", 9));
        Assert.Equal(9, Mth.GetInt("7.5", 9));
        Assert.Equal(9, Mth.GetInt("0x10", 9));
        Assert.Equal(9, Mth.GetInt("", 9));
        Assert.Equal(9, Mth.GetInt("+", 9));
        Assert.Equal(9, Mth.GetInt("-", 9));
        Assert.Equal(7, Mth.GetInt("+7", 9));
        Assert.Equal(2147483647, Mth.GetInt("2147483647", 9));
        Assert.Equal(-2147483648, Mth.GetInt("-2147483648", 9));
        Assert.Equal(9, Mth.GetInt("2147483648", 9));
        Assert.Equal(9, Mth.GetInt("-2147483649", 9));
        Assert.Equal(7, Mth.GetInt("\u0667", 9));
        Assert.Equal(7, Mth.GetInt("\uFF17", 9));
        Assert.Equal(7, Mth.GetInt("+\u0667", 9));
        Assert.Equal(6, Mth.MulAndTruncate(3, 2, 4));
        Assert.Equal(new[] { 2, 3, 1, 4, 0 }, Mth.OutFromOrigin(2, 0, 4));
        Assert.Throws<ArgumentException>(() => Mth.OutFromOrigin(0, 5, 4).ToList());
        Guid g = Mth.CreateInsecureUUID(RandomSource.Create(0));
        Assert.Equal('4', g.ToString()[14]); // version nibble: Java sets version 4 in most
    }
}
