using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.BlockPos</c>:
/// PACKED_HORIZONTAL_LENGTH = 1 + log2(2^25) = 25, PACKED_Y_LENGTH = 14,
/// X in bits 39..63, Z in bits 14..38, Y in bits 0..13, each signed and sign-extended.
/// The long values below were computed by hand from that bit layout.
/// </summary>
public class BlockPosPackingTests
{
    [Fact]
    public void PackingConstants_MatchJava()
    {
        Assert.Equal(25, BlockPos.PackedHorizontalLength);
        Assert.Equal(14, BlockPos.PackedYLength);
        Assert.Equal(16777215, BlockPos.MaxHorizontalCoordinate);
    }

    [Theory]
    [InlineData(0, 0, 0, 0L)]
    [InlineData(1, 2, 3, 549755863042L)]
    [InlineData(-1, -2, -3, -32770L)]
    [InlineData(16777215, 8191, 16777215, 9223371761976860671L)]
    [InlineData(-16777216, -8192, -16777216, -9223371761976860672L)]
    [InlineData(123456, 64, -98765, 67871201897005120L)]
    public void AsLong_MatchesJavaBitLayout(int x, int y, int z, long expected)
    {
        Assert.Equal(expected, BlockPos.AsLong(x, y, z));
        Assert.Equal(expected, new BlockPos(x, y, z).AsLong());
    }

    [Theory]
    [InlineData(0, 0, 0, 0L)]
    [InlineData(1, 2, 3, 549755863042L)]
    [InlineData(-1, -2, -3, -32770L)]
    [InlineData(16777215, 8191, 16777215, 9223371761976860671L)]
    [InlineData(-16777216, -8192, -16777216, -9223371761976860672L)]
    [InlineData(123456, 64, -98765, 67871201897005120L)]
    public void GetCoordinates_AndOf_RoundTrip(int x, int y, int z, long packed)
    {
        Assert.Equal(x, BlockPos.GetX(packed));
        Assert.Equal(y, BlockPos.GetY(packed));
        Assert.Equal(z, BlockPos.GetZ(packed));
        Assert.Equal(new BlockPos(x, y, z), BlockPos.Of(packed));
        Assert.Equal(BlockPos.ZERO, BlockPos.Of(0L));
    }

    [Fact]
    public void GetCoordinates_OnAllOnesBits_AreAllMinusOne()
    {
        Assert.Equal(-1, BlockPos.GetX(-1L));
        Assert.Equal(-1, BlockPos.GetY(-1L));
        Assert.Equal(-1, BlockPos.GetZ(-1L));
        Assert.Equal(new BlockPos(-1, -1, -1), BlockPos.Of(-1L));
    }

    [Fact]
    public void AsLong_MasksAndWrapsOutOfRangeCoordinates()
    {
        // Y has 14 signed bits: 8192 wraps to -8192.
        long wrappedY = BlockPos.AsLong(0, 8192, 0);
        Assert.Equal(8192L, wrappedY);
        Assert.Equal(-8192, BlockPos.GetY(wrappedY));

        // X has 25 signed bits: 16777216 wraps to -16777216 and lands in the top bit.
        long wrappedX = BlockPos.AsLong(16777216, 0, 0);
        Assert.Equal(long.MinValue, wrappedX);
        Assert.Equal(-16777216, BlockPos.GetX(wrappedX));
    }

    [Fact]
    public void PackedOffset_WithDirection()
    {
        long node = BlockPos.AsLong(1, 2, 3);
        long up = BlockPos.Offset(node, Direction.Up);
        Assert.Equal(BlockPos.AsLong(1, 3, 3), up);
        Assert.Equal(new BlockPos(1, 3, 3), BlockPos.Of(up));
    }

    [Fact]
    public void PackedOffset_WithSteps()
    {
        long node = BlockPos.AsLong(1, 2, 3);
        Assert.Equal(BlockPos.AsLong(10, 1, 6), BlockPos.Offset(node, 9, -1, 3));
        Assert.Equal(node, BlockPos.Offset(node, 0, 0, 0));
        // 5 east from (1, 2, 3) is (6, 2, 3).
        Assert.Equal(3298534932482L, BlockPos.AsLong(6, 2, 3));
        Assert.Equal(3298534932482L, BlockPos.Offset(node, 5, 0, 0));
    }
}

