using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Resources;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level;
using MinecraftDotNet.World.Level.Block;
using MinecraftDotNet.World.Level.Block.State;
using MinecraftDotNet.World.Phys;
using MinecraftDotNet.World.Phys.Shapes;
using Xunit;

namespace MinecraftDotNet.Tests;

public class VoxelShapeTests
{
    private static ResourceKey<Block> BlockKey(string location) =>
        ResourceKey.Create(Registries.Block, Identifier.Parse(location));

    private sealed class StaticShapeBlock : Block
    {
        public StaticShapeBlock(ResourceKey<Block> id, VoxelShape shape)
            : base(id)
        {
            Shape = shape;
        }

        public VoxelShape Shape { get; set; }

        protected override VoxelShape GetShape(
            BlockState state,
            BlockGetter level,
            BlockPos pos,
            CollisionContext context) => Shape;
    }

    private static double[] Coords(DoubleList list)
    {
        var values = new double[list.Size];
        for (int i = 0; i < values.Length; i++)
        {
            values[i] = list.GetDouble(i);
        }

        return values;
    }

    private static double[] Coords(VoxelShape shape, Direction.Axis axis) =>
        Coords(shape.GetCoords(axis));

    private static void AssertCoords(VoxelShape shape, Direction.Axis axis, params double[] expected) =>
        Assert.Equal(expected, Coords(shape, axis));

    private static List<(int First, int Second, int Result)> CollectMerged(IndexMerger merger)
    {
        var result = new List<(int, int, int)>();
        Assert.True(merger.ForMergedIndexes((first, second, index) =>
        {
            result.Add((first, second, index));
            return true;
        }));
        return result;
    }

