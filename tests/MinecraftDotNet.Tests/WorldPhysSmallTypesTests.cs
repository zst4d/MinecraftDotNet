using MinecraftDotNet.Core;
using MinecraftDotNet.Nbt;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.Util;
using MinecraftDotNet.World.Phys;
using Xunit;

namespace MinecraftDotNet.Tests;

public class WorldPhysSmallTypesTests
{
    private static readonly NbtOps Ops = NbtOps.Instance;

    [Fact]
    public void Vec2_constants_and_vector_math_match_java()
    {
        Assert.Equal(new Vec2(0.0F, 0.0F), Vec2.Zero);
        Assert.Equal(new Vec2(1.0F, 1.0F), Vec2.One);
        Assert.Equal(new Vec2(1.0F, 0.0F), Vec2.UnitX);
        Assert.Equal(new Vec2(-1.0F, 0.0F), Vec2.NegUnitX);
        Assert.Equal(new Vec2(0.0F, 1.0F), Vec2.UnitY);
        Assert.Equal(new Vec2(0.0F, -1.0F), Vec2.NegUnitY);
        Assert.Equal(new Vec2(float.MaxValue, float.MaxValue), Vec2.Max);
        // Java Float.MIN_VALUE is the smallest positive subnormal, not most negative.
        Assert.Equal(new Vec2(1.40129846E-45F, 1.40129846E-45F), Vec2.Min);
        Assert.Equal(float.Epsilon, Vec2.Min.X);

        var vec = new Vec2(3.0F, 4.0F);
        Assert.Equal(new Vec2(6.0F, 8.0F), vec.Scale(2.0F));
        Assert.Equal(11.0F, new Vec2(1.0F, 2.0F).Dot(new Vec2(3.0F, 4.0F)));
        Assert.Equal(new Vec2(4.0F, 6.0F), vec.Add(new Vec2(1.0F, 2.0F)));
        Assert.Equal(new Vec2(5.0F, 6.0F), vec.Add(2.0F));
        Assert.Equal(5.0F, vec.Length());
        Assert.Equal(25.0F, vec.LengthSquared());
        Assert.Equal(new Vec2(-3.0F, -4.0F), vec.Negated());
        Assert.Equal(25.0F, vec.DistanceToSqr(Vec2.Zero));
        Assert.Equal(new Vec2(0.6F, 0.8F), vec.Normalized());
        Assert.Equal(Vec2.Zero, new Vec2(0.0F, 0.0F).Normalized());
        Assert.Equal(Vec2.Zero, new Vec2(0.00005F, 0.00005F).Normalized());

        Vec2 rotated = new Vec2(1.0F, 0.0F).Rotate(Math.PI / 2.0);
        Assert.Equal(Mth.Cos(Math.PI / 2.0), rotated.X);
        Assert.Equal(Mth.Sin(Math.PI / 2.0), rotated.Y);
    }

    [Fact]
    public void Vec2_equality_and_java_hash_code_handle_zero_and_nan()
    {
        Assert.Equal(new Vec2(1.0F, 2.0F), new Vec2(1.0F, 2.0F));
        Assert.NotEqual(new Vec2(1.0F, 2.0F), new Vec2(1.0F, 3.0F));
        Assert.Equal(new Vec2(0.0F, 0.0F), new Vec2(-0.0F, 0.0F));
        Assert.False(new Vec2(0.0F, 0.0F).Equals("not a vec"));

        // Java: Objects.hash(x, y) with Float.hashCode = floatToIntBits.
        Assert.Equal(-260045887, new Vec2(1.0F, 2.0F).GetHashCode());
        // -0.0F has bits 0x80000000, while 0.0F has bits 0.
        Assert.Equal(-2147482687, new Vec2(0.0F, -0.0F).GetHashCode());
        Assert.Equal(961, new Vec2(-0.0F, -0.0F).GetHashCode());
        // All NaN bit patterns canonicalize to 0x7FC00000.
        Assert.Equal(-134216767, new Vec2(float.NaN, float.NaN).GetHashCode());
        Assert.Equal(
            new Vec2(float.NaN, 1.0F).GetHashCode(),
            new Vec2(BitConverter.Int32BitsToSingle(0x7F800001), 1.0F).GetHashCode());
    }