/// <summary>
/// Expected behavior comes from Java 26.3 <c>BlockPos.MutableBlockPos</c>:
/// set/move/clamp change the instance and return it; offset/multiply/relative
/// return a new immutable <c>BlockPos</c> and do not change the mutable instance.
/// </summary>
public class MutableBlockPosTests
{
    [Fact]
    public void Constructors()
    {
        var zero = new BlockPos.MutableBlockPos();
        Assert.Equal(new BlockPos(0, 0, 0), zero);

        var ints = new BlockPos.MutableBlockPos(1, -2, 3);
        Assert.Equal(1, ints.X);
        Assert.Equal(-2, ints.Y);
        Assert.Equal(3, ints.Z);

        // Java floors doubles (Mth.floor).
        var doubles = new BlockPos.MutableBlockPos(1.9, -0.1, 2.0);
        Assert.Equal(new BlockPos(1, -1, 2), doubles);
    }

    [Fact]
    public void DoubleConstructor_UsesJavaFloorAndNarrowing()
    {
        var pos = new BlockPos.MutableBlockPos(double.NaN, double.PositiveInfinity, double.NegativeInfinity);
        Assert.Equal(new BlockPos(0, int.MaxValue, int.MinValue), pos);
    }

    [Fact]
    public void Set_ChangesInstanceAndReturnsIt()
    {
        var pos = new BlockPos.MutableBlockPos(1, 2, 3);
        Assert.Same(pos, pos.Set(4, 5, 6));
        Assert.Equal(new BlockPos(4, 5, 6), pos);

        Assert.Same(pos, pos.Set(1.7, -1.1, 2.5));
        Assert.Equal(new BlockPos(1, -2, 2), pos);

        Assert.Same(pos, pos.Set(new Vec3i(7, 8, 9)));
        Assert.Equal(new BlockPos(7, 8, 9), pos);

        long packed = BlockPos.AsLong(-10, 64, 100);
        Assert.Same(pos, pos.Set(packed));
        Assert.Equal(new BlockPos(-10, 64, 100), pos);
        Assert.Equal(packed, pos.AsLong());
    }

    [Fact]
    public void Move_ChangesInstanceAndReturnsIt()
    {
        var pos = new BlockPos.MutableBlockPos(10, 20, 30);
        Assert.Same(pos, pos.Move(Direction.Up));
        Assert.Equal(new BlockPos(10, 21, 30), pos);

        Assert.Same(pos, pos.Move(Direction.West, 3));
        Assert.Equal(new BlockPos(7, 21, 30), pos);

        Assert.Same(pos, pos.Move(-2, 5, 1));
        Assert.Equal(new BlockPos(5, 26, 31), pos);

        Assert.Same(pos, pos.Move(new Vec3i(1, 2, 3)));
        Assert.Equal(new BlockPos(6, 28, 34), pos);
    }

    [Fact]
    public void SetWithOffset_Overloads()
    {
        var basePos = new BlockPos(100, 200, 300);
        var pos = new BlockPos.MutableBlockPos();

        Assert.Same(pos, pos.SetWithOffset(basePos, Direction.North));
        Assert.Equal(new BlockPos(100, 200, 299), pos);

        Assert.Same(pos, pos.SetWithOffset(basePos, 1, 2, 3));
        Assert.Equal(new BlockPos(101, 202, 303), pos);

        Assert.Same(pos, pos.SetWithOffset(basePos, new Vec3i(-1, -2, -3)));
        Assert.Equal(new BlockPos(99, 198, 297), pos);
    }

    [Fact]
    public void Clamp_ClampsOnlyTheGivenAxis()
    {
        var pos = new BlockPos.MutableBlockPos(-5, 100, 50);

        Assert.Same(pos, pos.Clamp(Direction.Axis.X, 0, 10));
        Assert.Equal(new BlockPos(0, 100, 50), pos);

        Assert.Same(pos, pos.Clamp(Direction.Axis.Y, 0, 10));
        Assert.Equal(new BlockPos(0, 10, 50), pos);

        Assert.Same(pos, pos.Clamp(Direction.Axis.Z, 0, 10));
        Assert.Equal(new BlockPos(0, 10, 10), pos);

        // Inside the range: unchanged.
        Assert.Same(pos, pos.Clamp(Direction.Axis.X, 0, 10));
        Assert.Equal(new BlockPos(0, 10, 10), pos);
    }

    [Fact]
    public void SetXSetYSetZ_MutateAndReturnSameInstance()
    {
        var pos = new BlockPos.MutableBlockPos(1, 2, 3);
        Assert.Same(pos, pos.SetX(10));
        Assert.Same(pos, pos.SetY(20));
        Assert.Same(pos, pos.SetZ(30));
        Assert.Equal(new BlockPos(10, 20, 30), pos);
    }

