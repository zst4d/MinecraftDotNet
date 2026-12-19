namespace MinecraftDotNet.Resources;

/// <summary>
/// Identifies a data pack known to both sides of a connection. Port of the
/// Java 26.3 <c>net.minecraft.server.packs.repository.KnownPack</c>.
/// <c>STREAM_CODEC</c> is not ported because the network layer is not ported.
/// </summary>
public sealed record KnownPack(string Namespace, string Id, string Version)
{
    public const string VanillaNamespace = "minecraft";

    public static KnownPack Vanilla(string id) =>
        new(VanillaNamespace, id, GameVersion.Minecraft);

    public bool IsVanilla() => Namespace == VanillaNamespace;

    public override string ToString() => Namespace + ":" + Id + ":" + Version;
}
