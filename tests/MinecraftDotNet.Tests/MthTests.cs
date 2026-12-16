using MinecraftDotNet.Core;
using MinecraftDotNet.Util;
using Xunit;

namespace MinecraftDotNet.Tests;

public class MthTests
{
    [Fact]
    public void Constants_match_java()
    {
        Assert.Equal((float)Math.PI, Mth.Pi);
        Assert.Equal((float)(Math.PI / 2), Mth.HalfPi);
        Assert.Equal((float)(Math.PI * 2), Mth.TwoPi);
        Assert.Equal((float)(Math.PI / 180.0), Mth.DegToRad);
        Assert.Equal(180.0F / (float)Math.PI, Mth.RadToDeg);
        Assert.Equal(1.0E-5F, Mth.Epsilon);
        Assert.Equal((float)Math.Sqrt(2.0F), Mth.SqrtOfTwo);
    }

    [Fact]
    public void Sin_and_cos_use_quantized_lookup_table()
    {
        Assert.Equal(0.0F, Mth.Sin(0.0));
        Assert.Equal(1.0F, Mth.Cos(0.0));
        Assert.Equal(1.0F, Mth.Sin(Mth.HalfPi), 4);
        Assert.Equal(0.0F, Mth.Sin(Mth.Pi), 4);
        Assert.Equal(-1.0F, Mth.Cos(Mth.Pi), 4);
        Assert.Equal(-1.0F, Mth.Sin(-Mth.HalfPi), 4);
        Assert.Equal(0.5F, Mth.Sin(Mth.Pi / 6.0F), 4);
    }

    [Fact]
    public void Sqrt_floor_abs_ceil()
    {
        Assert.Equal(3.0F, Mth.Sqrt(9.0F));
        Assert.Equal(2, Mth.Floor(2.9F));
        Assert.Equal(-3, Mth.Floor(-2.1F));
        Assert.Equal(2, Mth.Floor(2.9));
        Assert.Equal(-3, Mth.Floor(-2.1));
        Assert.Equal(-2L, Mth.LFloor(-1.5));
        Assert.Equal(5.5F, Mth.Abs(-5.5F));
        Assert.Equal(5, Mth.Abs(-5));
        Assert.Equal(int.MinValue, Mth.Abs(int.MinValue));
        Assert.Equal(3, Mth.Ceil(2.1F));
        Assert.Equal(-2, Mth.Ceil(-2.9F));
        Assert.Equal(3, Mth.Ceil(2.1));
        Assert.Equal(2L, Mth.CeilLong(1.2));
        Assert.Equal(0L, Mth.CeilLong(0.0));
    }

    [Fact]
    public void Narrowing_conversions_saturate_and_map_nan_to_zero()
    {
        Assert.Equal(0, Mth.Floor(double.NaN));
        Assert.Equal(int.MaxValue, Mth.Floor(double.PositiveInfinity));
        Assert.Equal(int.MinValue, Mth.Floor(double.NegativeInfinity));
        Assert.Equal(0, Mth.Ceil(double.NaN));
        Assert.Equal(int.MaxValue, Mth.Ceil(1.0E300));
        Assert.Equal(int.MinValue, Mth.Ceil(-1.0E300));
        Assert.Equal(0L, Mth.LFloor(double.NaN));
        Assert.Equal(long.MaxValue, Mth.LFloor(1.0E300));
        Assert.Equal(long.MinValue, Mth.LFloor(-1.0E300));
        Assert.Equal(long.MinValue, Mth.CeilLong(double.NegativeInfinity));
    }

    [Fact]
    public void Clamp_and_clamped_lerp()
    {
        Assert.Equal(5, Mth.Clamp(5, 0, 10));
        Assert.Equal(0, Mth.Clamp(-1, 0, 10));
        Assert.Equal(10, Mth.Clamp(11, 0, 10));
        Assert.Equal(5L, Mth.Clamp(5L, 0L, 10L));
        Assert.Equal(10L, Mth.Clamp(11L, 0L, 10L));
        Assert.Equal(0.5F, Mth.Clamp(0.5F, 0.0F, 1.0F));
        Assert.Equal(1.0F, Mth.Clamp(2.0F, 0.0F, 1.0F));
        Assert.Equal(0.0, Mth.Clamp(-0.5, 0.0, 1.0));

        Assert.Equal(0.0, Mth.ClampedLerp(-1.0, 0.0, 10.0));
        Assert.Equal(20.0, Mth.ClampedLerp(2.0, 0.0, 20.0));
        Assert.Equal(5.0, Mth.ClampedLerp(0.5, 0.0, 10.0));
        Assert.Equal(0.0F, Mth.ClampedLerp(-1.0F, 0.0F, 10.0F));
        Assert.Equal(10.0F, Mth.ClampedLerp(2.0F, 0.0F, 10.0F));
        Assert.Equal(5.0F, Mth.ClampedLerp(0.5F, 0.0F, 10.0F));
    }

