namespace MinecraftDotNet.Serialization;

/// <summary>
/// The result of an encode or decode operation. A result is either a success with
/// a value, or an error with a message and an optional partial value.
/// Port of the Java <c>com.mojang.serialization.DataResult</c>, including its
/// monoidal lifecycle marker.
/// </summary>
public abstract class DataResult<T>
{
    public abstract bool IsSuccess { get; }

    public abstract T? Result();

    public abstract string? ErrorMessage { get; }

    public abstract T? PartialValue { get; }

    public abstract bool HasPartial { get; }

    public abstract Lifecycle Lifecycle { get; }

    public bool HasResultOrPartial => IsSuccess || HasPartial;

    public abstract DataResult<T> MapError(Func<string, string> mapper);

    public abstract DataResult<T> SetPartial(T value);

    public abstract DataResult<T> SetLifecycle(Lifecycle lifecycle);

    internal abstract Func<string> MessageSupplier { get; }

    public DataResult<T> AddLifecycle(Lifecycle lifecycle)
    {
        ArgumentNullException.ThrowIfNull(lifecycle);
        return SetLifecycle(Lifecycle.Add(lifecycle));
    }

    public static DataResult<T> Success(T value) =>
        Success(value, MinecraftDotNet.Serialization.Lifecycle.Experimental);

    public static DataResult<T> Success(T value, Lifecycle lifecycle) => new SuccessValue(value, lifecycle);

    public static DataResult<T> Error(string message) => Error(() => message);

    public static DataResult<T> Error(string message, Lifecycle lifecycle) => Error(() => message, lifecycle);

    public static DataResult<T> Error(string message, T partialValue) => Error(() => message, partialValue);

    public static DataResult<T> Error(string message, T partialValue, Lifecycle lifecycle) =>
        Error(() => message, partialValue, lifecycle);

    public static DataResult<T> Error(Func<string> message) =>
        Error(message, MinecraftDotNet.Serialization.Lifecycle.Experimental);

    public static DataResult<T> Error(Func<string> message, Lifecycle lifecycle) =>
        new ErrorValue(message, default, false, lifecycle);

    public static DataResult<T> Error(Func<string> message, T partialValue) =>
        Error(message, partialValue, MinecraftDotNet.Serialization.Lifecycle.Experimental);

    public static DataResult<T> Error(Func<string> message, T partialValue, Lifecycle lifecycle) =>
        new ErrorValue(message, partialValue, true, lifecycle);

    public DataResult<TNew> Map<TNew>(Func<T, TNew> mapper) =>
        IsSuccess
            ? DataResult<TNew>.Success(mapper(Result()!), Lifecycle)
            : HasPartial
                ? DataResult<TNew>.Error(MessageSupplier, mapper(PartialValue!), Lifecycle)
                : DataResult<TNew>.Error(MessageSupplier, Lifecycle);

    public DataResult<TNew> FlatMap<TNew>(Func<T, DataResult<TNew>> mapper)
    {
        if (IsSuccess)
        {
            return mapper(Result()!).AddLifecycle(Lifecycle);
        }

        if (!HasPartial)
        {
            return DataResult<TNew>.Error(MessageSupplier, Lifecycle);
        }

        DataResult<TNew> second = mapper(PartialValue!);
        Lifecycle combined = Lifecycle.Add(second.Lifecycle);
        if (second.IsSuccess)
        {
            return DataResult<TNew>.Error(MessageSupplier, second.Result()!, combined);
        }

        Func<string> firstSupplier = MessageSupplier;
        Func<string> secondSupplier = second.MessageSupplier;
        Func<string> messageSupplier = () => firstSupplier() + "; " + secondSupplier();
        return second.HasPartial
            ? DataResult<TNew>.Error(messageSupplier, second.PartialValue!, combined)
            : DataResult<TNew>.Error(messageSupplier, combined);
    }

