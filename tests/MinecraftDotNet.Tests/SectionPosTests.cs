using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected values come from Java 26.3 <c>net.minecraft.core.SectionPos</c>:
/// section coordinates are block coordinates shifted right by 4, the packed long
/// layout is 22 bits X, 20 bits Y, 22 bits Z, and the section-relative short packs
/// X at bits 8..11, Z at bits 4..7 and Y at bits 0..3.
/// </summary>
public class SectionPosTests
{
    [Fact]
    public void Constants_MatchJava()
    {
        Assert.Equal(4, SectionPos.SectionBits);
        Assert.Equal(16, SectionPos.SectionSize);
        Assert.Equal(4096, SectionPos.SectionBlockCount);
        Assert.Equal(15, SectionPos.SectionMask);
        Assert.Equal(8, SectionPos.SectionHalfSize);
        Assert.Equal(15, SectionPos.SectionMaxIndex);
    }

    [Fact]
    public void Of_Ints_StoresCoordinatesAndEqualsVec3i()
    {
        SectionPos pos = SectionPos.Of(1, -2, 3);
        Assert.Equal(1, pos.X);
        Assert.Equal(-2, pos.Y);
        Assert.Equal(3, pos.Z);
        Assert.Equal(new Vec3i(1, -2, 3), pos);
        Assert.True(new Vec3i(1, -2, 3).Equals(pos));
    }

    [Fact]
    public void Of_BlockPos_UsesArithmeticShift()
    {
        SectionPos pos = SectionPos.Of(new BlockPos(15, -1, 16));
        Assert.Equal(0, pos.X);
        Assert.Equal(-1, pos.Y);
        Assert.Equal(1, pos.Z);

        SectionPos negative = SectionPos.Of(new BlockPos(-16, -17, 31));
        Assert.Equal(-1, negative.X);
        Assert.Equal(-2, negative.Y);
        Assert.Equal(1, negative.Z);
    }

