using MinecraftDotNet.Core;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Phys;
using Xunit;

namespace MinecraftDotNet.Tests;

public class Batch3HelpersTests
{
    [Fact]
    public void Direction_byName_valueOf_yRot()
    {
        Assert.Same(Direction.North, Direction.ByName("north"));
        Assert.Null(Direction.ByName("nope"));
        Assert.Null(Direction.ByName(null));
        Assert.Same(Direction.East, Direction.ValueOf("EAST"));
        Assert.Throws<ArgumentException>(() => Direction.ValueOf("nope"));
        Assert.Equal(Direction.South, Direction.FromYRot(0));
        Assert.Equal(Direction.West, Direction.FromYRot(90));
        Assert.Equal(Direction.North, Direction.FromYRot(180));
        Assert.Equal(Direction.East, Direction.FromYRot(270));
        Assert.Equal(Direction.East, Direction.FromYRot(-90));
        Assert.Equal(180f, Direction.North.ToYRot());
        Assert.Equal(0f, Direction.South.ToYRot());
        Assert.Equal(180f, Direction.GetYRot(Direction.North));
        Assert.Throws<InvalidOperationException>(() => Direction.GetYRot(Direction.Up));
        Assert.True(Direction.South.IsFacingAngle(0f));
        Assert.False(Direction.North.IsFacingAngle(0f));
        Assert.Equal(new Vec3(0, 0, -1), Direction.North.GetUnitVec3());
        Assert.Same(Direction.Axis.X, Direction.Axis.ByName("x"));
        Assert.Same(Direction.Axis.Y, Direction.Axis.ValueOf("Y"));
        Assert.Same(Direction.Plane.Horizontal, Direction.Axis.X.GetPlane());
        Assert.Same(Direction.Plane.Vertical, Direction.Axis.Y.GetPlane());
        Assert.Equal("HORIZONTAL", Direction.Plane.Horizontal.ToString());
        Assert.Equal("VERTICAL", Direction.Plane.Vertical.ToString());
        Assert.Same(Direction.Plane.Horizontal, Direction.Plane.ValueOf("HORIZONTAL"));
        Assert.Same(Direction.Plane.Vertical, Direction.Plane.ValueOf("VERTICAL"));
        Assert.Throws<ArgumentException>(() => Direction.Plane.ValueOf("Horizontal"));
        Assert.True(Direction.Axis.Z.Choose(true, false, true));
        Assert.False(Direction.Axis.Y.Choose(true, false, true));
        Assert.Same(Direction.East, Direction.Get(Direction.AxisDirection.Positive, Direction.Axis.X));
    }

    [Fact]
    public void Direction_plane_and_axisStepOrder()
    {
        Assert.Equal(4, Direction.Plane.Horizontal.Length());
        Assert.Equal(2, Direction.Plane.Vertical.Length());
        Assert.True(Direction.Plane.Horizontal.Test(Direction.North));
        Assert.False(Direction.Plane.Horizontal.Test(Direction.Up));
        Assert.False(Direction.Plane.Horizontal.Test(null));
        Assert.Equal(new[] { Direction.North, Direction.East, Direction.South, Direction.West },
            Direction.Plane.Horizontal.ToArray());
        Assert.Contains(Direction.Plane.Vertical.ToArray(), d => d == Direction.Up);
        var order = Direction.AxisStepOrder(new Vec3(5, 0, 1));
        Assert.Equal(new[] { Direction.Axis.Y, Direction.Axis.X, Direction.Axis.Z }, order);
        var order2 = Direction.AxisStepOrder(new Vec3(1, 0, 5));
        Assert.Equal(new[] { Direction.Axis.Y, Direction.Axis.Z, Direction.Axis.X }, order2);
        Assert.Contains(Direction.Values, d => d == Direction.GetRandom(RandomSource.Create(0)));
        var shuffled = Direction.AllShuffled(RandomSource.Create(0));
        Assert.Equal(6, shuffled.Distinct().Count());
        Assert.Equal(Direction.GetApproximateNearest(new Vec3(0, 0, -1)), Direction.North);
    }

