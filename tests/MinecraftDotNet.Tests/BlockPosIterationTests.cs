using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected behavior comes from Java 26.3 <c>net.minecraft.core.BlockPos</c>
/// deterministic iteration helpers: Java <c>Iterable</c>/<c>Stream</c> map to
/// <see cref="IEnumerable{T}"/> and iteration reuses one mutable position where
/// Java does.
/// </summary>
public class BlockPosIterationTests
{
    [Fact]
    public void BetweenClosed_VisitsXFastestThenYThenZ()
    {
        Assert.Equal(
            [
                (-1, 0, 0),
                (0, 0, 0),
                (-1, 1, 0),
                (0, 1, 0),
                (-1, 0, 1),
                (0, 0, 1),
                (-1, 1, 1),
                (0, 1, 1),
            ],
            Copy(BlockPos.BetweenClosed(-1, 0, 0, 0, 1, 1)));
    }

    [Fact]
    public void BetweenClosed_NormalizesBlockPosBounds()
    {
        var a = new BlockPos(1, 1, 1);
        var b = new BlockPos(0, 0, 0);

        Assert.Equal(
            Copy(BlockPos.BetweenClosed(0, 0, 0, 1, 1, 1)),
            Copy(BlockPos.BetweenClosed(a, b)));
    }

    [Fact]
    public void BetweenClosed_ReusesOneMutableBlockPos()
    {
        var seen = new List<BlockPos>();
        foreach (BlockPos pos in BlockPos.BetweenClosed(0, 0, 0, 1, 1, 0))
        {
            seen.Add(pos);
        }

        Assert.Equal(4, seen.Count);
        Assert.All(seen, pos => Assert.IsType<BlockPos.MutableBlockPos>(pos));
        Assert.All(seen, pos => Assert.Same(seen[0], pos));
    }

    [Fact]
    public void BetweenClosedStream_MatchesBetweenClosed()
    {
        Assert.Equal(
            Copy(BlockPos.BetweenClosed(0, 0, 0, 1, 1, 0)),
            Copy(BlockPos.BetweenClosedStream(0, 0, 0, 1, 1, 0)));
        Assert.Equal(
            Copy(BlockPos.BetweenClosed(new BlockPos(1, 1, 0), new BlockPos(0, 0, 0))),
            Copy(BlockPos.BetweenClosedStream(new BlockPos(1, 1, 0), new BlockPos(0, 0, 0))));
    }

    [Fact]
    public void BetweenClosed_EmptyRangeReturnsNoPositions()
    {
        Assert.Empty(Copy(BlockPos.BetweenClosed(0, 0, 0, -1, 0, 0)));
        Assert.Empty(Copy(BlockPos.BetweenClosedStream(0, 0, 0, 0, -1, 0)));
    }

    [Fact]
    public void WithinManhattan_MatchesJavaOrder()
    {
        Assert.Equal(
            [
                (0, 0, 0),
                (-1, 0, 0),
                (0, -1, 0),
                (0, 0, 1),
                (0, 0, -1),
                (0, 1, 0),
                (1, 0, 0),
            ],
            Copy(BlockPos.WithinManhattan(new BlockPos(0, 0, 0), 1)));

        Assert.Equal(
            [(10, -5, 2)],
            Copy(BlockPos.WithinManhattan(new BlockPos(10, -5, 2), 0)));
    }

    [Fact]
    public void WithinClippedManhattan_RespectsPerAxisReach()
    {
        Assert.Equal(
            [
                (0, 0, 0),
                (-1, 0, 0),
                (1, 0, 0),
            ],
            Copy(BlockPos.WithinClippedManhattan(new BlockPos(0, 0, 0), 1, 0, 0)));
    }