    public DataResult<S> Apply2stable<R2, S>(Func<T, R2, S> function, DataResult<R2> second)
    {
        if (IsSuccess && second.IsSuccess)
        {
            return DataResult<S>.Success(
                function(Result()!, second.Result()!),
                MinecraftDotNet.Serialization.Lifecycle.Stable.Add(Lifecycle).Add(second.Lifecycle));
        }

        Lifecycle combined = second.Lifecycle.Add(Lifecycle);
        if (IsSuccess)
        {
            return second.HasPartial
                ? DataResult<S>.Error(second.MessageSupplier, function(Result()!, second.PartialValue!), combined)
                : DataResult<S>.Error(second.MessageSupplier, combined);
        }

        if (second.IsSuccess)
        {
            return HasPartial
                ? DataResult<S>.Error(MessageSupplier, function(PartialValue!, second.Result()!), combined)
                : DataResult<S>.Error(MessageSupplier, combined);
        }

        Func<string> firstSupplier = MessageSupplier;
        Func<string> secondSupplier = second.MessageSupplier;
        Func<string> messageSupplier = () => secondSupplier() + "; " + firstSupplier();
        return HasPartial && second.HasPartial
            ? DataResult<S>.Error(messageSupplier, function(PartialValue!, second.PartialValue!), combined)
            : DataResult<S>.Error(messageSupplier, combined);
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

    public T GetOrThrow()
    {
        if (IsSuccess)
        {
            return Result()!;
        }

        throw new InvalidOperationException(ErrorMessage ?? "DataResult failed");
    }

    public DataResult<T> PromotePartial(Action<string> onError)
    {
        if (IsSuccess)
        {
            return this;
        }

        onError(ErrorMessage ?? string.Empty);
        return HasPartial ? Success(PartialValue!, Lifecycle) : this;
    }

    private sealed class SuccessValue : DataResult<T>
    {
        private readonly T _value;
        private readonly Lifecycle _lifecycle;

        public SuccessValue(T value, Lifecycle lifecycle)
        {
            ArgumentNullException.ThrowIfNull(lifecycle);
            _value = value;
            _lifecycle = lifecycle;
        }

        public override bool IsSuccess => true;

        public override T? Result() => _value;

        public override string? ErrorMessage => null;

        public override T? PartialValue => default;

        public override bool HasPartial => false;

        public override Lifecycle Lifecycle => _lifecycle;

        internal override Func<string> MessageSupplier =>
            throw new InvalidOperationException("Success results have no error message");

        public override DataResult<T> MapError(Func<string, string> mapper) => this;

        public override DataResult<T> SetPartial(T value) => this;

        public override DataResult<T> SetLifecycle(Lifecycle lifecycle)
        {
            ArgumentNullException.ThrowIfNull(lifecycle);
            return _lifecycle.Equals(lifecycle) ? this : new SuccessValue(_value, lifecycle);
        }
    }

    private sealed class ErrorValue : DataResult<T>
    {
        private readonly Func<string> _messageSupplier;
        private readonly T? _partial;
        private readonly bool _hasPartial;
        private readonly Lifecycle _lifecycle;

        public ErrorValue(Func<string> messageSupplier, T? partial, bool hasPartial, Lifecycle lifecycle)
        {
            ArgumentNullException.ThrowIfNull(messageSupplier);
            ArgumentNullException.ThrowIfNull(lifecycle);
            _messageSupplier = messageSupplier;
            _partial = partial;
            _hasPartial = hasPartial;
            _lifecycle = lifecycle;
        }

        public override bool IsSuccess => false;

        public override T? Result() => default;

        public override string? ErrorMessage => _messageSupplier();

        public override T? PartialValue => _partial;

        public override bool HasPartial => _hasPartial;

        public override Lifecycle Lifecycle => _lifecycle;

        internal override Func<string> MessageSupplier => _messageSupplier;

        public override DataResult<T> MapError(Func<string, string> mapper) =>
            new ErrorValue(() => mapper(_messageSupplier()), _partial, _hasPartial, _lifecycle);

        public override DataResult<T> SetPartial(T value) =>
            new ErrorValue(_messageSupplier, value, true, _lifecycle);

        public override DataResult<T> SetLifecycle(Lifecycle lifecycle)
        {
            ArgumentNullException.ThrowIfNull(lifecycle);
            return _lifecycle.Equals(lifecycle)
                ? this
                : new ErrorValue(_messageSupplier, _partial, _hasPartial, lifecycle);
        }
    }
}
