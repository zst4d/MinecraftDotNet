using System.Globalization;
using MinecraftDotNet.Core;
using MinecraftDotNet.World.Phys;

namespace MinecraftDotNet.Util;

/// <summary>
/// Math helpers used across the game.
/// Partial port of the Java 26.3 <c>net.minecraft.util.Mth</c>: the scalar,
/// dependency-free helpers.
/// </summary>
/// <remarks>
/// <para>
/// Java narrowing conversions (double/float to int or long) saturate to the target
/// range and turn NaN into 0, as the JVM does; C# casts do not, so helpers here
/// convert explicitly.
/// </para>
/// <para>
/// Java <c>IllegalArgumentException</c> becomes <see cref="ArgumentException"/> and
/// <c>ArithmeticException</c> for division by zero becomes
/// <see cref="DivideByZeroException"/>.
/// </para>
/// <para>
/// Not yet ported: JOML-dependent helpers (<c>rotationAroundAxis</c>, axis constants).
/// </para>
/// </remarks>
public static class Mth
{
    public const float Pi = (float)Math.PI;
    public const float HalfPi = (float)(Math.PI / 2);
    public const float TwoPi = (float)(Math.PI * 2);
    public const float DegToRad = (float)(Math.PI / 180.0);
    public const float RadToDeg = 180.0F / (float)Math.PI;
    public const float Epsilon = 1.0E-5F;
    public static readonly float SqrtOfTwo = Sqrt(2.0F);

    private const int SinQuantization = 65536;
    private const int SinMask = 65535;
    private const int CosOffset = 16384;
    private const double SinScale = 10430.378350470453;
    private const double OneSixth = 0.16666666666666666;

    private static readonly float[] SinTable = new float[SinQuantization];

    private static readonly int[] MultiplyDeBruijnBitPosition =
    [
        0, 1, 28, 2, 29, 14, 24, 3, 30, 22, 20, 15, 25, 17, 4, 8,
        31, 27, 13, 23, 21, 19, 16, 7, 26, 12, 18, 6, 11, 5, 10, 9,
    ];

    private static readonly double FracBias = BitConverter.Int64BitsToDouble(4805340802404319232L);
    private static readonly double[] AsinTab = new double[257];
    private static readonly double[] CosTab = new double[257];

    static Mth()
    {
        for (int i = 0; i < SinTable.Length; i++)
        {
            SinTable[i] = (float)Math.Sin(i / SinScale);
        }

        for (int ind = 0; ind < 257; ind++)
        {
            double v = ind / 256.0;
            double asinv = Math.Asin(v);
            CosTab[ind] = Math.Cos(asinv);
            AsinTab[ind] = asinv;
        }
    }

    public static float Sin(double i) =>
        SinTable[(int)(DoubleToLong(i * SinScale) & SinMask)];

    public static float Cos(double i) =>
        SinTable[(int)(DoubleToLong(i * SinScale + CosOffset) & SinMask)];

    public static float Sqrt(float x) => (float)Math.Sqrt(x);

    public static int Floor(float v) => DoubleToInt(Math.Floor(v));

    public static int Floor(double v) => DoubleToInt(Math.Floor(v));

    public static long LFloor(double v) => DoubleToLong(Math.Floor(v));

    public static float Abs(float v) => Math.Abs(v);

    // Java Math.abs(int) returns int.MinValue unchanged for int.MinValue.
    public static int Abs(int v) => v < 0 ? unchecked(-v) : v;

    public static int Ceil(float v) => DoubleToInt(Math.Ceiling(v));

    public static int Ceil(double v) => DoubleToInt(Math.Ceiling(v));

    public static long CeilLong(double v) => DoubleToLong(Math.Ceiling(v));

