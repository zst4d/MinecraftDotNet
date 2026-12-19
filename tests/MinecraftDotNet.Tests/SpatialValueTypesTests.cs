using MinecraftDotNet.Core;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.LevelGen.Structure;
using MinecraftDotNet.World.Phys;
using Xunit;

namespace MinecraftDotNet.Tests;

public class SpatialValueTypesTests
{
    [Fact]
    public void Vec3_basic_arithmetic_and_rotation()
    {
        Vec3 vec = new(1.0, 2.0, 3.0);
        Assert.Equal(1.0, vec.X);
        Assert.Equal(2.0, vec.Y);
        Assert.Equal(3.0, vec.Z);
        Assert.Equal(new Vec3(2.0, 4.0, 6.0), vec.Add(vec));
        Assert.Equal(new Vec3(0.0, 0.0, 0.0), vec.Subtract(vec));
        Assert.Equal(new Vec3(2.0, 4.0, 6.0), vec.Scale(2.0));
        Assert.Equal(new Vec3(-1.0, -2.0, -3.0), vec.Reverse());
        Assert.Equal(new Vec3(-1.0, -2.0, -3.0), vec.Multiply(-1.0, -1.0, -1.0));
        Assert.Equal(new Vec3(1.0, 0.0, 3.0), vec.Horizontal());
        Assert.Equal(14.0, vec.Dot(vec));
        Assert.Equal(new Vec3(-3.0, 6.0, -3.0), new Vec3(1.0, 2.0, 3.0).Cross(new Vec3(4.0, 5.0, 6.0)));
        Assert.Equal(new Vec3(-3.0, 2.0, 1.0), new Vec3(1.0, 2.0, 3.0).RotateClockwise90());
        Assert.Equal(new Vec3(1.0, 2.0, 3.0), new Vec3(1.0, 2.0, 3.0).ZRot(0.0F));
        Vec3 yRot = new Vec3(1.0, 2.0, 3.0).YRot((float)(Math.PI / 2));
        Assert.Equal(3.0, yRot.X, 4);
        Assert.Equal(2.0, yRot.Y, 4);
        Assert.Equal(-1.0, yRot.Z, 4);
        Vec3 xRot = new Vec3(1.0, 2.0, 3.0).XRot((float)(Math.PI / 2));
        Assert.Equal(1.0, xRot.X, 4);
        Assert.Equal(3.0, xRot.Y, 4);
        Assert.Equal(-2.0, xRot.Z, 4);
    }

    [Fact]
    public void Vec3_distance_closer_lerp_and_projection()
    {
        Vec3 a = new(1.0, 2.0, 3.0);
        Vec3 b = new(4.0, 6.0, 3.0);
        Assert.Equal(5.0, a.DistanceTo(b), 12);
        Assert.Equal(25.0, a.DistanceToSqr(b), 12);
        Assert.Equal(25.0, a.DistanceToSqr(4.0, 6.0, 3.0), 12);
        Assert.True(a.CloserThan(new FixedPosition(1.0, 2.0, 3.1), 1.0));
        Assert.False(a.CloserThan(new FixedPosition(10.0, 2.0, 3.0), 1.0));
        Assert.True(a.CloserThan(new Vec3(4.0, 2.1, 3.0), 4.0, 0.5));
        Assert.False(a.CloserThan(new Vec3(4.0, 2.6, 3.0), 4.0, 0.5));
        Assert.Equal(new Vec3(2.5, 4.0, 3.0), a.Lerp(b, 0.5));
        Vec3 projected = a.ProjectedOn(new Vec3(1.0, 0.0, 0.0));
        Assert.Equal(new Vec3(1.0, 0.0, 0.0), projected);
        Assert.Equal(new Vec3(0.0, 0.0, 0.0), a.ProjectedOn(new Vec3(0.0, 0.0, 0.0)));
    }

    [Fact]
    public void Vec3_equality_matches_java_double_semantics()
    {
        Assert.Equal(new Vec3(0.0, 0.0, 0.0), new Vec3(-0.0, 0.0, 0.0).Add(0.0));
        Assert.NotEqual(new Vec3(0.0, 0.0, 0.0), new Vec3(-0.0, 0.0, 0.0));
        Assert.NotEqual(new Vec3(0.0, 0.0, 0.0).GetHashCode(), new Vec3(-0.0, 0.0, 0.0).GetHashCode());
        Assert.Equal(new Vec3(double.NaN, 0.0, 0.0), new Vec3(double.NaN, 0.0, 0.0));
        Assert.Equal(new Vec3(double.NaN, 0.0, 0.0).GetHashCode(), new Vec3(double.NaN, 0.0, 0.0).GetHashCode());
        Assert.Equal("(1.0, 2.0, 3.0)", new Vec3(1.0, 2.0, 3.0).ToString());
        Assert.Equal("(1.0E7, 1.0E-4, -0.0)", new Vec3(1e7, 1e-4, -0.0).ToString());
    }

