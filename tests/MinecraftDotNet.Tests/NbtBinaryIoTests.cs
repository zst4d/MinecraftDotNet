using System.IO;
using MinecraftDotNet.Nbt;
using Xunit;

namespace MinecraftDotNet.Tests;

public class NbtBinaryIoTests
{
    [Fact]
    public void RoundTrip_all_tag_types()
    {
        var inner = new CompoundTag();
        inner.PutString("name", "inner");
        inner.PutInt("count", 7);

        var ints = new ListTag();
        ints.Add(IntTag.ValueOf(1));
        ints.Add(IntTag.ValueOf(2));
        ints.Add(IntTag.ValueOf(3));

        var compound = new CompoundTag();
        compound.PutByte("byte", (sbyte)-5);
        compound.PutShort("short", (short)300);
        compound.PutInt("int", -42);
        compound.PutLong("long", 1234567890123L);
        compound.PutFloat("float", 1.25F);
        compound.PutDouble("double", -2.5);
        compound.PutString("string", "hello");
        compound.PutByteArray("bytes", [1, 2, 255]);
        compound.PutIntArray("ints", [1, -2, 300]);
        compound.PutLongArray("longs", [1L, -2L, 5000000000L]);
        compound.Put("list", ints);
        compound.Put("compound", inner);
        compound.Put("empty", new CompoundTag());
        compound.Put("emptyList", new ListTag());

        using var output = new MemoryStream();
        NbtIo.Write(compound, output);
        byte[] bytes = output.ToArray();

        using var input = new MemoryStream(bytes);
        CompoundTag loaded = NbtIo.Read(input, NbtAccounter.UnlimitedHeap());

        Assert.Equal(compound, loaded);
        Assert.Equal(0x0A, bytes[0]);
        Assert.Equal(0x00, bytes[1]);
        Assert.Equal(0x00, bytes[2]);
    }

    [Fact]
    public void Primitives_write_big_endian_bytes()
    {
        AssertWrite(ByteTag.ValueOf((sbyte)-1), 0xFF);
        AssertWrite(ShortTag.ValueOf(0x1234), 0x12, 0x34);
        AssertWrite(IntTag.ValueOf(0x12345678), 0x12, 0x34, 0x56, 0x78);
        AssertWrite(LongTag.ValueOf(0x0102030405060708L), 0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08);
        AssertWrite(FloatTag.ValueOf(1.0F), 0x3F, 0x80, 0x00, 0x00);
        AssertWrite(DoubleTag.ValueOf(1.0), 0x3F, 0xF0, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00);
        AssertWrite(new ByteArrayTag([1, 2, 255]), 0x00, 0x00, 0x00, 0x03, 0x01, 0x02, 0xFF);
        AssertWrite(new IntArrayTag([0x01020304, -1]),
            0x00, 0x00, 0x00, 0x02,
            0x01, 0x02, 0x03, 0x04,
            0xFF, 0xFF, 0xFF, 0xFF);
        AssertWrite(new LongArrayTag([0x0102030405060708L]),
            0x00, 0x00, 0x00, 0x01,
            0x01, 0x02, 0x03, 0x04, 0x05, 0x06, 0x07, 0x08);
    }

    [Fact]
    public void Root_compound_bytes_match_vanilla_layout()
    {
        var compound = new CompoundTag();
        compound.PutByte("b", (sbyte)-1);

        using var output = new MemoryStream();
        NbtIo.Write(compound, output);

        Assert.Equal(
            new byte[]
            {
                0x0A, 0x00, 0x00,
                0x01, 0x00, 0x01, 0x62, 0xFF,
                0x00,
            },
            output.ToArray());
    }

    [Fact]
    public void Modified_utf8_round_trips_and_uses_java_encoding()
    {
        const string text = "a\0é€😀";
        byte[] payload = WriteToBytes(StringTag.ValueOf(text));
        byte[] expectedPayload =
        [
            0x00, 0x0E,
            0x61,
            0xC0, 0x80,
            0xC3, 0xA9,
            0xE2, 0x82, 0xAC,
            0xED, 0xA0, 0xBD, 0xED, 0xB8, 0x80,
        ];
        Assert.Equal(expectedPayload, payload);

        using var input = new MemoryStream(payload);
        Tag loaded = StringTag.Type.Load(input, NbtAccounter.UnlimitedHeap());
        Assert.Equal(StringTag.ValueOf(text), loaded);
    }