    [Fact]
    public void Of_Position_FloorsDoubleCoordinates()
    {
        Position pos = new FixedPosition(16.9, -0.1, 31.99);
        SectionPos section = SectionPos.Of(pos);
        Assert.Equal(1, section.X);
        Assert.Equal(-1, section.Y);
        Assert.Equal(1, section.Z);

        SectionPos negative = SectionPos.Of(new FixedPosition(15.9, -16.0, -16.1));
        Assert.Equal(0, negative.X);
        Assert.Equal(-1, negative.Y);
        Assert.Equal(-2, negative.Z);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, 0)]
    [InlineData(16, 1)]
    [InlineData(31, 1)]
    [InlineData(-1, -1)]
    [InlineData(-16, -1)]
    [InlineData(-17, -2)]
    [InlineData(int.MinValue, -134217728)]
    [InlineData(int.MaxValue, 134217727)]
    public void BlockToSectionCoord_Int_ShiftsRightArithmetically(int blockCoord, int expected)
    {
        Assert.Equal(expected, SectionPos.BlockToSectionCoord(blockCoord));
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(15.9, 0)]
    [InlineData(16.0, 1)]
    [InlineData(-0.1, -1)]
    [InlineData(-16.0, -1)]
    [InlineData(-16.1, -2)]
    public void BlockToSectionCoord_Double_FloorsThenShifts(double coord, int expected)
    {
        Assert.Equal(expected, SectionPos.BlockToSectionCoord(coord));
    }

    [Theory]
    [InlineData(0.0, 0)]
    [InlineData(15.999, 0)]
    [InlineData(16.0, 1)]
    [InlineData(-0.1, -1)]
    [InlineData(-16.1, -2)]
    [InlineData(double.NaN, 0)]
    public void PosToSectionCoord_FloorsThenShifts(double pos, int expected)
    {
        Assert.Equal(expected, SectionPos.PosToSectionCoord(pos));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(15, 15)]
    [InlineData(16, 0)]
    [InlineData(31, 15)]
    [InlineData(-1, 15)]
    [InlineData(-16, 0)]
    [InlineData(-17, 15)]
    public void SectionRelative_MasksLowFourBits(int blockCoord, int expected)
    {
        Assert.Equal(expected, SectionPos.SectionRelative(blockCoord));
    }

    [Fact]
    public void SectionRelativePos_PacksXThenZThenY()
    {
        Assert.Equal((short)306, SectionPos.SectionRelativePos(new BlockPos(1, 2, 3)));
        Assert.Equal(1, SectionPos.SectionRelativeX(306));
        Assert.Equal(2, SectionPos.SectionRelativeY(306));
        Assert.Equal(3, SectionPos.SectionRelativeZ(306));

        short all = SectionPos.SectionRelativePos(new BlockPos(31, 31, 31));
        Assert.Equal((short)4095, all);
        Assert.Equal(15, SectionPos.SectionRelativeX(all));
        Assert.Equal(15, SectionPos.SectionRelativeY(all));
        Assert.Equal(15, SectionPos.SectionRelativeZ(all));

        short negative = SectionPos.SectionRelativePos(new BlockPos(-1, -1, -1));
        Assert.Equal((short)4095, negative);
    }

    [Fact]
    public void SectionRelativeAccessors_UseUnsignedShiftOnNegativeShort()
    {
        short relative = unchecked((short)0x9213);
        Assert.Equal(2, SectionPos.SectionRelativeX(relative));
        Assert.Equal(3, SectionPos.SectionRelativeY(relative));
        Assert.Equal(1, SectionPos.SectionRelativeZ(relative));
    }

    [Fact]
    public void RelativeToBlock_AddsSectionOrigin()
    {
        SectionPos pos = SectionPos.Of(-1, 0, 1);
        short relative = SectionPos.SectionRelativePos(new BlockPos(1, 2, 3));

        Assert.Equal(-15, pos.RelativeToBlockX(relative));
        Assert.Equal(2, pos.RelativeToBlockY(relative));
        Assert.Equal(19, pos.RelativeToBlockZ(relative));
        Assert.Equal(new BlockPos(-15, 2, 19), pos.RelativeToBlockPos(relative));

        SectionPos negative = SectionPos.Of(-1, -1, -1);
        Assert.Equal(-1, negative.RelativeToBlockX(4095));
        Assert.Equal(-1, negative.RelativeToBlockY(4095));
        Assert.Equal(-1, negative.RelativeToBlockZ(4095));
        Assert.Equal(new BlockPos(-1, -1, -1), negative.RelativeToBlockPos(4095));
    }

    [Fact]
    public void SectionToBlockCoord_ShiftsLeftAndWraps()
    {
        Assert.Equal(0, SectionPos.SectionToBlockCoord(0));
        Assert.Equal(16, SectionPos.SectionToBlockCoord(1));
        Assert.Equal(-16, SectionPos.SectionToBlockCoord(-1));
        Assert.Equal(240, SectionPos.SectionToBlockCoord(15));
        Assert.Equal(-256, SectionPos.SectionToBlockCoord(-16));

        Assert.Equal(37, SectionPos.SectionToBlockCoord(2, 5));
        Assert.Equal(-1, SectionPos.SectionToBlockCoord(-1, 15));

        Assert.Equal(0, SectionPos.SectionToBlockCoord(1 << 28));
        Assert.Equal(int.MinValue, SectionPos.SectionToBlockCoord(1 << 27));
    }

    [Fact]
    public void MinMaxOriginAndCenter_MatchJava()
    {
        SectionPos pos = SectionPos.Of(1, 2, 3);
        Assert.Equal(16, pos.MinBlockX());
        Assert.Equal(32, pos.MinBlockY());
        Assert.Equal(48, pos.MinBlockZ());
        Assert.Equal(31, pos.MaxBlockX());
        Assert.Equal(47, pos.MaxBlockY());
        Assert.Equal(63, pos.MaxBlockZ());
        Assert.Equal(new BlockPos(16, 32, 48), pos.Origin());
        Assert.Equal(new BlockPos(24, 40, 56), pos.Center());

        SectionPos negative = SectionPos.Of(-1, -2, -3);
        Assert.Equal(-16, negative.MinBlockX());
        Assert.Equal(-32, negative.MinBlockY());
        Assert.Equal(-48, negative.MinBlockZ());
        Assert.Equal(-1, negative.MaxBlockX());
        Assert.Equal(-17, negative.MaxBlockY());
        Assert.Equal(-33, negative.MaxBlockZ());
        Assert.Equal(new BlockPos(-16, -32, -48), negative.Origin());
        Assert.Equal(new BlockPos(-8, -24, -40), negative.Center());
    }

    [Fact]
    public void AsLong_UsesJava22_20_22BitLayout()
    {
        Assert.Equal(1L << 42, SectionPos.AsLong(1, 0, 0));
        Assert.Equal(1L, SectionPos.AsLong(0, 1, 0));
        Assert.Equal(1L << 20, SectionPos.AsLong(0, 0, 1));
        Assert.Equal(4_398_049_656_834L, SectionPos.AsLong(1, 2, 3));
        Assert.Equal(-1L, SectionPos.AsLong(-1, -1, -1));
        Assert.Equal(-2097154L, SectionPos.AsLong(-1, -2, -3));

        // Values outside the signed 22-bit X and 20-bit Y fields wrap through the masks.
        Assert.Equal(long.MinValue, SectionPos.AsLong(2_097_152, 0, 0));
        Assert.Equal(-2_097_152, SectionPos.GetX(long.MinValue));
        Assert.Equal(524_288L, SectionPos.AsLong(0, 524_288, 0));
        Assert.Equal(-524_288, SectionPos.GetY(524_288L));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 2, 3)]
    [InlineData(-1, -2, -3)]
    [InlineData(2_097_151, 524_287, 2_097_151)]
    [InlineData(-2_097_152, -524_288, -2_097_152)]
    public void AsLong_And_OfLong_RoundTrip(int x, int y, int z)
    {
        long node = SectionPos.AsLong(x, y, z);
        Assert.Equal(x, SectionPos.GetX(node));
        Assert.Equal(y, SectionPos.GetY(node));
        Assert.Equal(z, SectionPos.GetZ(node));

        SectionPos pos = SectionPos.Of(node);
        Assert.Equal(x, pos.X);
        Assert.Equal(y, pos.Y);
        Assert.Equal(z, pos.Z);
        Assert.Equal(node, pos.AsLong());
    }

    [Fact]
    public void AsLong_BlockPos_ConvertsToSectionCoordinates()
    {
        Assert.Equal(SectionPos.AsLong(1, -1, 2), SectionPos.AsLong(new BlockPos(16, -1, 32)));
        Assert.Equal(SectionPos.AsLong(0, -1, -2), SectionPos.AsLong(new BlockPos(15, -16, -17)));
    }

    [Fact]
    public void BlockToSection_ConvertsPackedBlockNode()
    {
        Assert.Equal(
            SectionPos.AsLong(1, -1, 2),
            SectionPos.BlockToSection(BlockPos.AsLong(16, -1, 32)));
        Assert.Equal(
            SectionPos.AsLong(0, -1, -2),
            SectionPos.BlockToSection(BlockPos.AsLong(15, -16, -17)));
    }

    [Fact]
    public void Offset_Long_ChangesSectionCoordinates()
    {
        long node = SectionPos.AsLong(1, 2, 3);
        Assert.Equal(SectionPos.AsLong(2, 2, 3), SectionPos.Offset(node, Direction.East));
        Assert.Equal(SectionPos.AsLong(1, 1, 3), SectionPos.Offset(node, Direction.Down));
        Assert.Equal(SectionPos.AsLong(3, -1, 7), SectionPos.Offset(node, 2, -3, 4));
        Assert.Equal(long.MinValue, SectionPos.Offset(SectionPos.AsLong(2_097_151, 0, 0), 1, 0, 0));
    }

    [Fact]
    public void GetZeroNode_ClearsYBits()
    {
        Assert.Equal(SectionPos.AsLong(1, 0, 2), SectionPos.GetZeroNode(1, 2));
        long node = SectionPos.AsLong(-2, -5, 3);
        long zeroNode = SectionPos.GetZeroNode(node);
        Assert.Equal(SectionPos.AsLong(-2, 0, 3), zeroNode);
        Assert.Equal(0L, zeroNode & 0xFFFFFL);
    }

    [Fact]
    public void InstanceOffset_ReturnsSameForZeroAndNewForNonZero()
    {
        SectionPos pos = SectionPos.Of(1, 2, 3);
        Assert.Same(pos, pos.Offset(0, 0, 0));
        SectionPos moved = pos.Offset(2, -3, 4);
        Assert.NotSame(pos, moved);
        Assert.Equal(SectionPos.Of(3, -1, 7), moved);
        Assert.Equal(SectionPos.Of(1, 2, 3), pos);
    }

    [Fact]
    public void BetweenClosedStream_VisitsSectionsInXFastestYThenZOrder()
    {
        Assert.Equal(
            [
                SectionPos.Of(0, 0, 0),
                SectionPos.Of(1, 0, 0),
                SectionPos.Of(0, 1, 0),
                SectionPos.Of(1, 1, 0),
                SectionPos.Of(0, 0, 1),
                SectionPos.Of(1, 0, 1),
                SectionPos.Of(0, 1, 1),
                SectionPos.Of(1, 1, 1),
            ],
            SectionPos.BetweenClosedStream(0, 0, 0, 1, 1, 1).ToList());
    }

    [Fact]
    public void Cube_Visits3DNeighborhood()
    {
        var visited = SectionPos.Cube(SectionPos.Of(1, 2, 3), 1).ToList();

        Assert.Equal(27, visited.Count);
        Assert.Equal(27, visited.Distinct().Count());
        Assert.Equal(SectionPos.Of(0, 1, 2), visited[0]);
        Assert.Equal(SectionPos.Of(2, 3, 4), visited[^1]);
        Assert.Contains(SectionPos.Of(1, 2, 3), visited);

        var single = SectionPos.Cube(SectionPos.Of(4, 5, 6), 0).ToList();
        Assert.Equal([SectionPos.Of(4, 5, 6)], single);
    }

    [Fact]
    public void BlocksInside_ReturnsWholeSection()
    {
        var blocks = new List<(int X, int Y, int Z)>();
        foreach (BlockPos pos in SectionPos.Of(0, -1, 0).BlocksInside())
        {
            blocks.Add((pos.X, pos.Y, pos.Z));
        }

        Assert.Equal(SectionPos.SectionBlockCount, blocks.Count);
        Assert.Equal((0, -16, 0), blocks[0]);
        Assert.Equal((15, -1, 15), blocks[^1]);
        Assert.Equal(SectionPos.SectionBlockCount, blocks.Distinct().Count());
    }

    [Fact]
    public void AroundAndAtBlockPos_InsideOneSection_VisitsOnce()
    {
        var visited = new List<long>();
        SectionPos.AroundAndAtBlockPos(new BlockPos(24, 40, 56), visited.Add);
        Assert.Equal([SectionPos.AsLong(1, 2, 3)], visited);
    }

    [Fact]
    public void AroundAndAtBlockPos_OnBoundary_VisitsAllNeighborSectionsInJavaOrder()
    {
        long[] expected =
        [
            SectionPos.AsLong(0, -1, -1),
            SectionPos.AsLong(0, -1, 0),
            SectionPos.AsLong(0, 0, -1),
            SectionPos.AsLong(0, 0, 0),
            SectionPos.AsLong(1, -1, -1),
            SectionPos.AsLong(1, -1, 0),
            SectionPos.AsLong(1, 0, -1),
            SectionPos.AsLong(1, 0, 0),
        ];

        var visited = new List<long>();
        SectionPos.AroundAndAtBlockPos(15, 0, -1, visited.Add);
        Assert.Equal(expected, visited);

        var fromBlockPos = new List<long>();
        SectionPos.AroundAndAtBlockPos(new BlockPos(15, 0, -1), fromBlockPos.Add);
        Assert.Equal(expected, fromBlockPos);

        var fromPacked = new List<long>();
        SectionPos.AroundAndAtBlockPos(BlockPos.AsLong(15, 0, -1), fromPacked.Add);
        Assert.Equal(expected, fromPacked);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => SectionPos.Of((BlockPos)null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.Of((Position)null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.AsLong((BlockPos)null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.SectionRelativePos(null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.Offset(0L, null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.Cube(null!, 1));
        Assert.Throws<ArgumentNullException>(() => SectionPos.AroundAndAtBlockPos((BlockPos)null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => SectionPos.AroundAndAtBlockPos(0L, null!));
        Assert.Throws<ArgumentNullException>(() => SectionPos.AroundAndAtBlockPos(0, 0, 0, null!));
    }

    private sealed record FixedPosition(double X, double Y, double Z) : Position;
}