    public static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);

    public static long Clamp(long value, long min, long max) => Math.Min(Math.Max(value, min), max);

    public static float Clamp(float value, float min, float max) =>
        value < min ? min : Math.Min(value, max);

    public static double Clamp(double value, double min, double max) =>
        value < min ? min : Math.Min(value, max);

    public static double ClampedLerp(double factor, double min, double max)
    {
        if (factor < 0.0)
        {
            return min;
        }

        return factor > 1.0 ? max : Lerp(factor, min, max);
    }

    public static float ClampedLerp(float factor, float min, float max)
    {
        if (factor < 0.0F)
        {
            return min;
        }

        return factor > 1.0F ? max : Lerp(factor, min, max);
    }

    public static int AbsMax(int a, int b) => Math.Max(Abs(a), Abs(b));

    public static float AbsMax(float a, float b) => Math.Max(Math.Abs(a), Math.Abs(b));

    public static double AbsMax(double a, double b) => Math.Max(Math.Abs(a), Math.Abs(b));

    public static int ChessboardDistance(int x0, int z0, int x1, int z1) =>
        unchecked(AbsMax(x1 - x0, z1 - z0));

    public static int FloorDiv(int a, int b)
    {
        if (b == 0)
        {
            throw new DivideByZeroException();
        }

        // Java: int.MinValue / -1 returns int.MinValue instead of overflowing.
        if (a == int.MinValue && b == -1)
        {
            return int.MinValue;
        }

        int result = a / b;
        if ((a ^ b) < 0 && unchecked(result * b) != a)
        {
            result--;
        }

        return result;
    }

    public static bool Equal(float a, float b) => Math.Abs(b - a) < 1.0E-5F;

    public static bool Equal(double a, double b) => Math.Abs(b - a) < 1.0E-5F;

    public static int PositiveModulo(int input, int mod) => FloorModInt(input, mod);

    public static float PositiveModulo(float input, float mod) => (input % mod + mod) % mod;

    public static double PositiveModulo(double input, double mod) => (input % mod + mod) % mod;

    public static bool IsMultipleOf(int dividend, int divisor)
    {
        if (divisor == 0)
        {
            throw new DivideByZeroException();
        }

        // Java: anything % -1 is 0 (including int.MinValue % -1).
        if (divisor == -1)
        {
            return true;
        }

        return dividend % divisor == 0;
    }

    public static sbyte PackDegrees(float angle) =>
        unchecked((sbyte)Floor(angle * 256.0F / 360.0F));

    public static float UnpackDegrees(sbyte rot) => rot * 360 / 256.0F;

    public static int WrapDegrees(int angle)
    {
        int normalizedAngle = angle % 360;
        if (normalizedAngle >= 180)
        {
            normalizedAngle -= 360;
        }

        if (normalizedAngle < -180)
        {
            normalizedAngle += 360;
        }

        return normalizedAngle;
    }

    public static float WrapDegrees(long angle)
    {
        float normalizedAngle = (float)(angle % 360L);
        if (normalizedAngle >= 180.0F)
        {
            normalizedAngle -= 360.0F;
        }

        if (normalizedAngle < -180.0F)
        {
            normalizedAngle += 360.0F;
        }

        return normalizedAngle;
    }

    public static float WrapDegrees(float angle)
    {
        float normalizedAngle = angle % 360.0F;
        if (normalizedAngle >= 180.0F)
        {
            normalizedAngle -= 360.0F;
        }

        if (normalizedAngle < -180.0F)
        {
            normalizedAngle += 360.0F;
        }

        return normalizedAngle;
    }

    public static double WrapDegrees(double angle)
    {
        double normalizedAngle = angle % 360.0;
        if (normalizedAngle >= 180.0)
        {
            normalizedAngle -= 360.0;
        }

        if (normalizedAngle < -180.0)
        {
            normalizedAngle += 360.0;
        }

        return normalizedAngle;
    }

    public static float WrapDegrees90(float angle)
    {
        float normalizedAngle = angle % 90.0F;
        if (normalizedAngle >= 45.0F)
        {
            normalizedAngle -= 90.0F;
        }

        if (normalizedAngle < -45.0F)
        {
            normalizedAngle += 90.0F;
        }

        return normalizedAngle;
    }

    public static float DegreesDifference(float fromAngle, float toAngle) =>
        WrapDegrees(toAngle - fromAngle);

    public static float DegreesDifferenceAbs(float angleA, float angleB) =>
        Abs(DegreesDifference(angleA, angleB));

    public static float RotateIfNecessary(float baseAngle, float targetAngle, float maxAngleDiff)
    {
        float deltaAngle = DegreesDifference(baseAngle, targetAngle);
        float deltaAngleClamped = Clamp(deltaAngle, -maxAngleDiff, maxAngleDiff);
        return targetAngle - deltaAngleClamped;
    }

    public static float Approach(float current, float target, float increment)
    {
        increment = Abs(increment);
        return current < target
            ? Clamp(current + increment, current, target)
            : Clamp(current - increment, target, current);
    }

    public static float ApproachDegrees(float current, float target, float increment)
    {
        float difference = DegreesDifference(current, target);
        return Approach(current, current + difference, increment);
    }

    public static int SmallestEncompassingPowerOfTwo(int input)
    {
        unchecked
        {
            int result = input - 1;
            result |= result >> 1;
            result |= result >> 2;
            result |= result >> 4;
            result |= result >> 8;
            result |= result >> 16;
            return result + 1;
        }
    }

    public static int SmallestSquareSide(int itemCount)
    {
        if (itemCount < 0)
        {
            throw new ArgumentException("itemCount must be greater than or equal to zero", nameof(itemCount));
        }

        return Ceil(Math.Sqrt(itemCount));
    }

    public static bool IsPowerOfTwo(int input) =>
        input != 0 && (input & unchecked(input - 1)) == 0;

    public static bool IsPowerOfTwo(long input) =>
        input != 0L && (input & unchecked(input - 1L)) == 0L;

    public static int CeilLog2(int input)
    {
        input = IsPowerOfTwo(input) ? input : SmallestEncompassingPowerOfTwo(input);
        return MultiplyDeBruijnBitPosition[(int)(unchecked(input * 125613361L) >> 27) & 31];
    }

    public static int Log2(int input) => CeilLog2(input) - (IsPowerOfTwo(input) ? 0 : 1);

    public static float Frac(float num) => num - Floor(num);

    public static double Frac(double num) => num - LFloor(num);

    public static long GetSeed(Vec3i vec)
    {
        ArgumentNullException.ThrowIfNull(vec);
        return GetSeed(vec.X, vec.Y, vec.Z);
    }

    public static long GetSeed(int x, int y, int z)
    {
        unchecked
        {
            long seed = (x * 3129871) ^ (z * 116129781L) ^ y;
            seed = seed * seed * 42317861L + seed * 11L;
            return seed >> 16;
        }
    }

    public static double InverseLerp(double value, double min, double max) =>
        (value - min) / (max - min);

    public static float InverseLerp(float value, float min, float max) =>
        (value - min) / (max - min);

    public static double Atan2(double y, double x)
    {
        double d2 = x * x + y * y;
        if (double.IsNaN(d2))
        {
            return double.NaN;
        }

        bool negY = y < 0.0;
        if (negY)
        {
            y = -y;
        }

        bool negX = x < 0.0;
        if (negX)
        {
            x = -x;
        }

        bool steep = y > x;
        if (steep)
        {
            (x, y) = (y, x);
        }

        double rinv = FastInvSqrt(d2);
        x *= rinv;
        y *= rinv;
        double yp = FracBias + y;
        int index = unchecked((int)BitConverter.DoubleToInt64Bits(yp));
        double phi = AsinTab[index];
        double cPhi = CosTab[index];
        double sPhi = yp - FracBias;
        double sd = y * cPhi - x * sPhi;
        double d = (6.0 + sd * sd) * sd * OneSixth;
        double theta = phi + d;
        if (steep)
        {
            theta = (Math.PI / 2) - theta;
        }

        if (negX)
        {
            theta = Math.PI - theta;
        }

        if (negY)
        {
            theta = -theta;
        }

        return theta;
    }

    public static double FastInvSqrt(double x)
    {
        double xhalf = 0.5 * x;
        long i = BitConverter.DoubleToInt64Bits(x);
        i = 6910469410427058090L - (i >> 1);
        x = BitConverter.Int64BitsToDouble(i);
        return x * (1.5 - xhalf * x * x);
    }

    public static float FastInvCubeRoot(float x)
    {
        // Java Float.floatToIntBits canonicalizes every NaN to 0x7fc00000.
        int i = float.IsNaN(x) ? 0x7FC00000 : BitConverter.SingleToInt32Bits(x);
        i = 1419967116 - i / 3;
        float y = BitConverter.Int32BitsToSingle(i);
        y = 0.6666667F * y + 1.0F / (3.0F * y * y * x);
        return 0.6666667F * y + 1.0F / (3.0F * y * y * x);
    }

    public static int HsvToRgb(float hue, float saturation, float value) =>
        HsvToArgb(hue, saturation, value, 0);

    public static int HsvToArgb(float hue, float saturation, float value, int alpha)
    {
        int h = DoubleToInt(hue * 6.0F) % 6;
        float f = hue * 6.0F - h;
        float p = value * (1.0F - saturation);
        float q = value * (1.0F - f * saturation);
        float t = value * (1.0F - (1.0F - f) * saturation);
        float red;
        float green;
        float blue;
        switch (h)
        {
            case 0:
                red = value;
                green = t;
                blue = p;
                break;
            case 1:
                red = q;
                green = value;
                blue = p;
                break;
            case 2:
                red = p;
                green = value;
                blue = t;
                break;
            case 3:
                red = p;
                green = q;
                blue = value;
                break;
            case 4:
                red = t;
                green = p;
                blue = value;
                break;
            case 5:
                red = value;
                green = p;
                blue = q;
                break;
            default:
                throw new InvalidOperationException(string.Create(
                    CultureInfo.InvariantCulture,
                    $"Something went wrong when converting from HSV to RGB. Input was {hue}, {saturation}, {value}"));
        }

        // Java ARGB.color(alpha, red, green, blue).
        return (alpha & 0xFF) << 24
            | (Clamp(DoubleToInt(red * 255.0F), 0, 255) & 0xFF) << 16
            | (Clamp(DoubleToInt(green * 255.0F), 0, 255) & 0xFF) << 8
            | Clamp(DoubleToInt(blue * 255.0F), 0, 255) & 0xFF;
    }

    public static int MurmurHash3Mixer(int hash)
    {
        unchecked
        {
            hash ^= hash >>> 16;
            hash *= -2048144789;
            hash ^= hash >>> 13;
            hash *= -1028477387;
            return hash ^ hash >>> 16;
        }
    }

    public static int BinarySearch(int from, int to, Func<int, bool> condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        int len = to - from;
        while (len > 0)
        {
            int half = len / 2;
            int middle = from + half;
            if (condition(middle))
            {
                len = half;
            }
            else
            {
                from = middle + 1;
                len -= half + 1;
            }
        }

        return from;
    }

    public static int LerpInt(float alpha1, int p0, int p1) =>
        unchecked(p0 + Floor(alpha1 * unchecked(p1 - p0)));

    public static int LerpDiscrete(float alpha1, int p0, int p1)
    {
        unchecked
        {
            int delta = p1 - p0;
            return p0 + Floor(alpha1 * (delta - 1)) + (alpha1 > 0.0F ? 1 : 0);
        }
    }

    public static float Lerp(float alpha1, float p0, float p1) => p0 + alpha1 * (p1 - p0);

    public static float Lerp2(float alpha1, float alpha2, float x00, float x10, float x01, float x11) =>
        Lerp(alpha2, Lerp(alpha1, x00, x10), Lerp(alpha1, x01, x11));

    public static float Lerp3(
        float alpha1,
        float alpha2,
        float alpha3,
        float x000,
        float x100,
        float x010,
        float x110,
        float x001,
        float x101,
        float x011,
        float x111) =>
        Lerp(alpha3, Lerp2(alpha1, alpha2, x000, x100, x010, x110), Lerp2(alpha1, alpha2, x001, x101, x011, x111));

    public static double Lerp(double alpha1, double p0, double p1) => p0 + alpha1 * (p1 - p0);

    public static double Lerp2(double alpha1, double alpha2, double x00, double x10, double x01, double x11) =>
        Lerp(alpha2, Lerp(alpha1, x00, x10), Lerp(alpha1, x01, x11));

    public static double Lerp3(
        double alpha1,
        double alpha2,
        double alpha3,
        double x000,
        double x100,
        double x010,
        double x110,
        double x001,
        double x101,
        double x011,
        double x111) =>
        Lerp(alpha3, Lerp2(alpha1, alpha2, x000, x100, x010, x110), Lerp2(alpha1, alpha2, x001, x101, x011, x111));

    public static float Catmullrom(float alpha, float p0, float p1, float p2, float p3) =>
        0.5F
        * (2.0F * p1
            + (p2 - p0) * alpha
            + (2.0F * p0 - 5.0F * p1 + 4.0F * p2 - p3) * alpha * alpha
            + (3.0F * p1 - p0 - 3.0F * p2 + p3) * alpha * alpha * alpha);

    public static float Smoothstep(float x) =>
        x * x * x * (x * (x * 6.0F - 15.0F) + 10.0F);

    public static float SmoothstepDerivative(float x) =>
        30.0F * x * x * (x - 1.0F) * (x - 1.0F);

    public static int Sign(double number)
    {
        if (number == 0.0)
        {
            return 0;
        }

        return number > 0.0 ? 1 : -1;
    }

    public static float RotLerp(float a, float from, float to) =>
        from + a * WrapDegrees(to - from);

    public static double RotLerp(double a, double from, double to) =>
        from + a * WrapDegrees(to - from);

    public static float RotLerpRad(float a, float from, float to)
    {
        float diff = to - from;
        while (diff < -Pi)
        {
            diff += TwoPi;
        }

        while (diff >= Pi)
        {
            diff -= TwoPi;
        }

        return from + a * diff;
    }

    public static float TriangleWave(float index, float period) =>
        (Math.Abs(index % period - period * 0.5F) - period * 0.25F) / (period * 0.25F);

    public static float Square(float x) => x * x;

    public static float Cube(float x) => x * x * x;

    public static double Square(double x) => x * x;

    public static int Square(int x) => unchecked(x * x);

    public static long Square(long x) => unchecked(x * x);

    public static double ClampedMap(double value, double fromMin, double fromMax, double toMin, double toMax) =>
        ClampedLerp(InverseLerp(value, fromMin, fromMax), toMin, toMax);

    public static float ClampedMap(float value, float fromMin, float fromMax, float toMin, float toMax) =>
        ClampedLerp(InverseLerp(value, fromMin, fromMax), toMin, toMax);

    public static double Map(double value, double fromMin, double fromMax, double toMin, double toMax) =>
        Lerp(InverseLerp(value, fromMin, fromMax), toMin, toMax);

    public static float Map(float value, float fromMin, float fromMax, float toMin, float toMax) =>
        Lerp(InverseLerp(value, fromMin, fromMax), toMin, toMax);

    public static int RoundToward(int input, int multiple) =>
        unchecked(PositiveCeilDiv(input, multiple) * multiple);

    public static long RoundToward(long input, long multiple) =>
        unchecked(PositiveCeilDiv(input, multiple) * multiple);

    public static int PositiveCeilDiv(int input, int divisor) =>
        unchecked(-FloorDiv(unchecked(-input), divisor));

    public static long PositiveCeilDiv(long input, long divisor) =>
        unchecked(-FloorDiv(unchecked(-input), divisor));

    public static double LengthSquared(double x, double y) => x * x + y * y;

    public static float LengthSquared(float x, float y) => x * x + y * y;

    public static double Length(double x, double y) => Math.Sqrt(LengthSquared(x, y));

    public static float Length(float x, float y) => (float)Math.Sqrt(LengthSquared(x, y));

    public static double LengthSquared(double x, double y, double z) => x * x + y * y + z * z;

    public static double Length(double x, double y, double z) => Math.Sqrt(LengthSquared(x, y, z));

    public static float Length(float x, float y, float z) => Sqrt(LengthSquared(x, y, z));

    public static float LengthSquared(float x, float y, float z) => x * x + y * y + z * z;

    public static int Quantize(double value, int quantizeResolution) =>
        unchecked(Floor(value / quantizeResolution) * quantizeResolution);

    public static int NextInt(RandomSource random, int minInclusive, int maxInclusive)
    {
        ArgumentNullException.ThrowIfNull(random);
        return minInclusive >= maxInclusive ? minInclusive : random.NextInt(maxInclusive - minInclusive + 1) + minInclusive;
    }

    public static float NextFloat(RandomSource random, float min, float max)
    {
        ArgumentNullException.ThrowIfNull(random);
        return min >= max ? min : random.NextFloat() * (max - min) + min;
    }

    public static double NextDouble(RandomSource random, double min, double max)
    {
        ArgumentNullException.ThrowIfNull(random);
        return min >= max ? min : random.NextDouble() * (max - min) + min;
    }

    public static int RandomBetweenInclusive(RandomSource random, int min, int maxInclusive)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.NextInt(maxInclusive - min + 1) + min;
    }

    public static float RandomBetween(RandomSource random, float min, float maxExclusive)
    {
        ArgumentNullException.ThrowIfNull(random);
        return random.NextFloat() * (maxExclusive - min) + min;
    }

    public static float Normal(RandomSource random, float mean, float deviation)
    {
        ArgumentNullException.ThrowIfNull(random);
        return mean + (float)random.NextGaussian() * deviation;
    }

    public static double Wobble(double coord) =>
        coord + (2.0 * RandomSource.CreateThreadLocalInstance(Floor(coord * 3000.0)).NextDouble() - 1.0) * 1.0E-7 / 2.0;

    public static Vec3 Lerp(double alpha, Vec3 p1, Vec3 p2) =>
        new(Lerp(alpha, p1.X, p2.X), Lerp(alpha, p1.Y, p2.Y), Lerp(alpha, p1.Z, p2.Z));

    public static float InvSqrt(float x) => 1.0F / Sqrt(x);

    public static double InvSqrt(double x) => 1.0 / Math.Sqrt(x);

    public static Guid CreateInsecureUUID(RandomSource random)
    {
        ArgumentNullException.ThrowIfNull(random);
        unchecked
        {
            long most = random.NextLong() & -61441L | 16384L;
            long least = random.NextLong() & 4611686018427387903L | long.MinValue;
            // Java UUID(most,least) bytes are big-endian; .NET Guid fields are little-endian.
            byte[] bytes = new byte[16];
            for (int i = 0; i < 8; i++)
            {
                bytes[i] = (byte)(most >> (56 - 8 * i));
                bytes[8 + i] = (byte)(least >> (56 - 8 * i));
            }
            // .NET Guid reads first fields little-endian; reverse them so ToString matches Java UUID.
            (bytes[0], bytes[3]) = (bytes[3], bytes[0]);
            (bytes[1], bytes[2]) = (bytes[2], bytes[1]);
            (bytes[4], bytes[5]) = (bytes[5], bytes[4]);
            (bytes[6], bytes[7]) = (bytes[7], bytes[6]);
            return new Guid(bytes);
        }
    }

    public static bool RayIntersectsAabb(Vec3 rayStart, Vec3 rayDir, AABB aabb)
    {
        double centerX = (aabb.MinX + aabb.MaxX) * 0.5;
        double boxExtentX = (aabb.MaxX - aabb.MinX) * 0.5;
        double diffX = rayStart.X - centerX;
        if (Math.Abs(diffX) > boxExtentX && diffX * rayDir.X >= 0.0) return false;
        double centerY = (aabb.MinY + aabb.MaxY) * 0.5;
        double boxExtentY = (aabb.MaxY - aabb.MinY) * 0.5;
        double diffY = rayStart.Y - centerY;
        if (Math.Abs(diffY) > boxExtentY && diffY * rayDir.Y >= 0.0) return false;
        double centerZ = (aabb.MinZ + aabb.MaxZ) * 0.5;
        double boxExtentZ = (aabb.MaxZ - aabb.MinZ) * 0.5;
        double diffZ = rayStart.Z - centerZ;
        if (Math.Abs(diffZ) > boxExtentZ && diffZ * rayDir.Z >= 0.0) return false;
        double andrewWooDiffX = Math.Abs(rayDir.X);
        double andrewWooDiffY = Math.Abs(rayDir.Y);
        double andrewWooDiffZ = Math.Abs(rayDir.Z);
        double f = rayDir.Y * diffZ - rayDir.Z * diffY;
        if (Math.Abs(f) > boxExtentY * andrewWooDiffZ + boxExtentZ * andrewWooDiffY) return false;
        f = rayDir.Z * diffX - rayDir.X * diffZ;
        if (Math.Abs(f) > boxExtentX * andrewWooDiffZ + boxExtentZ * andrewWooDiffX) return false;
        f = rayDir.X * diffY - rayDir.Y * diffX;
        return Math.Abs(f) < boxExtentX * andrewWooDiffY + boxExtentY * andrewWooDiffX;
    }

    /// <summary>
    /// Java <c>NumberUtils.toInt(input, def)</c>: <c>Integer.parseInt(input)</c>
    /// or <paramref name="def"/> when the string is null or not a decimal int.
    /// </summary>
    public static int GetInt(string? input, int def) =>
        input is null ? def : ParseJavaInt(input, def);

    private static int ParseJavaInt(string input, int def)
    {
        if (input.Length == 0)
        {
            return def;
        }

        int index = 0;
        bool negative = false;
        char first = input[0];
        if (first < '0')
        {
            if (first == '-')
            {
                negative = true;
            }
            else if (first != '+')
            {
                return def;
            }

            if (input.Length == 1)
            {
                return def;
            }

            index = 1;
        }

        int limit = negative ? int.MinValue : -int.MaxValue;
        int multmin = limit / 10;
        int result = 0;
        while (index < input.Length)
        {
            int digit = JavaDigit(input[index++]);
            if (digit < 0 || result < multmin)
            {
                return def;
            }

            result *= 10;
            if (result < limit + digit)
            {
                return def;
            }

            result -= digit;
        }

        return negative ? result : -result;
    }

    // Java Character.digit(char, 10): ASCII and Unicode decimal digits.
    private static int JavaDigit(char c) =>
        c >= '0' && c <= '9' ? c - '0' : CharUnicodeInfo.GetDecimalDigitValue(c);

    public static int MulAndTruncate(int numerator, int denominator, int factor)
    {
        if (denominator == 0) throw new DivideByZeroException();
        return unchecked(numerator * factor / denominator);
    }

    public static IEnumerable<int> OutFromOrigin(int origin, int lowerBound, int upperBound) =>
        OutFromOrigin(origin, lowerBound, upperBound, 1);

    public static IEnumerable<int> OutFromOrigin(int origin, int lowerBound, int upperBound, int stepSize)
    {
        if (lowerBound > upperBound)
            throw new ArgumentException(string.Create(CultureInfo.InvariantCulture, $"upperBound {upperBound} expected to be > lowerBound {lowerBound}"));
        if (stepSize < 1)
            throw new ArgumentException(string.Create(CultureInfo.InvariantCulture, $"step size expected to be >= 1, was {stepSize}"));
        int clampedOrigin = Clamp(origin, lowerBound, upperBound);
        return Iterate(clampedOrigin, lowerBound, upperBound, stepSize);

        static IEnumerable<int> Iterate(int clampedOrigin, int lowerBound, int upperBound, int stepSize)
        {
            int cursor = clampedOrigin;
            while (true)
            {
                int currentDistance = Abs(unchecked(clampedOrigin - cursor));
                if (!(unchecked(clampedOrigin - currentDistance) >= lowerBound || unchecked(clampedOrigin + currentDistance) <= upperBound))
                    yield break;
                yield return cursor;
                bool previousWasNegative = cursor <= clampedOrigin;
                int dist = Abs(unchecked(clampedOrigin - cursor));
                bool canMovePositive = unchecked(clampedOrigin + dist + stepSize) <= upperBound;
                if (!previousWasNegative || !canMovePositive)
                {
                    int attemptedStep = unchecked(clampedOrigin - dist - (previousWasNegative ? stepSize : 0));
                    if (attemptedStep >= lowerBound) { cursor = attemptedStep; continue; }
                }
                cursor = unchecked(clampedOrigin + dist + stepSize);
            }
        }
    }

    private static long FloorDiv(long a, long b)
    {
        if (b == 0) throw new DivideByZeroException();
        if (a == long.MinValue && b == -1) return long.MinValue;
        long result = a / b;
        if ((a ^ b) < 0 && unchecked(result * b) != a) result--;
        return result;
    }

    private static int FloorModInt(int x, int y)
    {
        if (y == 0)
        {
            throw new DivideByZeroException();
        }

        if (y == -1)
        {
            return 0;
        }

        int r = x % y;
        if ((x ^ y) < 0 && r != 0)
        {
            r += y;
        }

        return r;
    }

    // Java narrowing double -> int: NaN becomes 0, out-of-range saturates.
    internal static int DoubleToInt(double value)
    {
        if (double.IsNaN(value))
        {
            return 0;
        }

        if (value >= 2147483648.0)
        {
            return int.MaxValue;
        }

        if (value <= -2147483648.0)
        {
            return int.MinValue;
        }

        return (int)value;
    }

    // Java narrowing double -> long: NaN becomes 0, out-of-range saturates.
    internal static long DoubleToLong(double value)
    {
        if (double.IsNaN(value))
        {
            return 0L;
        }

        if (value >= 9223372036854775808.0)
        {
            return long.MaxValue;
        }

        if (value <= -9223372036854775808.0)
        {
            return long.MinValue;
        }

        return (long)value;
    }
}