    [Fact]
    public void Abs_max_and_chessboard_distance()
    {
        Assert.Equal(7, Mth.AbsMax(-7, 3));
        Assert.Equal(7F, Mth.AbsMax(-2.5F, -7.0F));
        Assert.Equal(7.0, Mth.AbsMax(2.5, -7.0));
        Assert.Equal(3, Mth.ChessboardDistance(0, 0, 3, -2));
        Assert.Equal(5, Mth.ChessboardDistance(10, 10, 5, 8));
    }

    [Fact]
    public void Floor_div_and_equal()
    {
        Assert.Equal(3, Mth.FloorDiv(7, 2));
        Assert.Equal(-4, Mth.FloorDiv(-7, 2));
        Assert.Equal(-4, Mth.FloorDiv(7, -2));
        Assert.Equal(3, Mth.FloorDiv(-7, -2));
        Assert.Equal(int.MinValue, Mth.FloorDiv(int.MinValue, -1));
        Assert.Equal(-3, Mth.FloorDiv(-6, 2));
        Assert.Throws<DivideByZeroException>(() => Mth.FloorDiv(1, 0));

        Assert.True(Mth.Equal(1.0F, 1.000001F));
        Assert.False(Mth.Equal(1.0F, 1.0001F));
        Assert.True(Mth.Equal(1.0, 1.000001));
        Assert.False(Mth.Equal(1.0, 1.0001));
    }

    [Fact]
    public void Positive_modulo_and_multiples()
    {
        Assert.Equal(2, Mth.PositiveModulo(-1, 3));
        Assert.Equal(2, Mth.PositiveModulo(5, 3));
        Assert.Equal(1, Mth.PositiveModulo(-5, 3));
        Assert.Equal(-2, Mth.PositiveModulo(7, -3));
        Assert.Equal(0, Mth.PositiveModulo(int.MinValue, -1));
        Assert.Equal(2.0F, Mth.PositiveModulo(-1.0F, 3.0F));
        Assert.Equal(2.0, Mth.PositiveModulo(-1.0, 3.0));
        Assert.Throws<DivideByZeroException>(() => Mth.PositiveModulo(1, 0));

        Assert.True(Mth.IsMultipleOf(10, 5));
        Assert.False(Mth.IsMultipleOf(10, 3));
        Assert.True(Mth.IsMultipleOf(10, -1));
        Assert.True(Mth.IsMultipleOf(int.MinValue, -1));
        Assert.True(Mth.IsMultipleOf(0, 7));
        Assert.Throws<DivideByZeroException>(() => Mth.IsMultipleOf(1, 0));
    }

    [Fact]
    public void Degree_packing_and_wrapping()
    {
        Assert.Equal((sbyte)0, Mth.PackDegrees(0.0F));
        Assert.Equal((sbyte)64, Mth.PackDegrees(90.0F));
        Assert.Equal(unchecked((sbyte)128), Mth.PackDegrees(180.0F));
        Assert.Equal((sbyte)-64, Mth.PackDegrees(-90.0F));
        Assert.Equal((sbyte)-1, Mth.PackDegrees(359.0F));

        Assert.Equal(90.0F, Mth.UnpackDegrees(64));
        Assert.Equal(-90.0F, Mth.UnpackDegrees(-64));
        Assert.Equal(-1.40625F, Mth.UnpackDegrees(-1));

        Assert.Equal(0, Mth.WrapDegrees(360));
        Assert.Equal(30, Mth.WrapDegrees(30));
        Assert.Equal(-170, Mth.WrapDegrees(190));
        Assert.Equal(-180, Mth.WrapDegrees(180));
        Assert.Equal(-180, Mth.WrapDegrees(-180));
        Assert.Equal(170, Mth.WrapDegrees(-190));
        Assert.Equal(-180, Mth.WrapDegrees(540));
        Assert.Equal(-180, Mth.WrapDegrees(-540));
        Assert.Equal(127, Mth.WrapDegrees(int.MaxValue));

        Assert.Equal(-170.0F, Mth.WrapDegrees(190L));
        Assert.Equal(-180.0F, Mth.WrapDegrees(180L));
        Assert.Equal(170.0F, Mth.WrapDegrees(-190L));
        Assert.Equal(-170.0F, Mth.WrapDegrees(190.0F));
        Assert.Equal(170.0F, Mth.WrapDegrees(-190.0F));
        Assert.Equal(-170.0, Mth.WrapDegrees(190.0));
        Assert.Equal(0.0F, Mth.WrapDegrees(360.0F));
        Assert.Equal(-180.0, Mth.WrapDegrees(180.0));

        Assert.Equal(0.0F, Mth.WrapDegrees90(90.0F));
        Assert.Equal(-40.0F, Mth.WrapDegrees90(50.0F));
        Assert.Equal(40.0F, Mth.WrapDegrees90(-50.0F));
        Assert.Equal(-45.0F, Mth.WrapDegrees90(45.0F));
        Assert.Equal(-45.0F, Mth.WrapDegrees90(-45.0F));
    }

