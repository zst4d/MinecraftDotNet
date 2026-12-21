using MinecraftDotNet.Core;

namespace MinecraftDotNet.Util;

/// <summary>
/// Fixed-precision angle representation around the Y axis. Port of the Java 26.3
/// <c>net.minecraft.util.SegmentedAnglePrecision</c>.
/// </summary>
public sealed class SegmentedAnglePrecision
{
    private readonly int _mask;
    private readonly int _precision;
    private readonly float _degreeToAngle;
    private readonly float _angleToDegree;

    public SegmentedAnglePrecision(int bitPrecision)
    {
        if (bitPrecision < 2)
        {
            throw new ArgumentException("Precision cannot be less than 2 bits");
        }

        if (bitPrecision > 30)
        {
            throw new ArgumentException("Precision cannot be greater than 30 bits");
        }

        int twoPi = 1 << bitPrecision;
        _mask = twoPi - 1;
        _precision = bitPrecision;
        _degreeToAngle = twoPi / 360.0F;
        _angleToDegree = 360.0F / twoPi;
    }

    public bool IsSameAxis(int binaryAngleA, int binaryAngleB)
    {
        int semicircleMask = GetMask() >> 1;
        return (binaryAngleA & semicircleMask) == (binaryAngleB & semicircleMask);
    }

    public int FromDirection(Direction direction)
    {
        ArgumentNullException.ThrowIfNull(direction);
        if (direction.GetAxis().IsVertical())
        {
            return 0;
        }

        int segmentedAngle2bit = direction.Get2DDataValue();
        return segmentedAngle2bit << (_precision - 2);
    }

    public int FromDegreesWithTurns(float degrees) => JavaFloat.Round(degrees * _degreeToAngle);

    public int FromDegrees(float degrees) => Normalize(FromDegreesWithTurns(degrees));

    public float ToDegreesWithTurns(int binaryAngle) => binaryAngle * _angleToDegree;

    public float ToDegrees(int binaryAngle)
    {
        float degrees = ToDegreesWithTurns(Normalize(binaryAngle));
        return degrees >= 180.0F ? degrees - 360.0F : degrees;
    }

    public int Normalize(int binaryAngle) => binaryAngle & _mask;

    public int GetMask() => _mask;
}