    private sealed record FixedPosition(double X, double Y, double Z) : Position;

    [Fact]
    public void Aabb_normalizes_and_math_operations()
    {
        AABB box = new(2.0, 3.0, 4.0, 0.0, 1.0, 2.0);
        Assert.Equal(0.0, box.MinX);
        Assert.Equal(2.0, box.MaxX);
        Assert.Equal(1.0, box.MinY);
        Assert.Equal(3.0, box.MaxY);
        Assert.Equal(2.0, box.MinZ);
        Assert.Equal(4.0, box.MaxZ);
        Assert.Equal(2.0, box.GetXSize());
        Assert.Equal(2.0, box.GetYSize());
        Assert.Equal(2.0, box.GetZSize());
        Assert.Equal(2.0, box.GetSize());
        Assert.Equal(new Vec3(1.0, 2.0, 3.0), box.GetCenter());
        Assert.Equal(new Vec3(1.0, 1.0, 3.0), box.GetBottomCenter());

        AABB expanded = new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).ExpandTowards(1.0, 2.0, 3.0);
        Assert.Equal(new AABB(0.0, 0.0, 0.0, 2.0, 3.0, 4.0), expanded);
        Assert.Equal(new AABB(-1.0, -1.0, -1.0, 2.0, 2.0, 2.0), new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Inflate(1.0));
        Assert.Equal(new AABB(0.5, 0.5, 0.5, 0.5, 0.5, 0.5), new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Inflate(-0.5));
        Assert.True(new AABB(0.0, 0.0, 0.0, 2.0, 2.0, 2.0).Intersects(new AABB(1.0, 1.0, 1.0, 3.0, 3.0, 3.0)));
        Assert.False(new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Intersects(new AABB(1.0, 1.0, 1.0, 2.0, 2.0, 2.0)));
        Assert.True(new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Contains(new Vec3(0.0, 0.0, 0.0)));
        Assert.False(new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Contains(new Vec3(1.0, 0.5, 0.5)));
        Assert.Equal(new AABB(1.0, 1.0, 1.0, 3.0, 3.0, 3.0), new AABB(0.0, 0.0, 0.0, 2.0, 2.0, 2.0).Move(1.0, 1.0, 1.0));
        Assert.Equal(new AABB(0.5, 0.5, 0.5, 1.5, 1.5, 1.5), new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).Move(new Vec3(0.5, 0.5, 0.5)));
        Assert.Equal(new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0), AABB.EncapsulatingFullBlocks(new BlockPos(0, 0, 0), new BlockPos(0, 0, 0)));
    }

    [Fact]
    public void Aabb_clip_and_collision()
    {
        AABB unit = new(0.0, 0.0, 0.0, 1.0, 1.0, 1.0);
        Assert.Equal(new Vec3(0.0, 0.5, 0.5), unit.Clip(new Vec3(-1.0, 0.5, 0.5), new Vec3(2.0, 0.5, 0.5)));
        Assert.Equal(new Vec3(1.0, 0.5, 0.5), unit.Clip(new Vec3(2.0, 0.5, 0.5), new Vec3(-1.0, 0.5, 0.5)));
        Assert.Null(unit.Clip(new Vec3(-1.0, 2.0, 0.5), new Vec3(2.0, 2.0, 0.5)));
        Assert.Equal(new Vec3(0.0, 0.0, 0.0), unit.Clip(new Vec3(-1.0, -1.0, -1.0), new Vec3(2.0, 2.0, 2.0)));

        AABB outer = new(-0.5, -0.5, -0.5, 0.5, 0.5, 0.5);
        AABB target = new(1.0, 0.0, 0.0, 2.0, 1.0, 1.0);
        AABB targetAbove = new(0.0, 1.0, 0.0, 1.0, 2.0, 1.0);
        Assert.True(outer.CollidedAlongVector(new Vec3(0.0, 3.0, 0.0), [targetAbove]));
        Assert.True(outer.CollidedAlongVector(new Vec3(3.0, 0.0, 0.0), [target]));
        Assert.False(outer.CollidedAlongVector(new Vec3(-3.0, 0.0, 0.0), [target]));
    }

    [Fact]
    public void Aabb_equality_hash_and_next_deflated()
    {
        AABB box = new(0.0, 0.0, 0.0, 1.0, 1.0, 1.0);
        Assert.Equal(box, new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0));
        Assert.Equal(box.GetHashCode(), new AABB(0.0, 0.0, 0.0, 1.0, 1.0, 1.0).GetHashCode());
        Assert.NotEqual(box, new AABB(-0.0, 0.0, 0.0, 1.0, 1.0, 1.0));
        Assert.Equal("AABB[0.0, 0.0, 0.0] -> [1.0, 1.0, 1.0]", box.ToString());
        Assert.Equal(
            "AABB[1.23E-4, 1.0E-4, -0.0] -> [1.0E7, 123456.0, 1.2345E7]",
            new AABB(0.000123, 1e-4, -0.0, 1e7, 123456.0, 12345000.0).ToString());
        AABB deflated = box.NextDeflated();
        Assert.Equal(double.Epsilon, deflated.MinX);
        Assert.Equal(double.Epsilon, deflated.MinY);
        Assert.Equal(double.Epsilon, deflated.MinZ);
        Assert.True(deflated.MaxX < 1.0);
    }

    [Fact]
    public void Bounding_box_normalizes_and_value_mutators_return_new_values()
    {
        BoundingBox box = new(5, 4, 3, 1, 2, 1);
        Assert.Equal(1, box.MinX);
        Assert.Equal(2, box.MinY);
        Assert.Equal(1, box.MinZ);
        Assert.Equal(5, box.MaxX);
        Assert.Equal(4, box.MaxY);
        Assert.Equal(3, box.MaxZ);

        BoundingBox original = new(0, 0, 0, 1, 1, 1);
        BoundingBox encapsulated = original.Encapsulate(new BlockPos(4, -1, 2));
        Assert.Equal(new BoundingBox(0, 0, 0, 1, 1, 1), original);
        Assert.Equal(new BoundingBox(0, -1, 0, 4, 1, 2), encapsulated);
        Assert.Equal(new BoundingBox(1, 1, 1, 2, 2, 2), original.Move(1, 1, 1));
        Assert.Equal(new BoundingBox(1, 1, 1, 2, 2, 2), original.Moved(1, 1, 1));
        Assert.Equal(new BoundingBox(-1, -1, -1, 2, 2, 2), original.InflatedBy(1));
        Assert.Equal(new BlockPos(1, 1, 1), original.GetCenter());
        Assert.Equal(new Vec3i(1, 1, 1), original.GetLength());
        Assert.Equal(2, original.GetXSpan());
        Assert.True(original.IsInside(new BlockPos(1, 1, 1)));
        Assert.False(original.IsInside(new BlockPos(2, 1, 1)));
        Assert.True(original.Intersects(new BoundingBox(1, 1, 1, 2, 2, 2)));
        Assert.False(original.Intersects(new BoundingBox(2, 2, 2, 3, 3, 3)));
    }

    [Fact]
    public void Bounding_box_encapsulation_orientation_corners_and_chunks()
    {
        Assert.Null(BoundingBox.EncapsulatingPositions([]));
        Assert.Equal(
            new BoundingBox(1, 2, 3, 4, 5, 6),
            BoundingBox.EncapsulatingPositions([new BlockPos(1, 2, 3), new BlockPos(4, 5, 6)]));
        Assert.Null(BoundingBox.EncapsulatingBoxes([]));
        Assert.Equal(
            new BoundingBox(0, 0, 0, 5, 6, 7),
            BoundingBox.EncapsulatingBoxes([new BoundingBox(1, 2, 3, 4, 5, 6), new BoundingBox(0, 0, 0, 5, 6, 7)]));

        BoundingBox oriented = BoundingBox.OrientBox(10, 20, 30, 1, 2, 3, 4, 5, 6, Direction.North);
        Assert.Equal(new BoundingBox(11, 22, 28, 14, 26, 33), oriented);
        Assert.Equal(
            new BoundingBox(10, 20, 30, 13, 24, 35),
            BoundingBox.OrientBox(10, 20, 30, 0, 0, 0, 4, 5, 6, Direction.South));
        Assert.Equal(
            new BoundingBox(5, 20, 31, 10, 24, 34),
            BoundingBox.OrientBox(10, 20, 30, 1, 0, 0, 4, 5, 6, Direction.West));
        Assert.Equal(
            new BoundingBox(10, 20, 30, 15, 24, 33),
            BoundingBox.OrientBox(10, 20, 30, 0, 0, 0, 4, 5, 6, Direction.East));

        List<(int X, int Y, int Z)> corners = [];
        new BoundingBox(0, 0, 0, 1, 1, 1).ForAllCorners(pos => corners.Add((pos.X, pos.Y, pos.Z)));
        Assert.Equal(
            [(1, 1, 1), (0, 1, 1), (1, 0, 1), (0, 0, 1), (1, 1, 0), (0, 1, 0), (1, 0, 0), (0, 0, 0)],
            corners);

        List<ChunkPos> chunks = new BoundingBox(0, 0, 0, 32, 0, 16).IntersectingChunks().ToList();
        Assert.Equal([new ChunkPos(0, 0), new ChunkPos(1, 0), new ChunkPos(2, 0), new ChunkPos(0, 1), new ChunkPos(1, 1), new ChunkPos(2, 1)], chunks);
        Assert.Equal(
            "BoundingBox{minX=0, minY=0, minZ=0, maxX=1, maxY=1, maxZ=1}",
            new BoundingBox(0, 0, 0, 1, 1, 1).ToString());
    }

    [Fact]
    public void Chunk_pos_pack_geometry_and_validation()
    {
        ChunkPos pos = new(-1, 2);
        long packed = pos.Pack();
        Assert.Equal(12884901887L, packed);
        Assert.Equal(packed, ChunkPos.Pack(-1, 2));
        Assert.Equal(pos, ChunkPos.Unpack(packed));
        Assert.Equal(-1, ChunkPos.GetX(packed));
        Assert.Equal(2, ChunkPos.GetZ(packed));
        Assert.Equal("[-1, 2]", pos.ToString());
        Assert.Equal(new ChunkPos(-1, 2), ChunkPos.Containing(new BlockPos(-1, 64, 40)));
        Assert.Equal(new BlockPos(-16, 0, 32), pos.GetWorldPosition());
        Assert.Equal(-16, pos.GetMinBlockX());
        Assert.Equal(-1, pos.GetMaxBlockX());
        Assert.Equal(32, pos.GetMinBlockZ());
        Assert.Equal(47, pos.GetMaxBlockZ());
        Assert.Equal(-8, pos.GetMiddleBlockX());
        Assert.Equal(40, pos.GetMiddleBlockZ());
        Assert.Equal(new BlockPos(-8, 70, 40), pos.GetMiddleBlockPosition(70));
        Assert.True(pos.Contains(new BlockPos(-16, -100, 47)));
        Assert.False(pos.Contains(new BlockPos(0, 0, 32)));
        Assert.Equal(-1, pos.GetRegionX());
        Assert.Equal(0, pos.GetRegionZ());
        Assert.Equal(31, pos.GetRegionLocalX());
        Assert.Equal(2, pos.GetRegionLocalZ());
        Assert.Equal(new ChunkPos(-32, 0), ChunkPos.MinFromRegion(-1, 0));
        Assert.Equal(new ChunkPos(-1, 31), ChunkPos.MaxFromRegion(-1, 0));
        Assert.Equal(3, new ChunkPos(0, 0).GetChessboardDistance(new ChunkPos(3, -2)));
        Assert.Equal(10, new ChunkPos(0, 0).DistanceSquared(new ChunkPos(1, 3)));
        Assert.Equal(3, new ChunkPos(0, 0).GetChessboardDistance(1, -3));
        Assert.Equal(10, new ChunkPos(0, 0).DistanceSquared(ChunkPos.Pack(3, 1)));
        Assert.Equal(new ChunkPos(5, 3), ChunkPos.Unpack(ChunkPos.FromSectionNode(SectionPos.AsLong(5, 0, 3))));
        Assert.Equal(ChunkPos.Pack(-1, 2), ChunkPos.Pack(new BlockPos(-1, 0, 32)));

        Assert.True(ChunkPos.IsValid(1048485, -1048485));
        Assert.False(ChunkPos.IsValid(1048486, 0));
        Assert.False(ChunkPos.IsValid(0, -1048486));
        Assert.Equal(ChunkPos.Pack(1875066, 1875066), ChunkPos.InvalidChunkPos);
    }

    [Fact]
    public void Chunk_pos_range_closed_matches_java_order()
    {
        ChunkPos from = new(0, 0);
        ChunkPos to = new(2, 1);
        Assert.Equal(
            [new ChunkPos(0, 0), new ChunkPos(1, 0), new ChunkPos(2, 0), new ChunkPos(0, 1), new ChunkPos(1, 1), new ChunkPos(2, 1)],
            ChunkPos.RangeClosed(from, to).ToArray());
        Assert.Equal(
            [new ChunkPos(0, 0), new ChunkPos(-1, 0), new ChunkPos(0, -1), new ChunkPos(-1, -1)],
            ChunkPos.RangeClosed(from, new ChunkPos(-1, -1)).ToArray());
        Assert.Equal([from], ChunkPos.RangeClosed(from, from).ToArray());
        Assert.Equal(
            [new ChunkPos(-1, -1), new ChunkPos(0, -1), new ChunkPos(1, -1), new ChunkPos(-1, 0), new ChunkPos(0, 0), new ChunkPos(1, 0), new ChunkPos(-1, 1), new ChunkPos(0, 1), new ChunkPos(1, 1)],
            ChunkPos.RangeClosed(new ChunkPos(0, 0), 1).ToArray());
        Assert.Equal(new ChunkPos(0, 0).GetHashCode(), ChunkPos.Hash(0, 0));
        Assert.Equal(ChunkPos.Hash(-123, 456), new ChunkPos(-123, 456).GetHashCode());
    }
}