    [Fact]
    public void Shapes_empty_and_block_basics_match_java()
    {
        VoxelShape empty = Shapes.Empty();
        Assert.Same(empty, Shapes.Empty());
        Assert.True(empty.IsEmpty());
        Assert.Equal("EMPTY", empty.ToString());
        Assert.Equal(double.PositiveInfinity, empty.Min(Direction.Axis.X));
        Assert.Equal(double.NegativeInfinity, empty.Max(Direction.Axis.X));
        Assert.Throws<NotSupportedException>(() => empty.Bounds());
        Assert.Same(empty, empty.GetFaceShape(Direction.North));
        Assert.Same(empty, empty.SingleEncompassing());
        Assert.Null(empty.Clip(Vec3.Zero, new Vec3(1, 0, 0), BlockPos.ZERO));

        VoxelShape block = Shapes.Block();
        Assert.Same(block, Shapes.Block());
        Assert.False(block.IsEmpty());
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), block.Bounds());
        Assert.Equal("VoxelShape[AABB[0.0, 0.0, 0.0] -> [1.0, 1.0, 1.0]]", block.ToString());
        Assert.Same(block, block.GetFaceShape(Direction.North));
        Assert.Equal(0.0, block.Min(Direction.Axis.X));
        Assert.Equal(1.0, block.Max(Direction.Axis.Z));
        Assert.Same(block, Shapes.Create(new AABB(0, 0, 0, 1, 1, 1)));
        Assert.Same(block, Shapes.Create(0, 0, 0, 1, 1, 1));
    }

    [Fact]
    public void Shapes_box_validates_order_and_snaps_grid_coordinates()
    {
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => Shapes.Box(1, 0, 0, 0, 1, 1));
        Assert.Equal("The min values need to be smaller or equals to the max values", error.Message);

        Assert.Same(Shapes.Empty(), Shapes.Box(0, 0, 0, 0, 1, 1));
        Assert.Same(Shapes.Empty(), Shapes.Box(0, 0, 0, 1e-8, 1, 1));

        VoxelShape grid = Shapes.Box(0, 0, 0, 0.125, 0.25, 0.5);
        Assert.IsType<CubeVoxelShape>(grid);
        Assert.Equal(new AABB(0, 0, 0, 0.125, 0.25, 0.5), grid.Bounds());

        VoxelShape arbitrary = Shapes.Box(0.1, 0.2, 0.3, 0.4, 0.5, 0.6);
        Assert.IsType<ArrayVoxelShape>(arbitrary);
        Assert.Equal(new AABB(0.1, 0.2, 0.3, 0.4, 0.5, 0.6), arbitrary.Bounds());
        AssertCoords(arbitrary, Direction.Axis.X, 0.1, 0.4);
        AssertCoords(arbitrary, Direction.Axis.Y, 0.2, 0.5);
        AssertCoords(arbitrary, Direction.Axis.Z, 0.3, 0.6);
        Assert.Single(arbitrary.ToAabbs());
    }

    [Fact]
    public void BooleanOp_truth_tables_match_java()
    {
        var operations = new (BooleanOp Op, string Name, bool[] Expected)[]
        {
            (BooleanOp.False, "false", [false, false, false, false]),
            (BooleanOp.NotOr, "not_or", [true, false, false, false]),
            (BooleanOp.OnlySecond, "only_second", [false, true, false, false]),
            (BooleanOp.NotFirst, "not_first", [true, true, false, false]),
            (BooleanOp.OnlyFirst, "only_first", [false, false, true, false]),
            (BooleanOp.NotSecond, "not_second", [true, false, true, false]),
            (BooleanOp.NotSame, "not_same", [false, true, true, false]),
            (BooleanOp.NotAnd, "not_and", [true, true, true, false]),
            (BooleanOp.And, "and", [false, false, false, true]),
            (BooleanOp.Same, "same", [true, false, false, true]),
            (BooleanOp.Second, "second", [false, true, false, true]),
            (BooleanOp.Causes, "causes", [true, true, false, true]),
            (BooleanOp.First, "first", [false, false, true, true]),
            (BooleanOp.CausedBy, "caused_by", [true, false, true, true]),
            (BooleanOp.Or, "or", [false, true, true, true]),
            (BooleanOp.True, "true", [true, true, true, true]),
        };

        Assert.Equal(16, operations.Length);
        foreach ((BooleanOp op, string name, bool[] expected) in operations)
        {
            Assert.Equal(expected[0], op.Apply(false, false));
            Assert.Equal(expected[1], op.Apply(false, true));
            Assert.Equal(expected[2], op.Apply(true, false));
            Assert.Equal(expected[3], op.Apply(true, true));
            Assert.False(string.IsNullOrEmpty(name));
        }
    }

    [Fact]
    public void Join_Or_Equal_and_JoinIsNotEmpty_cover_empty_same_and_disjoint_shapes()
    {
        VoxelShape left = Shapes.Box(0, 0, 0, 0.5, 1, 1);
        VoxelShape right = Shapes.Box(0.6, 0, 0, 1, 1, 1);
        VoxelShape inner = Shapes.Box(0.1, 0, 0, 0.4, 1, 1);
        VoxelShape outer = Shapes.Box(0, 0, 0, 0.5, 1, 1);
        VoxelShape empty = Shapes.Empty();

        Assert.Same(left, Shapes.JoinUnoptimized(left, left, BooleanOp.Or));
        Assert.Same(empty, Shapes.JoinUnoptimized(left, left, BooleanOp.NotSame));
        Assert.True(Shapes.Equal(left, Shapes.Or(left, left)));
        Assert.Same(empty, Shapes.JoinUnoptimized(empty, empty, BooleanOp.NotSame));
        Assert.Same(left, Shapes.JoinUnoptimized(left, empty, BooleanOp.OnlyFirst));
        Assert.Same(right, Shapes.JoinUnoptimized(empty, right, BooleanOp.Or));
        Assert.Same(empty, Shapes.JoinUnoptimized(left, empty, BooleanOp.And));
        Assert.True(Shapes.Equal(left, Shapes.Join(left, empty, BooleanOp.Or)));
        Assert.True(Shapes.Equal(empty, Shapes.Join(left, right, BooleanOp.And)));

        Assert.True(Shapes.JoinIsNotEmpty(left, right, BooleanOp.Or));
        Assert.True(Shapes.JoinIsNotEmpty(left, right, BooleanOp.OnlyFirst));
        Assert.True(Shapes.JoinIsNotEmpty(left, right, BooleanOp.OnlySecond));
        Assert.True(Shapes.JoinIsNotEmpty(left, right, BooleanOp.NotSame));
        Assert.False(Shapes.JoinIsNotEmpty(left, right, BooleanOp.And));
        Assert.Throws<ArgumentException>(() => Shapes.JoinIsNotEmpty(left, right, BooleanOp.Same));
        Assert.False(Shapes.Equal(left, right));
        Assert.True(Shapes.JoinIsNotEmpty(left, right, BooleanOp.First));

        Assert.False(Shapes.JoinIsNotEmpty(inner, outer, BooleanOp.OnlyFirst));
        Assert.True(Shapes.JoinIsNotEmpty(inner, outer, BooleanOp.OnlySecond));
        Assert.True(Shapes.JoinIsNotEmpty(inner, outer, BooleanOp.And));
        Assert.True(Shapes.JoinIsNotEmpty(inner, outer, BooleanOp.NotSame));

        VoxelShape union = Shapes.Or(left, right);
        Assert.Equal(2, union.ToAabbs().Count);
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), union.Bounds());
        Assert.True(Shapes.Equal(union, Shapes.Or(left, empty, right)));

        Assert.Throws<ArgumentException>(() => Shapes.Join(left, right, BooleanOp.True));
        Assert.Throws<ArgumentException>(() => Shapes.JoinIsNotEmpty(left, right, BooleanOp.True));
        foreach (BooleanOp op in new[]
                 {
                     BooleanOp.NotOr, BooleanOp.NotFirst, BooleanOp.NotSecond,
                     BooleanOp.NotAnd, BooleanOp.Same, BooleanOp.Causes,
                     BooleanOp.CausedBy, BooleanOp.True,
                 })
        {
            Assert.Throws<ArgumentException>(() => Shapes.Join(left, right, op));
        }
    }

    [Fact]
    public void Join_unoptimized_merges_grid_and_arbitrary_coordinate_lists()
    {
        VoxelShape bottom = Shapes.Box(0, 0, 0, 1, 0.5, 1);
        VoxelShape top = Shapes.Box(0, 0.5, 0, 1, 1, 1);
        VoxelShape mergedGrid = Shapes.JoinUnoptimized(bottom, top, BooleanOp.Or);
        Assert.IsType<CubeVoxelShape>(mergedGrid);
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), mergedGrid.Bounds());
        Assert.True(Block.IsShapeFullBlock(mergedGrid));

        VoxelShape first = Shapes.Box(0.1, 0, 0, 0.6, 1, 1);
        VoxelShape second = Shapes.Box(0.4, 0, 0, 0.9, 1, 1);
        VoxelShape overlap = Shapes.JoinUnoptimized(first, second, BooleanOp.Or);
        Assert.IsType<ArrayVoxelShape>(overlap);
        AssertCoords(overlap, Direction.Axis.X, 0.1, 0.4, 0.6, 0.9);
        AssertCoords(overlap, Direction.Axis.Y, 0, 1);
        AssertCoords(overlap, Direction.Axis.Z, 0, 1);
        Assert.Equal(new AABB(0.1, 0, 0, 0.9, 1, 1), overlap.Bounds());

        VoxelShape gapLeft = Shapes.Box(0.1, 0, 0, 0.3, 1, 1);
        VoxelShape gapRight = Shapes.Box(0.6, 0, 0, 0.8, 1, 1);
        VoxelShape gapped = Shapes.JoinUnoptimized(gapLeft, gapRight, BooleanOp.Or);
        Assert.IsType<ArrayVoxelShape>(gapped);
        AssertCoords(gapped, Direction.Axis.X, 0.1, 0.3, 0.6, 0.8);
        Assert.Equal(new AABB(0.1, 0, 0, 0.8, 1, 1), gapped.Bounds());
        Assert.Equal(2, gapped.ToAabbs().Count);

        VoxelShape reversedGap = Shapes.JoinUnoptimized(gapRight, gapLeft, BooleanOp.Or);
        AssertCoords(reversedGap, Direction.Axis.X, 0.1, 0.3, 0.6, 0.8);
        Assert.Equal(2, reversedGap.ToAabbs().Count);
    }

    [Fact]
    public void Occlusion_helpers_cover_full_slab_empty_and_complementary_faces()
    {
        VoxelShape block = Shapes.Block();
        VoxelShape empty = Shapes.Empty();
        VoxelShape halfX = Shapes.Box(0, 0, 0, 0.5, 1, 1);
        VoxelShape otherHalfX = Shapes.Box(0.5, 0, 0, 1, 1, 1);
        VoxelShape zSlab = Shapes.Box(0, 0, 0, 1, 1, 0.5);
        VoxelShape yHalf = Shapes.Box(0, 0, 0, 1, 0.5, 1);

        Assert.True(Shapes.BlockOccludes(block, block, Direction.South));
        Assert.True(Shapes.BlockOccludes(block, block, Direction.North));
        Assert.False(Shapes.BlockOccludes(block, empty, Direction.South));
        Assert.False(Shapes.BlockOccludes(empty, block, Direction.South));
        Assert.False(Shapes.BlockOccludes(block, halfX, Direction.South));
        Assert.True(Shapes.BlockOccludes(block, zSlab, Direction.South));
        Assert.False(Shapes.BlockOccludes(block, yHalf, Direction.South));
        Assert.False(Shapes.BlockOccludes(zSlab, block, Direction.South));
        Assert.True(Shapes.BlockOccludes(zSlab, block, Direction.North));

        Assert.True(Shapes.MergedFaceOccludes(block, empty, Direction.South));
        Assert.True(Shapes.MergedFaceOccludes(empty, block, Direction.South));
        Assert.True(Shapes.MergedFaceOccludes(block, halfX, Direction.Up));
        Assert.True(Shapes.MergedFaceOccludes(halfX, otherHalfX, Direction.South));
        Assert.True(Shapes.MergedFaceOccludes(otherHalfX, halfX, Direction.South));
        Assert.False(Shapes.MergedFaceOccludes(halfX, halfX, Direction.South));
        Assert.True(Shapes.MergedFaceOccludes(halfX, otherHalfX, Direction.Up));

        Assert.True(Shapes.FaceShapeOccludes(block, empty));
        Assert.True(Shapes.FaceShapeOccludes(empty, block));
        Assert.True(Shapes.FaceShapeOccludes(halfX, otherHalfX));
        Assert.False(Shapes.FaceShapeOccludes(empty, empty));
        Assert.False(Shapes.FaceShapeOccludes(empty, halfX));
        Assert.False(Shapes.FaceShapeOccludes(halfX, halfX));
    }

    [Fact]
    public void VoxelShape_boxes_edges_optimize_and_closest_point()
    {
        VoxelShape block = Shapes.Block();
        List<AABB> boxes = block.ToAabbs();
        Assert.Single(boxes);
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), boxes[0]);

        var edges = new List<(double X1, double Y1, double Z1, double X2, double Y2, double Z2)>();
        block.ForAllEdges((x1, y1, z1, x2, y2, z2) => edges.Add((x1, y1, z1, x2, y2, z2)));
        Assert.Equal(12, edges.Count);
        Assert.All(edges, edge =>
        {
            Assert.Contains(edge.X1, new[] { 0.0, 1.0 });
            Assert.Contains(edge.X2, new[] { 0.0, 1.0 });
            Assert.Contains(edge.Y1, new[] { 0.0, 1.0 });
            Assert.Contains(edge.Y2, new[] { 0.0, 1.0 });
            Assert.Contains(edge.Z1, new[] { 0.0, 1.0 });
            Assert.Contains(edge.Z2, new[] { 0.0, 1.0 });
            int changed = (edge.X1 != edge.X2 ? 1 : 0)
                + (edge.Y1 != edge.Y2 ? 1 : 0)
                + (edge.Z1 != edge.Z2 ? 1 : 0);
            Assert.Equal(1, changed);
        });

        VoxelShape lShape = Shapes.Box(0, 0, 0, 0.5, 0.5, 1);
        VoxelShape disjoint = Shapes.Or(lShape, Shapes.Box(0.5, 0.5, 0, 1, 1, 1));
        Assert.Equal(2, disjoint.ToAabbs().Count);
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), disjoint.SingleEncompassing().Bounds());

        VoxelShape optimized = disjoint.Optimize();
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 1), optimized.Bounds());
        Assert.Equal(2, optimized.ToAabbs().Count);
        Assert.True(Shapes.Equal(optimized, disjoint));

        VoxelShape arbitrary = Shapes.Box(0.1, 0, 0, 0.4, 1, 1);
        Assert.True(Shapes.Equal(arbitrary, arbitrary.Optimize()));
        Assert.Equal(new AABB(0.1, 0, 0, 0.4, 1, 1), arbitrary.Optimize().Bounds());

        Assert.False(Shapes.Empty().ClosestPointTo(Vec3.Zero).IsPresent);
        Assert.Equal(new Vec3(1, 0.5, 0.5), block.ClosestPointTo(new Vec3(2, 0.5, 0.5)).Value);
        Assert.Equal(new Vec3(0.25, 0.25, 0.5), block.ClosestPointTo(new Vec3(0.25, 0.25, 0.5)).Value);
        Assert.Equal(new Vec3(0, 0, 0), block.ClosestPointTo(new Vec3(-1, -1, -1)).Value);
    }

    [Fact]
    public void Face_shapes_cover_identity_cubic_preservation_and_partial_slices()
    {
        VoxelShape slab = Shapes.Box(0, 0, 0, 1, 1, 0.5);
        Assert.Same(Shapes.Block(), slab.GetFaceShape(Direction.North));
        Assert.Same(Shapes.Empty(), slab.GetFaceShape(Direction.South));
        Assert.Same(slab, slab.GetFaceShape(Direction.East));
        Assert.Same(slab, slab.GetFaceShape(Direction.West));
        Assert.Same(slab, slab.GetFaceShape(Direction.Up));
        Assert.Same(slab, slab.GetFaceShape(Direction.Down));
        Assert.Same(Shapes.Block(), slab.GetFaceShape(Direction.North));
        Assert.True(Block.IsFaceFull(slab, Direction.North));
        Assert.False(Block.IsFaceFull(slab, Direction.South));
        Assert.False(Block.IsShapeFullBlock(slab));
        Assert.True(Block.IsShapeFullBlock(Shapes.Block()));
        Assert.False(Block.IsShapeFullBlock(Shapes.Empty()));

        // Partial corner block: West and North slices are non-cubic, other directions empty.
        VoxelShape corner = Shapes.Box(0, 0, 0, 0.5, 1, 0.5);
        VoxelShape west = corner.GetFaceShape(Direction.West);
        Assert.Equal(new AABB(0, 0, 0, 1, 1, 0.5), west.Bounds());
        Assert.Same(west, corner.GetFaceShape(Direction.West));
        Assert.Same(Shapes.Empty(), corner.GetFaceShape(Direction.East));
        VoxelShape north = corner.GetFaceShape(Direction.North);
        Assert.Equal(new AABB(0, 0, 0, 0.5, 1, 1), north.Bounds());
        Assert.Same(Shapes.Empty(), corner.GetFaceShape(Direction.South));
        Assert.False(Block.IsFaceFull(corner, Direction.West));
        Assert.False(Block.IsFaceFull(corner, Direction.North));
    }

    [Fact]
    public void Clip_and_AABB_clip_handle_hits_inside_positions_misses_and_edges()
    {
        VoxelShape block = Shapes.Block();

        BlockHitResult? outsideHit = block.Clip(
            new Vec3(-1, 0.5, 0.5),
            new Vec3(1, 0.5, 0.5),
            BlockPos.ZERO);
        Assert.NotNull(outsideHit);
        Assert.Equal(new Vec3(0, 0.5, 0.5), outsideHit!.GetLocation());
        Assert.Equal(Direction.West, outsideHit.GetDirection());
        Assert.Equal(BlockPos.ZERO, outsideHit.GetBlockPos());
        Assert.False(outsideHit.IsInside());
        Assert.Equal(HitResult.Type.Block, outsideHit.GetType());
        Assert.False(outsideHit.IsWorldBorderHit());

        Vec3 insideFrom = new(0.5, 0.5, 0.5);
        Vec3 insideTo = new(1.5, 0.5, 0.5);
        BlockHitResult? insideHit = block.Clip(insideFrom, insideTo, BlockPos.ZERO);
        Assert.NotNull(insideHit);
        Vec3 expectedTestPoint = insideFrom.Add(insideTo.Subtract(insideFrom).Scale(0.001));
        Assert.Equal(expectedTestPoint, insideHit!.GetLocation());
        Assert.Equal(Direction.West, insideHit.GetDirection());
        Assert.True(insideHit.IsInside());

        var offsetPos = new BlockPos(10, 64, -5);
        BlockHitResult? offsetHit = block.Clip(
            new Vec3(9, 64.5, -4.5),
            new Vec3(11, 64.5, -4.5),
            offsetPos);
        Assert.NotNull(offsetHit);
        Assert.Equal(new Vec3(10, 64.5, -4.5), offsetHit!.GetLocation());
        Assert.Equal(Direction.West, offsetHit.GetDirection());
        Assert.Equal(offsetPos, offsetHit.GetBlockPos());
        Assert.False(offsetHit.IsInside());

        Assert.Null(block.Clip(new Vec3(-1, 2, 0.5), new Vec3(1, 2, 0.5), BlockPos.ZERO));
        Assert.Null(block.Clip(insideFrom, insideFrom, BlockPos.ZERO));

        Assert.Null(AABB.Clip(Array.Empty<AABB>(), outsideHit.GetLocation(), new Vec3(2, 0.5, 0.5), BlockPos.ZERO));
        BlockHitResult? collectionHit = AABB.Clip(
            new[] { new AABB(0, 0, 0, 1, 1, 1), new AABB(0.5, 0, 0, 1.5, 1, 1) },
            new Vec3(-1, 0.5, 0.5),
            new Vec3(1, 0.5, 0.5),
            BlockPos.ZERO);
        Assert.NotNull(collectionHit);
        Assert.Equal(new Vec3(0, 0.5, 0.5), collectionHit!.GetLocation());
        Assert.Equal(Direction.West, collectionHit.GetDirection());
        Assert.False(collectionHit.IsInside());

        Assert.Throws<ArgumentNullException>(
            () => AABB.Clip(null!, Vec3.Zero, Vec3.XAxis, BlockPos.ZERO));
        Assert.Throws<ArgumentNullException>(
            () => AABB.Clip(Array.Empty<AABB>(), Vec3.Zero, Vec3.XAxis, null!));
        Assert.Throws<ArgumentNullException>(
            () => block.Clip(Vec3.Zero, Vec3.XAxis, null!));
    }

    [Fact]
    public void Collide_handles_positive_negative_zero_empty_and_multiple_shapes()
    {
        VoxelShape block = Shapes.Block();
        VoxelShape empty = Shapes.Empty();

        Assert.Equal(1.0, block.Collide(Direction.Axis.X, new AABB(-2, 0, 0, -1, 1, 1), 2));
        Assert.Equal(1.0, Shapes.Collide(
            Direction.Axis.X,
            new AABB(-2, 0, 0, -1, 1, 1),
            new[] { empty, block },
            2));
        Assert.Equal(-1.0, block.Collide(Direction.Axis.X, new AABB(2, 0, 0, 3, 1, 1), -2));
        Assert.Equal(0.0, block.Collide(Direction.Axis.X, new AABB(-1, 0, 0, 0, 1, 1), 1));
        Assert.Equal(0.0, block.Collide(Direction.Axis.X, new AABB(1, 0, 0, 2, 1, 1), -1));
        Assert.Equal(-1.0, block.Collide(Direction.Axis.X, new AABB(-2, 0, 0, -1, 1, 1), -1));
        Assert.Equal(0.0, block.Collide(Direction.Axis.X, new AABB(0, 0, 0, 1, 1, 1), 0));
        Assert.Equal(2.0, empty.Collide(Direction.Axis.X, new AABB(-2, 0, 0, -1, 1, 1), 2));
        Assert.Equal(-2.0, empty.Collide(Direction.Axis.X, new AABB(2, 0, 0, 3, 1, 1), -2));
        Assert.Equal(0.0, empty.Collide(Direction.Axis.X, new AABB(-2, 0, 0, -1, 1, 1), 0));
        Assert.Equal(1.5, Shapes.Collide(
            Direction.Axis.X,
            new AABB(-2, 0, 0, -1, 1, 1),
            new[] { empty },
            1.5));
        Assert.Equal(0.0, Shapes.Collide(
            Direction.Axis.X,
            new AABB(-1, 0, 0, 0, 1, 1),
            new[] { block, empty },
            1));

        Assert.Throws<ArgumentNullException>(
            () => Shapes.Collide(null!, new AABB(0, 0, 0, 1, 1, 1), Array.Empty<VoxelShape>(), 1));
        Assert.Throws<ArgumentNullException>(
            () => Shapes.Collide(Direction.Axis.X, new AABB(0, 0, 0, 1, 1, 1), null!, 1));
    }

    [Fact]
    public void Rotate_preserves_identity_and_discriminants_and_custom_centers()
    {
        VoxelShape slab = Shapes.Box(0, 0, 0, 1, 0.5, 1);
        Assert.Same(slab, Shapes.Rotate(slab, OctahedralGroup.Identity));
        Assert.Same(slab, Shapes.Rotate(slab, OctahedralGroup.Identity, Vec3.Zero));

        VoxelShape rotatedZ = Shapes.Rotate(slab, OctahedralGroup.BlockRotZ90);
        Assert.IsType<CubeVoxelShape>(rotatedZ);
        Assert.Equal(new AABB(0, 0, 0, 0.5, 1, 1), rotatedZ.Bounds());

        VoxelShape rotatedX = Shapes.Rotate(slab, OctahedralGroup.BlockRotX90);
        Assert.Equal(new AABB(0, 0, 0.5, 1, 1, 1), rotatedX.Bounds());

        VoxelShape lowerCornerCube = Shapes.Box(0, 0, 0, 0.5, 0.5, 0.5);
        VoxelShape rotatedCustom = Shapes.Rotate(
            lowerCornerCube,
            OctahedralGroup.Rot180FaceXZ,
            Vec3.Zero);
        Assert.Equal(new AABB(-0.5, 0, -0.5, 0, 0.5, 0), rotatedCustom.Bounds());

        var discrete = new BitSetDiscreteVoxelShape(2, 1, 1);
        discrete.Fill(0, 0, 0);
        DiscreteVoxelShape rotatedDiscrete = discrete.Rotate(OctahedralGroup.BlockRotZ90);
        Assert.Equal(1, rotatedDiscrete.GetXSize());
        Assert.Equal(2, rotatedDiscrete.GetYSize());
        Assert.Equal(1, rotatedDiscrete.GetZSize());
        Assert.True(rotatedDiscrete.IsFull(0, 1, 0));
        Assert.False(rotatedDiscrete.IsFull(0, 0, 0));
        Assert.Same(discrete, discrete.Rotate(OctahedralGroup.Identity));
    }

    [Fact]
    public void Rotation_maps_preserve_enum_order_and_north_quirk()
    {
        VoxelShape shape = Shapes.Box(0, 0, 0, 0.5, 1, 1);

        Dictionary<Direction, VoxelShape> horizontal =
            Shapes.RotateHorizontal(shape, OctahedralGroup.BlockRotY90, Vec3.Zero);
        Assert.Equal(
            new[] { Direction.North, Direction.South, Direction.West, Direction.East },
            horizontal.Keys.ToArray());
        Assert.True(Shapes.Equal(
            horizontal[Direction.North],
            Shapes.Rotate(shape, OctahedralGroup.BlockRotY90)));
        Assert.False(Shapes.Equal(
            horizontal[Direction.North],
            Shapes.Rotate(shape, OctahedralGroup.BlockRotY90, Vec3.Zero)));
        Assert.True(Shapes.Equal(
            horizontal[Direction.East],
            Shapes.Rotate(
                shape,
                OctahedralGroup.BlockRotY90.Compose(OctahedralGroup.BlockRotY90),
                Vec3.Zero)));
        Assert.True(Shapes.Equal(
            horizontal[Direction.South],
            Shapes.Rotate(
                shape,
                OctahedralGroup.BlockRotY180.Compose(OctahedralGroup.BlockRotY90),
                Vec3.Zero)));
        Assert.True(Shapes.Equal(
            horizontal[Direction.West],
            Shapes.Rotate(
                shape,
                OctahedralGroup.BlockRotY270.Compose(OctahedralGroup.BlockRotY90),
                Vec3.Zero)));

        Dictionary<Direction.Axis, VoxelShape> axisMap = Shapes.RotateHorizontalAxis(shape);
        Assert.Equal(new[] { Direction.Axis.X, Direction.Axis.Z }, axisMap.Keys.ToArray());
        Assert.Same(shape, axisMap[Direction.Axis.Z]);

        Dictionary<Direction.Axis, VoxelShape> allAxis = Shapes.RotateAllAxis(shape);
        Assert.Equal(
            new[] { Direction.Axis.X, Direction.Axis.Y, Direction.Axis.Z },
            allAxis.Keys.ToArray());
        Assert.Same(shape, allAxis[Direction.Axis.Z]);

        Dictionary<Direction, VoxelShape> all = Shapes.RotateAll(shape);
        Assert.Equal(
            new[]
            {
                Direction.Down, Direction.Up, Direction.North,
                Direction.South, Direction.West, Direction.East,
            },
            all.Keys.ToArray());
        Assert.True(Shapes.Equal(all[Direction.North], shape));
        Assert.True(Shapes.Equal(
            all[Direction.Down],
            Shapes.Rotate(shape, OctahedralGroup.BlockRotX90)));
        Assert.True(Shapes.Equal(
            all[Direction.Up],
            Shapes.Rotate(shape, OctahedralGroup.BlockRotX270)));
    }

    [Fact]
    public void BitSetDiscreteVoxelShape_tracks_empty_bounds_fills_and_validation()
    {
        var shape = new BitSetDiscreteVoxelShape(2, 3, 4);
        Assert.True(shape.IsEmpty());
        Assert.Equal(2, shape.GetXSize());
        Assert.Equal(3, shape.GetYSize());
        Assert.Equal(4, shape.GetZSize());
        Assert.Equal(2, shape.FirstFull(Direction.Axis.X));
        Assert.Equal(0, shape.LastFull(Direction.Axis.X));
        Assert.Equal(3, shape.FirstFull(Direction.Axis.Y));
        Assert.Equal(4, shape.FirstFull(Direction.Axis.Z));

        shape.Fill(1, 2, 3);
        Assert.False(shape.IsEmpty());
        Assert.True(shape.IsFull(1, 2, 3));
        Assert.True(shape.IsFullWide(1, 2, 3));
        Assert.False(shape.IsFullWide(-1, 2, 3));
        Assert.False(shape.IsFullWide(2, 2, 3));
        Assert.Equal(1, shape.FirstFull(Direction.Axis.X));
        Assert.Equal(2, shape.LastFull(Direction.Axis.X));
        Assert.Equal(2, shape.FirstFull(Direction.Axis.Y));
        Assert.Equal(3, shape.LastFull(Direction.Axis.Y));
        Assert.Equal(3, shape.FirstFull(Direction.Axis.Z));
        Assert.Equal(4, shape.LastFull(Direction.Axis.Z));

        BitSetDiscreteVoxelShape box = BitSetDiscreteVoxelShape.WithFilledBounds(
            3, 3, 3, 1, 0, 1, 3, 2, 3);
        Assert.True(box.IsFull(1, 0, 1));
        Assert.True(box.IsFull(2, 1, 2));
        Assert.False(box.IsFull(0, 0, 0));
        Assert.Equal(1, box.FirstFull(Direction.Axis.X));
        Assert.Equal(3, box.LastFull(Direction.Axis.X));
        Assert.Equal(0, box.FirstFull(Direction.Axis.Y));
        Assert.Equal(2, box.LastFull(Direction.Axis.Y));
        Assert.Equal(1, box.FirstFull(Direction.Axis.Z));
        Assert.Equal(3, box.LastFull(Direction.Axis.Z));

        BitSetDiscreteVoxelShape copy = new(shape);
        Assert.True(copy.IsFull(1, 2, 3));
        Assert.False(copy.IsEmpty());
        Assert.Equal(shape.FirstFull(Direction.Axis.X), copy.FirstFull(Direction.Axis.X));

        Assert.True(new BitSetDiscreteVoxelShape(0, 0, 0).IsEmpty());
        ArgumentException error = Assert.Throws<ArgumentException>(
            () => new BitSetDiscreteVoxelShape(-1, 0, 0));
        Assert.Equal("Need all positive sizes: x: -1, y: 0, z: 0", error.Message);
        Assert.Throws<ArgumentException>(() => new BitSetDiscreteVoxelShape(1, -2, 3));
    }

    [Fact]
    public void BitSetDiscreteVoxelShape_boxes_edges_faces_and_interior()
    {
        var line = new BitSetDiscreteVoxelShape(2, 1, 1);
        line.Fill(0, 0, 0);
        line.Fill(1, 0, 0);

        var unmerged = new List<(int, int, int, int, int, int)>();
        line.ForAllBoxes((x1, y1, z1, x2, y2, z2) => unmerged.Add((x1, y1, z1, x2, y2, z2)), false);
        Assert.Equal(
            new[] { (0, 0, 0, 1, 1, 1), (1, 0, 0, 2, 1, 1) },
            unmerged);
        Assert.Equal(2, unmerged.Count);

        var merged = new List<(int, int, int, int, int, int)>();
        line.ForAllBoxes((x1, y1, z1, x2, y2, z2) => merged.Add((x1, y1, z1, x2, y2, z2)), true);
        Assert.Equal(new[] { (0, 0, 0, 2, 1, 1) }, merged);

        var edges = new List<(int, int, int, int, int, int)>();
        line.ForAllEdges((x1, y1, z1, x2, y2, z2) => edges.Add((x1, y1, z1, x2, y2, z2)), true);
        Assert.Equal(12, edges.Count);

        var full = new BitSetDiscreteVoxelShape(1, 1, 1);
        full.Fill(0, 0, 0);
        var faces = new List<(Direction Direction, int X, int Y, int Z)>();
        full.ForAllFaces((direction, x, y, z) => faces.Add((direction, x, y, z)));
        Assert.Equal(6, faces.Count);
        Assert.Equal(
            new[] { Direction.Down, Direction.Up, Direction.North, Direction.South, Direction.West, Direction.East }
                .OrderBy(d => d.Ordinal)
                .ToArray(),
            faces.Select(f => f.Direction).OrderBy(d => d.Ordinal).ToArray());
        Assert.All(faces, face =>
        {
            Assert.Equal(0, face.X);
            Assert.Equal(0, face.Y);
            Assert.Equal(0, face.Z);
        });

        var solid = new BitSetDiscreteVoxelShape(3, 3, 3);
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                for (int z = 0; z < 3; z++)
                {
                    solid.Fill(x, y, z);
                }
            }
        }

        Assert.True(solid.IsInterior(1, 1, 1));
        Assert.False(solid.IsInterior(0, 1, 1));
        Assert.False(solid.IsInterior(2, 1, 1));
        Assert.False(solid.IsInterior(1, 0, 1));
        Assert.False(solid.IsInterior(1, 1, 2));

        var hollow = new BitSetDiscreteVoxelShape(3, 3, 3);
        for (int x = 0; x < 3; x++)
        {
            for (int y = 0; y < 3; y++)
            {
                for (int z = 0; z < 3; z++)
                {
                    if (x != 1 || y != 1 || z != 1)
                    {
                        hollow.Fill(x, y, z);
                    }
                }
            }
        }

        Assert.False(hollow.IsInterior(1, 1, 1));
    }

    [Fact]
    public void Double_lists_compare_with_java_double_bits_and_support_wrap_and_views()
    {
        var nan1 = new DoubleArrayList([double.NaN]);
        var nan2 = new DoubleArrayList([BitConverter.Int64BitsToDouble(unchecked((long)0x7FF8000000000001UL))]);
        Assert.True(nan1.Equals(nan2));
        Assert.Equal(nan1.GetHashCode(), nan2.GetHashCode());

        var positiveZero = new DoubleArrayList([0.0]);
        var negativeZero = new DoubleArrayList([-0.0]);
        Assert.False(positiveZero.Equals(negativeZero));
        Assert.True(new DoubleArrayList([0.0, 1.5]).Equals(new DoubleArrayList([0.0, 1.5])));
        Assert.False(new DoubleArrayList([0.0]).Equals(new DoubleArrayList([0.0, 0.0])));
        Assert.False(new DoubleArrayList([0.0]).Equals((DoubleList?)null));
        Assert.False(new DoubleArrayList([0.0]).Equals("not a list"));

        double[] backing = [1.0, 2.0];
        DoubleArrayList wrapped = DoubleArrayList.Wrap(backing);
        backing[0] = 9.0;
        Assert.Equal(9.0, wrapped.GetDouble(0));

        double[] source = [3.0, 4.0];
        var copied = new DoubleArrayList(source);
        source[0] = 8.0;
        Assert.Equal(3.0, copied.GetDouble(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => copied.GetDouble(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => copied.GetDouble(2));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DoubleArrayList(-1));
        Assert.Throws<ArgumentNullException>(() => new DoubleArrayList((double[])null!));
        Assert.Throws<ArgumentNullException>(() => DoubleArrayList.Wrap(null!));

        var range = new CubePointRange(4);
        Assert.Equal(5, range.Size);
        Assert.Equal(new[] { 0.0, 0.25, 0.5, 0.75, 1.0 },
            Enumerable.Range(0, range.Size).Select(range.GetDouble).ToArray());
        Assert.Throws<ArgumentException>(() => new CubePointRange(0));
        Assert.Throws<ArgumentException>(() => new CubePointRange(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => range.GetDouble(5));

        var offset = new OffsetDoubleList(range, 0.5);
        Assert.Equal(range.Size, offset.Size);
        Assert.Equal(0.5, offset.GetDouble(0));
        Assert.Equal(1.5, offset.GetDouble(4));
        Assert.Throws<ArgumentNullException>(() => new OffsetDoubleList(null!, 1));
        Assert.True(offset.Equals(new DoubleArrayList([0.5, 0.75, 1.0, 1.25, 1.5])));
    }

    [Fact]
    public void Index_mergers_track_indexes_lists_and_early_stop()
    {
        var identical = new IdenticalMerger(new DoubleArrayList([0.0, 0.5, 1.0]));
        Assert.Equal(3, identical.Size);
        Assert.Equal(new[] { 0.0, 0.5, 1.0 }, Coords(identical.GetList()));
        Assert.Equal(
            new[] { (0, 0, 0), (1, 1, 1) },
            CollectMerged(identical));
        int calls = 0;
        Assert.False(identical.ForMergedIndexes((first, second, result) =>
        {
            calls++;
            Assert.Equal((0, 0, 0), (first, second, result));
            return false;
        }));
        Assert.Equal(1, calls);
        Assert.Throws<ArgumentNullException>(() => identical.ForMergedIndexes(null!));

        var first = new DoubleArrayList([0.0, 0.5, 1.0]);
        var second = new DoubleArrayList([0.0, 0.25, 1.0]);
        var indirect = new IndirectMerger(first, second, true, true);
        Assert.Equal(4, indirect.Size);
        Assert.Equal(new[] { 0.0, 0.25, 0.5, 1.0 }, Coords(indirect.GetList()));
        Assert.Equal(
            new[] { (0, 0, 0), (0, 1, 1), (1, 1, 2) },
            CollectMerged(indirect));
        int indirectCalls = 0;
        Assert.False(indirect.ForMergedIndexes((a, b, result) =>
        {
            indirectCalls++;
            return false;
        }));
        Assert.Equal(1, indirectCalls);

        var skipping = new IndirectMerger(
            new DoubleArrayList([0.0, 1.0]),
            new DoubleArrayList([0.0, 0.5, 1.0]),
            false,
            true);
        Assert.Equal(new[] { 0.0, 0.5, 1.0 }, Coords(skipping.GetList()));
        Assert.Equal(new[] { (0, 0, 0), (0, 1, 1) }, CollectMerged(skipping));

        Assert.Throws<ArgumentNullException>(() => new IdenticalMerger(null!));
        Assert.Throws<ArgumentNullException>(() => new IndirectMerger(null!, first, false, false));
        Assert.Throws<ArgumentNullException>(() => new IndirectMerger(first, null!, false, false));
        Assert.Throws<ArgumentNullException>(() => indirect.ForMergedIndexes(null!));
    }

    [Fact]
    public void Block_shape_helpers_and_support_types_match_vanilla_wrappers()
    {
        Assert.Equal(new AABB(0, 0, 0, 1, 0.5, 1), Block.Box(0, 0, 0, 16, 8, 16).Bounds());
        Assert.Equal(
            new AABB(0.25, 0.25, 0.25, 0.75, 0.75, 0.75),
            Block.Cube(8).Bounds());
        Assert.Equal(
            new AABB(0.375, 0.25, 0.125, 0.625, 0.75, 0.875),
            Block.Cube(4, 8, 12).Bounds());
        Assert.Equal(
            new AABB(0.25, 0, 0.25, 0.75, 1, 0.75),
            Block.Column(8, 0, 16).Bounds());
        Assert.Equal(
            new AABB(0.375, 0.25, 0.25, 0.625, 0.75, 0.75),
            Block.Column(4, 8, 4, 12).Bounds());
        Assert.Equal(
            new AABB(0.25, 0.25, 0, 0.75, 0.75, 1),
            Block.BoxZ(8, 0, 16).Bounds());
        Assert.Equal(
            new AABB(0.375, 0.25, 0, 0.625, 0.75, 1),
            Block.BoxZ(4, 8, 0, 16).Bounds());

        int calls = 0;
        VoxelShape[] boxes = Block.Boxes(2, i =>
        {
            calls++;
            return Block.Box(0, 0, 0, i + 1, 16, 16);
        });
        Assert.Equal(3, calls);
        Assert.Equal(3, boxes.Length);
        Assert.Equal(1.0 / 16.0, boxes[0].Bounds().MaxX);
        Assert.Equal(3.0 / 16.0, boxes[2].Bounds().MaxX);

        calls = 0;
        Assert.Empty(Block.Boxes(-1, _ =>
        {
            calls++;
            return Shapes.Block();
        }));
        Assert.Equal(0, calls);
        Assert.Throws<ArgumentNullException>(() => Block.Boxes(2, null!));
        Assert.Throws<ArgumentNullException>(() => Block.Boxes(-1, null!));

        Assert.True(Block.IsShapeFullBlock(Shapes.Block()));
        Assert.False(Block.IsShapeFullBlock(Shapes.Box(0, 0, 0, 1, 0.5, 1)));
        Assert.False(Block.IsShapeFullBlock(Shapes.Empty()));

        var fullBlock = new StaticShapeBlock(BlockKey("test:support_full"), Shapes.Block());
        var emptyBlock = new StaticShapeBlock(BlockKey("test:support_empty"), Shapes.Empty());
        var columnBlock = new StaticShapeBlock(
            BlockKey("test:support_column"),
            Block.Column(2.0, 0.0, 10.0));
        BlockState full = fullBlock.DefaultBlockState();
        BlockState empty = emptyBlock.DefaultBlockState();
        BlockState column = columnBlock.DefaultBlockState();

        foreach (SupportType type in Enum.GetValues<SupportType>())
        {
            Assert.True(type.IsSupporting(full, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
            Assert.False(type.IsSupporting(empty, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
        }

        Assert.False(SupportType.Full.IsSupporting(
            column, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
        Assert.True(SupportType.Center.IsSupporting(
            column, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
        Assert.False(SupportType.Rigid.IsSupporting(
            column, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));

        Assert.Throws<ArgumentNullException>(
            () => SupportType.Full.IsSupporting(null!, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
        Assert.Throws<ArgumentNullException>(
            () => SupportType.Full.IsSupporting(full, null!, BlockPos.ZERO, Direction.Down));
        Assert.Throws<ArgumentNullException>(
            () => SupportType.Full.IsSupporting(full, EmptyBlockGetter.Instance, null!, Direction.Down));
        Assert.Throws<ArgumentNullException>(
            () => SupportType.Full.IsSupporting(full, EmptyBlockGetter.Instance, BlockPos.ZERO, null!));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ((SupportType)99).IsSupporting(
                full, EmptyBlockGetter.Instance, BlockPos.ZERO, Direction.Down));
    }
}
