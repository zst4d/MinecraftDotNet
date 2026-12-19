namespace MinecraftDotNet.Serialization;

/// <summary>
/// A value that is one of two types. Port of the DataFixerUpper
/// <c>com.mojang.datafixers.util.Either</c>.
/// </summary>
public sealed class Either<L, R> : IEquatable<Either<L, R>>
{
    private readonly bool _right;
    private readonly L? _left;
    private readonly R? _rightValue;

    private Either(L left)
    {
        _left = left;
    }

    private Either(R right)
    {
        _right = true;
        _rightValue = right;
    }

    public static Either<L, R> Left(L value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Either<L, R>(value);
    }

    public static Either<L, R> Right(R value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Either<L, R>(value);
    }

    public bool IsLeft => !_right;

    public bool IsRight => _right;

    public L LeftValue() => !_right ? _left! : throw new InvalidOperationException("Either is right");

    public R RightValue() => _right ? _rightValue! : throw new InvalidOperationException("Either is left");

    public T Map<T>(Func<L, T> leftMapper, Func<R, T> rightMapper) =>
        _right ? rightMapper(_rightValue!) : leftMapper(_left!);

    public void IfLeft(Action<L> action)
    {
        if (!_right)
        {
            action(_left!);
        }
    }

    public void IfRight(Action<R> action)
    {
        if (_right)
        {
            action(_rightValue!);
        }
    }

    public bool Equals(Either<L, R>? other) =>
        other is not null && _right == other._right && (_right
            ? EqualityComparer<R>.Default.Equals(_rightValue, other._rightValue)
            : EqualityComparer<L>.Default.Equals(_left, other._left));

    public override bool Equals(object? obj) => Equals(obj as Either<L, R>);

    public override int GetHashCode() => _right
        ? HashCode.Combine(true, _rightValue)
        : HashCode.Combine(false, _left);

    public override string ToString() => _right ? "Right[" + _rightValue + "]" : "Left[" + _left + "]";
}

internal sealed class EitherCodec<L, R> : Codec<Either<L, R>>
{
    private readonly Codec<L> _left;
    private readonly Codec<R> _right;

    public EitherCodec(Codec<L> left, Codec<R> right)
    {
        _left = left;
        _right = right;
    }

    public override DataResult<Pair<Either<L, R>, TOps>> Decode<TOps>(DynamicOps<TOps> ops, TOps input)
    {
        DataResult<Pair<L, TOps>> leftResult = _left.Decode(ops, input);
        if (leftResult.IsSuccess)
        {
            return leftResult.Map(pair =>
                Pair<Either<L, R>, TOps>.Of(Either<L, R>.Left(pair.First), pair.Second));
        }

        DataResult<Pair<R, TOps>> rightResult = _right.Decode(ops, input);
        if (rightResult.IsSuccess)
        {
            return rightResult.Map(pair =>
                Pair<Either<L, R>, TOps>.Of(Either<L, R>.Right(pair.First), pair.Second));
        }

        string leftMessage = leftResult.ErrorMessage ?? "left codec failed";
        string rightMessage = rightResult.ErrorMessage ?? "right codec failed";
        return DataResult<Pair<Either<L, R>, TOps>>.Error(() => leftMessage + "; " + rightMessage);
    }

    public override DataResult<TOps> Encode<TOps>(Either<L, R> input, DynamicOps<TOps> ops, TOps prefix) =>
        input.IsLeft
            ? _left.Encode(input.LeftValue(), ops, prefix)
            : _right.Encode(input.RightValue(), ops, prefix);

    public override string ToString() => _left + " or " + _right;
}
