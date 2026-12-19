using MinecraftDotNet.Serialization;

namespace MinecraftDotNet.Core.Component;

/// <summary>Untyped view of a typed component entry used for iteration.</summary>
public interface ITypedDataComponent
{
    DataComponentType Type { get; }

    object? Value { get; }

    void ApplyTo(PatchedDataComponentMap components);
}

/// <summary>
/// A component type paired with its value.
/// Port of the Java 26.3 <c>net.minecraft.core.component.TypedDataComponent</c>.
/// Network stream codec members are deferred until a network layer exists.
/// </summary>
public sealed record TypedDataComponent<T>(DataComponentType<T> Type, T Value) : ITypedDataComponent
{
    DataComponentType ITypedDataComponent.Type => Type;

    object? ITypedDataComponent.Value => Value;

    public static TypedDataComponent<T> CreateUnchecked(DataComponentType<T> type, object? value)
    {
        ArgumentNullException.ThrowIfNull(type);
        return new TypedDataComponent<T>(type, (T)value!);
    }

    public void ApplyTo(PatchedDataComponentMap components)
    {
        ArgumentNullException.ThrowIfNull(components);
        components.Set(Type, Value);
    }

    public DataResult<D> EncodeValue<D>(DynamicOps<D> ops)
    {
        ArgumentNullException.ThrowIfNull(ops);
        Serialization.Codec<T>? codec = Type.Codec();
        return codec is null
            ? DataResult<D>.Error(() => "Component of type " + Type + " is not encodable")
            : codec.EncodeStart(ops, Value);
    }

    public override string ToString() => Type + "=>" + Value;
}