    [Fact]
    public void Degrees_difference_rotate_and_approach()
    {
        Assert.Equal(-20.0F, Mth.DegreesDifference(10.0F, 350.0F));
        Assert.Equal(20.0F, Mth.DegreesDifferenceAbs(10.0F, 350.0F));
        Assert.Equal(10.0F, Mth.DegreesDifferenceAbs(10.0F, 20.0F));

        Assert.Equal(355.0F, Mth.RotateIfNecessary(10.0F, 350.0F, 5.0F));
        Assert.Equal(10.0F, Mth.RotateIfNecessary(10.0F, 15.0F, 5.0F));
        Assert.Equal(10.0F, Mth.RotateIfNecessary(10.0F, 12.0F, 5.0F));

        Assert.Equal(3.0F, Mth.Approach(0.0F, 10.0F, 3.0F));
        Assert.Equal(10.0F, Mth.Approach(0.0F, 10.0F, 20.0F));
        Assert.Equal(7.0F, Mth.Approach(10.0F, 0.0F, 3.0F));
        Assert.Equal(3.0F, Mth.Approach(0.0F, 10.0F, -3.0F));
        Assert.Equal(0.0F, Mth.Approach(10.0F, 0.0F, 20.0F));

        Assert.Equal(355.0F, Mth.ApproachDegrees(350.0F, 10.0F, 5.0F));
        Assert.Equal(360.0F, Mth.ApproachDegrees(355.0F, 10.0F, 5.0F));
    }

    [Fact]
    public void Powers_of_two_and_logs()
    {
        Assert.Equal(0, Mth.SmallestEncompassingPowerOfTwo(0));
        Assert.Equal(1, Mth.SmallestEncompassingPowerOfTwo(1));
        Assert.Equal(2, Mth.SmallestEncompassingPowerOfTwo(2));
        Assert.Equal(4, Mth.SmallestEncompassingPowerOfTwo(3));
        Assert.Equal(8, Mth.SmallestEncompassingPowerOfTwo(5));
        Assert.Equal(128, Mth.SmallestEncompassingPowerOfTwo(100));
        Assert.Equal(33554432, Mth.SmallestEncompassingPowerOfTwo(30000000));

        Assert.Equal(0, Mth.SmallestSquareSide(0));
        Assert.Equal(1, Mth.SmallestSquareSide(1));
        Assert.Equal(2, Mth.SmallestSquareSide(2));
        Assert.Equal(3, Mth.SmallestSquareSide(9));
        Assert.Equal(3, Mth.SmallestSquareSide(5));
        ArgumentException ex = Assert.Throws<ArgumentException>(() => Mth.SmallestSquareSide(-1));
        Assert.Equal("itemCount", ex.ParamName);
        Assert.StartsWith("itemCount must be greater than or equal to zero", ex.Message);

        Assert.True(Mth.IsPowerOfTwo(1));
        Assert.True(Mth.IsPowerOfTwo(2));
        Assert.True(Mth.IsPowerOfTwo(1024));
        Assert.False(Mth.IsPowerOfTwo(0));
        Assert.False(Mth.IsPowerOfTwo(3));
        Assert.False(Mth.IsPowerOfTwo(-4));
        Assert.True(Mth.IsPowerOfTwo(int.MinValue));
        Assert.True(Mth.IsPowerOfTwo(1L << 62));
        Assert.False(Mth.IsPowerOfTwo(0L));
        Assert.False(Mth.IsPowerOfTwo(1L << 62 | 1L));

        Assert.Equal(0, Mth.CeilLog2(1));
        Assert.Equal(1, Mth.CeilLog2(2));
        Assert.Equal(2, Mth.CeilLog2(3));
        Assert.Equal(2, Mth.CeilLog2(4));
        Assert.Equal(3, Mth.CeilLog2(5));
        Assert.Equal(5, Mth.CeilLog2(17));
        Assert.Equal(25, Mth.CeilLog2(30000000));

        Assert.Equal(0, Mth.Log2(1));
        Assert.Equal(1, Mth.Log2(2));
        Assert.Equal(1, Mth.Log2(3));
        Assert.Equal(2, Mth.Log2(4));
        Assert.Equal(24, Mth.Log2(30000000));
    }