    [Fact]
    public void Rotation_mirror_octahedral_random()
    {
        Assert.Equal(OctahedralGroup.Identity, Rotation.None.RotationGroup);
        Assert.Equal(OctahedralGroup.Rot90YNeg, Rotation.Clockwise90.RotationGroup);
        Assert.Equal(OctahedralGroup.Rot180FaceXZ, Rotation.Clockwise180.RotationGroup);
        Assert.Equal(OctahedralGroup.Rot90YPos, Rotation.CounterClockwise90.RotationGroup);
        Assert.Same(Rotation.Clockwise90, Rotation.ById(1));
        Assert.Same(Rotation.None, Rotation.ById(4));
        Assert.Same(Rotation.CounterClockwise90, Rotation.ById(-1));
        Assert.Same(Rotation.Clockwise90, Rotation.ByName("clockwise_90"));
        Assert.Same(Rotation.Clockwise180, Rotation.ValueOf("CLOCKWISE_180"));
        Assert.Equal(4, Rotation.GetShuffled(RandomSource.Create(0)).Distinct().Count());

        Assert.Equal(OctahedralGroup.Identity, Mirror.None.RotationGroup);
        Assert.Equal(OctahedralGroup.InvertZ, Mirror.LeftRight.RotationGroup);
        Assert.Equal(OctahedralGroup.InvertX, Mirror.FrontBack.RotationGroup);
        Assert.Same(Mirror.LeftRight, Mirror.ByName("left_right"));
        Assert.Same(Mirror.FrontBack, Mirror.ValueOf("FRONT_BACK"));
    }

    [Fact]
    public void SectionPos_chunk_helpers()
    {
        var sp = SectionPos.Of(new ChunkPos(3, -2), 5);
        Assert.Equal(3, sp.X); Assert.Equal(5, sp.Y); Assert.Equal(-2, sp.Z);
        Assert.Equal(new ChunkPos(3, -2), sp.Chunk());
        Assert.Equal(ChunkPos.Pack(3, -2), SectionPos.SectionToChunk(sp.AsLong()));
        var around = SectionPos.AroundChunk(new ChunkPos(0, 0), 0, 2, 3).ToList();
        Assert.Equal(2, around.Count);
        Assert.All(around, s => Assert.Equal(0, s.X));
    }

    [Fact]
    public void Identifier_withPathFunc_and_resolveAgainst()
    {
        var id = Identifier.Parse("minecraft:stone");
        Assert.Equal("minecraft:bricks", id.WithPath(p => p.Replace("stone", "bricks")).ToString());
        string root = Path.GetTempPath();
        string expected = Path.GetFullPath(Path.Combine(root, "minecraft", "stone"));
        Assert.Equal(expected, id.ResolveAgainst(root));
        // The returned path is the Java Path.resolve result: keeps . and ..,
        // removes redundant and trailing separators.
        var inside = Identifier.WithDefaultNamespace("a/../b");
        Assert.Equal(Path.Combine(root, "minecraft", "a", "..", "b"), inside.ResolveAgainst(root));
        Assert.Equal(
            Path.Combine(root, "minecraft", "a", "b"),
            Identifier.WithDefaultNamespace("a//b/").ResolveAgainst(root));
        Assert.Equal(
            Path.Combine(root, "minecraft", "a", ".."),
            Identifier.WithDefaultNamespace("a/../").ResolveAgainst(root));
        Assert.Equal(
            Path.Combine(root, "minecraft", "."),
            Identifier.WithDefaultNamespace("./").ResolveAgainst(root));
        string trailingRoot = Path.Combine(root, "nested") + Path.DirectorySeparatorChar;
        Assert.Equal(
            Path.Combine(root, "nested", "minecraft", "stone"),
            id.ResolveAgainst(trailingRoot));
        var evil = Identifier.FromNamespaceAndPath("minecraft", "..");
        // ".." path is valid identifier chars; resolution escapes? root/minecraft/.. = root -> allowed (equal root prefix check)
        // namespace ".." is invalid, so use path traversal via valid ".." segments:
        var trav = Identifier.WithDefaultNamespace("a/../../../outside");
        Assert.Throws<InvalidOperationException>(() => trav.ResolveAgainst(root));
        _ = evil;
    }

    [Fact]
    public void StringRepresentable_byName_defaults()
    {
        Assert.Same(Direction.North, StringRepresentable.ByName(Direction.Values, "north", Direction.Up));
        Assert.Same(Direction.Up, StringRepresentable.ByName(Direction.Values, "nope", Direction.Up));
        Assert.Same(Direction.Up, StringRepresentable.ByName(Direction.Values, null, () => Direction.Up));
    }
}
