using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

/// <summary>
/// Expected behavior comes from Java 26.3 <c>net.minecraft.core.Cursor3D</c>:
/// closed box iteration with X varying fastest, then Y, then Z; type constants
/// count the boundary axes of the current point.
/// </summary>
public class Cursor3DTests
{
    [Fact]
    public void Constants_MatchJava()
    {
        Assert.Equal(0, Cursor3D.TypeInside);
        Assert.Equal(1, Cursor3D.TypeFace);
        Assert.Equal(2, Cursor3D.TypeEdge);
        Assert.Equal(3, Cursor3D.TypeCorner);
    }

    [Fact]
    public void Advance_VisitsXFastestThenYThenZ()
    {
        var cursor = new Cursor3D(-1, 5, -3, 0, 6, -2);
        var visited = new List<(int X, int Y, int Z)>();

        while (cursor.Advance())
        {
            visited.Add((cursor.NextX(), cursor.NextY(), cursor.NextZ()));
        }

        Assert.Equal(
            [
                (-1, 5, -3),
                (0, 5, -3),
                (-1, 6, -3),
                (0, 6, -3),
                (-1, 5, -2),
                (0, 5, -2),
                (-1, 6, -2),
                (0, 6, -2),
            ],
            visited);
        Assert.False(cursor.Advance());
        Assert.Equal((0, 6, -2), (cursor.NextX(), cursor.NextY(), cursor.NextZ()));
    }

    [Fact]
    public void GetNextType_CountsBoundaryAxes()
    {
        var cursor = new Cursor3D(0, 0, 0, 2, 2, 2);
        var selected = new Dictionary<(int X, int Y, int Z), int>();

        while (cursor.Advance())
        {
            (int X, int Y, int Z) pos = (cursor.NextX(), cursor.NextY(), cursor.NextZ());
            if (pos is (0, 0, 0) or (1, 1, 1) or (2, 1, 1) or (0, 0, 1))
            {
                selected[pos] = cursor.GetNextType();
            }
        }

        Assert.Equal(Cursor3D.TypeInside, selected[(1, 1, 1)]);
        Assert.Equal(Cursor3D.TypeFace, selected[(2, 1, 1)]);
        Assert.Equal(Cursor3D.TypeEdge, selected[(0, 0, 1)]);
        Assert.Equal(Cursor3D.TypeCorner, selected[(0, 0, 0)]);
    }

    [Fact]
    public void SingleCell_IsOneCorner()
    {
        var cursor = new Cursor3D(4, 5, 6, 4, 5, 6);

        Assert.True(cursor.Advance());
        Assert.Equal((4, 5, 6), (cursor.NextX(), cursor.NextY(), cursor.NextZ()));
        Assert.Equal(Cursor3D.TypeCorner, cursor.GetNextType());
        Assert.False(cursor.Advance());
    }

    [Fact]
    public void EmptyRange_DoesNotAdvance()
    {
        Assert.False(new Cursor3D(0, 0, 0, -1, 0, 0).Advance());
        Assert.False(new Cursor3D(0, 0, 0, 0, -1, 0).Advance());
        Assert.False(new Cursor3D(0, 0, 0, 0, 0, -1).Advance());
    }
}