    [Fact]
    public void Frac_inverse_lerp_and_seed()
    {
        Assert.Equal(0.75F, Mth.Frac(1.75F));
        Assert.Equal(0.75F, Mth.Frac(-0.25F));
        Assert.Equal(0.75, Mth.Frac(1.75));
        Assert.Equal(0.75, Mth.Frac(-0.25));

        Assert.Equal(0.5, Mth.InverseLerp(5.0, 0.0, 10.0));
        Assert.Equal(0.25F, Mth.InverseLerp(2.5F, 0.0F, 10.0F));

        Assert.Equal(0L, Mth.GetSeed(0, 0, 0));
        Assert.Equal(-33674130277896L, Mth.GetSeed(1, 2, 3));
        Assert.Equal(-110616059594089L, Mth.GetSeed(-1, 64, -100));
        Assert.Equal(133253909923961L, Mth.GetSeed(123456, -64, 98765));
        Assert.Equal(-33674130277896L, Mth.GetSeed(new Vec3i(1, 2, 3)));
        Assert.Throws<ArgumentNullException>(() => Mth.GetSeed(null!));
    }

    [Fact]
    public void Atan2_matches_math_for_representative_values()
    {
        (double y, double x)[] inputs =
        {
            (0.0, 1.0),
            (1.0, 0.0),
            (0.0, -1.0),
            (-1.0, 0.0),
            (1.0, 1.0),
            (-1.0, 1.0),
            (-1.0, -1.0),
            (1.0, -1.0),
            (2.0, 3.0),
            (-3.0, 2.0),
            (0.5, -0.25),
        };

        foreach ((double y, double x) in inputs)
        {
            Assert.Equal(Math.Atan2(y, x), Mth.Atan2(y, x), 3);
        }

        Assert.Equal(0.0, Mth.Atan2(0.0, 0.0));
        Assert.True(double.IsNaN(Mth.Atan2(double.NaN, 1.0)));
        Assert.True(double.IsNaN(Mth.Atan2(1.0, double.NaN)));
    }

    [Fact]
    public void Fast_inverse_sqrt_and_cube_root_are_close()
    {
        Assert.Equal(0.5, Mth.FastInvSqrt(4.0), 2);
        Assert.Equal(0.1, Mth.FastInvSqrt(100.0), 2);
        Assert.Equal(0.5F, Mth.FastInvCubeRoot(8.0F), 2);
        Assert.Equal(0.25F, Mth.FastInvCubeRoot(64.0F), 2);
        Assert.True(float.IsNaN(Mth.FastInvCubeRoot(float.NaN)));
    }

