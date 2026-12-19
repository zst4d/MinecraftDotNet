using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>
/// Something that holds a component map. Port of the Java 26.3
/// <c>net.minecraft.core.component.DataComponentHolder</c>.
/// </summary>
public interface DataComponentHolder : DataComponentGetter
{
    DataComponentMap Components();

    IEnumerable<T> GetAllOfType<T>()
    {
        foreach (ITypedDataComponent component in Components())
        {
            if (component.Value is T value)
            {
                yield return value;
            }
        }
    }
}

/// <summary>
/// Adapters that make <see cref="DataComponentHolder"/> default methods visible
/// on concrete implementers.
/// </summary>
public static class DataComponentHolderExtensions
{
    public static object? GetUntyped(this DataComponentHolder holder, DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(holder);
        return holder.Components().GetUntyped(type);
    }

    public static Optional<T> Get<T>(this DataComponentHolder holder, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(holder);
        return holder.Components().Get(type);
    }

    public static T GetOrDefault<T>(this DataComponentHolder holder, DataComponentType<T> type, T defaultValue)
    {
        ArgumentNullException.ThrowIfNull(holder);
        return holder.Components().GetOrDefault(type, defaultValue);
    }

    public static TypedDataComponent<T>? GetTyped<T>(this DataComponentHolder holder, DataComponentType<T> type)
    {
        ArgumentNullException.ThrowIfNull(holder);
        return holder.Components().GetTyped(type);
    }

    public static bool Has(this DataComponentHolder holder, DataComponentType type)
    {
        ArgumentNullException.ThrowIfNull(holder);
        return holder.Components().Has(type);
    }

    public static IEnumerable<T> GetAllOfType<T>(this DataComponentHolder holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        foreach (ITypedDataComponent component in holder.Components())
        {
            if (component.Value is T value)
            {
                yield return value;
            }
        }
    }
}