    [Fact]
    public void Modified_utf8_handles_empty_and_max_length_strings()
    {
        AssertWrite(StringTag.ValueOf(""), 0x00, 0x00);

        string max = new('a', 65535);
        byte[] bytes = WriteToBytes(StringTag.ValueOf(max));
        Assert.Equal(0xFF, bytes[0]);
        Assert.Equal(0xFF, bytes[1]);
        Assert.Equal(0x61, bytes[2]);
        Assert.Equal(65537, bytes.Length);

        using var input = new MemoryStream(bytes);
        Tag loaded = StringTag.Type.Load(input, NbtAccounter.UnlimitedHeap());
        Assert.Equal(StringTag.ValueOf(max), loaded);
    }

    [Fact]
    public void Long_string_fails_without_fallback_and_becomes_empty_with_fallback()
    {
        string longText = new('a', 65536);
        using var direct = new MemoryStream();
        IOException error = Assert.Throws<IOException>(() => StringTag.ValueOf(longText).Write(direct));
        Assert.Equal("encoded string (aaaaaaaa...aaaaaaaa) too long: 65536 bytes", error.Message);

        var compound = new CompoundTag();
        compound.PutString("s", longText);

        using var output = new MemoryStream();
        NbtIo.Write(compound, output);

        using var input = new MemoryStream(output.ToArray());
        CompoundTag loaded = NbtIo.Read(input, NbtAccounter.UnlimitedHeap());
        Assert.True(loaded.Contains("s"));
        Assert.Equal("", loaded.GetStringOr("s", "missing"));
    }

