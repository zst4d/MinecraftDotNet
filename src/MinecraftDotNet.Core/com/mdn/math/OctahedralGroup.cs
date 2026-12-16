using MinecraftDotNet.Core;
using MinecraftDotNet.Util;

namespace com.mdn.math;

/// <summary>
/// The 48 symmetries of a cube.
/// Port of the Java 26.3 <c>com.mojang.math.OctahedralGroup</c>.
/// JOML matrix/vector helpers are intentionally omitted.
/// </summary>
public readonly struct OctahedralGroup : StringRepresentable, IEquatable<OctahedralGroup>
{
    public static readonly OctahedralGroup Identity = new(0, "identity", SymmetricGroup3.P123, false, false, false);
    public static readonly OctahedralGroup Rot180FaceXY = new(1, "rot_180_face_xy", SymmetricGroup3.P123, true, true, false);
    public static readonly OctahedralGroup Rot180FaceXZ = new(2, "rot_180_face_xz", SymmetricGroup3.P123, true, false, true);
    public static readonly OctahedralGroup Rot180FaceYZ = new(3, "rot_180_face_yz", SymmetricGroup3.P123, false, true, true);
    public static readonly OctahedralGroup Rot120NNN = new(4, "rot_120_nnn", SymmetricGroup3.P231, false, false, false);
    public static readonly OctahedralGroup Rot120NNP = new(5, "rot_120_nnp", SymmetricGroup3.P312, true, false, true);
    public static readonly OctahedralGroup Rot120NPN = new(6, "rot_120_npn", SymmetricGroup3.P312, false, true, true);
    public static readonly OctahedralGroup Rot120NPP = new(7, "rot_120_npp", SymmetricGroup3.P231, true, false, true);
    public static readonly OctahedralGroup Rot120PNN = new(8, "rot_120_pnn", SymmetricGroup3.P312, true, true, false);
    public static readonly OctahedralGroup Rot120PNP = new(9, "rot_120_pnp", SymmetricGroup3.P231, true, true, false);
    public static readonly OctahedralGroup Rot120PPN = new(10, "rot_120_ppn", SymmetricGroup3.P231, false, true, true);
    public static readonly OctahedralGroup Rot120PPP = new(11, "rot_120_ppp", SymmetricGroup3.P312, false, false, false);
    public static readonly OctahedralGroup Rot180EdgeXYNeg = new(12, "rot_180_edge_xy_neg", SymmetricGroup3.P213, true, true, true);
    public static readonly OctahedralGroup Rot180EdgeXYPos = new(13, "rot_180_edge_xy_pos", SymmetricGroup3.P213, false, false, true);
    public static readonly OctahedralGroup Rot180EdgeXZNeg = new(14, "rot_180_edge_xz_neg", SymmetricGroup3.P321, true, true, true);
    public static readonly OctahedralGroup Rot180EdgeXZPos = new(15, "rot_180_edge_xz_pos", SymmetricGroup3.P321, false, true, false);
    public static readonly OctahedralGroup Rot180EdgeYZNeg = new(16, "rot_180_edge_yz_neg", SymmetricGroup3.P132, true, true, true);
    public static readonly OctahedralGroup Rot180EdgeYZPos = new(17, "rot_180_edge_yz_pos", SymmetricGroup3.P132, true, false, false);
    public static readonly OctahedralGroup Rot90XNeg = new(18, "rot_90_x_neg", SymmetricGroup3.P132, false, false, true);
    public static readonly OctahedralGroup Rot90XPos = new(19, "rot_90_x_pos", SymmetricGroup3.P132, false, true, false);
    public static readonly OctahedralGroup Rot90YNeg = new(20, "rot_90_y_neg", SymmetricGroup3.P321, true, false, false);
    public static readonly OctahedralGroup Rot90YPos = new(21, "rot_90_y_pos", SymmetricGroup3.P321, false, false, true);
    public static readonly OctahedralGroup Rot90ZNeg = new(22, "rot_90_z_neg", SymmetricGroup3.P213, false, true, false);
    public static readonly OctahedralGroup Rot90ZPos = new(23, "rot_90_z_pos", SymmetricGroup3.P213, true, false, false);
    public static readonly OctahedralGroup Inversion = new(24, "inversion", SymmetricGroup3.P123, true, true, true);
    public static readonly OctahedralGroup InvertX = new(25, "invert_x", SymmetricGroup3.P123, true, false, false);
    public static readonly OctahedralGroup InvertY = new(26, "invert_y", SymmetricGroup3.P123, false, true, false);
    public static readonly OctahedralGroup InvertZ = new(27, "invert_z", SymmetricGroup3.P123, false, false, true);
    public static readonly OctahedralGroup Rot60RefNNN = new(28, "rot_60_ref_nnn", SymmetricGroup3.P312, true, true, true);
    public static readonly OctahedralGroup Rot60RefNNP = new(29, "rot_60_ref_nnp", SymmetricGroup3.P231, true, false, false);
    public static readonly OctahedralGroup Rot60RefNPN = new(30, "rot_60_ref_npn", SymmetricGroup3.P231, false, false, true);
    public static readonly OctahedralGroup Rot60RefNPP = new(31, "rot_60_ref_npp", SymmetricGroup3.P312, false, false, true);
    public static readonly OctahedralGroup Rot60RefPNN = new(32, "rot_60_ref_pnn", SymmetricGroup3.P231, false, true, false);
    public static readonly OctahedralGroup Rot60RefPNP = new(33, "rot_60_ref_pnp", SymmetricGroup3.P312, true, false, false);
    public static readonly OctahedralGroup Rot60RefPPN = new(34, "rot_60_ref_ppn", SymmetricGroup3.P312, false, true, false);
    public static readonly OctahedralGroup Rot60RefPPP = new(35, "rot_60_ref_ppp", SymmetricGroup3.P231, true, true, true);
    public static readonly OctahedralGroup SwapXY = new(36, "swap_xy", SymmetricGroup3.P213, false, false, false);
    public static readonly OctahedralGroup SwapYZ = new(37, "swap_yz", SymmetricGroup3.P132, false, false, false);
    public static readonly OctahedralGroup SwapXZ = new(38, "swap_xz", SymmetricGroup3.P321, false, false, false);
    public static readonly OctahedralGroup SwapNegXY = new(39, "swap_neg_xy", SymmetricGroup3.P213, true, true, false);
    public static readonly OctahedralGroup SwapNegYZ = new(40, "swap_neg_yz", SymmetricGroup3.P132, false, true, true);
    public static readonly OctahedralGroup SwapNegXZ = new(41, "swap_neg_xz", SymmetricGroup3.P321, true, false, true);
    public static readonly OctahedralGroup Rot90RefXNeg = new(42, "rot_90_ref_x_neg", SymmetricGroup3.P132, true, false, true);
    public static readonly OctahedralGroup Rot90RefXPos = new(43, "rot_90_ref_x_pos", SymmetricGroup3.P132, true, true, false);
    public static readonly OctahedralGroup Rot90RefYNeg = new(44, "rot_90_ref_y_neg", SymmetricGroup3.P321, true, true, false);
    public static readonly OctahedralGroup Rot90RefYPos = new(45, "rot_90_ref_y_pos", SymmetricGroup3.P321, false, true, true);
    public static readonly OctahedralGroup Rot90RefZNeg = new(46, "rot_90_ref_z_neg", SymmetricGroup3.P213, false, true, true);
    public static readonly OctahedralGroup Rot90RefZPos = new(47, "rot_90_ref_z_pos", SymmetricGroup3.P213, true, false, true);

    public static readonly OctahedralGroup BlockRotX270 = Rot90XPos;
    public static readonly OctahedralGroup BlockRotX180 = Rot180FaceYZ;
    public static readonly OctahedralGroup BlockRotX90 = Rot90XNeg;
    public static readonly OctahedralGroup BlockRotY270 = Rot90YPos;
    public static readonly OctahedralGroup BlockRotY180 = Rot180FaceXZ;
    public static readonly OctahedralGroup BlockRotY90 = Rot90YNeg;
    public static readonly OctahedralGroup BlockRotZ270 = Rot90ZPos;
    public static readonly OctahedralGroup BlockRotZ180 = Rot180FaceXY;
    public static readonly OctahedralGroup BlockRotZ90 = Rot90ZNeg;

    private static readonly OctahedralGroup[] All =
    [
        Identity, Rot180FaceXY, Rot180FaceXZ, Rot180FaceYZ,
        Rot120NNN, Rot120NNP, Rot120NPN, Rot120NPP, Rot120PNN, Rot120PNP, Rot120PPN, Rot120PPP,
        Rot180EdgeXYNeg, Rot180EdgeXYPos, Rot180EdgeXZNeg, Rot180EdgeXZPos, Rot180EdgeYZNeg, Rot180EdgeYZPos,
        Rot90XNeg, Rot90XPos, Rot90YNeg, Rot90YPos, Rot90ZNeg, Rot90ZPos,
        Inversion, InvertX, InvertY, InvertZ,
        Rot60RefNNN, Rot60RefNNP, Rot60RefNPN, Rot60RefNPP, Rot60RefPNN, Rot60RefPNP, Rot60RefPPN, Rot60RefPPP,
        SwapXY, SwapYZ, SwapXZ, SwapNegXY, SwapNegYZ, SwapNegXZ,
        Rot90RefXNeg, Rot90RefXPos, Rot90RefYNeg, Rot90RefYPos, Rot90RefZNeg, Rot90RefZPos,
    ];

    private static readonly OctahedralGroup[,] CayleyTable = BuildCayleyTable();
    private static readonly OctahedralGroup[] InverseTable = BuildInverseTable();

    private readonly int _ordinal;
    private readonly string? _name;
    private readonly bool _invertX;
    private readonly bool _invertY;
    private readonly bool _invertZ;
    private readonly SymmetricGroup3 _permutation;

    private OctahedralGroup(
        int ordinal,
        string name,
        SymmetricGroup3 permutation,
        bool invertX,
        bool invertY,
        bool invertZ)
    {
        _ordinal = ordinal;
        _name = name;
        _permutation = permutation;
        _invertX = invertX;
        _invertY = invertY;
        _invertZ = invertZ;
    }

    public static ReadOnlySpan<OctahedralGroup> Values => All;

    public int Ordinal => _ordinal;

    public string GetSerializedName() => _name ?? string.Empty;

    public OctahedralGroup Compose(OctahedralGroup that) => CayleyTable[_ordinal, that._ordinal];

    public OctahedralGroup Inverse() => InverseTable[_ordinal];

    public Direction Rotate(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        Direction.Axis oldAxis = direction.GetAxis();
        Direction.AxisDirection oldDirection = direction.GetAxisDirection();
        Direction.Axis newAxis = _permutation.Inverse().PermuteAxis(oldAxis);
        Direction.AxisDirection newDirection = Inverts(newAxis) ? oldDirection.Opposite() : oldDirection;
        return Direction.FromAxisAndDirection(newAxis, newDirection);
    }

    public bool Inverts(Direction.Axis axis)
    {
        ArgumentNullException.ThrowIfNull(axis);
        return ReferenceEquals(axis, Direction.Axis.X) ? _invertX
            : ReferenceEquals(axis, Direction.Axis.Y) ? _invertY
            : _invertZ;
    }

    public SymmetricGroup3 Permutation() => _permutation;

    public FrontAndTop? Rotate(FrontAndTop input)
    {
        ArgumentNullException.ThrowIfNull(input);
        // Java returns null when the rotated pair is not one of the twelve values.
        return FrontAndTop.FromFrontAndTop(Rotate(input.Front()), Rotate(input.Top()));
    }

    public bool Equals(OctahedralGroup other) => _ordinal == other._ordinal;

    public override bool Equals(object? obj) => obj is OctahedralGroup other && Equals(other);

    public override int GetHashCode() => _ordinal;

    public override string ToString() => _name ?? string.Empty;

    private int Trace() => Trace(_invertX, _invertY, _invertZ, _permutation);

    private static int Trace(bool invertX, bool invertY, bool invertZ, SymmetricGroup3 permutation)
    {
        int inversionIndex = (invertZ ? 4 : 0) + (invertY ? 2 : 0) + (invertX ? 1 : 0);
        return (permutation.Ordinal << 3) | inversionIndex;
    }

    private static OctahedralGroup[,] BuildCayleyTable()
    {
        OctahedralGroup[] byTrace = new OctahedralGroup[48];
        foreach (OctahedralGroup value in All)
        {
            byTrace[value.Trace()] = value;
        }

        OctahedralGroup[,] table = new OctahedralGroup[48, 48];
        foreach (OctahedralGroup first in All)
        {
            foreach (OctahedralGroup second in All)
            {
                SymmetricGroup3 composedPermutation = second._permutation.Compose(first._permutation);
                bool composedInvertX = first._invertX ^ second.Inverts(first._permutation.PermuteAxis(Direction.Axis.X));
                bool composedInvertY = first._invertY ^ second.Inverts(first._permutation.PermuteAxis(Direction.Axis.Y));
                bool composedInvertZ = first._invertZ ^ second.Inverts(first._permutation.PermuteAxis(Direction.Axis.Z));
                table[first._ordinal, second._ordinal] =
                    byTrace[Trace(composedInvertX, composedInvertY, composedInvertZ, composedPermutation)];
            }
        }

        return table;
    }

    private static OctahedralGroup[] BuildInverseTable()
    {
        OctahedralGroup[] table = new OctahedralGroup[48];
        foreach (OctahedralGroup value in All)
        {
            foreach (OctahedralGroup candidate in All)
            {
                if (value.Compose(candidate).Equals(Identity))
                {
                    table[value._ordinal] = candidate;
                    break;
                }
            }
        }

        return table;
    }
}
