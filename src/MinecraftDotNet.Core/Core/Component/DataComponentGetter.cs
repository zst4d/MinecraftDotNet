using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// Read-only component access. Port of the Java 26.3
/// <c>net.minecraft.core.component.DataComponentGetter</c>.
/// </summary>
/// <remarks>
/// Java's nullable <c>T</c> results map to <see cref="Optional{T}"/> because a
/// C# generic <c>T?</c> cannot distinguish an absent value from a default value
/// type.
/// </remarks>
public interface DataComponentGetter
{
    object? GetUntyped(DataComponentType type);

    Optional<T> Get<T>(DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(type);
        object? value = GetUntyped(type);
        return value is null ? Optional<T>.Empty : Optional<T>.Of((T)value);
    }

    T GetOrDefault<T>(DataComponentType<T> type, T defaultValue)
    {
        Optional<T> value = Get(type);
        return value.IsPresent ? value.Value : defaultValue;
    }

    TypedDataComponent<T>? GetTyped<T>(DataComponentType<T> type)
    {
        Optional<T> value = Get(type);
        return value.IsPresent ? new TypedDataComponent<T>(type, value.Value) : null;
    }
}

/// <summary>
/// Adapters that make <see cref="DataComponentGetter"/> default methods visible
/// on concrete implementers.
/// </summary>
public static class DataComponentGetterExtensions
{
    public static Optional<T> Get<T>(this DataComponentGetter getter, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(getter);
        ArgumentNullException.ThrowIfNull(type);
        object? value = getter.GetUntyped(type);
        return value is null ? Optional<T>.Empty : Optional<T>.Of((T)value);
    }

    public static T GetOrDefault<T>(this DataComponentGetter getter, DataComponentType<T> type, T defaultValue)
    {
        ArgumentNullException.ThrowIfNull(getter);
        Optional<T> value = getter.Get(type);
        return value.IsPresent ? value.Value : defaultValue;
    }

    public static TypedDataComponent<T>? GetTyped<T>(this DataComponentGetter getter, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(getter);
        Optional<T> value = getter.Get(type);
        return value.IsPresent ? new TypedDataComponent<T>(type, value.Value) : null;
    }
}