    [Fact]
    public void WithinBoxByManhattanDistance_ReturnsWholeBox()
    {
        var visited = Copy(BlockPos.WithinBoxByManhattanDistance(new BlockPos(0, 0, 0), 1, 1, 0));
        var expected = new HashSet<(int X, int Y, int Z)>();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                expected.Add((x, y, 0));
            }
        }

        Assert.Equal(9, visited.Count);
        Assert.Equal(expected, visited.ToHashSet());
    }

    [Fact]
    public void NeighborColumn_VisitsColumnThenFourNeighbors()
    {
        Assert.Equal(
            [
                (10, 64, -3),
                (10, 65, -3),
                (10, 66, -3),
                (10, 64, -4),
                (10, 65, -4),
                (10, 66, -4),
                (11, 64, -3),
                (11, 65, -3),
                (11, 66, -3),
                (10, 64, -2),
                (10, 65, -2),
                (10, 66, -2),
                (9, 64, -3),
                (9, 65, -3),
                (9, 66, -3),
            ],
            Copy(BlockPos.NeighborColumn(10, 64, -3, 66)));

        var downward = Copy(BlockPos.NeighborColumn(0, 5, 0, 3));
        Assert.Equal(15, downward.Count);
        Assert.Equal(
            [
                (0, 5, 0),
                (0, 4, 0),
                (0, 3, 0),
                (0, 5, -1),
                (0, 4, -1),
                (0, 3, -1),
            ],
            downward.Take(6));
    }

    [Fact]
    public void SpiralAround_VisitsSquareSpiralOrder()
    {
        Assert.Equal(
            [
                (0, 0, 0),
                (0, 0, -1),
                (1, 0, -1),
                (1, 0, 0),
                (1, 0, 1),
                (0, 0, 1),
                (-1, 0, 1),
                (-1, 0, 0),
                (-1, 0, -1),
            ],
            Copy(BlockPos.SpiralAround(new BlockPos(0, 0, 0), 1, Direction.North, Direction.East)));

        Assert.Equal(
            [(4, 5, 6)],
            Copy(BlockPos.SpiralAround(new BlockPos(4, 5, 6), 0, Direction.North, Direction.East)));
    }

    [Fact]
    public void SpiralAround_ReusesOneMutableBlockPos()
    {
        var seen = new List<BlockPos>();
        foreach (BlockPos pos in BlockPos.SpiralAround(new BlockPos(0, 0, 0), 1, Direction.North, Direction.East))
        {
            seen.Add(pos);
        }

        Assert.Equal(9, seen.Count);
        Assert.All(seen, pos => Assert.IsType<BlockPos.MutableBlockPos>(pos));
        Assert.All(seen, pos => Assert.Same(seen[0], pos));
    }

    [Fact]
    public void SpiralAround_SameAxisDirectionsThrow()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => BlockPos.SpiralAround(new BlockPos(0, 0, 0), 1, Direction.East, Direction.West));
        Assert.Equal("The two directions cannot be on the same axis", ex.Message);
    }

    [Fact]
    public void BreadthFirstTraversal_RespectsDepthAndAvoidsRevisits()
    {
        var processed = new List<(int X, int Y, int Z)>();
        int count = BlockPos.BreadthFirstTraversal(
            new BlockPos(0, 0, 0),
            3,
            100,
            (pos, enqueue) =>
            {
                if (pos.X < 10)
                {
                    enqueue(new BlockPos(pos.X + 1, 0, 0));
                }

                if (pos.X > 0)
                {
                    enqueue(new BlockPos(pos.X - 1, 0, 0));
                }
            },
            pos =>
            {
                processed.Add((pos.X, pos.Y, pos.Z));
                return BlockPos.TraversalNodeStatus.Accept;
            });

        Assert.Equal(4, count);
        Assert.Equal([(0, 0, 0), (1, 0, 0), (2, 0, 0), (3, 0, 0)], processed);
    }

    [Fact]
    public void BreadthFirstTraversal_RespectsSkipAndStop()
    {
        var skippedProcessed = new List<int>();
        int skipped = BlockPos.BreadthFirstTraversal(
            new BlockPos(0, 0, 0),
            2,
            100,
            (pos, enqueue) =>
            {
                if (pos.X == 0)
                {
                    enqueue(new BlockPos(1, 0, 0));
                    enqueue(new BlockPos(-1, 0, 0));
                }
            },
            pos =>
            {
                if (pos.X == 1)
                {
                    return BlockPos.TraversalNodeStatus.Skip;
                }

                skippedProcessed.Add(pos.X);
                return BlockPos.TraversalNodeStatus.Accept;
            });

        Assert.Equal(2, skipped);
        Assert.Equal([0, -1], skippedProcessed);

        var stoppedProcessed = new List<int>();
        int stopped = BlockPos.BreadthFirstTraversal(
            new BlockPos(0, 0, 0),
            10,
            100,
            (pos, enqueue) => enqueue(new BlockPos(pos.X + 1, 0, 0)),
            pos =>
            {
                if (pos.X == 2)
                {
                    return BlockPos.TraversalNodeStatus.Stop;
                }

                stoppedProcessed.Add(pos.X);
                return BlockPos.TraversalNodeStatus.Accept;
            });

        Assert.Equal(2, stopped);
        Assert.Equal([0, 1], stoppedProcessed);
    }

    [Fact]
    public void BreadthFirstTraversal_StopsAtMaxCountBeforeExpanding()
    {
        var expanded = new List<int>();
        int limited = BlockPos.BreadthFirstTraversal(
            new BlockPos(0, 0, 0),
            10,
            2,
            (pos, enqueue) =>
            {
                expanded.Add(pos.X);
                enqueue(new BlockPos(pos.X + 1, 0, 0));
            },
            _ => BlockPos.TraversalNodeStatus.Accept);

        Assert.Equal(2, limited);
        Assert.Equal([0], expanded);
    }

    [Fact]
    public void BreadthFirstTraversal_DeduplicatesQueuedPositions()
    {
        var processed = new List<int>();
        int count = BlockPos.BreadthFirstTraversal(
            new BlockPos(0, 0, 0),
            1,
            100,
            (pos, enqueue) =>
            {
                if (pos.X == 0)
                {
                    enqueue(new BlockPos(1, 0, 0));
                    enqueue(new BlockPos(1, 0, 0));
                    enqueue(new BlockPos(0, 0, 0));
                }
            },
            pos =>
            {
                processed.Add(pos.X);
                return BlockPos.TraversalNodeStatus.Accept;
            });

        Assert.Equal(2, count);
        Assert.Equal([0, 1], processed);
    }

    [Fact]
    public void NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => BlockPos.BetweenClosed(null!, new BlockPos(0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BetweenClosed(new BlockPos(0, 0, 0), null!));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BetweenClosedStream(null!, new BlockPos(0, 0, 0)));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BetweenClosedStream(new BlockPos(0, 0, 0), null!));
        Assert.Throws<ArgumentNullException>(() => BlockPos.WithinManhattan(null!, 1));
        Assert.Throws<ArgumentNullException>(() => BlockPos.WithinClippedManhattan(null!, 1, 1, 1));
        Assert.Throws<ArgumentNullException>(() => BlockPos.WithinBoxByManhattanDistance(null!, 1, 1, 1));
        Assert.Throws<ArgumentNullException>(() => BlockPos.SpiralAround(null!, 1, Direction.North, Direction.East));
        Assert.Throws<ArgumentNullException>(() => BlockPos.SpiralAround(new BlockPos(0, 0, 0), 1, null!, Direction.East));
        Assert.Throws<ArgumentNullException>(() => BlockPos.SpiralAround(new BlockPos(0, 0, 0), 1, Direction.North, null!));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BreadthFirstTraversal(null!, 0, 1, (_, _) => { }, _ => BlockPos.TraversalNodeStatus.Accept));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BreadthFirstTraversal(new BlockPos(0, 0, 0), 0, 1, null!, _ => BlockPos.TraversalNodeStatus.Accept));
        Assert.Throws<ArgumentNullException>(() => BlockPos.BreadthFirstTraversal(new BlockPos(0, 0, 0), 0, 1, (_, _) => { }, null!));
    }

    private static List<(int X, int Y, int Z)> Copy(IEnumerable<BlockPos> positions)
    {
        var result = new List<(int X, int Y, int Z)>();
        foreach (BlockPos pos in positions)
        {
            result.Add((pos.X, pos.Y, pos.Z));
        }

        return result;
    }
}