    [Fact]
    public void Offset_BasedOperations_ReturnNewImmutableBlockPosAndDoNotMutate()
    {
        var pos = new BlockPos.MutableBlockPos(1, 2, 3);

        BlockPos offset = pos.Offset(10, 0, 0);
        Assert.IsType<BlockPos>(offset);
        Assert.Equal(new BlockPos(11, 2, 3), offset);
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        // Zero offset still returns a new immutable copy, not the mutable instance.
        BlockPos sameOffset = pos.Offset(0, 0, 0);
        Assert.IsType<BlockPos>(sameOffset);
        Assert.NotSame(pos, sameOffset);
        Assert.Equal(pos, sameOffset);

        // Inherited Offset(Vec3i) and Subtract(Vec3i) route through the overridden Offset(int, int, int).
        BlockPos byVector = pos.Offset(new Vec3i(1, 0, 0));
        Assert.IsType<BlockPos>(byVector);
        Assert.Equal(new BlockPos(2, 2, 3), byVector);
        BlockPos subtracted = pos.Subtract(new Vec3i(1, 0, 0));
        Assert.IsType<BlockPos>(subtracted);
        Assert.Equal(new BlockPos(0, 2, 3), subtracted);
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        BlockPos multiplied = pos.Multiply(2);
        Assert.IsType<BlockPos>(multiplied);
        Assert.Equal(new BlockPos(2, 4, 6), multiplied);
        Assert.Equal(new BlockPos(1, 2, 3), pos);
        Assert.Same(BlockPos.ZERO, pos.Multiply(0));

        BlockPos moved = pos.Relative(Direction.East, 2);
        Assert.IsType<BlockPos>(moved);
        Assert.Equal(new BlockPos(3, 2, 3), moved);
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        BlockPos alongAxis = pos.Relative(Direction.Axis.Y, -1);
        Assert.IsType<BlockPos>(alongAxis);
        Assert.Equal(new BlockPos(1, 1, 3), alongAxis);
        Assert.Equal(new BlockPos(1, 2, 3), pos);

        // Single step relative and Above use BlockPos.relative(direction): new BlockPos, no mutation.
        BlockPos north = pos.Relative(Direction.North);
        Assert.IsType<BlockPos>(north);
        Assert.Equal(new BlockPos(1, 2, 2), north);
        BlockPos above = pos.Above();
        Assert.IsType<BlockPos>(above);
        Assert.Equal(new BlockPos(1, 3, 3), above);
        Assert.Equal(new BlockPos(1, 2, 3), pos);
    }

    [Fact]
    public void Immutable_CopiesCoordinates()
    {
        var pos = new BlockPos.MutableBlockPos(4, 5, 6);
        BlockPos copy = pos.Immutable();
        Assert.IsType<BlockPos>(copy);
        Assert.Equal(new BlockPos(4, 5, 6), copy);

        pos.Set(0, 0, 0);
        Assert.Equal(new BlockPos(4, 5, 6), copy);
        Assert.Equal(new BlockPos(0, 0, 0), pos);
    }

    [Fact]
    public void Mutable_CreatesIndependentCopy()
    {
        var immutable = new BlockPos(4, 5, 6);
        BlockPos.MutableBlockPos mutable = immutable.Mutable();
        Assert.Equal(immutable, mutable);
        Assert.Same(immutable, immutable.Immutable());

        mutable.Move(1, 1, 1);
        Assert.Equal(new BlockPos(4, 5, 6), immutable);
        Assert.Equal(new BlockPos(5, 6, 7), mutable);
    }

    [Fact]
    public void EqualityAndHash_AreCoordinateBasedAcrossHierarchy()
    {
        var mutable = new BlockPos.MutableBlockPos(1, 2, 3);
        Assert.True(mutable.Equals(new BlockPos(1, 2, 3)));
        Assert.True(new Vec3i(1, 2, 3).Equals(mutable));
        Assert.Equal(2946, mutable.GetHashCode());

        mutable.Set(9, 9, 9);
        Assert.False(mutable.Equals(new BlockPos(1, 2, 3)));
    }

    [Fact]
    public void ToString_UsesMutableBlockPosClassName()
    {
        var pos = new BlockPos.MutableBlockPos(1, 2, 3);
        Assert.Equal("MutableBlockPos{x=1, y=2, z=3}", pos.ToString());
    }
}