    [Fact]
    public void Vec2_codec_round_trips_and_reports_partial_and_length_errors()
    {
        var tag = new ListTag { FloatTag.ValueOf(1.5F), FloatTag.ValueOf(-2.0F) };
        Assert.Equal(tag, Vec2.Codec.EncodeStart(Ops, new Vec2(1.5F, -2.0F)).GetOrThrow());
        Assert.Equal(new Vec2(1.5F, -2.0F), Vec2.Codec.Parse(Ops, tag).GetOrThrow());

        DataResult<Vec2> longer = Vec2.Codec.Parse(
            Ops,
            new ListTag { FloatTag.ValueOf(1.0F), FloatTag.ValueOf(2.0F), FloatTag.ValueOf(3.0F) });
        Assert.False(longer.IsSuccess);
        Assert.True(longer.HasPartial);
        Assert.Equal(new Vec2(1.0F, 2.0F), longer.PartialValue);
        Assert.Equal("Input is not a list of 2 elements", longer.ErrorMessage);

        DataResult<Vec2> shorter = Vec2.Codec.Parse(
            Ops,
            new ListTag { FloatTag.ValueOf(1.0F) });
        Assert.False(shorter.IsSuccess);
        Assert.False(shorter.HasPartial);
        Assert.Equal("Input is not a list of 2 elements", shorter.ErrorMessage);
    }

    [Fact]
    public void BlockHitResult_constructors_accessors_and_type_match_java()
    {
        var location = new Vec3(1.0, 2.0, 3.0);
        var pos = new BlockPos(1, 2, 3);

        var hit = new BlockHitResult(location, Direction.North, pos, true);
        Assert.Equal(location, hit.GetLocation());
        Assert.Equal(pos, hit.GetBlockPos());
        Assert.Same(Direction.North, hit.GetDirection());
        Assert.True(hit.IsInside());
        Assert.False(hit.IsWorldBorderHit());
        Assert.Equal(HitResult.Type.Block, hit.GetType());

        var bordered = new BlockHitResult(location, Direction.Up, pos, false, true);
        Assert.False(bordered.IsInside());
        Assert.True(bordered.IsWorldBorderHit());
        Assert.Equal(HitResult.Type.Block, bordered.GetType());

        BlockHitResult changedDirection = hit.WithDirection(Direction.South);
        Assert.Same(Direction.South, changedDirection.GetDirection());
        Assert.Equal(location, changedDirection.GetLocation());
        Assert.Equal(pos, changedDirection.GetBlockPos());
        Assert.True(changedDirection.IsInside());

        var newPos = new BlockPos(4, 5, 6);
        BlockHitResult changedPosition = hit.WithPosition(newPos);
        Assert.Equal(newPos, changedPosition.GetBlockPos());
        Assert.Same(Direction.North, changedPosition.GetDirection());

        BlockHitResult borderHit = hit.HitBorder();
        Assert.True(borderHit.IsWorldBorderHit());
        Assert.True(borderHit.IsInside());
        Assert.Equal(HitResult.Type.Block, borderHit.GetType());

        BlockHitResult miss = BlockHitResult.Miss(location, Direction.West, newPos);
        Assert.Equal(HitResult.Type.Miss, miss.GetType());
        Assert.False(miss.IsInside());
        Assert.False(miss.IsWorldBorderHit());
        Assert.Same(Direction.West, miss.GetDirection());
        Assert.Equal(newPos, miss.GetBlockPos());
        // hitBorder preserves the private miss flag.
        Assert.Equal(HitResult.Type.Miss, miss.HitBorder().GetType());
    }
}
