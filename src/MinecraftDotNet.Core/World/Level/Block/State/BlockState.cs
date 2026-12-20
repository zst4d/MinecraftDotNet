using MinecraftDotNet.Core;
using MinecraftDotNet.Core.Registries;
using MinecraftDotNet.Serialization;
using MinecraftDotNet.World.Level.Block.State.Properties;

namespace MinecraftDotNet.World.Level.Block.State;

/// <summary>
/// The state of a block: a block owner plus one value for each of its
/// properties. Partial port of the Java 26.3
/// <c>net.minecraft.world.level.block.state.BlockState</c>.
/// </summary>
/// <remarks>
/// <para>
/// Ported: the constructor, identity equality and hash code, and the
/// <see cref="FullCodec"/> and <see cref="Codec"/> codecs (including the
/// block-name branch for default states and the stable lifecycle of the full
/// codec). State identity, typed predicates, property helpers and the pure
/// cached state fields come from <see cref="BlockBehaviour.BlockStateBase"/>.
/// </para>
/// <para>
/// Java <c>BlockState</c> extends <c>BlockBehaviour.BlockStateBase</c>. Only
/// the pure state-caching parts of that base are ported. Registry-parameterized
/// <see cref="FullCodecFor"/> and <see cref="CodecFor"/> factories are added
/// because the built-in block registry is still empty until block bootstrap
/// is ported.
/// </para>
/// </remarks>
public class BlockState : BlockBehaviour.BlockStateBase
{
    /// <summary>Java <c>BlockState.FULL_CODEC</c>.</summary>
    public static readonly Serialization.Codec<BlockState> FullCodec = FullCodecFor(BuiltInRegistries.Block);

    private static readonly Serialization.Codec<Either<Block, BlockState>> ConstantOrDispatchCodec =
        Serialization.Codec.Either(BuiltInRegistries.Block.ByNameCodec(), FullCodec);

    /// <summary>Java <c>BlockState.CODEC</c>.</summary>
    public new static readonly Serialization.Codec<BlockState> Codec = CreateCodec(ConstantOrDispatchCodec);

    public BlockState(Block owner, Property[] propertyKeys, object[] propertyValues)
        : base(owner, propertyKeys, propertyValues)
    {
    }

    /// <summary>
    /// Builds the full state codec against <paramref name="registry"/>. C# helper
    /// for tests and bootstrap until <c>BuiltInRegistries.Block</c> is populated.
    /// </summary>
    public static Serialization.Codec<BlockState> FullCodecFor(Registry<Block> registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        return StateHolder<Block, BlockState>.Codec(
            registry.ByNameCodec(),
            static block => block.DefaultBlockState(),
            static block => block.GetStateDefinition()).Stable();
    }

    /// <summary>
    /// Builds the default-or-full state codec against <paramref name="registry"/>.
    /// C# helper for tests and bootstrap until <c>BuiltInRegistries.Block</c> is
    /// populated.
    /// </summary>
    public static Serialization.Codec<BlockState> CodecFor(Registry<Block> registry)
    {
        ArgumentNullException.ThrowIfNull(registry);
        Serialization.Codec<BlockState> fullCodec = FullCodecFor(registry);
        return CreateCodec(Serialization.Codec.Either(registry.ByNameCodec(), fullCodec));
    }

    private static Serialization.Codec<BlockState> CreateCodec(
        Serialization.Codec<Either<Block, BlockState>> constantOrDispatchCodec) =>
        constantOrDispatchCodec.Xmap(
            static either => either.Map(
                static block => block.DefaultBlockState(),
                static state => state),
            static state => ReferenceEquals(state, state.GetBlock().DefaultBlockState())
                ? Either<Block, BlockState>.Left(state.GetBlock())
                : Either<Block, BlockState>.Right(state));

    protected override BlockState AsState() => this;
}