    [Fact]
    public void Modified_utf8_rejects_malformed_input()
    {
        using (var input = new MemoryStream([0x00, 0x02, 0xC0, 0x00]))
        {
            IOException error = Assert.Throws<IOException>(
                () => StringTag.Type.Load(input, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("malformed input around byte 2", error.Message);
        }

        using (var input = new MemoryStream([0x00, 0x01, 0xC0]))
        {
            IOException error = Assert.Throws<IOException>(
                () => StringTag.Type.Load(input, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("malformed input: partial character at end", error.Message);
        }
    }

    [Fact]
    public void Mixed_list_writes_wrapper_compounds_and_reads_back_unwrapped()
    {
        var list = new ListTag();
        list.Add(IntTag.ValueOf(42));
        list.Add(StringTag.ValueOf("two"));

        using var output = new MemoryStream();
        list.Write(output);

        Assert.Equal(
            new byte[]
            {
                0x0A, 0x00, 0x00, 0x00, 0x02,
                0x03, 0x00, 0x00, 0x00, 0x00, 0x00, 0x2A, 0x00,
                0x08, 0x00, 0x00, 0x00, 0x03, 0x74, 0x77, 0x6F, 0x00,
            },
            output.ToArray());

        using var input = new MemoryStream(output.ToArray());
        var loaded = (ListTag)ListTag.Type.Load(input, NbtAccounter.UnlimitedHeap());
        Assert.Equal(list, loaded);
        Assert.Equal(42, loaded.GetIntOr(0, -1));
        Assert.Equal("two", loaded.GetStringOr(1, ""));
    }

    [Fact]
    public void List_rejects_negative_length_and_missing_type()
    {
        using (var input = new MemoryStream([0x03, 0xFF, 0xFF, 0xFF, 0xFF]))
        {
            NbtFormatException error = Assert.Throws<NbtFormatException>(
                () => ListTag.Type.Load(input, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("ListTag length cannot be negative: -1", error.Message);
        }

        using (var input = new MemoryStream([0x00, 0x00, 0x00, 0x00, 0x01]))
        {
            NbtFormatException error = Assert.Throws<NbtFormatException>(
                () => ListTag.Type.Load(input, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("Missing type on ListTag", error.Message);
        }
    }

    [Fact]
    public void Compound_duplicate_keys_keep_the_last_value()
    {
        byte[] bytes =
        [
            0x0A, 0x00, 0x00,
            0x03, 0x00, 0x01, 0x78, 0x00, 0x00, 0x00, 0x01,
            0x03, 0x00, 0x01, 0x78, 0x00, 0x00, 0x00, 0x02,
            0x00,
        ];

        using var input = new MemoryStream(bytes);
        CompoundTag loaded = NbtIo.Read(input, NbtAccounter.UnlimitedHeap());
        Assert.Equal(1, loaded.Size());
        Assert.Equal(2, loaded.GetIntOr("x", -1));
    }

    [Fact]
    public void Any_tag_and_unnamed_tag_round_trip()
    {
        var intTag = IntTag.ValueOf(0x11223344);

        using var anyOutput = new MemoryStream();
        NbtIo.WriteAnyTag(intTag, anyOutput);
        Assert.Equal(new byte[] { 0x03, 0x11, 0x22, 0x33, 0x44 }, anyOutput.ToArray());
        using var anyInput = new MemoryStream(anyOutput.ToArray());
        Assert.Equal(intTag, NbtIo.ReadAnyTag(anyInput, NbtAccounter.UnlimitedHeap()));

        using var unnamedOutput = new MemoryStream();
        NbtIo.WriteUnnamedTag(intTag, unnamedOutput);
        Assert.Equal(new byte[] { 0x03, 0x00, 0x00, 0x11, 0x22, 0x33, 0x44 }, unnamedOutput.ToArray());
        using var unnamedInput = new MemoryStream(unnamedOutput.ToArray());
        Assert.Equal(intTag, NbtIo.ReadUnnamedTag(unnamedInput, NbtAccounter.UnlimitedHeap()));

        using var endOutput = new MemoryStream();
        NbtIo.WriteAnyTag(EndTag.Instance, endOutput);
        Assert.Equal(new byte[] { 0x00 }, endOutput.ToArray());
        using var endInput = new MemoryStream(endOutput.ToArray());
        Assert.Same(EndTag.Instance, NbtIo.ReadAnyTag(endInput, NbtAccounter.UnlimitedHeap()));
    }

    [Fact]
    public void Read_skips_a_non_empty_root_name()
    {
        using var input = new MemoryStream(
        [
            0x0A, 0x00, 0x04, 0x72, 0x6F, 0x6F, 0x74,
            0x00,
        ]);

        CompoundTag loaded = NbtIo.Read(input, NbtAccounter.UnlimitedHeap());
        Assert.True(loaded.IsEmpty());
    }

    [Fact]
    public void Read_requires_a_root_compound_tag()
    {
        using (var input = new MemoryStream([0x00]))
        {
            IOException error = Assert.Throws<IOException>(
                () => NbtIo.Read(input, NbtAccounter.UnlimitedHeap()));
            Assert.Equal("Root tag must be a named compound tag", error.Message);
        }

        using var output = new MemoryStream();
        NbtIo.WriteUnnamedTag(IntTag.ValueOf(1), output);
        using var input2 = new MemoryStream(output.ToArray());
        IOException error2 = Assert.Throws<IOException>(
            () => NbtIo.Read(input2, NbtAccounter.UnlimitedHeap()));
        Assert.Equal("Root tag must be a named compound tag", error2.Message);
    }

    [Fact]
    public void Invalid_tag_id_load_throws_io_exception()
    {
        TagType invalid = TagTypes.GetType(13);
        using var input = new MemoryStream();
        IOException error = Assert.Throws<IOException>(
            () => invalid.Load(input, NbtAccounter.UnlimitedHeap()));
        Assert.Equal("Invalid tag id: 13", error.Message);
    }

    [Fact]
    public void File_and_gzip_round_trip()
    {
        string directory = Path.Combine(Path.GetTempPath(), "MinecraftDotNetTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            var tag = new CompoundTag();
            tag.PutString("name", "world");
            tag.PutInt("seed", 12345);

            string plainFile = Path.Combine(directory, "plain.dat");
            string gzipFile = Path.Combine(directory, "compressed.dat");
            string missingFile = Path.Combine(directory, "missing.dat");

            NbtIo.Write(tag, plainFile);
            Assert.Equal(tag, NbtIo.Read(plainFile));
            Assert.Null(NbtIo.Read(missingFile));

            NbtIo.WriteCompressed(tag, gzipFile);
            byte[] compressedBytes = File.ReadAllBytes(gzipFile);
            Assert.Equal(new byte[] { 0x1F, 0x8B }, compressedBytes[..2]);
            Assert.Equal(tag, NbtIo.ReadCompressed(gzipFile, NbtAccounter.UnlimitedHeap()));

            using var compressedOutput = new MemoryStream();
            NbtIo.WriteCompressed(tag, compressedOutput);
            using var compressedInput = new MemoryStream(compressedOutput.ToArray());
            Assert.Equal(tag, NbtIo.ReadCompressed(compressedInput, NbtAccounter.UnlimitedHeap()));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }

    [Fact]
    public void ReadCompressed_rejects_non_gzip_input_as_io_exception()
    {
        using var input = new MemoryStream([0x01, 0x02, 0x03, 0x04]);
        IOException error = Assert.Throws<IOException>(
            () => NbtIo.ReadCompressed(input, NbtAccounter.UnlimitedHeap()));
        Assert.NotNull(error.InnerException);
    }

    [Fact]
    public void Read_enforces_accounter_quota_and_depth()
    {
        byte[] emptyRoot = [0x0A, 0x00, 0x00, 0x00];
        using (var input = new MemoryStream(emptyRoot))
        {
            NbtAccounterException error = Assert.Throws<NbtAccounterException>(
                () => NbtIo.Read(input, NbtAccounter.Create(47)));
            Assert.Equal(
                "Tried to read NBT tag that was too big; tried to allocate: 0 + 48 bytes where max allowed: 47",
                error.Message);
        }

        byte[] nestedRoot =
        [
            0x0A, 0x00, 0x00,
            0x0A, 0x00, 0x01, 0x63,
            0x00,
            0x00,
        ];
        var depthAccounter = new NbtAccounter(long.MaxValue, 1);
        using (var input = new MemoryStream(nestedRoot))
        {
            NbtAccounterException error = Assert.Throws<NbtAccounterException>(
                () => NbtIo.Read(input, depthAccounter));
            Assert.Equal("Tried to read NBT tag with too high complexity, depth > 1", error.Message);
        }

        Assert.Equal(0, depthAccounter.GetDepth());
    }

    private static byte[] WriteToBytes(Tag tag)
    {
        using var output = new MemoryStream();
        tag.Write(output);
        return output.ToArray();
    }

    private static void AssertWrite(Tag tag, params byte[] expected) =>
        Assert.Equal(expected, WriteToBytes(tag));
}

public class NbtAccounterTests
{
    [Fact]
    public void Constants_and_factory_methods_match_java()
    {
        Assert.Equal(2097152, NbtAccounter.DefaultNbtQuota);
        Assert.Equal(104857600, NbtAccounter.UncompressedNbtQuota);

        var accounter = NbtAccounter.Create(100);
        Assert.Equal(0, accounter.GetUsage());
        Assert.Equal(0, accounter.GetDepth());

        accounter.AccountBytes(40);
        accounter.AccountBytes(10, 6);
        Assert.Equal(100, accounter.GetUsage());

        NbtAccounterException error = Assert.Throws<NbtAccounterException>(
            () => accounter.AccountBytes(1));
        Assert.Equal(
            "Tried to read NBT tag that was too big; tried to allocate: 100 + 1 bytes where max allowed: 100",
            error.Message);

        NbtAccounter.DefaultQuota().AccountBytes(NbtAccounter.DefaultNbtQuota);
        NbtAccounter.UncompressedQuota().AccountBytes(NbtAccounter.UncompressedNbtQuota);
        NbtAccounter.UnlimitedHeap().AccountBytes(1_000_000_000_000L);
    }

    [Fact]
    public void Negative_size_is_rejected()
    {
        var accounter = NbtAccounter.Create(100);
        ArgumentException error = Assert.Throws<ArgumentException>(() => accounter.AccountBytes(-1));
        Assert.Equal("Tried to account NBT tag with negative size: -1", error.Message);
        Assert.Equal(0, accounter.GetUsage());
    }

    [Fact]
    public void Depth_tracking_enforces_limit_and_underflow()
    {
        var top = NbtAccounter.Create(100);
        Assert.Throws<NbtAccounterException>(() => top.PopDepth());

        for (int i = 0; i < 512; i++)
        {
            top.PushDepth();
        }

        Assert.Equal(512, top.GetDepth());
        NbtAccounterException error = Assert.Throws<NbtAccounterException>(() => top.PushDepth());
        Assert.Equal("Tried to read NBT tag with too high complexity, depth > 512", error.Message);
        top.PopDepth();
        Assert.Equal(511, top.GetDepth());

        var custom = new NbtAccounter(100, 2);
        custom.PushDepth();
        custom.PushDepth();
        Assert.Throws<NbtAccounterException>(() => custom.PushDepth());
        Assert.Equal(2, custom.GetDepth());
    }

    [Fact]
    public void Nbt_exception_types_have_expected_hierarchy()
    {
        Assert.True(new NbtAccounterException("a") is NbtException);
        Assert.True(new NbtFormatException("b") is NbtException);
        Assert.True(new NbtException("c") is Exception);
    }
}
