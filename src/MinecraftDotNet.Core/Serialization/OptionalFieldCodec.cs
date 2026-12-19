namespace MinecraftDotNet.Serialization;

/// <summary>
/// Map codec for an optional map field.
/// Port of the Java <c>com.mojang.serialization.codecs.OptionalFieldCodec</c>:
/// a missing key decodes to an empty value; a lenient codec treats a failed parse
/// as an empty value.
/// </summary>
internal sealed class OptionalFieldCodec<A> : MapCodec<Optional<A>>
{
    private readonly string _name;
    private readonly Codec<A> _elementCodec;
    private readonly bool _lenient;

    public OptionalFieldCodec(string name, Codec<A> elementCodec, bool lenient)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(elementCodec);
        _name = name;
        _elementCodec = elementCodec;
        _lenient = lenient;
    }

    public override DataResult<Optional<A>> Decode<TOps>(DynamicOps<TOps> ops, MapLike<TOps> input)
    {
        TOps? value = input.Get(_name);
        if (value is null)
        {
            return DataResult<Optional<A>>.Success(Optional<A>.Empty);
        }

        DataResult<A> parsed = _elementCodec.Parse(ops, value);
        if (!parsed.IsSuccess && _lenient)
        {
            return DataResult<Optional<A>>.Success(Optional<A>.Empty);
        }

        Optional<A> partial = parsed.HasPartial
            ? Optional<A>.Of(parsed.PartialValue!)
            : Optional<A>.Empty;
        return parsed.Map(Optional<A>.Of).SetPartial(partial);
    }

    public override RecordBuilder<TOps> Encode<TOps>(Optional<A> input, DynamicOps<TOps> ops, RecordBuilder<TOps> prefix)
    {
        if (input.IsPresent)
        {
            return prefix.Add(_name, _elementCodec.EncodeStart(ops, input.Value));
        }

        return prefix;
    }
}