    [Fact]
    public void Hsv_to_rgb_and_argb()
    {
        Assert.Equal(0xFF0000, Mth.HsvToRgb(0.0F, 1.0F, 1.0F));
        Assert.Equal(unchecked((int)0xFFFF0000), Mth.HsvToArgb(0.0F, 1.0F, 1.0F, 255));
        Assert.Equal(0x00FFFF, Mth.HsvToRgb(0.5F, 1.0F, 1.0F));
        Assert.Equal(unchecked((int)0xFF00FFFF), Mth.HsvToArgb(0.5F, 1.0F, 1.0F, 255));
        Assert.Equal(0xFFFFFF, Mth.HsvToRgb(0.2F, 0.0F, 1.0F));
        Assert.Equal(unchecked((int)0x80FFFFFF), Mth.HsvToArgb(0.2F, 0.0F, 1.0F, 128));
        Assert.Equal(0, Mth.HsvToRgb(0.3F, 1.0F, 0.0F));
        Assert.Equal(unchecked((int)0xFF000000), Mth.HsvToArgb(0.3F, 1.0F, 0.0F, 255));

        InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => Mth.HsvToRgb(-0.3F, 1.0F, 1.0F));
        Assert.Contains("Something went wrong when converting from HSV to RGB. Input was ", ex.Message);
    }

    [Fact]
    public void Murmur_hash_3_mixer()
    {
        Assert.Equal(0, Mth.MurmurHash3Mixer(0));
        Assert.Equal(1364076727, Mth.MurmurHash3Mixer(1));
        Assert.Equal(-478359108, Mth.MurmurHash3Mixer(0x12345678));
        Assert.Equal(-2114883783, Mth.MurmurHash3Mixer(-1));
        Assert.Equal(-1168058214, Mth.MurmurHash3Mixer(123456789));
    }

    [Fact]
    public void Binary_search_finds_first_matching_index()
    {
        Assert.Equal(5, Mth.BinarySearch(0, 10, i => i >= 5));
        Assert.Equal(0, Mth.BinarySearch(0, 10, _ => true));
        Assert.Equal(10, Mth.BinarySearch(0, 10, _ => false));
        Assert.Equal(3, Mth.BinarySearch(3, 3, _ => false));
        Assert.Equal(2, Mth.BinarySearch(-2, 5, i => i * i >= 4));
        Assert.Throws<ArgumentNullException>(() => Mth.BinarySearch(0, 1, null!));
    }

    [Fact]
    public void Lerp_family()
    {
        Assert.Equal(5, Mth.LerpInt(0.5F, 0, 10));
        Assert.Equal(13, Mth.LerpInt(0.33F, 10, 20));
        Assert.Equal(5, Mth.LerpInt(0.5F, 10, 0));

        Assert.Equal(5, Mth.LerpDiscrete(0.5F, 0, 10));
        Assert.Equal(0, Mth.LerpDiscrete(0.0F, 0, 10));
        Assert.Equal(1, Mth.LerpDiscrete(0.01F, 0, 10));
        Assert.Equal(10, Mth.LerpDiscrete(1.0F, 0, 10));

        Assert.Equal(5.0F, Mth.Lerp(0.5F, 0.0F, 10.0F));
        Assert.Equal(5.0, Mth.Lerp(0.25, 4.0, 8.0));
        Assert.Equal(7.5F, Mth.Lerp2(0.5F, 0.5F, 0.0F, 10.0F, 0.0F, 20.0F));
        Assert.Equal(7.5, Mth.Lerp2(0.5, 0.5, 0.0, 10.0, 0.0, 20.0));
        Assert.Equal(0.0F, Mth.Lerp3(0.0F, 0.0F, 0.0F, 0.0F, 1.0F, 2.0F, 3.0F, 4.0F, 5.0F, 6.0F, 7.0F));
        Assert.Equal(7.0F, Mth.Lerp3(1.0F, 1.0F, 1.0F, 0.0F, 1.0F, 2.0F, 3.0F, 4.0F, 5.0F, 6.0F, 7.0F));
        Assert.Equal(3.5F, Mth.Lerp3(0.5F, 0.5F, 0.5F, 0.0F, 1.0F, 2.0F, 3.0F, 4.0F, 5.0F, 6.0F, 7.0F));
        Assert.Equal(3.5, Mth.Lerp3(0.5, 0.5, 0.5, 0.0, 1.0, 2.0, 3.0, 4.0, 5.0, 6.0, 7.0));
    }

    [Fact]
    public void Catmullrom_smoothstep_sign_and_rot_lerp()
    {
        Assert.Equal(2.0F, Mth.Catmullrom(0.0F, 1.0F, 2.0F, 3.0F, 4.0F));
        Assert.Equal(3.0F, Mth.Catmullrom(1.0F, 1.0F, 2.0F, 3.0F, 4.0F));
        Assert.Equal(1.5F, Mth.Catmullrom(0.5F, 0.0F, 1.0F, 2.0F, 3.0F));

        Assert.Equal(0.0F, Mth.Smoothstep(0.0F));
        Assert.Equal(0.5F, Mth.Smoothstep(0.5F));
        Assert.Equal(1.0F, Mth.Smoothstep(1.0F));
        Assert.Equal(1.875F, Mth.SmoothstepDerivative(0.5F));
        Assert.Equal(0.0F, Mth.SmoothstepDerivative(0.0F));
        Assert.Equal(0.0F, Mth.SmoothstepDerivative(1.0F));

        Assert.Equal(0, Mth.Sign(0.0));
        Assert.Equal(0, Mth.Sign(-0.0));
        Assert.Equal(1, Mth.Sign(5.0));
        Assert.Equal(-1, Mth.Sign(-5.0));
        Assert.Equal(-1, Mth.Sign(double.NaN));

        Assert.Equal(360.0F, Mth.RotLerp(0.5F, 350.0F, 10.0F));
        Assert.Equal(360.0, Mth.RotLerp(0.5, 350.0, 10.0));
        Assert.Equal(0.5F * (3.5F - (float)(Math.PI * 2)), Mth.RotLerpRad(0.5F, 0.0F, 3.5F), 4);
    }

    [Fact]
    public void Triangle_wave_squares_cubes_and_lengths()
    {
        Assert.Equal(1.0F, Mth.TriangleWave(0.0F, 4.0F));
        Assert.Equal(-1.0F, Mth.TriangleWave(2.0F, 4.0F));
        Assert.Equal(0.0F, Mth.TriangleWave(1.0F, 4.0F));
        Assert.Equal(0.0F, Mth.TriangleWave(3.0F, 4.0F));
        Assert.Equal(1.0F, Mth.TriangleWave(4.0F, 4.0F));

        Assert.Equal(9.0F, Mth.Square(-3.0F));
        Assert.Equal(8.0F, Mth.Cube(2.0F));
        Assert.Equal(2.25, Mth.Square(1.5));
        Assert.Equal(16, Mth.Square(-4));
        Assert.Equal(10000000000L, Mth.Square(100000L));

        Assert.Equal(25.0, Mth.LengthSquared(3.0, 4.0));
        Assert.Equal(5.0, Mth.Length(3.0, 4.0));
        Assert.Equal(25.0F, Mth.LengthSquared(3.0F, 4.0F));
        Assert.Equal(5.0F, Mth.Length(3.0F, 4.0F));
        Assert.Equal(49.0, Mth.LengthSquared(2.0, 3.0, 6.0));
        Assert.Equal(7.0, Mth.Length(2.0, 3.0, 6.0));
        Assert.Equal(49.0F, Mth.LengthSquared(2.0F, 3.0F, 6.0F));
        Assert.Equal(7.0F, Mth.Length(2.0F, 3.0F, 6.0F));
    }

    [Fact]
    public void Map_clamped_map_round_toward_and_quantize()
    {
        Assert.Equal(50.0, Mth.Map(5.0, 0.0, 10.0, 0.0, 100.0));
        Assert.Equal(150.0, Mth.Map(15.0, 0.0, 10.0, 0.0, 100.0));
        Assert.Equal(50.0F, Mth.Map(5.0F, 0.0F, 10.0F, 0.0F, 100.0F));

        Assert.Equal(0.0, Mth.ClampedMap(-5.0, 0.0, 10.0, 0.0, 100.0));
        Assert.Equal(50.0, Mth.ClampedMap(5.0, 0.0, 10.0, 0.0, 100.0));
        Assert.Equal(100.0, Mth.ClampedMap(15.0, 0.0, 10.0, 0.0, 100.0));
        Assert.Equal(100.0F, Mth.ClampedMap(15.0F, 0.0F, 10.0F, 0.0F, 100.0F));

        Assert.Equal(2, Mth.PositiveCeilDiv(5, 4));
        Assert.Equal(1, Mth.PositiveCeilDiv(4, 4));
        Assert.Equal(0, Mth.PositiveCeilDiv(0, 4));
        Assert.Equal(-1, Mth.PositiveCeilDiv(-5, 4));
        Assert.Equal(2L, Mth.PositiveCeilDiv(5L, 4L));
        Assert.Equal(-1L, Mth.PositiveCeilDiv(-5L, 4L));

        Assert.Equal(8, Mth.RoundToward(5, 4));
        Assert.Equal(4, Mth.RoundToward(4, 4));
        Assert.Equal(0, Mth.RoundToward(0, 4));
        Assert.Equal(-4, Mth.RoundToward(-5, 4));
        Assert.Equal(8L, Mth.RoundToward(5L, 4L));
        Assert.Equal(-4L, Mth.RoundToward(-5L, 4L));

        Assert.Equal(4, Mth.Quantize(5.9, 4));
        Assert.Equal(8, Mth.Quantize(8.0, 4));
        Assert.Equal(-4, Mth.Quantize(-1.0, 4));
        Assert.Equal(0, Mth.Quantize(3.9, 4));
    }
}
