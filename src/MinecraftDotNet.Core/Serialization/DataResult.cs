namespace MinecraftDotNet.Serialization;

/// <summary>
/// The result of an encode or decode operation. A result is either a success with
/// a value, or an error with a message and an optional partial value.
/// </summary>
public abstract class DataResult<T>
{
    public abstract bool IsSuccess { get; }

    public abstract T? Result();

    public abstract string? ErrorMessage { get; }

    public abstract T? PartialValue { get; }

    public abstract bool HasPartial { get; }

    public bool HasResultOrPartial => IsSuccess || HasPartial;

    public abstract DataResult<T> MapError(Func<string, string> mapper);

    public abstract DataResult<T> SetPartial(T value);

    public static DataResult<T> Success(T value) => new SuccessValue(value);

    public static DataResult<T> Error(string message) => new ErrorValue(message, default, false);

    public static DataResult<T> Error(string message, T partialValue) => new ErrorValue(message, partialValue, true);

    public static DataResult<T> Error(Func<string> message) => new ErrorValue(message(), default, false);

    public static DataResult<T> Error(Func<string> message, T partialValue) => new ErrorValue(message(), partialValue, true);

    public DataResult<TNew> Map<TNew>(Func<T, TNew> mapper) =>
        IsSuccess
            ? DataResult<TNew>.Success(mapper(Result()!))
            : HasPartial
                ? DataResult<TNew>.Error(ErrorMessage!, mapper(PartialValue!))
                : DataResult<TNew>.Error(ErrorMessage!);

    public DataResult<TNew> FlatMap<TNew>(Func<T, DataResult<TNew>> mapper)
    {
        if (IsSuccess)
        {
            return mapper(Result()!);
        }

        if (!HasPartial)
        {
            return DataResult<TNew>.Error(ErrorMessage!);
        }

        DataResult<TNew> second = mapper(PartialValue!);
        string firstMessage = ErrorMessage!;
        if (second.IsSuccess)
        {
            return DataResult<TNew>.Error(firstMessage, second.Result()!);
        }

        string secondMessage = second.ErrorMessage!;
        TNew? secondPartial = second.HasPartial ? second.PartialValue : default;
        bool hasSecondPartial = second.HasPartial;
        return hasSecondPartial
            ? DataResult<TNew>.Error(firstMessage + "; " + secondMessage, secondPartial!)
            : DataResult<TNew>.Error(firstMessage + "; " + secondMessage);
    }

    public T? ResultOrPartial()
    {
        if (IsSuccess)
        {
            return Result();
        }

        if (HasPartial)
        {
            return PartialValue;
        }

        return default;
    }

    public T? ResultOrPartial(Action<string> onError)
    {
        if (!IsSuccess && ErrorMessage is not null)
        {
            onError(ErrorMessage);
        }

        return ResultOrPartial();
    }

    public T GetOrThrow()
    {
        if (IsSuccess)
        {
            return Result()!;
        }

        throw new InvalidOperationException(ErrorMessage ?? "DataResult failed");
    }

    public T GetPartialOrThrow()
    {
        if (IsSuccess)
        {
            return Result()!;
        }

        if (HasPartial)
        {
            return PartialValue!;
        }

        throw new InvalidOperationException(ErrorMessage ?? "DataResult failed");
    }

    public T GetOrThrow<TException>(Func<string, TException> exceptionFactory) where TException : Exception
    {
        if (IsSuccess)
        {
            return Result()!;
        }

        throw exceptionFactory(ErrorMessage ?? "DataResult failed");
    }

    public DataResult<T> IfSuccess(Action<T> action)
    {
        if (IsSuccess)
        {
            action(Result()!);
        }

        return this;
    }

    public DataResult<T> IfError(Action<DataResult<T>> action)
    {
        if (!IsSuccess)
        {
            action(this);
        }

        return this;
    }

    public DataResult<T> PromotePartial(Action<string> onError)
    {
        if (IsSuccess)
        {
            return this;
        }

        onError(ErrorMessage ?? string.Empty);
        return HasPartial ? Success(PartialValue!) : this;
    }

    public DataResult<T> SetLifecycle(object lifecycle) => this;

    private DataResult<T> AddLifecycle(DataResult<T> other) => this;

    private sealed class SuccessValue : DataResult<T>
    {
        private readonly T _value;

        public SuccessValue(T value) => _value = value;

        public override bool IsSuccess => true;

        public override T? Result() => _value;

        public override string? ErrorMessage => null;

        public override T? PartialValue => default;

        public override bool HasPartial => false;

        public override DataResult<T> MapError(Func<string, string> mapper) => this;

        public override DataResult<T> SetPartial(T value) => this;
    }

    private sealed class ErrorValue : DataResult<T>
    {
        private readonly string _message;
        private readonly T? _partial;
        private readonly bool _hasPartial;

        public ErrorValue(string message, T? partial, bool hasPartial)
        {
            _message = message;
            _partial = partial;
            _hasPartial = hasPartial;
        }

        public override bool IsSuccess => false;

        public override T? Result() => default;

        public override string? ErrorMessage => _message;

        public override T? PartialValue => _partial;

        public override bool HasPartial => _hasPartial;

        public override DataResult<T> MapError(Func<string, string> mapper) =>
            new ErrorValue(mapper(_message), _partial, _hasPartial);

        public override DataResult<T> SetPartial(T value) => new ErrorValue(_message, value, true);
    }
}
