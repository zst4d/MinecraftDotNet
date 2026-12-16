using com.mdn.math;
using MinecraftDotNet.Core;
using Xunit;

namespace MinecraftDotNet.Tests;

public class OctahedralGroupTests
{
    [Fact]
    public void Has_48_unique_values_with_expected_ids_and_aliases()
    {
        Assert.Equal(48, OctahedralGroup.Values.Length);
        HashSet<string> ids = [];
        for (int i = 0; i < OctahedralGroup.Values.Length; i++)
        {
            OctahedralGroup value = OctahedralGroup.Values[i];
            Assert.Equal(i, value.Ordinal);
            Assert.True(ids.Add(value.GetSerializedName()));
            Assert.Equal(value.GetSerializedName(), value.ToString());
        }

        Assert.Equal(OctahedralGroup.Rot90XPos, OctahedralGroup.BlockRotX270);
        Assert.Equal(OctahedralGroup.Rot180FaceYZ, OctahedralGroup.BlockRotX180);
        Assert.Equal(OctahedralGroup.Rot90XNeg, OctahedralGroup.BlockRotX90);
        Assert.Equal(OctahedralGroup.Rot90YPos, OctahedralGroup.BlockRotY270);
        Assert.Equal(OctahedralGroup.Rot180FaceXZ, OctahedralGroup.BlockRotY180);
        Assert.Equal(OctahedralGroup.Rot90YNeg, OctahedralGroup.BlockRotY90);
        Assert.Equal(OctahedralGroup.Rot90ZPos, OctahedralGroup.BlockRotZ270);
        Assert.Equal(OctahedralGroup.Rot180FaceXY, OctahedralGroup.BlockRotZ180);
        Assert.Equal(OctahedralGroup.Rot90ZNeg, OctahedralGroup.BlockRotZ90);
    }

    [Fact]
    public void Compose_and_inverse_match_all_rotations()
    {
        Direction[] directions =
        [
            Direction.Down, Direction.Up, Direction.North,
            Direction.South, Direction.West, Direction.East,
        ];

        foreach (OctahedralGroup first in OctahedralGroup.Values)
        {
            Assert.Equal(OctahedralGroup.Identity, first.Compose(first.Inverse()));
            Assert.Equal(OctahedralGroup.Identity, first.Inverse().Compose(first));
            foreach (OctahedralGroup second in OctahedralGroup.Values)
            {
                OctahedralGroup composed = first.Compose(second);
                foreach (Direction direction in directions)
                {
                    Assert.Same(
                        first.Rotate(second.Rotate(direction)),
                        composed.Rotate(direction));
                }
            }
        }
    }

    [Fact]
    public void Rotation_matches_java_examples_and_front_top_pairs()
    {
        Assert.Same(Direction.North, OctahedralGroup.Identity.Rotate(Direction.North));
        Assert.Same(Direction.East, OctahedralGroup.Rot90YNeg.Rotate(Direction.North));
        Assert.Same(Direction.West, OctahedralGroup.Rot90YPos.Rotate(Direction.North));
        Assert.Same(Direction.Down, OctahedralGroup.Rot180FaceXY.Rotate(Direction.Up));
        Assert.Same(Direction.East, OctahedralGroup.BlockRotY90.Rotate(Direction.North));
        Assert.Same(Direction.West, OctahedralGroup.BlockRotY270.Rotate(Direction.North));

        foreach (OctahedralGroup rotation in OctahedralGroup.Values)
        {
            foreach (Direction front in new[] { Direction.Down, Direction.Up, Direction.North, Direction.South, Direction.West, Direction.East })
            {
                foreach (Direction top in new[] { Direction.Down, Direction.Up, Direction.North, Direction.South, Direction.West, Direction.East })
                {
                    FrontAndTop? pair = FrontAndTop.FromFrontAndTop(front, top);
                    if (pair is null)
                    {
                        continue;
                    }

                    FrontAndTop? rotated = rotation.Rotate(pair);
                    if (rotated is not null)
                    {
                        Assert.Same(rotation.Rotate(front), rotated.Front());
                        Assert.Same(rotation.Rotate(top), rotated.Top());
                    }
                }
            }
        }
    }

    [Fact]
    public void Inverts_axes_and_permutation_helpers()
    {
        Assert.False(OctahedralGroup.Identity.Inverts(Direction.Axis.X));
        Assert.True(OctahedralGroup.InvertY.Inverts(Direction.Axis.Y));
        Assert.False(OctahedralGroup.InvertY.Inverts(Direction.Axis.X));
        Assert.Equal(SymmetricGroup3.P123, OctahedralGroup.Identity.Permutation());
        Assert.Equal(SymmetricGroup3.P321, OctahedralGroup.Rot90YNeg.Permutation());
        Assert.Equal(Direction.Axis.X, SymmetricGroup3.P321.PermuteAxis(Direction.Axis.Z));
        Assert.Equal(SymmetricGroup3.P123, SymmetricGroup3.P321.Compose(SymmetricGroup3.P321));
        Assert.Equal(SymmetricGroup3.P123, SymmetricGroup3.P231.Inverse().Compose(SymmetricGroup3.P231));
        Assert.Throws<ArgumentException>(() => SymmetricGroup3.P123.Permute(3));
    }
}
